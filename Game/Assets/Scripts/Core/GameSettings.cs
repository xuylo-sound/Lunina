using System;
using Lunina.Audio;
using UnityEngine;

namespace Lunina.Core
{
    /// <summary>
    /// Player options, persisted in PlayerPrefs. Systems read the values directly (audio volumes,
    /// shake strength, text speed...) and listen to <see cref="Changed"/> for anything they cache.
    /// The settings screen (UI/SettingsMenu) is the only writer.
    /// </summary>
    public static class GameSettings
    {
        private const string Prefix = "lunina.";

        public static event Action Changed;

        public static float MasterVolume { get; private set; } = 1f;
        public static float MusicVolume { get; private set; } = 0.8f;
        public static float SfxVolume { get; private set; } = 1f;
        public static float VoiceVolume { get; private set; } = 1f;
        public static float UiVolume { get; private set; } = 0.8f;
        public static float AmbienceVolume { get; private set; } = 0.8f;
        /// <summary>0 = no screen shake, 1 = full.</summary>
        public static float ScreenShake { get; private set; } = 1f;
        /// <summary>Subtitle typing speed multiplier (0.5 .. 2).</summary>
        public static float TextSpeed { get; private set; } = 1f;
        /// <summary>Post-exposure offset in stops (-1 .. 1).</summary>
        public static float Brightness { get; private set; }
        public static bool PostEffects { get; private set; } = true;
        public static bool Fullscreen { get; private set; } = true;
        public static bool VSync { get; private set; } = true;

        private static readonly Vector2Int[] Sizes =
        {
            new Vector2Int(1280, 720), new Vector2Int(1600, 900),
            new Vector2Int(1920, 1080), new Vector2Int(2560, 1440)
        };
        private static int _size = -1;
        public static string ResolutionLabel
        {
            get
            {
                var size = _size < 0 ? new Vector2Int(Screen.width, Screen.height) : Sizes[_size];
                string name = size.x == 1920 && size.y == 1080 ? " Full HD" :
                    size.x == 2560 && size.y == 1440 ? " 2K" : "";
                return $"{size.x} × {size.y}{name}";
            }
        }

        public static void NextResolution()
        {
            if (_size < 0) _size = Array.IndexOf(Sizes, new Vector2Int(Screen.width, Screen.height));
            _size = (_size + 1) % Sizes.Length;
            PlayerPrefs.SetInt(Prefix + "resolutionWidth", Sizes[_size].x);
            PlayerPrefs.Save();
            ApplyDisplay();
            Changed?.Invoke();
        }

        private static void ApplyDisplay()
        {
            if (Application.isEditor) return;
            if (_size < 0)
            {
                if (Screen.fullScreen != Fullscreen) Screen.fullScreen = Fullscreen;
                return;
            }
            var size = Sizes[_size];
            Screen.SetResolution(size.x, size.y,
                Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }

        private static bool _loaded;

        /// <summary>Called by the GameManager on boot. Safe to call more than once.</summary>
        public static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            int width = PlayerPrefs.GetInt(Prefix + "resolutionWidth", 0);
            _size = Array.FindIndex(Sizes, s => s.x == width);

            MasterVolume = PlayerPrefs.GetFloat(Prefix + "master", MasterVolume);
            MusicVolume = PlayerPrefs.GetFloat(Prefix + "music", MusicVolume);
            SfxVolume = PlayerPrefs.GetFloat(Prefix + "sfx", SfxVolume);
            VoiceVolume = PlayerPrefs.GetFloat(Prefix + "voice", VoiceVolume);
            UiVolume = PlayerPrefs.GetFloat(Prefix + "ui", UiVolume);
            AmbienceVolume = PlayerPrefs.GetFloat(Prefix + "ambience", AmbienceVolume);
            ScreenShake = PlayerPrefs.GetFloat(Prefix + "shake", ScreenShake);
            TextSpeed = PlayerPrefs.GetFloat(Prefix + "textSpeed", TextSpeed);
            Brightness = PlayerPrefs.GetFloat(Prefix + "brightness", Brightness);
            PostEffects = PlayerPrefs.GetInt(Prefix + "postFx", PostEffects ? 1 : 0) == 1;
            Fullscreen = PlayerPrefs.GetInt(Prefix + "fullscreen", Screen.fullScreen ? 1 : 0) == 1;
            ApplyDisplay();
            VSync = PlayerPrefs.GetInt(Prefix + "vsync", VSync ? 1 : 0) == 1;
            Apply();
        }

