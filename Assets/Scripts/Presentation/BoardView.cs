using System.Collections.Generic;
using UnityEngine;
using FlowMaster.Core;
using FlowMaster.Data;

namespace FlowMaster.Presentation
{
    /// <summary>
    /// Builds and updates the Cyberpunk 3D cyberdeck: tiles, spheres, live flow highlights,
    /// and holographic laser conduit beams tracing each sphere's configured route in real time.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        [Header("Visual Configuration")]
        [SerializeField] private ColorPaletteSO colorPalette;
        [SerializeField] private float tileSpacing = 1.05f;

        public float TileSpacing => tileSpacing;
        public int BoardWidth { get; private set; } = BoardState.DefaultSize;
        public int BoardHeight { get; private set; } = BoardState.DefaultSize;

        private MaterialLibrary _materials;
        private Transform _tilesRoot;
        private Transform _spheresRoot;
        private Transform _lasersRoot;
        private GameObject _pedestal;

        private readonly Dictionary<GridCoord, TileView> _tileViews = new Dictionary<GridCoord, TileView>();
        private readonly Dictionary<int, SphereView> _sphereViews = new Dictionary<int, SphereView>();
        private readonly List<LineRenderer> _laserBeams = new List<LineRenderer>();

        public float WorldWidth => BoardWidth * tileSpacing + 0.65f;
        public float WorldDepth => BoardHeight * tileSpacing + 0.65f;

        private void EnsureInitialized()
        {
            if (_materials == null)
            {
                _materials = new MaterialLibrary(colorPalette);
            }

            if (_tilesRoot == null)
            {
                GameObject tilesGo = new GameObject("Tiles");
                tilesGo.transform.SetParent(transform, false);
                _tilesRoot = tilesGo.transform;
            }

            if (_spheresRoot == null)
            {
                GameObject spheresGo = new GameObject("Spheres");
                spheresGo.transform.SetParent(transform, false);
                _spheresRoot = spheresGo.transform;
            }

            if (_lasersRoot == null)
            {
                GameObject lasersGo = new GameObject("HolographicLasers");
                lasersGo.transform.SetParent(transform, false);
                _lasersRoot = lasersGo.transform;
            }
        }

        public void SetPalette(ColorPaletteSO palette)
        {
            colorPalette = palette;
            if (_materials != null)
            {
                _materials.Dispose();
                _materials = null;
            }
        }

        public void BuildBoard(BoardState boardState, IReadOnlyList<SphereState> spheres)
        {
            EnsureInitialized();
            ClearVisuals();

            BoardWidth = boardState.Width;
            BoardHeight = boardState.Height;

            _pedestal = VisualFactory.CreateBoardPedestal(transform, BoardWidth, BoardHeight, tileSpacing, _materials);

            for (int y = 0; y < BoardHeight; y++)
            {
                for (int x = 0; x < BoardWidth; x++)
                {
                    GridCoord coord = new GridCoord(x, y);
                    TileState tileState = boardState.GetTile(coord);

                    GameObject tileObj = new GameObject($"Tile_{x}_{y}_{tileState.Type}");
                    tileObj.transform.SetParent(_tilesRoot, false);
                    tileObj.transform.localPosition = CoordToLocalPosition(coord);

                    TileView tileView = tileObj.AddComponent<TileView>();
                    tileView.Initialize(tileState, _materials);
                    _tileViews[coord] = tileView;
                }
            }

            for (int i = 0; i < spheres.Count; i++)
            {
                SphereState sphereState = spheres[i];
                GameObject sphereObj = new GameObject($"Sphere_{sphereState.Id}_{sphereState.Color}");
                sphereObj.transform.SetParent(_spheresRoot, false);

                SphereView sphereView = sphereObj.AddComponent<SphereView>();
                sphereView.Initialize(sphereState, CoordToWorldPosition(sphereState.StartCoord), _materials);
                _sphereViews[sphereState.Id] = sphereView;
            }
        }

        public Vector3 CoordToLocalPosition(GridCoord coord)
        {
            float offsetX = (BoardWidth - 1) * 0.5f;
            float offsetY = (BoardHeight - 1) * 0.5f;
            return new Vector3((coord.X - offsetX) * tileSpacing, 0f, (coord.Y - offsetY) * tileSpacing);
        }

        public Vector3 CoordToWorldPosition(GridCoord coord)
        {
            return transform.TransformPoint(CoordToLocalPosition(coord));
        }

        public void AnimateTileRotation(GridCoord coord, Direction newDirection)
        {
            if (_tileViews.TryGetValue(coord, out TileView view))
            {
                view.AnimateToDirection(newDirection);
            }
        }

        public void SyncAllTileDirectionsImmediate(BoardState boardState)
        {
            for (int y = 0; y < boardState.Height; y++)
            {
                for (int x = 0; x < boardState.Width; x++)
                {
                    GridCoord coord = new GridCoord(x, y);
                    if (_tileViews.TryGetValue(coord, out TileView view))
                    {
                        view.SetDirectionImmediate(boardState.GetTile(coord).CurrentDirection);
                    }
                }
            }
        }

