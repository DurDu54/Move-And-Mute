using MoveAndMute.Domain.Rooms;
using System.Security.Cryptography;

namespace MoveAndMute.Domain.Puzzle;

public sealed class PuzzleBoard
{
    private static readonly IReadOnlyDictionary<int, (int Columns, int Rows)> FullGridSizes = new Dictionary<int, (int, int)>
    {
        [48] = (8, 6),
        [96] = (12, 8),
        [192] = (16, 12),
        [384] = (24, 16)
    };
    private readonly List<PuzzlePieceState> _pieces = [];

    private PuzzleBoard() { }

    private PuzzleBoard(Guid roomId, PuzzleGeometry geometry, int pieceCount, DateTimeOffset now)
    {
        if (roomId == Guid.Empty) throw new ArgumentException("Room ID is required.", nameof(roomId));
        if (pieceCount is not (48 or 96 or 192 or 384)) throw new PuzzleRuleViolationException("Piece count is not supported.");
        if (!Enum.IsDefined(geometry)) throw new PuzzleRuleViolationException("Puzzle geometry is invalid.");

        RoomId = roomId;
        Geometry = geometry;
        GeometrySeed = RandomNumberGenerator.GetInt32(int.MaxValue);
        PieceCount = pieceCount;
        BoardX = PuzzlePieceLayoutFactory.BoardX;
        BoardY = PuzzlePieceLayoutFactory.BoardY;
        BoardWidth = PuzzlePieceLayoutFactory.BoardWidth;
        BoardHeight = PuzzlePieceLayoutFactory.BoardHeight;
        CreatedAtUtc = now;
        StateVersion = 1;

        var targetSlots = Shuffle(Enumerable.Range(0, pieceCount).ToArray());
        var layouts = PuzzlePieceLayoutFactory.Create(geometry, pieceCount, GeometrySeed);
        for (var pieceIndex = 0; pieceIndex < pieceCount; pieceIndex++)
        {
            var imageSlot = targetSlots[pieceIndex];
            var layout = layouts[imageSlot];
            var (x, y) = PuzzlePieceLayoutFactory.Scatter(pieceIndex, PieceCount, GeometrySeed);
            _pieces.Add(PuzzlePieceState.Create(pieceIndex, imageSlot, layout, x, y));
        }
    }

