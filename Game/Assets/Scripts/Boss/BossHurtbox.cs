using Lunina.Combat;
using UnityEngine;

namespace Lunina.Boss
{
    /// <summary>
    /// Hittable part of the boss (foot, hand, ...). Forwards damage to the BossController, which scales
    /// it by the current vulnerability (high during recovery windows, zero during phase transitions).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class BossHurtbox : MonoBehaviour, IDamageable
    {
        [SerializeField] private BossController boss;

        public Team Team => Team.Enemy;

        public BossController Boss
        {
            get => boss;
            set => boss = value;
        }

        private void Awake()
        {
            if (boss == null) boss = GetComponentInParent<BossController>();
        }

        public bool TakeDamage(int amount, Vector2 sourcePosition) =>
            boss != null && boss.ApplyDamage(amount, sourcePosition);
    }
}
