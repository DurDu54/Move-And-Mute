using MoveAndMute.Application.Rooms;
using MoveAndMute.Domain.Rooms;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;
using MoveAndMute.Api.Hubs;
using MoveAndMute.Api.Traffic;

namespace MoveAndMute.Api.Rooms;

public sealed record JoinRoomRequest(string DisplayName);
public sealed record CreateRoomRequest(
    string Name,
    int Capacity,
    RoomVisibility Visibility,
    PuzzleGeometry Geometry,
    int PieceCount,
    bool ShowPlacementGuides,
    string ImagePreset,
    string OwnerDisplayName);
public sealed record SetInitialPuzzleSettingsRequest(
    PuzzleGeometry Geometry,
    int PieceCount,
    bool ShowPlacementGuides,
    string ImagePreset);

public static class RoomEndpoints
{
    public const string GuestCookieName = "moveandmute_guest";
    private static readonly CookieOptions GuestCookieOptions = new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Lax,
        IsEssential = true,
        Path = "/",
        MaxAge = TimeSpan.FromDays(365)
    };

    public static IEndpointRouteBuilder MapRoomEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var rooms = endpoints.MapGroup("/api/rooms");
        rooms.MapPost("", CreateRoomAsync);
        rooms.MapPost("/{code}/join", JoinAsync);
        rooms.MapPost("/{code}/resume", ResumeAsync);
        rooms.MapGet("/{code}", GetSnapshotAsync);
        rooms.MapGet("/{code}/puzzle", GetPuzzleSnapshotAsync);
        rooms.MapDelete("/{code}/members/{memberId:guid}", RemoveMemberAsync);
        rooms.MapGet("/{code}/rejoin-status", GetRejoinStatusAsync);
        rooms.MapPut("/{code}/puzzle/settings", SetInitialPuzzleSettingsAsync);
        return endpoints;
    }

    private static async Task<IResult> CreateRoomAsync(
        CreateRoomRequest request, HttpContext context, IServiceScopeFactory scopeFactory, CancellationToken cancellationToken)
    {
        var command = new CreateRoomCommand(request.Name, request.Capacity, request.Visibility, request.Geometry,
            request.PieceCount, request.ShowPlacementGuides, request.ImagePreset, request.OwnerDisplayName);
        await using var scope = scopeFactory.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<RoomApplicationService>();
        var guestId = await service.FindGuestSessionIdAsync(context.Request.Cookies[GuestCookieName], cancellationToken);
        if (guestId is null)
        {
            var credential = await service.CreateGuestSessionAsync(cancellationToken);
            guestId = credential.GuestSessionId;
            SetGuestCookie(context, credential.RawToken);
            context.Items[TrafficLogItems.GuestTokenHash] = TrafficLogItems.HashGuestToken(credential.RawToken);
        }
        context.Items[TrafficLogItems.Nickname] = TrafficLogItems.NormalizeNickname(request.OwnerDisplayName);

        var result = await service.CreateRoomAsync(command, guestId.Value, cancellationToken);
        return Results.Created($"/api/rooms/{result.Room.Code}", result);
    }

    private static async Task<IResult> SetInitialPuzzleSettingsAsync(
        string code,
        SetInitialPuzzleSettingsRequest request,
        HttpContext context,
        IServiceScopeFactory scopeFactory,
        IHubContext<PuzzleRoomHub> hub,
        CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<RoomApplicationService>();
        var guestId = await service.FindGuestSessionIdAsync(context.Request.Cookies[GuestCookieName], cancellationToken);
        if (guestId is null) return Results.Unauthorized();

        var result = await service.ConfigureAndStartPuzzleAsync(code, guestId.Value, request.Geometry, request.PieceCount,
            request.ShowPlacementGuides, request.ImagePreset, cancellationToken);
        await hub.Clients.Group(PuzzleRoomHub.GroupName(code)).SendAsync("RoomUpdated", result.Room, cancellationToken);
        await hub.Clients.Group(PuzzleRoomHub.GroupName(code)).SendAsync("PuzzleSnapshot", result.Puzzle, cancellationToken);
        return Results.Ok(result);
    }

    private static async Task<IResult> JoinAsync(
        string code, JoinRoomRequest request, HttpContext context, IServiceScopeFactory scopeFactory,
        IHubContext<PuzzleRoomHub> hub, ILogger<RoomApplicationService> logger, CancellationToken cancellationToken)
    {
        var token = context.Request.Cookies[GuestCookieName];
        const int maxAttempts = 3;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            // Use a fresh scoped DbContext on every retry so the room aggregate is
            // reloaded from the latest committed state after an optimistic conflict.
            await using var scope = scopeFactory.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<RoomApplicationService>();

            try
            {
                var guestId = await service.FindGuestSessionIdAsync(token, cancellationToken);
                if (guestId is null)
                {
                    var credential = await service.CreateGuestSessionAsync(cancellationToken);
                    token = credential.RawToken;
                    guestId = credential.GuestSessionId;
                    SetGuestCookie(context, token);
                    context.Items[TrafficLogItems.GuestTokenHash] = TrafficLogItems.HashGuestToken(token);
                }

                context.Items[TrafficLogItems.Nickname] = TrafficLogItems.NormalizeNickname(request.DisplayName);
                var joinAttempt = await service.JoinAsync(code, guestId.Value, request.DisplayName, cancellationToken);
                if (joinAttempt.Room is { } snapshot)
                    await hub.Clients.Group(PuzzleRoomHub.GroupName(code)).SendAsync("RoomUpdated", snapshot, cancellationToken);
                return joinAttempt.Result is { } result
                    ? Results.Ok(result)
                    : Results.Accepted(value: new { status = joinAttempt.Status });
            }
            catch (DbUpdateConcurrencyException exception) when (attempt < maxAttempts)
            {
                logger.LogInformation(exception,
                    "Retrying room join after a concurrent update for room {RoomCode}; attempt {Attempt} of {MaxAttempts}.",
                    code, attempt + 1, maxAttempts);
                await Task.Delay(TimeSpan.FromMilliseconds(40 * attempt), cancellationToken);
            }
            catch (DbUpdateConcurrencyException exception)
            {
                logger.LogWarning(exception, "Room join exhausted concurrency retries for room {RoomCode}.", code);
                return Results.Problem(
                    title: "Oda şu anda güncelleniyor.",
                    detail: "Katılım tamamlanamadı. Lütfen kısa bir süre sonra yeniden deneyin.",
                    statusCode: StatusCodes.Status409Conflict);
            }
        }

        throw new InvalidOperationException("Room join retry loop ended unexpectedly.");
    }

    private static async Task<IResult> GetSnapshotAsync(
        string code, HttpContext context, RoomApplicationService service, CancellationToken cancellationToken)
    {
        var guestId = await service.FindGuestSessionIdAsync(context.Request.Cookies[GuestCookieName], cancellationToken);
        if (guestId is null) return Results.Unauthorized();
        var result = await service.GetSnapshotAsync(code, guestId.Value, cancellationToken);
        return Results.Ok(result);
    }

    private static async Task<IResult> ResumeAsync(
        string code, HttpContext context, IServiceScopeFactory scopeFactory,
        ILogger<RoomApplicationService> logger, CancellationToken cancellationToken)
    {
        const int maxAttempts = 3;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<RoomApplicationService>();
            try
            {
                var guestId = await service.FindGuestSessionIdAsync(
                    context.Request.Cookies[GuestCookieName], cancellationToken);
                if (guestId is null) return Results.Unauthorized();
                var result = await service.ResumeAsync(code, guestId.Value, cancellationToken);
                return Results.Ok(result);
            }
            catch (DbUpdateConcurrencyException exception) when (attempt < maxAttempts)
            {
                logger.LogInformation(exception,
                    "Retrying room resume after a concurrent update for room {RoomCode}; attempt {Attempt} of {MaxAttempts}.",
                    code, attempt + 1, maxAttempts);
                await Task.Delay(TimeSpan.FromMilliseconds(40 * attempt), cancellationToken);
            }
            catch (DbUpdateConcurrencyException exception)
            {
                logger.LogWarning(exception, "Room resume exhausted concurrency retries for room {RoomCode}.", code);
                return Results.Problem(
                    title: "Oda şu anda güncelleniyor.",
                    detail: "Oda eşitlenemedi. Lütfen kısa bir süre sonra yeniden deneyin.",
                    statusCode: StatusCodes.Status409Conflict);
            }
        }

        throw new InvalidOperationException("Room resume retry loop ended unexpectedly.");
    }

    private static async Task<IResult> GetRejoinStatusAsync(
        string code, HttpContext context, RoomApplicationService service, CancellationToken cancellationToken)
    {
        var guestId = await service.FindGuestSessionIdAsync(context.Request.Cookies[GuestCookieName], cancellationToken);
        if (guestId is null) return Results.Unauthorized();
        var status = await service.GetRoomRejoinStatusAsync(code, guestId.Value, cancellationToken);
        return Results.Ok(new { status });
    }

    private static async Task<IResult> GetPuzzleSnapshotAsync(
        string code, HttpContext context, RoomApplicationService service, CancellationToken cancellationToken)
    {
        var guestId = await service.FindGuestSessionIdAsync(context.Request.Cookies[GuestCookieName], cancellationToken);
        if (guestId is null) return Results.Unauthorized();
        var result = await service.GetPuzzleSnapshotAsync(code, guestId.Value, cancellationToken);
        return Results.Ok(result);
    }

    private static async Task<IResult> RemoveMemberAsync(
        string code, Guid memberId, HttpContext context, RoomApplicationService service, CancellationToken cancellationToken)
    {
        var guestId = await service.FindGuestSessionIdAsync(context.Request.Cookies[GuestCookieName], cancellationToken);
        if (guestId is null) return Results.Unauthorized();
        var result = await service.RemoveDisconnectedMemberAsync(code, guestId.Value, memberId, cancellationToken);
        return Results.Ok(result);
    }

    public static void SetGuestCookie(HttpContext context, string token)
    {
        context.Items[TrafficLogItems.GuestTokenHash] = TrafficLogItems.HashGuestToken(token);
        var options = GuestCookieOptions;
        if (context.Request.IsHttps) context.Response.Cookies.Append(GuestCookieName, token, options);
        else
        {
            // Local HTTP development only. Production requests are HTTPS and use Secure cookies.
            context.Response.Cookies.Append(GuestCookieName, token, new CookieOptions
            {
                HttpOnly = options.HttpOnly, Secure = false, SameSite = options.SameSite,
                IsEssential = true, Path = "/", MaxAge = options.MaxAge
            });
        }
    }
}
