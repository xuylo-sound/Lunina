using Lunina.Audio;
using Lunina.Core;
using Lunina.Vfx;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Lunina.AI
{
    /// <summary>
    /// "Spotted" feedback: the moment the NPC starts chasing, it flares red (sprite tint plus a red 2D light)
    /// and the screen shakes. While the chase lasts it keeps pulsing red with a light camera rumble;
    /// once the player breaks line of sight long enough it cools back down.
    /// Starting a search shows a "?" and a questioning sting; being spotted shows "!" with a horror hit.
    /// Purely presentational: reads EnemyAI state, never changes it.
    /// </summary>
    [RequireComponent(typeof(EnemyAI))]
    public sealed class EnemyAlertFeedback : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer[] renderers;
        [Tooltip("Optional red light around the NPC. Its intensity is driven by this component.")]
        [SerializeField] private Light2D alertLight;

        [Header("Burn")]
        [SerializeField] private Color burnColor = new Color(1f, 0.12f, 0.08f);
        [SerializeField] private float baseLightIntensity;
        [SerializeField] private float burnLightIntensity = 2.5f;
        [SerializeField] private float pulseSpeed = 12f;
        [Tooltip("How fast the red fades after the chase ends (per second).")]
        [SerializeField] private float coolDownSpeed = 1.5f;

        [Header("Screen shake")]
        [SerializeField] private float spottedShakeAmplitude = 0.4f;
        [SerializeField] private float spottedShakeDuration = 0.6f;
        [SerializeField] private float chaseRumbleAmplitude = 0.06f;

        private EnemyAI _ai;
        private Color[] _baseColors;
        private float _burn;
        private float _nextRumbleTime;

        public void Configure(SpriteRenderer[] tinted, Light2D light2D, float baseIntensity)
        {
            renderers = tinted;
            alertLight = light2D;
            baseLightIntensity = baseIntensity;
        }

        private void Awake()
        {
            _ai = GetComponent<EnemyAI>();
            if (renderers == null || renderers.Length == 0) renderers = GetComponentsInChildren<SpriteRenderer>();
            _baseColors = new Color[renderers.Length];
            for (var i = 0; i < renderers.Length; i++) _baseColors[i] = renderers[i].color;
        }

        private void OnEnable() => _ai.StateChanged += OnStateChanged;
        private void OnDisable() => _ai.StateChanged -= OnStateChanged;

        private void OnStateChanged(EnemyStateId from, EnemyStateId to)
        {
            if (to == EnemyStateId.Search && from != EnemyStateId.Chase)
            {
                AudioService.Instance?.Play(Sfx.SearchStart, 0.8f);
                VfxService.Popup("?", transform.position + Vector3.up * 0.9f, new Color(1f, 0.85f, 0.35f), 1.6f);
            }
            if (to != EnemyStateId.Chase || from == EnemyStateId.Chase) return;

            AudioService.Instance?.Play(Sfx.Spotted);
            VfxService.Popup("!", transform.position + Vector3.up * 0.9f, burnColor, 2f);
            PostFxService.Pulse(new Color(0.8f, 0f, 0f), 0.6f, 0.8f);

            // Spotted: instant full burn and a hard shake.
            _burn = 1f;
            EventBus.Publish(new CameraShakeEvent { Amplitude = spottedShakeAmplitude, Duration = spottedShakeDuration });
            VfxService.Play(VfxKind.Spotted, transform.position + Vector3.up * 0.8f);
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            var chasing = _ai.CurrentId == EnemyStateId.Chase;
            if (!chasing) _burn = Mathf.MoveTowards(_burn, 0f, coolDownSpeed * Time.deltaTime);

            if (chasing && chaseRumbleAmplitude > 0f && Time.time >= _nextRumbleTime)
            {
                _nextRumbleTime = Time.time + 0.25f;
                EventBus.Publish(new CameraShakeEvent { Amplitude = chaseRumbleAmplitude, Duration = 0.3f });
            }

            var pulse = 0.8f + 0.2f * Mathf.Sin(Time.time * pulseSpeed); // never drops below 60% red while chasing
            var k = _burn * (chasing ? pulse : 1f);

            for (var i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                var c = Color.Lerp(_baseColors[i], burnColor, k);
                c.a = _baseColors[i].a;
                renderers[i].color = c;
            }

            if (alertLight != null)
                alertLight.intensity = Mathf.Lerp(baseLightIntensity, burnLightIntensity, k);
        }
    }
}
