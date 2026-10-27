using Microsoft.EntityFrameworkCore;
using MoveAndMute.Application.Rooms;
using MoveAndMute.Domain.Rooms;
using MoveAndMute.Application.Puzzle;
using MoveAndMute.Domain.Puzzle;

namespace MoveAndMute.Infrastructure.Persistence;

internal sealed class EfRoomStore(MoveAndMuteDbContext db) : IRoomStore
{
    public Task<PuzzleRoom?> FindByCodeAsync(string code, CancellationToken cancellationToken) =>
        db.PuzzleRooms.Include(room => room.Members).SingleOrDefaultAsync(room => room.Code == code, cancellationToken);

    public Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken) =>
        db.PuzzleRooms.AnyAsync(room => room.Code == code, cancellationToken);

    public Task<bool> PuzzleImageBelongsToRoomAsync(Guid roomId, string imagePreset, CancellationToken cancellationToken)
    {
        if (!imagePreset.StartsWith("upload-", StringComparison.Ordinal) || imagePreset.Length is not (43 or 44) ||
            !Guid.TryParseExact(imagePreset.AsSpan(7, 32), "N", out var assetId))
            return Task.FromResult(false);
        var contentType = imagePreset[39..] switch
        {
            "-jpg" => "image/jpeg", "-png" => "image/png", "-webp" => "image/webp", _ => string.Empty
        };
        return db.PuzzleImageAssets.AnyAsync(asset => asset.Id == assetId && asset.RoomId == roomId &&
            asset.ContentType == contentType, cancellationToken);
    }

    public async Task AddAsync(PuzzleRoom room, CancellationToken cancellationToken) =>
        await db.PuzzleRooms.AddAsync(room, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    public async Task<IReadOnlyList<PuzzleRoom>> FindLifecycleCandidatesAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
        await db.PuzzleRooms.Include(room => room.Members)
            .Where(room => room.EndedAtUtc == null &&
                (room.OwnerHandoffDueAtUtc <= now || room.Members.Any(member => member.SeatReservedUntilUtc <= now)))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PuzzleRoom>> FindRoomsWithConnectedMembersAsync(CancellationToken cancellationToken) =>
        await db.PuzzleRooms.Include(room => room.Members)
            .Where(room => room.EndedAtUtc == null && room.Members.Any(member =>
                member.DisconnectedAtUtc == null && member.RemovedAtUtc == null))
            .ToListAsync(cancellationToken);
}

internal sealed class EfGuestSessionStore(MoveAndMuteDbContext db) : IGuestSessionStore
{
    public Task<GuestSession?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        db.GuestSessions.SingleOrDefaultAsync(session => session.TokenHash == tokenHash, cancellationToken);

    public async Task AddAsync(GuestSession session, CancellationToken cancellationToken) =>
        await db.GuestSessions.AddAsync(session, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}

internal sealed class EfRoomChatStore(MoveAndMuteDbContext db) : IRoomChatStore
{
    public async Task<IReadOnlyList<RoomChatMessage>> GetRecentAsync(Guid roomId, int limit, CancellationToken cancellationToken) =>
        await db.RoomChatMessages.AsNoTracking()
            .Where(message => message.RoomId == roomId)
            .OrderByDescending(message => message.CreatedAtUtc)
            .ThenByDescending(message => message.Id)
            .Take(limit)
            .OrderBy(message => message.CreatedAtUtc)
            .ThenBy(message => message.Id)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(RoomChatMessage message, CancellationToken cancellationToken) =>
        await db.RoomChatMessages.AddAsync(message, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}

internal sealed class EfPuzzleStore(MoveAndMuteDbContext db) : IPuzzleStore
{
    public Task<PuzzleBoard?> FindByRoomIdAsync(Guid roomId, CancellationToken cancellationToken) =>
        db.PuzzleBoards.Include(board => board.Pieces).SingleOrDefaultAsync(board => board.RoomId == roomId, cancellationToken);

    public Task<PuzzleBoard?> FindSnapshotByRoomIdAsync(Guid roomId, CancellationToken cancellationToken) =>
        db.PuzzleBoards.AsNoTracking().Include(board => board.Pieces)
            .SingleOrDefaultAsync(board => board.RoomId == roomId, cancellationToken);

    public async Task AddAsync(PuzzleBoard board, CancellationToken cancellationToken) =>
        await db.PuzzleBoards.AddAsync(board, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
