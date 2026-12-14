using System;
using UnityEngine;

namespace Lunina.Combat
{
    public enum Team { Player, Enemy }

    public interface IDamageable
    {
        Team Team { get; }
        /// <summary>Returns true if damage was applied (false while invulnerable or dead).</summary>
        bool TakeDamage(int amount, Vector2 sourcePosition);
    }

    /// <summary>
    /// Hit points with brief invulnerability after each hit. Exposes C# events so presentation
    /// (flash, HUD, boss bar) and rules (death -> game over) stay in separate components.
    /// </summary>
    public sealed class Health : MonoBehaviour, IDamageable
    {
        [SerializeField] private Team team = Team.Enemy;
        [SerializeField, Min(1)] private int maxHealth = 3;
        [SerializeField, Min(0f)] private float invulnerabilitySeconds = 0.8f;

        private float _invulnerableUntil;

        public event Action<int, int> Changed;       // current, max
        public event Action<Vector2> Damaged;        // source position
        public event Action Died;

        public Team Team => team;
        public int Current { get; private set; }
        public int Max => maxHealth;
        public bool IsDead => Current <= 0;
        public float Normalized => (float)Current / maxHealth;

        private void Awake() => Current = maxHealth;

        private void Start() => Changed?.Invoke(Current, maxHealth);

        public void Configure(Team newTeam, int max, float invulnerability)
        {
            team = newTeam;
            maxHealth = Mathf.Max(1, max);
            invulnerabilitySeconds = invulnerability;
            Current = maxHealth;
        }

        public void Revive()
        {
            if (!IsDead) return;
            Current = maxHealth;
            _invulnerableUntil = Time.time + 1.5f;
            Changed?.Invoke(Current, maxHealth);
        }

        public bool TakeDamage(int amount, Vector2 sourcePosition)
        {
            if (IsDead || amount <= 0 || Time.time < _invulnerableUntil) return false;

            Current = Mathf.Max(0, Current - amount);
            _invulnerableUntil = Time.time + invulnerabilitySeconds;

            Damaged?.Invoke(sourcePosition);
            Changed?.Invoke(Current, maxHealth);
            if (IsDead) Died?.Invoke();
            return true;
        }
    }
}
