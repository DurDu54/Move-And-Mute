using System.Security.Cryptography;
using System.Text;
using MoveAndMute.Domain.Rooms;
using MoveAndMute.Application.Puzzle;
using MoveAndMute.Domain.Puzzle;

namespace MoveAndMute.Application.Rooms;

public sealed class RoomApplicationService(
    IRoomStore rooms,
    IGuestSessionStore sessions,
    IPuzzleStore puzzles,
    IRoomChatStore chat,
    TimeProvider timeProvider)
{
    private const string RoomCodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int ChatHistoryLimit = 100;

    public async Task<GuestSessionCredential> CreateGuestSessionAsync(CancellationToken cancellationToken)
    {
        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var session = new GuestSession(HashToken(rawToken), timeProvider.GetUtcNow());
        await sessions.AddAsync(session, cancellationToken);
        await sessions.SaveChangesAsync(cancellationToken);
        return new GuestSessionCredential(session.Id, rawToken);
    }

    public async Task<Guid?> FindGuestSessionIdAsync(string? rawToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken)) return null;
        var session = await sessions.FindByTokenHashAsync(HashToken(rawToken), cancellationToken);
        if (session is null) return null;
        session.MarkSeen(timeProvider.GetUtcNow());
        await sessions.SaveChangesAsync(cancellationToken);
        return session.Id;
    }

    public async Task<RoomMemberResult> CreateRoomAsync(
        CreateRoomCommand command, Guid ownerGuestSessionId, CancellationToken cancellationToken)
    {
        if (ownerGuestSessionId == Guid.Empty)
            throw new RoomRuleViolationException("Guest session is required.");
        if (command.ImagePreset is not ("forest" or "coast" or "garden"))
            throw new RoomRuleViolationException("Create the room before uploading its custom image.");

        PuzzleRoom room;
        do
        {
            room = PuzzleRoom.Create(CreateCode(), command.Name, command.Capacity, command.Visibility,
                command.Geometry, command.PieceCount, command.ShowPlacementGuides, command.ImagePreset,
                ownerGuestSessionId, command.OwnerDisplayName, timeProvider.GetUtcNow());
        } while (await rooms.CodeExistsAsync(room.Code, cancellationToken));

        await rooms.AddAsync(room, cancellationToken);
        var board = PuzzleBoard.Create(room.Id, command.Geometry, command.PieceCount, timeProvider.GetUtcNow());
        await puzzles.AddAsync(board, cancellationToken);
        await rooms.SaveChangesAsync(cancellationToken);
        var owner = room.FindMember(ownerGuestSessionId)!;
        return new RoomMemberResult(ToSnapshot(room), ToPuzzleSnapshot(board), owner.Id, true);
    }

    public async Task<RoomJoinAttemptResult> JoinAsync(string code, Guid guestSessionId, string displayName, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        if (room.NeedsOwnerApprovalToRejoin(guestSessionId))
        {
            room.RequestRoomRejoin(guestSessionId, timeProvider.GetUtcNow());
            await rooms.SaveChangesAsync(cancellationToken);
            return new RoomJoinAttemptResult("ApprovalPending", null, ToSnapshot(room));
        }
        var member = room.Join(guestSessionId, displayName, timeProvider.GetUtcNow());
        await rooms.SaveChangesAsync(cancellationToken);
        var board = await RequirePuzzleAsync(room.Id, cancellationToken);
        var snapshot = ToSnapshot(room);
        return new RoomJoinAttemptResult("Joined", new RoomMemberResult(snapshot, ToPuzzleSnapshot(board), member.Id, member.IsOwner), snapshot);
    }

    public async Task<string> GetRoomRejoinStatusAsync(string code, Guid guestSessionId, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        return room.GetRoomRejoinStatus(guestSessionId)?.ToString() ?? "None";
    }

    public async Task<RoomSnapshot> GetSnapshotAsync(string code, Guid guestSessionId, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        if (room.FindMember(guestSessionId) is null)
            throw new RoomRuleViolationException("This guest is not a member of the room.");
        return ToSnapshot(room);
    }

    public async Task<Guid> GetRoomIdForOwnerAsync(string code, Guid guestSessionId, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        if (room.FindMember(guestSessionId) is not { IsOwner: true, IsConnected: true })
            throw new RoomRuleViolationException("Only the connected room owner can manage puzzle images.");
        return room.Id;
    }

    public async Task<RoomMemberResult> ResumeAsync(string code, Guid guestSessionId, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        var member = room.Resume(guestSessionId, timeProvider.GetUtcNow());
        await rooms.SaveChangesAsync(cancellationToken);
        var board = await RequirePuzzleAsync(room.Id, cancellationToken);
        return new RoomMemberResult(ToSnapshot(room), ToPuzzleSnapshot(board), member.Id, member.IsOwner);
    }

    public async Task<PuzzleSnapshot> GetPuzzleSnapshotAsync(string code, Guid guestSessionId, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        if (room.FindMember(guestSessionId) is not { IsConnected: true })
            throw new RoomRuleViolationException("A connected room member is required.");
        var board = await RequirePuzzleAsync(room.Id, cancellationToken);
        return ToPuzzleSnapshot(board);
    }

    public async Task<IReadOnlyList<RoomChatMessageSnapshot>> GetChatHistoryAsync(
        string code, Guid guestSessionId, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        if (room.FindMember(guestSessionId) is not { IsConnected: true })
            throw new RoomRuleViolationException("A connected room member is required.");

        var messages = await chat.GetRecentAsync(room.Id, ChatHistoryLimit, cancellationToken);
        return messages.Select(ToChatSnapshot).ToArray();
    }

    public async Task<RoomChatMessageSnapshot> SendChatMessageAsync(
        string code, Guid guestSessionId, string content, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        var member = room.FindMember(guestSessionId) is { IsConnected: true } connectedMember
            ? connectedMember
            : throw new RoomRuleViolationException("A connected room member is required.");

        var message = RoomChatMessage.Create(room.Id, member.Id, guestSessionId, member.DisplayName,
            content, timeProvider.GetUtcNow());
        await chat.AddAsync(message, cancellationToken);
        await chat.SaveChangesAsync(cancellationToken);
        return ToChatSnapshot(message);
    }

    public async Task EnsurePieceCanBeDraggedAsync(
        string code, Guid guestSessionId, int pieceIndex, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        if (room.FindMember(guestSessionId) is not { IsConnected: true })
            throw new RoomRuleViolationException("A connected room member is required.");
        var board = await RequirePuzzleAsync(room.Id, cancellationToken);
        if (board.Pieces.SingleOrDefault(piece => piece.PieceIndex == pieceIndex) is not { IsPlaced: false })
            throw new PuzzleRuleViolationException("Puzzle piece is not available to drag.");
    }

    public async Task<PuzzleBoardDropResponse> DropPieceAsync(
        string code, Guid guestSessionId, int pieceIndex, double x, double y,
        CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        if (room.FindMember(guestSessionId) is not { IsConnected: true })
            throw new RoomRuleViolationException("A connected room member is required.");
        var board = await RequirePuzzleAsync(room.Id, cancellationToken);
        var drop = board.Drop(pieceIndex, x, y, timeProvider.GetUtcNow());
        await puzzles.SaveChangesAsync(cancellationToken);
        return new PuzzleBoardDropResponse(ToPuzzleSnapshot(board), drop);
    }

    public async Task<RoomSnapshot> DisconnectAsync(string code, Guid guestSessionId, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        if (room.FindMember(guestSessionId) is { IsConnected: true })
            room.Disconnect(guestSessionId, timeProvider.GetUtcNow());
        await rooms.SaveChangesAsync(cancellationToken);
        return ToSnapshot(room);
    }

    public async Task<RoomSnapshot> RemoveDisconnectedMemberAsync(
        string code, Guid ownerGuestSessionId, Guid memberId, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        room.RemoveDisconnectedMember(ownerGuestSessionId, memberId, timeProvider.GetUtcNow());
        await rooms.SaveChangesAsync(cancellationToken);
        return ToSnapshot(room);
    }

    public async Task<RoomSnapshot> KickMemberAsync(
        string code, Guid ownerGuestSessionId, Guid memberId, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        room.KickMember(ownerGuestSessionId, memberId, timeProvider.GetUtcNow());
        await rooms.SaveChangesAsync(cancellationToken);
        return ToSnapshot(room);
    }

    public async Task<RoomSnapshot> RequestVoiceJoinAsync(string code, Guid guestSessionId, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        room.RequestVoiceJoin(guestSessionId, timeProvider.GetUtcNow());
        await rooms.SaveChangesAsync(cancellationToken);
        return ToSnapshot(room);
    }

    public async Task<RoomSnapshot> LeaveVoiceAsync(string code, Guid guestSessionId, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        room.LeaveVoice(guestSessionId, timeProvider.GetUtcNow());
        await rooms.SaveChangesAsync(cancellationToken);
        return ToSnapshot(room);
    }

    public Task<RoomSnapshot> ApproveVoiceJoinAsync(string code, Guid ownerGuestSessionId, Guid memberId, CancellationToken cancellationToken) =>
        UpdateVoiceStatusAsync(code, ownerGuestSessionId, memberId, static (room, owner, id, now) => room.ApproveVoiceJoin(owner, id, now), cancellationToken);

    public Task<RoomSnapshot> RejectVoiceJoinAsync(string code, Guid ownerGuestSessionId, Guid memberId, CancellationToken cancellationToken) =>
        UpdateVoiceStatusAsync(code, ownerGuestSessionId, memberId, static (room, owner, id, now) => room.RejectVoiceJoin(owner, id, now), cancellationToken);

    public Task<RoomSnapshot> RemoveFromVoiceAsync(string code, Guid ownerGuestSessionId, Guid memberId, CancellationToken cancellationToken) =>
        UpdateVoiceStatusAsync(code, ownerGuestSessionId, memberId, static (room, owner, id, now) => room.RemoveFromVoice(owner, id, now), cancellationToken);

    public async Task<RoomSnapshot> ApproveRoomRejoinAsync(string code, Guid ownerGuestSessionId, Guid memberId, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        room.ApproveRoomRejoin(ownerGuestSessionId, memberId, timeProvider.GetUtcNow());
        await rooms.SaveChangesAsync(cancellationToken);
        return ToSnapshot(room);
    }

    public async Task<RoomSnapshot> RejectRoomRejoinAsync(string code, Guid ownerGuestSessionId, Guid memberId, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        room.RejectRoomRejoin(ownerGuestSessionId, memberId, timeProvider.GetUtcNow());
        await rooms.SaveChangesAsync(cancellationToken);
        return ToSnapshot(room);
    }

    public async Task<bool> IsApprovedVoicePairAsync(string code, Guid senderGuestSessionId, Guid targetMemberId, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        return room.IsApprovedVoicePair(senderGuestSessionId, targetMemberId);
    }

    public async Task<Guid> GetVoiceMemberGuestSessionIdAsync(string code, Guid memberId, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        return room.GetGuestSessionId(memberId);
    }

    public async Task<Guid> GetActiveMemberIdAsync(string code, Guid guestSessionId, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        return room.FindMember(guestSessionId) is { IsConnected: true } member
            ? member.Id
            : throw new RoomRuleViolationException("A connected room member is required.");
    }

    public async Task<Guid> GetRoomMemberGuestSessionIdAsync(string code, Guid memberId, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        return room.GetMemberGuestSessionId(memberId);
    }

    public async Task<RoomSnapshot> SetPieceTrayOpenAsync(
        string code, Guid ownerGuestSessionId, bool isOpen, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        room.SetPieceTrayOpen(ownerGuestSessionId, isOpen, timeProvider.GetUtcNow());
        await rooms.SaveChangesAsync(cancellationToken);
        return ToSnapshot(room);
    }

    public async Task<RoomSnapshot> UpdateNextPuzzleSettingsAsync(
        string code,
        Guid ownerGuestSessionId,
        PuzzleGeometry geometry,
        int pieceCount,
        bool showPlacementGuides,
        string imagePreset,
        CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        await ValidatePuzzleImageAsync(room.Id, imagePreset, cancellationToken);
        room.UpdateNextPuzzleSettings(ownerGuestSessionId, geometry, pieceCount, showPlacementGuides,
            imagePreset, timeProvider.GetUtcNow());
        await rooms.SaveChangesAsync(cancellationToken);
        return ToSnapshot(room);
    }

    public async Task<RoomMemberResult> StartNextPuzzleAsync(
        string code, Guid ownerGuestSessionId, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        await ValidatePuzzleImageAsync(room.Id, room.NextPuzzleImagePreset, cancellationToken);
        var now = timeProvider.GetUtcNow();
        var board = await RequirePuzzleAsync(room.Id, cancellationToken);
        room.StartNextPuzzle(ownerGuestSessionId, now);
        board.Reset(room.Geometry, room.PieceCount, now);
        await rooms.SaveChangesAsync(cancellationToken);
        var owner = room.FindMember(ownerGuestSessionId)!;
        return new RoomMemberResult(ToSnapshot(room), ToPuzzleSnapshot(board), owner.Id, true);
    }

    private async Task ValidatePuzzleImageAsync(Guid roomId, string imagePreset, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(imagePreset))
            throw new RoomRuleViolationException("A puzzle image is required.");
        imagePreset = imagePreset.Trim();
        if (imagePreset.StartsWith("upload-", StringComparison.Ordinal) &&
            !await rooms.PuzzleImageBelongsToRoomAsync(roomId, imagePreset, cancellationToken))
            throw new RoomRuleViolationException("The uploaded puzzle image is not available in this room.");
    }

    public async Task<RoomMemberResult> ConfigureAndStartPuzzleAsync(
        string code, Guid ownerGuestSessionId, PuzzleGeometry geometry, int pieceCount,
        bool showPlacementGuides, string imagePreset, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        await ValidatePuzzleImageAsync(room.Id, imagePreset, cancellationToken);
        var board = await RequirePuzzleAsync(room.Id, cancellationToken);
        var now = timeProvider.GetUtcNow();
        room.UpdateNextPuzzleSettings(ownerGuestSessionId, geometry, pieceCount, showPlacementGuides, imagePreset, now);
        room.StartNextPuzzle(ownerGuestSessionId, now);
        board.Reset(room.Geometry, room.PieceCount, now);
        await rooms.SaveChangesAsync(cancellationToken);
        var owner = room.FindMember(ownerGuestSessionId)!;
        return new RoomMemberResult(ToSnapshot(room), ToPuzzleSnapshot(board), owner.Id, true);
    }

    public async Task<IReadOnlyList<(string Code, RoomSnapshot Snapshot, RoomLifecycleChanges Changes)>> ProcessLifecycleAsync(
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var candidates = await rooms.FindLifecycleCandidatesAsync(now, cancellationToken);
        var changed = new List<(string, RoomSnapshot, RoomLifecycleChanges)>();
        foreach (var room in candidates)
        {
            var changes = room.ProcessLifecycle(now);
            if (changes.RemovedMemberIds.Count > 0 || changes.NewOwnerMemberId is not null || changes.EndedAtUtc is not null)
                changed.Add((room.Code, ToSnapshot(room), changes));
        }
        if (changed.Count > 0) await rooms.SaveChangesAsync(cancellationToken);
        return changed;
    }

    public async Task<int> RecoverConnectionsAfterRestartAsync(CancellationToken cancellationToken)
    {
        var roomsWithConnections = await rooms.FindRoomsWithConnectedMembersAsync(cancellationToken);
        var now = timeProvider.GetUtcNow();
        var recovered = 0;
        foreach (var room in roomsWithConnections)
            recovered += room.RecoverConnectionsAfterRestart(now);
        if (recovered > 0) await rooms.SaveChangesAsync(cancellationToken);
        return recovered;
    }

    private async Task<PuzzleRoom> RequireRoomAsync(string code, CancellationToken cancellationToken) =>
        await rooms.FindByCodeAsync(code.Trim().ToUpperInvariant(), cancellationToken)
        ?? throw new KeyNotFoundException("Room was not found.");

    private async Task<RoomSnapshot> UpdateVoiceStatusAsync(
        string code, Guid ownerGuestSessionId, Guid memberId,
        Action<PuzzleRoom, Guid, Guid, DateTimeOffset> update, CancellationToken cancellationToken)
    {
        var room = await RequireRoomAsync(code, cancellationToken);
        update(room, ownerGuestSessionId, memberId, timeProvider.GetUtcNow());
        await rooms.SaveChangesAsync(cancellationToken);
        return ToSnapshot(room);
    }

    private async Task<PuzzleBoard> RequirePuzzleAsync(Guid roomId, CancellationToken cancellationToken)
    {
        var board = await puzzles.FindByRoomIdAsync(roomId, cancellationToken)
            ?? throw new InvalidOperationException("Puzzle board was not found for this room.");
        if (board.EnsureWorldLayout()) await puzzles.SaveChangesAsync(cancellationToken);
        return board;
    }

    public static RoomSnapshot ToSnapshot(PuzzleRoom room) => new(
        room.Code, room.Name, room.Capacity, room.Visibility, room.Geometry, room.PieceCount,
        room.ShowPlacementGuides, room.IsPieceTrayOpen, room.ImagePreset, room.NextPuzzleGeometry,
        room.NextPuzzlePieceCount, room.NextPuzzleShowPlacementGuides, room.NextPuzzleImagePreset,
        room.CreatedAtUtc, room.OwnerHandoffDueAtUtc,
        room.Members.Where(member => !member.IsRemoved)
            .OrderBy(member => member.JoinedAtUtc)
            .Select(member => new RoomMemberSnapshot(member.Id, member.DisplayName, member.JoinedAtUtc,
                member.IsConnected, member.IsOwner, member.SeatReservedUntilUtc, member.VoiceStatus)).ToArray(),
        room.Members.Where(member => member.WasKickedFromRoom && member.RejoinStatus == RoomRejoinStatus.PendingApproval)
            .OrderBy(member => member.RejoinRequestedAtUtc)
            .Select(member => new PendingRoomRejoinSnapshot(member.Id, member.DisplayName, member.RejoinRequestedAtUtc ?? member.RemovedAtUtc ?? member.JoinedAtUtc)).ToArray());

    public static PuzzleSnapshot ToPuzzleSnapshot(PuzzleBoard board) => new(
        board.Geometry, board.GeometrySeed, board.BoardX, board.BoardY, board.BoardWidth, board.BoardHeight,
        board.PieceCount, board.PlacedCount, board.StateVersion,
        board.CreatedAtUtc, board.CompletedAtUtc,
        board.Pieces.OrderBy(piece => piece.PieceIndex)
            .Select(piece => new PuzzlePieceSnapshot(piece.PieceIndex, piece.ImageSlot, piece.Path, piece.OriginX,
                piece.OriginY, piece.X, piece.Y, piece.IsOnBoard, piece.IsPlaced))
            .ToArray());

    private static RoomChatMessageSnapshot ToChatSnapshot(RoomChatMessage message) => new(
        message.Id, message.SenderMemberId, message.DisplayName, message.Content, message.CreatedAtUtc);

    private static string CreateCode()
    {
        Span<byte> bytes = stackalloc byte[6];
        RandomNumberGenerator.Fill(bytes);
        return string.Create(6, bytes.ToArray(), (chars, data) =>
        {
            for (var i = 0; i < chars.Length; i++) chars[i] = RoomCodeAlphabet[data[i] % RoomCodeAlphabet.Length];
        });
    }

    private static string HashToken(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)))
        .ToLowerInvariant();
}
