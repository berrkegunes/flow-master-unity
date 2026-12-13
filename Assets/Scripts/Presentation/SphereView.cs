using UnityEngine;
using FlowMaster.Core;

namespace FlowMaster.Presentation
{
    /// <summary>
    /// Cyberpunk energy sphere with HDR plasma core, dual counter-rotating gyroscopic neon rings,
    /// dynamic colored PointLight illuminating surrounding metallic tiles, and glowing ribbon trail.
    /// </summary>
    public sealed class SphereView : MonoBehaviour
    {
        public int SphereId { get; private set; }
        public FlowColor FlowColor { get; private set; }

        private Renderer _coreRenderer;
        private Material _defaultMaterial;
        private Material _errorMaterial;
        private Transform _visualRoot;
        private Transform _gyroRingA;
        private Transform _gyroRingB;
        private Light _neonLight;
        private Color _defaultLightColor;
        private TrailRenderer _trail;

        private Vector3 _fromPos;
        private Vector3 _toPos;
        private SphereStatus _status = SphereStatus.Ready;
        private float _hoverPhase;
        private float _failShakeTimer;

        private const float BaseHeight = 0.42f;
        private const float SphereDiameter = 0.40f;
        private const float FailShakeDuration = 0.45f;

        public void Initialize(SphereState state, Vector3 startWorldPos, MaterialLibrary materials)
        {
            SphereId = state.Id;
            FlowColor = state.Color;
            _hoverPhase = state.Id * 1.45f;
            _defaultMaterial = materials.GetSphereMaterial(state.Color);
            _errorMaterial = materials.ErrorHighlightMaterial;
            _defaultLightColor = materials.GetBaseColor(state.Color);

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }

            GameObject root = new GameObject("SphereVisual");
            root.transform.SetParent(transform, false);
            _visualRoot = root.transform;

            // Glowing HDR plasma core
            GameObject core = VisualFactory.CreatePrimitiveNoCollider(PrimitiveType.Sphere, "PlasmaCore", _visualRoot);
            core.transform.localScale = Vector3.one * SphereDiameter;
            _coreRenderer = core.GetComponent<Renderer>();
            _coreRenderer.sharedMaterial = _defaultMaterial;
            _coreRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Dual tilted counter-rotating gyroscopic neon rings
            Material ringMat = materials.GetTargetRingMaterial(state.Color);
            GameObject ringA = VisualFactory.CreateRingVisual(_visualRoot, "GyroRingA", ringMat, Vector3.zero, new Vector3(0.60f, 0.85f, 0.60f));
            ringA.transform.localRotation = Quaternion.Euler(28f, 0f, 14f);
            _gyroRingA = ringA.transform;

            GameObject ringB = VisualFactory.CreateRingVisual(_visualRoot, "GyroRingB", ringMat, Vector3.zero, new Vector3(0.54f, 0.75f, 0.54f));
            ringB.transform.localRotation = Quaternion.Euler(-34f, 45f, -20f);
            _gyroRingB = ringB.transform;

            // Real-time colored neon PointLight casting glow onto surrounding metallic deck tiles
            GameObject lightGo = new GameObject("NeonPointLight");
            lightGo.transform.SetParent(_visualRoot, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            _neonLight = lightGo.AddComponent<Light>();
            _neonLight.type = LightType.Point;
            _neonLight.color = _defaultLightColor;
            _neonLight.intensity = 2.6f;
            _neonLight.range = 3.2f;
            _neonLight.shadows = LightShadows.None;

            SetupTrail(materials, state.Color);
            SnapToPosition(startWorldPos, SphereStatus.Ready);
        }

