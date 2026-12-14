using UnityEngine;

namespace Lunina.Combat
{
    /// <summary>
    /// Trigger volume that damages anything of the target team while <see cref="Active"/>.
    /// Boss attacks toggle Active during their strike frames; telegraphs leave it off.
    /// Requires a trigger Collider2D (and a kinematic Rigidbody2D if it is moved by script).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class DamageZone : MonoBehaviour
    {
        [SerializeField] private int damage = 1;
        [SerializeField] private Team targetTeam = Team.Player;
        [SerializeField] private bool active;

        public bool Active
        {
            get => active;
            set => active = value;
        }

        public int Damage
        {
            get => damage;
            set => damage = value;
        }

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other) => TryHit(other);
        private void OnTriggerStay2D(Collider2D other) => TryHit(other);

        private void TryHit(Collider2D other)
        {
            if (!active) return;
            var target = other.GetComponentInParent<IDamageable>();
            if (target != null && target.Team == targetTeam)
                target.TakeDamage(damage, transform.position);
        }
    }
}
