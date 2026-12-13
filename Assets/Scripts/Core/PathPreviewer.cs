using System.Collections.Generic;

namespace FlowMaster.Core
{
    /// <summary>
    /// Result of tracing a single sphere's predicted route from its current board configuration.
    /// </summary>
    public sealed class SpherePathTrace
    {
        public int SphereId { get; }
        public FlowColor Color { get; }
        public IReadOnlyList<GridCoord> Cells { get; }
        public bool ReachesMatchingTarget { get; }

        public SpherePathTrace(int sphereId, FlowColor color, IReadOnlyList<GridCoord> cells, bool reachesMatchingTarget)
        {
            SphereId = sphereId;
            Color = color;
            Cells = cells;
            ReachesMatchingTarget = reachesMatchingTarget;
        }
    }

    /// <summary>
    /// Per-tile highlight assignment derived from live path tracing.
    /// </summary>
    public struct TileFlowHighlight
    {
        public FlowColor Color;
        public int StepOrder;
        public bool IsConflict;
    }

    /// <summary>
    /// Pure, deterministic path preview tracer for Planning-phase visual clarity.
    /// Determines which conveyor tiles belong to each sphere's active route without mutating board state.
    /// </summary>
    public static class PathPreviewer
    {
        public static Dictionary<GridCoord, TileFlowHighlight> ComputeTileHighlights(
            BoardState board,
            IReadOnlyList<SphereState> spheres,
            out List<SpherePathTrace> traces,
            int maxPreviewSteps = 24)
        {
            Dictionary<GridCoord, TileFlowHighlight> highlights = new Dictionary<GridCoord, TileFlowHighlight>();
            traces = new List<SpherePathTrace>(spheres != null ? spheres.Count : 0);

            if (board == null || spheres == null)
            {
                return highlights;
            }

            for (int i = 0; i < spheres.Count; i++)
            {
                SphereState sphere = spheres[i];
                List<GridCoord> pathCells = new List<GridCoord>();
                HashSet<GridCoord> visited = new HashSet<GridCoord>();
                bool reachedMatch = false;

                GridCoord current = sphere.StartCoord;
                if (!board.IsInBounds(current))
                {
                    traces.Add(new SpherePathTrace(sphere.Id, sphere.Color, pathCells, false));
                    continue;
                }

                TileState startTile = board.GetTile(current);
                if (startTile.Type != TileType.Source && startTile.Type != TileType.Conveyor)
                {
                    traces.Add(new SpherePathTrace(sphere.Id, sphere.Color, pathCells, false));
                    continue;
                }

                visited.Add(current);
                pathCells.Add(current);

                for (int step = 1; step <= maxPreviewSteps; step++)
                {
                    TileState currentTile = board.GetTile(current);
                    GridCoord next = current.Step(currentTile.CurrentDirection);

                    if (!board.IsInBounds(next))
                    {
                        break;
                    }

                    TileState nextTile = board.GetTile(next);
                    if (nextTile.Type == TileType.Empty || nextTile.Type == TileType.Blocked)
                    {
                        break;
                    }

                    if (nextTile.Type == TileType.Target)
                    {
                        pathCells.Add(next);
                        reachedMatch = nextTile.Color == sphere.Color;
                        break;
                    }

                    // Conveyor or Source tile
                    if (highlights.TryGetValue(next, out TileFlowHighlight existing))
                    {
                        if (existing.Color != sphere.Color)
                        {
                            existing.IsConflict = true;
                            highlights[next] = existing;
                        }
                    }
                    else
                    {
                        highlights[next] = new TileFlowHighlight
                        {
                            Color = sphere.Color,
                            StepOrder = step,
                            IsConflict = false
                        };
                    }

                    if (!visited.Add(next))
                    {
                        // Loop detected in preview
                        break;
                    }

                    pathCells.Add(next);
                    current = next;
                }

                traces.Add(new SpherePathTrace(sphere.Id, sphere.Color, pathCells, reachedMatch));
            }

            return highlights;
        }
    }
}
