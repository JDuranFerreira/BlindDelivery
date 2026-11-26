using System;
using System.Collections.Generic;
using System.Linq;

namespace BlindDelivery.Core.Levels
{
    public enum TileSideRuleKind
    {
        /// <summary>A neighbouring tile must exist on this side; its id is unrestricted.</summary>
        Any,
        /// <summary>No tile may occupy this side; used to author a clean edge or cap.</summary>
        None,
        /// <summary>A neighbouring tile must exist and its id must be in the allow-list.</summary>
        Except,
    }

    /// <summary>Per-side exclusion rule. Rules are checked symmetrically between neighbours.</summary>
    [Serializable]
    public sealed class TileSideRule
    {
        public TileSideRuleKind Kind = TileSideRuleKind.Any;
        public string[] AllowedIds = Array.Empty<string>();

        public static TileSideRule Any() => new TileSideRule { Kind = TileSideRuleKind.Any };
        public static TileSideRule None() => new TileSideRule { Kind = TileSideRuleKind.None };
        public static TileSideRule Except(params string[] ids) => new TileSideRule
        {
            Kind = TileSideRuleKind.Except,
            AllowedIds = ids ?? Array.Empty<string>(),
        };
    }

    /// <summary>Pure tile definition used by the resolver; converted from a prefab by the adapter.</summary>
    public sealed class TileDefinitionData
    {
        public string Id;
        public bool IsFiller;
        public TileSideRule Left = TileSideRule.Any();
        public TileSideRule Right = TileSideRule.Any();
        public TileSideRule Up = TileSideRule.Any();
        public TileSideRule Down = TileSideRule.Any();
    }

    public readonly struct TilePlacement
    {
        public GridCell Cell { get; }
        public string TileId { get; }

        public TilePlacement(GridCell cell, string tileId)
        {
            Cell = cell;
            TileId = tileId;
        }
    }

    public sealed class TilePlacementResult
    {
        public bool Success { get; private set; }
        public string Error { get; private set; }
        public IReadOnlyList<TilePlacement> Placements { get; private set; }

        public static TilePlacementResult Ok(IReadOnlyList<TilePlacement> placements) => new TilePlacementResult
        {
            Success = true,
            Error = string.Empty,
            Placements = placements,
        };

        public static TilePlacementResult Fail(string error) => new TilePlacementResult
        {
            Success = false,
            Error = error,
            Placements = Array.Empty<TilePlacement>(),
        };
    }

    /// <summary>
    /// Resolves which tile id occupies each cell. Sprites are deliberately absent: a sprite change
    /// must never alter placement. The seed only breaks ties between equally valid tile ids.
    /// </summary>
    public static class TilePlacementRules
    {
        public static TilePlacementResult Resolve(
            IReadOnlyList<GridCell> cells,
            IReadOnlyList<TileDefinitionData> tiles,
            string rampTileId,
            int heightCells,
            int seed)
        {
            if (cells == null || tiles == null) throw new ArgumentNullException(nameof(cells));
            if (heightCells < 1) throw new ArgumentOutOfRangeException(nameof(heightCells));

            var all = new List<GridCell>();
            var occupied = new HashSet<string>();
            var fillers = new HashSet<string>();
            // Surface cells are placed first: a lower run's start cell can share a coordinate
            // with the filler row of an upper run, and the real surface must win that collision.
            foreach (GridCell cell in cells)
                AddCell(all, occupied, fillers, cell);
            foreach (GridCell cell in cells)
            {
                for (int row = 1; row < heightCells; row++)
                {
                    AddCell(all, occupied, fillers, new GridCell(cell.X, cell.Y - row, false, false, true));
                }
            }

            all.Sort((a, b) => b.Y != a.Y ? b.Y.CompareTo(a.Y) : a.X.CompareTo(b.X));

            var resolved = new Dictionary<string, string>();
            var placements = new List<TilePlacement>(all.Count);
            foreach (GridCell cell in all)
            {
                string key = Key(cell.X, cell.Y);
                string tileId;

                if (cell.IsRamp)
                {
                    if (string.IsNullOrEmpty(rampTileId))
                        return TilePlacementResult.Fail("A ramp cell was requested but no ramp tile is assigned.");
                    tileId = rampTileId;
                }
                else
                {
                    var candidates = tiles
                        .Where(t => t != null && !string.IsNullOrEmpty(t.Id) && t.IsFiller == cell.IsFiller)
                        .Where(t => RuleAllows(t.Left, cell.X - 1, cell.Y, cell.IsFiller, false, occupied, fillers, resolved)
                                 && RuleAllows(t.Right, cell.X + 1, cell.Y, cell.IsFiller, false, occupied, fillers, resolved)
                                 && RuleAllows(t.Up, cell.X, cell.Y + 1, cell.IsFiller, true, occupied, fillers, resolved)
                                 && RuleAllows(t.Down, cell.X, cell.Y - 1, cell.IsFiller, true, occupied, fillers, resolved))
                        .OrderBy(t => t.Id, StringComparer.Ordinal)
                        .ToList();

                    if (candidates.Count == 0)
                        return TilePlacementResult.Fail("No tile satisfies the adjacency rules at " + cell + ".");

                    int pick = ((StableHash(cell.X, cell.Y, seed) % candidates.Count) + candidates.Count) % candidates.Count;
                    tileId = candidates[pick].Id;
                }

                resolved[key] = tileId;
                placements.Add(new TilePlacement(cell, tileId));
            }

            return TilePlacementResult.Ok(placements);
        }

        static void AddCell(List<GridCell> all, HashSet<string> occupied, HashSet<string> fillers, GridCell cell)
        {
            string key = Key(cell.X, cell.Y);
            if (!occupied.Add(key)) return;
            all.Add(cell);
            if (cell.IsFiller) fillers.Add(key);
        }

        static string Key(int x, int y) => x + ":" + y;

        static bool RuleAllows(TileSideRule rule, int x, int y, bool currentIsFiller, bool vertical,
            HashSet<string> occupied, HashSet<string> fillers, Dictionary<string, string> resolved)
        {
            string key = Key(x, y);
            bool hasNeighbour = occupied.Contains(key);

            if (rule == null || rule.Kind == TileSideRuleKind.Any) return hasNeighbour;

            // Filler rows are the body of the same platform, not a separate terrain feature.
            // A surface tile with Down=None means "no surface below" (a ledge), not "no body".
            if (!currentIsFiller && vertical && fillers.Contains(key)) return true;

            if (rule.Kind == TileSideRuleKind.None) return !hasNeighbour;
            if (rule.Kind == TileSideRuleKind.Except)
            {
                if (!hasNeighbour) return false;
                if (!resolved.TryGetValue(key, out string neighbourId)) return true;
                return (rule.AllowedIds ?? Array.Empty<string>()).Contains(neighbourId, StringComparer.Ordinal);
            }

            return true;
        }

        static int StableHash(int x, int y, int seed)
        {
            unchecked
            {
                int hash = seed * 397 ^ x * 31 ^ y * 17;
                hash = (hash ^ (hash >> 13)) * 1274126177;
                return hash ^ (hash >> 16);
            }
        }
    }
}
