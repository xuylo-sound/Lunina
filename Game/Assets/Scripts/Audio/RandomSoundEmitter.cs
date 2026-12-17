using Lunina.Core;
using UnityEngine;

namespace Lunina.Audio
{
    /// <summary>
    /// Plays a random clip from a set at random intervals: the Keeper's and the boss's phrases (silence of
    /// 6-9 s / 8-12 s after each one), the dungeon's "in hell" ambience (~15 s start to start). Never overlaps
    /// itself. Uses scaled time, so it is silent while the game is paused.
    /// </summary>
    public sealed class RandomSoundEmitter : MonoBehaviour
    {
        [SerializeField] private AudioClip[] clips;
        [Tooltip("Random seconds between sounds (see gapAfterClip).")]
        [SerializeField] private Vector2 intervalRange = new Vector2(10f, 15f);
        [Tooltip("On: the interval is the silence after a clip ends (phrases). Off: start-to-start (ambience).")]
        [SerializeField] private bool gapAfterClip;
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        [Tooltip("Where to play. Positional on an NPC, 2D (spatialBlend 0) for ambience. Defaults to this object's AudioSource.")]
        [SerializeField] private AudioSource source;
        [Tooltip("Settings volume group: Voice for phrases, Ambience for background sounds.")]
        [SerializeField] private AudioCategory category = AudioCategory.Voice;

        private float _nextTime;
        private int _lastIndex = -1;

        public AudioClip[] Clips => clips;
        public AudioClip LastPlayed { get; private set; }
        public event System.Action Played;

        public void Configure(AudioClip[] newClips, Vector2 interval, float newVolume, AudioSource target, bool silenceAfterClip = false,
            AudioCategory volumeGroup = AudioCategory.Voice)
        {
            category = volumeGroup;
            clips = newClips;
            intervalRange = interval;
            volume = newVolume;
            source = target;
            gapAfterClip = silenceAfterClip;
        }

        private void Awake()
        {
            if (source == null) source = GetComponent<AudioSource>();
        }

        private void OnEnable() => _nextTime = Time.time + Random.Range(intervalRange.x, intervalRange.y);

        private void Update()
        {
            if (Time.time < _nextTime || source == null || clips == null || clips.Length == 0) return;

            var clip = PickClip();
            if (clip != null)
            {
                source.PlayOneShot(clip, volume * GameSettings.Volume(category));
                LastPlayed = clip;
                Played?.Invoke();
            }

            var gap = Random.Range(intervalRange.x, intervalRange.y);
            var length = clip != null ? clip.length : 0f;
            _nextTime = Time.time + (gapAfterClip ? length + gap : Mathf.Max(gap, length + 0.5f));
        }

        private AudioClip PickClip()
        {
            if (clips.Length == 1) return clips[0];
            var index = Random.Range(0, _lastIndex < 0 ? clips.Length : clips.Length - 1);
            if (_lastIndex >= 0 && index >= _lastIndex) index++;
            _lastIndex = index;
            return clips[index];
        }
    }
}
