using MoveAndMute.Domain.Puzzle;
using MoveAndMute.Domain.Rooms;

namespace MoveAndMute.Application.Puzzle;

public sealed record PuzzlePieceSnapshot(
    int PieceIndex, int ImageSlot, string Path, double OriginX, double OriginY,
    double X, double Y, bool IsOnBoard, bool IsPlaced);

public sealed record PuzzleSnapshot(
    PuzzleGeometry Geometry,
    int GeometrySeed,
    double BoardX,
    double BoardY,
    double BoardWidth,
    double BoardHeight,
    int PieceCount,
    int PlacedCount,
    long StateVersion,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    IReadOnlyList<PuzzlePieceSnapshot> Pieces);

public interface IPuzzleStore
{
    Task<PuzzleBoard?> FindByRoomIdAsync(Guid roomId, CancellationToken cancellationToken);
    Task<PuzzleBoard?> FindSnapshotByRoomIdAsync(Guid roomId, CancellationToken cancellationToken);
    Task AddAsync(PuzzleBoard board, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public sealed record PuzzleBoardDropResponse(PuzzleSnapshot Snapshot, PuzzleDropResult Drop);
