using System;
using System.Collections;
using System.Linq;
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
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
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
        [UnityTest, Timeout(70000)]
        public IEnumerator KeeperVoiceSpacing()
        {
            var gm = GameManager.Instance;
            gm.ChangeState(GameStateId.Dungeon);
            yield return WaitFor(() => gm.Current?.Id == GameStateId.Dungeon && !gm.IsTransitioning, 15, "dungeon");
            var keeper = Object.FindObjectOfType<EnemyAI>();
            keeper.enabled = false;
            var voice = keeper.GetComponent<RandomSoundEmitter>();
            Assert.AreEqual(3, voice.Clips.Distinct().Count());
            Assert.IsFalse(keeper.GetComponent<AudioSource>().loop);
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual("HUNTERrandomSounds" + (i + 1), voice.Clips[i].name);
                Assert.AreEqual(1.56f, voice.Clips[i].length, .1f);
            }
            var plays = new System.Collections.Generic.List<(AudioClip clip, float time)>();
            void Record() => plays.Add((voice.LastPlayed, Time.time));
            voice.Played += Record;
            try
            {
                yield return WaitFor(() => plays.Count >= 4, 45, "keeper continues after three phrases");
                for (int i = 1; i < plays.Count; i++)
                {
                    var previous = plays[i - 1];
                    Assert.AreNotEqual(previous.clip, plays[i].clip);
                    float silence = plays[i].time - previous.time - previous.clip.length;
                    Assert.That(silence, Is.InRange(5.99f, 9.35f));
                }
            }
            finally { voice.Played -= Record; }
            gm.ChangeState(GameStateId.MainMenu);
            yield return WaitFor(() => gm.Current?.Id == GameStateId.MainMenu && !gm.IsTransitioning, 10, "menu");
        }

        private static bool HasAmbience(AudioService audio)
        {
            return audio.GetComponents<AudioSource>().Count(s => s.loop && s.isPlaying && s.clip != null) == 1;
        }

        [UnityTest]
        public IEnumerator MissionAmbienceLoops()
        {
            var host = new GameObject("Mission audio test");
            try
            {
                var audio = host.AddComponent<AudioService>();
                foreach (int id in new[] { 1, 2, 3, 4 })
                    Assert.AreEqual(id.ToString(), audio.Library.MusicForLevel(id).name);
                Assert.AreEqual("m m", audio.Library.MusicForLevel(5).name);
                int[] expected = { 3, 1, 2, 4, 5, 3, 2, 4, 3, 4 };
                for (int chapter = 1; chapter <= 10; chapter++)
                {
                    audio.PlayMissionAudio(chapter);
                    yield return WaitFor(() => HasAmbience(audio), 5, "one looping ambience track");
                    var clip = audio.Library.MusicForLevel(expected[chapter - 1]);
                    Assert.IsTrue(host.GetComponents<AudioSource>().Any(s => s.clip == clip && s.isPlaying));
                    audio.PlayMissionAudio(chapter);
                    Assert.IsTrue(HasAmbience(audio));
                    Assert.IsTrue(host.GetComponents<AudioSource>().Any(s => s.clip == clip));
                    audio.StopMusic(chapter % 2 == 0 ? 0f : 0.1f);
                    yield return WaitFor(() => host.GetComponents<AudioSource>().All(s => s.clip == null), 3, "stop loops");
                }
            }
            finally { Object.Destroy(host); }
        }

        private int _chapter, _line, _completed, _menuTheme;
        private float _music, _shake;

        [SetUp]
        public void SaveProgress()
        {
            _completed = PlayerPrefs.GetInt(GameManager.CompletedKey, -1);
            _menuTheme = PlayerPrefs.GetInt(GameManager.MenuThemeKey, -1);
            _line = PlayerPrefs.GetInt(GameManager.LineKey, -1);
            _chapter = PlayerPrefs.GetInt("Lunina.Chapter", -1);
            _music = GameSettings.MusicVolume;
            _shake = GameSettings.ScreenShake;
        }

        [TearDown]
        public void RestoreProgress()
        {
            if (_completed < 0) PlayerPrefs.DeleteKey(GameManager.CompletedKey);
            else PlayerPrefs.SetInt(GameManager.CompletedKey, _completed);
            if (_menuTheme < 0) PlayerPrefs.DeleteKey(GameManager.MenuThemeKey);
            else PlayerPrefs.SetInt(GameManager.MenuThemeKey, _menuTheme);
            if (_line < 0) PlayerPrefs.DeleteKey(GameManager.LineKey);
            else PlayerPrefs.SetInt(GameManager.LineKey, _line);
            if (_chapter < 0) PlayerPrefs.DeleteKey("Lunina.Chapter");
            else PlayerPrefs.SetInt("Lunina.Chapter", _chapter);
            GameSettings.SetMusicVolume(_music);
            GameSettings.SetScreenShake(_shake);
            PlayerPrefs.Save();
        }

        [Test]
        public void LureStopsBeforeThinWallsAndCorners()
        {
            var origin = new Vector2(500, 500);
            var wall = new GameObject("Test wall") { layer = 8 };
            try
            {
                wall.AddComponent<BoxCollider2D>().size = new Vector2(.05f, 2f);
                wall.transform.position = origin + Vector2.right * 2;
                Physics2D.SyncTransforms();
                Assert.AreEqual(3f, PlayerTopDownController.LureDistance(origin, Vector2.left));
                Assert.That(PlayerTopDownController.LureDistance(origin, Vector2.right), Is.InRange(1.7f, 1.9f));
                Assert.Less(PlayerTopDownController.LureDistance(origin, new Vector2(2, 1.05f)), 2.3f);
                Assert.Less(PlayerTopDownController.LureDistance(origin + Vector2.right * 1.6f, Vector2.right), .8f);
            }
            finally { Object.DestroyImmediate(wall); }
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator Dungeon_WallsBlockSight()
        {
            var stamina=new SprintStamina();
            Assert.AreEqual(4.2f,SprintStamina.Speed);
            for(int i=0;i<4;i++) Assert.IsTrue(stamina.Tick(true,1));
            Assert.IsTrue(stamina.Exhausted);
            Assert.IsFalse(stamina.Tick(true,.8f));
            Assert.IsFalse(stamina.Tick(true,1.5f));
            Assert.IsTrue(stamina.Exhausted);
            stamina.Tick(false,3.5f);
            Assert.AreEqual(1,stamina.Fraction,.001f);
            Assert.IsTrue(stamina.Tick(true,.1f));
            var gm=GameManager.Instance;
            gm.ChangeState(GameStateId.Dungeon);
            yield return WaitFor(()=>gm.Current?.Id==GameStateId.Dungeon && !gm.IsTransitioning,12,"dungeon");
            var sight=Object.FindObjectOfType<DungeonSight>();
            Assert.NotNull(GameObject.Find("Stamina"));
            if(System.Environment.GetCommandLineArgs().Contains("-captureDungeon"))
            {
                yield return new WaitForSeconds(3);
                // Batch mode has no Game view backbuffer. Render the world camera explicitly.
                var cam=Camera.main;
                var previous=cam.targetTexture;
                var active=RenderTexture.active;
                var rt=RenderTexture.GetTemporary(1280,720,24);
                var shot=new Texture2D(1280,720,TextureFormat.RGB24,false);
                try
                {
                    cam.targetTexture=rt;
                    cam.Render();
                    RenderTexture.active=rt;
                    shot.ReadPixels(new Rect(0,0,1280,720),0,0);
                    shot.Apply();
                    System.IO.File.WriteAllBytes("Logs/DungeonRadius.png",shot.EncodeToPNG());
                }
                finally
                {
                    cam.targetTexture=previous;
                    RenderTexture.active=active;
                    RenderTexture.ReleaseTemporary(rt);
                    Object.Destroy(shot);
                }
            }
            Assert.NotNull(sight);
            var mesh=sight.GetComponent<MeshFilter>().sharedMesh;
            var guard=Object.FindObjectOfType<EnemyAI>();
            var body=guard.GetComponent<Rigidbody2D>();
            var visual=guard.GetComponentInChildren<SpriteRenderer>();
            var cone=guard.GetComponentInChildren<VisionConeRenderer>().GetComponent<MeshRenderer>();
            bool Covered(Vector2 point)
            {
                var v=mesh.vertices;
                var t=mesh.triangles;
                float Edge(Vector2 a,Vector2 b)=>(b.x-a.x)*(point.y-a.y)-(b.y-a.y)*(point.x-a.x);
                for(int i=0;i<t.Length;i+=3)
                {
                    Vector2 a=v[t[i]], b=v[t[i+1]], c=v[t[i+2]];
                    if(Edge(a,b)<=0 && Edge(b,c)<=0 && Edge(c,a)<=0) return true;
                }
                return false;
            }
            Time.timeScale=0;
            try
            {
                Teleport(new Vector2(2.5f,-9.5f));
                Vector2 target=new Vector2(7.5f,-9.5f);
                body.position=target;
                guard.transform.position=target;
                yield return null;
                yield return null;
                Assert.IsFalse(Covered(new Vector2(4.5f,-9.5f)),"open floor");
                for(int j=0;j<10;j++)
                    Assert.IsTrue(Covered(new Vector2(5.5f,-9.95f+j*.1f)),"continuous wall shadow");
                Assert.IsTrue(Covered(target),"corridor behind masonry");
                Assert.IsTrue(Covered(new Vector2(2.5f,-4.8f)),"open corridor beyond radius");
                Assert.IsFalse(Covered(new Vector2(2.5f,-7.5f)),"nearby floor");
                Assert.AreEqual(new Color32(0,0,0,255),mesh.colors32[4]);
                Assert.IsTrue(visual.forceRenderingOff && cone.forceRenderingOff);
                Teleport(new Vector2(7.5f,-7.5f));
                yield return null;
                yield return null;
                Assert.IsFalse(Covered(target));
                Assert.IsFalse(visual.forceRenderingOff || cone.forceRenderingOff);
            }
            finally { Time.timeScale=1; }
            gm.ChangeState(GameStateId.MainMenu);
            yield return WaitFor(()=>gm.Current.Id==GameStateId.MainMenu && !gm.IsTransitioning,12,"menu");
            Assert.IsTrue(sight==null);
        }

        [UnityTest, Timeout(55000)]
        public IEnumerator Stairs_AnyDamageRestartsAtBottom()
        {
            var gm=GameManager.Instance;
            gm.ChangeState(GameStateId.Stairs);
            yield return WaitFor(()=>gm.Current?.Id==GameStateId.Stairs && !gm.IsTransitioning,15,"stairs ready");
            Assert.AreEqual(15,Object.FindObjectsOfType<BrickDropper>().Length);
            Assert.AreEqual(5,Object.FindObjectsOfType<MovingPlatform>().Length);
            var start=PlayerLocator.Current.position;
            Assert.Less(start.y,-100f);
            foreach(bool brick in new[]{false,true})
            {
                var hero=PlayerLocator.Current;
                Assert.AreEqual(1,hero.GetComponent<Health>().Max);
                var coins=Object.FindObjectsOfType<Collectible>();
                Assert.AreEqual(5,coins.Length);
                Teleport(coins.OrderBy(c=>Mathf.Abs(c.transform.position.y+52.5f)).First().transform.position);
                yield return WaitFor(()=>gm.StairCoins==1,2,"collect by pigeon");
                if(brick) Teleport(new Vector2(11.5f,-98.5f));
                else Teleport(Object.FindObjectsOfType<Spikes>().OrderBy(t=>t.transform.position.y).First().transform.position);
                yield return WaitFor(()=>PlayerLocator.Current!=null && PlayerLocator.Current!=hero && !gm.IsTransitioning,12,"restart after "+(brick?"brick":"spike"));
                Assert.AreEqual(GameStateId.Stairs,gm.Current.Id);
                Assert.Less(Vector2.Distance(start,PlayerLocator.Current.position),.3f);
                Assert.AreEqual(0,gm.StairCoins);
                Assert.AreEqual(5,Object.FindObjectsOfType<Collectible>().Length);
            }
            // Menu buttons read progress once, when built. Restore before loading them.
            RestoreProgress();
            gm.ChangeState(GameStateId.MainMenu);
            yield return WaitFor(() => !gm.IsTransitioning, 10, "back to menu");
        }

        [UnityTest]
        public IEnumerator ColossusMusicAndEffects()
        {
            var gm = GameManager.Instance;
            gm.ChangeState(GameStateId.BossFight);
            yield return WaitFor(() => gm.Current?.Id == GameStateId.BossFight && !gm.IsTransitioning, 15, "Olympus");
            var boss = Object.FindObjectOfType<BossController>();
            yield return WaitFor(() => boss.Voice.enabled, 12, "Colossus voice");
            Assert.AreEqual(2, boss.Voice.Clips.Length);
            Assert.IsFalse(gm.Audio.ThemeOnly);
            var music = gm.Audio.Library.MusicForLevel(5);
            Assert.AreEqual("m m", music.name);
            Assert.AreEqual(147.69f, music.length, 0.1f);
            var sources = gm.Audio.GetComponents<AudioSource>();
            Assert.IsTrue(sources.Any(s => s.loop && s.isPlaying && s.clip == music));
            Assert.IsFalse(sources.Any(s => s.isPlaying && s.clip == gm.Audio.Library.MusicForLevel(1)));
            gm.Audio.Play(Sfx.BossHurt);
            yield return null;
            Assert.IsTrue(sources.Any(s => !s.loop && s.isPlaying && gm.Audio.Library.BossHurt.Clips.Contains(s.clip)));
            // Keep the arena safe while the independent voice emitter plays both clips.
            boss.StopAllCoroutines();
            var voice = boss.Voice;
            Assert.AreEqual(2.333f, voice.Clips[0].length, .03f);
            Assert.AreEqual(.921f, voice.Clips[1].length, .03f);
            yield return WaitFor(() => voice.LastPlayed != null, 14, "first Colossus phrase");
            var first = voice.LastPlayed;
            float end = Time.time + first.length;
            yield return WaitFor(() => voice.LastPlayed != first, 16, "other Colossus phrase");
            Assert.That(Time.time - end, Is.InRange(7.95f, 12.35f));
            Assert.IsTrue(sources.Any(s => s.clip == music && s.isPlaying));
            gm.ChangeState(GameStateId.MainMenu);
            yield return WaitFor(() => gm.Current?.Id == GameStateId.MainMenu && !gm.IsTransitioning, 15, "menu");
            Assert.IsFalse(sources.Any(s => s.clip == music));
        }

        [UnityTest, Timeout(100000)]
        public IEnumerator StairsFiveAndColossusCinema()
        {
            var gm = GameManager.Instance;
            gm.ChangeState(GameStateId.Stairs);
            yield return WaitFor(() => gm.Current?.Id == GameStateId.Stairs && !gm.IsTransitioning, 15, "stairs ready");
            var coins = Object.FindObjectsOfType<Collectible>();
            Assert.AreEqual(5, coins.Length);
            for (int i = 0; i < 4; i++) coins[i].Interact(null);
            var tracker=Object.FindObjectOfType<ObjectiveTracker>();
            Assert.IsFalse(tracker.IsComplete);
            coins[4].Interact(null);
            Assert.IsTrue(tracker.IsComplete && gm.Dialogue.IsBusy);
            Assert.NotNull(Resources.Load<AudioClip>("Audio/CellVoice"));
            gm.SaveLine();
            Assert.IsTrue(gm.PublicLine);
            gm.ChangeState(GameStateId.StairsToMountain);
            yield return WaitFor(()=>GameObject.Find("Eye charge")!=null,35,"weapon shot");
            yield return WaitFor(() => gm.Current?.Id == GameStateId.BossFight && !gm.IsTransitioning, 15, "boss ready");
            Assert.NotNull(GameObject.Find("Ledge C").GetComponent<PlatformEffector2D>());
            Assert.IsTrue(GameObject.Find("Lu heart 2").GetComponent<Image>().enabled);
            gm.ChangeState(GameStateId.Victory);
            yield return WaitFor(()=>GameObject.Find("Phone handoff")!=null,10,"handoff");
            Assert.NotNull(GameObject.Find("TELEPHONE").GetComponent<Image>().sprite);
            yield return WaitFor(() => GameObject.Find("FatherMessage") != null, 15, "phone");
            Assert.IsTrue(GameObject.Find("FatherMessage").GetComponentsInChildren<Text>()
                .Any(t => t.text == "Лу, поставь чайник. Я скоро… пзд, мне кажется я попал в ад"));
            yield return WaitFor(()=>GameObject.Find("Unknown weapon")!=null,20,"vault");
            Assert.AreEqual(Color.black,GameObject.Find("Unknown weapon").GetComponent<Image>().color);
            yield return WaitFor(() => GameObject.Find("LuRunning") != null, 30, "return to bank");
            var runner=GameObject.Find("LuRunning").GetComponent<Image>();
            Assert.NotNull(runner.sprite);
            Assert.AreSame(Resources.Load<Sprite>("FinalArt/HEROperson"),runner.sprite);
            float startX=runner.rectTransform.anchorMin.x;
            yield return WaitFor(()=>runner.rectTransform.anchorMin.x>startX+.05f,2,"Lu runs towards the bank");
            yield return WaitFor(() => gm.Current?.Id == GameStateId.Courtyards && !gm.IsTransitioning, 45, "chapter 6");
            gm.ChangeState(GameStateId.MainMenu);
            yield return WaitFor(() => gm.Current?.Id == GameStateId.MainMenu && !gm.IsTransitioning, 20, "menu restored");
        }

        private static IEnumerator WalkYard(bool hide, bool lure)
        {
            var gm = GameManager.Instance;
            var yard = Object.FindObjectOfType<CourtyardWatch>();
            var pad = InputSystem.AddDevice<Gamepad>();
            void Press(Key key = Key.None)
            {
                var state = new GamepadState();
                if (key == Key.D) state.leftStick = Vector2.right;
                if (key == Key.W) state.leftStick = Vector2.up;
                if (key == Key.E) state = state.WithButton(GamepadButton.North);
                if (key == Key.Q) state = state.WithButton(GamepadButton.RightShoulder);
                InputSystem.QueueStateEvent(pad, state);
            }
            try
            {
                yield return null;
                Press(Key.D);
                yield return new WaitForSeconds(.5f);
                if (!hide)
                {
                    Press(Key.Q);
                    yield return new WaitForSeconds(.4f);
                    Assert.Greater(yard.Hero.LureRemaining, 0);
                    Press(Key.D);
                }
                yield return WaitFor(() => yard.Hero.transform.position.x > 7.5f, 5, "bin");
                if (hide)
                {
                    Press(Key.E);
                    yield return WaitFor(() => yard.Hero.Hidden, 2, "inside");
                    Press();
                    yield return WaitFor(() => yard.Clear, 13, "patrol passed");
                    Press(Key.E);
                    yield return WaitFor(() => !yard.Hero.Hidden, 2, "outside");
                    Press(Key.D);
                    yield return WaitFor(() => yard.Hero.transform.position.x > 23.25f, 7, "alcove");
                }
                if (!hide || !lure)
                {
                    yield return WaitFor(() => gm.Current.Id == GameStateId.GameOver, 5, "caught");
                    Press();
                    yield break;
                }
                Press(Key.W);
                yield return WaitFor(() => yard.Hero.Facing.y > .95f, 2, "aim");
                Press(Key.Q);
                yield return WaitFor(() => yard.Distracted, 2, "coin landed");
                Press();
                yield return WaitFor(() => yard.Sentry.position.y > -3.9f, 4, "guard away");
                Press(Key.D);
                yield return WaitFor(() => gm.Current.Id == GameStateId.ServiceStreet, 19, "gate");
                Press();
                yield return WaitFor(() => !gm.IsTransitioning, 12, "street");
            }
            finally { InputSystem.RemoveDevice(pad); }
        }

        [UnityTest, Timeout(145000)]
        public IEnumerator Yard_RequiresBinAndCoin()
        {
            var gm = GameManager.Instance;
            gm.ChangeState(GameStateId.Courtyards);
            foreach (var attempt in new[] { 0, 1, 2 })
            {
                yield return WaitFor(() => gm.Current.Id == GameStateId.Courtyards && !gm.IsTransitioning, 18, "courtyard loaded");
                yield return WalkYard(attempt != 0, attempt == 2);
            }
            gm.ChangeState(GameStateId.MainMenu);
            yield return WaitFor(() => gm.Current.Id == GameStateId.MainMenu && !gm.IsTransitioning, 20, "menu");
        }

        [UnityTest, Timeout(70000)]
        public IEnumerator Patrol_AlertChaseLureAndDogs()
        {
            var gm=GameManager.Instance;
            IEnumerator Open(GameStateId id)
            {
                gm.ChangeState(id);
                yield return WaitFor(()=>gm.Current.Id==id && !gm.IsTransitioning,14,id.ToString());
                yield return null;
            }
            yield return Open(GameStateId.Courtyards);
            var yard=Object.FindObjectOfType<CourtyardWatch>();
            var sentry=yard.Sentry.GetComponent<EnemyPerception>();
            var post=yard.Sentry.position;
            EventBus.Publish(new NoiseEvent { IsLure=true, Radius=8, Position=new Vector2(23.5f,-2.5f) });
            yield return WaitFor(()=>sentry.Facing.y>.01f,.5f,"turn to coin");
            Assert.Less(sentry.Facing.y,.99f);
            Assert.AreEqual(post,yard.Sentry.position);
            yield return WaitFor(()=>yard.Sentry.position.y>-3.9f,3,"inspect alcove");
            // The coin is also audible to the patrol. Let that investigation finish first.
            yield return WaitFor(()=>!yard.Distracted,6,"coin expires");
            Teleport(new Vector2(11.8f,-5.5f));
            yield return new WaitForSeconds(.32f);
            Assert.IsTrue(yard.Danger>0 && !yard.Pursued);
            yield return WaitFor(()=>yard.Pursued,3,"patrol chase");
            Assert.IsFalse(yard.Hero.MovementLocked);
            yard.Hero.SetHidden(true);
            yield return WaitFor(()=>!yard.Pursued,2.5f,"lost sight");
            yard.Hero.SetHidden(false);
            yield return Open(GameStateId.ServiceStreet);
            var street=Object.FindObjectOfType<StreetWatch>();
            var dog=street.Dogs[1];
            bool up=false,down=false;
            float until=Time.time+8;
            while(!(up && down) && Time.time<until)
            {
                var y=dog.transform.position.y;
                yield return null;
                float dy=dog.transform.position.y-y;
                if(Mathf.Abs(dy)<.0001f) continue;
                Assert.Less(Quaternion.Angle(Quaternion.identity,dog.transform.rotation),.01f);
                Assert.AreEqual(dy<0,dog.flipX);
                up|=dy>0;
                down|=dy<0;
            }
            Assert.IsTrue(up && down);
            yield return Open(GameStateId.HiddenRoom);
            var bank=Object.FindObjectOfType<BankArchive>();
            var actor=bank.Sweeps[0];
            Teleport((Vector2)actor.position+Vector2.left*4.8f);
            yield return new WaitForSeconds(.35f);
            Assert.AreEqual(0,bank.Alarms);
            yield return WaitFor(()=>bank.Watch.Pursued,3,"archive chase");
            Assert.AreEqual(0,bank.Alarms);
            yield return WaitFor(()=>bank.Alarms==1,3,"capture on contact");
            yield return Open(GameStateId.MainMenu);
        }

        private enum StreetRoute { NoBin, Bark, Bite, NoCoin, Clean }

        private static IEnumerator WalkStreet(StreetRoute route)
        {
            var gm = GameManager.Instance;
            var street = Object.FindObjectOfType<StreetWatch>();
            Assert.NotNull(Resources.Load<AudioClip>("Street/Bark"));
            Assert.NotNull(Resources.Load<AudioClip>("Street/Growl"));
            var bank = street.Archive;
            var hero = street.Hero;
            int alarms = bank != null ? bank.Alarms : 0;
            bool Caught() => bank != null ? bank.Alarms > alarms : gm.Current.Id == GameStateId.GameOver;
            var pad = InputSystem.AddDevice<Gamepad>();
            void Press(Vector2 move, GamepadButton? button = null)
            {
                var state = new GamepadState { leftStick = move };
                InputSystem.QueueStateEvent(pad, button.HasValue ? state.WithButton(button.Value) : state);
            }
            try
            {
                yield return null;
                Press(Vector2.right);
                yield return WaitFor(() => hero.transform.position.x > 7.15f, 4, "street bin");
                if (route == StreetRoute.NoBin)
                {
                    Press(Vector2.right, GamepadButton.RightShoulder);
                    yield return WaitFor(Caught, 4, "patrol interception");
                    yield break;
                }
                Press(Vector2.zero, GamepadButton.North);
                yield return WaitFor(() => hero.Hidden, 1, "hide");
                Press(Vector2.zero);
                if (route == StreetRoute.Bark)
                {
                    yield return WaitFor(() => street.Barking && street.Pursued, 12, "barking");
                    yield return WaitFor(() => !hero.Hidden, 4, "ejection");
                    yield return WaitFor(() => gm.Current.Id == GameStateId.GameOver, 4, "guard caught idle hero");
                    yield break;
                }
                yield return WaitFor(() => street.Patrol.position.x < 6.5f, 5, "opening");
                Press(Vector2.zero, GamepadButton.North);
                yield return WaitFor(() => !hero.Hidden, 2, "leave");
                Press(Vector2.zero);
                if (route == StreetRoute.Bite)
                {
                    yield return WaitFor(() => street.Held, 9, "bite");
                    Assert.IsFalse(street.Pursued);
                    Assert.IsTrue(hero.MovementLocked);
                    for(int i=0;i<5;i++)
                    {
                        Press(Vector2.zero,GamepadButton.North);
                        yield return new WaitForSeconds(.08f);
                        Press(Vector2.zero);
                        yield return new WaitForSeconds(.08f);
                    }
                    Assert.IsFalse(street.Held, "dog still holding after five presses");
                    Assert.IsFalse(hero.Hidden, "escape press also entered the bin");
                    Assert.IsFalse(hero.MovementLocked || street.Pursued, "bite started a chase or left movement locked");
                    gm.ForceReloadNextScene = true;
                    gm.ChangeState(GameStateId.ServiceStreet);
                    yield return WaitFor(() => street == null, 6, "retry after escape");
                    yield break;
                }
                Press(Vector2.down);
                yield return WaitFor(() => hero.transform.position.y < -7.4f, 2, "lower lane");
                Press(Vector2.right);
                yield return WaitFor(() => hero.transform.position.x > 17.5f, 5, "second dog");
                Press(Vector2.zero);
                yield return WaitFor(() => street.Dogs[1].transform.position.y > -4.15f, 9, "crossing");
                Press(Vector2.right);
                yield return WaitFor(() => hero.transform.position.x > 26.25f, 5, "cab");
                Assert.IsFalse(street.Detected);
                if (route == StreetRoute.NoCoin)
                {
                    yield return WaitFor(Caught, 6, "gate guard");
                    yield break;
                }
                Press(Vector2.down);
                yield return WaitFor(() => hero.Facing.y < -.95f, 2, "aim down");
                Press(Vector2.zero,GamepadButton.RightShoulder);
                yield return WaitFor(() => street.Distracted, 2, "guard hears coin");
                Press(Vector2.zero);
                yield return WaitFor(() => street.Sentry.position.y < -9.8f, 4, "sentry at cab");
                Press(Vector2.right);
                if (bank == null)
                {
                    yield return WaitFor(() => gm.Current.Id == GameStateId.HiddenRoom, 14, "bank");
                    Press(Vector2.zero);
                    yield return WaitFor(() => !gm.IsTransitioning, 12, "floor plans");
                    yield break;
                }
                yield return WaitFor(() => hero.transform.position.x > 31.65f, 4, "clock");
                Press(Vector2.up);
                yield return WaitFor(() => hero.transform.position.y > -5.8f, 2, "panel");
                Press(Vector2.zero,GamepadButton.North);
                yield return WaitFor(() => bank.EnteringCode, 1, "prompt");
                Press(Vector2.zero);
                yield return new WaitForSeconds(.06f);
                int current = 0;
                foreach (char c in "00005923")
                {
                    while (current != c-'0')
                    {
                        Press(Vector2.zero,GamepadButton.DpadRight);
                        yield return new WaitForSeconds(.06f);
                        Press(Vector2.zero);
                        yield return new WaitForSeconds(.06f);
                        current=(current+1)%10;
                    }
                    Press(Vector2.zero,GamepadButton.South);
                    yield return new WaitForSeconds(.06f);
                    Press(Vector2.zero);
                    yield return new WaitForSeconds(.06f);
                    if (c=='0') Assert.IsFalse(bank.Safe);
                }
                Assert.IsTrue(bank.Safe);
                Assert.IsFalse(street.Detected);
                yield return new WaitForSeconds(13);
                Assert.AreEqual(alarms,bank.Alarms);
                Assert.IsTrue(bank.Safe);
                Press(Vector2.right);
                yield return WaitFor(() => hero.transform.position.x > 47.5f, 3, "display");
                Press(Vector2.zero,GamepadButton.North);
                yield return WaitFor(() => gm.Current.Id == GameStateId.Reflection, 3, "water");
                Press(Vector2.zero);
                yield return WaitFor(() => gm.Current.Id == GameStateId.LowerArchive && !gm.IsTransitioning, 25, "lower archive");
            }
            finally { InputSystem.RemoveDevice(pad); }
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator Street_DogsAndMandatoryStealth()
        {
            var gm = GameManager.Instance;
            gm.ChangeState(GameStateId.ServiceStreet);
            foreach (StreetRoute route in Enum.GetValues(typeof(StreetRoute)))
            {
                yield return WaitFor(() => gm.Current.Id == GameStateId.ServiceStreet && !gm.IsTransitioning, 20, "street ready");
                yield return WalkStreet(route);
            }
            gm.ChangeState(GameStateId.MainMenu);
            yield return WaitFor(() => gm.Current.Id == GameStateId.MainMenu && !gm.IsTransitioning, 25, "back from bank");
        }

        [UnityTest, Timeout(65000)]
        public IEnumerator Vault_OfficesAndTimeout()
        {
            var gm=GameManager.Instance;
            gm.ChangeState(GameStateId.HiddenRoom);
            yield return WaitFor(()=>gm.Current.Id==GameStateId.HiddenRoom && !gm.IsTransitioning,20,"bank ready");
            var bank=Object.FindObjectOfType<BankArchive>();
            var pad=InputSystem.AddDevice<Gamepad>();
            IEnumerator Use(Vector2 point)
            {
                Teleport(point);
                yield return new WaitForSeconds(.1f);
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.North));
                yield return new WaitForSeconds(.1f);
                InputSystem.QueueStateEvent(pad,new GamepadState());
                yield return new WaitForSeconds(.1f);
            }
            try
            {
                var start=bank.Watch.Hero.transform.position;
                var path=new System.Collections.Generic.List<Vector2>();
                foreach(var target in bank.Plates.Append(bank.Hatch))
                    Assert.IsTrue(NavGrid2D.Active.FindPath(start,target.position,path),target.name);
                foreach(int x in new[]{7,14,20,26})
                {
                    Assert.AreEqual(x!=20,Physics2D.OverlapPoint(new Vector2(x+.5f,-14.5f),1<<8)!=null);
                    Assert.AreEqual(x!=14,Physics2D.OverlapPoint(new Vector2(x+.5f,-28.5f),1<<8)!=null);
                }
                Assert.IsNull(GameObject.Find("Chevron"));
                Assert.IsFalse(bank.Hatch.gameObject.activeSelf);
                yield return Use(bank.Hatch.position);
                Assert.IsFalse(bank.Hatch.gameObject.activeSelf);
                Assert.Less(Vector2.Distance(bank.CoverTable.position,bank.Hatch.position),.01f);
                yield return Use(bank.Plates[2].position);
                yield return Use(bank.Plates[0].position);
                Assert.AreEqual(2,bank.Found);
                Teleport(bank.Sweeps[0].position);
                yield return WaitFor(()=>bank.Alarms==1,4,"contact");
                Assert.AreEqual(2,bank.Found);
                yield return Use(bank.Plates[3].position);
                yield return Use(bank.Plates[1].position);
                Assert.AreEqual(4,bank.Found);
                StringAssert.StartsWith("Весы — 2",bank.Journal);
                yield return Use(bank.Hatch.position);
                yield return WaitFor(()=>bank.Hatch.gameObject.activeSelf,1,"table slides");
                Assert.Greater(Vector2.Distance(bank.CoverTable.position,bank.Hatch.position),1.5f);
                Assert.IsFalse(bank.InPassage);
                yield return Use(bank.Hatch.position);
                Assert.IsTrue(bank.InPassage);
                Teleport(new Vector2(25,-5.5f));
                EventBus.Publish(new NoiseEvent { IsLure=true, Radius=8, Position=new Vector2(26.5f,-10) });
                yield return WaitFor(()=>bank.Watch.Sentry.position.y < -9,5,"sentry away");
                yield return Use(bank.Clock.position);
                Assert.IsTrue(bank.EnteringCode);
                yield return WaitFor(()=>bank.Alarms==2,13,"expired");
                Assert.IsFalse(bank.InPassage || bank.EnteringCode || bank.Watch.Hero.MovementLocked);
                Assert.AreEqual(4,bank.Found);
                Assert.Less(Vector2.Distance(start,bank.Watch.Hero.transform.position),.2f);
                // Observe the first inspection of every patrol without starting a chase.
                Teleport(new Vector2(44,-6));
                int checkedDoors=0;
                yield return WaitFor(() => {
                    for(int i=0;i<4;i++)
                    {
                        var guard=bank.Sweeps[i];
                        var eyes=guard.GetComponent<EnemyPerception>();
                        if (i%2==0 ? guard.position.y>-17 && eyes.Facing.y>.9f :
                            guard.position.y<-26 && eyes.Facing.y<-.9f) checkedDoors|=1<<i;
                    }
                    return checkedDoors==15;
                },8,"both rows inspected");
                yield return Use(bank.Hatch.position);
                Assert.IsTrue(bank.InPassage);
                Assert.IsFalse(bank.Watch.CodeExpired);
            }
            finally { InputSystem.RemoveDevice(pad); }
            gm.ChangeState(GameStateId.MainMenu);
            yield return WaitFor(()=>gm.Current.Id==GameStateId.MainMenu && !gm.IsTransitioning,15,"menu");
        }

        private static IEnumerator BankRoute(bool checkFailures)
        {
            var bank = Object.FindObjectOfType<BankArchive>();
            var pad = InputSystem.AddDevice<Gamepad>();
            IEnumerator Use(Vector2 pos)
            {
                Teleport(pos);
                yield return new WaitForSeconds(.1f);
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.North));
                yield return new WaitForSeconds(.1f);
                InputSystem.QueueStateEvent(pad,new GamepadState());
                yield return new WaitForSeconds(.1f);
            }
            try
            {
                Vector2 door = bank.Hatch.position;
                yield return Use(door);
                Assert.IsFalse(bank.InPassage);
                foreach(int index in new[]{3,1,0,2})
                    yield return Use(bank.Plates[index].position);
                Assert.AreEqual(4,bank.Found);
                yield return Use(door);
                yield return WaitFor(()=>bank.Hatch.gameObject.activeSelf,1,"table slides");
                if (checkFailures)
                {
                    foreach (var failure in new[]{StreetRoute.NoBin,StreetRoute.NoCoin})
                    {
                        yield return Use(door);
                        Assert.IsTrue(bank.InPassage);
                        yield return WalkStreet(failure);
                        Assert.AreEqual(4,bank.Found);
                        Assert.IsFalse(bank.InPassage);
                    }
                    Assert.AreEqual(2,bank.Alarms);
                }
                yield return Use(door);
            }
            finally { InputSystem.RemoveDevice(pad); }
            yield return WalkStreet(StreetRoute.Clean);
        }

        [UnityTest, Timeout(165000)]
        public IEnumerator Vault_RequiresCluesBinAndLure()
        {
            var gm = GameManager.Instance;
            gm.ChangeState(GameStateId.HiddenRoom);
            yield return WaitFor(() => gm.Current.Id == GameStateId.HiddenRoom && !gm.IsTransitioning, 15, "bank");
            yield return BankRoute(true);
            gm.ChangeState(GameStateId.MainMenu);
            yield return WaitFor(() => gm.Current.Id == GameStateId.MainMenu && !gm.IsTransitioning, 25, "menu");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ApproachAndRefill()
        {
            var gm=GameManager.Instance;
            IEnumerator Open(GameStateId id)
            {
                gm.ChangeState(id);
                yield return WaitFor(()=>gm.Current?.Id==id && !gm.IsTransitioning,10,id.ToString());
                gm.Dialogue.Clear();
                yield return null;
            }
            void CheckPath(Vector2 start,Vector2 end,Transform[] guards)
            {
                Assert.AreEqual(2,guards.Length);
                Assert.IsTrue(NavGrid2D.Active.FindPath(start,end,new System.Collections.Generic.List<Vector2>()));
                foreach(var guard in guards)
                {
                    float x=guard.position.x;
                    Assert.IsNull(Physics2D.Linecast(new Vector2(x,-2),new Vector2(x,-9),1<<8).collider);
                }
            }
            yield return Open(GameStateId.Courtyards);
            var yard=Object.FindObjectOfType<CourtyardWatch>();
            Assert.AreEqual(1,yard.Patrol.Length);
            Assert.AreEqual(2,Object.FindObjectsOfType<TrashBin>().Length);
            CheckPath(yard.Hero.transform.position,new Vector2(66,-5.5f),yard.Crossing);
            yield return Open(GameStateId.ServiceStreet);
            var street=Object.FindObjectOfType<StreetWatch>();
            Assert.IsNull(GameObject.Find("Chevron"));
            Assert.IsNull(GameObject.Find("Sound target"));
            Assert.NotNull(street.CourtyardBin);
            CheckPath(street.Hero.transform.position,new Vector2(57.5f,-5.5f),street.Entrance);
            Assert.AreEqual(3,street.Dogs.Length);
            float startX=street.Handler.position.x;
            yield return new WaitForSeconds(.65f);
            Assert.Greater(street.Handler.position.x,startX+.7f);
            Assert.Less(Vector2.Distance(street.Handler.position,street.Dogs[2].transform.position),1.15f);
            yield return Open(GameStateId.LowerArchive);
            var pad=InputSystem.AddDevice<Gamepad>();
            var keyboard=InputSystem.AddDevice<Keyboard>();
            try
            {
                var hud=Object.FindObjectOfType<LowerArchive>().GetComponentsInChildren<Text>().Single(t=>t.name=="Vitals");
                yield return WaitFor(()=>hud.text.Contains("10/10"),2,"HUD");
                InputSystem.QueueStateEvent(pad,new GamepadState { rightTrigger=1 });
                yield return WaitFor(()=>hud.text.Contains("9/10"),2,"first jet");
                yield return new WaitForSeconds(.09f);
                Assert.IsTrue(hud.text.Contains("9/10"));
                var archive=Object.FindObjectOfType<LowerArchive>();
                yield return WaitFor(()=>hud.text.Contains("5/10"),2,"five hits");
                Assert.AreEqual(0,archive.Extinguished);
                yield return WaitFor(()=>hud.text.Contains("4/10"),1,"six hits");
                Assert.AreEqual(1,archive.Extinguished);
                InputSystem.QueueStateEvent(pad,new GamepadState());
                // Apply the virtual key after the editor has polled its physical keyboard.
                void PressReload()
                {
                    keyboard.MakeCurrent();
                    InputState.Change(keyboard,new KeyboardState(Key.R));
                }
                InputSystem.onAfterUpdate+=PressReload;
                try { yield return WaitFor(()=>hud.text.Contains("ЗАПРАВКА"),1,"manual refill on R"); }
                finally { InputSystem.onAfterUpdate-=PressReload; }
                InputState.Change(keyboard,new KeyboardState());
                yield return WaitFor(()=>hud.text.Contains("10/10"),2,"full");
                InputSystem.QueueStateEvent(pad,new GamepadState {leftTrigger=1});
                yield return WaitFor(()=>hud.text.Contains("5/10"),1,"archive burst");
                yield return WaitFor(()=>hud.text.Contains("ЗАПРАВКА"),1,"two bursts empty the tank");
                InputSystem.QueueStateEvent(pad,new GamepadState());
                yield return Open(GameStateId.LastShift);
                var arena=Object.FindObjectOfType<LastShift>();
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.North));
                yield return WaitFor(()=>arena.Fighting,2,"fight");
                InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState());
                var status=arena.GetComponentsInChildren<Text>().Single(t=>t.name=="Lou");
                Assert.AreEqual("10/10",status.text);
                Assert.NotNull(GameObject.Find("Life 2").GetComponent<Image>().sprite);
                Assert.IsNull(GameObject.Find("Cue"));
                InputSystem.QueueStateEvent(pad,new GamepadState {leftTrigger=1});
                yield return WaitFor(()=>status.text=="5/10",1,"burst");
                InputSystem.QueueStateEvent(pad,new GamepadState {rightTrigger=1});
                yield return new WaitForSeconds(.45f);
                Assert.AreEqual("5/10",status.text);
                yield return WaitFor(()=>status.text=="4/10",1,"normal after burst");
                InputSystem.QueueStateEvent(pad,new GamepadState());
                var stamp=arena.GetComponentsInChildren<Text>(true).Single(t=>t.name=="Stamp");
                yield return WaitFor(()=>stamp.enabled,5,"stamp warning");
                Assert.Greater(stamp.transform.localScale.x,0);
                yield return WaitFor(()=>arena.Rewinding,10,"defeat");
                yield return WaitFor(()=>arena.Fighting && !arena.Rewinding,8,"rewind complete");
                Assert.AreEqual(1,arena.Phase);
                Assert.AreEqual("10/10",status.text);
            }
            finally { InputSystem.RemoveDevice(keyboard); InputSystem.RemoveDevice(pad); }
            yield return Open(GameStateId.MainMenu);
        }

        [UnityTest, Timeout(65000)]
        public IEnumerator FinalArt_ThreeChapters()
        {
            var gm=GameManager.Instance;
            IEnumerator Open(GameStateId id)
            {
                gm.ChangeState(id);
                yield return WaitFor(() => gm.Current.Id==id && !gm.IsTransitioning,14,id.ToString());
                yield return null;
            }
            Image Layer(Component owner,string key)
            {
                var image=owner.GetComponentsInChildren<Image>(true).Single(i=>i.name==key);
                Assert.IsNotNull(image.sprite,key);
                Assert.AreEqual(key,image.sprite.name);
                return image;
            }

            yield return Open(GameStateId.HiddenRoom);
            var bank=Object.FindObjectOfType<BankArchive>();
            Assert.AreEqual("GUN",bank.Display.GetComponent<SpriteRenderer>().sprite.name);
            gm.Dialogue.Clear();
            yield return Open(GameStateId.LowerArchive);
            var archive=Object.FindObjectOfType<LowerArchive>();
            Assert.IsTrue(Layer(archive,"OT_BEDRA").enabled);
            Layer(archive,"CHIKATILOperson");
            Layer(archive,"HEROperson");
            yield return Open(GameStateId.LastShift);
            var arena=Object.FindObjectOfType<LastShift>();
            Assert.IsTrue(Layer(arena,"HEROperson").enabled);
            Assert.IsTrue(Layer(arena,"CHIKATILOperson").enabled);
            Assert.IsFalse(Layer(arena,"END").enabled);
            var boss=Layer(arena,"MAGNAT");
            yield return WaitFor(()=>boss.enabled && gm.Dialogue.IsBusy,6,"introduction");
            yield return Open(GameStateId.MainMenu);
        }

        [UnityTest, Timeout(135000)]
        public IEnumerator Archive_CableToDial()
        {
            var gm = GameManager.Instance;
            Assert.AreEqual(5,gm.GetNarrative("seq_water").Count);
            gm.ChangeState(GameStateId.Reflection);
            yield return WaitFor(()=>GameObject.Find("Claws")!=null,18,"hands emerge");
            var claws=GameObject.Find("Claws").GetComponent<RawImage>();
            Assert.NotNull(claws.texture);
            var lou=claws.transform.parent.Find("HEROperson").GetComponent<Image>();
            float before=lou.rectTransform.anchorMin.y;
            yield return new WaitForSecondsRealtime(3.3f);
            Assert.Less(lou.rectTransform.anchorMin.y,before-.45f);
            yield return WaitFor(() => gm.Current.Id == GameStateId.LowerArchive && !gm.IsTransitioning, 15, "archive");
            yield return WalkArchive();
            gm.ChangeState(GameStateId.MainMenu);
            yield return WaitFor(() => gm.Current.Id == GameStateId.MainMenu && !gm.IsTransitioning, 22, "menu");
        }

        private static IEnumerator WalkArchive()
        {
            var gm = GameManager.Instance;
            var archive = Object.FindObjectOfType<LowerArchive>();
            Assert.GreaterOrEqual(Lunina.Core.States.MissionState.Unlocked,9);
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                yield return null;
                var view = archive.GetComponentInChildren<RawImage>();
                System.IO.File.WriteAllBytes("Logs/ArchiveFirst.png", ((Texture2D)view.texture).EncodeToPNG());
                var art=archive.GetComponentsInChildren<Image>().Single(i=>i.name=="OT_BEDRA");
                var hud=archive.GetComponentsInChildren<Text>().Single(i=>i.name=="Vitals");
                InputSystem.QueueStateEvent(pad,new GamepadState { rightTrigger=1 });
                yield return WaitFor(()=>hud.text.Contains("ЗАПРАВКА"),3,"ten shots");
                InputSystem.QueueStateEvent(pad,new GamepadState());
                yield return WaitFor(()=>hud.text.Contains("10/10"),3,"automatic refill");
                yield return new WaitForSeconds(1.2f);
                Assert.Less(art.rectTransform.anchorMax.y,1.05f,"weapon drift");
                foreach (var goal in new[] {new Vector2(9.5f,3.5f), new Vector2(9.5f,9.5f),
                    new Vector2(16.5f,9.5f), new Vector2(16.5f,3.5f), new Vector2(23.5f,3.5f),
                    new Vector2(23.5f,13.5f), new Vector2(33.5f,13.5f), new Vector2(33.5f,21.5f),
                    new Vector2(41.5f,21.5f), new Vector2(41.5f,7.5f), new Vector2(50.5f,7.5f),
                    new Vector2(50.5f,17.5f), new Vector2(57.25f,17.5f)})
                {
                    float start = Time.realtimeSinceStartup;
                    Debug.Log("Cable to "+goal+" / "+archive.Extinguished);
                    while (Vector2.Distance(archive.Location,goal)>.32f)
                    {
                        Assert.AreEqual(GameStateId.LowerArchive,gm.Current.Id,"towards "+goal);
                        Assert.Less(Time.realtimeSinceStartup-start,28,"blocked at "+archive.Location);
                        Vector2 threat=archive.VisibleThreat();
                        bool fighting=threat!=Vector2.zero;
                        Vector2 to=fighting ? threat : goal-archive.Location;
                        float turn = Vector2.SignedAngle(archive.Heading,to);
                        InputSystem.QueueStateEvent(pad,new GamepadState {
                            leftStick = fighting ? (to.magnitude<1.05f && Mathf.Abs(turn)<15 ? Vector2.down : Vector2.zero)
                                : Mathf.Abs(turn)<12 ? Vector2.up : Vector2.zero,
                            rightStick = Mathf.Abs(turn)<.25f ? Vector2.zero : Vector2.right*Mathf.Clamp(turn/15+.13f*Mathf.Sign(turn),-1,1),
                            rightTrigger=fighting && Mathf.Abs(turn)<3 ? 1 : 0
                        });
                        yield return null;
                    }
                }
                Assert.Greater(archive.Extinguished,0);
                InputSystem.QueueStateEvent(pad,new GamepadState { leftStick=Vector2.up });
                yield return WaitFor(() => gm.Current.Id==GameStateId.LastShift && !gm.IsTransitioning,12,"dial");
            }
            finally { InputSystem.RemoveDevice(pad); }
        }

        private static AudioSource Theme(GameManager gm, string name)
        {
            var loop = gm.Audio.GetComponents<AudioSource>().Single(s => s.loop && s.isPlaying);
            Assert.AreEqual(name, loop.clip.name);
            return loop;
        }

        [UnityTest]
        public IEnumerator MenuThemeByCompletion()
        {
            var gm = GameManager.Instance;
            PlayerPrefs.SetInt("Lunina.Chapter", 10);
            PlayerPrefs.DeleteKey(GameManager.MenuThemeKey);
            foreach (int completed in new[] { 0, 1 })
            {
                PlayerPrefs.SetInt(GameManager.CompletedKey, completed);
                gm.ForceReloadNextScene = true;
                gm.ChangeState(GameStateId.MainMenu);
                yield return WaitFor(() => gm.Current?.Id == GameStateId.MainMenu && !gm.IsTransitioning, 15, "menu");
                Assert.AreEqual(completed == 1, GameObject.Find("AfterCompletion") != null);
                Assert.AreEqual(completed == 1, GameObject.Find("ChooseMusic") != null);
                var theme = Theme(gm, completed == 0 ? "INTRO" : "OUTRO");
                gm.Audio.Play(Sfx.UiClick);
                yield return null;
                Assert.IsNull(Object.FindObjectOfType<RandomSoundEmitter>());
                Assert.AreEqual(1, Object.FindObjectsOfType<AudioSource>().Count(s => s.isPlaying));
                Assert.IsTrue(theme.isPlaying);
            }
            void Click(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
            var block = GameObject.Find("AfterCompletion").GetComponent<RectTransform>();
            Assert.Less(block.anchorMax.y, GameObject.Find("Quit").GetComponent<RectTransform>().anchorMin.y);
            foreach (bool outro in new[] { false, true })
            {
                Click("ChooseMusic");
                var button = outro ? "Serenity" : "Aspersion";
                Click(button);
                yield return null;
                Theme(gm, outro ? "OUTRO" : "INTRO");
                Assert.AreEqual(button, GameObject.Find("Playing").transform.parent.name);
                Assert.AreEqual(outro ? 1 : 0, PlayerPrefs.GetInt(GameManager.MenuThemeKey, -1));
                Click("MusicBack");
                Assert.IsNull(GameObject.Find("MusicPage"));
                gm.ForceReloadNextScene = true;
                gm.ChangeState(GameStateId.MainMenu);
                yield return WaitFor(() => gm.Current.Id == GameStateId.MainMenu && !gm.IsTransitioning, 15, "reload menu");
                Theme(gm, outro ? "OUTRO" : "INTRO");
            }
            PlayerPrefs.DeleteKey(GameManager.CompletedKey);
            gm.ForceReloadNextScene = true;
            gm.ChangeState(GameStateId.MainMenu);
            yield return WaitFor(() => gm.Current.Id == GameStateId.MainMenu && !gm.IsTransitioning, 15, "locked menu");
            Assert.IsNull(GameObject.Find("ChooseMusic"));
            gm.SelectMenuTheme(true);
            Theme(gm, "INTRO");
        }

        [UnityTest]
        public IEnumerator CreditsScaleAndSkip()
        {
            var gm = GameManager.Instance;
            gm.ChangeState(GameStateId.Ending);
            yield return WaitFor(() => GameObject.Find("EndingCredits") != null, 12, "credits canvas");
            var canvas = GameObject.Find("EndingCredits").GetComponent<Canvas>();
            var lines = canvas.GetComponentsInChildren<Text>();
            Assert.AreEqual(21, lines.Length);
            Assert.AreEqual("Спасибо за игру!", lines[0].text);
            Assert.AreEqual("Куц Даниил (quintum - syringe)", lines.Last().text);
            var first = lines[0].rectTransform.parent as RectTransform;
            float start = first.anchorMin.y;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return new WaitForSecondsRealtime(1.7f);
                Assert.Less(first.anchorMin.y, start);
                Assert.AreEqual(GameStateId.Ending, gm.Current.Id);
                // Exercise each target aspect ratio without changing the player's display settings.
                var scaler = canvas.GetComponent<CanvasScaler>();
                Assert.AreEqual(1f, scaler.matchWidthOrHeight);
                foreach (var size in new[] { new Vector2(1280,720), new Vector2(1920,1080),
                    new Vector2(2560,1440), new Vector2(1024,768), new Vector2(2560,1080) })
                {
                    var width = 1080f * size.x / size.y;
                    foreach (var line in lines)
                    {
                        var generator = new TextGenerator();
                        generator.Populate(line.text, line.GetGenerationSettings(new Vector2(width * .9f, line.rectTransform.rect.height)));
                        Assert.GreaterOrEqual(generator.characterCountVisible, line.text.Length, line.text);
                    }
                }
                void PressSpace()
                {
                    keyboard.MakeCurrent();
                    InputState.Change(keyboard, new KeyboardState(Key.Space));
                }
                InputSystem.onAfterUpdate += PressSpace;
                try { yield return WaitFor(() => canvas == null, 3, "space skips credits"); }
                finally { InputSystem.onAfterUpdate -= PressSpace; }
                InputState.Change(keyboard, new KeyboardState());
                yield return WaitFor(() => gm.Current.Id == GameStateId.MainMenu && !gm.IsTransitioning, 10, "space returns to menu");
                Assert.IsTrue(canvas == null);
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }

        [UnityTest, Timeout(190000)]
        public IEnumerator Midnight_OneEnding()
        {
            var gm=GameManager.Instance;
            PlayerPrefs.DeleteKey(GameManager.MenuThemeKey);
            gm.ChangeState(GameStateId.LastShift);
            yield return WaitFor(() => gm.Current.Id==GameStateId.LastShift && !gm.IsTransitioning,15,"last shift");
            PlayerPrefs.DeleteKey(GameManager.CompletedKey);
            yield return WinShift();
            var theme = Theme(gm, "OUTRO");
            var position = theme.time;
            yield return WaitFor(() => gm.Current.Id==GameStateId.MainMenu && !gm.IsTransitioning,45,"credits");
            Assert.AreSame(theme, Theme(gm, "OUTRO"));
            Assert.Greater(theme.time, position, "outro must continue through credits");
        }

        // Follow the visible warning geometry using only stick input. Circling blindly
        // runs into the shutters and fire lines during the second phase.
        private static Vector2 DodgeShift(LastShift arena)
        {
            T Read<T>(string name) => (T)typeof(LastShift).GetField(name,
                System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(arena);
            Vector2 p=Read<Vector2>("_hero")-new Vector2(240,135);
            var move=Read<object>("_move").ToString();
            float angle=Mathf.Atan2(p.y,p.x);
            Vector2 target;
            if(move=="Shutters")
            {
                target=new Vector2(Mathf.Sign(p.x)*64,Read<float>("_gap")-135);
            }
            else
            {
                float turn=.6f;
                if(move=="Minutes")
                {
                    float first=Read<int>("_minute")*Mathf.PI/6;
                    turn=Mathf.PI/4-Mathf.Repeat(angle-first,Mathf.PI/2);
                }
                target=74*new Vector2(Mathf.Cos(angle+turn),Mathf.Sin(angle+turn));
            }
            Vector2 delta=target-p;
            return Vector2.ClampMagnitude(new Vector2(delta.x,-delta.y)/6,1);
        }

        private static IEnumerator WinShift()
        {
            var gm=GameManager.Instance;
            var arena=Object.FindObjectOfType<LastShift>();
            Assert.AreEqual(10,Lunina.Core.States.MissionState.Unlocked);
            var pad=InputSystem.AddDevice<Gamepad>();
            try
            {
                yield return null;
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.North));
                yield return WaitFor(() => arena.Fighting,4,"intro");
                float start=Time.realtimeSinceStartup;
                int phase=0;
                while(arena.Fighting)
                {
                    Assert.AreEqual(GameStateId.LastShift,gm.Current.Id);
                    Assert.Less(Time.realtimeSinceStartup-start,65);
                    if(phase!=arena.Phase)
                    {
                        Assert.AreEqual(++phase,arena.Phase);
                        var raw=arena.GetComponentInChildren<RawImage>();
                        System.IO.File.WriteAllBytes("Logs/Dial"+phase+".png",((Texture2D)raw.texture).EncodeToPNG());
                    }
                    var aim=arena.ToBoss.normalized;
                    InputSystem.QueueStateEvent(pad,new GamepadState {
                        leftStick=DodgeShift(arena),rightStick=aim,rightTrigger=1
                    });
                    yield return null;
                }
                Assert.IsFalse(arena.Rewinding,"lost the duel");
                Assert.IsTrue(gm.Completed);
                var outro = Theme(gm, "OUTRO");
                var sources = gm.Audio.GetComponents<AudioSource>();
                Assert.AreEqual(2,phase);
                InputSystem.QueueStateEvent(pad,new GamepadState());
                yield return WaitFor(() => {
                    Assert.IsTrue(outro.isPlaying);
                    Assert.IsFalse(sources.Any(s => s != outro && s.isPlaying), "unexpected finale sound");
                    return arena.Chimes == 12;
                },30,"final clock animation");
                yield return WaitFor(() => {
                    Assert.IsTrue(outro.isPlaying);
                    Assert.IsFalse(sources.Any(s => s != outro && s.isPlaying), "unexpected sound before credits");
                    return gm.Current.Id==GameStateId.Ending &&
                        GameObject.Find("EndingCredits") != null;
                },21,"single ending");
            }
            finally { InputSystem.RemoveDevice(pad); }
        }

        [UnityTest, Timeout(680000)]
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
            Assert.IsNull(Object.FindObjectOfType<RandomSoundEmitter>());
            Assert.IsTrue(System.Array.Exists(Object.FindObjectsOfType<SpriteRenderer>(), r => r.sprite != null && r.sprite.name == "Keeper"), "Keeper behind the hero");
            Assert.IsTrue(System.Array.Exists(Object.FindObjectsOfType<SpriteRenderer>(), r => r.sprite != null && r.sprite.name == "Hero"), "hero in the menu");

            menu.OpenChapters();
            Assert.IsTrue(menu.ChaptersOpen);
            for (int i = 1; i <= 8; i++)
                Assert.AreEqual(i <= Lunina.Core.States.MissionState.Unlocked,
                    GameObject.Find("Chapter " + i).GetComponent<UnityEngine.UI.Button>().interactable);
            menu.CloseChapters();
            Assert.IsFalse(menu.ChaptersOpen);

            // Settings from the menu: a change applies at once and survives in the model.
            menu.OpenSettings();
            Assert.IsTrue(gm.Settings.IsOpen, "settings open from the menu");
            const string widthKey = "lunina.resolutionWidth";
            var previousWidth = PlayerPrefs.GetInt(widthKey, -1);
            try
            {
                var resolution = GameObject.Find("Resolution").GetComponent<Button>();
                var widths = new System.Collections.Generic.HashSet<int>();
                for (int i = 0; i < 4; i++)
                {
                    resolution.onClick.Invoke();
                    widths.Add(PlayerPrefs.GetInt(widthKey));
                    Assert.IsTrue(resolution.GetComponentInChildren<Text>().text.Contains(GameSettings.ResolutionLabel));
                }
                CollectionAssert.AreEquivalent(new[] { 1280, 1600, 1920, 2560 }, widths);
            }
            finally
            {
                if (previousWidth < 0) PlayerPrefs.DeleteKey(widthKey);
                else PlayerPrefs.SetInt(widthKey, previousWidth);
                PlayerPrefs.Save();
            }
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
            yield return WaitFor(() => HasAmbience(gm.Audio), 5, "one looping ambience track");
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
            yield return WaitFor(() => HasAmbience(gm.Audio), 5, "one looping ambience track");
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
            yield return WaitFor(() => HasAmbience(gm.Audio), 5, "one looping ambience track");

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
            var caught = PlayerLocator.Current.GetComponent<PlayerTopDownController>();
            Assert.IsTrue(caught.MovementLocked);
            Assert.AreEqual(Vector2.zero, caught.GetComponent<Rigidbody2D>().velocity);
            Assert.IsFalse(caught.TryLure());
            yield return WaitFor(() => gm.Current?.Id == GameStateId.Dungeon && !gm.IsTransitioning &&
                caught == null && PlayerLocator.Current != null, 40, "dungeon retry");
            Assert.IsFalse(PlayerLocator.Current.GetComponent<PlayerTopDownController>().MovementLocked);

            // Path query across the dungeon must succeed (Keeper routes around walls).
            var path = new System.Collections.Generic.List<Vector2>();
            Assert.IsTrue(NavGrid2D.Active.FindPath(new Vector2(2.5f, -9.5f), new Vector2(30.5f, -1.5f), path), "path from player start to top-right");
            Assert.Greater(path.Count, 10);

            EventBus.Publish(new MissionCompletedEvent { Mission = MissionId.Dungeon });

            // ---------- Intermediate level B: the whispering staircase ----------
            yield return WaitFor(() => gm.Current?.Id == GameStateId.Stairs && Active(SceneNames.Stairs) && PlayerLocator.Current != null, 60, "stairs");
            yield return WaitFor(() => Time.timeScale > 0.99f, 5, "gameplay to resume after the transition");
            yield return WaitFor(() => HasAmbience(gm.Audio), 5, "one looping ambience track");
            Assert.IsNotNull(PlayerLocator.Current.GetComponent<PlatformerController2D>(), "the climb is a platformer");
            Assert.AreEqual(5, Object.FindObjectsOfType<MovingPlatform>().Length, "moving ledges");
            Assert.IsTrue(System.Array.Exists(Object.FindObjectsOfType<AmbienceLoop>(), a => a.Clip != null && a.Clip.name == "amb_wind"), "wind ambience");

            var coins = Object.FindObjectsOfType<Collectible>();
            Assert.AreEqual(5, coins.Length, "five coins of the rate");
            var stairsTracker = Object.FindObjectOfType<ObjectiveTracker>();
            var topDoor = Object.FindObjectOfType<MissionExitTrigger>();
            var beacon = topDoor.GetComponent<ExitBeacon>();
            Assert.IsFalse(beacon.IsOpen, "door shut before the coins");

            // Restart on contact is covered by Stairs_AnyDamageRestartsAtBottom.
            Assert.AreEqual(1, PlayerLocator.Current.GetComponent<Health>().Max);
            Assert.Greater(Object.FindObjectsOfType<Spikes>().Length, 2);

            // Loose bricks keep falling.
            var bricks = Object.FindObjectsOfType<BrickDropper>();
            Assert.AreEqual(15, bricks.Length, "loose bricks");
            yield return WaitFor(() => System.Array.Exists(bricks, b => b.Drops > 0), 8, "a brick drops");

            for (var i = 0; i < 4; i++) coins[i].Interact(null);
            Assert.IsFalse(stairsTracker.IsComplete, "four coins must not open the door");
            Assert.AreEqual(4, gm.StairCoins);
            gm.SaveLine();
            Assert.IsFalse(gm.PublicLine);
            coins[4].Interact(null);
            Assert.AreEqual(5, gm.StairCoins);
            Assert.AreEqual(0, gm.GetNarrative("seq_freedom").Count);
            Assert.AreEqual(6, gm.GetNarrative("seq_victory").Count);
            yield return null;
            Assert.IsTrue(beacon.IsOpen, "door lights up once open");
            Teleport(topDoor.transform.position);
            yield return WaitFor(() => gm.Current?.Id == GameStateId.StairsToMountain, 5, "up through the door");

            // ---------- Mission 2: boss ----------
            yield return WaitFor(() => gm.Current?.Id == GameStateId.BossFight && Active(SceneNames.MountOlympus), 60, "boss fight");
            Assert.AreEqual(3, PlayerLocator.Current.GetComponent<Health>().Max);
            PlayerLocator.Current.GetComponent<Health>().Configure(Team.Player, 100000, 0.1f); // god mode for the test

            yield return WaitFor(() => HasAmbience(gm.Audio), 5, "one looping ambience track");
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

            yield return WaitFor(() => gm.Current?.Id == GameStateId.Courtyards && !gm.IsTransitioning, 60, "chapter 6");
            yield return WalkYard(true, true);
            yield return WalkStreet(StreetRoute.Clean);
            yield return BankRoute(false);
            yield return WalkArchive();
            Assert.IsTrue(gm.PublicLine);
            yield return WinShift();
            yield return WaitFor(() => gm.Current?.Id == GameStateId.MainMenu && Active(SceneNames.MainMenu), 45, "back to the menu");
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
