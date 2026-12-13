using System.Collections.Generic;
using UnityEngine;
using FlowMaster.Core;
using FlowMaster.Data;

namespace FlowMaster.Presentation
{
    /// <summary>
    /// Creates and caches Cyberpunk URP Lit & HDR Emissive materials from a <see cref="ColorPaletteSO"/>.
    /// High-contrast dark metallic carbon surfaces make HDR neon paths, spheres, and portals pop under URP Bloom.
    /// </summary>
    public sealed class MaterialLibrary
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

        private readonly ColorPaletteSO _palette;
        private readonly Shader _urpLitShader;
        private readonly Shader _unlitShader;

        private readonly List<Material> _createdMaterials = new List<Material>();
        private readonly Dictionary<FlowColor, Material> _sphereMaterials = new Dictionary<FlowColor, Material>();
        private readonly Dictionary<FlowColor, Material> _targetRingMaterials = new Dictionary<FlowColor, Material>();
        private readonly Dictionary<FlowColor, Material> _sourceAccentMaterials = new Dictionary<FlowColor, Material>();
        private readonly Dictionary<FlowColor, Material> _flowChevronMaterials = new Dictionary<FlowColor, Material>();
        private readonly Dictionary<FlowColor, Material> _flowRailMaterials = new Dictionary<FlowColor, Material>();
        private readonly Dictionary<FlowColor, Material> _trailMaterials = new Dictionary<FlowColor, Material>();
        private readonly Dictionary<FlowColor, Material> _laserMaterials = new Dictionary<FlowColor, Material>();

        public Material BoardFrameMaterial { get; private set; }
        public Material BoardTrimMaterial { get; private set; }
        public Material DeckNeonTrimMaterial { get; private set; }
        public Material EmptyTileMaterial { get; private set; }
        public Material EmptyNodeDotMaterial { get; private set; }
        public Material ConveyorBaseMaterial { get; private set; }
        public Material ConveyorGrooveMaterial { get; private set; }
        public Material ConveyorArrowMaterial { get; private set; }
        public Material ConveyorRailMaterial { get; private set; }
        public Material BlockedPillarMaterial { get; private set; }
        public Material BlockedCapMaterial { get; private set; }
        public Material BarrierHazardMaterial { get; private set; }
        public Material ErrorHighlightMaterial { get; private set; }
        public Material ConflictHighlightMaterial { get; private set; }

        public MaterialLibrary(ColorPaletteSO palette = null)
        {
            // Ignore outdated pre-Cyberpunk serialized palettes so the Cyberpunk look always applies cleanly
            _palette = (palette != null && palette.PaletteVersion >= ColorPaletteSO.LatestPaletteVersion)
                ? palette
                : null;

            _urpLitShader = Shader.Find("Universal Render Pipeline/Lit")
                            ?? Shader.Find("Standard");
            _unlitShader = Shader.Find("Sprites/Default")
                           ?? Shader.Find("Universal Render Pipeline/Unlit")
                           ?? _urpLitShader;

            BuildBaseMaterials();
        }

