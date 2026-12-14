using System.Collections;
using System.Collections.Generic;
using Lunina.Audio;
using Lunina.Combat;
using Lunina.Core;
using Lunina.Utils;
using Lunina.Vfx;
using UnityEngine;

namespace Lunina.Player
{
    /// <summary>
    /// Short-range punch in the facing direction. Damages any enemy-team <see cref="IDamageable"/>
    /// (boss hurtboxes) once per swing. The hit visual (the fist from perosnalsource/hit.png) is animated
    /// procedurally: it shoots out with an overshoot, stretches, pulls back and fades; consecutive punches
    /// alternate high/low like a jab-cross combo. A landed hit shakes the screen.
    /// </summary>
    [RequireComponent(typeof(InputReader), typeof(PlatformerController2D))]
    public sealed class PlayerMeleeAttack : MonoBehaviour
    {
        [SerializeField] private int damage = 2;
        [SerializeField] private float cooldown = 0.35f;
        [SerializeField] private Vector2 hitboxSize = new Vector2(1.6f, 1.2f);
        [SerializeField] private float reach = 1f;
        [SerializeField] private SpriteRenderer slashVisual;
        [Tooltip("Direction the hit art points in, degrees (fist drawing: 45 = towards upper right; triangle: 90).")]
        [SerializeField] private float artAngle = 90f;
        [SerializeField] private float visualScale = 1f;
        [SerializeField] private float punchSeconds = 0.18f;
        [SerializeField] private float hitShake = 0.12f;

        private readonly Collider2D[] _hits = new Collider2D[16];
        private readonly HashSet<IDamageable> _struck = new HashSet<IDamageable>();
        private InputReader _input;
        private PlatformerController2D _controller;
        private float _nextAttackTime;
        private int _comboIndex;
        private Coroutine _punch;
        private Color _visualColor = Color.white;

        public SpriteRenderer SlashVisual
        {
            get => slashVisual;
            set => slashVisual = value;
        }

        public void ConfigureVisual(SpriteRenderer visual, float pointsAtDegrees, float scale)
        {
            slashVisual = visual;
            artAngle = pointsAtDegrees;
            visualScale = scale;
        }

        private void Awake()
        {
            _input = GetComponent<InputReader>();
            _controller = GetComponent<PlatformerController2D>();
            if (slashVisual == null) return;
            slashVisual.enabled = false;
            _visualColor = slashVisual.color; // captured once: an interrupted punch must not keep its fade
        }

        private void Update()
        {
            if (!_input.AttackPressed || Time.time < _nextAttackTime) return;
            _nextAttackTime = Time.time + cooldown;
            Swing();
        }

        private void Swing()
        {
            var center = (Vector2)transform.position + Vector2.right * (_controller.FacingSign * reach);
            var count = Physics2D.OverlapBoxNonAlloc(center, hitboxSize, 0f, _hits);

            _struck.Clear();
            var landed = false;
            for (var i = 0; i < count; i++)
            {
                var target = _hits[i].GetComponentInParent<IDamageable>();
                if (target == null || target.Team != Team.Enemy || !_struck.Add(target)) continue;
                if (!target.TakeDamage(damage, transform.position)) continue;
                landed = true;
                VfxService.Play(VfxKind.PunchImpact, _hits[i].ClosestPoint(center));
            }

            AudioService.Instance?.Play(Sfx.Hit);

            if (landed && hitShake > 0f)
                EventBus.Publish(new CameraShakeEvent { Amplitude = hitShake, Duration = 0.12f });

            if (slashVisual == null) return;
            if (_punch != null) StopCoroutine(_punch);
            _punch = StartCoroutine(Punch(_controller.FacingSign, _comboIndex++ % 2 == 0 ? 0.15f : -0.1f, landed));
        }

        /// <summary>Procedural punch: extend with overshoot (60%), retract and fade (40%). Follows the player.</summary>
        private IEnumerator Punch(int sign, float heightOffset, bool landed)
        {
            var tr = slashVisual.transform;
            var baseColor = _visualColor;
            // Point the art along the facing direction (flipX mirrors the art angle for the left side).
            slashVisual.flipX = sign < 0;
            var baseRotation = sign > 0 ? -artAngle : artAngle;
            slashVisual.enabled = true;

            for (var t = 0f; t < punchSeconds; t += Time.deltaTime)
            {
                var k = t / punchSeconds;
                var extend = k < 0.6f
                    ? Tween.Evaluate(Ease.OutBack, k / 0.6f)
                    : 1f - 0.6f * Tween.Evaluate(Ease.InQuad, (k - 0.6f) / 0.4f);

                tr.position = transform.position + new Vector3(sign * (0.35f + reach * extend), heightOffset, 0f);
                tr.rotation = Quaternion.Euler(0f, 0f, baseRotation + sign * 12f * (1f - extend)); // small wind-up twist
                // Squash & stretch along the punch, plus a "pop" when it connects.
                var pop = landed && k > 0.45f && k < 0.75f ? 1.2f : 1f;
                tr.localScale = new Vector3(visualScale * (0.6f + 0.5f * extend) * pop, visualScale * (1.1f - 0.2f * extend) * pop, 1f);
                slashVisual.color = new Color(baseColor.r, baseColor.g, baseColor.b, k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f);
                yield return null;
            }

            slashVisual.color = baseColor;
            slashVisual.enabled = false;
            _punch = null;
        }

        private void OnDrawGizmosSelected()
        {
            var sign = Application.isPlaying && _controller != null ? _controller.FacingSign : 1;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(transform.position + Vector3.right * (sign * reach), hitboxSize);
        }
    }
}
