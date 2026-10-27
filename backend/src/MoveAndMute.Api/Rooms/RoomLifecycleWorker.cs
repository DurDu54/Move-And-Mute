using Microsoft.AspNetCore.SignalR;
using MoveAndMute.Api.Hubs;
using MoveAndMute.Application.Rooms;

namespace MoveAndMute.Api.Rooms;

public sealed class RoomLifecycleWorker(
    IServiceScopeFactory scopeFactory,
    IHubContext<PuzzleRoomHub> hubContext,
    ILogger<RoomLifecycleWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var startupScope = scopeFactory.CreateAsyncScope();
            var service = startupScope.ServiceProvider.GetRequiredService<RoomApplicationService>();
            var recovered = await service.RecoverConnectionsAfterRestartAsync(stoppingToken);
            if (recovered > 0) logger.LogInformation("Marked {MemberCount} persisted room connections disconnected after startup.", recovered);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
        catch (Exception exception)
        {
            logger.LogError(exception, "Room connection recovery failed during startup.");
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<RoomApplicationService>();
                var changes = await service.ProcessLifecycleAsync(stoppingToken);
                foreach (var change in changes)
                {
                    await hubContext.Clients.Group(PuzzleRoomHub.GroupName(change.Code))
                        .SendAsync("RoomUpdated", change.Snapshot, stoppingToken);
                    if (change.Changes.NewOwnerMemberId is not null)
                        await hubContext.Clients.Group(PuzzleRoomHub.GroupName(change.Code))
                            .SendAsync("OwnerTransferred", new { memberId = change.Changes.NewOwnerMemberId }, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
            catch (Exception exception)
            {
                logger.LogError(exception, "Room lifecycle processing failed.");
            }
        }
    }
}
