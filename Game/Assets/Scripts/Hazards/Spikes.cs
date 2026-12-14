using Lunina.Combat;
using Lunina.Vfx;
using UnityEngine;

namespace Lunina.Hazards
{
    /// <summary>
    /// Rusty spikes on a step. Touching them costs 1 HP and bounces the player up and away, so one mistake
    /// is a lesson rather than a stun-lock (the player's invulnerability covers the bounce). Trigger collider.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class Spikes : MonoBehaviour
    {
        [SerializeField] private int damage = 1;
        [SerializeField] private float bounceVelocity = 11f;

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other) => Hit(other);
        private void OnTriggerStay2D(Collider2D other) => Hit(other);

        private void Hit(Collider2D other)
        {
            var health = other.GetComponentInParent<Health>();
            if (health == null || health.Team != Team.Player) return;
            if (!health.TakeDamage(damage, transform.position)) return;

            var body = other.attachedRigidbody;
            if (body != null)
            {
                var away = Mathf.Sign(body.position.x - transform.position.x);
                body.velocity = new Vector2(away * 4f, bounceVelocity);
            }
            VfxService.Play(VfxKind.PunchImpact, other.ClosestPoint(transform.position));
        }
    }
}
