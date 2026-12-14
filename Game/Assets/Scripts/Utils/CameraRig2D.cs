using Lunina.Core;
using UnityEngine;

namespace Lunina.Utils
{
    /// <summary>
    /// Smooth-follows the registered player (optional) inside bounds and applies screen shake
    /// requested through <see cref="CameraShakeEvent"/>, scaled by the screen-shake setting. Lives on the camera.
    /// </summary>
    public sealed class CameraRig2D : MonoBehaviour
    {
        [SerializeField] private bool followPlayer = true;
        [SerializeField] private float smoothTime = 0.15f;
        [SerializeField] private Vector2 offset;
        [SerializeField] private bool useBounds;
        [SerializeField] private Rect bounds = new Rect(-20f, -20f, 40f, 40f);

        private Vector3 _velocity;
        private Vector3 _basePosition;
        private float _shakeAmplitude;
        private float _shakeTimeLeft;
        private float _shakeDuration;

        private Camera _camera;
        private Rect _level;
        private float _aspect;
        private bool _initial = true;

        private void Awake()
        {
            _basePosition = transform.position;
            _camera = GetComponent<Camera>();
        }

        private void Start()
        {
            if (!followPlayer || useBounds) return;
            var floor = GameObject.Find("Floor")?.GetComponent<SpriteRenderer>();
            if (floor == null) return;
            _level = new Rect(floor.bounds.min, floor.bounds.size);
            FrameLevel();
        }

        private void FrameLevel()
        {
            _aspect = _camera.aspect;
            float x = Mathf.Clamp(_camera.orthographicSize * _aspect - .8f, 0, _level.width / 2);
            float y = Mathf.Clamp(_camera.orthographicSize - 1.1f, 0, _level.height / 2);
            bounds = Rect.MinMaxRect(_level.xMin + x, _level.yMin + y, _level.xMax - x, _level.yMax - y);
            useBounds = true;
        }

        private void OnEnable() => EventBus.Subscribe<CameraShakeEvent>(OnShake);
        private void OnDisable() => EventBus.Unsubscribe<CameraShakeEvent>(OnShake);

        private void OnShake(CameraShakeEvent e)
        {
            e.Amplitude *= GameSettings.ScreenShake;
            if (e.Amplitude <= 0f) return;
            // Strongest request wins; don't let small shakes cancel a big one.
            if (e.Amplitude < _shakeAmplitude * (_shakeTimeLeft / Mathf.Max(0.0001f, _shakeDuration))) return;
            _shakeAmplitude = e.Amplitude;
            _shakeDuration = _shakeTimeLeft = e.Duration;
        }

        private void LateUpdate()
        {
            if (_level.width > 0 && !Mathf.Approximately(_aspect, _camera.aspect)) FrameLevel();
            var player = PlayerLocator.Current;
            if (followPlayer && player != null)
            {
                var target = new Vector3(player.position.x + offset.x, player.position.y + offset.y, _basePosition.z);
                if (useBounds)
                {
                    target.x = Mathf.Clamp(target.x, bounds.xMin, bounds.xMax);
                    target.y = Mathf.Clamp(target.y, bounds.yMin, bounds.yMax);
                }
                _basePosition = _initial ? target : Vector3.SmoothDamp(_basePosition, target, ref _velocity, smoothTime);
                _initial = false;
            }

            var shake = Vector3.zero;
            if (_shakeTimeLeft > 0f)
            {
                _shakeTimeLeft -= Time.deltaTime;
                var strength = _shakeAmplitude * Mathf.Clamp01(_shakeTimeLeft / _shakeDuration);
                shake = (Vector3)(Random.insideUnitCircle * strength);
            }
            else
            {
                _shakeAmplitude = 0f;
            }

            transform.position = _basePosition + shake;
        }
    }
}
