using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FlowMaster.Presentation
{
    /// <summary>
    /// Builds the procedural Cyberpunk atmosphere: URP HDR Bloom + ACES Tonemapping + Vignette Volume,
    /// animated neon synth-grid floor plane, dual cyan/magenta neon rim lights, and floating cyber particles.
    /// Zero external assets required.
    /// </summary>
    public sealed class CyberpunkEnvironment : MonoBehaviour
    {
        private VolumeProfile _runtimeProfile;
        private Texture2D _gridTexture;
        private Material _gridMaterial;
        private Material _particleMaterial;
        private Renderer _gridRenderer;

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

        private void Start()
        {
            SetupPostProcessing();
            SetupNeonLighting();
            SetupSynthGridBackdrop();
            SetupAmbientParticles();
        }

        private void SetupPostProcessing()
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                UniversalAdditionalCameraData camData = cam.GetComponent<UniversalAdditionalCameraData>();
                if (camData != null)
                {
                    camData.renderPostProcessing = true;
                }
            }

            GameObject volGo = new GameObject("CyberpunkPostProcessVolume");
            volGo.transform.SetParent(transform, false);

            Volume volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            volume.weight = 1f;

            _runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            _runtimeProfile.name = "CyberpunkRuntimeProfile";

            // HDR Neon Bloom
            Bloom bloom = _runtimeProfile.Add<Bloom>(true);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.82f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 1.05f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.66f;
            bloom.tint.overrideState = true;
            bloom.tint.value = new Color(0.92f, 0.97f, 1.00f, 1f);

            // ACES Filmic Tonemapping for rich velvet blacks & saturated neon highlights
            Tonemapping tonemap = _runtimeProfile.Add<Tonemapping>(true);
            tonemap.mode.overrideState = true;
            tonemap.mode.value = TonemappingMode.ACES;

            // Deep midnight-violet vignette framing the cyberdeck
            Vignette vignette = _runtimeProfile.Add<Vignette>(true);
            vignette.color.overrideState = true;
            vignette.color.value = new Color(0.02f, 0.01f, 0.06f, 1f);
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.34f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.48f;

            // Subtle cyber-optic chromatic edge
            ChromaticAberration chroma = _runtimeProfile.Add<ChromaticAberration>(true);
            chroma.intensity.overrideState = true;
            chroma.intensity.value = 0.055f;

            volume.profile = _runtimeProfile;
        }

        private void SetupNeonLighting()
        {
            // Darken ambient environment so neon emissives and colored rim lights dominate
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.05f, 0.06f, 0.12f, 1f);

            Light mainDir = FindAnyObjectByType<Light>();
            if (mainDir != null && mainDir.type == LightType.Directional)
            {
                mainDir.transform.rotation = Quaternion.Euler(56f, -24f, 0f);
                mainDir.intensity = 0.72f;
                mainDir.color = new Color(0.74f, 0.86f, 1.0f, 1f);
            }

            // Electric Cyan neon accent rim light (top-left)
            CreateAccentLight("CyanRimLight", new Vector3(-5.8f, 4.2f, 4.6f), new Color(0.0f, 0.88f, 1.0f, 1f), 14f, 18f);

            // Hot Magenta neon accent rim light (bottom-right)
            CreateAccentLight("MagentaRimLight", new Vector3(5.8f, 3.8f, -4.8f), new Color(1.0f, 0.12f, 0.56f, 1f), 14f, 18f);
        }

        private void CreateAccentLight(string name, Vector3 position, Color color, float intensity, float range)
        {
            GameObject lightGo = new GameObject(name);
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.position = position;

            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }

        private void SetupSynthGridBackdrop()
        {
            _gridTexture = BuildCyberGridTexture(256);

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _gridMaterial = new Material(litShader)
            {
                name = "Mat_CyberSynthGrid"
            };

            if (_gridMaterial.HasProperty(BaseColorId)) _gridMaterial.SetColor(BaseColorId, new Color(0.03f, 0.03f, 0.07f, 1f));
            if (_gridMaterial.HasProperty(BaseMapId)) _gridMaterial.SetTexture(BaseMapId, _gridTexture);
            if (_gridMaterial.HasProperty(MainTexId)) _gridMaterial.SetTexture(MainTexId, _gridTexture);
            if (_gridMaterial.HasProperty(MetallicId)) _gridMaterial.SetFloat(MetallicId, 0.65f);
            if (_gridMaterial.HasProperty(SmoothnessId)) _gridMaterial.SetFloat(SmoothnessId, 0.78f);

            if (_gridMaterial.HasProperty(EmissionColorId))
            {
                _gridMaterial.EnableKeyword("_EMISSION");
                _gridMaterial.SetColor(EmissionColorId, new Color(0.28f, 0.45f, 0.95f, 1f));
                if (_gridMaterial.HasProperty(EmissionMapId))
                {
                    _gridMaterial.SetTexture(EmissionMapId, _gridTexture);
                }
            }

            _gridMaterial.mainTextureScale = new Vector2(18f, 18f);

            GameObject plane = VisualFactory.CreatePrimitiveNoCollider(PrimitiveType.Quad, "CyberSynthFloor", transform);
            plane.transform.localPosition = new Vector3(0f, -1.05f, 0f);
            plane.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            plane.transform.localScale = new Vector3(38f, 38f, 1f);

            _gridRenderer = plane.GetComponent<Renderer>();
            _gridRenderer.sharedMaterial = _gridMaterial;
            _gridRenderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void SetupAmbientParticles()
        {
            GameObject psGo = new GameObject("CyberDataSparks");
            psGo.transform.SetParent(transform, false);
            psGo.transform.localPosition = new Vector3(0f, -0.8f, 0f);

            ParticleSystem ps = psGo.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.22f, 0.55f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.095f);
            main.maxParticles = 45;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.0f, 0.95f, 1.0f, 0.65f),
                new Color(1.0f, 0.16f, 0.58f, 0.65f));

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 8f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(11f, 0.5f, 15f);

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.y = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.75f, 0.25f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            ParticleSystemRenderer renderer = psGo.GetComponent<ParticleSystemRenderer>();
            Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            _particleMaterial = new Material(shader) { name = "Mat_CyberSpark" };
            renderer.sharedMaterial = _particleMaterial;
        }

        private static Texture2D BuildCyberGridTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "Tex_CyberSynthGrid",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            Color bg = new Color(0.01f, 0.012f, 0.03f, 1f);
            Color minorLine = new Color(0.10f, 0.24f, 0.42f, 1f);
            Color majorLine = new Color(0.20f, 0.58f, 0.85f, 1f);
            Color nodeDot = new Color(0.85f, 0.16f, 0.62f, 1f);

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isMajor = x < 3 || y < 3;
                    bool isMinor = (x >= size / 2 - 1 && x <= size / 2) || (y >= size / 2 - 1 && y <= size / 2);
                    bool isNode = x < 7 && y < 7;

                    Color c = bg;
                    if (isMinor) c = minorLine;
                    if (isMajor) c = majorLine;
                    if (isNode) c = nodeDot;
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true);
            return tex;
        }

        private void Update()
        {
            if (_gridMaterial != null)
            {
                // Very slow hypnotic synthwave grid drift
                Vector2 offset = new Vector2(0f, Time.time * 0.08f);
                _gridMaterial.mainTextureOffset = offset;
            }
        }

        private void OnDestroy()
        {
            if (_runtimeProfile != null) Destroy(_runtimeProfile);
            if (_gridTexture != null) Destroy(_gridTexture);
            if (_gridMaterial != null) Destroy(_gridMaterial);
            if (_particleMaterial != null) Destroy(_particleMaterial);
        }
    }
}
