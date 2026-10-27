using Microsoft.EntityFrameworkCore;
using MoveAndMute.Infrastructure.Persistence;

namespace MoveAndMute.Api.Rooms;

public sealed class PuzzleImageRetentionWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    IWebHostEnvironment environment,
    TimeProvider timeProvider,
    ILogger<PuzzleImageRetentionWorker> logger) : BackgroundService
{
    private static readonly TimeSpan OrphanRetention = TimeSpan.FromDays(1);
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<MoveAndMuteDbContext>();
                var orphanCutoff = timeProvider.GetUtcNow() - OrphanRetention;
                var candidates = await db.PuzzleImageAssets
                    .AsNoTracking()
                    .Include(asset => asset.Room)
                    .OrderBy(asset => asset.UploadedAtUtc)
                    .ToListAsync(stoppingToken);
                var assets = candidates
                    .Where(asset => asset.Room.EndedAtUtc is not null ||
                        asset.UploadedAtUtc < orphanCutoff &&
                        asset.Room.ImagePreset != ImagePreset(asset) &&
                        asset.Room.NextPuzzleImagePreset != ImagePreset(asset))
                    .Take(500)
                    .ToList();
                if (assets.Count == 0) continue;

                db.PuzzleImageAssets.RemoveRange(assets);
                await db.SaveChangesAsync(stoppingToken);

                var storageRoot = configuration["PuzzleImages:StoragePath"];
                if (string.IsNullOrWhiteSpace(storageRoot))
                    storageRoot = Path.Combine(environment.ContentRootPath, "uploads", "puzzles");
                foreach (var asset in assets)
                {
                    var roomDirectory = Path.Combine(storageRoot, asset.Room.Code.ToUpperInvariant());
                    var path = Path.Combine(roomDirectory, ImagePreset(asset) + Extension(asset.ContentType));
                    try { File.Delete(path); }
                    catch (Exception exception) { logger.LogWarning(exception, "Could not remove expired puzzle image asset {AssetId}.", asset.Id); }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception exception)
            {
                logger.LogError(exception, "Puzzle image retention cleanup failed.");
            }
        }
    }

    private static string ImagePreset(PuzzleImageAsset asset) => asset.ContentType switch
    {
        "image/jpeg" => $"upload-{asset.Id:N}-jpg",
        "image/png" => $"upload-{asset.Id:N}-png",
        _ => $"upload-{asset.Id:N}-webp"
    };

    private static string Extension(string contentType) => contentType switch
    {
        "image/jpeg" => ".jpg",
        "image/png" => ".png",
        _ => ".webp"
    };
}
