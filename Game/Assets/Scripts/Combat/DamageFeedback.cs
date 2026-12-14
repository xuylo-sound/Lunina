using System.Collections;
using Lunina.Core;
using Lunina.Vfx;
using UnityEngine;

namespace Lunina.Combat
{
    /// <summary>Flashes sprites red when the attached Health is damaged, plus optional camera shake.</summary>
    [RequireComponent(typeof(Health))]
    public sealed class DamageFeedback : MonoBehaviour
    {
        [SerializeField] private Color flashColor = new Color(1f, 0.3f, 0.3f);
        [SerializeField] private float flashSeconds = 0.12f;
        [SerializeField] private float shakeAmplitude = 0.15f;
        [Tooltip("Spray red shards from this object when hit (player).")]
        [SerializeField] private bool hurtVfx;

        private Health _health;
        private SpriteRenderer[] _renderers;
        private Color[] _restoreColors;
        private Coroutine _flash;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _renderers = GetComponentsInChildren<SpriteRenderer>(true);
            _restoreColors = new Color[_renderers.Length];
        }

        private void OnEnable() => _health.Damaged += OnDamaged;
        private void OnDisable() => _health.Damaged -= OnDamaged;

        private void OnDamaged(Vector2 _)
        {
            if (_flash != null)
            {
                StopCoroutine(_flash);
                Restore();
            }
            _flash = StartCoroutine(Flash());

            if (shakeAmplitude > 0f)
                EventBus.Publish(new CameraShakeEvent { Amplitude = shakeAmplitude, Duration = 0.15f });
            if (hurtVfx) VfxService.Play(VfxKind.PlayerHurt, transform.position);
        }

        // Colours are captured at flash time (not Awake) so tints applied later, like boss phases, survive.
        private IEnumerator Flash()
        {
            for (var i = 0; i < _renderers.Length; i++)
            {
                _restoreColors[i] = _renderers[i].color;
                _renderers[i].color = new Color(flashColor.r, flashColor.g, flashColor.b, _restoreColors[i].a);
            }
            yield return new WaitForSeconds(flashSeconds);
            Restore();
            _flash = null;
        }

        private void Restore()
        {
            for (var i = 0; i < _renderers.Length; i++) _renderers[i].color = _restoreColors[i];
        }
    }
}
