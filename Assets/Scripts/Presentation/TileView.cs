using System.Collections.Generic;
using UnityEngine;
using FlowMaster.Core;

namespace FlowMaster.Presentation
{
    /// <summary>
    /// Cyberpunk visual representation of a single 6x6 tile:
    /// - Empty: recessed dark obsidian circuit socket with subtle center micro-node
    /// - Blocked: obsidian firewall monolith with glowing magenta hazard slice
    /// - Conveyor: dark metallic pad with recessed channel, hairline neon rails & slim double chevrons
    /// - Source: glowing neon emitter ring with launch chevron
    /// - Target: neon portal socket with levitating rotating holographic ring
    /// </summary>
    public sealed class TileView : MonoBehaviour
    {
        public GridCoord Coord { get; private set; }
        public TileType TileType { get; private set; }
        public bool IsRotatable { get; private set; }

        private Transform _rotatablePivot;
        private Transform _floatingPortalRing;
        private Renderer _baseRenderer;
        private Renderer _accentRenderer;
        private readonly List<Renderer> _chevronRenderers = new List<Renderer>(2);
        private readonly List<Renderer> _railRenderers = new List<Renderer>(2);

        private Material _defaultBaseMaterial;
        private Material _idleChevronMaterial;
        private Material _idleRailMaterial;
        private Material _errorMaterial;

        private Quaternion _targetRotation = Quaternion.identity;
        private float _punchTimer;
        private float _errorFlashTimer;
        private bool _hasErrorHighlight;
        private bool _hasFlowHighlight;
        private int _flowStepOrder;
        private bool _targetSatisfied;

        private const float RotationSpeed = 19f;
        private const float PunchDuration = 0.14f;

        public void Initialize(TileState state, MaterialLibrary materials)
        {
            Coord = state.Coord;
            TileType = state.Type;
            IsRotatable = state.IsRotatable;
            _errorMaterial = materials.ErrorHighlightMaterial;
            _idleChevronMaterial = materials.ConveyorArrowMaterial;
            _idleRailMaterial = materials.ConveyorRailMaterial;
            _chevronRenderers.Clear();
            _railRenderers.Clear();
            _floatingPortalRing = null;
            _hasFlowHighlight = false;
            _hasErrorHighlight = false;
            _targetSatisfied = false;

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }

            BoxCollider col = GetComponent<BoxCollider>();
            if (col == null)
            {
                col = gameObject.AddComponent<BoxCollider>();
            }
            col.center = new Vector3(0f, 0.06f, 0f);
            col.size = new Vector3(0.95f, 0.22f, 0.95f);

            BuildTileGeometry(state, materials);
            SetDirectionImmediate(state.CurrentDirection);
        }

