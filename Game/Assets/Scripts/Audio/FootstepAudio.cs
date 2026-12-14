using Lunina.Core;
using Lunina.Missions;
using Lunina.Player;
using Lunina.Vfx;
using UnityEngine;

namespace Lunina.Audio
{
    /// <summary>
    /// Very quiet footsteps for the player: one step sound (plus a tiny dust puff at the feet) every
    /// <see cref="stepDistance"/> units travelled, so sprinting steps faster. In the platformer only while grounded.
    /// In a <see cref="Puddle"/> the step becomes a splash with spray, and a noise enemies can hear.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class FootstepAudio : MonoBehaviour
    {
        [SerializeField] private float stepDistance = 0.85f;
        [SerializeField] private float minSpeed = 0.5f;

        private Rigidbody2D _body;
        private PlatformerController2D _platformer;
        private Collider2D _collider;
        private float _travelled;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _platformer = GetComponent<PlatformerController2D>();
            _collider = GetComponent<Collider2D>();
        }

        private void Update()
        {
            var velocity = _body.velocity;
            var grounded = _platformer == null || _platformer.IsGrounded;
            var speed = _platformer != null ? Mathf.Abs(velocity.x) : velocity.magnitude;

            if (!grounded || speed < minSpeed)
            {
                _travelled = stepDistance * 0.7f; // first step comes quickly after starting to move
                return;
            }

            _travelled += speed * Time.deltaTime;
            if (_travelled < stepDistance) return;

            _travelled = 0f;
            var feet = _collider != null ? new Vector2(_collider.bounds.center.x, _collider.bounds.min.y) : (Vector2)transform.position;
            if (Puddle.PlayerInside && PlayerLocator.Current == transform)
            {
                AudioService.Instance?.Play(Sfx.Splash);
                VfxService.Play(VfxKind.Splash, feet);
                EventBus.Publish(new NoiseEvent { Position = feet, Radius = Puddle.NoiseRadius });
                return;
            }

            AudioService.Instance?.Play(Sfx.Step);
            VfxService.Play(VfxKind.StepDust, feet);
        }
    }
}
