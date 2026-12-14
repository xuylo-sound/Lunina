using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Lunina.Utils
{
    /// <summary>
    /// Police lights bouncing off wet walls: a set of 2D lights that alternate (red, blue, red...) with a
    /// sharp strobe envelope. Purely decorative; it sells "the whole district is looking for you".
    /// </summary>
    public sealed class SirenLight : MonoBehaviour
    {
        [SerializeField] private Light2D[] lights;
        [SerializeField] private float intensity = 1.4f;
        [SerializeField] private float speed = 2.2f;

        public void Configure(Light2D[] siren, float peak)
        {
            lights = siren;
            intensity = peak;
        }

        private void Update()
        {
            if (lights == null) return;
            for (var i = 0; i < lights.Length; i++)
            {
                if (lights[i] == null) continue;
                var phase = Mathf.Repeat(Time.time * speed + i * 0.5f, 1f);
                // Fast attack, slower decay, twice per cycle: the classic double flash.
                var flash = Mathf.Max(Envelope(phase), Envelope(Mathf.Repeat(phase - 0.18f, 1f)));
                lights[i].intensity = intensity * flash;
            }
        }

        private static float Envelope(float t) => t < 0.04f ? t / 0.04f : Mathf.Clamp01(1f - (t - 0.04f) / 0.14f);
    }
}