        private void BuildTileGeometry(TileState state, MaterialLibrary materials)
        {
            GameObject pivotObj = new GameObject("DirectionalPivot");
            pivotObj.transform.SetParent(transform, false);
            _rotatablePivot = pivotObj.transform;

            switch (state.Type)
            {
                case TileType.Empty:
                {
                    GameObject slab = VisualFactory.CreatePrimitiveNoCollider(PrimitiveType.Cube, "EmptySocket", transform);
                    slab.transform.localPosition = new Vector3(0f, -0.055f, 0f);
                    slab.transform.localScale = new Vector3(0.90f, 0.05f, 0.90f);
                    _baseRenderer = slab.GetComponent<Renderer>();
                    _defaultBaseMaterial = materials.EmptyTileMaterial;
                    _baseRenderer.sharedMaterial = _defaultBaseMaterial;

                    // Subtle cyber circuit micro-node dot so empty space still feels high-tech
                    GameObject nodeDot = VisualFactory.CreatePrimitiveNoCollider(PrimitiveType.Cube, "CircuitNode", transform);
                    nodeDot.transform.localPosition = new Vector3(0f, -0.026f, 0f);
                    nodeDot.transform.localScale = new Vector3(0.08f, 0.012f, 0.08f);
                    nodeDot.GetComponent<Renderer>().sharedMaterial = materials.EmptyNodeDotMaterial;
                    break;
                }

                case TileType.Blocked:
                {
                    // Dark obsidian firewall monolith with glowing neon magenta hazard band
                    GameObject baseSlab = VisualFactory.CreatePrimitiveNoCollider(PrimitiveType.Cube, "FirewallBase", transform);
                    baseSlab.transform.localPosition = new Vector3(0f, 0.01f, 0f);
                    baseSlab.transform.localScale = new Vector3(0.90f, 0.14f, 0.90f);
                    _baseRenderer = baseSlab.GetComponent<Renderer>();
                    _defaultBaseMaterial = materials.BlockedPillarMaterial;
                    _baseRenderer.sharedMaterial = _defaultBaseMaterial;

                    GameObject lowerBody = VisualFactory.CreatePrimitiveNoCollider(PrimitiveType.Cube, "FirewallLower", transform);
                    lowerBody.transform.localPosition = new Vector3(0f, 0.14f, 0f);
                    lowerBody.transform.localScale = new Vector3(0.68f, 0.14f, 0.68f);
                    lowerBody.GetComponent<Renderer>().sharedMaterial = materials.BlockedPillarMaterial;

                    GameObject hazardBand = VisualFactory.CreatePrimitiveNoCollider(PrimitiveType.Cube, "FirewallHazardSlice", transform);
                    hazardBand.transform.localPosition = new Vector3(0f, 0.23f, 0f);
                    hazardBand.transform.localScale = new Vector3(0.71f, 0.042f, 0.71f);
                    hazardBand.GetComponent<Renderer>().sharedMaterial = materials.BarrierHazardMaterial;

                    GameObject cap = VisualFactory.CreatePrimitiveNoCollider(PrimitiveType.Cube, "FirewallCap", transform);
                    cap.transform.localPosition = new Vector3(0f, 0.29f, 0f);
                    cap.transform.localScale = new Vector3(0.60f, 0.08f, 0.60f);
                    _accentRenderer = cap.GetComponent<Renderer>();
                    _accentRenderer.sharedMaterial = materials.BlockedCapMaterial;
                    break;
                }

                case TileType.Conveyor:
                {
                    GameObject slab = VisualFactory.CreatePrimitiveNoCollider(PrimitiveType.Cube, "ConveyorBase", transform);
                    slab.transform.localPosition = new Vector3(0f, 0.005f, 0f);
                    slab.transform.localScale = new Vector3(0.90f, 0.13f, 0.90f);
                    _baseRenderer = slab.GetComponent<Renderer>();
                    _defaultBaseMaterial = materials.ConveyorBaseMaterial;
                    _baseRenderer.sharedMaterial = _defaultBaseMaterial;

                    GameObject groove = VisualFactory.CreatePrimitiveNoCollider(PrimitiveType.Cube, "TrackGroove", _rotatablePivot);
                    groove.transform.localPosition = new Vector3(0f, 0.072f, 0f);
                    groove.transform.localScale = new Vector3(0.50f, 0.012f, 0.80f);
                    groove.GetComponent<Renderer>().sharedMaterial = materials.ConveyorGrooveMaterial;

                    // Hairline glowing neon rails
                    _railRenderers.Add(CreateGuideRail(_rotatablePivot, "RailLeft", -0.31f, materials.ConveyorRailMaterial));
                    _railRenderers.Add(CreateGuideRail(_rotatablePivot, "RailRight", 0.31f, materials.ConveyorRailMaterial));

                    // Sleek double cyber chevrons
                    GameObject frontChevron = VisualFactory.CreateChevronVisual(
                        _rotatablePivot,
                        "ChevronFront",
                        materials.ConveyorArrowMaterial,
                        new Vector3(0f, 0.080f, 0.12f),
                        0.76f);

                    GameObject rearChevron = VisualFactory.CreateChevronVisual(
                        _rotatablePivot,
                        "ChevronRear",
                        materials.ConveyorArrowMaterial,
                        new Vector3(0f, 0.080f, -0.13f),
                        0.62f);

                    _chevronRenderers.Add(frontChevron.GetComponent<Renderer>());
                    _chevronRenderers.Add(rearChevron.GetComponent<Renderer>());
                    _accentRenderer = _chevronRenderers[0];
                    break;
                }

                case TileType.Source:
                {
                    GameObject slab = VisualFactory.CreatePrimitiveNoCollider(PrimitiveType.Cube, "SourceBase", transform);
                    slab.transform.localPosition = new Vector3(0f, 0.015f, 0f);
                    slab.transform.localScale = new Vector3(0.90f, 0.15f, 0.90f);
                    _baseRenderer = slab.GetComponent<Renderer>();
                    _defaultBaseMaterial = materials.ConveyorBaseMaterial;
                    _baseRenderer.sharedMaterial = _defaultBaseMaterial;

                    GameObject darkWell = VisualFactory.CreatePrimitiveNoCollider(PrimitiveType.Cylinder, "EmitterWell", transform);
                    darkWell.transform.localPosition = new Vector3(0f, 0.095f, 0f);
                    darkWell.transform.localScale = new Vector3(0.62f, 0.014f, 0.62f);
                    darkWell.GetComponent<Renderer>().sharedMaterial = materials.ConveyorGrooveMaterial;

                    // Glowing 3D neon emitter ring
                    GameObject emitterRing = VisualFactory.CreateRingVisual(
                        transform,
                        "EmitterRing",
                        materials.GetTargetRingMaterial(state.Color),
                        new Vector3(0f, 0.115f, 0f),
                        new Vector3(0.72f, 1.0f, 0.72f));
                    _accentRenderer = emitterRing.GetComponent<Renderer>();

                    // Directional launch chevron near the front edge
                    VisualFactory.CreateChevronVisual(
                        _rotatablePivot,
                        "LaunchChevron",
                        materials.GetTargetRingMaterial(state.Color),
                        new Vector3(0f, 0.118f, 0.27f),
                        0.60f);
                    break;
                }

                case TileType.Target:
                {
                    GameObject slab = VisualFactory.CreatePrimitiveNoCollider(PrimitiveType.Cube, "TargetBase", transform);
                    slab.transform.localPosition = new Vector3(0f, 0.015f, 0f);
                    slab.transform.localScale = new Vector3(0.90f, 0.15f, 0.90f);
                    _baseRenderer = slab.GetComponent<Renderer>();
                    _defaultBaseMaterial = materials.ConveyorBaseMaterial;
                    _baseRenderer.sharedMaterial = _defaultBaseMaterial;

                    Material neonMat = materials.GetTargetRingMaterial(state.Color);

                    // Dark receptor socket well
                    GameObject well = VisualFactory.CreatePrimitiveNoCollider(PrimitiveType.Cylinder, "PortalWell", transform);
                    well.transform.localPosition = new Vector3(0f, 0.095f, 0f);
                    well.transform.localScale = new Vector3(0.66f, 0.014f, 0.66f);
                    well.GetComponent<Renderer>().sharedMaterial = materials.ConveyorGrooveMaterial;

                    // Outer neon corner brackets
                    CreateTargetBrackets(transform, neonMat);

                    // Glowing base core disc
                    GameObject innerDisc = VisualFactory.CreatePrimitiveNoCollider(PrimitiveType.Cylinder, "PortalCore", transform);
                    innerDisc.transform.localPosition = new Vector3(0f, 0.104f, 0f);
                    innerDisc.transform.localScale = new Vector3(0.28f, 0.016f, 0.28f);
                    _accentRenderer = innerDisc.GetComponent<Renderer>();
                    _accentRenderer.sharedMaterial = neonMat;

                    // Levitating holographic ring hovering over the target portal
                    GameObject halo = VisualFactory.CreateRingVisual(
                        transform,
                        "HolographicPortalRing",
                        neonMat,
                        new Vector3(0f, 0.20f, 0f),
                        new Vector3(0.66f, 1.15f, 0.66f));
                    _floatingPortalRing = halo.transform;
                    break;
                }
            }
        }

