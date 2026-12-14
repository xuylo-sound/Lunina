using System;
using System.Collections;
using Lunina.AI;
using Lunina.Audio;
using Lunina.Boss;
using Lunina.Combat;
using Lunina.Core;
using Lunina.Hazards;
using Lunina.Missions;
using Lunina.Player;
using Lunina.UI;
using Lunina.Vfx;
using UnityEngine.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Lunina.Tests
{
    /// <summary>
    /// End-to-end smoke test of the whole prototype in the generated scenes. Any exception or
    /// Debug.LogError during the run fails the test (Unity Test Framework default).
    /// Run: Window > General > Test Runner > PlayMode, or batch with -runTests -testPlatform PlayMode.
    /// </summary>
    public sealed class GameFlowTests
    {
        private int _chapter, _line;
        private float _music, _shake;

        [SetUp]
        public void SaveProgress()
        {
            _line = PlayerPrefs.GetInt(GameManager.LineKey, -1);
            _chapter = PlayerPrefs.GetInt("Lunina.Chapter", -1);
            _music = GameSettings.MusicVolume;
            _shake = GameSettings.ScreenShake;
        }

        [TearDown]
        public void RestoreProgress()
        {
            if (_line < 0) PlayerPrefs.DeleteKey(GameManager.LineKey);
            else PlayerPrefs.SetInt(GameManager.LineKey, _line);
            if (_chapter < 0) PlayerPrefs.DeleteKey("Lunina.Chapter");
            else PlayerPrefs.SetInt("Lunina.Chapter", _chapter);
            GameSettings.SetMusicVolume(_music);
            GameSettings.SetScreenShake(_shake);
            PlayerPrefs.Save();
        }

        [UnityTest, Timeout(35000)]
        public IEnumerator Checkpoint_SurvivesDamageButNotRestart()
        {
            var gm = GameManager.Instance;
            gm.ChangeState(GameStateId.Stairs);
            yield return WaitFor(() => gm.Current?.Id == GameStateId.Stairs && !gm.IsTransitioning, 15, "stairs ready");
            var coin = Array.Find(Object.FindObjectsOfType<Collectible>(), c => c.IsCheckpoint);
            Assert.NotNull(coin);
            var position = (Vector2)coin.transform.position;
            Teleport(position);
            yield return WaitFor(() => gm.StairCoins == 1, 2, "checkpoint collected by touch");
            var hero = PlayerLocator.Current;
            var health = hero.GetComponent<Health>();
            Assert.IsTrue(hero.GetComponent<PlayerHealthRelay>().HasCheckpoint);
            Teleport(new Vector2(3f, -41f));
            Assert.IsTrue(health.TakeDamage(health.Max, Vector2.zero));
            yield return WaitFor(() => !health.IsDead, 2, "checkpoint revival");
            Assert.Less(Vector2.Distance(hero.position, position), .25f);
            Assert.AreEqual(health.Max, health.Current);
            Assert.AreEqual(1, gm.StairCoins);
            Assert.IsFalse(coin.gameObject.activeSelf);
            gm.ForceReloadNextScene = true;
            gm.ChangeState(GameStateId.Stairs);
            yield return WaitFor(() => !gm.IsTransitioning && PlayerLocator.Current != hero, 12, "restart");
            Assert.AreEqual(0, gm.StairCoins);
            Assert.IsFalse(PlayerLocator.Current.GetComponent<PlayerHealthRelay>().HasCheckpoint);
            gm.ChangeState(GameStateId.MainMenu);
            yield return WaitFor(() => !gm.IsTransitioning, 10, "back to menu");
        }

        [UnityTest, Timeout(70000)]
        public IEnumerator PersonalLine_FourCoins_RestoresAfterVictory()
        {
            var gm = GameManager.Instance;
            gm.ChangeState(GameStateId.Stairs);
            yield return WaitFor(() => gm.Current?.Id == GameStateId.Stairs && !gm.IsTransitioning, 15, "stairs ready");
            var coins = Object.FindObjectsOfType<Collectible>();
            Assert.AreEqual(5, coins.Length);
            for (int i = 0; i < 4; i++) coins[i].Interact(null);
            gm.SaveLine();
            Assert.IsFalse(gm.PublicLine);
            gm.ChangeState(GameStateId.BossFight);
            yield return WaitFor(() => gm.Current?.Id == GameStateId.BossFight && !gm.IsTransitioning, 15, "boss ready");
            gm.ChangeState(GameStateId.Victory);
            yield return WaitFor(() => gm.Current?.Id == GameStateId.Ending, 30, "personal ending");
            Assert.AreEqual("ЛУ СВОБОДЕН", gm.Fader.Caption);
            yield return WaitFor(() => gm.Current?.Id == GameStateId.MainMenu && !gm.IsTransitioning, 20, "menu restored");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator FullFlow_Heist_Alleys_Dungeon_Stairs_Boss()
        {
            var gm = GameManager.Instance;
            Assert.NotNull(gm, "GameManager should bootstrap itself before any scene loads");

            var lib = gm.Audio.Library;
            Assert.NotNull(lib, "SoundLibrary loaded from Resources");
            Assert.AreEqual(1, lib.StartLevel.Clips.Length, "startlevel");
            Assert.AreEqual(1, lib.TakeLoot.Clips.Length, "takeloot");
            Assert.AreEqual(1, lib.Death.Clips.Length, "death1");
            Assert.AreEqual(1, lib.Step.Clips.Length, "step");
            Assert.AreEqual(3, lib.Hit.Clips.Length, "hit1-3");
            Assert.AreEqual(1, lib.Text.Clips.Length, "text");
            Assert.AreEqual(4, lib.BossHurt.Clips.Length, "minushpboss1-4");
            Assert.Greater(lib.BossHurt.MaxSeconds, 0f, "79 s minushpboss2 must be cut short");
            Assert.AreEqual(1, lib.BossDeath.Clips.Length, "killboss");

            foreach (Sfx sfx in Enum.GetValues(typeof(Sfx)))
            {
                var cue = lib.Get(sfx);
                Assert.NotNull(cue, $"cue {sfx}");
                Assert.Greater(cue.Clips.Length, 0, $"cue {sfx} has a clip from the SFX library");
            }

            Assert.NotNull(VfxService.Instance, "VFX service boots with the GameManager");
            Assert.NotNull(PostFxService.Instance, "post-processing boots with the GameManager");
            Assert.NotNull(gm.Settings, "settings menu");
            Assert.NotNull(gm.Pause, "pause menu");

            // ---------- Main menu + chapters ----------
            gm.ChangeState(GameStateId.MainMenu);
            yield return WaitFor(() => gm.Current?.Id == GameStateId.MainMenu && Active(SceneNames.MainMenu), 20, "main menu");
            var menu = Object.FindObjectOfType<MainMenuController>();
            Assert.NotNull(menu);
            Assert.AreEqual(3, Object.FindObjectOfType<RandomSoundEmitter>().Clips.Length, "Keeper mutters in the menu");
            Assert.IsTrue(System.Array.Exists(Object.FindObjectsOfType<SpriteRenderer>(), r => r.sprite != null && r.sprite.name == "Keeper"), "Keeper behind the hero");
            Assert.IsTrue(System.Array.Exists(Object.FindObjectsOfType<SpriteRenderer>(), r => r.sprite != null && r.sprite.name == "Hero"), "hero in the menu");

            menu.OpenChapters();
            Assert.IsTrue(menu.ChaptersOpen);
            for (int i = 1; i <= 5; i++)
                Assert.AreEqual(i <= Lunina.Core.States.MissionState.Unlocked,
                    GameObject.Find("Chapter " + i).GetComponent<UnityEngine.UI.Button>().interactable);
            menu.CloseChapters();
            Assert.IsFalse(menu.ChaptersOpen);

            // Settings from the menu: a change applies at once and survives in the model.
            menu.OpenSettings();
            Assert.IsTrue(gm.Settings.IsOpen, "settings open from the menu");
            GameSettings.SetMusicVolume(0.5f);
            Assert.AreEqual(0.5f, GameSettings.MusicVolume, 1e-4f);
            GameSettings.SetScreenShake(0f);
            gm.Settings.Close();
            Assert.IsFalse(gm.Settings.IsOpen);
            GameSettings.SetScreenShake(1f);
            Assert.AreEqual(1f, GameSettings.ScreenShake, 1e-4f);

            // ---------- Mission 1: bank heist ----------
            menu.Play();
            yield return WaitFor(() => GameObject.Find("Prologue") != null && gm.Dialogue.SequenceIndex >= 0, 8, "opening dialogue");
            Assert.IsTrue(Active(SceneNames.MainMenu), "AI must not spawn before the prologue finishes");
            yield return WaitFor(() => gm.Fader.LoadingVisible, 80, "loading indicator after the prologue");
            yield return WaitFor(() => gm.Current?.Id == GameStateId.BankHeist && Active(SceneNames.BankHeist) && PlayerLocator.Current != null, 20, "bank heist");
            yield return WaitFor(() => gm.Audio.CurrentMusic == lib.MusicForLevel(1), 5, "music 1 in the bank");
            Assert.IsNull(GameObject.Find("Prologue"));
            Assert.AreEqual("1", lib.MusicForLevel(1).name);
            yield return WaitFor(() => gm.Hud.CurrentTitle == "ОГРАБЛЕНИЕ", 5, "chapter title card");

            // Pause: time stops, input is blocked; resume restores it.
            yield return WaitFor(() => !gm.IsTransitioning && gm.Fader.Alpha < 0.5f, 10, "bank fully faded in");
            gm.Pause.Pause();
            Assert.IsTrue(PauseMenu.IsPaused);
            Assert.AreEqual(0f, Time.timeScale, "pause freezes time");
            Assert.AreEqual(Vector2.zero, Object.FindObjectOfType<InputReader>().Move, "no gameplay input while paused");
            var stealth = Object.FindObjectOfType<PlayerTopDownController>();
            Assert.IsFalse(stealth.TryLure(), "no lure during pause");
            gm.Pause.Resume();
            Assert.IsFalse(PauseMenu.IsPaused);
            Assert.AreEqual(1f, Time.timeScale, "resume restores time");

            var interactor = Object.FindObjectOfType<Interactor>();
            var exit = Object.FindObjectOfType<MissionExitTrigger>();
            var tracker = Object.FindObjectOfType<ObjectiveTracker>();
            var startPosition = PlayerLocator.Current.position;

            // Exit is locked until the quota is met.
            Teleport(exit.transform.position);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(GameStateId.BankHeist, gm.Current.Id, "exit must stay locked without the loot");
            Teleport(startPosition);
            yield return new WaitForSeconds(0.2f);

            Assert.IsTrue(stealth.TryLure(), "throw a lure down the starting corridor");
            Assert.IsFalse(stealth.TryLure(), "cannot throw again during cooldown");
            Assert.Greater(stealth.LureRemaining, 0f);
            Object.FindObjectOfType<Vault>().Interact(interactor);
            foreach (var loot in Object.FindObjectsOfType<Collectible>()) loot.Interact(interactor);
            Assert.IsTrue(tracker.IsComplete, "loose loot + vault gold should meet the quota");
            var objectiveText = GameObject.Find("Objective").GetComponent<Text>();
            var hintText = GameObject.Find("Decoy").GetComponent<Text>();
            Assert.LessOrEqual(objectiveText.preferredWidth, objectiveText.rectTransform.rect.width);
            Assert.Greater(objectiveText.rectTransform.offsetMin.y, hintText.rectTransform.offsetMax.y);

            Teleport(exit.transform.position);
            yield return WaitFor(() => gm.Current?.Id == GameStateId.BankToAlleys, 5, "out through the service door");

            yield return WaitFor(() => GameObject.Find("Cinema") != null && gm.Fader.Alpha < .5f, 20, "camera sequence");
            Assert.AreEqual(0f, Time.timeScale);
            Assert.GreaterOrEqual(gm.Dialogue.SequenceIndex, 0);

            // ---------- Intermediate level A: alleys ----------
            yield return WaitFor(() => gm.Current?.Id == GameStateId.Alleys && Active(SceneNames.Alleys) && PlayerLocator.Current != null, 40, "alleys");
            yield return WaitFor(() => Time.timeScale > 0.99f, 5, "gameplay to resume after the transition");
            yield return WaitFor(() => gm.Audio.CurrentMusic == lib.MusicForLevel(1), 5, "heist music continues in the alleys");
            Assert.IsNull(GameObject.Find("Cinema"));
            Assert.GreaterOrEqual(Lunina.Core.States.MissionState.Unlocked, 2);
            var searchlights = Object.FindObjectsOfType<Searchlight>();
            Assert.AreEqual(3, searchlights.Length, "three searchlights");
            Assert.AreEqual(2, Object.FindObjectsOfType<EnemyAI>().Length, "two guards");
            Assert.Greater(Object.FindObjectsOfType<Puddle>().Length, 10, "puddles");
            Assert.IsTrue(System.Array.Exists(Object.FindObjectsOfType<AmbienceLoop>(), a => a.Clip != null && a.Clip.name == "amb_rain"), "rain ambience");

            var van = Object.FindObjectOfType<MissionExitTrigger>();
            var bags = Object.FindObjectOfType<ObjectiveTracker>();
            var alleyInteractor = Object.FindObjectOfType<Interactor>();
            Teleport(van.transform.position);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(GameStateId.Alleys, gm.Current.Id, "van stays shut without the bags");
            foreach (var bag in Object.FindObjectsOfType<Collectible>()) bag.Interact(alleyInteractor);
            Assert.IsTrue(bags.IsComplete, "three bags meet the quota");

            // Stand in front of the north searchlight until it raises the alarm; the guards go looking.
            var north = System.Array.Find(searchlights, l => l.name == "Searchlight North");
            Teleport((Vector2)north.transform.position + Vector2.down * 3f);
            yield return WaitFor(() => north.AlarmRaised, 12, "searchlight raises the alarm");
            yield return null;
            Assert.IsTrue(System.Array.Exists(Object.FindObjectsOfType<EnemyAI>(), e => e.AlertLevel > 0.9f), "alarm alerts the guards");

            Teleport(van.transform.position);
            yield return WaitFor(() => gm.Current?.Id == GameStateId.HeistToDungeon, 5, "abrupt transition");
            Assert.AreEqual(1f, gm.Fader.Alpha, 1e-4f, "the van door must cut to black instantly, not fade");

            // ---------- Dungeon ----------
            yield return WaitFor(() => gm.Current?.Id == GameStateId.Dungeon && Active(SceneNames.Dungeon), 60, "dungeon");
            yield return WaitFor(() => Time.timeScale > 0.99f, 5, "gameplay to resume after the transition");
            Assert.NotNull(NavGrid2D.Active, "dungeon walls should provide a nav grid");
            yield return WaitFor(() => gm.Audio.CurrentMusic == lib.MusicForLevel(2), 5, "music 2 in the dungeon");

            var keeper = Object.FindObjectOfType<EnemyAI>();
            Assert.AreEqual(3, keeper.GetComponent<RandomSoundEmitter>().Clips.Length, "Keeper has the 3 HUNTER sounds");
            Assert.IsTrue(System.Array.Exists(Object.FindObjectsOfType<RandomSoundEmitter>(),
                e => e.Clips.Length == 1 && e.Clips[0].name.ToLowerInvariant() == "inhell"), "dungeon has the in-hell ambience");
            yield return new WaitForSeconds(0.5f);

            // A noise near the Keeper -> it investigates.
            EventBus.Publish(new NoiseEvent { Position = keeper.Position, Radius = 5f });
            EventBus.Publish(new NoiseEvent { Position = keeper.Position, Radius = 5f });
            yield return WaitFor(() => keeper.CurrentId == EnemyStateId.Search, 3, "Keeper Search");

            // Characters use the imported drawings from perosnalsource.
            Assert.AreEqual("Keeper", keeper.GetComponentInChildren<SpriteRenderer>().sprite.name);
            Assert.AreEqual("Hero", PlayerLocator.Current.GetComponentInChildren<SpriteRenderer>().sprite.name);

            // Player right next to it -> spotted (burns red) -> chase -> caught -> game over -> dungeon retried.
            var keeperVisual = keeper.GetComponentInChildren<SpriteRenderer>();
            var calmColor = keeperVisual.color;
            Teleport(keeper.Position + keeper.Facing * 0.6f);
            yield return WaitFor(() => keeper.CurrentId == EnemyStateId.Chase, 3, "Keeper spots the player");
            // The red pulses; take the strongest frame over one pulse cycle (~0.5 s).
            var maxRed = 0f;
            for (var t = 0f; t < 0.6f && keeper.CurrentId == EnemyStateId.Chase; t += Time.deltaTime)
            {
                maxRed = Mathf.Max(maxRed, keeperVisual.color.r - keeperVisual.color.g);
                yield return null;
            }
            Assert.Greater(maxRed, 0.5f, "spotted enemy should burn red");
            Assert.AreNotEqual(calmColor, keeperVisual.color);
            yield return WaitFor(() => gm.Current?.Id == GameStateId.GameOver, 6, "Keeper catches the player");
            yield return WaitFor(() => gm.Current?.Id == GameStateId.Dungeon && PlayerLocator.Current != null, 40, "dungeon retry");

            // Path query across the dungeon must succeed (Keeper routes around walls).
            var path = new System.Collections.Generic.List<Vector2>();
            Assert.IsTrue(NavGrid2D.Active.FindPath(new Vector2(2.5f, -9.5f), new Vector2(30.5f, -1.5f), path), "path from player start to top-right");
            Assert.Greater(path.Count, 10);

            EventBus.Publish(new MissionCompletedEvent { Mission = MissionId.Dungeon });

            // ---------- Intermediate level B: the whispering staircase ----------
            yield return WaitFor(() => gm.Current?.Id == GameStateId.Stairs && Active(SceneNames.Stairs) && PlayerLocator.Current != null, 60, "stairs");
            yield return WaitFor(() => Time.timeScale > 0.99f, 5, "gameplay to resume after the transition");
            yield return WaitFor(() => gm.Audio.CurrentMusic == lib.MusicForLevel(2), 5, "music 2 on the stairs");
            Assert.IsNotNull(PlayerLocator.Current.GetComponent<PlatformerController2D>(), "the climb is a platformer");
            Assert.AreEqual(2, Object.FindObjectsOfType<MovingPlatform>().Length, "two moving ledges");
            Assert.IsTrue(System.Array.Exists(Object.FindObjectsOfType<AmbienceLoop>(), a => a.Clip != null && a.Clip.name == "amb_wind"), "wind ambience");

            var coins = Object.FindObjectsOfType<Collectible>();
            Assert.AreEqual(5, coins.Length, "five coins of the rate");
            var stairsTracker = Object.FindObjectOfType<ObjectiveTracker>();
            var topDoor = Object.FindObjectOfType<MissionExitTrigger>();
            var beacon = topDoor.GetComponent<ExitBeacon>();
            Assert.IsFalse(beacon.IsOpen, "door shut before the coins");

            // Spikes hurt and bounce the player up.
            var playerHealth = PlayerLocator.Current.GetComponent<Health>();
            var spikes = Object.FindObjectsOfType<Spikes>();
            Assert.Greater(spikes.Length, 2, "spikes on the steps");
            Teleport(spikes[0].transform.position);
            yield return WaitFor(() => playerHealth.Current < playerHealth.Max, 2, "spikes deal damage");
            yield return WaitFor(() => PlayerLocator.Current.GetComponent<Rigidbody2D>().velocity.y > 1f || playerHealth.Current < playerHealth.Max, 1, "bounce");
            playerHealth.Configure(Team.Player, 100000, 0.1f); // god mode from here on

            // Loose bricks keep falling.
            var bricks = Object.FindObjectsOfType<BrickDropper>();
            Assert.AreEqual(3, bricks.Length, "three loose bricks");
            yield return WaitFor(() => System.Array.Exists(bricks, b => b.Drops > 0), 8, "a brick drops");

            for (var i = 0; i < 4; i++) coins[i].Interact(null);
            Assert.IsTrue(stairsTracker.IsComplete, "four coins open the door");
            Assert.AreEqual(4, gm.StairCoins);
            gm.SaveLine();
            Assert.IsFalse(gm.PublicLine);
            coins[4].Interact(null);
            Assert.AreEqual(5, gm.StairCoins);
            Assert.AreEqual(3, gm.GetNarrative("seq_freedom").Count);
            Assert.AreEqual(3, gm.GetNarrative("seq_victory").Count);
            yield return null;
            Assert.IsTrue(beacon.IsOpen, "door lights up once open");
            Teleport(topDoor.transform.position);
            yield return WaitFor(() => gm.Current?.Id == GameStateId.StairsToMountain, 5, "up through the door");

            // ---------- Mission 2: boss ----------
            yield return WaitFor(() => gm.Current?.Id == GameStateId.BossFight && Active(SceneNames.MountOlympus), 60, "boss fight");
            PlayerLocator.Current.GetComponent<Health>().Configure(Team.Player, 100000, 0.1f); // god mode for the test

            yield return WaitFor(() => gm.Audio.CurrentMusic == lib.MusicForLevel(3), 5, "music 3 on the mountain");
            var boss = Object.FindObjectOfType<BossController>();
            var bossHealth = boss.GetComponent<Health>();
            Assert.AreEqual(48, bossHealth.Max, "boss HP was lowered to 48");
            Assert.IsTrue(System.Array.Exists(boss.GetComponentsInChildren<SpriteRenderer>(), r => r.sprite != null && r.sprite.name == "Boss"),
                "boss uses the BOSS drawing");
            var bossVoice = boss.GetComponent<RandomSoundEmitter>();
            Assert.AreEqual(2, bossVoice.Clips.Length, "BOSSrandom phrases");
            Assert.IsFalse(bossVoice.enabled, "boss stays quiet during the intro");
            var fist = GameObject.Find("Fist");
            Assert.NotNull(fist, "punch uses the hit drawing");
            yield return WaitFor(() => boss.State == BossState.Attacking, 15, "first boss attack");
            Assert.AreEqual("Гнев стопы", boss.CurrentPhase.Name);

            yield return DamageBossTo(boss, bossHealth, 0.6f);
            yield return WaitFor(() => boss.CurrentPhase.Name == "Пылающее око", 20, "phase 2");

            yield return DamageBossTo(boss, bossHealth, 0.3f);
            yield return WaitFor(() => boss.CurrentPhase.Name == "Лавина", 20, "phase 3");

            // Let phase 3 run so stomp, beam and swipe all get exercised.
            yield return new WaitForSeconds(15f);
            Assert.AreNotEqual(BossState.Dead, boss.State);

            Assert.IsTrue(bossVoice.enabled, "boss phrases play during the fight");
            yield return DamageBossTo(boss, bossHealth, 0f);
            Assert.AreEqual(BossState.Dead, boss.State);
            Assert.IsFalse(bossVoice.enabled, "boss falls silent when he dies");
            yield return WaitFor(() => gm.Current?.Id == GameStateId.Victory, 15, "victory");

            // ---------- Ending card, then back to the menu ----------
            yield return WaitFor(() => gm.Current?.Id == GameStateId.Ending, 60, "ending");
            Assert.IsTrue(gm.PublicLine);
            Assert.AreEqual("ВСЕ НА СВЯЗИ", gm.Fader.Caption);
            yield return WaitFor(() => gm.Current?.Id == GameStateId.MainMenu && Active(SceneNames.MainMenu), 30, "back to the menu");
            Assert.AreEqual(string.Empty, gm.Fader.Caption);
        }

        private static IEnumerator DamageBossTo(BossController boss, Health health, float fraction)
        {
            var start = Time.realtimeSinceStartup;
            while (health.Normalized > fraction && !health.IsDead)
            {
                if (Time.realtimeSinceStartup - start > 30f) Assert.Fail($"Could not damage boss below {fraction}");
                boss.ApplyDamage(2, Vector2.zero);
                yield return new WaitForSeconds(0.2f);
            }
        }

        private static void Teleport(Vector2 position)
        {
            var body = PlayerLocator.Current.GetComponent<Rigidbody2D>();
            body.position = position;
            body.transform.position = position;
        }

        private static bool Active(string scene) => SceneManager.GetActiveScene().name == scene;

        private static IEnumerator WaitFor(Func<bool> condition, float timeoutSeconds, string what)
        {
            var start = Time.realtimeSinceStartup;
            while (!condition())
            {
                if (Time.realtimeSinceStartup - start > timeoutSeconds) Assert.Fail($"Timed out waiting for: {what}");
                yield return null;
            }
        }
    }
}
