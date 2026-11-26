using System;
using System.Collections.Generic;

namespace BlindDelivery.Core.Levels
{
    /// <summary>A grid coordinate authored as a platform waypoint. No Unity types, by design.</summary>
    public readonly struct GridPoint
    {
        public int X { get; }
        public int Y { get; }

        public GridPoint(int x, int y) { X = x; Y = y; }

        public override string ToString() => "(" + X + "," + Y + ")";
    }

    /// <summary>One cell the platform generator must fill.</summary>
    public readonly struct GridCell
    {
        public int X { get; }
        public int Y { get; }
        public bool IsRamp { get; }
        public bool MirrorRamp { get; }
        public bool IsFiller { get; }

        public GridCell(int x, int y, bool isRamp = false, bool mirrorRamp = false, bool isFiller = false)
        {
            X = x;
            Y = y;
            IsRamp = isRamp;
            MirrorRamp = mirrorRamp;
            IsFiller = isFiller;
        }

        public override string ToString() => "(" + X + "," + Y + ")";
    }

    /// <summary>
    /// Turns an ordered waypoint path into grid cells. Horizontal pairs emit floor cells,
    /// vertical pairs emit a column of cells (both endpoints included), 45-degree pairs emit
    /// ramps, and non-1:1 diagonals decompose into maximal 45-degree steps plus a horizontal
    /// remainder. Duplicate coordinates are de-duplicated across runs.
    /// </summary>
    public static class PlatformPathRules
    {
        public static IReadOnlyList<GridCell> Decompose(IReadOnlyList<GridPoint> points)
        {
            var cells = new List<GridCell>();
            var seen = new HashSet<string>();
            if (points == null || points.Count < 2) return cells;

            for (int i = 0; i < points.Count - 1; i++)
            {
                GridPoint from = points[i];
                GridPoint to = points[i + 1];
                int dx = Math.Sign(to.X - from.X);
                int dy = Math.Sign(to.Y - from.Y);

                // Identical consecutive markers author no geometry.
                if (dx == 0 && dy == 0) continue;

                // A vertical pair is a column: emit each cell from the start through the end,
                // with the side rules deciding which authored tile fills it.
                if (dx == 0)
                {
                    Add(cells, seen, new GridCell(from.X, from.Y));
                    int columnY = from.Y;
                    while (columnY != to.Y)
                    {
                        columnY += dy;
                        Add(cells, seen, new GridCell(from.X, columnY));
                    }
                    continue;
                }

                // The run includes its start cell, so a tile lands on the marker the designer
                // placed. Duplicate cells from adjoining runs are removed by Add().
                Add(cells, seen, new GridCell(from.X, from.Y));

                int x = from.X;
                int y = from.Y;
                while (x != to.X && y != to.Y)
                {
                    x += dx;
                    y += dy;
                    // A ramp is one cell above the courier's walking level, so it needs a solid
                    // step beneath it; otherwise the staircase has holes and he stops at the edge.
                    Add(cells, seen, new GridCell(x, y - 1));
                    Add(cells, seen, new GridCell(x, y, true, dy < 0));
                }

                while (x != to.X)
                {
                    x += dx;
                    Add(cells, seen, new GridCell(x, y));
                }
            }

            return cells;
        }

        static void Add(List<GridCell> cells, HashSet<string> seen, GridCell cell)
        {
            string key = cell.X + ":" + cell.Y;
            if (seen.Add(key)) cells.Add(cell);
        }
    }
}
