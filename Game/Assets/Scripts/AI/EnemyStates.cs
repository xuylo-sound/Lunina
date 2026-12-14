using UnityEngine;

namespace Lunina.AI
{
    public enum EnemyStateId { Idle, Patrol, Search, Chase, Interact }

    /// <summary>
    /// Base for one FSM state. States are plain C# objects created once by <see cref="EnemyAI"/> and
    /// reused, so Enter must reset any per-visit data. Local transitions (e.g. "arrived, go idle") live
    /// in the state; alert-driven transitions live in EnemyAI.EvaluateGlobalTransitions.
    /// </summary>
    public abstract class EnemyState
    {
        protected readonly EnemyAI AI;

        protected EnemyState(EnemyAI ai)
        {
            AI = ai;
        }

        public abstract EnemyStateId Id { get; }
        public virtual void Enter() { }
        public virtual void Tick(float dt) { }
        public virtual void Exit() { }
    }

    /// <summary>Stands still and slowly looks around, then patrols or wanders over to interact with something.</summary>
    public sealed class IdleState : EnemyState
    {
        private float _timer;
        private float _lookTimer;

        public IdleState(EnemyAI ai) : base(ai) { }
        public override EnemyStateId Id => EnemyStateId.Idle;

        public override void Enter()
        {
            AI.Stop();
            _timer = Random.Range(AI.IdleSecondsRange.x, AI.IdleSecondsRange.y);
            _lookTimer = 0f;
        }

        public override void Tick(float dt)
        {
            _lookTimer -= dt;
            if (_lookTimer <= 0f)
            {
                _lookTimer = Random.Range(0.6f, 1.4f);
                AI.LookAt(Quaternion.Euler(0f, 0f, Random.Range(-70f, 70f)) * AI.Facing);
            }

            _timer -= dt;
            if (_timer > 0f) return;

            if (AI.InteractionPoints.Count > 0 && Random.value < AI.InteractChance)
                AI.ChangeState(EnemyStateId.Interact);
            else if (AI.Waypoints.Count > 0)
                AI.ChangeState(EnemyStateId.Patrol);
            else
                Enter(); // nothing to do: keep idling
        }
    }

    /// <summary>Walks to the next waypoint, then idles there. Loops through waypoints in order.</summary>
    public sealed class PatrolState : EnemyState
    {
        public PatrolState(EnemyAI ai) : base(ai) { }
        public override EnemyStateId Id => EnemyStateId.Patrol;

        public override void Tick(float dt)
        {
            var points = AI.Waypoints;
            if (points.Count == 0)
            {
                AI.ChangeState(EnemyStateId.Idle);
                return;
            }

            var target = points[AI.NextWaypointIndex % points.Count];
            if (target == null || AI.MoveTowards(target.position, AI.PatrolSpeed))
            {
                AI.NextWaypointIndex = (AI.NextWaypointIndex + 1) % points.Count;
                AI.ChangeState(EnemyStateId.Idle);
            }
        }
    }

    /// <summary>
    /// Investigates: goes to the last known position, then sweeps random nearby points until the
    /// search times out or alert decays below the threshold. New stimuli re-target the search.
    /// </summary>
    public sealed class SearchState : EnemyState
    {
        private float _timeLeft;
        private Vector2 _target;
        private bool _reachedOrigin;
        private float _pauseTimer;
        private int _seenStimulus;

        public SearchState(EnemyAI ai) : base(ai) { }
        public override EnemyStateId Id => EnemyStateId.Search;

        public override void Enter()
        {
            _timeLeft = AI.SearchDuration;
            Retarget();
        }

        private void Retarget()
        {
            _target = AI.Perception.LastKnownPosition;
            _seenStimulus = AI.Perception.StimulusVersion;
            _reachedOrigin = false;
            _pauseTimer = 0f;
        }

        public override void Tick(float dt)
        {
            if (AI.Perception.StimulusVersion != _seenStimulus)
            {
                Retarget();
                _timeLeft = Mathf.Max(_timeLeft, AI.SearchDuration * 0.5f);
            }

            _timeLeft -= dt;
            if (_timeLeft <= 0f || AI.Perception.AlertLevel < AI.SearchThreshold * 0.5f)
            {
                // Give up: settle below the search threshold so we don't bounce straight back into Search.
                AI.Perception.CapAlert(AI.SearchThreshold * 0.8f);
                AI.ChangeState(AI.Waypoints.Count > 0 ? EnemyStateId.Patrol : EnemyStateId.Idle);
                return;
            }

            if (_pauseTimer > 0f)
            {
                _pauseTimer -= dt;
                return;
            }

            if (!AI.MoveTowards(_target, AI.SearchSpeed)) return;

            // Arrived: pause, glance around, then pick another spot near where the player was.
            _pauseTimer = Random.Range(0.5f, 1.2f);
            AI.LookAt(Random.insideUnitCircle);
            var origin = AI.Perception.LastKnownPosition;
            _target = AI.RandomPointNear(origin, _reachedOrigin ? AI.SearchRadius : AI.SearchRadius * 0.5f);
            _reachedOrigin = true;
        }
    }

    /// <summary>Runs at the player while visible; heads for the last known position when sight is lost.</summary>
    public sealed class ChaseState : EnemyState
    {
        public ChaseState(EnemyAI ai) : base(ai) { }
        public override EnemyStateId Id => EnemyStateId.Chase;

        public override void Tick(float dt)
        {
            var perception = AI.Perception;
            if (!perception.CanSeePlayer && perception.TimeSinceSeen > AI.LoseSightGrace)
            {
                AI.ChangeState(EnemyStateId.Search);
                return;
            }

            AI.MoveTowards(perception.LastKnownPosition, AI.ChaseSpeed);
        }
    }

    /// <summary>
    /// Walks to an <see cref="InteractionPoint"/> (cell door, chained corpse, organ...) and performs its
    /// action: faces it, triggers its effect and dialogue, waits for its duration, then patrols again.
    /// </summary>
    public sealed class InteractState : EnemyState
    {
        private InteractionPoint _point;
        private float _timer;
        private bool _performing;

        public InteractState(EnemyAI ai) : base(ai) { }
        public override EnemyStateId Id => EnemyStateId.Interact;

        public override void Enter()
        {
            var points = AI.InteractionPoints;
            _point = points.Count > 0 ? points[Random.Range(0, points.Count)] : null;
            _performing = false;
            if (_point == null) AI.ChangeState(EnemyStateId.Idle);
        }

        public override void Tick(float dt)
        {
            if (_point == null) return;

            if (!_performing)
            {
                if (!AI.MoveTowards(_point.StandPosition, AI.PatrolSpeed)) return;
                _performing = true;
                AI.LookAt(_point.LookDirection);
                _timer = _point.Perform(AI);
                return;
            }

            _timer -= dt;
            if (_timer <= 0f) AI.ChangeState(AI.Waypoints.Count > 0 ? EnemyStateId.Patrol : EnemyStateId.Idle);
        }

        public override void Exit() => _point?.Cancel();
    }
}
