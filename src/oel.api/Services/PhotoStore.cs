using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Oel.Api.Context;

namespace Oel.Api.Services;

public sealed class PhotoStore(OelContext db)
{
    // All attachment, backfill, and cleanup transactions share this database lock.
    // In particular, a successful orphan check must remain true until deletion.
    public async Task<IDbContextTransaction> BeginChangeAsync(CancellationToken cancellationToken)
    {
        var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await db.Database.ExecuteSqlRawAsync("""
                DECLARE @result int;
                EXEC @result = sp_getapplock @Resource = 'oel-photo-lifecycle',
                    @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
                IF @result < 0 THROW 51000, 'Could not acquire photo lifecycle lock.', 1;
                """, cancellationToken);
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    public async Task<string?> ValidateAttachmentAsync(
        Guid? photoId, Guid? currentPhotoId, CancellationToken cancellationToken)
    {
        if (photoId is null || photoId == currentPhotoId) return null;
        var uploadedAt = await db.Photos.Where(photo => photo.Id == photoId)
            .Select(photo => (DateTimeOffset?)photo.UploadedAt).SingleOrDefaultAsync(cancellationToken);
        if (uploadedAt is null || uploadedAt < DateTimeOffset.UtcNow.AddHours(-24))
            return "Photo no longer exists or has expired. Upload it again.";
        if (await db.Beers.AnyAsync(beer => beer.PhotoId == photoId, cancellationToken) ||
            await db.BeerLogs.AnyAsync(log => log.PhotoId == photoId, cancellationToken))
            return "Photo is already attached to another beer or log.";
        return null;
    }

    public static string Url(Guid id, string size) => $"/api/photo/{id}/{size}";
}
