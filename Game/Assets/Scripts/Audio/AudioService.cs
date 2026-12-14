using Lunina.Core;
using UnityEngine;

namespace Lunina.Audio
{
    /// <summary>
    /// Persistent 2D sound player owned by the GameManager. Plays the global cues from
    /// <see cref="SoundLibrary"/> through a small round-robin pool of AudioSources (so each one-shot can
    /// have its own pitch). Every one-shot is scaled by its category's volume from <see cref="GameSettings"/>.
    /// Also reacts to game events: the death sound on <see cref="PlayerDefeatedEvent"/>.
    /// </summary>
    public sealed class AudioService : MonoBehaviour
    {
        private const int PoolSize = 12;

        private readonly AudioSource[] _pool = new AudioSource[PoolSize];
        private int _next;

        private AudioSource _music;
        // Music level as a fraction of the configured music volume (1 = normal, 0.3 = ducked, 0 = silent).
        private float _musicLevel;
        private float _musicTarget;
        private float _musicFadeSpeed = 1f;
        private bool _stopWhenSilent;

        public static AudioService Instance { get; private set; }
        public SoundLibrary Library { get; private set; }
        /// <summary>The music clip currently assigned (playing or fading), or null.</summary>
        public AudioClip CurrentMusic => _music != null && _music.isPlaying || _musicTarget > 0f ? _music.clip : null;
        private float MusicVolume => (Library != null ? Library.MusicVolume : 0.45f) * GameSettings.MusicVolume;

        private void Awake()
        {
            Instance = this;
            Library = Resources.Load<SoundLibrary>("Audio/SoundLibrary");
            if (Library == null) Debug.LogWarning("[AudioService] Resources/Audio/SoundLibrary missing. Run Lunina > Import Audio.");

            for (var i = 0; i < PoolSize; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.ignoreListenerPause = true; // UI sounds keep working in the pause menu
                _pool[i] = source;
            }

            _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.spatialBlend = 0f;
            _music.volume = 0f;
        }

        private AudioClip _dial, _connected;
        public void PlayLineSignal(bool connected)
        {
            if (_dial == null) _dial = Resources.Load<AudioClip>("Audio/Dial");
            if (_connected == null) _connected = Resources.Load<AudioClip>("Audio/Connected");
            Play(connected ? _connected : _dial, .55f);
        }

        private void Update()
        {
            // Music fades run on unscaled time: they continue over paused black screens.
            if (Mathf.Approximately(_musicLevel, _musicTarget))
            {
                if (_stopWhenSilent && _musicTarget <= 0f && _music.isPlaying) _music.Stop();
            }
            else
            {
                _musicLevel = Mathf.MoveTowards(_musicLevel, _musicTarget, _musicFadeSpeed * Time.unscaledDeltaTime);
            }
            _music.volume = _musicLevel * MusicVolume; // also follows the settings slider live
        }

        /// <summary>Plays a looping track (fading in). The same track already playing just returns to full volume.</summary>
        public void PlayMusic(AudioClip clip, float fadeSeconds = 1f)
        {
            if (clip == null)
            {
                StopMusic(fadeSeconds);
                return;
            }

            if (_music.clip != clip || !_music.isPlaying)
            {
                _music.clip = clip;
                _musicLevel = 0f;
                _music.Play();
            }
            FadeMusic(1f, fadeSeconds, stopAtEnd: false);
        }

        /// <summary>Fades the music out and stops it. 0 seconds = instant cut.</summary>
        public void StopMusic(float fadeSeconds)
        {
            if (fadeSeconds <= 0f)
            {
                _music.Stop();
                _music.volume = _musicLevel = _musicTarget = 0f;
                _music.clip = null;
                return;
            }
            FadeMusic(0f, fadeSeconds, stopAtEnd: true);
        }

        /// <summary>Lowers the music to a fraction of its normal volume (e.g. during game over or the pause menu).</summary>
        public void DuckMusic(float fraction, float fadeSeconds) => FadeMusic(fraction, fadeSeconds, stopAtEnd: false);

        private void FadeMusic(float target, float seconds, bool stopAtEnd)
        {
            _musicTarget = target;
            _stopWhenSilent = stopAtEnd;
            _musicFadeSpeed = seconds <= 0f ? float.MaxValue : Mathf.Max(0.0001f, Mathf.Abs(_musicLevel - target) / seconds);
        }

        private void OnEnable() => EventBus.Subscribe<PlayerDefeatedEvent>(OnPlayerDefeated);
        private void OnDisable() => EventBus.Unsubscribe<PlayerDefeatedEvent>(OnPlayerDefeated);

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnPlayerDefeated(PlayerDefeatedEvent _) => Play(Sfx.Death);

        /// <summary>Static shortcut that is safe when no service exists (edit-mode tests, scenes without the manager).</summary>
        public static void PlayCue(Sfx sfx, float volumeScale = 1f)
        {
            if (Instance != null) Instance.Play(sfx, volumeScale);
        }

        public void Play(Sfx sfx) => Play(sfx, 1f);

        public void Play(Sfx sfx, float volumeScale)
        {
            var cue = Library != null ? Library.Get(sfx) : null;
            if (cue == null) return;
            Play(cue.Pick(), cue.Volume * volumeScale, cue.PitchJitter, cue.MaxSeconds, cue.Category);
        }

        /// <param name="maxSeconds">If &gt; 0 and the clip is longer, playback is cut after this many seconds.</param>
        public void Play(AudioClip clip, float volume = 1f, float pitchJitter = 0f, float maxSeconds = 0f,
            AudioCategory category = AudioCategory.Sfx)
        {
            if (clip == null) return;
            volume *= GameSettings.Volume(category);
            if (volume <= 0.0001f) return;

            var source = _pool[_next];
            _next = (_next + 1) % PoolSize;
            source.Stop();
            source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);

            if (maxSeconds > 0f && clip.length > maxSeconds)
            {
                // A scheduled end needs Play() rather than PlayOneShot().
                source.clip = clip;
                source.volume = volume;
                source.Play();
                source.SetScheduledEndTime(AudioSettings.dspTime + maxSeconds / Mathf.Max(0.1f, source.pitch));
                return;
            }

            source.volume = 1f;
            source.PlayOneShot(clip, volume);
        }
    }
}
