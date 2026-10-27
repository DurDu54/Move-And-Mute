namespace MoveAndMute.Domain.Puzzle;

public sealed class PuzzlePieceState
{
    private PuzzlePieceState() { }

    private PuzzlePieceState(int pieceIndex, int imageSlot, string path, double originX, double originY, double x, double y)
    {
        PieceIndex = pieceIndex;
        ImageSlot = imageSlot;
        Path = path;
        OriginX = originX;
        OriginY = originY;
        X = x;
        Y = y;
        TrayX = x;
        TrayY = y;
    }

    public int PieceIndex { get; private set; }
    public int ImageSlot { get; private set; }
    public string Path { get; private set; } = string.Empty;
    public double OriginX { get; private set; }
    public double OriginY { get; private set; }
    public double X { get; private set; }
    public double Y { get; private set; }
    public double TrayX { get; private set; }
    public double TrayY { get; private set; }
    public bool IsOnBoard { get; private set; }
    public bool IsPlaced { get; private set; }

    internal static PuzzlePieceState Create(int pieceIndex, int imageSlot, PuzzlePieceLayoutFactory.PieceLayout layout, double x, double y) =>
        new(pieceIndex, imageSlot, layout.Path, layout.OriginX, layout.OriginY, x, y);

    internal void UpdateLayout(PuzzlePieceLayoutFactory.PieceLayout layout, double x, double y)
    {
        Path = layout.Path;
        OriginX = layout.OriginX;
        OriginY = layout.OriginY;
        X = x;
        Y = y;
        TrayX = x;
        TrayY = y;
    }

    internal void MoveTo(double x, double y, bool isOnBoard, bool isPlaced)
    {
        X = x;
        Y = y;
        IsOnBoard = isOnBoard;
        IsPlaced = isPlaced;
    }

    internal void Reset(int imageSlot, PuzzlePieceLayoutFactory.PieceLayout layout, double x, double y)
    {
        ImageSlot = imageSlot;
        Path = layout.Path;
        OriginX = layout.OriginX;
        OriginY = layout.OriginY;
        X = x;
        Y = y;
        TrayX = x;
        TrayY = y;
        IsOnBoard = false;
        IsPlaced = false;
    }
}
