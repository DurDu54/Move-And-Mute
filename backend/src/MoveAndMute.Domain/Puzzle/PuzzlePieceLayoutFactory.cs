using System.Globalization;
using System.Text;
using MoveAndMute.Domain.Rooms;

namespace MoveAndMute.Domain.Puzzle;

internal static class PuzzlePieceLayoutFactory
{
    internal const double BoardWidth = 660;
    internal const double BoardHeight = 440;
    internal const double BoardX = 360;
    internal const double BoardY = 120;
    internal const double TableWidth = 1380;
    internal const double TableHeight = 760;

    internal sealed record PieceLayout(string Path, double OriginX, double OriginY);
    private readonly record struct Point(double X, double Y);
    private readonly record struct Rect(double X, double Y, double Width, double Height);

    internal static IReadOnlyList<PieceLayout> Create(PuzzleGeometry geometry, int pieceCount, int seed)
    {
        var shapes = new List<PieceLayout>(pieceCount);
        if (geometry is PuzzleGeometry.Hexagons or PuzzleGeometry.ShatteredGlass)
        {
            var random = new Random(seed);
            var seeds = geometry == PuzzleGeometry.Hexagons
                ? HexSeeds(pieceCount)
                : Enumerable.Range(0, pieceCount)
                    .Select(_ => new Point(random.NextDouble() * BoardWidth, random.NextDouble() * BoardHeight))
                    .ToList();

            foreach (var point in seeds)
            {
                var polygon = VoronoiCell(point, seeds);
                shapes.Add(FromPolygon(polygon));
            }
            return shapes;
        }

        var cells = geometry switch
        {
            PuzzleGeometry.Triangles => pieceCount / 2,
            PuzzleGeometry.Pentagons => pieceCount / 4,
            _ => pieceCount,
        };
        var rectangles = geometry == PuzzleGeometry.ClassicJigsaw
            ? ClassicJigsawRectangles(pieceCount)
            : Rectangles(cells);
        foreach (var rect in rectangles)
        {
            var a = new Point(rect.X, rect.Y);
            var b = new Point(rect.X + rect.Width, rect.Y);
            var c = new Point(rect.X + rect.Width, rect.Y + rect.Height);
            var d = new Point(rect.X, rect.Y + rect.Height);

            if (geometry == PuzzleGeometry.Triangles)
            {
                shapes.Add(FromPolygon([a, b, c]));
                shapes.Add(FromPolygon([a, c, d]));
            }
            else if (geometry == PuzzleGeometry.Pentagons)
            {
                var center = new Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
                var north = new Point(center.X, rect.Y);
                var south = new Point(center.X, rect.Y + rect.Height);
                var east = new Point(rect.X + rect.Width, center.Y);
                var west = new Point(rect.X, center.Y);
                var northBend = new Point(center.X + rect.Width * .15, center.Y - rect.Height * .25);
                var southBend = new Point(center.X - rect.Width * .15, center.Y + rect.Height * .25);
                shapes.Add(FromPolygon([center, northBend, north, b, east]));
                shapes.Add(FromPolygon([center, east, c, south, southBend]));
                shapes.Add(FromPolygon([center, southBend, south, d, west]));
                shapes.Add(FromPolygon([center, west, a, north, northBend]));
            }
            else if (geometry == PuzzleGeometry.ClassicJigsaw)
            {
                shapes.Add(new PieceLayout(JigsawPath(rect, rectangles, seed), rect.X + rect.Width / 2, rect.Y + rect.Height / 2));
            }
            else
            {
                shapes.Add(FromPolygon([a, b, c, d]));
            }
        }

        if (shapes.Count != pieceCount)
            throw new PuzzleRuleViolationException("The selected geometry cannot produce the requested piece count.");
        return shapes;
    }

