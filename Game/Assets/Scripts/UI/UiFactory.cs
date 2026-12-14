using Lunina.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace Lunina.UI
{
    /// <summary>
    /// Builds simple uGUI elements from code, so the persistent systems need no prefabs and
    /// work in any scene. Uses Unity's built-in font to avoid importing TMP essentials.
    /// Replace with authored prefabs once the art direction is locked.
    /// </summary>
    public static class UiFactory
    {
        private static Font _font;
        public static Font DefaultFont => _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static Canvas CreateCanvas(string name, Transform parent, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin = default, Vector2 offsetMax = default)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        public static Image CreateImage(string name, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin = default, Vector2 offsetMax = default)
        {
            var rt = CreateRect(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Set while code refreshes slider values, so only the player's own changes tick.</summary>
        public static bool MuteSliderTicks { get; set; }

        private static readonly Color Pale = new Color(0.93f, 0.9f, 0.84f);
        private static readonly Color Accent = new Color(0.95f, 0.15f, 0.12f);

        /// <summary>
        /// Flat button: dark plate, pale label; highlights red on hover/selection (mouse, keyboard, gamepad),
        /// grows with a red accent bar and plays hover/click sounds (<see cref="UiButtonFx"/>).
        /// </summary>
        public static Button CreateButton(string name, Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax,
            UnityEngine.Events.UnityAction onClick, int fontSize = 40, Sfx clickSound = Sfx.UiClick)
        {
            var image = CreateImage(name, parent, Color.white, anchorMin, anchorMax);
            image.raycastTarget = true;

            var button = image.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = new Color(0.15f, 0.1f, 0.14f, 0.9f);
            colors.highlightedColor = new Color(0.55f, 0.06f, 0.08f, 0.95f);
            colors.selectedColor = new Color(0.55f, 0.06f, 0.08f, 0.95f);
            colors.pressedColor = new Color(0.85f, 0.1f, 0.1f, 1f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(onClick);

            CreateText("Label", image.transform, fontSize, TextAnchor.MiddleCenter, Pale,
                Vector2.zero, Vector2.one).text = label;

            var accent = CreateImage("Accent", image.transform, Accent, new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(0f, 0f), new Vector2(8f, 0f));
            accent.rectTransform.pivot = new Vector2(0f, 0.5f);
            accent.rectTransform.localScale = new Vector3(1f, 0f, 1f);
            image.gameObject.AddComponent<UiButtonFx>().Configure(accent.rectTransform, clickSound);
            return button;
        }

        /// <summary>
        /// Settings row: label on the left, a flat slider, and the value on the right (formatted by format).
        /// Arrow keys / stick change the value when the row is selected; every step ticks.
        /// </summary>
        public static Slider CreateSlider(string name, Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax,
            float min, float max, float value, System.Func<float, string> format, System.Action<float> onChanged)
        {
            var row = CreateRect(name, parent, anchorMin, anchorMax);
            CreateText("Label", row, 34, TextAnchor.MiddleLeft, Pale, new Vector2(0f, 0f), new Vector2(0.42f, 1f));
            row.Find("Label").GetComponent<Text>().text = label;
            var valueText = CreateText("Value", row, 32, TextAnchor.MiddleRight, new Color(1f, 0.82f, 0.3f),
                new Vector2(0.86f, 0f), new Vector2(1f, 1f));

            var track = CreateImage("Track", row, new Color(0.08f, 0.06f, 0.09f, 0.9f), new Vector2(0.44f, 0.38f), new Vector2(0.84f, 0.62f));
            track.raycastTarget = true;
            var fillArea = CreateRect("Fill Area", track.transform, Vector2.zero, Vector2.one);
            var fill = CreateImage("Fill", fillArea, new Color(0.55f, 0.06f, 0.08f), Vector2.zero, new Vector2(0f, 1f));
            var handleArea = CreateRect("Handle Area", track.transform, Vector2.zero, Vector2.one);
            var handle = CreateImage("Handle", handleArea, Pale, new Vector2(0f, -0.6f), new Vector2(0f, 1.6f),
                new Vector2(-9f, 0f), new Vector2(9f, 0f));

            var slider = track.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.SetValueWithoutNotify(value);
            var colors = slider.colors;
            colors.normalColor = Pale;
            colors.highlightedColor = Accent;
            colors.selectedColor = Accent;
            colors.pressedColor = Color.white;
            colors.fadeDuration = 0.08f;
            slider.colors = colors;

            valueText.text = format(value);
            var lastTick = 0f;
            slider.onValueChanged.AddListener(v =>
            {
                valueText.text = format(v);
                onChanged(v);
                if (MuteSliderTicks || Time.unscaledTime - lastTick < 0.05f) return;
                lastTick = Time.unscaledTime;
                AudioService.PlayCue(Sfx.UiSlider);
            });

            var accent = CreateImage("Accent", track.transform, Accent, new Vector2(0f, -0.4f), new Vector2(1f, -0.25f));
            accent.rectTransform.pivot = new Vector2(0f, 0.5f);
            accent.rectTransform.localScale = new Vector3(1f, 0f, 1f);
            track.gameObject.AddComponent<UiButtonFx>().Configure(accent.rectTransform, Sfx.UiSlider);
            return slider;
        }

        public static Text CreateText(string name, Transform parent, int fontSize, TextAnchor alignment, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin = default, Vector2 offsetMax = default)
        {
            var rt = CreateRect(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = DefaultFont;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(2f, -2f);
            return text;
        }
    }
}
