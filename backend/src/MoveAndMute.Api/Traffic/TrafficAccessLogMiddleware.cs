using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using MoveAndMute.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MoveAndMute.Api.Traffic;

public static class TrafficLogItems
{
    public const string GuestTokenHash = "MoveAndMute.Traffic.GuestTokenHash";
    public const string Nickname = "MoveAndMute.Traffic.Nickname";

    public static string HashGuestToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

    public static string? NormalizeNickname(string? nickname)
    {
        if (string.IsNullOrWhiteSpace(nickname)) return null;
        var normalized = new string(nickname.Trim().Where(character => !char.IsControl(character)).Take(24).ToArray());
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }
}

public sealed class TrafficAccessLogMiddleware(
    RequestDelegate next,
    IServiceScopeFactory scopeFactory,
    ILogger<TrafficAccessLogMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path;
        var service = path.StartsWithSegments("/api") ? "api"
            : path.StartsWithSegments("/hubs") ? "hub" : null;
        if (service is null)
        {
            await next(context);
            return;
        }

        var started = Stopwatch.GetTimestamp();
        var token = context.Request.Cookies["moveandmute_guest"];
        var tokenHash = token is null ? null : TrafficLogItems.HashGuestToken(token);

        context.Response.OnCompleted(async () =>
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<MoveAndMuteDbContext>();
                var effectiveTokenHash = context.Items[TrafficLogItems.GuestTokenHash] as string ?? tokenHash;
                var nickname = TrafficLogItems.NormalizeNickname(context.Items[TrafficLogItems.Nickname] as string);
                if (nickname is null && effectiveTokenHash is not null)
                {
                    nickname = await (
                        from member in db.RoomMembers.AsNoTracking()
                        join session in db.GuestSessions.AsNoTracking() on member.GuestSessionId equals session.Id
                        where session.TokenHash == effectiveTokenHash
                        orderby member.JoinedAtUtc descending
                        select member.DisplayName)
                        .FirstOrDefaultAsync(CancellationToken.None);
                }

                var forwardedPort = context.Request.Headers["X-Forwarded-Port"].FirstOrDefault();
                var destinationPort = int.TryParse(forwardedPort, out var parsedPort) && parsedPort is > 0 and <= 65535
                    ? parsedPort
                    : context.Request.IsHttps ? 443 : 80;
                var log = new TrafficAccessLog
                {
                    OccurredAtUtc = DateTimeOffset.UtcNow,
                    ClientIp = context.Connection.RemoteIpAddress,
                    GuestTokenHash = effectiveTokenHash,
                    Nickname = nickname,
                    Service = service,
                    Host = context.Request.Host.Host.Length <= 255 ? context.Request.Host.Host : context.Request.Host.Host[..255],
                    DestinationPort = destinationPort,
                    Method = context.Request.Method.Length <= 16 ? context.Request.Method : context.Request.Method[..16],
                    StatusCode = context.Response.StatusCode,
                    ResponseBytes = context.Response.ContentLength,
                    DurationMilliseconds = (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                    RequestId = context.TraceIdentifier.Length <= 64 ? context.TraceIdentifier : context.TraceIdentifier[..64]
                };
                db.TrafficAccessLogs.Add(log);
                await db.SaveChangesAsync(CancellationToken.None);
            }
            catch (Exception exception)
            {
                // Traffic logging must never turn a successfully handled room action into a failed response.
                logger.LogError(exception, "Could not persist traffic access log for request ID {RequestId}",
                    context.TraceIdentifier);
            }
        });

        await next(context);
    }
}

public sealed class TrafficAccessLogRetentionWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<TrafficAccessLogRetentionWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Retention = TimeSpan.FromDays(730);
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var deleted = 0;
                do
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var db = scope.ServiceProvider.GetRequiredService<MoveAndMuteDbContext>();
                    var cutoff = timeProvider.GetUtcNow() - Retention;
                    var batchDeleted = await db.TrafficAccessLogs
                        .Where(log => log.OccurredAtUtc < cutoff)
                        .OrderBy(log => log.OccurredAtUtc)
                        .Take(5000)
                        .ExecuteDeleteAsync(stoppingToken);
                    deleted += batchDeleted;
                    if (batchDeleted < 5000) break;
                } while (!stoppingToken.IsCancellationRequested);

                if (deleted > 0)
                    logger.LogInformation("Removed {Count} expired traffic access logs", deleted);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Traffic access log retention cleanup failed");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }
}
