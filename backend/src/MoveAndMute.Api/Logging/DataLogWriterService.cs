using Microsoft.EntityFrameworkCore;
using MoveAndMute.Infrastructure.Persistence;

namespace MoveAndMute.Api.Logging;

public sealed class DataLogWriterService(
    DataLogQueue queue,
    IServiceScopeFactory scopeFactory) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var batch = new List<DataLog>(100);
        try
        {
            await foreach (var entry in queue.ReadAllAsync(stoppingToken))
            {
                batch.Add(entry);
                await Task.Delay(TimeSpan.FromMilliseconds(25), stoppingToken);
                while (batch.Count < 100 && queue.TryRead(out var next)) batch.Add(next);

                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var db = scope.ServiceProvider.GetRequiredService<MoveAndMuteDbContext>();
                    db.DataLogs.AddRange(batch);
                    await db.SaveChangesAsync(stoppingToken);
                    batch.Clear();
                }
                catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
                {
                    // Avoid ILogger here: logging a database write failure to the database would recurse.
                    Console.Error.WriteLine($"Could not persist application logs: {exception.GetType().Name}: {exception.Message}");
                    batch.Clear();
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
