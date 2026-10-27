using Microsoft.EntityFrameworkCore;
using MoveAndMute.Infrastructure.Persistence;

namespace MoveAndMute.Api.Logging;

public sealed class DataLogRetentionWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider) : BackgroundService
{
    private static readonly TimeSpan Retention = TimeSpan.FromDays(90);
    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var db = scope.ServiceProvider.GetRequiredService<MoveAndMuteDbContext>();
                    var cutoff = timeProvider.GetUtcNow() - Retention;
                    var deleted = await db.DataLogs
                        .Where(log => log.OccurredAtUtc < cutoff)
                        .OrderBy(log => log.OccurredAtUtc)
                        .Take(5000)
                        .ExecuteDeleteAsync(stoppingToken);
                    if (deleted < 5000) break;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception exception)
            {
                // Keep the cleanup path independent from ILogger to avoid retrying a DB log write.
                Console.Error.WriteLine($"Application log retention cleanup failed: {exception.GetType().Name}: {exception.Message}");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }
}
