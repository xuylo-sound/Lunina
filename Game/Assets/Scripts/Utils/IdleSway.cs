using UnityEngine;

namespace Lunina.Utils
{
    /// <summary>Gentle breathing/sway loop for static characters (menu hero, the Keeper looming behind him).</summary>
    public sealed class IdleSway : MonoBehaviour
    {
        [SerializeField] private float bobHeight = 0.05f;
        [SerializeField] private float breathe = 0.015f;
        [SerializeField] private float swayDegrees = 1.5f;
        [SerializeField] private float speed = 1.2f;

        private Vector3 _basePosition;
        private Vector3 _baseScale;
        private float _phase;

        public void Configure(float bob, float breath, float sway, float newSpeed)
        {
            bobHeight = bob;
            breathe = breath;
            swayDegrees = sway;
            speed = newSpeed;
        }

        private void Awake()
        {
            _basePosition = transform.localPosition;
            _baseScale = transform.localScale;
            _phase = Random.value * 10f;
        }

        private void Update()
        {
            var t = (Time.time + _phase) * speed;
            transform.localPosition = _basePosition + Vector3.up * (Mathf.Sin(t) * bobHeight);
            transform.localScale = _baseScale * (1f + Mathf.Sin(t * 0.5f) * breathe);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.7f) * swayDegrees);
        }
    }
}
