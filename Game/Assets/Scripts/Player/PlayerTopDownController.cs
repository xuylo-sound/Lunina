using Lunina.Core;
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
        [SerializeField] private float sprintSpeed = 6f;
        [SerializeField] private float acceleration = 40f;
        [SerializeField] private float sprintNoiseRadius = 7f;
        [SerializeField] private float noiseInterval = 0.35f;

        private Rigidbody2D _body;
        private InputReader _input;
        private Vector2 _velocity;
        private float _nextNoiseTime;

        /// <summary>Last non-zero movement direction (used for facing / interaction probes).</summary>
        public Vector2 Facing { get; private set; } = Vector2.down;
        public bool MovementLocked { get; set; }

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

            var sprinting = _input.SprintHeld && move.sqrMagnitude > 0.01f;
            var target = move * (sprinting ? sprintSpeed : walkSpeed);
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
