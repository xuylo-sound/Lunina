using System.Collections;
using Lunina.Audio;
using Lunina.Combat;
using Lunina.Core;
using Lunina.Vfx;
using UnityEngine;

namespace Lunina.Hazards
{
    /// <summary>
    /// A loose brick high up the staircase. Every few seconds: the ceiling rumbles and sheds dust and a red
    /// mark blinks on the step below (telegraph), then the brick drops, hurting anyone it hits, and bursts
    /// into shards on the step. Silent while the player is far away, so distant bricks don't spam the mix.
    /// </summary>
    public sealed class BrickDropper : MonoBehaviour
    {
        [SerializeField] private Transform brick;
        [SerializeField] private DamageZone brickDamage;
        [SerializeField] private SpriteRenderer warning;
        [SerializeField] private float floorY;
        [SerializeField] private Vector2 intervalRange = new Vector2(2.2f, 4f);
        [SerializeField] private float telegraphSeconds = 0.9f;
        [SerializeField] private float gravity = 30f;
        [SerializeField] private float audibleDistance = 11f;

        private Vector3 _home;

        public int Drops { get; private set; }

        public void Configure(Transform brickTransform, DamageZone zone, SpriteRenderer warningMark, float landY)
        {
            brick = brickTransform;
            brickDamage = zone;
            warning = warningMark;
            floorY = landY;
        }

        private void Awake()
        {
            _home = brick.position;
            brick.gameObject.SetActive(false);
            warning.enabled = false;
        }

        private void OnEnable() => StartCoroutine(Loop());

        private bool PlayerNear =>
            PlayerLocator.Current != null && Vector2.Distance(PlayerLocator.Current.position, transform.position) < audibleDistance;

        private IEnumerator Loop()
        {
            yield return new WaitForSeconds(Random.Range(0.5f, intervalRange.y));
            while (true)
            {
                yield return Telegraph();
                yield return Fall();
                yield return new WaitForSeconds(Random.Range(intervalRange.x, intervalRange.y));
            }
        }

        private IEnumerator Telegraph()
        {
            var near = PlayerNear;
            if (near) AudioService.Instance?.Play(Sfx.BrickRumble, 0.7f);
            warning.enabled = true;
            warning.transform.position = new Vector3(_home.x, floorY + 0.05f, 0f);
            var baseColor = warning.color;
            for (var t = 0f; t < telegraphSeconds; t += Time.deltaTime)
            {
                // Blinks faster as the drop gets closer.
                var rate = Mathf.Lerp(4f, 14f, t / telegraphSeconds);
                warning.color = new Color(baseColor.r, baseColor.g, baseColor.b, Mathf.Repeat(t * rate, 1f) < 0.5f ? baseColor.a : baseColor.a * 0.2f);
                if (near && Random.value < 0.15f) VfxService.Play(VfxKind.JumpDust, (Vector2)_home + Vector2.up * 0.3f, null, 0.4f);
                yield return null;
            }
            warning.color = baseColor;
        }

        private IEnumerator Fall()
        {
            brick.position = _home;
            brick.rotation = Quaternion.identity;
            brick.gameObject.SetActive(true);
            brickDamage.Active = true;

            var landY = floorY + brick.lossyScale.y * 0.5f;
            var speed = 0f;
            var spin = Random.Range(-200f, 200f);
            while (brick.position.y > landY)
            {
                speed += gravity * Time.deltaTime;
                brick.position += Vector3.down * (speed * Time.deltaTime);
                brick.Rotate(0f, 0f, spin * Time.deltaTime);
                yield return null;
            }

            brickDamage.Active = false;
            brick.gameObject.SetActive(false);
            warning.enabled = false;
            Drops++;

            var impact = new Vector2(_home.x, floorY);
            VfxService.Play(VfxKind.BrickShatter, impact);
            if (!PlayerNear) yield break;
            AudioService.Instance?.Play(Sfx.BrickCrash);
            EventBus.Publish(new CameraShakeEvent { Amplitude = 0.12f, Duration = 0.15f });
        }
    }
}