    internal static (double X, double Y) Scatter(int pieceIndex, int pieceCount, int seed)
    {
        var sideColumns = pieceCount <= 96 ? 3 : 4;
        var sideRows = pieceCount <= 48 ? 4 : pieceCount <= 96 ? 8 : 12;
        var sideCount = sideColumns * sideRows;
        var slots = new List<Point>(pieceCount);

        for (var side = 0; side < 2; side++)
        {
            for (var row = 0; row < sideRows; row++)
            for (var column = 0; column < sideColumns; column++)
            {
                var x = side == 0
                    ? (sideColumns == 3 ? 45 : 35) + column * (sideColumns == 3 ? 100 : 80)
                    : (sideColumns == 3 ? 1100 : 1090) + column * (sideColumns == 3 ? 85 : 80);
                var y = 20 + row * (sideRows == 4 ? 215 : sideRows == 8 ? 95 : 65);
                slots.Add(new Point(x, y));
            }
        }

        var remaining = pieceCount - sideCount * 2;
        var perHorizontalEdge = (int)Math.Ceiling(remaining / 2d);
        var horizontalColumns = Math.Min(12, perHorizontalEdge);
        var horizontalRows = (int)Math.Ceiling(perHorizontalEdge / (double)horizontalColumns);
        for (var edge = 0; edge < 2; edge++)
        for (var row = 0; row < horizontalRows; row++)
        for (var column = 0; column < horizontalColumns; column++)
        {
            var x = 330 + column * (pieceCount <= 48 ? 67 : 65);
            var y = edge == 0 ? -20 + row * 70 : 610 + row * 70;
            slots.Add(new Point(x, y));
        }

        var random = new Random(unchecked(seed * 397 ^ pieceCount * 7919));
        for (var index = slots.Count - 1; index > 0; index--)
        {
            var other = random.Next(index + 1);
            (slots[index], slots[other]) = (slots[other], slots[index]);
        }

        var point = slots[pieceIndex];
        return (point.X + (random.NextDouble() - .5) * 24,
            point.Y + (random.NextDouble() - .5) * 20);
    }

    private static PieceLayout FromPolygon(IReadOnlyList<Point> polygon)
    {
        var originX = polygon.Average(point => point.X);
        var originY = polygon.Average(point => point.Y);
        var path = "M " + string.Join(" L ", polygon.Select(FormatPoint)) + " Z";
        return new PieceLayout(path, originX, originY);
    }

    private static List<Rect> Rectangles(int count)
    {
        var rows = Math.Max(1, (int)Math.Round(Math.Sqrt(count * BoardHeight / BoardWidth)));
        var result = new List<Rect>(count);
        for (var row = 0; row < rows; row++)
        {
            var columns = count / rows + (row < count % rows ? 1 : 0);
            for (var column = 0; column < columns; column++)
                result.Add(new Rect(BoardWidth * column / columns, BoardHeight * row / rows,
                    BoardWidth / columns, BoardHeight / rows));
        }
        return result;
    }

    private static List<Rect> ClassicJigsawRectangles(int pieceCount)
    {
        var (columns, rows) = pieceCount switch
        {
            48 => (8, 6),
            96 => (12, 8),
            192 => (16, 12),
            384 => (24, 16),
            _ => throw new PuzzleRuleViolationException("Piece count is not supported."),
        };

        var result = new List<Rect>(pieceCount);
        for (var row = 0; row < rows; row++)
        for (var column = 0; column < columns; column++)
            result.Add(new Rect(BoardWidth * column / columns, BoardHeight * row / rows,
                BoardWidth / columns, BoardHeight / rows));
        return result;
    }

    private static List<Point> HexSeeds(int count)
    {
        var rows = Math.Max(2, (int)Math.Round(Math.Sqrt(count * BoardHeight / BoardWidth)));
        var result = new List<Point>(count);
        for (var row = 0; row < rows; row++)
        {
            var columns = count / rows + (row < count % rows ? 1 : 0);
            for (var column = 0; column < columns; column++)
                result.Add(new Point((column + .35 + row % 2 * .3) * BoardWidth / columns,
                    (row + .5) * BoardHeight / rows));
        }
        return result;
    }

    private static List<Point> VoronoiCell(Point seed, IReadOnlyList<Point> seeds)
    {
        var polygon = new List<Point>
        {
            new(0, 0), new(BoardWidth, 0), new(BoardWidth, BoardHeight), new(0, BoardHeight)
        };
        foreach (var other in seeds)
        {
            if (seed == other) continue;
            polygon = Clip(polygon, other.X - seed.X, other.Y - seed.Y,
                (other.X * other.X + other.Y * other.Y - seed.X * seed.X - seed.Y * seed.Y) / 2);
        }
        return polygon;
    }

