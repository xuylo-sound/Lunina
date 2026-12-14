using System;
using UnityEngine;

namespace Lunina.Audio
{
    /// <summary>Global sound cues played through <see cref="AudioService"/>.</summary>
    public enum Sfx
    {
        // Original cues (named fields on the library).
        StartLevel, TakeLoot, Death, Step, Hit, Text, BossHurt, BossDeath,

        // Interface.
        UiHover, UiClick, UiBack, UiSlider, UiOpen, UiClose, UiStart,
        // Transitions and presentation.
        Whoosh, CutToBlack, LevelTitle, WhooshFast, GameOver, Victory, EndingPop, LoadingTick,
        // Pick-ups and objectives.
        Coin, KeyPickup, ObjectiveComplete, Locked, Checkpoint, Popup,
        // Stealth.
        VaultTick, VaultOpen, Spotted, SearchStart, SearchlightAlarm, SearchlightHum, Splash, VanDoor,
        // Platforming.
        Jump, Land, PlayerHurt, BrickRumble, BrickCrash, PlatformMove,
        // Boss.
        BossStomp, BossBeamCharge, BossBeamFire, BossSwipe, BossPhase, BossShockwave,
    }

    /// <summary>Volume group a sound belongs to (each has its own slider in the settings).</summary>
    public enum AudioCategory { Sfx, Music, Voice, Ui, Ambience }

    /// <summary>One cue: a set of interchangeable clips with volume and random pitch variation.</summary>
    [Serializable]
    public sealed class SoundCue
    {
        public AudioClip[] Clips = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float Volume = 1f;
        [Tooltip("Random pitch +/- this amount, so repeated sounds (steps, hits) don't sound robotic.")]
        [Range(0f, 0.5f)] public float PitchJitter;
        [Tooltip("Cut clips longer than this many seconds (0 = play in full). Guards against long recordings.")]
        [Min(0f)] public float MaxSeconds;
        public AudioCategory Category = AudioCategory.Sfx;

        [NonSerialized] private int _lastIndex = -1;

        /// <summary>Random clip, avoiding the one played last time when there is a choice.</summary>
        public AudioClip Pick()
        {
            if (Clips == null || Clips.Length == 0) return null;
            if (Clips.Length == 1) return Clips[0];

            var index = UnityEngine.Random.Range(0, Clips.Length - 1);
            if (index >= _lastIndex && _lastIndex >= 0) index++;
            _lastIndex = index;
            return Clips[index];
        }
    }

    /// <summary>A cue from the extended set, keyed by its <see cref="Sfx"/> id.</summary>
    [Serializable]
    public sealed class NamedCue
    {
        public Sfx Id;
        public SoundCue Cue = new SoundCue();
    }

    /// <summary>
    /// Clip assignments for the global cues. Generated from source/audio by Lunina > Import Audio
    /// into Assets/Resources/Audio/SoundLibrary.asset; volumes can be tuned in the inspector.
    /// The extended cues (UI, pick-ups, boss, ...) come from the personal SFX library, see source/audio/SOUND_SOURCES.md.
    /// </summary>
    [CreateAssetMenu(menuName = "Lunina/Sound Library", fileName = "SoundLibrary")]
    public sealed class SoundLibrary : ScriptableObject
    {
        public SoundCue StartLevel = new SoundCue { Volume = 0.9f };
        public SoundCue TakeLoot = new SoundCue { Volume = 0.8f, PitchJitter = 0.05f };
        public SoundCue Death = new SoundCue { Volume = 1f };
        public SoundCue Step = new SoundCue { Volume = 0.12f, PitchJitter = 0.1f };
        public SoundCue Hit = new SoundCue { Volume = 0.85f, PitchJitter = 0.08f };
        [Tooltip("Loops while subtitle text is being typed.")]
        public SoundCue Text = new SoundCue { Volume = 0.35f, Category = AudioCategory.Ui };
        [Tooltip("Boss loses HP. minushpboss2 is a 79 s recording, so clips are cut to their first sound.")]
        public SoundCue BossHurt = new SoundCue { Volume = 0.8f, PitchJitter = 0.05f, MaxSeconds = 0.9f };
        public SoundCue BossDeath = new SoundCue { Volume = 1f };

        [Header("Extended cues")]
        public NamedCue[] Cues = Array.Empty<NamedCue>();

        [Header("Music")]
        [Tooltip("Element 0 = music/1.mp3 (bank, alleys), 1 = 2.mp3 (dungeon, stairs), 2 = 3.mp3 (boss).")]
        public AudioClip[] Music = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float MusicVolume = 0.45f;

        /// <summary>Track by its file number (music/&lt;n&gt;.mp3).</summary>
        public AudioClip MusicForLevel(int trackNumber) =>
            Music != null && trackNumber >= 1 && trackNumber <= Music.Length ? Music[trackNumber - 1] : null;

        public SoundCue Get(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.StartLevel: return StartLevel;
                case Sfx.TakeLoot: return TakeLoot;
                case Sfx.Death: return Death;
                case Sfx.Step: return Step;
                case Sfx.Hit: return Hit;
                case Sfx.Text: return Text;
                case Sfx.BossHurt: return BossHurt;
                case Sfx.BossDeath: return BossDeath;
            }

            if (Cues == null) return null;
            foreach (var named in Cues)
                if (named != null && named.Id == sfx) return named.Cue;
            return null;
        }
    }
}
