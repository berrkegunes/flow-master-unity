using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FlowMaster.Gameplay;

namespace FlowMaster.UI
{
    /// <summary>
    /// Chamfered Cyberpunk neon portrait HUD with obsidian glass frames, glowing borders,
    /// telemetry status pill, and a clean context-aware 2-button dock.
    /// </summary>
    public sealed class GameHudView : MonoBehaviour
    {
        public event Action OnPrimaryActionClicked;
        public event Action OnSecondaryActionClicked;
        public event Action OnPreviousLevelClicked;
        public event Action OnNextLevelClicked;

        private TextMeshProUGUI _levelLabel;
        private TextMeshProUGUI _statusText;
        private TextMeshProUGUI _hintText;
        private Image _statusBannerFill;
        private Image _statusBannerBorder;

        private Button _primaryButton;
        private Image _primaryButtonFill;
        private Image _primaryButtonBorder;
        private TextMeshProUGUI _primaryButtonLabel;

        private Button _secondaryButton;
        private Image _secondaryButtonBorder;
        private TextMeshProUGUI _secondaryButtonLabel;

        private Button _prevLevelButton;
        private Button _nextLevelButton;

        private bool _built;

        // Cyberpunk UI Palette
        private static readonly Color GlassDarkFill = new Color(0.035f, 0.045f, 0.095f, 0.88f);
        private static readonly Color NeonCyan = new Color(0.00f, 0.94f, 1.00f, 1f);
        private static readonly Color NeonMagenta = new Color(1.00f, 0.16f, 0.56f, 1f);
        private static readonly Color NeonEmerald = new Color(0.05f, 1.00f, 0.58f, 1f);
        private static readonly Color NeonAmber = new Color(1.00f, 0.72f, 0.08f, 1f);
        private static readonly Color SubtleCyanBorder = new Color(0.00f, 0.80f, 0.95f, 0.55f);

        private static readonly Color PlanningFill = new Color(0.04f, 0.06f, 0.13f, 0.86f);
        private static readonly Color RunningFill = new Color(0.02f, 0.16f, 0.24f, 0.90f);
        private static readonly Color WonFill = new Color(0.02f, 0.20f, 0.14f, 0.92f);
        private static readonly Color FailedFill = new Color(0.24f, 0.03f, 0.10f, 0.92f);

        private static readonly Color StartBtnFill = new Color(0.00f, 0.34f, 0.44f, 0.92f);
        private static readonly Color NextBtnFill = new Color(0.03f, 0.36f, 0.22f, 0.92f);
        private static readonly Color RestartBtnFill = new Color(0.36f, 0.14f, 0.05f, 0.92f);

        public void EnsureBuilt()
        {
            if (_built)
            {
                return;
            }

            _built = true;
            BuildPortraitCanvas();
        }

        public void SetLevelTitle(string levelTitle, int currentIndex, int totalLevels)
        {
            EnsureBuilt();
            if (_levelLabel != null)
            {
                _levelLabel.text = levelTitle;
            }

            bool hasMultiple = totalLevels > 1;
            if (_prevLevelButton != null) _prevLevelButton.interactable = hasMultiple;
            if (_nextLevelButton != null) _nextLevelButton.interactable = hasMultiple;
        }

        public void UpdatePhase(GamePhase phase, string statusMessage)
        {
            EnsureBuilt();

            if (_statusText != null)
            {
                _statusText.text = statusMessage.ToUpperInvariant();
            }

            switch (phase)
            {
                case GamePhase.Planning:
                    SetStatusStyle(PlanningFill, SubtleCyanBorder, new Color(0.78f, 0.95f, 1f, 1f));
                    SetPrimaryButton("START", StartBtnFill, NeonCyan, true);
                    SetSecondaryButton("RESET", SubtleCyanBorder, true);
                    SetHint("TAP TILES TO ROTATE 90°  //  LASER SHOWS LIVE CIRCUIT");
                    break;

                case GamePhase.Running:
                    SetStatusStyle(RunningFill, NeonCyan, NeonCyan);
                    SetPrimaryButton("RESTART", RestartBtnFill, NeonAmber, true);
                    SetSecondaryButton("RESET", new Color(0.3f, 0.35f, 0.45f, 0.35f), false);
                    SetHint("TRANSMITTING ENERGY STREAMS...");
                    break;

                case GamePhase.Won:
                    SetStatusStyle(WonFill, NeonEmerald, NeonEmerald);
                    SetPrimaryButton("NEXT LEVEL", NextBtnFill, NeonEmerald, true);
                    SetSecondaryButton("REPLAY", SubtleCyanBorder, true);
                    SetHint("CIRCUIT SYNCHRONIZED  //  PROCEED TO NEXT SECTOR");
                    break;

                case GamePhase.Failed:
                    SetStatusStyle(FailedFill, NeonMagenta, new Color(1f, 0.55f, 0.72f, 1f));
                    SetPrimaryButton("RESTART", RestartBtnFill, NeonMagenta, true);
                    SetSecondaryButton("RESET", SubtleCyanBorder, true);
                    SetHint("PRESS RESTART TO RE-ROUTE AND RETRY");
                    break;
            }
        }

