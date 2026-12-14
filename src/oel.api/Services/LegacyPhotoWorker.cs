using Microsoft.EntityFrameworkCore;
using Oel.Api.Context;

namespace Oel.Api.Services;

public sealed class LegacyPhotoWorker(
    IServiceScopeFactory scopes, ILogger<LegacyPhotoWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await BackfillAsync(false, stoppingToken);
                await BackfillAsync(true, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception exception)
            {
                logger.LogError(exception, "Legacy photo backfill failed; retrying in five minutes");
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
                continue;
            }
            await Task.Delay(TimeSpan.FromDays(1), stoppingToken);
        }
    }

    private async Task BackfillAsync(bool logs, CancellationToken cancellationToken)
    {
        var cursor = 0;
        while (true)
        {
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OelContext>();
            var candidates = logs
                ? db.BeerLogs.Where(log => log.Id > cursor && log.PhotoId == null && log.Photo != null).Select(log => log.Id)
                : db.Beers.Where(beer => beer.Id > cursor && beer.PhotoId == null && beer.Photo != null).Select(beer => beer.Id);
            var ids = await candidates.OrderBy(id => id).Take(25).ToListAsync(cancellationToken);
            if (ids.Count == 0) break;
            foreach (var id in ids)
            {
                await ConvertAsync(logs, id, cancellationToken);
                cursor = id;
            }
        }
    }

    private async Task ConvertAsync(bool logs, int id, CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OelContext>();
        var bytes = logs
            ? await db.BeerLogs.Where(log => log.Id == id && log.PhotoId == null).Select(log => log.Photo).SingleOrDefaultAsync(cancellationToken)
            : await db.Beers.Where(beer => beer.Id == id && beer.PhotoId == null).Select(beer => beer.Photo).SingleOrDefaultAsync(cancellationToken);
        if (bytes is null) return;

        try
        {
            var asset = await scope.ServiceProvider.GetRequiredService<PhotoProcessor>()
                .ProcessAsync(bytes, cancellationToken);
            await using var transaction = await scope.ServiceProvider.GetRequiredService<PhotoStore>()
                .BeginChangeAsync(cancellationToken);
            if (logs)
            {
                var log = await db.BeerLogs.SingleOrDefaultAsync(log => log.Id == id, cancellationToken);
                if (log?.PhotoId is not null || log?.Photo is null || !log.Photo.AsSpan().SequenceEqual(bytes)) return;
                log.PhotoId = asset.Id;
            }
            else
            {
                var beer = await db.Beers.SingleOrDefaultAsync(beer => beer.Id == id, cancellationToken);
                if (beer?.PhotoId is not null || beer?.Photo is null || !beer.Photo.AsSpan().SequenceEqual(bytes)) return;
                beer.PhotoId = asset.Id;
            }
            db.Photos.Add(asset);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (PhotoValidationException exception)
        {
            logger.LogWarning("Legacy photo conversion failed for {Entity} {Id}: {Reason}. Original retained; retrying tomorrow",
                logs ? "beer log" : "beer", id, exception.Message);
        }
    }
}
