using Lunina.Core;
using UnityEngine;

namespace Lunina.Audio
{
    /// <summary>
    /// Seamless background loop for a level (rain in the alleys, wind on the stairs). Fades in on start
    /// and follows the Ambience volume slider live. The clips are pre-looped by the sound import script
    /// (tail crossfaded into the head), so the loop point is inaudible.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class AmbienceLoop : MonoBehaviour
    {
        [SerializeField] private AudioClip clip;
        [SerializeField, Range(0f, 1f)] private float volume = 0.6f;
        [SerializeField] private float fadeInSeconds = 2f;

        private AudioSource _source;
        private float _fade;

        public AudioClip Clip => clip;

        public void Configure(AudioClip loop, float newVolume)
        {
            clip = loop;
            volume = newVolume;
        }

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = true;
            _source.spatialBlend = 0f;
            _source.clip = clip;
            _source.volume = 0f;
        }

        private void Start()
        {
            if (clip == null) return;
            _source.time = Random.Range(0f, clip.length); // never start two visits on the same raindrop
            _source.Play();
        }

        private void Update()
        {
            _fade = Mathf.MoveTowards(_fade, 1f, Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeInSeconds));
            _source.volume = volume * _fade * GameSettings.AmbienceVolume;
        }
    }
}
