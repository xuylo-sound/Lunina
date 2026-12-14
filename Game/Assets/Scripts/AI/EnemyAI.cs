using System.Collections.Generic;
using Lunina.Core;
using Lunina.Dialogue;
using UnityEngine;

namespace Lunina.AI
{
    /// <summary>
    /// Finite-state-machine brain for the dungeon antagonist (and the bank guard): Idle, Patrol, Search,
    /// Chase and Interact. Fully offline and deterministic apart from small random choices.
    ///
    /// Responsibilities are split:
    ///  - <see cref="EnemyPerception"/> senses and produces AlertLevel / LastKnownPosition.
    ///  - This class owns the FSM, global transitions (driven by alert thresholds) and movement.
    ///  - Each <see cref="EnemyState"/> (EnemyStates.cs) holds the behaviour for one state.
    ///  - <see cref="NavGrid2D"/> (optional) routes around walls when the direct line is blocked.
    ///  - <see cref="DialogueTrigger"/> (optional) speaks ambient lines and reacts to state changes via
    ///    the "&lt;state&gt;_start" context, e.g. "chase_start".
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(EnemyPerception))]
    public sealed class EnemyAI : MonoBehaviour, IAlertSource
    {
        [Header("Movement")]
        [SerializeField] private float patrolSpeed = 1.8f;
        [SerializeField] private float searchSpeed = 2.6f;
        [SerializeField] private float chaseSpeed = 4.2f;
        [Tooltip("Degrees per second the head/vision cone can turn.")]
        [SerializeField] private float turnSpeed = 300f;
        [SerializeField] private float arriveDistance = 0.2f;
        [Tooltip("Body radius used to test whether a straight line to the target is clear of walls.")]
        [SerializeField] private float clearanceRadius = 0.35f;
        [SerializeField] private float repathSeconds = 0.5f;

        [Header("Patrol / Idle")]
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private Vector2 idleSecondsRange = new Vector2(1.2f, 2.5f);

        [Header("Search / Chase")]
        [SerializeField, Range(0f, 1f)] private float searchThreshold = 0.3f;
        [SerializeField, Range(0f, 1f)] private float chaseThreshold = 0.8f;
        [SerializeField] private float searchDuration = 7f;
        [SerializeField] private float searchRadius = 3f;
        [Tooltip("Seconds without sight before a chase degrades into a search.")]
        [SerializeField] private float loseSightGrace = 1.5f;
        [Tooltip("Gap between the NPC's and the player's collider surfaces that counts as a catch.")]
        [SerializeField] private float catchDistance = 0.2f;
        [SerializeField] private string catchMessage = "Тебя нашли.";

        [Header("Interact")]
        [SerializeField] private InteractionPoint[] interactionPoints;
        [SerializeField, Range(0f, 1f)] private float interactChance = 0.35f;

        [Header("Optional")]
        [SerializeField] private DialogueTrigger dialogue;

        private readonly Dictionary<EnemyStateId, EnemyState> _states = new Dictionary<EnemyStateId, EnemyState>();
        private Rigidbody2D _body;
        private Collider2D _collider;
        private Transform _cachedPlayer;
        private Collider2D _playerCollider;
        private Vector2 _desiredVelocity;
        private Vector2 _desiredFacing = Vector2.down;
        private bool _hasCaughtPlayer;

        // Path following (only used when the direct line is blocked and a NavGrid2D exists).
        private readonly List<Vector2> _path = new List<Vector2>();
        private int _pathIndex;
        private Vector2 _pathGoal;
        private float _nextRepathTime;

        public EnemyPerception Perception { get; private set; }
        public EnemyState Current { get; private set; }
        public EnemyStateId CurrentId => Current?.Id ?? EnemyStateId.Idle;
        public event System.Action<EnemyStateId, EnemyStateId> StateChanged;

        // Tuning exposed to states (read-only).
        public float PatrolSpeed => patrolSpeed;
        public float SearchSpeed => searchSpeed;
        public float ChaseSpeed => chaseSpeed;
        public float SearchDuration => searchDuration;
        public float SearchRadius => searchRadius;
        public float LoseSightGrace => loseSightGrace;
        public float SearchThreshold => searchThreshold;
        public Vector2 IdleSecondsRange => idleSecondsRange;
        public IReadOnlyList<Transform> Waypoints => waypoints ?? System.Array.Empty<Transform>();
        public IReadOnlyList<InteractionPoint> InteractionPoints => interactionPoints ?? System.Array.Empty<InteractionPoint>();
        public float InteractChance => interactChance;
        public int NextWaypointIndex { get; set; }
        public Vector2 Position => _body.position;
        public Vector2 Facing => Perception.Facing;

        // IAlertSource
        public float AlertLevel => Perception.AlertLevel;
        public string StateTag => CurrentId.ToString().ToLowerInvariant();

        public void Configure(Transform[] patrol, InteractionPoint[] points, DialogueTrigger trigger)
        {
            waypoints = patrol;
            interactionPoints = points;
            dialogue = trigger;
        }

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _collider = GetComponent<Collider2D>();
            _body.gravityScale = 0f;
            _body.freezeRotation = true;
            _body.interpolation = RigidbodyInterpolation2D.Interpolate;
            Perception = GetComponent<EnemyPerception>();
            if (dialogue == null) dialogue = GetComponent<DialogueTrigger>();

            _states[EnemyStateId.Idle] = new IdleState(this);
            _states[EnemyStateId.Patrol] = new PatrolState(this);
            _states[EnemyStateId.Search] = new SearchState(this);
            _states[EnemyStateId.Chase] = new ChaseState(this);
            _states[EnemyStateId.Interact] = new InteractState(this);
        }

        private void Start() => ChangeState(EnemyStateId.Idle);

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            if (_hasCaughtPlayer) return;

            EvaluateGlobalTransitions();
            Current?.Tick(Time.deltaTime);
            UpdateFacing();
            CheckCatch();
        }

        private void FixedUpdate() => _body.velocity = _hasCaughtPlayer ? Vector2.zero : _desiredVelocity;

        /// <summary>Alert-driven transitions that apply from any state (perception overrides routine).</summary>
        private void EvaluateGlobalTransitions()
        {
            var alert = Perception.AlertLevel;
            var id = CurrentId;

            if (Perception.CanSeePlayer && alert >= chaseThreshold && id != EnemyStateId.Chase)
            {
                ChangeState(EnemyStateId.Chase);
                return;
            }

            var isCalmState = id == EnemyStateId.Idle || id == EnemyStateId.Patrol || id == EnemyStateId.Interact;
            if (isCalmState && alert >= searchThreshold && Perception.HasLastKnownPosition)
                ChangeState(EnemyStateId.Search);
        }

        public void ChangeState(EnemyStateId id)
        {
            var previous = Current;
            if (previous != null && previous.Id == id) return;

            previous?.Exit();
            Current = _states[id];
            Current.Enter();

            StateChanged?.Invoke(previous?.Id ?? id, id);
            if (dialogue != null && previous != null) dialogue.TryPlay($"{StateTag}_start");
        }

        // ---------- Movement API used by states ----------

        /// <summary>
        /// Steers towards target: straight if the line is clear, otherwise along an A* path from
        /// <see cref="NavGrid2D"/>. Returns true once within arrive distance.
        /// </summary>
        public bool MoveTowards(Vector2 target, float speed)
        {
            var position = _body.position;
            if ((target - position).magnitude <= arriveDistance)
            {
                Stop();
                return true;
            }

            var steerTo = HasClearLine(position, target) ? target : NextPathPoint(position, target);
            var dir = (steerTo - position).normalized;
            _desiredVelocity = dir * speed;
            _desiredFacing = dir;
            return false;
        }

        private bool HasClearLine(Vector2 from, Vector2 to)
        {
            var delta = to - from;
            var distance = delta.magnitude;
            return distance < 0.001f ||
                   !Physics2D.CircleCast(from, clearanceRadius, delta / distance, distance, Perception.ObstacleMask);
        }

        private Vector2 NextPathPoint(Vector2 position, Vector2 target)
        {
            var grid = NavGrid2D.Active;
            if (grid == null) return target;

            var goalMoved = (target - _pathGoal).sqrMagnitude > 0.25f;
            if (goalMoved || Time.time >= _nextRepathTime || _pathIndex >= _path.Count)
            {
                _pathGoal = target;
                _nextRepathTime = Time.time + repathSeconds;
                _pathIndex = 0;
                if (!grid.FindPath(position, target, _path)) return target;
            }

            // Skip ahead to the furthest corner we can already walk to directly (string pulling).
            while (_pathIndex + 1 < _path.Count && HasClearLine(position, _path[_pathIndex + 1])) _pathIndex++;
            if (_pathIndex < _path.Count && (_path[_pathIndex] - position).sqrMagnitude < 0.04f) _pathIndex++;

            return _pathIndex < _path.Count ? _path[_pathIndex] : target;
        }

        public void Stop() => _desiredVelocity = Vector2.zero;

        public void LookAt(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0.0001f) _desiredFacing = direction.normalized;
        }

        private void UpdateFacing()
        {
            var current = Perception.Facing;
            var angle = Vector2.SignedAngle(current, _desiredFacing);
            var step = Mathf.Clamp(angle, -turnSpeed * Time.deltaTime, turnSpeed * Time.deltaTime);
            Perception.Facing = (Quaternion.Euler(0f, 0f, step) * current).normalized;
        }

        private void CheckCatch()
        {
            var player = PlayerLocator.Current;
            if (player == null || CurrentId != EnemyStateId.Chase) return;
            if (SurfaceDistanceTo(player) > catchDistance) return;

            _hasCaughtPlayer = true;
            Stop();
            dialogue?.TryPlay("caught");
            EventBus.Publish(new PlayerDefeatedEvent { Cause = catchMessage });
        }

        // Surface-to-surface distance, so the catch works regardless of sprite/collider sizes
        // (centre distance can never get below the sum of the two radii).
        private float SurfaceDistanceTo(Transform player)
        {
            if (player != _cachedPlayer)
            {
                _cachedPlayer = player;
                _playerCollider = player.GetComponent<Collider2D>();
            }

            if (_collider == null || _playerCollider == null)
                return Vector2.Distance(player.position, _body.position);

            return Physics2D.Distance(_collider, _playerCollider).distance;
        }

        /// <summary>Picks a random reachable point near origin (not inside walls) for searching.</summary>
        public Vector2 RandomPointNear(Vector2 origin, float radius)
        {
            for (var i = 0; i < 6; i++)
            {
                var candidate = origin + Random.insideUnitCircle * radius;
                if (!Physics2D.Linecast(origin, candidate, Perception.ObstacleMask)) return candidate;
            }
            return origin;
        }
    }
}