        public static float Volume(AudioCategory category)
        {
            switch (category)
            {
                case AudioCategory.Music: return MusicVolume;
                case AudioCategory.Voice: return VoiceVolume;
                case AudioCategory.Ui: return UiVolume;
                case AudioCategory.Ambience: return AmbienceVolume;
                default: return SfxVolume;
            }
        }

        public static void SetMasterVolume(float v) => SetFloat("master", v, x => MasterVolume = x);
        public static void SetMusicVolume(float v) => SetFloat("music", v, x => MusicVolume = x);
        public static void SetSfxVolume(float v) => SetFloat("sfx", v, x => SfxVolume = x);
        public static void SetVoiceVolume(float v) => SetFloat("voice", v, x => VoiceVolume = x);
        public static void SetUiVolume(float v) => SetFloat("ui", v, x => UiVolume = x);
        public static void SetAmbienceVolume(float v) => SetFloat("ambience", v, x => AmbienceVolume = x);
        public static void SetScreenShake(float v) => SetFloat("shake", v, x => ScreenShake = x);
        public static void SetTextSpeed(float v) => SetFloat("textSpeed", Mathf.Clamp(v, 0.5f, 2f), x => TextSpeed = x, clamp01: false);
        public static void SetBrightness(float v) => SetFloat("brightness", Mathf.Clamp(v, -1f, 1f), x => Brightness = x, clamp01: false);
        public static void SetPostEffects(bool on) => SetBool("postFx", on, x => PostEffects = x);
        public static void SetFullscreen(bool on)
        {
            SetBool("fullscreen", on, x => Fullscreen = x);
            ApplyDisplay();
        }
        public static void SetVSync(bool on) => SetBool("vsync", on, x => VSync = x);

        /// <summary>Back to defaults (keeps the window mode).</summary>
        public static void ResetToDefaults()
        {
            MasterVolume = 1f; MusicVolume = 0.8f; SfxVolume = 1f; VoiceVolume = 1f; UiVolume = 0.8f; AmbienceVolume = 0.8f;
            ScreenShake = 1f; TextSpeed = 1f; Brightness = 0f; PostEffects = true; VSync = true;
            SaveAll();
            Apply();
        }

        private static void SetFloat(string key, float value, Action<float> assign, bool clamp01 = true)
        {
            if (clamp01) value = Mathf.Clamp01(value);
            assign(value);
            PlayerPrefs.SetFloat(Prefix + key, value);
            Apply();
        }

        private static void SetBool(string key, bool value, Action<bool> assign)
        {
            assign(value);
            PlayerPrefs.SetInt(Prefix + key, value ? 1 : 0);
            Apply();
        }

        private static void SaveAll()
        {
            PlayerPrefs.SetFloat(Prefix + "master", MasterVolume);
            PlayerPrefs.SetFloat(Prefix + "music", MusicVolume);
            PlayerPrefs.SetFloat(Prefix + "sfx", SfxVolume);
            PlayerPrefs.SetFloat(Prefix + "voice", VoiceVolume);
            PlayerPrefs.SetFloat(Prefix + "ui", UiVolume);
            PlayerPrefs.SetFloat(Prefix + "ambience", AmbienceVolume);
            PlayerPrefs.SetFloat(Prefix + "shake", ScreenShake);
            PlayerPrefs.SetFloat(Prefix + "textSpeed", TextSpeed);
            PlayerPrefs.SetFloat(Prefix + "brightness", Brightness);
            PlayerPrefs.SetInt(Prefix + "postFx", PostEffects ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "vsync", VSync ? 1 : 0);
        }

        private static void Apply()
        {
            AudioListener.volume = MasterVolume;
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad()
        {
            Changed = null;
            _loaded = false;
        }
    }
}
