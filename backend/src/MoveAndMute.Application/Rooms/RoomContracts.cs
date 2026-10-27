using MoveAndMute.Domain.Rooms;
using MoveAndMute.Application.Puzzle;

namespace MoveAndMute.Application.Rooms;

public sealed record CreateRoomCommand(
    string Name,
    int Capacity,
    RoomVisibility Visibility,
    PuzzleGeometry Geometry,
    int PieceCount,
    bool ShowPlacementGuides,
    string ImagePreset,
    string OwnerDisplayName);

public sealed record RoomSnapshot(
    string Code,
    string Name,
    int Capacity,
    RoomVisibility Visibility,
    PuzzleGeometry Geometry,
    int PieceCount,
    bool ShowPlacementGuides,
    bool IsPieceTrayOpen,
    string ImagePreset,
    PuzzleGeometry NextPuzzleGeometry,
    int NextPuzzlePieceCount,
    bool NextPuzzleShowPlacementGuides,
    string NextPuzzleImagePreset,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? OwnerHandoffDueAtUtc,
    IReadOnlyList<RoomMemberSnapshot> Members,
    IReadOnlyList<PendingRoomRejoinSnapshot> PendingRoomRejoins);

public sealed record RoomMemberSnapshot(
    Guid Id,
    string DisplayName,
    DateTimeOffset JoinedAtUtc,
    bool IsConnected,
    bool IsOwner,
    DateTimeOffset? SeatReservedUntilUtc,
    VoiceJoinStatus VoiceStatus);

public sealed record PendingRoomRejoinSnapshot(Guid MemberId, string DisplayName, DateTimeOffset RequestedAtUtc);

public sealed record RoomJoinAttemptResult(string Status, RoomMemberResult? Result, RoomSnapshot? Room);

public sealed record VoiceSignal(Guid TargetMemberId, string Type, string Payload);

public sealed record VoiceIceServerSnapshot(IReadOnlyList<string> Urls, string? Username, string? Credential);

public sealed record RoomMemberResult(RoomSnapshot Room, PuzzleSnapshot Puzzle, Guid MemberId, bool IsOwner);

public sealed record RoomChatMessageSnapshot(
    Guid Id,
    Guid SenderMemberId,
    string DisplayName,
    string Content,
    DateTimeOffset CreatedAtUtc);

public interface IRoomStore
{
    Task<PuzzleRoom?> FindByCodeAsync(string code, CancellationToken cancellationToken);
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken);
    Task<bool> PuzzleImageBelongsToRoomAsync(Guid roomId, string imagePreset, CancellationToken cancellationToken);
    Task AddAsync(PuzzleRoom room, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<PuzzleRoom>> FindLifecycleCandidatesAsync(DateTimeOffset now, CancellationToken cancellationToken);
    Task<IReadOnlyList<PuzzleRoom>> FindRoomsWithConnectedMembersAsync(CancellationToken cancellationToken);
}

public interface IGuestSessionStore
{
    Task<GuestSession?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken);
    Task AddAsync(GuestSession session, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IRoomChatStore
{
    Task<IReadOnlyList<RoomChatMessage>> GetRecentAsync(Guid roomId, int limit, CancellationToken cancellationToken);
    Task AddAsync(RoomChatMessage message, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public sealed record GuestSessionCredential(Guid GuestSessionId, string RawToken);
