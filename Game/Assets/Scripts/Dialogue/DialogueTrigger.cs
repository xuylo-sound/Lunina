using System;
using System.Collections.Generic;
using Lunina.Core;
using UnityEngine;

namespace Lunina.Dialogue
{
    /// <summary>
    /// Anything that can report how alarmed it is. Implemented by EnemyAI; the trigger depends only
    /// on this interface, so it also works on non-AI props (a speaking statue reports alert 0).
    /// </summary>
    public interface IAlertSource
    {
        /// <summary>0 = calm, 1 = fully alerted.</summary>
        float AlertLevel { get; }
        /// <summary>Lower-case state tag substituted for "{state}" in rule contexts (e.g. "patrol", "chase").</summary>
        string StateTag { get; }
    }

    /// <summary>
    /// One row of the trigger's rule table. Rules are tested top to bottom; the first one whose
    /// distance and alert band match supplies the context used to select a line.
    /// </summary>
    [Serializable]
    public sealed class DialogueRule
    {
        [Tooltip("Context to select from. '{state}' becomes the alert source's state, e.g. '{state}_near' -> 'chase_near'.")]
        public string Context = "{state}";
        [Min(0f)] public float MaxDistance = 6f;
        [Range(0f, 1f)] public float MinAlert;
        [Range(0f, 1f)] public float MaxAlert = 1f;

        public bool Matches(float distance, float alert) =>
            distance <= MaxDistance && alert >= MinAlert && alert <= MaxAlert;
    }

    /// <summary>
    /// Ambient, proximity- and alert-driven dialogue. Put it on an NPC (with an <see cref="IAlertSource"/>)
    /// or on a standalone prop/zone. Every few seconds it evaluates its rules against the player's
    /// distance and the current alert level and, if a rule matches, plays a selected line as a subtitle
    /// (and voice clip on <see cref="emitter"/>, positional).
    /// </summary>
    public sealed class DialogueTrigger : MonoBehaviour
    {
        [SerializeField] private DialogueDatabase database;
        [SerializeField] private List<DialogueRule> rules = new List<DialogueRule>
        {
            new DialogueRule { Context = "{state}_near", MaxDistance = 4f },
            new DialogueRule { Context = "{state}", MaxDistance = 12f }
        };

        [Tooltip("Random seconds between ambient lines.")]
        [SerializeField] private Vector2 intervalRange = new Vector2(5f, 10f);
        [SerializeField] private float evaluateEvery = 0.25f;
        [SerializeField] private int priority;
        [Tooltip("Play at most one line, then disable (narration zones).")]
        [SerializeField] private bool oneShot;
        [SerializeField] private AudioSource emitter;
        [Tooltip("Reactive lines (TryPlay) are only voiced if the player is within this distance.")]
        [SerializeField] private float reactiveMaxDistance = 14f;

        private IAlertSource _alertSource;
        private DialogueSelector _selector;
        private float _nextLineTime;
        private float _nextEvaluateTime;

        public DialogueDatabase Database
        {
            get => database;
            set { database = value; _selector = new DialogueSelector(value); }
        }

        private void Awake()
        {
            _alertSource = GetComponentInParent<IAlertSource>();
            _selector = new DialogueSelector(database);
            if (emitter == null) emitter = GetComponent<AudioSource>();
            _nextLineTime = Time.time + UnityEngine.Random.Range(1f, intervalRange.x);
        }

        private void Update()
        {
            if (Time.time < _nextEvaluateTime || Time.time < _nextLineTime) return;
            _nextEvaluateTime = Time.time + evaluateEvery;

            var player = PlayerLocator.Current;
            if (player == null) return;

            var distance = Vector2.Distance(player.position, transform.position);
            var alert = _alertSource?.AlertLevel ?? 0f;

            foreach (var rule in rules)
            {
                if (!rule.Matches(distance, alert)) continue;
                if (TryPlay(rule.Context)) break;
            }
        }

        /// <summary>
        /// Immediately selects and plays a line for a context (still respects per-line cooldowns).
        /// EnemyAI calls this on state changes for reactive barks, e.g. "chase_start".
        /// </summary>
        public bool TryPlay(string context)
        {
            if (!enabled) return false;

            var player = PlayerLocator.Current;
            if (player != null && Vector2.Distance(player.position, transform.position) > reactiveMaxDistance) return false;

            var resolved = ResolveContext(context);
            var alert = _alertSource?.AlertLevel ?? 0f;
            if (!_selector.TrySelect(resolved, alert, out var entry)) return false;

            DialogueSystem.Say(entry.ToLine(), priority, emitter);
            _nextLineTime = Time.time + UnityEngine.Random.Range(intervalRange.x, intervalRange.y);
            if (oneShot) enabled = false;
            return true;
        }

        private string ResolveContext(string context)
        {
            if (string.IsNullOrEmpty(context) || context.IndexOf("{state}", StringComparison.Ordinal) < 0) return context;
            return context.Replace("{state}", _alertSource?.StateTag ?? "idle");
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.9f, 0.3f, 0.3f, 0.5f);
            foreach (var rule in rules) Gizmos.DrawWireSphere(transform.position, rule.MaxDistance);
        }
    }
}
