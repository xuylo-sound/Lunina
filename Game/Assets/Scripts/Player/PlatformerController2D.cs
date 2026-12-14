using Lunina.Audio;
using Lunina.Core;
using Lunina.Vfx;
using UnityEngine;

namespace Lunina.Player
{
    /// <summary>
    /// Side-on platformer controller for the Mount Olympus arena. Includes coyote time, jump buffering
    /// and variable jump height so dodging the boss's swipes and shockwaves feels responsive.
    /// Jumps and hard landings get a whoosh/thud, a dust puff and a little squash on the visual.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(InputReader))]
    public sealed class PlatformerController2D : MonoBehaviour
    {
        [Header("Run")]
        [SerializeField] private float runSpeed = 7f;
        [SerializeField] private float groundAcceleration = 70f;
        [SerializeField] private float airAcceleration = 45f;

        [Header("Jump")]
        [SerializeField] private float jumpVelocity = 14f;
        [SerializeField] private float gravityScale = 3f;
        [SerializeField] private float fallGravityMultiplier = 1.6f;
        [Tooltip("Velocity multiplier when jump is released early (short hop).")]
        [SerializeField, Range(0f, 1f)] private float jumpCutMultiplier = 0.5f;
        [SerializeField] private float coyoteSeconds = 0.1f;
        [SerializeField] private float jumpBufferSeconds = 0.12f;

        [Header("Ground check")]
        [SerializeField] private LayerMask groundMask = ~0;
        [SerializeField] private float groundProbe = 0.08f;

        private Rigidbody2D _body;
        private Collider2D _collider;
        private InputReader _input;
        private float _lastGroundedTime = float.NegativeInfinity;
        private float _lastJumpPressedTime = float.NegativeInfinity;
        private bool _jumpCutRequested;
        private readonly RaycastHit2D[] _groundHits = new RaycastHit2D[4];
        private float _lowestAirVelocity;
        private Transform _visual;
        private Vector3 _visualScale = Vector3.one;
        private float _squash;

        private bool _stairs;
        public bool EchoReady { get; private set; }
        public bool IsGrounded { get; private set; }
        /// <summary>+1 right, -1 left.</summary>
        public int FacingSign { get; private set; } = 1;

        private void Awake()
        {
            _stairs = gameObject.scene.name == SceneNames.Stairs;
            _body = GetComponent<Rigidbody2D>();
            _collider = GetComponent<Collider2D>();
            _input = GetComponent<InputReader>();
            _body.freezeRotation = true;
            _body.gravityScale = gravityScale;
            _body.interpolation = RigidbodyInterpolation2D.Interpolate;
            _body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _body.sleepMode = RigidbodySleepMode2D.NeverSleep; // keep trigger contacts with moving hazards alive

            // The character art is the "Visual" child (see the scene builder); squash it, never the physics root.
            _visual = transform.Find("Visual");
            if (_visual != null) _visualScale = _visual.localScale;
        }

        private Vector2 Feet => new Vector2(_collider.bounds.center.x, _collider.bounds.min.y);

        private void LateUpdate()
        {
            if (_visual == null) return;
            // Squash (land, > 0) or stretch (jump, < 0), springing back to normal.
            _squash = Mathf.MoveTowards(_squash, 0f, Time.deltaTime * 4f);
            var s = Mathf.Sin(_squash * Mathf.PI * 0.5f) * 0.25f;
            _visual.localScale = new Vector3(_visualScale.x * (1f + s), _visualScale.y * (1f - s), _visualScale.z);
        }

        private void OnEnable() => PlayerLocator.Register(transform);
        private void OnDisable() => PlayerLocator.Unregister(transform);

        private void Update()
        {
            if (_input.JumpPressed) _lastJumpPressedTime = Time.time;

            // Short hop: releasing jump while rising cuts upward speed (applied in FixedUpdate).
            if (_input.JumpReleased) _jumpCutRequested = true;
        }

        private void FixedUpdate()
        {
            var wasGrounded = IsGrounded;
            IsGrounded = CheckGrounded();
            if (IsGrounded && _body.velocity.y <= .1f)
            {
                _lastGroundedTime = Time.time;
                EchoReady = _stairs;
            }
            if (!IsGrounded) _lowestAirVelocity = Mathf.Min(_lowestAirVelocity, _body.velocity.y);
            else if (!wasGrounded)
            {
                if (_lowestAirVelocity < -6f) Landed(Mathf.InverseLerp(-6f, -22f, _lowestAirVelocity));
                _lowestAirVelocity = 0f;
            }

            var inputX = _input.Move.x;
            if (Mathf.Abs(inputX) > 0.1f) FacingSign = inputX > 0f ? 1 : -1;

            var accel = IsGrounded ? groundAcceleration : airAcceleration;
            var vx = Mathf.MoveTowards(_body.velocity.x, inputX * runSpeed, accel * Time.fixedDeltaTime);
            var vy = _body.velocity.y;

            var canJump = Time.time - _lastGroundedTime <= coyoteSeconds;
            var wantsJump = Time.time - _lastJumpPressedTime <= jumpBufferSeconds;
            bool echo = !canJump && EchoReady && !IsGrounded;
            if ((canJump || echo) && wantsJump)
            {
                if (echo)
                {
                    EchoReady = false;
                    AudioService.PlayCue(Sfx.WhooshFast, .55f);
                    VfxService.Play(VfxKind.LandDust, Feet, Color.cyan);
                }
                vy = jumpVelocity;
                AudioService.Instance?.Play(Sfx.Jump);
                VfxService.Play(VfxKind.JumpDust, Feet);
                _squash = -0.8f;
                _lastJumpPressedTime = float.NegativeInfinity;
                _lastGroundedTime = float.NegativeInfinity;
                _jumpCutRequested = false;
            }
            else if (_jumpCutRequested)
            {
                if (vy > 0f) vy *= jumpCutMultiplier;
                _jumpCutRequested = false;
            }

            _body.gravityScale = vy < 0f ? gravityScale * fallGravityMultiplier : gravityScale;
            _body.velocity = new Vector2(vx, vy);
        }

        private void Landed(float hardness)
        {
            AudioService.Instance?.Play(Sfx.Land, 0.6f + 0.4f * hardness);
            VfxService.Play(VfxKind.LandDust, Feet, null, 0.5f + hardness);
            _squash = 0.5f + 0.5f * hardness;
        }

        private bool CheckGrounded()
        {
            var bounds = _collider.bounds;
            var size = new Vector2(bounds.size.x * 0.9f, groundProbe);
            var origin = new Vector2(bounds.center.x, bounds.min.y);
            var count = Physics2D.BoxCastNonAlloc(origin, size, 0f, Vector2.down, _groundHits, groundProbe, groundMask);

            for (var i = 0; i < count; i++)
            {
                var hit = _groundHits[i];
                if (hit.collider != _collider && !hit.collider.isTrigger && hit.normal.y > 0.5f) return true;
            }
            return false;
        }
    }
}
