using System;
using UnityEngine;
using FlowMaster.Core;

namespace FlowMaster.Data
{
    /// <summary>
    /// Cyberpunk neon URP color palette mapping logical <see cref="FlowColor"/> values
    /// to deep obsidian tech surfaces and high-intensity HDR emissives for URP Bloom.
    /// </summary>
    [CreateAssetMenu(fileName = "FlowColorPalette", menuName = "Flow Master/Color Palette")]
    public sealed class ColorPaletteSO : ScriptableObject
    {
        public const int LatestPaletteVersion = 2;

        [Serializable]
        public struct FlowColorEntry
        {
            public FlowColor FlowColor;
            public Color BaseColor;
            [ColorUsage(false, true)]
            public Color EmissionColor;
        }

        [HideInInspector]
        public int PaletteVersion = LatestPaletteVersion;

        [Header("Cyberdeck Surface Colors")]
        public Color BoardFrameColor = new Color(0.03f, 0.035f, 0.075f, 1f);
        public Color EmptyTileColor = new Color(0.045f, 0.052f, 0.095f, 1f);
        public Color ConveyorBaseColor = new Color(0.075f, 0.090f, 0.155f, 1f);
        public Color ConveyorArrowColor = new Color(0.22f, 0.31f, 0.48f, 1f);
        public Color ConveyorArrowEmission = new Color(0.03f, 0.08f, 0.16f, 1f);
        public Color BlockedPillarColor = new Color(0.06f, 0.055f, 0.11f, 1f);
        public Color ErrorHighlightColor = new Color(1.00f, 0.12f, 0.28f, 1f);
        public Color ConflictHighlightColor = new Color(1.00f, 0.52f, 0.06f, 1f);

        [Header("Cyberpunk Neon Accents")]
        [ColorUsage(false, true)]
        public Color DeckRimEmission = new Color(0.10f, 0.85f, 1.45f, 1f);
        [ColorUsage(false, true)]
        public Color BarrierHazardEmission = new Color(1.95f, 0.12f, 0.58f, 1f);

        [Header("Neon Energy Streams")]
        public FlowColorEntry[] Entries = new FlowColorEntry[]
        {
            new FlowColorEntry
            {
                FlowColor = FlowColor.Cyan,
                BaseColor = new Color(0.00f, 0.94f, 1.00f, 1f),
                EmissionColor = new Color(0.05f, 2.35f, 3.10f, 1f)
            },
            new FlowColorEntry
            {
                FlowColor = FlowColor.Coral,
                BaseColor = new Color(1.00f, 0.16f, 0.54f, 1f),
                EmissionColor = new Color(3.00f, 0.18f, 1.15f, 1f)
            },
            new FlowColorEntry
            {
                FlowColor = FlowColor.Amber,
                BaseColor = new Color(1.00f, 0.84f, 0.05f, 1f),
                EmissionColor = new Color(2.85f, 1.95f, 0.05f, 1f)
            },
            new FlowColorEntry
            {
                FlowColor = FlowColor.Emerald,
                BaseColor = new Color(0.05f, 1.00f, 0.56f, 1f),
                EmissionColor = new Color(0.08f, 2.75f, 1.25f, 1f)
            },
            new FlowColorEntry
            {
                FlowColor = FlowColor.Violet,
                BaseColor = new Color(0.72f, 0.26f, 1.00f, 1f),
                EmissionColor = new Color(1.85f, 0.45f, 3.10f, 1f)
            }
        };

        public Color GetBaseColor(FlowColor flowColor)
        {
            if (Entries != null)
            {
                for (int i = 0; i < Entries.Length; i++)
                {
                    if (Entries[i].FlowColor == flowColor)
                    {
                        return Entries[i].BaseColor;
                    }
                }
            }

            return GetDefaultBaseColor(flowColor);
        }

        public Color GetEmissionColor(FlowColor flowColor)
        {
            if (Entries != null)
            {
                for (int i = 0; i < Entries.Length; i++)
                {
                    if (Entries[i].FlowColor == flowColor)
                    {
                        return Entries[i].EmissionColor;
                    }
                }
            }

            return GetDefaultEmissionColor(flowColor);
        }

        public static Color GetDefaultBaseColor(FlowColor flowColor)
        {
            switch (flowColor)
            {
                case FlowColor.Cyan: return new Color(0.00f, 0.94f, 1.00f, 1f);
                case FlowColor.Coral: return new Color(1.00f, 0.16f, 0.54f, 1f);
                case FlowColor.Amber: return new Color(1.00f, 0.84f, 0.05f, 1f);
                case FlowColor.Emerald: return new Color(0.05f, 1.00f, 0.56f, 1f);
                case FlowColor.Violet: return new Color(0.72f, 0.26f, 1.00f, 1f);
                default: return Color.white;
            }
        }

        public static Color GetDefaultEmissionColor(FlowColor flowColor)
        {
            switch (flowColor)
            {
                case FlowColor.Cyan: return new Color(0.05f, 2.35f, 3.10f, 1f);
                case FlowColor.Coral: return new Color(3.00f, 0.18f, 1.15f, 1f);
                case FlowColor.Amber: return new Color(2.85f, 1.95f, 0.05f, 1f);
                case FlowColor.Emerald: return new Color(0.08f, 2.75f, 1.25f, 1f);
                case FlowColor.Violet: return new Color(1.85f, 0.45f, 3.10f, 1f);
                default: return Color.black;
            }
        }
    }
}