        private static Renderer CreateGuideRail(Transform parent, string name, float xOffset, Material mat)
        {
            GameObject rail = VisualFactory.CreatePrimitiveNoCollider(PrimitiveType.Cube, name, parent);
            rail.transform.localPosition = new Vector3(xOffset, 0.088f, 0f);
            rail.transform.localScale = new Vector3(0.038f, 0.032f, 0.74f);
            Renderer r = rail.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        private static void CreateTargetBrackets(Transform parent, Material mat)
        {
            const float offset = 0.36f;
            const float segLen = 0.24f;
            const float thick = 0.055f;
            const float height = 0.065f;
            const float y = 0.12f;

            // 4 sleek neon corner L-brackets
            float[] sx = { -1f, 1f };
            float[] sz = { -1f, 1f };
            for (int ix = 0; ix < 2; ix++)
            {
                for (int iz = 0; iz < 2; iz++)
                {
                    float cx = sx[ix] * offset;
                    float cz = sz[iz] * offset;

                    CreateBracketBar(parent, $"BracketX_{ix}_{iz}",
                        new Vector3(cx - sx[ix] * (segLen * 0.5f - thick * 0.5f), y, cz),
                        new Vector3(segLen, height, thick), mat);

                    CreateBracketBar(parent, $"BracketZ_{ix}_{iz}",
                        new Vector3(cx, y, cz - sz[iz] * (segLen * 0.5f - thick * 0.5f)),
                        new Vector3(thick, height, segLen), mat);
                }
            }
        }

        private static void CreateBracketBar(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject bar = VisualFactory.CreatePrimitiveNoCollider(PrimitiveType.Cube, name, parent);
            bar.transform.localPosition = pos;
            bar.transform.localScale = scale;
            Renderer r = bar.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void SetDirectionImmediate(Direction direction)
        {
            _targetRotation = Quaternion.Euler(0f, direction.ToYawDegrees(), 0f);
            if (_rotatablePivot != null)
            {
                _rotatablePivot.localRotation = _targetRotation;
            }
        }

        public void AnimateToDirection(Direction direction)
        {
            _targetRotation = Quaternion.Euler(0f, direction.ToYawDegrees(), 0f);
            _punchTimer = PunchDuration;
        }

        public void SetFlowHighlight(bool active, FlowColor flowColor, int stepOrder, bool isConflict, MaterialLibrary materials)
        {
            if (TileType != TileType.Conveyor)
            {
                return;
            }

            _hasFlowHighlight = active;
            _flowStepOrder = stepOrder;

            Material chevronMat;
            Material railMat;

            if (!active)
            {
                chevronMat = _idleChevronMaterial;
                railMat = _idleRailMaterial;
            }
            else if (isConflict)
            {
                chevronMat = materials.ConflictHighlightMaterial;
                railMat = materials.ConflictHighlightMaterial;
            }
            else
            {
                chevronMat = materials.GetFlowChevronMaterial(flowColor);
                railMat = materials.GetFlowRailMaterial(flowColor);
            }

            for (int i = 0; i < _chevronRenderers.Count; i++)
            {
                if (_chevronRenderers[i] != null)
                {
                    _chevronRenderers[i].sharedMaterial = chevronMat;
                }
            }

            for (int i = 0; i < _railRenderers.Count; i++)
            {
                if (_railRenderers[i] != null)
                {
                    _railRenderers[i].sharedMaterial = railMat;
                }
            }

            if (!active && _chevronRenderers.Count == 2)
            {
                _chevronRenderers[0].transform.localScale = Vector3.one * 0.76f;
                _chevronRenderers[1].transform.localScale = Vector3.one * 0.62f;
            }
        }

        public void SetErrorHighlight(bool highlighted)
        {
            _hasErrorHighlight = highlighted;
            _errorFlashTimer = 0f;

            if (!highlighted)
            {
                if (_baseRenderer != null && _defaultBaseMaterial != null)
                {
                    _baseRenderer.sharedMaterial = _defaultBaseMaterial;
                }
            }
            else if (_baseRenderer != null && _errorMaterial != null)
            {
                _baseRenderer.sharedMaterial = _errorMaterial;
            }
        }

        public void SetTargetSatisfied(bool satisfied)
        {
            _targetSatisfied = satisfied;
            if (satisfied)
            {
                _punchTimer = PunchDuration;
            }
            else if (TileType == TileType.Target && _accentRenderer != null)
            {
                _accentRenderer.transform.localScale = new Vector3(0.28f, 0.016f, 0.28f);
            }
        }

        private void Update()
        {
            if (_rotatablePivot != null)
            {
                _rotatablePivot.localRotation = Quaternion.Slerp(
                    _rotatablePivot.localRotation,
                    _targetRotation,
                    1f - Mathf.Exp(-RotationSpeed * Time.deltaTime));
            }

            if (_punchTimer > 0f)
            {
                _punchTimer = Mathf.Max(0f, _punchTimer - Time.deltaTime);
                float normalized = _punchTimer / PunchDuration;
                float scaleBoost = Mathf.Sin(normalized * Mathf.PI) * 0.07f;
                transform.localScale = Vector3.one * (1f + scaleBoost);
            }
            else if (transform.localScale != Vector3.one)
            {
                transform.localScale = Vector3.one;
            }

            if (_hasFlowHighlight && _chevronRenderers.Count == 2)
            {
                float wave = Mathf.Sin(Time.time * 5.2f - _flowStepOrder * 0.8f);
                _chevronRenderers[0].transform.localScale = Vector3.one * (0.78f + wave * 0.06f);
                _chevronRenderers[1].transform.localScale = Vector3.one * (0.64f - wave * 0.05f);
            }

            if (_floatingPortalRing != null)
            {
                float speed = _targetSatisfied ? 210f : 65f;
                float bob = Mathf.Sin(Time.time * (_targetSatisfied ? 6f : 2.8f)) * 0.03f;
                _floatingPortalRing.localPosition = new Vector3(0f, (_targetSatisfied ? 0.26f : 0.19f) + bob, 0f);
                _floatingPortalRing.Rotate(0f, speed * Time.deltaTime, 0f, Space.Self);
                float ringScale = _targetSatisfied ? 0.78f : 0.66f;
                _floatingPortalRing.localScale = new Vector3(ringScale, 1.15f, ringScale);
            }

            if (_hasErrorHighlight && _baseRenderer != null)
            {
                _errorFlashTimer += Time.deltaTime * 7f;
                bool flashOn = Mathf.Sin(_errorFlashTimer) >= -0.2f;
                _baseRenderer.sharedMaterial = flashOn ? _errorMaterial : _defaultBaseMaterial;
            }
            else if (_targetSatisfied && TileType == TileType.Target && _accentRenderer != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.16f;
                _accentRenderer.transform.localScale = new Vector3(0.36f * pulse, 0.022f, 0.36f * pulse);
            }
        }
    }
}
