using System.Collections;
using Lunina.Audio;
using Lunina.Combat;
using Lunina.Vfx;
using Lunina.Utils;
using UnityEngine;

namespace Lunina.Boss
{
    /// <summary>
    /// Phase 2 move (ranged). The eye glows and a thin flickering sight-line tracks the player
    /// (telegraph), freezes, then a thick beam fires along it and sweeps a few degrees.
    /// Dodge: move off the line after it freezes.
    /// </summary>
    public sealed class BeamAttack : BossAttack
    {
        [SerializeField] private Transform emitter;
        [SerializeField] private SpriteRenderer eye;
        [SerializeField] private SpriteRenderer sightLine;
        [SerializeField] private SpriteRenderer beam;
        [SerializeField] private DamageZone beamDamage;

        [Header("Timing (seconds, before phase speed)")]
        [SerializeField] private float chargeSeconds = 1.3f;
        [SerializeField] private float lockSeconds = 0.35f;
        [SerializeField] private float fireSeconds = 0.9f;

        [Header("Shape")]
        [SerializeField] private float length = 45f;
        [SerializeField] private float beamWidth = 1.2f;
        [SerializeField] private float sightLineWidth = 0.08f;
        [SerializeField] private float sweepDegrees = 18f;
        [SerializeField] private float trackSharpness = 5f;
        [SerializeField] private Color chargeColor = new Color(1f, 0.25f, 0.1f);

        private Color _eyeBaseColor;

        public void Configure(Transform origin, SpriteRenderer eyeRenderer, SpriteRenderer line, SpriteRenderer beamRenderer, DamageZone zone)
        {
            emitter = origin;
            eye = eyeRenderer;
            sightLine = line;
            beam = beamRenderer;
            beamDamage = zone;
        }

        private void Awake()
        {
            _eyeBaseColor = eye.color;
            Abort();
        }

        public override IEnumerator Execute(BossContext ctx)
        {
            var angle = AngleTo(ctx.PlayerPosition);
            sightLine.enabled = true;
            AudioService.Instance?.Play(Sfx.BossBeamCharge);

            for (var t = 0f; t < ctx.Scaled(chargeSeconds); t += Time.deltaTime)
            {
                var k = t / ctx.Scaled(chargeSeconds);
                angle = Mathf.LerpAngle(angle, AngleTo(ctx.PlayerPosition), 1f - Mathf.Exp(-trackSharpness * Time.deltaTime));
                Place(sightLine.transform, angle, sightLineWidth * (1f + k));
                sightLine.color = new Color(chargeColor.r, chargeColor.g, chargeColor.b, Random.Range(0.3f, 0.9f));
                eye.color = Color.Lerp(_eyeBaseColor, chargeColor, k);
                yield return null;
            }

            sightLine.color = chargeColor;
            yield return new WaitForSeconds(ctx.Scaled(lockSeconds));
            sightLine.enabled = false;

            // Fire and sweep away from where the player was standing.
            beam.enabled = true;
            beamDamage.Active = true;
            AudioService.Instance?.Play(Sfx.BossBeamFire);
            PostFxService.Pulse(new Color(1f, 0.6f, 0.3f), 0.45f, fireSeconds);
            Shake(0.25f, fireSeconds);
            var sweep = Random.value < 0.5f ? -sweepDegrees : sweepDegrees;
            yield return Tween.Value(ctx.Scaled(fireSeconds), k =>
            {
                Place(beam.transform, angle + sweep * k, beamWidth * (1f + 0.15f * Mathf.Sin(k * 40f)));
            }, Ease.InOutQuad);

            Abort();
        }

        public override void Abort()
        {
            StopAllCoroutines();
            if (beamDamage != null) beamDamage.Active = false;
            if (beam != null) beam.enabled = false;
            if (sightLine != null) sightLine.enabled = false;
            if (eye != null) eye.color = _eyeBaseColor;
        }

        private float AngleTo(Vector2 target)
        {
            var d = target - (Vector2)emitter.position;
            return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        }

        /// <summary>Stretches a unit-sized sprite from the emitter along angle. Assumes an unscaled parent.</summary>
        private void Place(Transform tr, float angleDegrees, float width)
        {
            var dir = new Vector2(Mathf.Cos(angleDegrees * Mathf.Deg2Rad), Mathf.Sin(angleDegrees * Mathf.Deg2Rad));
            tr.position = (Vector2)emitter.position + dir * (length * 0.5f);
            tr.rotation = Quaternion.Euler(0f, 0f, angleDegrees);
            tr.localScale = new Vector3(length, width, 1f);
        }
    }
}
