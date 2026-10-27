using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using MoveAndMute.Api.Rooms;
using MoveAndMute.Application.Puzzle;
using MoveAndMute.Application.Rooms;
using MoveAndMute.Domain.Puzzle;
using MoveAndMute.Domain.Rooms;
using System.Security.Cryptography;
using System.Text;

namespace MoveAndMute.Api.Hubs;

// Transport boundary only. Room membership and puzzle rules belong in Application/Domain.
public sealed class PuzzleRoomHub(
    RoomApplicationService rooms,
    RoomConnectionTracker connections,
    PuzzleDragCoordinator drags,
    IConfiguration configuration,
    TimeProvider timeProvider,
    ILogger<PuzzleRoomHub> logger,
    IServiceScopeFactory scopeFactory) : Hub
{
    public static string GroupName(string code) => $"room:{code.ToUpperInvariant()}";

    public async Task<RoomMemberResult> JoinRoom(string code)
    {
        if (Context.Items.ContainsKey("roomCode"))
            throw new HubException("A SignalR connection can join only one room.");
        var token = Context.GetHttpContext()?.Request.Cookies[RoomEndpoints.GuestCookieName];
        var guestId = await rooms.FindGuestSessionIdAsync(token, Context.ConnectionAborted);
        if (guestId is null) throw new HubException("Guest session is missing. Join through the room API first.");
        RoomMemberResult result = default!;
        const int maxAttempts = 3;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            // The room page resumes over HTTP and then joins this hub. A refresh can
            // overlap those writes, so reload the aggregate in a fresh DbContext and retry.
            await using var scope = scopeFactory.CreateAsyncScope();
            var roomService = scope.ServiceProvider.GetRequiredService<RoomApplicationService>();
            try
            {
                result = await roomService.ResumeAsync(code, guestId.Value, Context.ConnectionAborted);
                break;
            }
            catch (DbUpdateConcurrencyException exception) when (attempt < maxAttempts)
            {
                logger.LogInformation(exception,
                    "Retrying room resume after a concurrent update for room {RoomCode}; attempt {Attempt} of {MaxAttempts}.",
                    code, attempt + 1, maxAttempts);
                await Task.Delay(TimeSpan.FromMilliseconds(40 * attempt), Context.ConnectionAborted);
            }
            catch (DbUpdateConcurrencyException exception)
            {
                logger.LogWarning(exception, "Room resume exhausted concurrency retries for room {RoomCode}.", code);
                throw new HubException("Oda eşitlenirken kısa süreli bir çakışma oldu. Yeniden bağlanmayı deneyin.");
            }
        }
        var normalizedCode = code.Trim().ToUpperInvariant();
        Context.Items["roomCode"] = normalizedCode;
        Context.Items["guestId"] = guestId.Value;
        connections.Add(normalizedCode, guestId.Value, Context.ConnectionId);
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(normalizedCode), Context.ConnectionAborted);
        await Clients.Group(GroupName(normalizedCode)).SendAsync("RoomUpdated", result.Room, Context.ConnectionAborted);
        await Clients.Group(GroupName(normalizedCode)).SendAsync("PuzzleSnapshot", result.Puzzle, Context.ConnectionAborted);
        return result;
    }

    public async Task<IReadOnlyList<RoomChatMessageSnapshot>> GetChatHistory()
    {
        var (code, guestId) = RequireRoomMember();
        try
        {
            return await rooms.GetChatHistoryAsync(code, guestId, Context.ConnectionAborted);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Failed to load chat history for room {RoomCode}.", code);
            throw;
        }
    }

    public async Task SendChatMessage(string content)
    {
        var (code, guestId) = RequireRoomMember();
        try
        {
            var message = await rooms.SendChatMessageAsync(code, guestId, content, Context.ConnectionAborted);
            await Clients.Group(GroupName(code)).SendAsync("ChatMessageReceived", message, Context.ConnectionAborted);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Failed to send chat message for room {RoomCode}.", code);
            throw;
        }
    }

    public async Task<Guid> BeginPieceDrag(int pieceIndex)
    {
        var (code, guestId) = RequireRoomMember();
        await rooms.EnsurePieceCanBeDraggedAsync(code, guestId, pieceIndex, Context.ConnectionAborted);
        var operationId = drags.TryBegin(code, pieceIndex, guestId, Context.ConnectionId);
        if (operationId is null) throw new HubException("This piece is already being moved by another player.");
        await Clients.OthersInGroup(GroupName(code)).SendAsync("PieceDragStarted",
            new { pieceIndex, operationId }, Context.ConnectionAborted);
        return operationId.Value;
    }

    public async Task<RoomSnapshot> SetPieceTrayOpen(bool isOpen)
    {
        var (code, guestId) = RequireRoomMember();
        var snapshot = await rooms.SetPieceTrayOpenAsync(code, guestId, isOpen, Context.ConnectionAborted);
        await Clients.Group(GroupName(code)).SendAsync("RoomUpdated", snapshot, Context.ConnectionAborted);
        return snapshot;
    }

    public async Task<RoomSnapshot> UpdateNextPuzzleSettings(
        PuzzleGeometry geometry, int pieceCount, bool showPlacementGuides, string imagePreset)
    {
        var (code, guestId) = RequireRoomMember();
        var snapshot = await rooms.UpdateNextPuzzleSettingsAsync(code, guestId, geometry, pieceCount,
            showPlacementGuides, imagePreset, Context.ConnectionAborted);
        await Clients.Group(GroupName(code)).SendAsync("RoomUpdated", snapshot, Context.ConnectionAborted);
        return snapshot;
    }

    public async Task<RoomMemberResult> StartNextPuzzle()
    {
        var (code, guestId) = RequireRoomMember();
        var result = await rooms.StartNextPuzzleAsync(code, guestId, Context.ConnectionAborted);
        await Clients.Group(GroupName(code)).SendAsync("RoomUpdated", result.Room, Context.ConnectionAborted);
        await Clients.Group(GroupName(code)).SendAsync("PuzzleSnapshot", result.Puzzle, Context.ConnectionAborted);
        return result;
    }

    public async Task<RoomSnapshot> RequestVoiceJoin()
    {
        var (code, guestId) = RequireRoomMember();
        var snapshot = await rooms.RequestVoiceJoinAsync(code, guestId, Context.ConnectionAborted);
        await Clients.Group(GroupName(code)).SendAsync("RoomUpdated", snapshot, Context.ConnectionAborted);
        return snapshot;
    }

    public async Task<RoomSnapshot> LeaveVoice()
    {
        var (code, guestId) = RequireRoomMember();
        var snapshot = await rooms.LeaveVoiceAsync(code, guestId, Context.ConnectionAborted);
        await Clients.Group(GroupName(code)).SendAsync("RoomUpdated", snapshot, Context.ConnectionAborted);
        return snapshot;
    }

    public async Task<RoomSnapshot> ApproveVoiceJoin(Guid memberId)
    {
        var (code, guestId) = RequireRoomMember();
        var snapshot = await rooms.ApproveVoiceJoinAsync(code, guestId, memberId, Context.ConnectionAborted);
        await Clients.Group(GroupName(code)).SendAsync("RoomUpdated", snapshot, Context.ConnectionAborted);
        return snapshot;
    }

    public async Task<RoomSnapshot> RejectVoiceJoin(Guid memberId)
    {
        var (code, guestId) = RequireRoomMember();
        var snapshot = await rooms.RejectVoiceJoinAsync(code, guestId, memberId, Context.ConnectionAborted);
        await Clients.Group(GroupName(code)).SendAsync("RoomUpdated", snapshot, Context.ConnectionAborted);
        return snapshot;
    }

    public async Task<RoomSnapshot> KickFromVoice(Guid memberId)
    {
        var (code, guestId) = RequireRoomMember();
        var targetGuestId = await rooms.GetRoomMemberGuestSessionIdAsync(code, memberId, Context.ConnectionAborted);
        var snapshot = await rooms.RemoveFromVoiceAsync(code, guestId, memberId, Context.ConnectionAborted);
        var targetConnections = connections.GetConnections(code, targetGuestId);
        await Clients.Clients(targetConnections).SendAsync("VoiceRemoved", Context.ConnectionAborted);
        await Clients.Group(GroupName(code)).SendAsync("RoomUpdated", snapshot, Context.ConnectionAborted);
        return snapshot;
    }

    public async Task<RoomSnapshot> KickMember(Guid memberId)
    {
        var (code, guestId) = RequireRoomMember();
        var targetGuestId = await rooms.GetRoomMemberGuestSessionIdAsync(code, memberId, Context.ConnectionAborted);
        var snapshot = await rooms.KickMemberAsync(code, guestId, memberId, Context.ConnectionAborted);
        var targetConnections = connections.RemoveAll(code, targetGuestId);
        await Clients.Clients(targetConnections).SendAsync("RoomRemoved", Context.ConnectionAborted);
        foreach (var id in targetConnections)
            await Groups.RemoveFromGroupAsync(id, GroupName(code), Context.ConnectionAborted);
        await Clients.Group(GroupName(code)).SendAsync("RoomUpdated", snapshot, Context.ConnectionAborted);
        return snapshot;
    }

    public async Task<RoomSnapshot> ApproveRoomRejoin(Guid memberId)
    {
        var (code, guestId) = RequireRoomMember();
        var snapshot = await rooms.ApproveRoomRejoinAsync(code, guestId, memberId, Context.ConnectionAborted);
        await Clients.Group(GroupName(code)).SendAsync("RoomUpdated", snapshot, Context.ConnectionAborted);
        return snapshot;
    }

    public async Task<RoomSnapshot> RejectRoomRejoin(Guid memberId)
    {
        var (code, guestId) = RequireRoomMember();
        var snapshot = await rooms.RejectRoomRejoinAsync(code, guestId, memberId, Context.ConnectionAborted);
        await Clients.Group(GroupName(code)).SendAsync("RoomUpdated", snapshot, Context.ConnectionAborted);
        return snapshot;
    }

    public async Task<bool> SendVoiceSignal(Guid targetMemberId, string type, string payload)
    {
        if (type is not ("offer" or "answer" or "ice" or "renegotiate") ||
            string.IsNullOrWhiteSpace(payload) || payload.Length > 24000)
            throw new HubException("Voice signal is invalid.");
        var (code, guestId) = RequireRoomMember();
        if (!await rooms.IsApprovedVoicePairAsync(code, guestId, targetMemberId, Context.ConnectionAborted))
            throw new HubException("Both players must be approved for voice chat.");
        var senderMemberId = await rooms.GetActiveMemberIdAsync(code, guestId, Context.ConnectionAborted);
        var targetGuestId = await rooms.GetVoiceMemberGuestSessionIdAsync(code, targetMemberId, Context.ConnectionAborted);
        var targetConnections = connections.GetConnections(code, targetGuestId);
        logger.LogDebug("Voice {SignalType} signal in room {RoomCode}; active target connections: {ConnectionCount}.",
            type, code, targetConnections.Count);
        if (targetConnections.Count == 0) return false;
        await Clients.Clients(targetConnections).SendAsync(
            "VoiceSignalReceived", senderMemberId, type, payload, Context.ConnectionAborted);
        return true;
    }

    public IReadOnlyList<VoiceIceServerSnapshot> GetVoiceIceServers()
    {
        var (code, _) = RequireRoomMember();
        var servers = configuration.GetSection("Voice:IceServers").Get<List<VoiceIceServerSnapshot>>() ?? [];
        var turnUrls = configuration.GetSection("Voice:Turn:Urls").Get<string[]>() ?? [];
        var sharedSecret = configuration["Voice:Turn:SharedSecret"];
        if (turnUrls.Length == 0 || string.IsNullOrWhiteSpace(sharedSecret))
        {
            logger.LogDebug("Providing {IceServerCount} voice ICE server(s) for room {RoomCode}.", servers.Count, code);
            return servers;
        }

        var username = $"{timeProvider.GetUtcNow().AddHours(4).ToUnixTimeSeconds()}:{Guid.NewGuid():N}";
        using var hmac = new HMACSHA1(Encoding.UTF8.GetBytes(sharedSecret));
        var credential = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(username)));
        servers.Add(new VoiceIceServerSnapshot(turnUrls, username, credential));
        logger.LogDebug("Providing {IceServerCount} voice ICE server(s) for room {RoomCode}.", servers.Count, code);
        return servers;
    }

    public async Task<bool> UpdatePieceDrag(int pieceIndex, Guid operationId, double x, double y, bool isOnBoard)
    {
        if (double.IsNaN(x) || double.IsInfinity(x) || double.IsNaN(y) || double.IsInfinity(y) ||
            x is < -1380 or > 2760 || y is < -760 or > 1520)
            throw new HubException("Piece coordinates are outside the allowed range.");

        var (code, guestId) = RequireRoomMember();
        var update = drags.TryUpdate(code, pieceIndex, operationId, guestId, Context.ConnectionId);
        if (update is null) return false;
        await Clients.OthersInGroup(GroupName(code)).SendAsync("PieceDragUpdated",
            new { pieceIndex, x, y, isOnBoard, sequence = update.Sequence }, Context.ConnectionAborted);
        return true;
    }

    public async Task<PuzzleDropResult> EndPieceDrag(
        int pieceIndex, Guid operationId, double x, double y, bool isOnBoard)
    {
        var (code, guestId) = RequireRoomMember();
        if (!drags.TryBeginCompletion(code, pieceIndex, operationId, guestId, Context.ConnectionId))
            throw new HubException("The piece drag expired or is no longer owned by this connection.");

        try
        {
            var response = await rooms.DropPieceAsync(code, guestId, pieceIndex, x, y, Context.ConnectionAborted);
            drags.Release(code, pieceIndex, operationId, Context.ConnectionId);
            await Clients.Group(GroupName(code)).SendAsync("PuzzlePieceDropped", response.Drop, Context.ConnectionAborted);
            if (response.Drop.CompletedAtUtc is not null)
                await Clients.Group(GroupName(code)).SendAsync("PuzzleCompleted", response.Snapshot, Context.ConnectionAborted);
            return response.Drop;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            drags.Release(code, pieceIndex, operationId, Context.ConnectionId);
            var snapshot = await rooms.GetPuzzleSnapshotAsync(code, guestId, CancellationToken.None);
            await Clients.Caller.SendAsync("PuzzleSnapshot", snapshot, CancellationToken.None);
            throw new HubException("The move was not accepted. The puzzle state has been refreshed.");
        }
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (Context.Items["roomCode"] is string code && Context.Items["guestId"] is Guid guestId)
        {
            foreach (var pieceIndex in drags.ReleaseConnection(code, Context.ConnectionId))
                await Clients.OthersInGroup(GroupName(code)).SendAsync("PieceDragCanceled", new { pieceIndex });
            if (connections.Remove(code, guestId, Context.ConnectionId))
            {
                var snapshot = await rooms.DisconnectAsync(code, guestId, CancellationToken.None);
                await Clients.Group(GroupName(code)).SendAsync("RoomUpdated", snapshot);
            }
        }
        await base.OnDisconnectedAsync(exception);
    }

    private (string RoomCode, Guid GuestSessionId) RequireRoomMember() =>
        Context.Items["roomCode"] is string code && Context.Items["guestId"] is Guid guestId
            ? (code, guestId)
            : throw new HubException("Join a room before sending puzzle actions.");
}