        private void BuildBaseMaterials()
        {
            Color boardFrame = _palette != null ? _palette.BoardFrameColor : new Color(0.03f, 0.035f, 0.075f, 1f);
            Color emptyTile = _palette != null ? _palette.EmptyTileColor : new Color(0.045f, 0.052f, 0.095f, 1f);
            Color conveyorBase = _palette != null ? _palette.ConveyorBaseColor : new Color(0.075f, 0.090f, 0.155f, 1f);
            Color conveyorArrow = _palette != null ? _palette.ConveyorArrowColor : new Color(0.22f, 0.31f, 0.48f, 1f);
            Color conveyorArrowEmission = _palette != null ? _palette.ConveyorArrowEmission : new Color(0.03f, 0.08f, 0.16f, 1f);
            Color blockedColor = _palette != null ? _palette.BlockedPillarColor : new Color(0.06f, 0.055f, 0.11f, 1f);
            Color errorColor = _palette != null ? _palette.ErrorHighlightColor : new Color(1.00f, 0.12f, 0.28f, 1f);
            Color conflictColor = _palette != null ? _palette.ConflictHighlightColor : new Color(1.00f, 0.52f, 0.06f, 1f);
            Color deckRimEmission = _palette != null ? _palette.DeckRimEmission : new Color(0.10f, 0.85f, 1.45f, 1f);
            Color hazardEmission = _palette != null ? _palette.BarrierHazardEmission : new Color(1.95f, 0.12f, 0.58f, 1f);

            BoardFrameMaterial = CreateLitMaterial("Mat_CyberDeckFrame", boardFrame, Color.black, 0.72f, 0.84f);
            BoardTrimMaterial = CreateLitMaterial("Mat_CyberDeckBevel", new Color(0.10f, 0.13f, 0.22f, 1f), Color.black, 0.78f, 0.86f);
            DeckNeonTrimMaterial = CreateLitMaterial("Mat_CyberDeckNeonRim", new Color(0.10f, 0.86f, 1.0f, 1f), deckRimEmission, 0.10f, 0.90f);

            EmptyTileMaterial = CreateLitMaterial("Mat_EmptySocket", emptyTile, Color.black, 0.35f, 0.52f);
            EmptyNodeDotMaterial = CreateLitMaterial("Mat_EmptyNodeDot", new Color(0.14f, 0.24f, 0.38f, 1f), new Color(0.04f, 0.14f, 0.26f, 1f), 0.10f, 0.70f);

            ConveyorBaseMaterial = CreateLitMaterial("Mat_CyberConveyorBase", conveyorBase, Color.black, 0.52f, 0.78f);
            ConveyorGrooveMaterial = CreateLitMaterial("Mat_CyberConveyorGroove", new Color(0.035f, 0.045f, 0.085f, 1f), Color.black, 0.30f, 0.55f);
            ConveyorArrowMaterial = CreateLitMaterial("Mat_CyberChevronIdle", conveyorArrow, conveyorArrowEmission, 0.20f, 0.72f);
            ConveyorRailMaterial = CreateLitMaterial("Mat_CyberRailIdle", new Color(0.13f, 0.18f, 0.28f, 1f), Color.black, 0.65f, 0.80f);

            BlockedPillarMaterial = CreateLitMaterial("Mat_FirewallBody", blockedColor, Color.black, 0.70f, 0.75f);
            BlockedCapMaterial = CreateLitMaterial("Mat_FirewallCap", new Color(0.15f, 0.14f, 0.24f, 1f), Color.black, 0.82f, 0.88f);
            BarrierHazardMaterial = CreateLitMaterial("Mat_FirewallHazard", new Color(1.0f, 0.12f, 0.50f, 1f), hazardEmission, 0.10f, 0.90f);

            ErrorHighlightMaterial = CreateLitMaterial("Mat_CyberError", errorColor, errorColor * 2.6f, 0.10f, 0.85f);
            ConflictHighlightMaterial = CreateLitMaterial("Mat_CyberConflict", conflictColor, conflictColor * 2.1f, 0.12f, 0.85f);
        }

        public Material GetSphereMaterial(FlowColor flowColor)
        {
            if (!_sphereMaterials.TryGetValue(flowColor, out Material mat))
            {
                Color baseColor = Color.Lerp(GetBaseColor(flowColor), Color.white, 0.20f);
                Color emission = GetEmissionColor(flowColor) * 1.15f;
                mat = CreateLitMaterial($"Mat_CyberSphere_{flowColor}", baseColor, emission, 0.05f, 0.95f);
                _sphereMaterials[flowColor] = mat;
            }

            return mat;
        }

        public Material GetTargetRingMaterial(FlowColor flowColor)
        {
            if (!_targetRingMaterials.TryGetValue(flowColor, out Material mat))
            {
                Color baseColor = GetBaseColor(flowColor);
                Color emission = GetEmissionColor(flowColor) * 0.95f;
                mat = CreateLitMaterial($"Mat_CyberPortal_{flowColor}", baseColor, emission, 0.12f, 0.90f);
                _targetRingMaterials[flowColor] = mat;
            }

            return mat;
        }

