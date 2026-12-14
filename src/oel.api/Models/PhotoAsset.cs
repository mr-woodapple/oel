namespace Oel.Api.Models;

public class PhotoAsset
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset UploadedAt { get; set; }
    public ICollection<PhotoVariant> Variants { get; set; } = new List<PhotoVariant>();
}

public class PhotoVariant
{
    public Guid PhotoAssetId { get; set; }
    public string Size { get; set; } = string.Empty;
    public byte[] Bytes { get; set; } = [];
    public string ContentType { get; set; } = string.Empty;
    public int Width { get; set; }
    public int Height { get; set; }
}

public class PhotoJobState
{
    public string Name { get; set; } = string.Empty;
    public DateTimeOffset LastSuccessfulRun { get; set; }
}