        /// <summary>
        /// Applies live colored route highlights to active conveyors and updates holographic neon laser conduits.
        /// </summary>
        public void ApplyPathPreview(Dictionary<GridCoord, TileFlowHighlight> highlights, List<SpherePathTrace> traces = null)
        {
            if (_materials == null)
            {
                return;
            }

            foreach (KeyValuePair<GridCoord, TileView> pair in _tileViews)
            {
                if (highlights != null && highlights.TryGetValue(pair.Key, out TileFlowHighlight hl))
                {
                    pair.Value.SetFlowHighlight(true, hl.Color, hl.StepOrder, hl.IsConflict, _materials);
                }
                else
                {
                    pair.Value.SetFlowHighlight(false, FlowColor.None, 0, false, _materials);
                }
            }

            RebuildLaserConduits(traces);
        }

        private void RebuildLaserConduits(List<SpherePathTrace> traces)
        {
            ClearLasers();

            if (traces == null || _lasersRoot == null)
            {
                return;
            }

            for (int i = 0; i < traces.Count; i++)
            {
                SpherePathTrace trace = traces[i];
                if (trace.Cells == null || trace.Cells.Count < 2)
                {
                    continue;
                }

                GameObject beamGo = new GameObject($"LaserConduit_{trace.SphereId}_{trace.Color}");
                beamGo.transform.SetParent(_lasersRoot, false);

                LineRenderer lr = beamGo.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.positionCount = trace.Cells.Count;
                lr.numCornerVertices = 4;
                lr.numCapVertices = 4;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.sharedMaterial = _materials.GetLaserBeamMaterial(trace.Color);

                float width = trace.ReachesMatchingTarget ? 0.085f : 0.055f;
                lr.startWidth = width;
                lr.endWidth = width * 0.85f;

                Color c = _materials.GetBaseColor(trace.Color);
                float alpha = trace.ReachesMatchingTarget ? 0.95f : 0.65f;
                lr.startColor = new Color(c.r, c.g, c.b, alpha);
                lr.endColor = new Color(c.r, c.g, c.b, alpha * 0.75f);

                for (int p = 0; p < trace.Cells.Count; p++)
                {
                    Vector3 worldPos = CoordToWorldPosition(trace.Cells[p]);
                    worldPos.y += 0.135f;
                    lr.SetPosition(p, worldPos);
                }

                _laserBeams.Add(lr);
            }
        }

        public void SnapAllSpheresToState(IReadOnlyList<SphereState> spheres)
        {
            ClearHighlights();
            for (int i = 0; i < spheres.Count; i++)
            {
                SphereState state = spheres[i];
                if (_sphereViews.TryGetValue(state.Id, out SphereView view))
                {
                    view.SnapToPosition(CoordToWorldPosition(state.CurrentCoord), state.Status);
                }
            }
        }

        public void BeginStepVisuals(IReadOnlyList<SphereState> spheres, SimulationStepReport report)
        {
            for (int i = 0; i < spheres.Count; i++)
            {
                SphereState state = spheres[i];
                if (!_sphereViews.TryGetValue(state.Id, out SphereView view))
                {
                    continue;
                }

                Vector3 fromPos = CoordToWorldPosition(state.PreviousCoord);
                Vector3 toPos = state.Status == SphereStatus.Failed
                    ? CoordToWorldPosition(state.IntendedCoord)
                    : CoordToWorldPosition(state.CurrentCoord);

                view.SetStepSegment(fromPos, toPos, state.Status);

                if (state.Status == SphereStatus.ReachedTarget &&
                    _tileViews.TryGetValue(state.CurrentCoord, out TileView targetTile))
                {
                    targetTile.SetTargetSatisfied(true);
                }
            }

            if (report != null && report.HighlightedErrorCoords != null)
            {
                for (int i = 0; i < report.HighlightedErrorCoords.Count; i++)
                {
                    if (_tileViews.TryGetValue(report.HighlightedErrorCoords[i], out TileView tileView))
                    {
                        tileView.SetErrorHighlight(true);
                    }
                }
            }
        }

        public void UpdateStepInterpolation(float normalizedProgress)
        {
            foreach (KeyValuePair<int, SphereView> pair in _sphereViews)
            {
                pair.Value.ApplyInterpolation(normalizedProgress);
            }
        }

        public void ClearHighlights()
        {
            foreach (KeyValuePair<GridCoord, TileView> pair in _tileViews)
            {
                pair.Value.SetErrorHighlight(false);
                pair.Value.SetTargetSatisfied(false);
            }
        }

        private void ClearLasers()
        {
            for (int i = 0; i < _laserBeams.Count; i++)
            {
                if (_laserBeams[i] != null)
                {
                    Destroy(_laserBeams[i].gameObject);
                }
            }

            _laserBeams.Clear();
        }

        private void ClearVisuals()
        {
            ClearLasers();

            if (_pedestal != null)
            {
                Destroy(_pedestal);
                _pedestal = null;
            }

            if (_tilesRoot != null)
            {
                for (int i = _tilesRoot.childCount - 1; i >= 0; i--)
                {
                    Destroy(_tilesRoot.GetChild(i).gameObject);
                }
            }

            if (_spheresRoot != null)
            {
                for (int i = _spheresRoot.childCount - 1; i >= 0; i--)
                {
                    Destroy(_spheresRoot.GetChild(i).gameObject);
                }
            }
        }

        private void OnDestroy()
        {
            if (_materials != null)
            {
                _materials.Dispose();
                _materials = null;
            }
        }
    }
}
