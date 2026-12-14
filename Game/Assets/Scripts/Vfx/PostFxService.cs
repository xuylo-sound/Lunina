using Lunina.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Lunina.Vfx
{
    /// <summary>
    /// Persistent URP post-processing, owned by the GameManager: soft bloom (embers, lights and the boss eye
    /// glow), a dark vignette, light film grain, and brightness from the settings. Gameplay can request a short
    /// <see cref="Pulse"/>: the vignette flushes a colour and the image splits a little (player hit, boss roar,
    /// alarms). The whole stack is switched off with the "post-effects" setting.
    /// The profile is built in code, so there is no asset to keep in sync.
    /// </summary>
    public sealed class PostFxService : MonoBehaviour
    {
        private const float BaseVignette = 0.32f;

        private Volume _volume;
        private Bloom _bloom;
        private Vignette _vignette;
        private ChromaticAberration _chromatic;
        private FilmGrain _grain;
        private ColorAdjustments _color;

        private Color _pulseColor = Color.black;
        private float _pulse;
        private float _pulseDecay = 2f;
        private int _lastHealth = int.MaxValue;

        public static PostFxService Instance { get; private set; }

        private void Awake()
        {
            Instance = this;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Lunina PostFx";
            _bloom = profile.Add<Bloom>(true);
            _bloom.threshold.Override(0.75f);
            _bloom.intensity.Override(0.9f);
            _bloom.scatter.Override(0.65f);
            _vignette = profile.Add<Vignette>(true);
            _vignette.intensity.Override(BaseVignette);
            _vignette.smoothness.Override(0.45f);
            _vignette.color.Override(Color.black);
            _chromatic = profile.Add<ChromaticAberration>(true);
            _chromatic.intensity.Override(0.05f);
            _grain = profile.Add<FilmGrain>(true);
            _grain.type.Override(FilmGrainLookup.Thin1);
            _grain.intensity.Override(0.18f);
            _color = profile.Add<ColorAdjustments>(true);
            _color.postExposure.Override(0f);
            _color.contrast.Override(8f);

            var go = new GameObject("Global PostFx Volume");
            go.transform.SetParent(transform, false);
            _volume = go.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 10f;
            _volume.sharedProfile = profile;
        }

        private void OnEnable()
        {
            GameSettings.Changed += ApplySettings;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EventBus.Subscribe<PlayerHealthChangedEvent>(OnPlayerHealth);
            ApplySettings();
        }

        private void OnDisable()
        {
            GameSettings.Changed -= ApplySettings;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            EventBus.Unsubscribe<PlayerHealthChangedEvent>(OnPlayerHealth);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Brief colour flush in the vignette plus a chromatic split; strength 0..1.</summary>
        public static void Pulse(Color color, float strength, float seconds = 0.5f)
        {
            if (Instance == null || strength < Instance._pulse) return;
            Instance._pulseColor = color;
            Instance._pulse = Mathf.Clamp01(strength);
            Instance._pulseDecay = Instance._pulse / Mathf.Max(0.05f, seconds);
        }

        private void Update()
        {
            _pulse = Mathf.MoveTowards(_pulse, 0f, _pulseDecay * Time.unscaledDeltaTime);
            _vignette.intensity.value = Mathf.Lerp(BaseVignette, 0.55f, _pulse);
            _vignette.color.value = Color.Lerp(Color.black, _pulseColor, _pulse);
            _chromatic.intensity.value = Mathf.Lerp(0.05f, 0.8f, _pulse);
        }

        private void OnPlayerHealth(PlayerHealthChangedEvent e)
        {
            if (e.Current < _lastHealth && _lastHealth != int.MaxValue)
                Pulse(new Color(0.7f, 0f, 0.05f), e.Current <= 1 ? 1f : 0.75f, 0.6f);
            _lastHealth = e.Current;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _lastHealth = int.MaxValue;
            _pulse = 0f;
            ApplyToCameras();
        }

        private void ApplySettings()
        {
            if (_volume == null) return;
            // Brightness works with post-effects off too, so only the stylistic effects are toggled.
            _color.postExposure.value = GameSettings.Brightness;
            _bloom.active = _vignette.active = _chromatic.active = _grain.active = GameSettings.PostEffects;
            ApplyToCameras();
        }

        /// <summary>Generated scenes create plain cameras; post-processing is a per-camera URP flag.</summary>
        private static void ApplyToCameras()
        {
            foreach (var cam in Camera.allCameras)
            {
                var data = cam.GetUniversalAdditionalCameraData();
                if (data != null) data.renderPostProcessing = true;
            }
        }
    }
}
