using UnityEngine;

namespace Lunina.Hazards
{
    /// <summary>
    /// Kinematic platform that eases back and forth between its start and start + offset. Whatever stands on
    /// top (the player) is carried along, because the platformer controller sets its own velocity every step
    /// and would otherwise slide off. A short dust puff marks each turn-around.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class MovingPlatform : MonoBehaviour
    {
        [SerializeField] private Vector2 offset = new Vector2(4f, 0f);
        [SerializeField] private float period = 4f;

        private readonly Collider2D[] _riders = new Collider2D[4];
        private Rigidbody2D _body;
        private BoxCollider2D _box;
        private Vector2 _start;
        private float _time;
        private bool _wasPastHalf;

        public void Configure(Vector2 travel, float seconds)
        {
            offset = travel;
            period = seconds;
        }

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.bodyType = RigidbodyType2D.Kinematic;
            _body.interpolation = RigidbodyInterpolation2D.Interpolate;
            _box = GetComponent<BoxCollider2D>();
            _start = _body.position;
        }

        private void FixedUpdate()
        {
            _time += Time.fixedDeltaTime;
            var cycle = Mathf.Repeat(_time / period, 1f);
            var k = cycle < 0.5f ? cycle * 2f : 2f - cycle * 2f; // ping-pong 0..1..0
            var target = _start + offset * Mathf.SmoothStep(0f, 1f, k);
            var delta = target - _body.position;

            // Carry riders: anything standing in a thin strip on top of the platform.
            var bounds = _box.bounds;
            var count = Physics2D.OverlapBoxNonAlloc(new Vector2(bounds.center.x, bounds.max.y + 0.08f),
                new Vector2(bounds.size.x * 0.95f, 0.14f), 0f, _riders);
            for (var i = 0; i < count; i++)
            {
                var rider = _riders[i].attachedRigidbody;
                if (rider == null || rider == _body || rider.bodyType != RigidbodyType2D.Dynamic) continue;
                rider.position += delta;
            }

            _body.MovePosition(target);

            var pastHalf = cycle >= 0.5f;
            if (pastHalf != _wasPastHalf) Vfx.VfxService.Play(Vfx.VfxKind.JumpDust, new Vector2(bounds.center.x, bounds.min.y), null, 0.6f);
            _wasPastHalf = pastHalf;
        }
    }
}