        private void SetStatusStyle(Color fill, Color border, Color textColor)
        {
            if (_statusBannerFill != null) _statusBannerFill.color = fill;
            if (_statusBannerBorder != null) _statusBannerBorder.color = border;
            if (_statusText != null) _statusText.color = textColor;
        }

        private void SetPrimaryButton(string label, Color fill, Color neonBorder, bool interactable)
        {
            if (_primaryButtonLabel != null)
            {
                _primaryButtonLabel.text = label;
                _primaryButtonLabel.color = Color.Lerp(neonBorder, Color.white, 0.55f);
            }
            if (_primaryButtonFill != null) _primaryButtonFill.color = fill;
            if (_primaryButtonBorder != null) _primaryButtonBorder.color = neonBorder;
            if (_primaryButton != null) _primaryButton.interactable = interactable;
        }

        private void SetSecondaryButton(string label, Color neonBorder, bool interactable)
        {
            if (_secondaryButtonLabel != null) _secondaryButtonLabel.text = label;
            if (_secondaryButtonBorder != null) _secondaryButtonBorder.color = neonBorder;
            if (_secondaryButton != null) _secondaryButton.interactable = interactable;
        }

        private void SetHint(string text)
        {
            if (_hintText != null) _hintText.text = text;
        }

        private void BuildPortraitCanvas()
        {
            Canvas canvas = GetComponent<Canvas>();
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }

            // 1. TOP CYBERPUNK TELEMETRY HEADER
            RectTransform topArea = CreateEmptyRect("TopHeader", transform);
            SetRect(topArea, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(-84f, 232f));

            // Eyebrow system tag + thin neon accent lines
            TextMeshProUGUI brandText = CreateText("BrandTitle", topArea, "//  FLOW MASTER", 26f, FontStyles.Bold, TextAlignmentOptions.Center, NeonCyan);
            brandText.characterSpacing = 14f;
            SetRect(brandText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(0f, 38f));

            CreateAccentLine("TopDivider", topArea, new Vector2(0.18f, 1f), new Vector2(0.82f, 1f), new Vector2(0f, -42f), 2.5f, new Color(1f, 0.16f, 0.56f, 0.65f));

            // Level selector row
            RectTransform levelRow = CreateEmptyRect("LevelRow", topArea);
            SetRect(levelRow, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(0f, 76f));

            _prevLevelButton = CreateCyberButton("PrevLevelBtn", levelRow, "<", GlassDarkFill, SubtleCyanBorder, 34f, () => OnPreviousLevelClicked?.Invoke(), out _, out _);
            SetRect(_prevLevelButton.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(90f, 68f));

            _nextLevelButton = CreateCyberButton("NextLevelBtn", levelRow, ">", GlassDarkFill, SubtleCyanBorder, 34f, () => OnNextLevelClicked?.Invoke(), out _, out _);
            SetRect(_nextLevelButton.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(90f, 68f));

            _levelLabel = CreateText("LevelLabel", levelRow, "01  FIRST SPARK", 40f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            _levelLabel.characterSpacing = 4f;
            SetRect(_levelLabel.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-204f, 0f));

            // Chamfered Status Telemetry Bar
            RectTransform statusRect = CreateCyberPanel("StatusTelemetry", topArea, PlanningFill, SubtleCyanBorder, out _statusBannerFill, out _statusBannerBorder);
            SetRect(statusRect, new Vector2(0.03f, 0f), new Vector2(0.97f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(0f, 70f));

            _statusText = CreateText("StatusText", statusRect, "PLANNING  •  ROUTE ALL SPHERES", 26f, FontStyles.Bold, TextAlignmentOptions.Center, NeonCyan);
            _statusText.characterSpacing = 3f;
            SetRect(_statusText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-34f, -8f));

