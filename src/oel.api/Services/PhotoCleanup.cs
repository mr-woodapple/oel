using Microsoft.EntityFrameworkCore;
using Oel.Api.Context;
using Oel.Api.Models;

namespace Oel.Api.Services;

public sealed class PhotoCleanup(OelContext db, PhotoStore store, ILogger<PhotoCleanup> logger)
{
    public static DateTimeOffset LatestBoundary(DateTimeOffset now)
    {
        var utc = now.ToUniversalTime();
        var boundary = new DateTimeOffset(utc.Year, utc.Month, utc.Day, 3, 0, 0, TimeSpan.Zero);
        return utc < boundary ? boundary.AddDays(-1) : boundary;
    }

    public async Task RunDueAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var transaction = await store.BeginChangeAsync(cancellationToken);
        var boundary = LatestBoundary(now);
        var state = await db.PhotoJobs.SingleOrDefaultAsync(job => job.Name == "orphan-cleanup", cancellationToken);
        if (state?.LastSuccessfulRun >= boundary) return;

        var cutoff = now.AddHours(-24);
        var deleted = 0;
        while (true)
        {
            var ids = await db.Photos.Where(photo => photo.UploadedAt < cutoff &&
                    !db.Beers.Any(beer => beer.PhotoId == photo.Id) &&
                    !db.BeerLogs.Any(log => log.PhotoId == photo.Id))
                .OrderBy(photo => photo.UploadedAt).Select(photo => photo.Id)
                .Take(100).ToListAsync(cancellationToken);
            if (ids.Count == 0) break;
            deleted += await db.Photos.Where(photo => ids.Contains(photo.Id))
                .ExecuteDeleteAsync(cancellationToken);
        }

        if (state is null)
        {
            state = new PhotoJobState { Name = "orphan-cleanup" };
            db.PhotoJobs.Add(state);
        }
        state.LastSuccessfulRun = boundary;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Daily photo cleanup completed; deleted {Count} orphan photos", deleted);
    }
}

public sealed class PhotoCleanupWorker(
    IServiceScopeFactory scopes, ILogger<PhotoCleanupWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = TimeSpan.FromMinutes(5);
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<PhotoCleanup>()
                    .RunDueAsync(DateTimeOffset.UtcNow, stoppingToken);
                var now = DateTimeOffset.UtcNow;
                delay = PhotoCleanup.LatestBoundary(now).AddDays(1) - now;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception exception)
            {
                logger.LogError(exception, "Photo cleanup failed; retrying in five minutes");
            }
            await Task.Delay(delay, stoppingToken);
        }
    }
}
