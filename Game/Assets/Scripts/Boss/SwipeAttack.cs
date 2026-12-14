using System.Collections;
using Lunina.Audio;
using Lunina.Combat;
using Lunina.Utils;
using UnityEngine;

namespace Lunina.Boss
{
    /// <summary>
    /// Phase 3 move. The hand drops to ground level at the arena's edge and trembles while a warning
    /// stripe blinks across the floor (telegraph), then sweeps the whole ground lane.
    /// Dodge: get onto a floating platform (or time a jump over it). The hand rests at the far side
    /// during recovery, open to attack.
    /// </summary>
    public sealed class SwipeAttack : BossAttack
    {
        [SerializeField] private Transform hand;
        [SerializeField] private DamageZone handDamage;
        [SerializeField] private SpriteRenderer warningStripe;

        [Header("Timing (seconds, before phase speed)")]
        [SerializeField] private float windupSeconds = 0.7f;
        [SerializeField] private float telegraphSeconds = 1f;
        [SerializeField] private float sweepSeconds = 0.55f;

        [Header("Shape")]
        [SerializeField] private float edgeMargin = 1.5f;
        [SerializeField] private Color warningColor = new Color(0.9f, 0.1f, 0.1f, 0.45f);

        private Vector3 _restPosition;

        public void Configure(Transform handTransform, DamageZone zone, SpriteRenderer stripe)
        {
            hand = handTransform;
            handDamage = zone;
            warningStripe = stripe;
        }

        private void Awake()
        {
            _restPosition = hand.position;
            Abort();
        }

        public override IEnumerator Execute(BossContext ctx)
        {
            var laneY = ctx.GroundY + hand.lossyScale.y * 0.5f;
            var startX = ctx.ArenaMaxX + edgeMargin;
            var endX = ctx.ArenaMinX - edgeMargin;

            // Wind-up: lift, then plant at the edge of the arena.
            yield return hand.MoveTo(new Vector3(startX, laneY + 4f), ctx.Scaled(windupSeconds), Ease.InOutQuad);
            yield return hand.MoveTo(new Vector3(startX, laneY), ctx.Scaled(0.2f), Ease.InQuad);
            Shake(0.2f, 0.2f);

            // Telegraph: tremble + blinking lane warning.
            warningStripe.enabled = true;
            warningStripe.transform.position = new Vector3((ctx.ArenaMinX + ctx.ArenaMaxX) * 0.5f, laneY);
            StartCoroutine(warningStripe.Blink(warningColor, Color.clear, ctx.Scaled(telegraphSeconds), 7f));
            yield return hand.Shake(0.15f, ctx.Scaled(telegraphSeconds));
            warningStripe.enabled = false;

            handDamage.Active = true;
            AudioService.Instance?.Play(Sfx.BossSwipe);
            yield return hand.MoveTo(new Vector3(endX, laneY), ctx.Scaled(sweepSeconds), Ease.InQuad);
            handDamage.Active = false;
            Shake(0.35f, 0.3f);
        }

        public override IEnumerator Retract(BossContext ctx)
        {
            yield return hand.MoveTo(hand.position + Vector3.up * 6f, ctx.Scaled(0.5f), Ease.OutQuad);
            yield return hand.MoveTo(_restPosition, ctx.Scaled(0.8f), Ease.InOutQuad);
        }

        public override void Abort()
        {
            StopAllCoroutines();
            if (handDamage != null) handDamage.Active = false;
            if (warningStripe != null) warningStripe.enabled = false;
        }
    }
}
