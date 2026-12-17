using Lunina.Core;
using UnityEngine;

namespace Lunina.AI
{
    /// <summary>
    /// Senses for an NPC: a vision cone blocked by walls, hearing of <see cref="NoiseEvent"/>s and a
    /// "too close to miss" radius. Integrates them into a continuous AlertLevel (0..1) plus the last
    /// known player position. Contains no decision making; <see cref="EnemyAI"/> reads it.
    /// </summary>
    public sealed class EnemyPerception : MonoBehaviour
    {
        [Header("Sight")]
        [SerializeField] private float viewDistance = 7f;
        [SerializeField, Range(10f, 180f)] private float viewAngle = 70f;
        [SerializeField] private float proximityRadius = 1.2f;
        [SerializeField] private LayerMask obstacleMask;

        [Header("Hearing")]
        [SerializeField] private float hearingMultiplier = 1f;
        [SerializeField, Range(0f, 1f)] private float alertPerNoise = 0.3f;

        [Header("Alert")]
        [Tooltip("Alert gained per second while the player is in plain view at point-blank range.")]
        [SerializeField] private float alertRiseRate = 1.4f;
        [SerializeField] private float alertDecayRate = 0.12f;
        [Tooltip("Seconds after last stimulus before alert starts decaying.")]
        [SerializeField] private float decayDelay = 2f;

        private float _lastStimulusTime = float.NegativeInfinity;

        /// <summary>Unit vector the NPC is looking along. Set by the brain every frame.</summary>
        public Vector2 Facing { get; set; } = Vector2.down;
        public float AlertLevel { get; private set; }
        public bool CanSeePlayer { get; private set; }
        public Vector2 LastKnownPosition { get; private set; }
        public bool HasLastKnownPosition { get; private set; }
        public float TimeSinceSeen { get; private set; } = float.PositiveInfinity;
        /// <summary>Increments whenever a new stimulus arrives, so states can notice "something new happened".</summary>
        public int StimulusVersion { get; private set; }

        public float ViewDistance => viewDistance;
        public float ViewAngle => viewAngle;
        public LayerMask ObstacleMask
        {
            get => obstacleMask;
            set => obstacleMask = value;
        }

        private Vector2 Eye => transform.position;

        private void OnEnable() => EventBus.Subscribe<NoiseEvent>(OnNoise);
        private void OnDisable() => EventBus.Unsubscribe<NoiseEvent>(OnNoise);

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            var player = PlayerLocator.Current;
            UpdateSight(player != null ? (Vector2)player.position : default,
                player != null && CheckSight(player.position, out _));
        }

        // Scripted watches use the same sight accumulation, including distance and decay.
        public void UpdateSight(Vector2 position, bool visible)
        {
            CanSeePlayer = visible;
            if (CanSeePlayer)
            {
                var distance = Vector2.Distance(Eye, position);
                // Closer = faster detection; far edge of the cone still builds alert, just slowly.
                var closeness = 1f - Mathf.Clamp01(distance / viewDistance) * 0.75f;
                AlertLevel = Mathf.Clamp01(AlertLevel + alertRiseRate * closeness * Time.deltaTime);
                RegisterStimulus(position);
                TimeSinceSeen = 0f;
            }
            else
            {
                TimeSinceSeen += Time.deltaTime;
                if (Time.time - _lastStimulusTime > decayDelay)
                    AlertLevel = Mathf.Clamp01(AlertLevel - alertDecayRate * Time.deltaTime);
            }
        }

        /// <summary>True if target is within the cone (or proximity radius) with no wall in between.</summary>
        public bool CheckSight(Vector2 target, out float distance)
        {
            var toTarget = target - Eye;
            distance = toTarget.magnitude;
            if (distance > viewDistance) return false;

            var inProximity = distance <= proximityRadius;
            if (!inProximity && Vector2.Angle(Facing, toTarget) > viewAngle * 0.5f) return false;

            return !Physics2D.Linecast(Eye, target, obstacleMask);
        }

        /// <summary>Forces full alert (e.g. the player touched the NPC or an alarm fired).</summary>
        public void Alarm(Vector2 position)
        {
            AlertLevel = 1f;
            RegisterStimulus(position);
        }

        /// <summary>Caps alert (used when a search gives up, so the NPC doesn't immediately search again).</summary>
        public void CapAlert(float max) => AlertLevel = Mathf.Min(AlertLevel, max);

        private void OnNoise(NoiseEvent e)
        {
            var heardRadius = e.Radius * hearingMultiplier;
            if ((e.Position - Eye).sqrMagnitude > heardRadius * heardRadius) return;

            AlertLevel = Mathf.Clamp01(AlertLevel + alertPerNoise);
            RegisterStimulus(e.Position);
        }

        private void RegisterStimulus(Vector2 position)
        {
            LastKnownPosition = position;
            HasLastKnownPosition = true;
            _lastStimulusTime = Time.time;
            StimulusVersion++;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.9f, 0.3f, 0.6f);
            var half = viewAngle * 0.5f;
            var origin = transform.position;
            Gizmos.DrawLine(origin, origin + (Vector3)(Quaternion.Euler(0, 0, half) * Facing * viewDistance));
            Gizmos.DrawLine(origin, origin + (Vector3)(Quaternion.Euler(0, 0, -half) * Facing * viewDistance));
            Gizmos.DrawWireSphere(origin, proximityRadius);
        }
    }
}
