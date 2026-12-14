using System.Collections;
using Lunina.Core;
using UnityEngine;

namespace Lunina.Boss
{
    /// <summary>Read-only snapshot of what an attack needs to know about the fight.</summary>
    public readonly struct BossContext
    {
        public readonly Transform Player;
        /// <summary>Phase speed multiplier: durations are divided by this.</summary>
        public readonly float Speed;
        public readonly float GroundY;
        public readonly float ArenaMinX;
        public readonly float ArenaMaxX;

        public BossContext(Transform player, float speed, float groundY, float arenaMinX, float arenaMaxX)
        {
            Player = player;
            Speed = Mathf.Max(0.1f, speed);
            GroundY = groundY;
            ArenaMinX = arenaMinX;
            ArenaMaxX = arenaMaxX;
        }

        public Vector2 PlayerPosition => Player != null ? (Vector2)Player.position : new Vector2((ArenaMinX + ArenaMaxX) * 0.5f, GroundY);
        public float Scaled(float seconds) => seconds / Speed;
    }

    /// <summary>
    /// One boss move, as a component on the boss (Open/Closed: add new attacks without touching
    /// BossController). Lifecycle driven by the controller:
    ///   Execute (telegraph + strike)  ->  recovery window (boss is vulnerable)  ->  Retract (back to rest).
    /// Abort must leave all hitboxes off and visuals hidden; it is called if the boss dies mid-attack.
    /// </summary>
    public abstract class BossAttack : MonoBehaviour
    {
        [SerializeField] private string displayName = "Атака";
        [SerializeField, Min(0f)] private float weight = 1f;
        [Tooltip("Seconds the boss stays exposed after the strike (damage multiplier applies).")]
        [SerializeField, Min(0f)] private float recoverySeconds = 1.5f;

        public string DisplayName => displayName;
        public float Weight => weight;
        public float RecoverySeconds => recoverySeconds;

        public abstract IEnumerator Execute(BossContext ctx);

        public virtual IEnumerator Retract(BossContext ctx) { yield break; }

        public abstract void Abort();

        protected static void Shake(float amplitude, float duration) =>
            EventBus.Publish(new CameraShakeEvent { Amplitude = amplitude, Duration = duration });
    }
}