        private void SetupTrail(MaterialLibrary materials, FlowColor flowColor)
        {
            _trail = GetComponent<TrailRenderer>();
            if (_trail == null)
            {
                _trail = gameObject.AddComponent<TrailRenderer>();
            }

            _trail.time = 0.45f;
            _trail.startWidth = 0.24f;
            _trail.endWidth = 0.02f;
            _trail.minVertexDistance = 0.04f;
            _trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _trail.receiveShadows = false;
            _trail.sharedMaterial = materials.GetTrailMaterial(flowColor);

            Color c = materials.GetBaseColor(flowColor);
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.Lerp(c, Color.white, 0.35f), 0f), new GradientColorKey(c, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.0f, 1f) });
            _trail.colorGradient = grad;
            _trail.emitting = false;
            _trail.Clear();
        }

        public void SnapToPosition(Vector3 worldPos, SphereStatus status)
        {
            Vector3 elevated = Elevate(worldPos);
            _fromPos = elevated;
            _toPos = elevated;
            _status = status;
            _failShakeTimer = 0f;

            transform.position = elevated;
            if (_visualRoot != null)
            {
                _visualRoot.localPosition = Vector3.zero;
                _visualRoot.localScale = Vector3.one;
            }

            if (_coreRenderer != null && _defaultMaterial != null)
            {
                _coreRenderer.sharedMaterial = _defaultMaterial;
            }

            if (_neonLight != null)
            {
                _neonLight.color = _defaultLightColor;
                _neonLight.intensity = 2.6f;
            }

            if (_trail != null)
            {
                _trail.emitting = false;
                _trail.Clear();
            }
        }

        public void SetStepSegment(Vector3 fromWorldPos, Vector3 toWorldPos, SphereStatus status)
        {
            _fromPos = Elevate(fromWorldPos);
            _status = status;

            if (status == SphereStatus.Failed)
            {
                Vector3 targetElevated = Elevate(toWorldPos);
                _toPos = Vector3.Lerp(_fromPos, targetElevated, 0.46f);
                _failShakeTimer = FailShakeDuration;
            }
            else
            {
                _toPos = Elevate(toWorldPos);
                _failShakeTimer = 0f;
            }

            if (_coreRenderer != null)
            {
                _coreRenderer.sharedMaterial = status == SphereStatus.Failed && _errorMaterial != null
                    ? _errorMaterial
                    : _defaultMaterial;
            }

            if (_neonLight != null)
            {
                _neonLight.color = status == SphereStatus.Failed ? new Color(1f, 0.12f, 0.25f) : _defaultLightColor;
                _neonLight.intensity = status == SphereStatus.ReachedTarget ? 4.0f : 3.0f;
            }

            if (_trail != null)
            {
                _trail.emitting = status == SphereStatus.Moving || status == SphereStatus.ReachedTarget;
            }
        }

        public void ApplyInterpolation(float normalizedTickProgress)
        {
            float t = Mathf.Clamp01(normalizedTickProgress);
            if (_status == SphereStatus.Failed)
            {
                t = 1f - Mathf.Pow(1f - Mathf.Clamp01(t * 2.2f), 3f);
            }
            else if (_status == SphereStatus.ReachedTarget)
            {
                t = Mathf.SmoothStep(0f, 1f, t);
            }

            transform.position = Vector3.LerpUnclamped(_fromPos, _toPos, t);

            if (_status == SphereStatus.ReachedTarget && t >= 0.99f && _trail != null)
            {
                _trail.emitting = false;
            }
        }

        private void Update()
        {
            if (_visualRoot == null)
            {
                return;
            }

            // Counter-rotate gyroscopic neon rings continuously
            float ringSpin = _status == SphereStatus.Moving ? 240f : (_status == SphereStatus.ReachedTarget ? 180f : 110f);
            if (_gyroRingA != null) _gyroRingA.Rotate(ringSpin * 0.45f * Time.deltaTime, ringSpin * Time.deltaTime, 0f, Space.Self);
            if (_gyroRingB != null) _gyroRingB.Rotate(-ringSpin * 0.6f * Time.deltaTime, -ringSpin * 0.85f * Time.deltaTime, 0f, Space.Self);

            if (_status == SphereStatus.Failed)
            {
                if (_failShakeTimer > 0f)
                {
                    _failShakeTimer = Mathf.Max(0f, _failShakeTimer - Time.deltaTime);
                    float intensity = (_failShakeTimer / FailShakeDuration) * 0.09f;
                    _visualRoot.localPosition = new Vector3(
                        Mathf.Sin(Time.time * 58f) * intensity,
                        0f,
                        Mathf.Cos(Time.time * 49f) * intensity);
                }
                else
                {
                    _visualRoot.localPosition = Vector3.zero;
                }

                if (_coreRenderer != null && _errorMaterial != null)
                {
                    bool flash = Mathf.Sin(Time.time * 14f) >= 0f;
                    _coreRenderer.sharedMaterial = flash ? _errorMaterial : _defaultMaterial;
                }
                return;
            }

            if (_status == SphereStatus.ReachedTarget)
            {
                float pulse = 1.06f + Mathf.Sin(Time.time * 5.5f + _hoverPhase) * 0.06f;
                _visualRoot.localPosition = new Vector3(0f, -0.10f, 0f);
                _visualRoot.localScale = Vector3.one * pulse;
                return;
            }

            float bob = Mathf.Sin(Time.time * 3.4f + _hoverPhase) * 0.032f;
            _visualRoot.localPosition = new Vector3(0f, bob, 0f);
            _visualRoot.localScale = Vector3.one;
        }

        private static Vector3 Elevate(Vector3 boardPos)
        {
            return new Vector3(boardPos.x, boardPos.y + BaseHeight, boardPos.z);
        }
    }
}