    private static List<Point> Clip(IReadOnlyList<Point> polygon, double nx, double ny, double limit)
    {
        var result = new List<Point>();
        for (var index = 0; index < polygon.Count; index++)
        {
            var a = polygon[index];
            var b = polygon[(index + 1) % polygon.Count];
            var da = nx * a.X + ny * a.Y - limit;
            var db = nx * b.X + ny * b.Y - limit;
            if (da <= 1e-8) result.Add(a);
            if ((da < 0) != (db < 0))
            {
                var t = da / (da - db);
                result.Add(new Point(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t));
            }
        }
        return result;
    }

    private static string JigsawPath(Rect rect, IReadOnlyList<Rect> rectangles, int seed)
    {
        var corners = new[]
        {
            new Point(rect.X, rect.Y), new Point(rect.X + rect.Width, rect.Y),
            new Point(rect.X + rect.Width, rect.Y + rect.Height), new Point(rect.X, rect.Y + rect.Height)
        };
        var path = new StringBuilder("M " + FormatPoint(corners[0]));
        for (var edge = 0; edge < corners.Length; edge++)
        {
            var from = corners[edge];
            var to = corners[(edge + 1) % corners.Length];
            var horizontal = Math.Abs(from.Y - to.Y) < .001;
            var fixedValue = horizontal ? from.Y : from.X;
            var border = horizontal
                ? fixedValue < .001 || fixedValue > BoardHeight - .001
                : fixedValue < .001 || fixedValue > BoardWidth - .001;
            var low = horizontal ? Math.Min(from.X, to.X) : Math.Min(from.Y, to.Y);
            var high = horizontal ? Math.Max(from.X, to.X) : Math.Max(from.Y, to.Y);
            var breaks = new List<double> { low, high };
            foreach (var candidate in rectangles)
            {
                if (horizontal && (Math.Abs(candidate.Y - fixedValue) < .001 || Math.Abs(candidate.Y + candidate.Height - fixedValue) < .001))
                    breaks.AddRange([candidate.X, candidate.X + candidate.Width]);
                if (!horizontal && (Math.Abs(candidate.X - fixedValue) < .001 || Math.Abs(candidate.X + candidate.Width - fixedValue) < .001))
                    breaks.AddRange([candidate.Y, candidate.Y + candidate.Height]);
            }
            var values = breaks.Where(value => value >= low - .001 && value <= high + .001)
                .Select(value => Math.Round(value, 5)).Distinct().Order().ToArray();
            var reverse = horizontal ? from.X > to.X : from.Y > to.Y;
            if (reverse) Array.Reverse(values);
            for (var segment = 0; segment < values.Length - 1; segment++)
            {
                var start = values[segment];
                var end = values[segment + 1];
                var length = Math.Abs(end - start);
                Point At(double t, double offset = 0) => horizontal
                    ? new Point(start + (end - start) * t, fixedValue + offset)
                    : new Point(fixedValue + offset, start + (end - start) * t);
                if (border || length < 12)
                {
                    path.Append(" L ").Append(FormatPoint(At(1)));
                    continue;
                }
                var sign = EdgeSign(seed, horizontal, fixedValue, Math.Min(start, end)) * (reverse ? -1 : 1);
                var amplitude = Math.Min(length * .22, 14) * sign;
                path.Append(" L ").Append(FormatPoint(At(.35)));
                path.Append(" C ").Append(FormatPoint(At(.45))).Append(' ')
                    .Append(FormatPoint(At(.32, amplitude))).Append(' ')
                    .Append(FormatPoint(At(.5, amplitude)));
                path.Append(" C ").Append(FormatPoint(At(.68, amplitude))).Append(' ')
                    .Append(FormatPoint(At(.55))).Append(' ')
                    .Append(FormatPoint(At(.65)));
                path.Append(" L ").Append(FormatPoint(At(1)));
            }
        }
        return path.Append(" Z").ToString();
    }

    private static double EdgeSign(int seed, bool horizontal, double fixedValue, double start)
    {
        var key = unchecked(seed * 486187739 ^ (int)Math.Round(fixedValue * 10) * 16777619 ^ (int)Math.Round(start * 10) * 31 ^ (horizontal ? 1 : 2));
        return (key & 1) == 0 ? 1 : -1;
    }

    private static string FormatPoint(Point point) => $"{Format(point.X)} {Format(point.Y)}";
    private static string Format(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
}
