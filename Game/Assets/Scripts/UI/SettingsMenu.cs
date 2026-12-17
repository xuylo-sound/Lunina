using System;
using System.Collections;
using Lunina.Audio;
using Lunina.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Lunina.UI
{
    /// <summary>
    /// Settings screen, built in code and owned by the GameManager so the main menu and the pause menu
    /// share one instance. Left column: six volume sliders. Right column: picture and game options.
    /// Every change is applied and saved at once (<see cref="GameSettings"/>). Esc / gamepad B closes.
    /// </summary>
    public sealed class SettingsMenu : MonoBehaviour
    {
        public const int SortingOrder = 1100; // above the fader, subtitles and the pause menu

        private CanvasGroup _group;
        private RectTransform _panel;
        private Slider _first;
        private Action _onClosed;
        private Coroutine _anim;

        private Slider[] _sliders;
        private Text _postFxLabel, _fullscreenLabel, _vsyncLabel, _resolutionLabel;

        public bool IsOpen { get; private set; }
        /// <summary>Frame the menu closed on, so the same Esc press doesn't also close the pause menu behind it.</summary>
        public int ClosedFrame { get; private set; } = -1;

        private void Awake()
        {
            var canvas = UiFactory.CreateCanvas("SettingsCanvas", transform, SortingOrder);
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            _group = canvas.gameObject.AddComponent<CanvasGroup>();

            UiFactory.CreateImage("Dim", canvas.transform, new Color(0.02f, 0f, 0.01f, 0.82f), Vector2.zero, Vector2.one).raycastTarget = true;
            _panel = UiFactory.CreateRect("Panel", canvas.transform, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f));
            UiFactory.CreateImage("Plate", _panel, new Color(0.07f, 0.05f, 0.08f, 0.92f), Vector2.zero, Vector2.one);
            UiFactory.CreateImage("Top Line", _panel, new Color(0.7f, 0.08f, 0.1f), new Vector2(0f, 0.995f), Vector2.one);

            var header = UiFactory.CreateText("Header", _panel, 80, TextAnchor.MiddleCenter, new Color(0.93f, 0.9f, 0.84f),
                new Vector2(0.1f, 0.86f), new Vector2(0.9f, 0.98f));
            header.text = "НАСТРОЙКИ";
            header.fontStyle = FontStyle.Bold;

            BuildColumns();
            UiFactory.CreateButton("Reset", _panel, "ПО УМОЛЧАНИЮ", new Vector2(0.27f, 0.04f), new Vector2(0.48f, 0.13f), ResetDefaults, 34);
            UiFactory.CreateButton("Back", _panel, "НАЗАД", new Vector2(0.52f, 0.04f), new Vector2(0.73f, 0.13f), Close, 34, Sfx.UiBack);

            _group.alpha = 0f;
            canvas.gameObject.SetActive(false);
        }

        private void BuildColumns()
        {
            Section("ЗВУК", new Vector2(0.05f, 0.76f), new Vector2(0.47f, 0.83f));
            Section("ИЗОБРАЖЕНИЕ И ИГРА", new Vector2(0.53f, 0.76f), new Vector2(0.95f, 0.83f));

            string Percent(float v) => $"{Mathf.RoundToInt(v * 100f)}%";
            var rows = new (string Label, Func<float> Get, Action<float> Set)[]
            {
                ("Общая громкость", () => GameSettings.MasterVolume, GameSettings.SetMasterVolume),
                ("Музыка", () => GameSettings.MusicVolume, GameSettings.SetMusicVolume),
                ("Звуки", () => GameSettings.SfxVolume, GameSettings.SetSfxVolume),
                ("Голоса", () => GameSettings.VoiceVolume, GameSettings.SetVoiceVolume),
                ("Интерфейс", () => GameSettings.UiVolume, GameSettings.SetUiVolume),
                ("Окружение", () => GameSettings.AmbienceVolume, GameSettings.SetAmbienceVolume),
            };

            _sliders = new Slider[rows.Length + 3];
            for (var i = 0; i < rows.Length; i++)
            {
                var top = 0.74f - i * 0.095f;
                _sliders[i] = UiFactory.CreateSlider(rows[i].Label, _panel, rows[i].Label,
                    new Vector2(0.05f, top - 0.08f), new Vector2(0.47f, top), 0f, 1f, rows[i].Get(), Percent, rows[i].Set);
            }
            _first = _sliders[0];

            const float right = 0.53f, rightEnd = 0.95f;
            _sliders[rows.Length] = UiFactory.CreateSlider("Brightness", _panel, "Яркость",
                new Vector2(right, 0.66f), new Vector2(rightEnd, 0.74f), -1f, 1f, GameSettings.Brightness,
                v => (v >= 0f ? "+" : "") + v.ToString("0.0"), GameSettings.SetBrightness);
            _sliders[rows.Length + 1] = UiFactory.CreateSlider("Shake", _panel, "Тряска экрана",
                new Vector2(right, 0.565f), new Vector2(rightEnd, 0.645f), 0f, 1f, GameSettings.ScreenShake, Percent, GameSettings.SetScreenShake);
            _sliders[rows.Length + 2] = UiFactory.CreateSlider("Text Speed", _panel, "Скорость текста",
                new Vector2(right, 0.47f), new Vector2(rightEnd, 0.55f), 0.5f, 2f, GameSettings.TextSpeed,
                v => $"x{v:0.0}", GameSettings.SetTextSpeed);

            _postFxLabel = Toggle("PostFx", new Vector2(right + 0.04f, 0.385f), new Vector2(rightEnd - 0.04f, 0.455f),
                () => GameSettings.SetPostEffects(!GameSettings.PostEffects));
            _fullscreenLabel = Toggle("Fullscreen", new Vector2(right + 0.04f, 0.305f), new Vector2(rightEnd - 0.04f, 0.375f),
                () => GameSettings.SetFullscreen(!GameSettings.Fullscreen));
            _resolutionLabel = Toggle("Resolution", new Vector2(right, .225f),
                new Vector2(rightEnd, .295f), GameSettings.NextResolution);
            _resolutionLabel.resizeTextForBestFit = true;
            _resolutionLabel.resizeTextMinSize = 18;
            _resolutionLabel.resizeTextMaxSize = 34;
            _vsyncLabel = Toggle("VSync", new Vector2(right + 0.04f, 0.145f), new Vector2(rightEnd - 0.04f, 0.215f),
                () => GameSettings.SetVSync(!GameSettings.VSync));
            RefreshToggles();
        }

        private void Section(string title, Vector2 min, Vector2 max)
        {
            var text = UiFactory.CreateText(title, _panel, 34, TextAnchor.LowerLeft, new Color(0.85f, 0.2f, 0.22f), min, max);
            text.text = title;
            text.fontStyle = FontStyle.Bold;
            UiFactory.CreateImage("Rule", text.transform, new Color(0.85f, 0.2f, 0.22f, 0.5f), new Vector2(0f, -0.06f), new Vector2(1f, 0f));
        }

        private Text Toggle(string name, Vector2 min, Vector2 max, Action toggle)
        {
            Text label = null;
            var button = UiFactory.CreateButton(name, _panel, "", min, max, () =>
            {
                toggle();
                RefreshToggles();
            }, 34);
            label = button.GetComponentInChildren<Text>();
            return label;
        }

        private void RefreshToggles()
        {
            string OnOff(bool on) => on ? "ВКЛ" : "ВЫКЛ";
            _postFxLabel.text = $"Постэффекты: {OnOff(GameSettings.PostEffects)}";
            _fullscreenLabel.text = $"Полный экран: {OnOff(GameSettings.Fullscreen)}";
            _resolutionLabel.text = $"Разрешение: {GameSettings.ResolutionLabel}  ›";
            _vsyncLabel.text = $"Верт. синхронизация: {OnOff(GameSettings.VSync)}";
        }

        private void ResetDefaults()
        {
            GameSettings.ResetToDefaults();
            Refresh();
        }

        private void Refresh()
        {
            var values = new[]
            {
                GameSettings.MasterVolume, GameSettings.MusicVolume, GameSettings.SfxVolume, GameSettings.VoiceVolume,
                GameSettings.UiVolume, GameSettings.AmbienceVolume, GameSettings.Brightness, GameSettings.ScreenShake, GameSettings.TextSpeed,
            };
            UiFactory.MuteSliderTicks = true;
            for (var i = 0; i < _sliders.Length; i++)
                _sliders[i].onValueChanged.Invoke(values[i]); // updates the value label (re-applying is harmless)
            UiFactory.MuteSliderTicks = false;
            for (var i = 0; i < _sliders.Length; i++)
                _sliders[i].SetValueWithoutNotify(values[i]);
            RefreshToggles();
        }

        // ---------- Open / close ----------

        public void Open(Action onClosed)
        {
            if (IsOpen) return;
            IsOpen = true;
            _onClosed = onClosed;
            Refresh();
            _group.gameObject.SetActive(true);
            AudioService.PlayCue(Sfx.UiOpen);
            Animate(true);
            UiButtonFx.SelectSilently(_first);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            ClosedFrame = Time.frameCount;
            AudioService.PlayCue(Sfx.UiClose);
            Animate(false);
            var callback = _onClosed;
            _onClosed = null;
            callback?.Invoke();
        }

        private void Update()
        {
            if (!IsOpen) return;
            var back = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            back |= Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;
            if (back) Close();
        }

        private void Animate(bool show)
        {
            if (_anim != null) StopCoroutine(_anim);
            _anim = StartCoroutine(AnimateRoutine(show));
        }

        private IEnumerator AnimateRoutine(bool show)
        {
            const float seconds = 0.22f;
            var from = _group.alpha;
            var to = show ? 1f : 0f;
            _group.interactable = show;
            for (var t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                var k = Utils.Tween.Evaluate(show ? Utils.Ease.OutBack : Utils.Ease.InQuad, t / seconds);
                _group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / seconds));
                _panel.localScale = Vector3.one * (show ? Mathf.LerpUnclamped(0.92f, 1f, k) : Mathf.Lerp(1f, 0.95f, k));
                yield return null;
            }
            _group.alpha = to;
            _panel.localScale = Vector3.one;
            if (!show) _group.gameObject.SetActive(false);
            _anim = null;
        }
    }
}
