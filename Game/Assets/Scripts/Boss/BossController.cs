using System;
using System.Collections;
using System.Collections.Generic;
using Lunina.Audio;
using Lunina.Combat;
using Lunina.Core;
using Lunina.Dialogue;
using Lunina.Utils;
using Lunina.Vfx;
using UnityEngine;

namespace Lunina.Boss
{
    public enum BossState { Intro, Idle, Attacking, Recovering, PhaseTransition, Dead }

    /// <summary>
    /// A phase is a health band with its own attack pool and tempo. Phases are entered top to bottom
    /// as health drops below <see cref="StartsBelowHealth"/>.
    /// </summary>
    [Serializable]
    public sealed class BossPhase
    {
        public string Name = "Фаза";
        [Range(0f, 1f)] public float StartsBelowHealth = 1f;
        public BossAttack[] Attacks;
        [Tooltip("Pause between attacks.")]
        public float IdleSeconds = 1.2f;
        [Tooltip("Divides all attack timings. 1.3 = 30% faster.")]
        public float Speed = 1f;
        public Color Tint = Color.white;
        [TextArea] public string Roar;
    }

    /// <summary>
    /// Brain of the giant on Mount Olympus. Runs a coroutine loop:
    ///   Intro -> [pick attack from current phase -> Execute -> Recovering (vulnerable) -> Retract -> Idle] ...
    /// Health thresholds trigger phase transitions (invulnerable roar, recolour, faster tempo).
    /// Attacks are separate <see cref="BossAttack"/> components, so this class only sequences them.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class BossController : MonoBehaviour
    {
        [SerializeField] private string bossName = "Колосс";
        [SerializeField] private BossPhase[] phases;
        [SerializeField] private Transform body;
        [SerializeField] private SpriteRenderer[] tintRenderers;

        [Header("Arena")]
        [SerializeField] private float groundY = -6f;
        [SerializeField] private float arenaMinX = -14f;
        [SerializeField] private float arenaMaxX = 8f;

        [Header("Damage")]
        [Tooltip("Damage multiplier outside of recovery windows (chip damage).")]
        [SerializeField] private float baseDamageMultiplier = 0.5f;
        [Tooltip("Damage multiplier while recovering after an attack.")]
        [SerializeField] private float vulnerableDamageMultiplier = 2f;

        [Header("Audio")]
        [Tooltip("Random boss phrases; enabled after the intro, silenced on death.")]
        [SerializeField] private RandomSoundEmitter voice;

        [Header("Pacing")]
        [SerializeField] private float introSeconds = 2.5f;
        [SerializeField, TextArea] private string introLine = "ТЫ ПРОДЕЛАЛ ВЕСЬ ЭТОТ ПУТЬ, ЧТОБЫ УМЕРЕТЬ НА МОЕЙ ГОРЕ?";

        private Health _health;
        private BossAttack _currentAttack;
        private BossAttack _lastAttack;
        private int _phaseIndex = -1;
        private SpriteRenderer _clockPanel;
        private Vector3 _bodyBaseScale = Vector3.one;

        public BossState State { get; private set; } = BossState.Intro;
        public BossPhase CurrentPhase => _phaseIndex >= 0 ? phases[_phaseIndex] : null;
        public event Action<BossState> StateChanged;
        public event Action<int, BossPhase> PhaseChanged;

        public RandomSoundEmitter Voice
        {
            get => voice;
            set => voice = value;
        }

        public void Configure(string displayName, BossPhase[] newPhases, Transform bodyTransform, SpriteRenderer[] tinted,
            float ground, float minX, float maxX)
        {
            bossName = displayName;
            phases = newPhases;
            body = bodyTransform;
            tintRenderers = tinted;
            groundY = ground;
            arenaMinX = minX;
            arenaMaxX = maxX;
        }

        private void Awake()
        {
            _health = GetComponent<Health>();
            if (body != null) _bodyBaseScale = body.localScale;
            if (voice != null) voice.enabled = false; // silent until the fight actually starts
        }

        private void OnEnable()
        {
            _health.Died += OnDied;
            _health.Damaged += OnDamaged;
        }

        private void OnDisable()
        {
            _health.Died -= OnDied;
            _health.Damaged -= OnDamaged;
        }

        private void OnDamaged(Vector2 _) => AudioService.Instance?.Play(Sfx.BossHurt);

        private void Start()
        {
            if (phases == null || phases.Length == 0)
            {
                Debug.LogError("[BossController] No phases configured.", this);
                enabled = false;
                return;
            }
            StartCoroutine(FightLoop());
        }

        private void Update()
        {
            // Idle "breathing" so the giant never looks static.
            if (body != null && State != BossState.Dead)
                body.localScale = _bodyBaseScale * (1f + Mathf.Sin(Time.time * 1.3f) * 0.008f);
        }

        /// <summary>Entry point for hurtboxes. Returns true if any damage was applied.</summary>
        public bool ApplyDamage(int amount, Vector2 source)
        {
            var multiplier = DamageMultiplier;
            if (multiplier <= 0f) return false;
            return _health.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(amount * multiplier)), source);
        }

        public float DamageMultiplier
        {
            get
            {
                switch (State)
                {
                    case BossState.Recovering: return vulnerableDamageMultiplier;
                    case BossState.Idle:
                    case BossState.Attacking: return baseDamageMultiplier;
                    default: return 0f; // Intro, PhaseTransition, Dead
                }
            }
        }

        private BossContext Context => new BossContext(PlayerLocator.Current, CurrentPhase?.Speed ?? 1f, groundY, arenaMinX, arenaMaxX);

        private IEnumerator FightLoop()
        {
            SetState(BossState.Intro);
            yield return new WaitForSeconds(introSeconds * 0.4f);
            yield return Roar(introLine, 1.6f);
            yield return new WaitForSeconds(introSeconds * 0.6f);
            if (voice != null) voice.enabled = true;

            while (State != BossState.Dead)
            {
                var targetPhase = PhaseForHealth(_health.Normalized);
                if (targetPhase != _phaseIndex) yield return EnterPhase(targetPhase);

                var attack = PickAttack(CurrentPhase);
                if (attack == null)
                {
                    yield return new WaitForSeconds(1f);
                    continue;
                }

                _currentAttack = attack;
                SetState(BossState.Attacking);
                yield return attack.Execute(Context);

                SetState(BossState.Recovering);
                yield return new WaitForSeconds(attack.RecoverySeconds);

                SetState(BossState.Idle);
                yield return attack.Retract(Context);
                _currentAttack = null;
                _lastAttack = attack;

                yield return new WaitForSeconds(Context.Scaled(CurrentPhase.IdleSeconds));
            }
        }

        private IEnumerator EnterPhase(int index)
        {
            var first = _phaseIndex < 0;
            _phaseIndex = index;
            var phase = phases[index];
            PhaseChanged?.Invoke(index, phase);
            if (first) yield break; // phase 1 starts straight after the intro roar

            SetState(BossState.PhaseTransition);
            if (_clockPanel == null)
            {
                _clockPanel = new GameObject("Clock panel").AddComponent<SpriteRenderer>();
                _clockPanel.transform.position = new Vector3(-4f, 2.6f, 0);
                _clockPanel.sortingOrder = -12;
            }
            _clockPanel.sprite = PixelArt.ClockPanel(index >= 2);
            AudioService.Instance?.Play(Sfx.BossPhase);
            Vfx.PostFxService.Pulse(new Color(0.9f, 0.1f, 0.05f), 0.9f, 1.5f);
            foreach (var r in tintRenderers ?? Array.Empty<SpriteRenderer>())
                if (r != null) StartCoroutine(r.ColorTo(phase.Tint, 1.2f));
            yield return Roar(phase.Roar, 2f);
            Lunina.Core.States.MissionState.Note(index == 1 ? "beat_clock" : "beat_lift");
            SetState(BossState.Idle);
        }

        private IEnumerator Roar(string line, float seconds)
        {
            if (!string.IsNullOrEmpty(line))
                DialogueSystem.Say(new DialogueLine(bossName.ToUpperInvariant(), line, seconds + 0.8f), priority: 5);

            EventBus.Publish(new CameraShakeEvent { Amplitude = 0.45f, Duration = seconds });
            if (body != null) yield return body.Shake(0.25f, seconds);
            else yield return new WaitForSeconds(seconds);
        }

        private int PhaseForHealth(float normalized)
        {
            var result = 0;
            for (var i = 0; i < phases.Length; i++)
                if (normalized <= phases[i].StartsBelowHealth) result = i;
            return Mathf.Max(result, _phaseIndex); // never regress
        }

        private readonly List<BossAttack> _pool = new List<BossAttack>();

        /// <summary>Weighted random pick from the phase pool, avoiding an immediate repeat when possible.</summary>
        private BossAttack PickAttack(BossPhase phase)
        {
            _pool.Clear();
            var total = 0f;
            foreach (var a in phase.Attacks ?? Array.Empty<BossAttack>())
            {
                if (a == null || a.Weight <= 0f) continue;
                _pool.Add(a);
                total += a.Weight;
            }

            if (_pool.Count > 1 && _pool.Remove(_lastAttack)) total -= _lastAttack.Weight;
            if (_pool.Count == 0) return null;

            var roll = UnityEngine.Random.value * total;
            foreach (var a in _pool)
            {
                roll -= a.Weight;
                if (roll <= 0f) return a;
            }
            return _pool[_pool.Count - 1];
        }

        private void SetState(BossState state)
        {
            if (State == state) return;
            State = state;
            StateChanged?.Invoke(state);
        }

        private void OnDied()
        {
            StopAllCoroutines();
            if (voice != null) voice.enabled = false;
            AudioService.Instance?.Play(Sfx.BossDeath);
            _currentAttack?.Abort();
            foreach (var p in phases)
            foreach (var a in p.Attacks ?? Array.Empty<BossAttack>())
                if (a != null) a.Abort();

            SetState(BossState.Dead);
            StartCoroutine(DeathRoutine());
        }

        /// <summary>Bursts at random points on the visible part of the body while it sinks.</summary>
        private IEnumerator DeathExplosions(float seconds)
        {
            var cam = Camera.main;
            for (var t = 0f; t < seconds; t += 0.2f)
            {
                if (tintRenderers != null && tintRenderers.Length > 0 && tintRenderers[0] != null)
                {
                    var b = tintRenderers[0].bounds;
                    var point = new Vector2(UnityEngine.Random.Range(b.min.x, b.max.x), UnityEngine.Random.Range(b.min.y, b.max.y));
                    if (cam != null)
                    {
                        var view = cam.ViewportToWorldPoint(new Vector3(0.98f, 0.95f, 0f));
                        point = Vector2.Min(point, view); // keep bursts on screen
                    }
                    VfxService.Play(VfxKind.BossExplosion, point);
                }
                yield return new WaitForSeconds(0.2f);
            }
        }

        private IEnumerator DeathRoutine()
        {
            DialogueSystem.Say(new DialogueLine(bossName.ToUpperInvariant(), "Подожди… Твой телефон…", 3f), priority: 6);
            EventBus.Publish(new CameraShakeEvent { Amplitude = 0.7f, Duration = 3f });

            var root = transform;
            var sinkTo = root.position + Vector3.down * 2f;
            if (body != null) StartCoroutine(body.Shake(0.4f, 3f)); // shake the child, sink the root
            StartCoroutine(DeathExplosions(3.5f));
            yield return root.MoveTo(sinkTo, 3.5f, Ease.InQuad);

            EventBus.Publish(new MissionCompletedEvent { Mission = MissionId.MountOlympus });
        }
    }
}
