using System.Collections;
using Lunina.Audio;
using Lunina.Combat;
using Lunina.Utils;
using Lunina.Vfx;
using UnityEngine;

namespace Lunina.Boss
{
    /// <summary>
    /// Phase 1 move. The giant foot rises into the sky and tracks the player, its shadow growing and
    /// blinking on the ground (telegraph), locks for a beat, then slams down and sends shockwaves
    /// rolling outward along the ground. Dodge: run out from under it, then jump the shockwave.
    /// The foot stays planted during recovery, which is the window to hit it.
    /// </summary>
    public sealed class StompAttack : BossAttack
    {
        [SerializeField] private Transform foot;
        [SerializeField] private DamageZone footDamage;
        [SerializeField] private SpriteRenderer shadow;
        [SerializeField] private DamageZone[] shockwaves = new DamageZone[2];

        [Header("Timing (seconds, before phase speed)")]
        [SerializeField] private float liftSeconds = 0.6f;
        [SerializeField] private float trackSeconds = 1.3f;
        [SerializeField] private float lockSeconds = 0.3f;
        [SerializeField] private float slamSeconds = 0.12f;

        [Header("Shape")]
        [SerializeField] private float liftHeight = 11f;
        [SerializeField] private float trackSharpness = 4f;
        [SerializeField] private float shockwaveSpeed = 11f;
        [SerializeField] private float shockwaveRange = 16f;
        [SerializeField] private Color shadowColor = new Color(0.6f, 0f, 0.05f, 0.55f);

        private Vector3 _restPosition;
        private Vector3 _shadowScale;

        public void Configure(Transform footTransform, DamageZone footZone, SpriteRenderer shadowRenderer, DamageZone[] waves)
        {
            foot = footTransform;
            footDamage = footZone;
            shadow = shadowRenderer;
            shockwaves = waves;
        }

        private void Awake()
        {
            _restPosition = foot.position;
            _shadowScale = shadow.transform.localScale;
            Abort();
        }

        private float FootHalfHeight => foot.lossyScale.y * 0.5f;

        public override IEnumerator Execute(BossContext ctx)
        {
            var airY = ctx.GroundY + liftHeight;
            yield return foot.MoveTo(new Vector3(foot.position.x, airY), ctx.Scaled(liftSeconds), Ease.OutQuad);

            // Telegraph: hover over the player, shadow swelling as it "descends".
            shadow.enabled = true;
            var x = foot.position.x;
            for (var t = 0f; t < ctx.Scaled(trackSeconds); t += Time.deltaTime)
            {
                var targetX = Mathf.Clamp(ctx.PlayerPosition.x, ctx.ArenaMinX, ctx.ArenaMaxX);
                x = Mathf.Lerp(x, targetX, 1f - Mathf.Exp(-trackSharpness * Time.deltaTime));
                foot.position = new Vector3(x, airY);
                PlaceShadow(x, ctx, t / ctx.Scaled(trackSeconds));
                shadow.color = Mathf.Repeat(t * 6f, 1f) < 0.5f ? shadowColor : Color.clear;
                yield return null;
            }

            // Lock: last chance to move.
            shadow.color = shadowColor;
            PlaceShadow(x, ctx, 1f);
            yield return new WaitForSeconds(ctx.Scaled(lockSeconds));

            footDamage.Active = true;
            yield return foot.MoveTo(new Vector3(x, ctx.GroundY + FootHalfHeight), slamSeconds, Ease.InCubic);
            Shake(0.6f, 0.4f);
            AudioService.Instance?.Play(Sfx.BossStomp);
            AudioService.Instance?.Play(Sfx.BossShockwave, 0.8f);
            VfxService.Play(VfxKind.StompDust, new Vector2(x, ctx.GroundY));
            PostFxService.Pulse(new Color(0.4f, 0.3f, 0.3f), 0.4f, 0.4f);
            shadow.enabled = false;
            StartCoroutine(Shockwave(shockwaves.Length > 0 ? shockwaves[0] : null, x, -1f, ctx));
            StartCoroutine(Shockwave(shockwaves.Length > 1 ? shockwaves[1] : null, x, 1f, ctx));

            yield return new WaitForSeconds(0.1f);
            footDamage.Active = false;
        }

        public override IEnumerator Retract(BossContext ctx)
        {
            yield return foot.MoveTo(foot.position + Vector3.up * 3f, ctx.Scaled(0.35f), Ease.OutQuad);
            yield return foot.MoveTo(_restPosition, ctx.Scaled(0.6f), Ease.InOutQuad);
        }

        public override void Abort()
        {
            StopAllCoroutines();
            if (footDamage != null) footDamage.Active = false;
            if (shadow != null) shadow.enabled = false;
            foreach (var wave in shockwaves)
                if (wave != null) wave.gameObject.SetActive(false);
        }

        private void PlaceShadow(float x, BossContext ctx, float grow)
        {
            shadow.transform.position = new Vector3(x, ctx.GroundY + 0.05f);
            shadow.transform.localScale = Vector3.Scale(_shadowScale, new Vector3(Mathf.Lerp(0.3f, 1f, grow), 1f, 1f));
        }

        private IEnumerator Shockwave(DamageZone wave, float originX, float direction, BossContext ctx)
        {
            if (wave == null) yield break;

            var tr = wave.transform;
            var y = ctx.GroundY + tr.lossyScale.y * 0.5f;
            tr.position = new Vector3(originX, y);
            wave.gameObject.SetActive(true);
            wave.Active = true;

            for (var travelled = 0f; travelled < shockwaveRange; travelled += shockwaveSpeed * Time.deltaTime)
            {
                tr.position = new Vector3(originX + direction * travelled, y);
                yield return null;
            }

            wave.Active = false;
            wave.gameObject.SetActive(false);
        }
    }
}
