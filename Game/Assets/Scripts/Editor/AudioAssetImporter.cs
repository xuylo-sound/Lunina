using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Lunina.Audio;
using UnityEditor;
using UnityEngine;

namespace Lunina.EditorTools
{
    /// <summary>
    /// Copies sound files from the workspace's source/audio/{sfx,voice} into Assets/Audio/{SFX,Voice},
    /// sets import options (short clips decompressed, long ones compressed in memory) and fills
    /// Assets/Resources/Audio/SoundLibrary.asset with the global cues. File names are matched
    /// case-insensitively, so StartLevel.mp3 / startlevel.wav both work. Ambience loops (amb_*) are imported
    /// with looping-friendly settings and referenced by the scene builder directly.
    /// </summary>
    public static class AudioAssetImporter
    {
        private const string LibraryPath = "Assets/Resources/Audio/SoundLibrary.asset";
        private static readonly string[] Extensions = { ".mp3", ".wav", ".ogg" };

        private static readonly (string Source, string Target)[] Folders =
        {
            ("sfx", "Assets/Audio/SFX"),
            ("voice", "Assets/Audio/Voice"),
            ("music", "Assets/Audio/Music"),
        };

        public static string SourceFolder =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "source", "audio"));

        [MenuItem("Lunina/Import Audio")]
        public static void ImportAll()
        {
            foreach (var (sourceName, target) in Folders)
            {
                var from = Path.Combine(SourceFolder, sourceName);
                if (!Directory.Exists(from)) continue;
                Directory.CreateDirectory(target);

                foreach (var file in Directory.GetFiles(from))
                {
                    if (!Extensions.Contains(Path.GetExtension(file).ToLowerInvariant())) continue;
                    var dest = $"{target}/{Path.GetFileName(file)}";
                    File.Copy(file, dest, overwrite: true);
                    AssetDatabase.ImportAsset(dest, ImportAssetOptions.ForceSynchronousImport);
                    ConfigureImport(dest);
                }
            }

            BuildLibrary();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Clips whose file name (without extension) matches, case-insensitively, in order.</summary>
        public static AudioClip[] Find(params string[] names) =>
            names.Select(Find1).Where(c => c != null).ToArray();

        private static AudioClip Find1(string name)
        {
            foreach (var (_, folder) in Folders)
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.Equals(Path.GetFileNameWithoutExtension(path), name, StringComparison.OrdinalIgnoreCase))
                        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                }
            }
            return null;
        }

        private static void ConfigureImport(string path)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            if (clip == null || importer == null) return;

            var settings = importer.defaultSampleSettings;
            settings.loadType = path.Contains("/Music/") ? AudioClipLoadType.Streaming
                : clip.length > 5f ? AudioClipLoadType.CompressedInMemory
                : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.7f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }

        private static void BuildLibrary()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LibraryPath));
            var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<SoundLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            var report = new List<string>();
            void Assign(SoundCue cue, string label, params string[] names)
            {
                cue.Clips = Find(names);
                report.Add($"{label}: {cue.Clips.Length}/{names.Length}");
                if (cue.Clips.Length < names.Length)
                    Debug.LogWarning($"[AudioAssetImporter] {label}: missing some of {string.Join(", ", names)}");
            }

            Assign(library.StartLevel, "StartLevel", "startlevel");
            Assign(library.TakeLoot, "TakeLoot", "takeloot");
            Assign(library.Death, "Death", "death1");
            Assign(library.Step, "Step", "step");
            Assign(library.Hit, "Hit", "hit1", "hit2", "hit3");
            Assign(library.Text, "Text", "text");
            Assign(library.BossHurt, "BossHurt", "minushpboss1", "minushpboss2", "minushpboss3", "minushpboss4");
            Assign(library.BossDeath, "BossDeath", "killboss");

            // Extended cues from the personal SFX library (source/audio/SOUND_SOURCES.md): id, file, volume, jitter, group.
            var ui = AudioCategory.Ui;
            var sfx = AudioCategory.Sfx;
            var extended = new (Sfx Id, string File, float Volume, float Jitter, AudioCategory Group)[]
            {
                (Sfx.UiHover, "ui_hover", 0.5f, 0.06f, ui), (Sfx.UiClick, "ui_click", 0.7f, 0.04f, ui),
                (Sfx.UiBack, "ui_back", 0.7f, 0.04f, ui), (Sfx.UiSlider, "ui_slider", 0.45f, 0.1f, ui),
                (Sfx.UiOpen, "ui_open", 0.7f, 0f, ui), (Sfx.UiClose, "ui_close", 0.7f, 0f, ui),
                (Sfx.UiStart, "ui_start", 0.85f, 0f, ui),
                (Sfx.Whoosh, "whoosh_transition", 0.6f, 0.05f, sfx), (Sfx.CutToBlack, "cut_to_black", 0.9f, 0f, sfx),
                (Sfx.LevelTitle, "level_title", 0.75f, 0f, sfx), (Sfx.WhooshFast, "whoosh_fast", 0.6f, 0.08f, sfx),
                (Sfx.GameOver, "gameover_sting", 0.8f, 0f, sfx), (Sfx.Victory, "victory_bells", 0.8f, 0f, sfx),
                (Sfx.EndingPop, "ending_pop", 0.8f, 0f, sfx), (Sfx.LoadingTick, "loading_tick", 0.4f, 0f, ui),
                (Sfx.Coin, "coin", 0.6f, 0.08f, sfx), (Sfx.KeyPickup, "key_pickup", 0.7f, 0f, sfx),
                (Sfx.ObjectiveComplete, "objective_complete", 0.75f, 0f, sfx), (Sfx.Locked, "locked", 0.7f, 0.05f, sfx),
                (Sfx.Checkpoint, "checkpoint", 0.6f, 0f, sfx), (Sfx.Popup, "popup", 0.5f, 0.12f, sfx),
                (Sfx.VaultTick, "vault_tick", 0.5f, 0.15f, sfx), (Sfx.VaultOpen, "vault_open", 0.8f, 0f, sfx),
                (Sfx.Spotted, "spotted", 0.75f, 0f, sfx), (Sfx.SearchStart, "SearchAccept", 0.6f, 0.05f, sfx),
                (Sfx.SearchlightAlarm, "searchlight_alarm", 0.75f, 0f, sfx), (Sfx.SearchlightHum, "searchlight_hum", 0.25f, 0.1f, sfx),
                (Sfx.Splash, "splash", 0.35f, 0.15f, sfx), (Sfx.VanDoor, "van_door", 0.85f, 0f, sfx),
                (Sfx.Jump, "jump", 0.35f, 0.1f, sfx), (Sfx.Land, "land", 0.45f, 0.12f, sfx),
                (Sfx.PlayerHurt, "player_hurt", 0.8f, 0.08f, sfx), (Sfx.BrickRumble, "brick_rumble", 0.45f, 0.1f, sfx),
                (Sfx.BrickCrash, "brick_crash", 0.7f, 0.12f, sfx), (Sfx.PlatformMove, "platform_move", 0.3f, 0.1f, sfx),
                (Sfx.BossStomp, "boss_stomp", 0.9f, 0.05f, sfx), (Sfx.BossBeamCharge, "boss_beam_charge", 0.7f, 0f, sfx),
                (Sfx.BossBeamFire, "boss_beam_fire", 0.75f, 0.05f, sfx), (Sfx.BossSwipe, "boss_swipe", 0.8f, 0.05f, sfx),
                (Sfx.BossPhase, "boss_phase", 0.85f, 0f, sfx), (Sfx.BossShockwave, "boss_shockwave", 0.6f, 0.1f, sfx),
            };
            library.Cues = extended.Select(e =>
            {
                var clips = Find(e.File);
                if (clips.Length == 0) Debug.LogWarning($"[AudioAssetImporter] {e.Id}: missing {e.File}");
                return new NamedCue
                {
                    Id = e.Id,
                    Cue = new SoundCue { Clips = clips, Volume = e.Volume, PitchJitter = e.Jitter, Category = e.Group },
                };
            }).ToArray();
            report.Add($"Extended: {library.Cues.Count(c => c.Cue.Clips.Length > 0)}/{extended.Length}");

            library.Intro = Find1("INTRO");
            library.Outro = Find1("OUTRO");
            library.Music = new[] { Find1("1"), Find1("2"), Find1("3"), Find1("4"), Find1("m m") };
            report.Add($"Music: {library.Music.Count(c => c != null)}/5");

            EditorUtility.SetDirty(library);
            Debug.Log($"[AudioAssetImporter] SoundLibrary -> {string.Join(", ", report)}");
        }
    }
}
