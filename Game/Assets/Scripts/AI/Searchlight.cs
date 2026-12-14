using Lunina.Audio;
using Lunina.Core;
using Lunina.Vfx;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Lunina.AI
{
    /// <summary>
    /// Police searchlight in the alleys: a stationary eye that sweeps its cone back and forth, reusing
    /// <see cref="EnemyPerception"/> (walls block it) and <see cref="VisionConeRenderer"/>. While it sees the
    /// player it stops sweeping and follows them, buzzing. Once its alert fills, it raises the alarm: every guard
    /// in range gets the player's position (and goes to investigate), the light flashes red/blue, the screen pulses.
    /// It never catches anyone itself; it only calls the people who do.
    /// </summary>
    [RequireComponent(typeof(EnemyPerception))]
    public sealed class Searchlight : MonoBehaviour
    {
        [SerializeField] private float centerAngle = -90f;
        [SerializeField] private float sweepDegrees = 70f;
        [SerializeField] private float sweepSpeed = 0.5f;
        [SerializeField] private float trackSharpness = 3f;
        [SerializeField] private float alarmRadius = 18f;
        [SerializeField] private float alarmCooldown = 6f;
        [SerializeField] private Light2D beamLight;

        private static readonly Color Calm = new Color(1f, 0.95f, 0.75f);
        private static readonly Color Red = new Color(1f, 0.15f, 0.1f);
        private static readonly Color Blue = new Color(0.25f, 0.45f, 1f);

        private EnemyPerception _perception;
        private float _angle;
        private float _phase;
        private float _nextAlarmTime;
        private float _nextHumTime;
        private float _alarmFlash;

        public bool AlarmRaised { get; private set; }
        public int AlarmCount { get; private set; }

        public void Configure(float center, float sweep, float speed, Light2D light2D)
        {
            centerAngle = center;
            sweepDegrees = sweep;
            sweepSpeed = speed;
            beamLight = light2D;
        }

        private void Awake()
        {
            _perception = GetComponent<EnemyPerception>();
            _angle = centerAngle;
            _phase = Random.value * Mathf.PI * 2f;
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            var player = PlayerLocator.Current;
            float target;
            if (_perception.CanSeePlayer && player != null)
            {
                var d = (Vector2)(player.position - transform.position);
                target = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                if (Time.time >= _nextHumTime)
                {
                    _nextHumTime = Time.time + 0.45f;
                    AudioService.Instance?.Play(Sfx.SearchlightHum, 0.4f + 0.6f * _perception.AlertLevel);
                }
            }
            else
            {
                _phase += Time.deltaTime * sweepSpeed;
                target = centerAngle + Mathf.Sin(_phase) * sweepDegrees * 0.5f;
            }

            _angle = Mathf.LerpAngle(_angle, target, 1f - Mathf.Exp(-trackSharpness * Time.deltaTime));
            var rad = _angle * Mathf.Deg2Rad;
            _perception.Facing = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

            if (_perception.AlertLevel >= 0.99f && Time.time >= _nextAlarmTime && player != null) RaiseAlarm(player.position);

            _alarmFlash = Mathf.MoveTowards(_alarmFlash, 0f, Time.deltaTime * 0.5f);
            if (beamLight == null) return;
            beamLight.transform.rotation = Quaternion.Euler(0f, 0f, _angle - 90f); // Light2D cones point along +Y
            var flash = Mathf.Repeat(Time.time * 6f, 1f) < 0.5f ? Red : Blue;
            beamLight.color = _alarmFlash > 0f ? flash : Color.Lerp(Calm, Red, _perception.AlertLevel * 0.6f);
            beamLight.intensity = 1.2f + _perception.AlertLevel * 0.8f + _alarmFlash;
        }

        private void RaiseAlarm(Vector2 playerPosition)
        {
            AlarmRaised = true;
            AlarmCount++;
            _nextAlarmTime = Time.time + alarmCooldown;
            _alarmFlash = 1f;
            _perception.CapAlert(0.4f);

            AudioService.Instance?.Play(Sfx.SearchlightAlarm);
            VfxService.Play(VfxKind.Alarm, transform.position);
            VfxService.Popup("ТРЕВОГА!", transform.position + Vector3.up * 0.8f, Red, 1.3f);
            PostFxService.Pulse(Red, 0.7f, 1f);
            EventBus.Publish(new CameraShakeEvent { Amplitude = 0.2f, Duration = 0.4f });

            foreach (var enemy in FindObjectsOfType<EnemyAI>())
                if (((Vector2)enemy.transform.position - (Vector2)transform.position).sqrMagnitude <= alarmRadius * alarmRadius)
                    enemy.Perception.Alarm(playerPosition);
        }
    }
}