    public Guid RoomId { get; private set; }
    public PuzzleGeometry Geometry { get; private set; }
    public int GeometrySeed { get; private set; }
    public int PieceCount { get; private set; }
    public double BoardX { get; private set; }
    public double BoardY { get; private set; }
    public double BoardWidth { get; private set; }
    public double BoardHeight { get; private set; }
    public int PlacedCount { get; private set; }
    public long StateVersion { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public IReadOnlyCollection<PuzzlePieceState> Pieces => _pieces;
    public bool IsComplete => PlacedCount == PieceCount;

    public static PuzzleBoard Create(Guid roomId, PuzzleGeometry geometry, int pieceCount, DateTimeOffset now) =>
        new(roomId, geometry, pieceCount, now);

    public void Reset(PuzzleGeometry geometry, int pieceCount, DateTimeOffset now)
    {
        if (pieceCount is not (48 or 96 or 192 or 384)) throw new PuzzleRuleViolationException("Piece count is not supported.");
        if (!Enum.IsDefined(geometry)) throw new PuzzleRuleViolationException("Puzzle geometry is invalid.");

        Geometry = geometry;
        PieceCount = pieceCount;
        BoardX = PuzzlePieceLayoutFactory.BoardX;
        BoardY = PuzzlePieceLayoutFactory.BoardY;
        BoardWidth = PuzzlePieceLayoutFactory.BoardWidth;
        BoardHeight = PuzzlePieceLayoutFactory.BoardHeight;
        GeometrySeed = RandomNumberGenerator.GetInt32(int.MaxValue);
        PlacedCount = 0;
        CompletedAtUtc = null;
        CreatedAtUtc = now;
        StateVersion++;

        var targetSlots = Shuffle(Enumerable.Range(0, pieceCount).ToArray());
        var layouts = PuzzlePieceLayoutFactory.Create(geometry, pieceCount, GeometrySeed);

        while (_pieces.Count > pieceCount)
            _pieces.RemoveAt(_pieces.Count - 1);

        for (var pieceIndex = _pieces.Count; pieceIndex < pieceCount; pieceIndex++)
        {
            var imageSlot = targetSlots[pieceIndex];
            var layout = layouts[imageSlot];
            var (x, y) = PuzzlePieceLayoutFactory.Scatter(pieceIndex, PieceCount, GeometrySeed);
            _pieces.Add(PuzzlePieceState.Create(pieceIndex, imageSlot, layout, x, y));
        }

        foreach (var piece in _pieces)
        {
            var imageSlot = targetSlots[piece.PieceIndex];
            var layout = layouts[imageSlot];
            var (x, y) = PuzzlePieceLayoutFactory.Scatter(piece.PieceIndex, PieceCount, GeometrySeed);
            piece.Reset(imageSlot, layout, x, y);
        }
    }

    public bool EnsureWorldLayout()
    {
        if (_pieces.Count != PieceCount) return false;
        if (_pieces.All(piece => !string.IsNullOrEmpty(piece.Path))) return false;

        var layouts = PuzzlePieceLayoutFactory.Create(Geometry, PieceCount, GeometrySeed);
        foreach (var piece in _pieces)
        {
            var layout = layouts[piece.ImageSlot];
            double x;
            double y;
            if (piece.IsPlaced)
            {
                x = BoardX + layout.OriginX;
                y = BoardY + layout.OriginY;
            }
            else if (piece.IsOnBoard)
            {
                x = BoardX + piece.X * BoardWidth;
                y = BoardY + piece.Y * BoardHeight;
            }
            else
            {
                (x, y) = PuzzlePieceLayoutFactory.Scatter(piece.PieceIndex, PieceCount, GeometrySeed);
            }
            piece.UpdateLayout(layout, x, y);
        }
        return true;
    }

    public PuzzleDropResult Drop(int pieceIndex, double x, double y, DateTimeOffset now)
    {
        if (IsComplete) throw new PuzzleRuleViolationException("This puzzle is already complete.");
        if (double.IsNaN(x) || double.IsInfinity(x) || double.IsNaN(y) || double.IsInfinity(y))
            throw new PuzzleRuleViolationException("Piece coordinates are invalid.");

        var piece = _pieces.SingleOrDefault(candidate => candidate.PieceIndex == pieceIndex)
            ?? throw new PuzzleRuleViolationException("Puzzle piece was not found.");
        if (piece.IsPlaced) throw new PuzzleRuleViolationException("A placed piece cannot be moved.");
        x = Math.Clamp(x, -PuzzlePieceLayoutFactory.TableWidth, PuzzlePieceLayoutFactory.TableWidth * 2);
        y = Math.Clamp(y, -PuzzlePieceLayoutFactory.TableHeight, PuzzlePieceLayoutFactory.TableHeight * 2);
        var onBoard = x >= BoardX && x <= BoardX + BoardWidth && y >= BoardY && y <= BoardY + BoardHeight;
        var (columns, rows, _, _) = GetTarget(piece.ImageSlot);
        var targetX = BoardX + piece.OriginX;
        var targetY = BoardY + piece.OriginY;
        var snapRadiusX = BoardWidth / columns * 0.42;
        var snapRadiusY = BoardHeight / rows * 0.42;
        var isPlaced = onBoard && Math.Abs(x - targetX) <= snapRadiusX && Math.Abs(y - targetY) <= snapRadiusY;

        piece.MoveTo(isPlaced ? targetX : x, isPlaced ? targetY : y, onBoard, isPlaced);
        if (isPlaced) PlacedCount++;
        StateVersion++;
        if (IsComplete) CompletedAtUtc = now;

        return new PuzzleDropResult(piece.PieceIndex, onBoard, isPlaced, piece.X, piece.Y,
            PlacedCount, StateVersion, CompletedAtUtc);
    }

    private static int[] Shuffle(int[] values)
    {
        for (var index = values.Length - 1; index > 0; index--)
        {
            var other = Random.Shared.Next(index + 1);
            (values[index], values[other]) = (values[other], values[index]);
        }
        return values;
    }

    private (int Columns, int Rows, double X, double Y) GetTarget(int imageSlot)
    {
        var cellCount = Geometry switch
        {
            PuzzleGeometry.Triangles => PieceCount / 2,
            PuzzleGeometry.Pentagons => PieceCount / 4,
            _ => PieceCount,
        };
        var rows = Math.Max(1, (int)Math.Round(Math.Sqrt(cellCount * BoardHeight / BoardWidth)));
        var columns = (int)Math.Ceiling(cellCount / (double)rows);
        var (gridColumns, gridRows) = Geometry is PuzzleGeometry.Triangles or PuzzleGeometry.Pentagons
            ? (columns, rows)
            : FullGridSizes[PieceCount];
        var cellIndex = Geometry == PuzzleGeometry.Triangles ? imageSlot / 2 : Geometry == PuzzleGeometry.Pentagons ? imageSlot / 4 : imageSlot;
        var columnCount = gridColumns;
        var rowCount = gridRows;
        var column = cellIndex % columnCount;
        var row = cellIndex / columnCount;
        return (columnCount, rowCount, (column + 0.5) / columnCount, (row + 0.5) / rowCount);
    }
}

public sealed record PuzzleDropResult(
    int PieceIndex,
    bool IsOnBoard,
    bool IsPlaced,
    double X,
    double Y,
    int PlacedCount,
    long StateVersion,
    DateTimeOffset? CompletedAtUtc);