        public Material GetSourceAccentMaterial(FlowColor flowColor)
        {
            if (!_sourceAccentMaterials.TryGetValue(flowColor, out Material mat))
            {
                Color baseColor = GetBaseColor(flowColor);
                Color emission = GetEmissionColor(flowColor) * 0.65f;
                mat = CreateLitMaterial($"Mat_CyberEmitter_{flowColor}", baseColor, emission, 0.20f, 0.85f);
                _sourceAccentMaterials[flowColor] = mat;
            }

            return mat;
        }

        public Material GetFlowChevronMaterial(FlowColor flowColor)
        {
            if (!_flowChevronMaterials.TryGetValue(flowColor, out Material mat))
            {
                Color baseColor = Color.Lerp(GetBaseColor(flowColor), Color.white, 0.22f);
                Color emission = GetEmissionColor(flowColor) * 0.82f;
                mat = CreateLitMaterial($"Mat_CyberChevronActive_{flowColor}", baseColor, emission, 0.10f, 0.90f);
                _flowChevronMaterials[flowColor] = mat;
            }

            return mat;
        }

        public Material GetFlowRailMaterial(FlowColor flowColor)
        {
            if (!_flowRailMaterials.TryGetValue(flowColor, out Material mat))
            {
                Color baseColor = GetBaseColor(flowColor);
                Color emission = GetEmissionColor(flowColor) * 0.55f;
                mat = CreateLitMaterial($"Mat_CyberRailActive_{flowColor}", baseColor, emission, 0.25f, 0.85f);
                _flowRailMaterials[flowColor] = mat;
            }

            return mat;
        }

        public Material GetTrailMaterial(FlowColor flowColor)
        {
            if (!_trailMaterials.TryGetValue(flowColor, out Material mat))
            {
                mat = new Material(_unlitShader) { name = $"Mat_CyberTrail_{flowColor}" };
                Color c = GetBaseColor(flowColor);
                if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, c);
                if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, c);
                _createdMaterials.Add(mat);
                _trailMaterials[flowColor] = mat;
            }

            return mat;
        }

        public Material GetLaserBeamMaterial(FlowColor flowColor)
        {
            if (!_laserMaterials.TryGetValue(flowColor, out Material mat))
            {
                Color baseColor = Color.Lerp(GetBaseColor(flowColor), Color.white, 0.25f);
                Color emission = GetEmissionColor(flowColor) * 0.95f;
                mat = CreateLitMaterial($"Mat_CyberLaser_{flowColor}", baseColor, emission, 0.0f, 0.95f);
                _laserMaterials[flowColor] = mat;
            }

            return mat;
        }

        public Color GetBaseColor(FlowColor flowColor)
        {
            return _palette != null
                ? _palette.GetBaseColor(flowColor)
                : ColorPaletteSO.GetDefaultBaseColor(flowColor);
        }

        public Color GetEmissionColor(FlowColor flowColor)
        {
            return _palette != null
                ? _palette.GetEmissionColor(flowColor)
                : ColorPaletteSO.GetDefaultEmissionColor(flowColor);
        }

        private Material CreateLitMaterial(string name, Color baseColor, Color emissionColor, float metallic, float smoothness)
        {
            Material mat = new Material(_urpLitShader)
            {
                name = name
            };

            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, baseColor);
            if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, baseColor);
            if (mat.HasProperty(MetallicId)) mat.SetFloat(MetallicId, metallic);
            if (mat.HasProperty(SmoothnessId)) mat.SetFloat(SmoothnessId, smoothness);

            if (emissionColor.maxColorComponent > 0.001f && mat.HasProperty(EmissionColorId))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor(EmissionColorId, emissionColor);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            _createdMaterials.Add(mat);
            return mat;
        }

        public void Dispose()
        {
            for (int i = 0; i < _createdMaterials.Count; i++)
            {
                if (_createdMaterials[i] != null)
                {
                    Object.Destroy(_createdMaterials[i]);
                }
            }

            _createdMaterials.Clear();
            _sphereMaterials.Clear();
            _targetRingMaterials.Clear();
            _sourceAccentMaterials.Clear();
            _flowChevronMaterials.Clear();
            _flowRailMaterials.Clear();
            _trailMaterials.Clear();
            _laserMaterials.Clear();
        }
    }
}
