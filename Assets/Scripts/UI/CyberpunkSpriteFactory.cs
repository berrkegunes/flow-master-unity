using UnityEngine;

namespace FlowMaster.UI
{
    /// <summary>
    /// Generates crisp 9-sliced procedural chamfered (45-degree cut-corner) Cyberpunk UI sprites at runtime.
    /// Eliminates plain rectangular default Unity UI look without external texture packs.
    /// </summary>
    public static class CyberpunkSpriteFactory
    {
        private static Sprite _chamferFillSprite;
        private static Sprite _chamferBorderSprite;

        /// <summary>
        /// Solid white chamfered rectangle (9-sliced) for translucent obsidian glass panels and button fills.
        /// </summary>
        public static Sprite GetChamferFillSprite()
        {
            if (_chamferFillSprite == null)
            {
                _chamferFillSprite = CreateChamferedSprite("CyberChamferFill", 64, 14, 0, filled: true);
            }

            return _chamferFillSprite;
        }

        /// <summary>
        /// Hollow white chamfered neon outline (9-sliced) layered on top of panels and buttons for sharp neon frames.
        /// </summary>
        public static Sprite GetChamferBorderSprite()
        {
            if (_chamferBorderSprite == null)
            {
                _chamferBorderSprite = CreateChamferedSprite("CyberChamferBorder", 64, 14, 3, filled: false);
            }

            return _chamferBorderSprite;
        }

        private static Sprite CreateChamferedSprite(string name, int size, int cut, int borderThickness, bool filled)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            int max = size - 1;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Cut top-left and bottom-right corners symmetrically (or all 4 corners for clean sci-fi tech)
                    int dTL = x + (max - y);
                    int dBR = (max - x) + y;
                    int dTR = (max - x) + (max - y);
                    int dBL = x + y;

                    // Asymmetric Cyberpunk cut: larger bevel on TL & BR, crisp micro-bevel on TR & BL
                    int smallCut = cut / 3;
                    bool insideOuter = dTL >= cut && dBR >= cut && dTR >= smallCut && dBL >= smallCut;

                    if (!insideOuter)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    if (filled)
                    {
                        pixels[y * size + x] = Color.white;
                        continue;
                    }

                    int t = borderThickness;
                    bool insideInner =
                        x >= t && x <= max - t &&
                        y >= t && y <= max - t &&
                        dTL >= cut + t + 1 &&
                        dBR >= cut + t + 1 &&
                        dTR >= smallCut + t + 1 &&
                        dBL >= smallCut + t + 1;

                    pixels[y * size + x] = insideInner ? Color.clear : Color.white;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            float slice = cut + 4f;
            Vector4 border = new Vector4(slice, slice, slice, slice);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }
    }
}
