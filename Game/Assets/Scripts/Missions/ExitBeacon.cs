using Lunina.Vfx;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Lunina.Missions
{
    /// <summary>
    /// Makes an exit read at a glance: dim and still while the objective is incomplete, then a burst of rising
    /// motes, a "ВЫХОД ОТКРЫТ" popup, and a slow glowing pulse (sprite + light) once it can be taken.
    /// </summary>
    public sealed class ExitBeacon : MonoBehaviour
    {
        [SerializeField] private ObjectiveTracker objective;
        [SerializeField] private SpriteRenderer zone;
        [SerializeField] private Light2D glow;
        [SerializeField] private float lockedAlpha = 0.18f;
        [SerializeField] private float openAlpha = 0.5f;
        [SerializeField] private float openIntensity = 1.6f;

        private bool _open;
        private float _openedAt;
        private Color _color;

        public bool IsOpen => _open;

        public void Configure(ObjectiveTracker tracker, SpriteRenderer zoneRenderer, Light2D light2D)
        {
            objective = tracker;
            zone = zoneRenderer;
            glow = light2D;
        }

        private void Awake()
        {
            _color = zone != null ? zone.color : Color.white;
            Apply(lockedAlpha, 0.2f);
        }

        private void Update()
        {
            var complete = objective == null || objective.IsComplete;
            if (complete && !_open)
            {
                _open = true;
                _openedAt = Time.time;
                if (zone != null)
                {
                    VfxService.Play(VfxKind.Unlock, zone.bounds.center, null, 1.5f);
                    VfxService.Popup("ВЫХОД ОТКРЫТ", zone.bounds.center, new Color(0.75f, 1f, 0.9f), 1.1f);
                }
            }
            if (!_open) return;

            // Flare on opening, then a calm breathing pulse; a mote now and then keeps it alive.
            var flare = Mathf.Clamp01(1f - (Time.time - _openedAt) / 0.8f);
            var pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f);
            Apply(Mathf.Lerp(openAlpha * 0.7f, openAlpha, pulse) + flare * 0.4f, openIntensity * (0.7f + 0.3f * pulse) + flare * 2f);
            if (zone != null && Random.value < Time.deltaTime * 3f) VfxService.Play(VfxKind.Unlock, zone.bounds.center, null, 0.1f);
        }

        private void Apply(float alpha, float intensity)
        {
            if (zone != null) zone.color = new Color(_color.r, _color.g, _color.b, alpha);
            if (glow != null) glow.intensity = intensity;
        }
    }
}
