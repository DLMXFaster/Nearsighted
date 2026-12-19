using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nearsighted
{
    ///<summary>设置面板：uGUI + TMP 样式参考 MusicBoxUI，按键开关，打开时禁止角色行动。</summary>
    public class NearsightedUI : MonoBehaviour
    {
        public static bool Visible;

        private const float PanelWidth = 980f;
        private const float PanelHeight = 780f;
        private const float RowHeight = 50f;
        private const float SectionHeight = 34f;

        private GameObject uiRoot;
        private GameObject panel;
        private TextMeshProUGUI titleText;
        private TextMeshProUGUI hintText;
        private TextMeshProUGUI keyButtonText;
        private Button keyButton;
        private RectTransform content;
        private TMP_FontAsset currentFont;

        private readonly List<TextMeshProUGUI> allTexts = new List<TextMeshProUGUI>();
        private readonly List<TextMeshProUGUI> inputTexts = new List<TextMeshProUGUI>();
        private readonly List<TMP_InputField> inputFields = new List<TMP_InputField>();
        private readonly List<KeyValuePair<string, TextMeshProUGUI>> labelKeys = new List<KeyValuePair<string, TextMeshProUGUI>>();
        private readonly List<Action> refreshers = new List<Action>();

        private bool waitingForKey;
        private int captureStartFrame;
        private float refreshTimer;
        private string lastLanguage;

        //输入屏蔽
        private bool blockedInput;
        private bool prevForceNoMovement;
        private bool prevBlockItemUsage;

        private void Start()
        {
            Visible = false;
            lastLanguage = ModLocale.ActiveLanguage;
            BuildUi();
            RefreshTexts();
        }

        private void Update()
        {
            if (Plugin.UiToggleKey == null) return;

            if (Visible) ApplyInputBlock();

            if (waitingForKey)
            {
                HandleKeyCapture();
                return;
            }

            if (!(Visible && IsTypingInInputField()))
            {
                try
                {
                    if (Plugin.UiToggleKey.Value.IsDown()) SetVisible(!Visible);
                }
                catch { }
            }

            if (!Visible) return;

            if (!string.IsNullOrEmpty(ModLocale.ActiveLanguage) && ModLocale.ActiveLanguage != lastLanguage)
            {
                lastLanguage = ModLocale.ActiveLanguage;
                RefreshTexts();
            }

            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer <= 0f)
            {
                refreshTimer = 0.3f;
                RefreshControls();
            }
        }

        private static bool IsTypingInInputField()
        {
            EventSystem system = EventSystem.current;
            if (system == null || system.currentSelectedGameObject == null) return false;

            return system.currentSelectedGameObject.GetComponentInParent<TMP_InputField>() != null;
        }

        public void SetVisible(bool visible)
        {
            Visible = visible;
            if (panel != null && panel.activeSelf != visible) panel.SetActive(visible);

            if (visible)
            {
                ApplyInputBlock();
                RefreshControls();
                RefreshTexts();
            }
            else
            {
                waitingForKey = false;
                RestoreInputBlock();
                RefreshKeyButton();
            }

            NearsightedApi.RaiseUiVisibilityChanged(visible);
        }

        private void ApplyInputBlock()
        {
            PlayerCamera cam = PlayerCamera.main;
            if (cam == null) return;

            if (!blockedInput)
            {
                blockedInput = true;
                prevForceNoMovement = cam.body != null && cam.body.forceNoMovement;
                prevBlockItemUsage = cam.blockItemUsage;
            }

            if (cam.body != null)
            {
                cam.body.forceNoMovement = true;
                cam.body.moveDir = Vector2.zero;
            }
            cam.blockItemUsage = true;
        }

        private void RestoreInputBlock()
        {
            if (!blockedInput) return;
            blockedInput = false;

            PlayerCamera cam = PlayerCamera.main;
            if (cam == null) return;
            if (cam.body != null) cam.body.forceNoMovement = prevForceNoMovement;
            cam.blockItemUsage = prevBlockItemUsage;
        }

        private void HandleKeyCapture()
        {
            if (Time.frameCount <= captureStartFrame) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                waitingForKey = false;
                RefreshKeyButton();
                return;
            }

            foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
            {
                if (key == KeyCode.None) continue;
                if (!Input.GetKeyDown(key)) continue;

                Plugin.UiToggleKey.Value = new KeyboardShortcut(key);
                waitingForKey = false;
                RefreshKeyButton();
                RefreshTexts();
                return;
            }
        }

        private void RefreshKeyButton()
        {
            if (keyButtonText == null || Plugin.UiToggleKey == null) return;

            if (waitingForKey)
            {
                keyButtonText.text = ModLocale.Tr("ui.pressKey");
                return;
            }

            keyButtonText.text = Plugin.UiToggleKey.Value.MainKey.ToString();
        }

        private void RefreshTexts()
        {
            if (titleText != null) titleText.text = ModLocale.Tr("ui.title");

            if (hintText != null)
            {
                string shortcut = Plugin.UiToggleKey != null ? Plugin.UiToggleKey.Value.MainKey.ToString() : "F1";
                hintText.text = ModLocale.Fmt("ui.hint", shortcut);
            }

            for (int i = 0; i < labelKeys.Count; i++)
            {
                if (labelKeys[i].Value != null) labelKeys[i].Value.text = ModLocale.Tr(labelKeys[i].Key);
            }

            RefreshKeyButton();
            RefreshControls();
        }

        private void RefreshControls()
        {
            for (int i = 0; i < refreshers.Count; i++)
            {
                try { refreshers[i](); } catch { }
            }
        }

        private void OnDestroy()
        {
            if (Visible) SetVisible(false);
            if (uiRoot != null) Destroy(uiRoot);
        }

        //------------------------------------------------------------ 界面构建

        private void BuildUi()
        {
            uiRoot = new GameObject("NearsightedUI");
            uiRoot.transform.SetParent(transform, false);

            Canvas canvas = uiRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;

            CanvasScaler scaler = uiRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            uiRoot.AddComponent<GraphicRaycaster>();

            panel = new GameObject("Panel", typeof(RectTransform), typeof(Image), typeof(Outline));
            panel.transform.SetParent(uiRoot.transform, false);

            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(PanelWidth, PanelHeight);

            Image background = panel.GetComponent<Image>();
            background.color = new Color(0.04f, 0.04f, 0.05f, 0.9f);
            background.raycastTarget = true;

            Outline outline = panel.GetComponent<Outline>();
            outline.effectColor = new Color(0.85f, 0.75f, 0.45f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);

            titleText = CreateText(panel.transform, "Title", 24, new Color(1f, 0.92f, 0.72f, 1f), TextAlignmentOptions.Center);
            titleText.fontStyle = FontStyles.Bold;
            TopRect(titleText.rectTransform, 120f, -8f, PanelWidth - 300f, 34f);

            hintText = CreateText(panel.transform, "Hint", 14, new Color(0.72f, 0.72f, 0.72f, 1f), TextAlignmentOptions.Center);
            TopRect(hintText.rectTransform, 120f, -42f, PanelWidth - 300f, 26f);

            Button resetButton = CreateButton(panel.transform, "Reset", out TextMeshProUGUI resetText, new Vector2(150f, 30f));
            TopRight(resetButton.GetComponent<RectTransform>(), -16f, -12f, 150f, 30f);
            resetText.text = ModLocale.Tr("ui.reset");
            labelKeys.Add(new KeyValuePair<string, TextMeshProUGUI>("ui.reset", resetText));
            resetButton.onClick.AddListener(() =>
            {
                Plugin.ResetConfigToDefaults();
                RefreshControls();
                RefreshTexts();
            });

            //滚动区域
            GameObject scrollRoot = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect));
            scrollRoot.transform.SetParent(panel.transform, false);
            RectTransform scrollRectTransform = scrollRoot.GetComponent<RectTransform>();
            scrollRectTransform.anchorMin = new Vector2(0f, 0f);
            scrollRectTransform.anchorMax = new Vector2(1f, 1f);
            scrollRectTransform.offsetMin = new Vector2(16f, 14f);
            scrollRectTransform.offsetMax = new Vector2(-16f, -74f);

            GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            viewport.transform.SetParent(scrollRoot.transform, false);
            RectTransform viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;

            Image viewportImage = viewport.GetComponent<Image>();
            viewportImage.color = new Color(0f, 0f, 0f, 0.01f);
            viewportImage.raycastTarget = true;

            Mask mask = viewport.GetComponent<Mask>();
            mask.showMaskGraphic = false;

            GameObject contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(viewport.transform, false);
            content = contentGo.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;

            ScrollRect scroll = scrollRoot.GetComponent<ScrollRect>();
            scroll.viewport = viewportRect;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            float y = 4f;

            y = AddSection("ui.section.general", y);
            y = AddToggle(Plugin.EnableNearsighted, "EnableNearsighted", y);
            y = AddToggle(Plugin.EnableNightvision, "EnableNightvision", y);

            y = AddSection("ui.section.multipliers", y);
            y = AddSlider(Plugin.NearsightednessTimeMultiplier, "NearsightednessTimeMultiplier", 0.05f, 10f, 0.05f, y);
            y = AddSlider(Plugin.NightvisionTimeMultiplier, "NightvisionTimeMultiplier", 0.05f, 10f, 0.05f, y);
            y = AddSlider(Plugin.NearsightednessGainMultiplier, "NearsightednessGainMultiplier", 0.05f, 10f, 0.05f, y);
            y = AddSlider(Plugin.NightvisionGainMultiplier, "NightvisionGainMultiplier", 0.05f, 10f, 0.05f, y);

            y = AddSection("ui.section.detection", y);
            y = AddSlider(Plugin.CloseRangeSet, "CloseRangeSet", 0.05f, 5f, 0.05f, y);
            y = AddSlider(Plugin.MinLightLevelSet, "MinLightLevel", 0.01f, 1f, 0.01f, y);

            y = AddSection("ui.section.fragile", y);
            y = AddSlider(Plugin.GlassesBreakFallDistanceSet, "BreakFallDistance", 1f, 50f, 1f, y);
            y = AddSlider(Plugin.GlassesMaxFallDistanceSet, "MaxFallDistance", 1f, 100f, 1f, y);

            y = AddSection("ui.section.compatibility", y);
            y = AddToggle(Plugin.MultiplayerSupportSet, "MultiplayerSupport", y);
            y = AddToggle(Plugin.SyncConfigSet, "SyncConfigInMultiplayer", y);
            y = AddToggle(Plugin.HostOnlyShardsSet, "HostOnlyShards", y);
            y = AddToggle(Plugin.PreferLocalBodySet, "PreferLocalPlayerBody", y);
            y = AddToggle(Plugin.HostOnlyWorldItemsSet, "HostOnlyWorldItemDamage", y);

            y = AddSection("ui.section.effects", y);
            y = AddToggle(Plugin.EnableBlurEffectSet, "EnableBlurEffect", y);
            y = AddSlider(Plugin.BlurAtZeroSet, "BlurAtZero", 0f, 200f, 1f, y);
            y = AddSlider(Plugin.BlurAtMaxSet, "BlurAtMax", 0f, 200f, 1f, y);
            y = AddSlider(Plugin.GlobalBlurStartSet, "GlobalBlurStart", 0f, 0.99f, 0.01f, y);
            y = AddSlider(Plugin.BlackoutStartSet, "BlackoutStart", 0f, 1.99f, 0.01f, y);
            y = AddSlider(Plugin.BeamWidthSet, "BeamWidth", 0.05f, 1f, 0.01f, y);
            y = AddSlider(Plugin.NightvisionStrengthSet, "NightvisionStrength", 0f, 3f, 0.05f, y);
            y = AddSlider(Plugin.ClearRadiusSet, "ClearRadius", 0.5f, 20f, 0.5f, y);

            y = AddSection("ui.section.keybind", y);
            y = AddKeybindRow("ToggleKey", y);

            content.sizeDelta = new Vector2(0f, y + 8f);

            panel.SetActive(false);
            ApplyFontIfNeeded();
        }

        private TextMeshProUGUI AddLabel(string configKey, float y, float width)
        {
            string key = "ui.label." + configKey;
            TextMeshProUGUI label = CreateText(content, key, 15, Color.white, TextAlignmentOptions.Left);
            label.text = ModLocale.Tr(key);
            TopRect(label.rectTransform, 6f, -y, width, RowHeight);
            labelKeys.Add(new KeyValuePair<string, TextMeshProUGUI>(key, label));
            return label;
        }

        private float AddSection(string key, float y)
        {
            TextMeshProUGUI text = CreateText(content, key, 18, new Color(1f, 0.92f, 0.72f, 1f), TextAlignmentOptions.Left);
            text.fontStyle = FontStyles.Bold;
            text.text = ModLocale.Tr(key);
            TopRect(text.rectTransform, 6f, -y - 6f, 880f, 26f);
            labelKeys.Add(new KeyValuePair<string, TextMeshProUGUI>(key, text));
            return y + SectionHeight;
        }

        private float AddToggle(ConfigEntry<bool> entry, string configKey, float y)
        {
            if (entry == null) return y;

            AddLabel(configKey, y, 690f);

            Button button = CreateButton(content, "Toggle", out TextMeshProUGUI buttonText, new Vector2(120f, 30f));
            TopRight(button.GetComponent<RectTransform>(), -6f, -y - 10f, 120f, 30f);

            Action refresh = () =>
            {
                if (buttonText != null) buttonText.text = entry.Value ? ModLocale.Tr("ui.on") : ModLocale.Tr("ui.off");
            };
            refresh();
            refreshers.Add(refresh);

            button.onClick.AddListener(() =>
            {
                entry.Value = !entry.Value;
                Plugin.ApplyRuntimeConfig();
                refresh();
            });

            return y + RowHeight;
        }

        private float AddSlider(ConfigEntry<float> entry, string configKey, float min, float max, float step, float y)
        {
            if (entry == null) return y;

            AddLabel(configKey, y, 520f);

            Slider slider = CreateSlider(content, min, max);
            TopRight(slider.GetComponent<RectTransform>(), -110f, -y - 13f, 150f, 24f);

            TMP_InputField input = CreateInputField(content);
            TopRight(input.GetComponent<RectTransform>(), -6f, -y - 9f, 92f, 30f);

            slider.SetValueWithoutNotify(Mathf.Clamp(entry.Value, min, max));
            input.text = entry.Value.ToString("0.###");

            slider.onValueChanged.AddListener(v =>
            {
                float snapped = Snap(v, min, max, step);
                input.text = snapped.ToString("0.###");

                if (Mathf.Abs(snapped - entry.Value) > 0.0001f)
                {
                    entry.Value = snapped;
                    Plugin.ApplyRuntimeConfig();
                }
            });

            input.onEndEdit.AddListener(text =>
            {
                float parsed;
                if (!TryParseFloat(text, out parsed))
                {
                    input.text = entry.Value.ToString("0.###");
                    return;
                }

                parsed = Snap(parsed, min, max, step);
                input.text = parsed.ToString("0.###");
                slider.SetValueWithoutNotify(parsed);

                if (Mathf.Abs(parsed - entry.Value) > 0.0001f)
                {
                    entry.Value = parsed;
                    Plugin.ApplyRuntimeConfig();
                }
            });

            refreshers.Add(() =>
            {
                if (IsTypingInInputField()) return;

                float clamped = Mathf.Clamp(entry.Value, min, max);
                slider.SetValueWithoutNotify(clamped);
                input.text = entry.Value.ToString("0.###");
            });

            return y + RowHeight;
        }

        private static float Snap(float value, float min, float max, float step)
        {
            if (step > 0f) value = Mathf.Round(value / step) * step;
            return Mathf.Clamp(value, min, max);
        }

        private static bool TryParseFloat(string text, out float value)
        {
            if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)) return true;
            return float.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value);
        }

        private float AddKeybindRow(string configKey, float y)
        {
            AddLabel(configKey, y, 690f);

            keyButton = CreateButton(content, "Keybind", out keyButtonText, new Vector2(150f, 30f));
            TopRight(keyButton.GetComponent<RectTransform>(), -6f, -y - 10f, 150f, 30f);

            keyButton.onClick.AddListener(() =>
            {
                waitingForKey = true;
                captureStartFrame = Time.frameCount + 2;
                RefreshKeyButton();
            });

            refreshers.Add(RefreshKeyButton);
            RefreshKeyButton();

            return y + RowHeight;
        }

        private void ApplyFontIfNeeded()
        {
            TMP_FontAsset font = null;

            PlayerCamera camera = PlayerCamera.main;
            if (camera != null && camera.holdingText != null) font = camera.holdingText.font;
            if (font == null) font = TMP_Settings.defaultFontAsset;
            if (font == null || font == currentFont) return;

            currentFont = font;
            for (int i = 0; i < allTexts.Count; i++)
            {
                if (allTexts[i] != null) allTexts[i].font = font;
            }
            for (int i = 0; i < inputFields.Count; i++)
            {
                if (inputFields[i] != null) inputFields[i].fontAsset = font;
            }
        }

        private static void TopRect(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void TopRight(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void Stretch(RectTransform rect, float left, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, 2f);
            rect.offsetMax = new Vector2(-left, -top);
        }

        private TextMeshProUGUI CreateText(Transform parent, string name, float size, Color color, TextAlignmentOptions alignment)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            obj.transform.SetParent(parent, false);

            TextMeshProUGUI text = obj.GetComponent<TextMeshProUGUI>();
            text.text = string.Empty;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.enableWordWrapping = true;
            text.overflowMode = TextOverflowModes.Overflow;

            allTexts.Add(text);
            return text;
        }

        private Button CreateButton(Transform parent, string name, out TextMeshProUGUI label, Vector2 size)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            obj.GetComponent<RectTransform>().sizeDelta = size;

            Image image = obj.GetComponent<Image>();
            image.color = new Color(0.34f, 0.26f, 0.16f, 1f);
            image.raycastTarget = true;

            Button button = obj.GetComponent<Button>();
            button.targetGraphic = image;

            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.34f, 0.26f, 0.16f, 1f);
            colors.highlightedColor = new Color(0.46f, 0.35f, 0.21f, 1f);
            colors.pressedColor = new Color(0.22f, 0.17f, 0.1f, 1f);
            colors.selectedColor = colors.normalColor;
            button.colors = colors;

            label = CreateText(obj.transform, "Label", 15, new Color(1f, 0.93f, 0.76f, 1f), TextAlignmentOptions.Center);
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(4f, 2f);
            labelRect.offsetMax = new Vector2(-4f, -2f);

            return button;
        }

        private TMP_InputField CreateInputField(Transform parent)
        {
            GameObject root = new GameObject("Input", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
            root.transform.SetParent(parent, false);

            Image background = root.GetComponent<Image>();
            background.color = new Color(0.16f, 0.14f, 0.12f, 1f);
            background.raycastTarget = true;

            GameObject area = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
            area.transform.SetParent(root.transform, false);
            RectTransform areaRect = area.GetComponent<RectTransform>();
            areaRect.anchorMin = Vector2.zero;
            areaRect.anchorMax = Vector2.one;
            areaRect.offsetMin = new Vector2(6f, 2f);
            areaRect.offsetMax = new Vector2(-6f, -2f);

            TextMeshProUGUI placeholder = CreateText(area.transform, "Placeholder", 15, new Color(0.5f, 0.5f, 0.5f, 1f), TextAlignmentOptions.Right);
            placeholder.text = "0";
            Stretch(placeholder.rectTransform, 0f, 0f);

            TextMeshProUGUI text = CreateText(area.transform, "Text", 15, new Color(1f, 0.93f, 0.76f, 1f), TextAlignmentOptions.Right);
            Stretch(text.rectTransform, 0f, 0f);
            text.raycastTarget = true;
            inputTexts.Add(text);

            TMP_InputField field = root.GetComponent<TMP_InputField>();
            field.textViewport = areaRect;
            field.textComponent = text;
            field.placeholder = placeholder;
            field.pointSize = 15;
            field.contentType = TMP_InputField.ContentType.DecimalNumber;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.caretWidth = 2;
            field.customCaretColor = true;
            field.caretColor = new Color(1f, 0.93f, 0.76f, 1f);
            field.selectionColor = new Color(0.85f, 0.75f, 0.45f, 0.35f);
            field.onFocusSelectAll = true;
            inputFields.Add(field);

            return field;
        }

        private static Slider CreateSlider(Transform parent, float min, float max)
        {
            GameObject root = new GameObject("Slider", typeof(RectTransform));
            root.transform.SetParent(parent, false);

            GameObject background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(root.transform, false);
            RectTransform bgRect = background.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0f, 0.25f);
            bgRect.anchorMax = new Vector2(1f, 0.75f);
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            Image bgImage = background.GetComponent<Image>();
            bgImage.color = new Color(0.16f, 0.14f, 0.12f, 1f);
            bgImage.raycastTarget = false;

            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(root.transform, false);
            RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.25f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.75f);
            fillAreaRect.offsetMin = new Vector2(4f, 0f);
            fillAreaRect.offsetMax = new Vector2(-4f, 0f);

            GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            Image fillImage = fill.GetComponent<Image>();
            fillImage.color = new Color(0.85f, 0.75f, 0.45f, 1f);
            fillImage.raycastTarget = false;

            GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(root.transform, false);
            RectTransform handleAreaRect = handleArea.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(8f, 0f);
            handleAreaRect.offsetMax = new Vector2(-8f, 0f);

            GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            RectTransform handleRect = handle.GetComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(0f, 0f);
            handleRect.anchorMax = new Vector2(0f, 1f);
            handleRect.sizeDelta = new Vector2(14f, 0f);
            Image handleImage = handle.GetComponent<Image>();
            handleImage.color = new Color(1f, 0.93f, 0.76f, 1f);

            Slider slider = root.AddComponent<Slider>();
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = min;

            return slider;
        }
    }
}
