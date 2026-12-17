using Lunina.Core;
using Lunina.Audio;
using Lunina.Vfx;
using Lunina.UI;
using UnityEngine;

namespace Lunina.Player
{
    /// <summary>
    /// Top-down stealth movement used in the bank and the dungeon. Walking is quiet; sprinting
    /// is fast but emits <see cref="NoiseEvent"/>s that guards and the dungeon antagonist can hear.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(InputReader))]
    public sealed class PlayerTopDownController : MonoBehaviour
    {
        [SerializeField] private float walkSpeed = 3.5f;
        public SprintStamina Stamina { get; } = new SprintStamina();
        [SerializeField] private float acceleration = 40f;
        [SerializeField] private float sprintNoiseRadius = 7f;
        [SerializeField] private float noiseInterval = 0.35f;

        private Rigidbody2D _body;
        private InputReader _input;
        private Vector2 _velocity;
        private float _nextNoiseTime;
        private float _nextLure;
        public float LureRemaining => Mathf.Max(0, _nextLure - Time.time);

        public static float LureDistance(Vector2 start, Vector2 direction)
        {
            const float range = 3f;
            const float radius = .12f;
            const int walls = 1 << 8;
            if (direction.sqrMagnitude < .001f || Physics2D.OverlapCircle(start, radius, walls))
                return 0f;
            var hit = Physics2D.CircleCast(start, radius, direction.normalized, range, walls);
            return hit.collider == null ? range : Mathf.Max(0f, hit.distance - .08f);
        }

        public bool TryLure()
        {
            if (MovementLocked || LureRemaining > 0 || Time.timeScale == 0 || PauseMenu.BlocksGameplayInput)
                return false;
            Vector2 start = transform.position;
            float distance = LureDistance(start, Facing);
            if (distance < .8f)
            {
                VfxService.Popup("СЛИШКОМ БЛИЗКО", start, Color.white);
                return false;
            }
            Vector2 landing = start + Facing * distance;
            _nextLure = Time.time + 8f;
            StartCoroutine(ThrowCoin(start, landing));
            return true;
        }

        private System.Collections.IEnumerator ThrowCoin(Vector2 start, Vector2 landing)
        {
            var coin = new GameObject("coin").AddComponent<SpriteRenderer>();
            PixelArt.DressItem(coin);
            coin.sortingOrder = 35;
            float duration = .12f + Vector2.Distance(start, landing) * .065f;
            for (float time = 0; time < duration; time += Time.deltaTime)
            {
                float t = time / duration;
                float arc = 4f * t * (1f - t);
                coin.transform.position = Vector2.Lerp(start, landing, t) + Vector2.up * (.26f * arc);
                coin.transform.localScale = Vector3.one * (.24f + .17f * arc);
                coin.transform.rotation = Quaternion.Euler(0, 0, 360f * t);
                yield return null;
            }
            Destroy(coin.gameObject);
            AudioService.PlayCue(Sfx.Coin);
            VfxService.Play(VfxKind.CoinBurst, landing);
            VfxService.Popup("ДЗЫНЬ!", landing, new Color(1f, .8f, .35f));
            EventBus.Publish(new NoiseEvent { Position = landing, Radius = 8f, IsLure = true });
        }

        /// <summary>Last non-zero movement direction (used for facing / interaction probes).</summary>
        public Vector2 Facing { get; private set; } = Vector2.down;
        public bool MovementLocked { get; set; }

        public bool Hidden { get; private set; }
        private int _releasedFrame = -1;
        public bool CanEnterBin => !MovementLocked && Time.frameCount != _releasedFrame;

        public void SetHidden(bool hidden)
        {
            Hidden = hidden;
            MovementLocked = hidden;
            _velocity = Vector2.zero;
            _body.velocity = Vector2.zero;
            foreach (var visual in GetComponentsInChildren<SpriteRenderer>()) visual.enabled = !hidden;
        }

        public void HoldLeg(bool held)
        {
            // The final escape press must not also interact with a bin.
            if (!held) _releasedFrame = Time.frameCount;
            MovementLocked = held;
            _velocity = Vector2.zero;
            _body.velocity = Vector2.zero;
        }

        public void LockAfterCapture()
        {
            MovementLocked = true;
            _velocity = Vector2.zero;
            _body.velocity = Vector2.zero;
            _body.constraints = RigidbodyConstraints2D.FreezeAll;
            _input.enabled = false;
        }

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _input = GetComponent<InputReader>();
            _body.gravityScale = 0f;
            _body.freezeRotation = true;
            _body.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        private void OnEnable() => PlayerLocator.Register(transform);
        private void OnDisable() => PlayerLocator.Unregister(transform);

        private void Update()
        {
            var move = MovementLocked ? Vector2.zero : Vector2.ClampMagnitude(_input.Move, 1f);
            if (move.sqrMagnitude > 0.01f) Facing = move.normalized;

            if (_input.LurePressed) TryLure();
            var sprinting = Stamina.Tick(_input.SprintHeld && move.sqrMagnitude > 0.01f, Time.deltaTime);
            var target = move * (sprinting ? SprintStamina.Speed : walkSpeed);
            _velocity = Vector2.MoveTowards(_velocity, target, acceleration * Time.deltaTime);

            if (sprinting && Time.time >= _nextNoiseTime)
            {
                _nextNoiseTime = Time.time + noiseInterval;
                EventBus.Publish(new NoiseEvent { Position = transform.position, Radius = sprintNoiseRadius });
            }
        }

        private void FixedUpdate() => _body.velocity = _velocity;
    }
}