            // 2. BOTTOM CYBERDECK CONTROL DOCK
            RectTransform bottomArea = CreateEmptyRect("BottomDock", transform);
            SetRect(bottomArea, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(-84f, 184f));

            _hintText = CreateText("HintText", bottomArea, "TAP TILES TO ROTATE 90°  //  LASER SHOWS LIVE CIRCUIT", 22f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(0.52f, 0.72f, 0.88f, 0.85f));
            _hintText.characterSpacing = 2.5f;
            SetRect(_hintText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(0f, 40f));

            RectTransform btnRow = CreateEmptyRect("ButtonsRow", bottomArea);
            SetRect(btnRow, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(0f, 122f));

            _primaryButton = CreateCyberButton(
                "PrimaryActionBtn",
                btnRow,
                "START",
                StartBtnFill,
                NeonCyan,
                40f,
                () => OnPrimaryActionClicked?.Invoke(),
                out _primaryButtonFill,
                out _primaryButtonBorder);
            _primaryButtonLabel = _primaryButton.GetComponentInChildren<TextMeshProUGUI>();
            _primaryButtonLabel.characterSpacing = 6f;
            SetRect(_primaryButton.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0.68f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            _secondaryButton = CreateCyberButton(
                "SecondaryActionBtn",
                btnRow,
                "RESET",
                GlassDarkFill,
                SubtleCyanBorder,
                28f,
                () => OnSecondaryActionClicked?.Invoke(),
                out _,
                out _secondaryButtonBorder);
            _secondaryButtonLabel = _secondaryButton.GetComponentInChildren<TextMeshProUGUI>();
            _secondaryButtonLabel.characterSpacing = 4f;
            SetRect(_secondaryButton.GetComponent<RectTransform>(), new Vector2(0.71f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        }

        private static RectTransform CreateEmptyRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static void CreateAccentLine(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, float height, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, new Vector2(0.5f, 0.5f), pos, new Vector2(0f, height));
        }

        private static RectTransform CreateCyberPanel(
            string name,
            Transform parent,
            Color fillColor,
            Color borderColor,
            out Image fillImg,
            out Image borderImg)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            fillImg = go.GetComponent<Image>();
            fillImg.sprite = CyberpunkSpriteFactory.GetChamferFillSprite();
            fillImg.type = Image.Type.Sliced;
            fillImg.color = fillColor;
            fillImg.raycastTarget = false;

            GameObject borderGo = new GameObject("NeonBorder", typeof(RectTransform), typeof(Image));
            borderGo.transform.SetParent(go.transform, false);
            borderImg = borderGo.GetComponent<Image>();
            borderImg.sprite = CyberpunkSpriteFactory.GetChamferBorderSprite();
            borderImg.type = Image.Type.Sliced;
            borderImg.color = borderColor;
            borderImg.raycastTarget = false;
            SetRect(borderGo.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            return go.GetComponent<RectTransform>();
        }

        private static Button CreateCyberButton(
            string name,
            Transform parent,
            string label,
            Color fillColor,
            Color borderColor,
            float fontSize,
            Action onClick,
            out Image fillImg,
            out Image borderImg)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            fillImg = go.GetComponent<Image>();
            fillImg.sprite = CyberpunkSpriteFactory.GetChamferFillSprite();
            fillImg.type = Image.Type.Sliced;
            fillImg.color = fillColor;

            GameObject borderGo = new GameObject("NeonBorder", typeof(RectTransform), typeof(Image));
            borderGo.transform.SetParent(go.transform, false);
            borderImg = borderGo.GetComponent<Image>();
            borderImg.sprite = CyberpunkSpriteFactory.GetChamferBorderSprite();
            borderImg.type = Image.Type.Sliced;
            borderImg.color = borderColor;
            borderImg.raycastTarget = false;
            SetRect(borderGo.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            Button btn = go.GetComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.75f, 0.85f, 0.95f, 1f);
            colors.disabledColor = new Color(0.45f, 0.48f, 0.58f, 0.45f);
            btn.colors = colors;
            btn.onClick.AddListener(() => onClick?.Invoke());

            TextMeshProUGUI tmp = CreateText("Label", go.transform, label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            SetRect(tmp.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24f, -10f));

            return btn;
        }

        private static TextMeshProUGUI CreateText(
            string name,
            Transform parent,
            string content,
            float fontSize,
            FontStyles style,
            TextAlignmentOptions alignment,
            Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = Mathf.Max(14f, fontSize * 0.55f);
            tmp.fontSizeMax = fontSize;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void SetRect(
            RectTransform rt,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 sizeDelta)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }
    }
}
