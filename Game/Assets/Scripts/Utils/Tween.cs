using System;
using System.Collections;
using UnityEngine;

namespace Lunina.Utils
{
    public enum Ease { Linear, InQuad, OutQuad, InOutQuad, InCubic, OutBack, InBack }

    /// <summary>
    /// Tiny coroutine tween library (no DOTween dependency). Every helper returns an IEnumerator,
    /// so attacks read as a script:  yield return foot.MoveTo(target, 0.12f, Ease.InCubic);
    /// </summary>
    public static class Tween
    {
        public static float Evaluate(Ease ease, float t)
        {
            t = Mathf.Clamp01(t);
            const float back = 1.70158f;
            switch (ease)
            {
                case Ease.InQuad: return t * t;
                case Ease.OutQuad: return 1f - (1f - t) * (1f - t);
                case Ease.InOutQuad: return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
                case Ease.InCubic: return t * t * t;
                case Ease.OutBack: return 1f + (back + 1f) * Mathf.Pow(t - 1f, 3f) + back * Mathf.Pow(t - 1f, 2f);
                case Ease.InBack: return (back + 1f) * t * t * t - back * t * t;
                default: return t;
            }
        }

        /// <summary>Drives onUpdate with an eased 0..1 value over duration seconds.</summary>
        public static IEnumerator Value(float duration, Action<float> onUpdate, Ease ease = Ease.Linear)
        {
            if (duration <= 0f)
            {
                onUpdate(1f);
                yield break;
            }

            for (var t = 0f; t < duration; t += Time.deltaTime)
            {
                onUpdate(Evaluate(ease, t / duration));
                yield return null;
            }

            onUpdate(1f);
        }

        public static IEnumerator MoveTo(this Transform tr, Vector3 target, float duration, Ease ease = Ease.InOutQuad)
        {
            var start = tr.position;
            return Value(duration, k => tr.position = Vector3.LerpUnclamped(start, target, k), ease);
        }

        public static IEnumerator ScaleTo(this Transform tr, Vector3 target, float duration, Ease ease = Ease.OutQuad)
        {
            var start = tr.localScale;
            return Value(duration, k => tr.localScale = Vector3.LerpUnclamped(start, target, k), ease);
        }

        public static IEnumerator RotateTo(this Transform tr, float zDegrees, float duration, Ease ease = Ease.InOutQuad)
        {
            var start = tr.eulerAngles.z;
            return Value(duration, k => tr.rotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(start, zDegrees, k)), ease);
        }

        public static IEnumerator ColorTo(this SpriteRenderer sr, Color target, float duration, Ease ease = Ease.Linear)
        {
            var start = sr.color;
            return Value(duration, k => sr.color = Color.LerpUnclamped(start, target, k), ease);
        }

        /// <summary>Jitters local position around its current value (telegraph "wind-up" tremble).</summary>
        public static IEnumerator Shake(this Transform tr, float amplitude, float duration)
        {
            var origin = tr.localPosition;
            for (var t = 0f; t < duration; t += Time.deltaTime)
            {
                var falloff = 1f - t / duration;
                tr.localPosition = origin + (Vector3)(UnityEngine.Random.insideUnitCircle * amplitude * falloff);
                yield return null;
            }
            tr.localPosition = origin;
        }

        /// <summary>Blinks a renderer between two colours (danger telegraph).</summary>
        public static IEnumerator Blink(this SpriteRenderer sr, Color a, Color b, float duration, float frequency = 8f)
        {
            for (var t = 0f; t < duration; t += Time.deltaTime)
            {
                sr.color = Mathf.Repeat(t * frequency, 1f) < 0.5f ? a : b;
                yield return null;
            }
            sr.color = a;
        }
    }
}
