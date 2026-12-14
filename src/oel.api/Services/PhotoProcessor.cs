using ImageMagick;
using Oel.Api.Models;

namespace Oel.Api.Services;

public sealed class PhotoValidationException(string message) : Exception(message);

public sealed class PhotoProcessor
{
    public const int MaxSize = 10 * 1024 * 1024;
    private readonly SemaphoreSlim gate = new(1, 1);

    public PhotoProcessor()
    {
        ResourceLimits.Memory = 128 * 1024 * 1024;
        ResourceLimits.Disk = 256 * 1024 * 1024;
        ResourceLimits.Thread = 1;
        ResourceLimits.Time = 30;
        ResourceLimits.Width = 20_000;
        ResourceLimits.Height = 20_000;
        ResourceLimits.ListLength = 16;
        ResourceLimits.MaxProfileSize = 5 * 1024 * 1024;
    }

    public async Task<PhotoAsset> ProcessAsync(byte[] bytes, CancellationToken cancellationToken)
    {
        if (bytes.Length is 0 or > MaxSize)
            throw new PhotoValidationException("Photo must be between 1 byte and 10 MB.");

        await gate.WaitAsync(cancellationToken);
        try
        {
            return await Task.Run(() => Process(bytes, cancellationToken), cancellationToken);
        }
        catch (MagickException)
        {
            throw new PhotoValidationException("Photo could not be decoded. Select a valid JPEG, PNG, WebP, GIF, AVIF, HEIC, or HEIF image.");
        }
        finally
        {
            gate.Release();
        }
    }

    private static PhotoAsset Process(byte[] bytes, CancellationToken cancellationToken)
    {
        if (!HasRasterHeader(bytes))
            throw new PhotoValidationException("Photo format is not supported.");
        var settings = new MagickReadSettings { FrameIndex = 0, FrameCount = 1 };
        var info = new MagickImageInfo(bytes, settings);
        var contentType = info.Format switch
        {
            MagickFormat.Jpeg => "image/jpeg",
            MagickFormat.Png => "image/png",
            MagickFormat.WebP => "image/webp",
            MagickFormat.Gif => "image/gif",
            MagickFormat.Avif => "image/avif",
            MagickFormat.Heic => "image/heic",
            _ => throw new PhotoValidationException("Photo format is not supported."),
        };
        if (info.Width == 0 || info.Height == 0 || (ulong)info.Width * info.Height > 50_000_000)
            throw new PhotoValidationException("Photo must contain at most 50 megapixels.");

        cancellationToken.ThrowIfCancellationRequested();
        using var image = new MagickImage(bytes, settings);
        image.AutoOrient();
        image.ColorSpace = ColorSpace.sRGB;
        image.Strip();
        var asset = new PhotoAsset { UploadedAt = DateTimeOffset.UtcNow };
        asset.Variants.Add(new PhotoVariant
        {
            Size = "original", Bytes = bytes, ContentType = contentType,
            Width = (int)info.Width, Height = (int)info.Height,
        });
        foreach (var (size, edge) in new[] { ("thumbnail", 320U), ("display", 1600U) })
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var resized = image.Clone();
            resized.Resize(new MagickGeometry(edge, edge) { Greater = true });
            resized.Quality = 82;
            asset.Variants.Add(new PhotoVariant
            {
                Size = size, Bytes = resized.ToByteArray(MagickFormat.WebP),
                ContentType = "image/webp", Width = (int)resized.Width, Height = (int)resized.Height,
            });
        }
        return asset;
    }

    private static bool HasRasterHeader(ReadOnlySpan<byte> bytes) =>
        bytes.StartsWith(new byte[] { 0xff, 0xd8, 0xff }) ||
        bytes.StartsWith(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }) ||
        bytes.StartsWith("GIF87a"u8) || bytes.StartsWith("GIF89a"u8) ||
        (bytes.Length >= 12 && bytes[..4].SequenceEqual("RIFF"u8) && bytes.Slice(8, 4).SequenceEqual("WEBP"u8)) ||
        (bytes.Length >= 12 && bytes.Slice(4, 4).SequenceEqual("ftyp"u8) &&
            (bytes.Slice(8, 4).SequenceEqual("avif"u8) || bytes.Slice(8, 4).SequenceEqual("avis"u8) ||
             bytes.Slice(8, 4).SequenceEqual("heic"u8) || bytes.Slice(8, 4).SequenceEqual("heix"u8) ||
             bytes.Slice(8, 4).SequenceEqual("hevc"u8) || bytes.Slice(8, 4).SequenceEqual("hevx"u8) ||
             bytes.Slice(8, 4).SequenceEqual("mif1"u8) || bytes.Slice(8, 4).SequenceEqual("msf1"u8)));
}
