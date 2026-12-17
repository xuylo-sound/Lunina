using System;
using System.Collections.Generic;
using System.IO;
using Lunina.AI;
using Lunina.Audio;
using Lunina.Boss;
using Lunina.Combat;
using Lunina.Core;
using Lunina.Dialogue;
using Lunina.Hazards;
using Lunina.Missions;
using Lunina.Player;
using Lunina.UI;
using Lunina.Utils;
using Lunina.Vfx;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace Lunina.EditorTools
{
    /// <summary>
    /// Generates the greybox scenes (MainMenu, BankHeist, Alleys, Dungeon, Stairs, MountOlympus) with flat-shaded placeholder
    /// shapes, Tilemap walls, 2D lights and every gameplay component wired up, then registers them in
    /// Build Settings. Safe to re-run: it overwrites the generated scenes and placeholder art.
    ///
    /// Top-down levels are authored as ASCII maps below, so layouts are easy to tweak:
    ///   #  wall tile        P  player start     E/X  exit zone      L  loot (1)
    ///   V  vault door       v  loot inside vault (1 each)           K  key
    ///   |  cell bars        C  cell interaction point (rattles the bars above it)
    ///   R  grate interaction point            f  shape in a cell (decor)
    ///   B  dropped money bag (alleys)         w  puddle (alleys)    c  crate (solid)    L  street lamp
    /// The staircase is a side-view map with its own legend (see StairsMap).
    /// Also writes the application icon (Assets/Art/Icon) and sets it in Player Settings.
    ///
    /// Batch: Unity -batchmode -projectPath Game -executeMethod Lunina.EditorTools.PrototypeSceneBuilder.BuildAll -quit
    /// </summary>
    public static class PrototypeSceneBuilder
    {
        private const string ArtFolder = "Assets/Art/Placeholder";
        private const string SceneFolder = "Assets/Scenes";

        private const int EnvironmentLayer = 8;
        private const int PlayerLayer = 9;
        private const int EnemyLayer = 10;

        // Flat-shaded surreal palette.
        private static readonly Color Bone = new Color(0.91f, 0.87f, 0.78f);
        private static readonly Color Bruise = new Color(0.23f, 0.18f, 0.27f);
        private static readonly Color Sodium = new Color(0.95f, 0.75f, 0.3f);
        private static readonly Color Blood = new Color(0.7f, 0.06f, 0.1f);
        private static readonly Color Teal = new Color(0.2f, 0.45f, 0.5f);

        private static readonly string[] BankMap =
        {
            "##############################",
            "#EE..........#...............#",
            "#EE..........#...............#",
            "#............#...............#",
            "#....P.......................#",
            "#............#...........L...#",
            "#......L.....#...............#",
            "#######.######...............#",
            "#............#...............#",
            "#............######V##########",
            "#..L.........#.....vvv.......#",
            "#............#...............#",
            "##############################",
        };

        private static readonly string[] DungeonMap =
        {
            "##################################",
            "#...#...#...#.......##....##.....#",
            "#.f.#.f.#...#.......##.#..##.....#",
            "#...#...#...#....##....##........#",
            "##|###|###|##....##.#######..#...#",
            "#.C...C...C..##..##.#........#...#",
            "#.......##...##.....#..R.....#.###",
            "#....#..##..........#...K.#..#...#",
            "##..###.....#########.....#......#",
            "#....#......#...##....###...#...X#",
            "#.P..#...#..#.#..#..........#...X#",
            "#........#..#.##.................#",
            "##################################",
        };

        private static readonly string[] AlleysMap =
        {
            "########################################",
            "#P....#.........c.......#..........EEE.#",
            "#.....#..wwww...c...B...#..........EEE.#",
            "#.....#..wwww...........#....ww........#",
            "#..........L.......#....#....ww...L....#",
            "#.....#............#...........c.......#",
            "#######....cc......#....#......c.......#",
            "#.........wwwww....######.......########",
            "#..B......wwwww........................#",
            "#.....###..........L.......ww.....B....#",
            "#.....#.....c..............ww..........#",
            "#..L..#.....c.....#####.........c......#",
            "#.....#...........#...#.........c......#",
            "########################################",
        };

        // Side view, row 0 = top. #  solid    =  one-way ledge   ^  spikes   o  coin   M  moving ledge
        // b  loose brick (drops onto the ledge below)   w  whispering step   g  pigeon   L  lamp   X  exit door   P  start
        private static readonly string[] StairsMap =
        {
            "########################",
            "#......................#",
            "#......XXX.....b.......#",
            "#......XXX.L...........#",
            "#.....######...........#",
            "#......................#",
            "#.............w...b....#",
            "#............===.......#",
            "#......................#",
            "#...................o^.#",
            "#.................####.#",
            "#......................#",
            "#......................#",
            "#......................#",
            "#........M.............#",
            "#......L...............#",
            "#^.....b...............#",
            "#===...................#",
            "#......................#",
            "#......................#",
            "#.....w................#",
            "#....===...............#",
            "#.................b....#",
            "#......................#",
            "#...........###........#",
            "#......................#",
            "#..................w...#",
            "#.................===..#",
            "#......................#",
            "#...b................L.#",
            "#......................#",
            "#.......M..............#",
            "#......................#",
            "#.^.....b..............#",
            "#.###..................#",
            "#......................#",
            "#......................#",
            "#......===.............#",
            "#......................#",
            "#..................b...#",
            "#..............w.......#",
            "#.............===......#",
            "#..L...................#",
            "#....................o.#",
            "#..................#####",
            "#......................#",
            "#......................#",
            "#........M.............#",
            "#......................#",
            "#........b.............#",
            "#^.w...................#",
            "#===...................#",
            "#......................#",
            "#.....o.g..............#",
            "#....#####.............#",
            "#...................L..#",
            "#................b.....#",
            "#..........===.........#",
            "#......................#",
            "#......................#",
            "#.................w....#",
            "#................===...#",
            "#..b...................#",
            "#......................#",
            "#.......M..............#",
            "#......................#",
            "#^.......b.............#",
            "#####..................#",
            "#...........L..........#",
            "#......................#",
            "#......w...............#",
            "#.....====.............#",
            "#..................b...#",
            "#......................#",
            "#............===.......#",
            "#......................#",
            "#....................^.#",
            "#.................####.#",
            "#......................#",
            "#......................#",
            "#........M.............#",
            "#......................#",
            "#.......b............L.#",
            "#..w...................#",
            "#.====.................#",
            "#......................#",
            "#........o.............#",
            "#.......###............#",
            "#......................#",
            "#...................b..#",
            "#.............===......#",
            "#......................#",
            "#......................#",
            "#.....................^#",
            "#...................===#",
            "#..........b...........#",
            "#...............w......#",
            "#.L............####....#",
            "#......................#",
            "#......................#",
            "#.......=====..........#",
            "#......................#",
            "#.P.w.o.......^^.......#",
            "########################",
        };

        private static Sprite _square, _circle, _triangle;
        private static Material _particleSoft;
        private static Tile _wallTile;
        private static Material _unlitMaterial;

        [MenuItem("Lunina/Build Prototype Scenes")]
        public static void BuildAll()
        {
            EnsureLayers();
            DialogueImporter.ImportAll();
            CharacterArtImporter.ImportAll();
            AudioAssetImporter.ImportAll();
            CreatePlaceholderArt();
            CreateAppIcon();
            Directory.CreateDirectory(SceneFolder);

            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(BuildMainMenu(), true), // index 0: the game starts here
                new EditorBuildSettingsScene(BuildBankHeist(), true),
                new EditorBuildSettingsScene(BuildAlleys(), true),
                new EditorBuildSettingsScene(BuildDungeon(), true),
                new EditorBuildSettingsScene(BuildStairs(), true),
                new EditorBuildSettingsScene(BuildMountOlympus(), true),
                new EditorBuildSettingsScene(BuildCourtyards(), true),
                new EditorBuildSettingsScene(BuildStreet(), true),
                new EditorBuildSettingsScene(BuildStreet(true), true),
                new EditorBuildSettingsScene(BuildLowerArchive(), true),
                new EditorBuildSettingsScene(BuildLastShift(), true),
            };
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();

            if (!Application.isBatchMode) EditorSceneManager.OpenScene(scenes[0].path);
            Debug.Log("[PrototypeSceneBuilder] Built MainMenu, BankHeist, Alleys, Dungeon, Stairs, MountOlympus. Open MainMenu and press Play.");
        }

        // =====================================================================
        // Main menu: the hero, and the Keeper looming behind him
        // =====================================================================

        private static string BuildMainMenu()
        {
            var scene = NewScene();
            var cam = CreateCamera(new Color(0.05f, 0.015f, 0.02f), 5f, follow: false);
            cam.transform.position = new Vector3(0f, 0f, -10f);
            CreateLight("Global Light 2D", null, Light2D.LightType.Global, new Color(0.8f, 0.55f, 0.55f), 0.3f, 0f);

            CreateSprite("Floor", null, _circle, new Color(0.12f, 0.06f, 0.07f), new Vector2(-2.6f, -3.4f), new Vector2(9f, 2f), -10);

            // The Keeper, big and dim, behind the hero; faint red glow.
            var keeper = new GameObject("Menu Keeper");
            keeper.transform.position = new Vector2(-1.5f, -0.2f);
            var keeperArt = CharacterArtImporter.Load("Keeper");
            var keeperVisual = keeperArt != null
                ? CreateSprite("Visual", keeper.transform, keeperArt, new Color(0.75f, 0.7f, 0.7f), keeper.transform.position, Vector2.one * 4.4f, 5)
                : CreateSprite("Visual", keeper.transform, _triangle, Bone, keeper.transform.position, new Vector2(2.2f, 4.2f), 5);
            keeperVisual.AddComponent<IdleSway>().Configure(0.06f, 0.02f, 2.5f, 0.6f);
            CreateLight("Keeper Glow", keeper.transform, Light2D.LightType.Point, new Color(1f, 0.1f, 0.08f), 1.4f, 4f);
            // The hero in front.
            var heroArt = CharacterArtImporter.Load("Hero");
            var hero = heroArt != null
                ? CreateSprite("Menu Hero", null, heroArt, Color.white, new Vector2(-3.3f, -1.9f), Vector2.one * 2.3f, 10)
                : CreateSprite("Menu Hero", null, _circle, new Color(0.95f, 0.3f, 0.35f), new Vector2(-3.3f, -1.9f), Vector2.one * 1.6f, 10);
            hero.AddComponent<IdleSway>().Configure(0.04f, 0.015f, 1f, 1.4f);
            CreateLight("Hero Light", hero.transform, Light2D.LightType.Point, new Color(1f, 0.85f, 0.65f), 1.1f, 3f);

            CreateEmbers("Embers", new Vector2(0f, -1f), new Vector2(20f, 10f), 10f);

            new GameObject("Main Menu").AddComponent<MainMenuController>();

            return SaveScene(scene, SceneNames.MainMenu);
        }

        // =====================================================================
        // Mission 1: Bank heist (top-down stealth)
        // =====================================================================

        private static string BuildBankHeist()
        {
            var scene = NewScene();
            CreateCamera(new Color(0.06f, 0.07f, 0.09f), 6.5f, follow: true);
            CreateLight("Global Light 2D", null, Light2D.LightType.Global, new Color(0.8f, 0.85f, 1f), 0.85f, 0f);

            var level = BuildTopDownLevel(BankMap, new Color(0.17f, 0.2f, 0.24f), new Color(0.32f, 0.36f, 0.42f));

            var objective = new GameObject("Objective").AddComponent<ObjectiveTracker>();
            objective.Configure("Добыча", 5, "Беги к служебному выходу!");

            var player = CreateTopDownPlayer(level.Marker('P'));

            foreach (var p in level.All('L')) CreateCollectible("наличные", "cash", 1, p, Sodium).GetComponent<Collectible>()
                .ConfigureFeedback(Sfx.Coin, "+1000 руб.", Sodium);

            // Vault: a solid door that blocks movement and sight until cracked.
            var vaultLoot = new List<GameObject>();
            foreach (var p in level.All('v')) vaultLoot.Add(CreateCollectible("золото", "gold", 1, p, new Color(1f, 0.85f, 0.2f)));
            var door = CreateSprite("Vault Door", null, _square, new Color(0.55f, 0.58f, 0.62f), level.Marker('V'), Vector2.one, 2);
            door.layer = EnvironmentLayer;
            var doorCollider = door.AddComponent<BoxCollider2D>();
            door.AddComponent<Vault>().Configure(doorCollider, door.GetComponent<SpriteRenderer>(), vaultLoot.ToArray());
            CreateSprite("Vault Dial", door.transform, _circle, new Color(0.25f, 0.27f, 0.3f), level.Marker('V'), Vector2.one * 0.5f, 3);

            CreateExit("Service Door", level.All('E'), MissionId.BankHeist, objective, "Без денег уходить нельзя. Это неприлично.", Teal);

            var guardDb = LoadDialogue("guard");
            CreateEnemy("Guard", level.Cell(17, 2), "Guard", 1.5f, artFacesRight: false,
                new Color(0.3f, 0.4f, 0.75f), _circle, Vector2.one * 0.8f, guardDb,
                new[] { level.Cell(17, 2), level.Cell(26, 2), level.Cell(26, 8), level.Cell(17, 8) },
                null, "Боец ГБР надевает на тебя наручники. Вокруг воют сирены.", baseGlow: 0f);

            return SaveScene(scene, SceneNames.BankHeist);
        }

        // =====================================================================
        // Dungeon (top-down stealth vs. the Keeper)
        // =====================================================================

        private static void LoadLevelArt()
        {
            _square = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/Square.png");
            _circle = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/Circle.png");
            _triangle = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/Triangle.png");
            _wallTile = AssetDatabase.LoadAssetAtPath<Tile>(ArtFolder + "/WallTile.asset");
            _particleSoft = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Vfx/ParticleSoft.mat");
            _unlitMaterial = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/VisionCone.mat");
        }

        public static void BuildDungeonRevision()
        {
            LoadLevelArt();
            BuildDungeon();
            AssetDatabase.SaveAssets();
            PracticeBuild.Build();
        }

        private static string BuildDungeon()
        {
            var scene = NewScene();
            CreateCamera(new Color(0.02f, 0.015f, 0.025f), 5.5f, follow: true);
            CreateLight("Global Light 2D", null, Light2D.LightType.Global, new Color(0.65f, 0.5f, 0.36f), 0.12f, 0f);

            var level = BuildTopDownLevel(DungeonMap, new Color(0.16f, 0.135f, 0.12f), new Color(0.26f, 0.2f, 0.22f));

            var objective = new GameObject("Objective").AddComponent<ObjectiveTracker>();
            objective.Configure("Ключ", 1, "Найди лестницу");

            var player = CreateTopDownPlayer(level.Marker('P'));
            CreateLight("Player Light", player.transform, Light2D.LightType.Point, new Color(1f, 0.85f, 0.65f), 1.1f, 4.5f);

            CreateCollectible("ржавый ключ", "key", 1, level.Marker('K'), new Color(1f, 0.77f, 0.36f)).GetComponent<Collectible>()
                .ConfigureFeedback(Sfx.KeyPickup, "КЛЮЧ", new Color(1f, 0.77f, 0.36f));
            CreateLight("Key Glint", null, Light2D.LightType.Point, new Color(1f, 0.77f, 0.36f), 0.8f, 1.5f).transform.position = level.Marker('K');

            // Cell bars (solid, rattled by the Keeper) and their interaction points.
            var bars = new Dictionary<int, Transform>();
            foreach (var p in level.All('|'))
            {
                var go = CreateSprite("Cell Bars", null, _square, new Color(0.45f, 0.3f, 0.25f), p, new Vector2(1f, 0.35f), 2);
                go.layer = EnvironmentLayer;
                go.AddComponent<BoxCollider2D>();
                bars[Mathf.RoundToInt(p.x)] = go.transform;
            }
            foreach (var p in level.All('f'))
                CreateSprite("Something In The Cell", null, _triangle, new Color(0.35f, 0.32f, 0.3f), p, new Vector2(0.6f, 1.1f), 1);

            var points = new List<InteractionPoint>();
            foreach (var p in level.All('C'))
            {
                var ip = new GameObject("Interact: Cell").AddComponent<InteractionPoint>();
                ip.transform.position = p;
                bars.TryGetValue(Mathf.RoundToInt(p.x), out var target);
                ip.Configure("interact_cell", target, Vector2.up);
                points.Add(ip);
            }
            var grate = new GameObject("Interact: Grate").AddComponent<InteractionPoint>();
            grate.transform.position = level.Marker('R') + Vector2.up * 0.8f;
            grate.Configure("interact_grate", null, Vector2.down);
            CreateSprite("Grate", null, _square, new Color(0.18f, 0.16f, 0.16f), level.Marker('R'), Vector2.one * 0.9f, -5);
            points.Add(grate);

            CreateEmbers("Hell Embers", new Vector2(17f, -6f), new Vector2(34f, 13f), 6f);

            CreateExit("Stairwell", level.All('X'), MissionId.Dungeon, objective, "Заперто. Где-то здесь должен быть ключ.", Bone);

            // The Keeper: tall, pale, faintly glowing red. Ping-pong patrol through the whole dungeon.
            var a = level.Cell(3, 6); var b = level.Cell(16, 6); var c = level.Cell(16, 2); var d = level.Cell(30, 2);
            var e = level.Cell(30, 10); var f = level.Cell(23, 10); var g = level.Cell(23, 6);
            var keeper = CreateEnemy("The Keeper", c, "Keeper", 1.5f, artFacesRight: true,
                Bone, _triangle, new Vector2(0.8f, 1.4f), LoadDialogue("keeper"),
                new[] { a, b, c, d, e, f, g, f, e, d, c, b },
                points.ToArray(), "Хранитель нашёл тебя.", baseGlow: 0.9f);
            var brain = keeper.GetComponent<EnemyAI>();
            SetFloat(brain, "patrolSpeed", 3.6f);
            SetFloat(brain, "searchSpeed", 5.2f);
            SetFloat(brain, "chaseSpeed", 9.2f);
            var keeperVoice = keeper.GetComponent<AudioSource>();
            keeperVoice.rolloffMode = AudioRolloffMode.Linear;
            keeperVoice.minDistance = 11f; // camera sits 10 units away on z
            keeperVoice.maxDistance = 30f;
            keeper.AddComponent<RandomSoundEmitter>().Configure(
                AudioAssetImporter.Find("HUNTERrandomSounds1", "HUNTERrandomSounds2", "HUNTERrandomSounds3"),
                new Vector2(6f, 9f), 1f, keeperVoice, silenceAfterClip: true);

            // Ambience: "in hell", roughly every 15 seconds anywhere in the dungeon.
            var ambience = new GameObject("Ambience: In Hell");
            var ambienceSource = ambience.AddComponent<AudioSource>();
            ambienceSource.playOnAwake = false;
            ambienceSource.spatialBlend = 0f;
            ambience.AddComponent<RandomSoundEmitter>().Configure(AudioAssetImporter.Find("inhell"), new Vector2(12f, 18f), 0.8f, ambienceSource,
                volumeGroup: AudioCategory.Ambience);
            SetFloat(keeper.GetComponent<EnemyPerception>(), "viewDistance", 6f);
            SetFloat(keeper.GetComponent<EnemyPerception>(), "hearingMultiplier", 1.3f);

            return SaveScene(scene, SceneNames.Dungeon);
        }

        // =====================================================================
        // Intermediate level A: rainy back alleys (top-down stealth + searchlights)
        // =====================================================================

        private static string BuildAlleys()
        {
            var scene = NewScene();
            var cam = CreateCamera(new Color(0.03f, 0.035f, 0.05f), 6.5f, follow: true);
            CreateLight("Global Light 2D", null, Light2D.LightType.Global, new Color(0.6f, 0.7f, 1f), 0.62f, 0f);

            var level = BuildTopDownLevel(AlleysMap, new Color(0.17f, 0.18f, 0.23f), new Color(0.36f, 0.25f, 0.27f));

            var objective = new GameObject("Objective").AddComponent<ObjectiveTracker>();
            objective.Configure("Мешки", 3, "В фургон!");

            CreateTopDownPlayer(level.Marker('P'));

            foreach (var p in level.All('B'))
                CreateCollectible("мешок денег", "bag", 1, p, new Color(0.45f, 0.75f, 0.35f)).GetComponent<Collectible>()
                    .ConfigureFeedback(Sfx.Coin, "+1 МЕШОК", new Color(0.55f, 0.9f, 0.45f));

            // Crates: solid wall tiles (so guards path around them), drawn as wooden boxes.
            foreach (var p in level.All('c'))
            {
                CreateSprite("Crate", null, _square, new Color(0.42f, 0.3f, 0.2f), p, Vector2.one * 0.92f, 1);
                CreateSprite("Crate Lid", null, _square, new Color(0.52f, 0.38f, 0.25f), p, new Vector2(0.92f, 0.2f), 2);
            }

            // Puddles: noisy to walk through, shimmering under the rain.
            foreach (var p in level.All('w'))
            {
                // Jittered size and position, so neighbouring cells merge into one irregular puddle.
                var jitter = new Vector2(UnityEngine.Random.Range(-0.15f, 0.15f), UnityEngine.Random.Range(-0.15f, 0.15f));
                var puddle = CreateSprite("Puddle", null, _circle, new Color(0.4f, 0.55f, 0.8f, 0.14f), p + jitter,
                    new Vector2(UnityEngine.Random.Range(1.05f, 1.45f), UnityEngine.Random.Range(0.95f, 1.3f)), -9);
                CreateSprite("Glint", puddle.transform, _circle, new Color(0.8f, 0.9f, 1f, 0.12f), p + jitter + new Vector2(-0.2f, 0.15f),
                    new Vector2(0.35f, 0.12f), -8);
                puddle.AddComponent<IdleSway>().Configure(0f, 0.03f, 0f, UnityEngine.Random.Range(0.8f, 1.4f));
                var col = puddle.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.32f;
                puddle.AddComponent<Puddle>();
            }

            foreach (var p in level.All('L'))
            {
                CreateSprite("Lamp", null, _circle, new Color(1f, 0.85f, 0.5f), p, Vector2.one * 0.3f, 4);
                CreateLight("Street Lamp", null, Light2D.LightType.Point, new Color(1f, 0.78f, 0.45f), 1.1f, 3.5f).transform.position = p;
            }

            // The van, its blue/red lights already flashing on the wet walls.
            var exitCenter = Vector2.zero;
            var exitCount = 0;
            foreach (var p in level.All('E')) { exitCenter += p; exitCount++; }
            exitCenter /= Mathf.Max(1, exitCount);
            var van = CreateSprite("Getaway Van", null, _square, new Color(0.85f, 0.85f, 0.88f), exitCenter + Vector2.up * 0.4f, new Vector2(3f, 1.4f), 2);
            CreateSprite("Van Window", van.transform, _square, new Color(0.2f, 0.3f, 0.4f), exitCenter + new Vector2(1f, 0.6f), new Vector2(0.8f, 0.5f), 3);
            var exitTrigger = CreateExit("Van Door", level.All('E'), MissionId.Alleys, objective, "Без мешков водитель не откроет. Он принципиальный.", Teal);
            exitTrigger.GetComponent<MissionExitTrigger>().ConfigureExitSound(Sfx.VanDoor);

            var sirenLights = new[]
            {
                CreateLight("Siren Red", null, Light2D.LightType.Point, new Color(1f, 0.1f, 0.1f), 0f, 7f),
                CreateLight("Siren Blue", null, Light2D.LightType.Point, new Color(0.15f, 0.35f, 1f), 0f, 7f),
                CreateLight("Siren Far Red", null, Light2D.LightType.Point, new Color(1f, 0.1f, 0.1f), 0f, 9f),
            };
            sirenLights[0].transform.position = exitCenter + new Vector2(-2f, -1f);
            sirenLights[1].transform.position = exitCenter + new Vector2(1.5f, -1.5f);
            sirenLights[2].transform.position = level.Cell(3, 12);
            new GameObject("Sirens").AddComponent<SirenLight>().Configure(sirenLights, 1.3f);

            // Two guards on patrol.
            var guardDb = LoadDialogue("guard");
            CreateEnemy("Guard A", level.Cell(9, 8), "Guard", 1.5f, artFacesRight: false,
                new Color(0.3f, 0.4f, 0.75f), _circle, Vector2.one * 0.8f, guardDb,
                new[] { level.Cell(9, 8), level.Cell(22, 8), level.Cell(22, 10), level.Cell(9, 10) },
                null, "Боец ГБР поскользнулся на луже, но успел схватить тебя за шиворот.", baseGlow: 0f);
            var guardB = CreateEnemy("Guard B", level.Cell(29, 4), "Guard", 1.5f, artFacesRight: false,
                new Color(0.3f, 0.4f, 0.75f), _circle, Vector2.one * 0.8f, guardDb,
                new[] { level.Cell(29, 4), level.Cell(36, 4), level.Cell(36, 10), level.Cell(27, 11), level.Cell(27, 5) },
                null, "Тебя скрутили в двух шагах от фургона. Водитель сочувственно посигналил.", baseGlow: 0f);
            SetFloat(guardB.GetComponent<EnemyAI>(), "patrolSpeed", 1.9f);

            // Searchlights: fixed eyes that sweep and call the guards.
            CreateSearchlight("Searchlight North", level.Cell(14, 1), -90f, 90f, 0.55f);
            CreateSearchlight("Searchlight South", level.Cell(25, 12), 90f, 100f, 0.45f);
            CreateSearchlight("Searchlight East", level.Cell(38, 9), 180f, 80f, 0.6f);

            // Rain over the camera view, and its sound.
            var rain = new GameObject("Rain");
            rain.transform.SetParent(cam.transform, false);
            rain.transform.localPosition = new Vector3(0f, 0f, 9f);
            ParticlePresets.ConfigureRain(rain.AddComponent<ParticleSystem>(), new Vector2(30f, 15f), _particleSoft);
            CreateAmbience("Ambience: Rain", "amb_rain", 0.55f);

            return SaveScene(scene, SceneNames.Alleys);
        }

        private static string BuildLowerArchive()
        {
            var scene = NewScene();
            CreateCamera(Color.black,5,false);
            new GameObject("Lower archive").AddComponent<LowerArchive>();
            return SaveScene(scene,SceneNames.LowerArchive);
        }

        private static string BuildLastShift()
        {
            var scene = NewScene();
            CreateCamera(Color.black,5,false);
            new GameObject("Последняя смена").AddComponent<LastShift>();
            return SaveScene(scene,SceneNames.LastShift);
        }

        public static void BuildTen()
        {
            var path = BuildLastShift();
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Add(new EditorBuildSettingsScene(path,true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            PracticeBuild.Build();
        }

        public static void BuildApproachRevision()
        {
            LoadLevelArt();
            BuildCourtyards();
            BuildStreet();
            PracticeBuild.Build();
        }

        private static bool ApproachFloor(int x,int row,int end)
        {
            if (x>=end-3) return row>=5 && row<=7;
            if (row<2 || row>10) return false;
            // Concrete planters beside the crossings break sight lines.
            int offset=x-35;
            return !(x<end-5 && offset%7<3 && (row==4 || row==8));
        }

        public static void BuildWatchRevision()
        {
            BuildSixOnly();
            BuildSevenOnly();
            BuildEightOnly();
            PracticeBuild.Build();
        }

        private static Transform Watchman(float x, float y)
        {
            var guard = CreateSprite("ГБР",null,CharacterArtImporter.Load("Guard"),Color.white,
                new Vector2(x,y),Vector2.one*1.55f,11);
            var eyes = guard.AddComponent<EnemyPerception>();
            eyes.enabled = false;
            eyes.ObstacleMask = 1 << 8;
            SetFloat(eyes,"viewAngle",90);
            SetFloat(eyes,"viewDistance",5.7f);
            SetFloat(eyes,"proximityRadius",.62f);
            var cone = new GameObject("Sight");
            cone.transform.SetParent(guard.transform,false);
            cone.AddComponent<VisionConeRenderer>().Perception = eyes;
            var mesh = cone.GetComponent<MeshRenderer>();
            mesh.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/VisionCone.mat");
            mesh.sortingOrder = 3;
            return guard.transform;
        }

        public static void BuildArchiveRevision()
        {
            LoadLevelArt();
            BuildStreet(true);
            PracticeBuild.Build();
        }

        public static void BuildEightOnly() => BuildBankRoute(true);
        public static void BuildSevenOnly() => BuildBankRoute(false);

        private static void BuildBankRoute(bool archive)
        {
            _square = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/Square.png");
            _circle = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/Circle.png");
            _wallTile = AssetDatabase.LoadAssetAtPath<Tile>(ArtFolder + "/WallTile.asset");
            string path = BuildStreet(archive);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Add(new EditorBuildSettingsScene(path,true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
        }

        private static string BuildStreet(bool archive = false)
        {
            var scene = NewScene();
            CreateCamera(Bruise,5.6f,true);
            CreateLight("Street lights",null,Light2D.LightType.Global,Color.white,1f,0f);
            var map = new string[archive ? 34 : 14];
            for(int y=0;y<map.Length;y++)
            {
                var row = new string('#',archive ? 55 : 60).ToCharArray();
                for(int x=1;x<39;x++)
                    if (y>=4 && y<=8 || y>=9 && y<=11 && x>=25 && x<=27) row[x]='.';
                if (!archive)
                    for(int x=35;x<59;x++) row[x]=ApproachFloor(x,y,59) ? '.' : '#';
                if (archive)
                {
                    if (y>=4 && y<=11)
                        for(int x=42;x<=(y<9 ? 52 : 47);x++)
                            if (y>4 || x>=46) row[x]='.';
                    if (y==3) row[31]=row[32]=row[33]='.';
                    if (y>=13 && y<=31)
                    {
                        for(int x=1;x<=32;x++)
                        {
                            // Only the paired offices share a side door.
                            bool partition = x==7 || x==14 || x==20 || x==26;
                            if (y<=16 && partition && !(x==20 && y==15)) continue;
                            if (y>=28 && partition && !(x==14 && y==29)) continue;
                            if ((y==17 || y==27) && !BankArchive.IsOfficeEntrance(x,y==17)) continue;
                            if (y==21 && (x>=4 && x<=7 || x>=19 && x<=20)) continue;
                            if (y==23 && (x>=13 && x<=14 || x>=26 && x<=29)) continue;
                            row[x]='.';
                        }
                    }
                    for(int x=34;x<39;x++) row[x]='#';
                }
                map[y] = new string(row);
            }
            BuildTopDownLevel(map,new Color(.19f,.23f,.28f),new Color(.14f,.16f,.21f));
            const float lane = StreetWatch.Lane;
            GameObject Block(string name,float x,float y,float w,float h,Color tint,int order=1)
                => CreateSprite(name,null,_square,tint,new Vector2(x,y),new Vector2(w,h),order);
            var dark = new Color(.055f,.07f,.11f);
            var gold = new Color(1,.68f,.16f);
            var mint = new Color(.26f,1,.75f);
            var watch = new GameObject("Service street").AddComponent<StreetWatch>();
            watch.Hero = CreateTopDownPlayer(archive ? new Vector2(16,-21.5f) : new Vector2(2.5f,lane)).GetComponent<PlayerTopDownController>();
            for(int x=2;x<(archive ? 34 : 38);x+=2)
            {
                Block("Road paint",x,lane,1,.06f,new Color(.7f,.75f,.8f,.34f),-4);
                if(x<25 || x>28) Block("Kerb",x,-8,1.9f,.14f,x%4==0?gold:dark);
                Block("Kerb",x,-3,1.9f,.14f,x%4==0?gold:dark);
            }
            if (!archive) foreach(float y in new[]{-1.65f,-9.5f})
            for(int x=3;x<34;x+=6)
            {
                if(y < -8 && x==27) continue;
                Block("Van",x,y,5.3f,2.25f,dark);
                Block("Cargo",x-.6f,y,3.8f,2,x%4==1?Teal:Bone,2);
                Block("Cab",x+1.93f,y,1.12f,1.85f,Bruise,2);
                Block("Glass",x+2.11f,y,.46f,1.55f,Teal,3);
                for(int j=-1;j<=1;j+=2)
                {
                    Block("Lamp",x+2.6f,y+j*.71f,.15f,.34f,gold,4);
                    Block("Tail",x-2.56f,y+j*.7f,.18f,.39f,Color.red,4);
                }
                for(int j=0;j<6;j++) Block("Roof",x-2+j*.55f,y,.07f,1.6f,new Color(0,0,0,.2f),3);
            }
            var bin = Block("Bin",7.5f,lane,1,1,Color.white,12);
            watch.Bin=bin.AddComponent<TrashBin>();
            bin.AddComponent<BoxCollider2D>().isTrigger=true;
            var red=new Color(1,.18f,.15f,.25f);
            watch.Patrol=Watchman(15,lane);
            watch.Sentry=Watchman(32,lane);
            watch.Beam=Block("Watch",30.5f,lane,5,5,red).transform;
            watch.Dogs=new SpriteRenderer[2];
            for(int i=0;i<2;i++)
            {
                Vector2 pos = i==0 ? new Vector2(16,-4.5f) : new Vector2(20,-7);
                var dog=CreateSprite("Dog",null,_circle,Color.white,pos,Vector2.one,13);
                watch.Dogs[i]=dog.GetComponent<SpriteRenderer>();
                CreateSprite("Scent",dog.transform,_circle,new Color(1,.66f,.13f,.32f),pos,
                    Vector2.one*StreetWatch.Radius*2,3);
            }
            if(archive)
            {
                var bank = new GameObject("Bank archive").AddComponent<BankArchive>();
                bank.Watch = watch;
                watch.Archive = bank;
                var rooms = new[]{3.5f,10.5f,17.5f,23.5f,29.5f};
                var inks = new[]{Teal,Blood,Bruise,new Color(.46f,.24f,.14f),new Color(.12f,.29f,.31f)};
                for(int wing=0;wing<2;wing++)
                for(int col=0;col<rooms.Length;col++)
                {
                    float x=rooms[col], y=wing==0 ? -13.55f : -29.55f;
                    var tint=inks[(col+wing*2)%inks.Length];
                    Block("Office rug",x,y,4.35f,2.48f,tint,-6);
                    var table=Block("Writing desk",x,y,3.25f,1.22f,dark,1).transform;
                    Block("Brass",x,y-.55f,3.15f,.065f,gold,2).transform.SetParent(table,true);
                    Block("File",x-.97f,y+.05f,.55f,.68f,Bone,2).transform.SetParent(table,true);
                    table.Find("File").rotation=Quaternion.Euler(0,0,9);
                    Block("Stamp",x+.96f,y,.32f,.32f,tint,2).transform.SetParent(table,true);
                    Block("Inkwell",x+.96f,y+.05f,.17f,.17f,gold,3).transform.SetParent(table,true);
                    if (wing==0 && col==0)
                    {
                        bank.CoverTable=table;
                        bank.Hatch=Block("Hatch rim",x,y,1.9f,1.46f,new Color(.39f,.44f,.47f),0).transform;
                        Block("Shaft",x,y,1.66f,1.23f,new Color(.02f,.025f,.04f),1).transform.SetParent(bank.Hatch,true);
                        for(int j=-1;j<=1;j+=2)
                            Block("Rail",x+j*.42f,y,.08f,1.15f,Bone,2).transform.SetParent(bank.Hatch,true);
                        for(int j=-1;j<=1;j++)
                            Block("Rung",x,y+j*.36f,.84f,.08f,gold,3).transform.SetParent(bank.Hatch,true);
                        bank.Hatch.gameObject.SetActive(false);
                    }
                }
                bank.Plates = new Transform[4];
                bank.Sweeps = new Transform[4];
                var desks=new[]{1,1,3,2};
                for(int i=0;i<4;i++)
                {
                    bool north=i%2==0;
                    bank.Plates[i]=Block("Seal "+i,rooms[desks[i]],north ? -13.55f : -29.55f,1,1,Color.white,4).transform;
                    bank.Sweeps[i]=Watchman(i<2 ? 9.5f : 23.5f,north ? -18.5f : -24.5f);
                }
                for(int i=0;i<8;i++)
                {
                    Block("Gilt trim",i*4+2,-21.5f,3.65f,.05f,gold,-5);
                    Block("Pillar",i*4+2,-1.6f,1.3f,2.5f,Bruise);
                    Block("Lamp",i*4+2,-2.5f,.65f,.22f,gold,3);
                }
                Block("Clock surround",32,-5.5f,3.2f,4.65f,dark);
                bank.Clock=Block("Clock lock",32,-5.5f,.85f,.85f,Color.white,3).transform;
                bank.Chamber=new GameObject("Private vault");
                void Inside(GameObject item) => item.transform.SetParent(bank.Chamber.transform,true);
                Inside(Block("Velvet",48,-6,6,3.5f,Blood,-2));
                Inside(Block("Case",48,-6,3.9f,2,dark,1));
                Inside(Block("Trim",48,-6.9f,3.8f,.1f,gold,2));
                bank.Display=Block("Water rifle",48,-6,1,1,Color.white,4).transform;
                Inside(bank.Display.gameObject);
                bank.Desk=Block("Ledger",45,-9,3.6f,1.7f,Bruise).transform;
                Inside(bank.Desk.gameObject);
                Inside(Block("Page",45,-9,1.2f,.93f,Bone,2));
                Inside(Block("Bucket",50.8f,-6,.82f,.88f,Teal,2));
                Inside(Block("Water",50.8f,-5.63f,.96f,.18f,Color.cyan,3));
                return SaveScene(scene,SceneNames.HiddenRoom);
            }
            var courtyardBin=Block("Planter bin",38.7f,lane+1.15f,1,1,Color.white,12);
            watch.CourtyardBin=courtyardBin.AddComponent<TrashBin>();
            courtyardBin.AddComponent<BoxCollider2D>().isTrigger=true;
            watch.Entrance=new[]{Watchman(40.5f,-2),Watchman(53.5f,-9)};
            for(int j=0;j<3;j++)
            {
                float x=36.5f+7*j;
                foreach(float y in new[]{-3.5f,-7.5f})
                {
                    Block("Stone planter",x,y,3,.96f,dark,2);
                    Block("Hedge",x,y,2.72f,.64f,Teal,3);
                }
            }
            for(int j=0;j<2;j++)
            {
                float y=j==0 ? -.68f : -10.32f;
                Block("Bank cornice",47,y,24,.5f,Bruise,2);
                for(int i=0;i<6;i++)
                    Block("Bank lamp",36.5f+4*i,y,.72f,.21f,gold,3);
            }
            Block("Bank vestibule",57.5f,lane,2.85f,3,dark);
            Block("Runner",55,lane,4,2.42f,Blood,-3);
            for(int side=-1;side<=1;side+=2)
            {
                Block("Glass door",58,lane+side*.71f,1.3f,1.32f,Teal,2);
                Block("Handle",57.65f,lane+side*.27f,.19f,.31f,gold,3);
                Block("Column",56.45f,lane+side*1.88f,.84f,.84f,Bone,3);
            }
            Block("Entrance",57,lane,.14f,2.84f,mint,3);
            return SaveScene(scene,SceneNames.ServiceStreet);
        }

        public static void BuildSixOnly()
        {
            _square = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/Square.png");
            _circle = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/Circle.png");
            _wallTile = AssetDatabase.LoadAssetAtPath<Tile>(ArtFolder + "/WallTile.asset");
            var path = BuildCourtyards();
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
        }

        private static string BuildCourtyards()
        {
            var scene = NewScene();
            CreateCamera(Bruise, 5.1f, true);
            CreateLight("Global Light 2D", null, Light2D.LightType.Global, Color.white, 1f, 0f);
            var map = new string[13];
            for (int row = 0; row < map.Length; row++)
            {
                var cells = new string('#', 68).ToCharArray();
                for (int x = 1; x < 67; x++)
                    if (x>=35 ? ApproachFloor(x,row,67) : (row >= 5 && row <= 7) || (row >= 2 && row < 5 && x >= 22 && x <= 24))
                        cells[x] = '.';
                map[row] = new string(cells);
            }
            BuildTopDownLevel(map, new Color(.23f,.24f,.32f), new Color(.23f,.16f,.26f));
            const float lane = CourtyardWatch.Lane;
            var watch = new GameObject("Laundry watch").AddComponent<CourtyardWatch>();
            watch.Hero = CreateTopDownPlayer(new Vector2(2.5f,lane)).GetComponent<PlayerTopDownController>();
            GameObject Block(string name, float x, float y, float w, float h, Color color, int order = 1)
                => CreateSprite(name,null,_square,color,new Vector2(x,y),new Vector2(w,h),order);
            var mint = new Color(.37f,.99f,.76f);
            var dark = new Color(.055f,.055f,.115f);
            var amber = new Color(1,.69f,.29f);
            for (int x=1;x<37;x+=3)
            {
                foreach (float y in new[] {-8.8f,-2f})
                {
                    if (y > -4 && x >= 21 && x <= 25) continue;
                    Block("Window",x,y,1.85f,1.45f,dark);
                    for (int i=-1;i<=1;i++)
                        Block("Glass",x+i*.53f,y,.45f,1.15f,(x+i)%4==0 ? amber : Bruise,2);
                    Block("Sill",x,y-.76f,2,.12f,Teal,3);
                }
            }
            {
                const float x = 7.8f;
                var bin = Block("Paper bin",x,lane+.42f,1,1,Color.white,12);
                bin.AddComponent<TrashBin>();
                var trigger = bin.AddComponent<BoxCollider2D>();
                trigger.isTrigger = true;
                trigger.size = new Vector2(1.2f,1.12f);
            }
            Block("Van",2.5f,-3.25f,3.8f,1.7f,dark,3);
            Block("Van side",2.2f,-3.2f,2.9f,1.35f,Bone,4);
            Block("Windscreen",4,-3.1f,.55f,.92f,Teal,4);
            foreach (float x in new[] {1.4f,3.7f})
                CreateSprite("Tyre",null,_circle,dark,new Vector2(x,-4),Vector2.one*.58f,5);
            Block("Laundry line",13,-3.1f,13,.055f,dark,4);
            for(int i=0;i<9;i++)
                Block("Sheet",7.3f+i*1.4f,-3.47f,1.15f,.74f,i%3==0?Teal:Bone,5);
            for(int i=0;i<3;i++)
            {
                Block("Arrow",23.5f,-5.65f+i*.83f,.10f,.55f,amber);
                for(int j=-1;j<=1;j+=2)
                    Block("Chevron",23.5f+j*.13f,-5.49f+i*.83f,.10f,.4f,amber).transform.rotation=Quaternion.Euler(0,0,j*45);
            }
            Block("Target",23.5f,-2.5f,2.7f,1.3f,new Color(.92f,.56f,.14f,.32f));
            for(int n=0;n<4;n++)
            {
                float x=36.5f+n*7;
                foreach(float y in new[]{-3.5f,-7.5f})
                {
                    Block("Laundry cart",x,y,2.94f,.96f,dark,2);
                    for(int i=-1;i<=1;i++) Block("Linen",x+i*.88f,y,.75f,.7f,i==0?Teal:Bone,3);
                }
                Block("Drain",x+3.5f,lane,.8f,.8f,dark,-2);
                for(int i=-1;i<=1;i++) Block("Grate",x+3.5f+i*.22f,lane,.09f,.8f,Bruise,-1);
            }
            var gateBin=Block("Gate bin",52.5f,lane+.85f,1,1,Color.white,12);
            gateBin.AddComponent<TrashBin>();
            gateBin.AddComponent<BoxCollider2D>().isTrigger=true;
            watch.Crossing=new[]{Watchman(41,-2),Watchman(55,-9)};
            for (int j=-1;j<=1;j+=2) Block("Gate frame",66.1f,lane+j*1.24f,.45f,.45f,mint);
            Block("Gate",66.1f,lane,.22f,2.2f,new Color(.2f,1,.7f,.48f));
            var red = new Color(1,.26f,.14f,.26f);
            watch.Patrol = new[] {Watchman(17,lane)};
            watch.Sentry=Watchman(29,lane);
            watch.Beam=Block("Checkpoint beam",27.5f,lane,5,3,red).transform;
            return SaveScene(scene, SceneNames.Courtyards);
        }

        private static void CreateSearchlight(string name, Vector2 position, float centerAngle, float sweep, float speed)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.layer = EnemyLayer;
            CreateSprite("Lamp Housing", go.transform, _circle, new Color(0.25f, 0.27f, 0.3f), position, Vector2.one * 0.55f, 5);
            CreateSprite("Lens", go.transform, _circle, new Color(1f, 0.95f, 0.75f), position, Vector2.one * 0.28f, 6);

            var perception = go.AddComponent<EnemyPerception>();
            perception.ObstacleMask = 1 << EnvironmentLayer;
            SetFloat(perception, "viewDistance", 7.5f);
            SetFloat(perception, "viewAngle", 28f);
            SetFloat(perception, "proximityRadius", 0f);
            SetFloat(perception, "alertRiseRate", 3f);
            SetFloat(perception, "alertDecayRate", 0.5f);
            SetFloat(perception, "decayDelay", 0.6f);
            SetFloat(perception, "hearingMultiplier", 0f);

            var cone = new GameObject("Vision Cone", typeof(MeshFilter), typeof(MeshRenderer));
            cone.transform.SetParent(go.transform, false);
            var coneRenderer = cone.GetComponent<MeshRenderer>();
            coneRenderer.sharedMaterial = _unlitMaterial;
            coneRenderer.sortingOrder = -1;
            cone.AddComponent<VisionConeRenderer>().Perception = perception;

            var beam = CreateLight($"{name} Beam", go.transform, Light2D.LightType.Point, new Color(1f, 0.95f, 0.75f), 1.2f, 8f);
            beam.pointLightInnerAngle = 18f;
            beam.pointLightOuterAngle = 34f;
            go.AddComponent<Searchlight>().Configure(centerAngle, sweep, speed, beam);
        }

        // =====================================================================
        // Intermediate level B: the whispering staircase (vertical platforming)
        // =====================================================================

        public static void BuildCinemaRevision()
        {
            LoadLevelArt();
            BuildStairs();
            BuildMountOlympus();
            AssetDatabase.SaveAssets();
            PracticeBuild.Build();
        }

        public static void BuildStairsRevision()
        {
            LoadLevelArt();
            BuildStairs();
            AssetDatabase.SaveAssets();
            PracticeBuild.Build();
        }

        private static string BuildStairs()
        {
            var scene = NewScene();
            var cam = CreateCamera(new Color(0.06f, 0.05f, 0.09f), 7f, follow: true);
            var rig = cam.GetComponent<CameraRig2D>();
            SetBool(rig, "useBounds", true);
            Set(rig, "bounds", p => p.rectValue = new Rect(12f, 7-StairsMap.Length, 0f, StairsMap.Length-14)); // locked to the shaft's centre line
            CreateLight("Global Light 2D", null, Light2D.LightType.Global, new Color(0.75f, 0.7f, 0.95f), 0.55f, 0f);

            var map = StairsMap;
            Vector2 Cell(int col, int row) => new Vector2(col + 0.5f, -row + 0.5f);

            // Backdrop: the stairwell's far wall with huge faint shards, getting warmer towards the top.
            CreateSprite("Shaft Wall", null, _square, new Color(0.1f, 0.08f, 0.13f), new Vector2(12f, 1f-map.Length*.5f), new Vector2(24f, map.Length), -30);
            for (var i = 0; i < map.Length/5; i++)
            {
                var y = 4f-map.Length + i*5f;
                var tint = Color.Lerp(new Color(0.14f, 0.11f, 0.2f), new Color(0.3f, 0.16f, 0.18f), i*5f/map.Length);
                CreateSprite("Shard", null, _triangle, tint, new Vector2(i % 2 == 0 ? 5f : 19f, y), new Vector2(6f, 9f), -29)
                    .transform.rotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 12f : -15f);
            }

            var grid = new GameObject("Grid", typeof(Grid));
            var wallsGo = new GameObject("Steps", typeof(Tilemap), typeof(TilemapRenderer));
            wallsGo.transform.SetParent(grid.transform, false);
            wallsGo.layer = EnvironmentLayer;
            var walls = wallsGo.GetComponent<Tilemap>();
            walls.color = new Color(0.42f, 0.36f, 0.4f);

            var objective = new GameObject("Objective").AddComponent<ObjectiveTracker>();
            objective.Configure("Монеты курса", 5, "Наверх, к двери!");

            var exitCells = new List<Vector2>();
            var whispers = new[]
            {
                "КУРС: 97,3 руб.", "КУРС: 98,1 руб.", "КУРС ПАДАЕТ", "ТЫ ПОДНИМАЕШЬСЯ", "КУРС: 12 руб. ЗА ГОЛУБЯ",
                "СТУПЕНЬКА №404 НЕ НАЙДЕНА", "КУРС: ДА", "ПСС... КУПИ ГОРУ",
            };
            var whisperIndex = 0;
            Vector2 start = Cell(2, map.Length - 2);

            for (var row = 0; row < map.Length; row++)
            for (var col = 0; col < map[row].Length; col++)
            {
                var ch = map[row][col];
                var p = Cell(col, row);
                switch (ch)
                {
                    case '#': walls.SetTile(new Vector3Int(col, -row, 0), _wallTile); break;
                    case '=': CreateOneWayLedge(p); break;
                    case '^': CreateSpikes(p); break;
                    case 'o':
                    {
                        var coin = CreateCollectible("монета курса", "coin", 1, p, new Color(1f, 0.8f, 0.25f)).GetComponent<Collectible>();
                        coin.ConfigureFeedback(Sfx.Coin, "+1 КУРС", new Color(1f, 0.85f, 0.3f));
                        coin.CollectOnTouch(map[row].Contains("g")); // no Interactor in the platformer: run through coins
                        CreateLight("Coin Glint", null, Light2D.LightType.Point, new Color(1f, 0.8f, 0.3f), 0.7f, 1.4f).transform.position = p;
                        break;
                    }
                    case 'M':
                        CreateMovingLedge(p, col < 12 ? new Vector2(col == 9 ? 6f : 7f, 0f) : new Vector2(-6f, 0f));
                        break;
                    case 'b': CreateBrick(p, FloorBelow(map, col, row)); break;
                    case 'w':
                    {
                        var zone = new GameObject("Whispering Step");
                        zone.transform.position = p;
                        var box = zone.AddComponent<BoxCollider2D>();
                        box.isTrigger = true;
                        box.size = new Vector2(2f, 1.5f);
                        zone.AddComponent<WhisperZone>().Configure(new[] { whispers[whisperIndex++ % whispers.Length], whispers[whisperIndex++ % whispers.Length] });
                        break;
                    }
                    case 'g': CreatePigeon(p); break;
                    case 'L':
                        CreateSprite("Candle", null, _triangle, new Color(1f, 0.85f, 0.55f), p, new Vector2(0.2f, 0.4f), 4);
                        CreateLight("Candle Light", null, Light2D.LightType.Point, new Color(1f, 0.7f, 0.4f), 1.2f, 4.5f).transform.position = p;
                        break;
                    case 'X': exitCells.Add(p); break;
                    case 'P': start = p; break;
                }
            }

            var tileCollider = wallsGo.AddComponent<TilemapCollider2D>();
            tileCollider.usedByComposite = true;
            wallsGo.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            wallsGo.AddComponent<CompositeCollider2D>().geometryType = CompositeCollider2D.GeometryType.Polygons;

            // The door at the top: an arch over the exit zone that glows once enough coins are found.
            var door = CreateExit("Top Door", exitCells, MissionId.Stairs, objective, "Дверь шепчет: «Сначала курс, потом вход».", Bone);
            var doorCenter = door.GetComponent<SpriteRenderer>().bounds.center;
            CreateSprite("Door Arch", null, _triangle, new Color(0.55f, 0.45f, 0.5f), (Vector2)doorCenter + Vector2.up * 1.4f, new Vector2(3.6f, 1.2f), -8);

            var player = CreatePlatformerPlayer(start, "Лестница решила, что ты лишняя ступенька.");
            player.GetComponent<Health>().Configure(Team.Player, 1, 0f);
            SetFloat(player.GetComponent<PlatformerController2D>(), "jumpVelocity", 15f);
            CreateLight("Player Light", player.transform, Light2D.LightType.Point, new Color(1f, 0.85f, 0.7f), 0.9f, 5f);

            CreateEmbers("Dust Motes", new Vector2(12f, 1f-map.Length*.5f), new Vector2(22f, map.Length-2), 12f);
            CreateAmbience("Ambience: Wind", "amb_wind", 0.5f);
            return SaveScene(scene, SceneNames.Stairs);
        }

        /// <summary>Y of the top of the first solid or ledge tile below (col, row), in world units.</summary>
        private static float FloorBelow(string[] map, int col, int row)
        {
            for (var r = row + 1; r < map.Length; r++)
            {
                var ch = map[r][col];
                if (ch == '#' || ch == '=') return -r + 1f;
            }
            return -map.Length + 1f;
        }

        private static void CreateOneWayLedge(Vector2 position)
        {
            var go = CreateSprite("Ledge", null, _square, new Color(0.62f, 0.52f, 0.5f), position + Vector2.up * 0.35f, new Vector2(1f, 0.3f), 0);
            go.layer = EnvironmentLayer;
            var col = go.AddComponent<BoxCollider2D>();
            col.usedByEffector = true;
            var effector = go.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
        }

        private static void CreateSpikes(Vector2 position)
        {
            var go = new GameObject("Spikes");
            go.transform.position = position + Vector2.down * 0.25f;
            for (var i = -1; i <= 1; i++)
                CreateSprite("Spike", go.transform, _triangle, new Color(0.75f, 0.72f, 0.7f), (Vector2)go.transform.position + new Vector2(i * 0.3f, 0f), new Vector2(0.3f, 0.5f), 3);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.85f, 0.4f);
            go.AddComponent<Spikes>();
            CreateLight("Spike Glint", go.transform, Light2D.LightType.Point, new Color(1f, 0.2f, 0.15f), 0.5f, 1.2f);
        }

        private static void CreateMovingLedge(Vector2 position, Vector2 travel)
        {
            var go = CreateSprite("Moving Ledge", null, _square, new Color(0.7f, 0.55f, 0.35f), position + Vector2.up * 0.35f, new Vector2(3f, 0.35f), 1);
            go.layer = EnvironmentLayer;
            go.AddComponent<Rigidbody2D>();
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<MovingPlatform>().Configure(travel, Mathf.Abs(travel.x) * 0.8f + 1.5f);
            CreateSprite("Rune", go.transform, _circle, Sodium, position + Vector2.up * 0.35f, new Vector2(0.25f, 0.25f), 2);
        }

        private static void CreateBrick(Vector2 position, float floorY)
        {
            var dropper = new GameObject("Loose Brick");
            dropper.transform.position = position;
            CreateSprite("Crack", dropper.transform, _square, new Color(0.2f, 0.15f, 0.15f), position + Vector2.up * 0.45f, new Vector2(1f, 0.15f), -5);
            var brick = CreateHazard("Brick", dropper.transform, _square, new Vector2(0.9f, 0.5f), new Color(0.55f, 0.32f, 0.26f), 1, 5);
            brick.transform.position = position;
            brick.GetComponent<DamageZone>().Active = false;
            var warning = CreateSprite("Warning", dropper.transform, _square, new Color(1f, 0.12f, 0.1f, 0.6f), new Vector2(position.x, floorY), new Vector2(1.1f, 0.12f), 4);
            dropper.AddComponent<BrickDropper>().Configure(brick.transform, brick.GetComponent<DamageZone>(), warning.GetComponent<SpriteRenderer>(), floorY);
        }

        private static void CreatePigeon(Vector2 position)
        {
            var pigeon = new GameObject("Pigeon In A Tie");
            pigeon.transform.position = position;
            var body = CreateSprite("Body", pigeon.transform, _circle, new Color(0.6f, 0.62f, 0.7f), position, new Vector2(0.7f, 0.55f), 6);
            CreateSprite("Head", body.transform, _circle, new Color(0.5f, 0.52f, 0.62f), position + new Vector2(0.25f, 0.3f), Vector2.one * 0.32f, 7);
            CreateSprite("Tie", body.transform, _triangle, Blood, position + new Vector2(0.18f, -0.05f), new Vector2(0.14f, 0.3f), 8)
                .transform.rotation = Quaternion.Euler(0f, 0f, 180f);
            body.AddComponent<IdleSway>().Configure(0.04f, 0.03f, 4f, 2.2f);
            var zone = pigeon.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.size = new Vector2(3f, 2f);
            pigeon.AddComponent<WhisperZone>().Configure(new[] { "«Я ТОЖЕ БЫЛ ЛЕСТНИЦЕЙ»", "«КУРЛЫК. КУРС ВЫРОС»" });
        }

        private static void CreateAmbience(string name, string clipName, float volume)
        {
            var go = new GameObject(name);
            go.AddComponent<AudioSource>();
            var clips = AudioAssetImporter.Find(clipName);
            if (clips.Length == 0) Debug.LogWarning($"[PrototypeSceneBuilder] Ambience clip '{clipName}' missing.");
            go.AddComponent<AmbienceLoop>().Configure(clips.Length > 0 ? clips[0] : null, volume);
        }

        // =====================================================================
        // Mission 2: Mount Olympus boss fight (platformer)
        // =====================================================================

        private static string BuildMountOlympus()
        {
            var scene = NewScene();
            var cam = CreateCamera(new Color(0.33f, 0.27f, 0.4f), 9f, follow: false);
            cam.transform.position = new Vector3(0f, 0f, -10f);
            CreateLight("Global Light 2D", null, Light2D.LightType.Global, new Color(1f, 0.9f, 0.85f), 1f, 0f);

            const float groundY = -6f;

            // Backdrop: moon, distant peaks.
            CreateSprite("Moon", null, _circle, Bone, new Vector2(-9f, 5f), Vector2.one * 5f, -30);
            CreateSprite("Peak Far", null, _triangle, new Color(0.25f, 0.2f, 0.32f), new Vector2(-12f, -2f), new Vector2(14f, 12f), -25);
            CreateSprite("Peak Near", null, _triangle, new Color(0.2f, 0.16f, 0.26f), new Vector2(-2f, -3f), new Vector2(18f, 10f), -24);

            // Arena geometry.
            CreateSolid("Summit", new Vector2(-2f, groundY - 1.5f), new Vector2(36f, 3f), new Color(0.85f, 0.85f, 0.9f), 0);
            void Step(string name, float x, float y, float width)
            {
                var go = CreateSolid(name, new Vector2(x,y), new Vector2(width,.45f), new Color(.7f,.7f,.78f), 0);
                go.GetComponent<BoxCollider2D>().usedByEffector = true;
                var platform = go.AddComponent<PlatformEffector2D>();
                platform.useOneWay = true;
                platform.surfaceArc = 160;
            }
            Step("Ledge A", -9, -4.1f, 5);
            Step("Ledge B", -1, -4.1f, 5);
            Step("Ledge C", -5, -1.95f, 4.3f);
            CreateSolid("Wall L", new Vector2(-16.5f, 0f), new Vector2(1f, 30f), Color.clear, 0);
            CreateSolid("Wall R", new Vector2(12f, 0f), new Vector2(1f, 30f), Color.clear, 0);

            // Player.
            var player = CreatePlatformerPlayer(new Vector2(-11f, groundY + 0.5f), "Гора забирает ещё одного вора.");
            var melee = player.AddComponent<PlayerMeleeAttack>();
            var fistArt = CharacterArtImporter.Load("Hit");
            var slash = fistArt != null
                ? CreateSprite("Fist", null, fistArt, Color.white, Vector2.zero, Vector2.one, 12)
                : CreateSprite("Slash", null, _triangle, Bone, Vector2.zero, new Vector2(1.6f, 1.2f), 12);
            // The fist drawing points to the upper right (45 deg); the placeholder triangle points up (90 deg).
            melee.ConfigureVisual(slash.GetComponent<SpriteRenderer>(), fistArt != null ? 45f : 90f, fistArt != null ? 1.1f : 1.4f);
            slash.GetComponent<SpriteRenderer>().enabled = false;

            // The Colossus. Root stays unscaled (beam placement relies on that); parts are scaled children.
            var boss = new GameObject("The Colossus");
            boss.layer = EnemyLayer;
            var bossHealth = boss.AddComponent<Health>();
            bossHealth.Configure(Team.Enemy, 48, 0.15f); // a bit less than the original 60
            var phase1Tint = new Color(0.38f, 0.33f, 0.45f);

            var bodyRoot = new GameObject("Body").transform;
            bodyRoot.SetParent(boss.transform, false);

            // Body: the BOSS drawing from perosnalsource if present, otherwise the flat-shaded giant.
            var bossArt = CharacterArtImporter.Load("Boss");
            SpriteRenderer[] bodyTint;
            GameObject eye;
            Color[] phaseTints;
            var limbColor = new Color(0.3f, 0.25f, 0.33f);
            if (bossArt != null)
            {
                const float artHeight = 17f;
                var body = CreateSprite("Body Art", bodyRoot, bossArt, Color.white, new Vector2(16.5f, 0.5f), Vector2.one * artHeight, -5);
                bodyTint = new[] { body.GetComponent<SpriteRenderer>() };
                // The laser eye sits on his face: ~32% from the art's left edge, ~16% from its top.
                var bounds = body.GetComponent<SpriteRenderer>().bounds;
                var face = new Vector2(bounds.min.x + bounds.size.x * 0.325f, bounds.max.y - bounds.size.y * 0.16f);
                eye = CreateSprite("Laser Eye", bodyRoot, _circle, Sodium, face, Vector2.one * 0.8f, -3);
                CreateSprite("Pupil", eye.transform, _circle, Color.black, face + Vector2.left * 0.12f, Vector2.one * 0.3f, -2);
                phaseTints = new[] { Color.white, new Color(1f, 0.82f, 0.8f), new Color(1f, 0.58f, 0.55f) };
                limbColor = new Color(0.45f, 0.38f, 0.3f); // jacket brown
            }
            else
            {
                var torso = CreateSprite("Torso", bodyRoot, _square, phase1Tint, new Vector2(17f, 3f), new Vector2(10f, 20f), -5);
                var head = CreateSprite("Head", bodyRoot, _triangle, phase1Tint, new Vector2(13.5f, 9f), new Vector2(6f, 6f), -4);
                CreateSprite("Shoulder", bodyRoot, _circle, new Color(0.3f, 0.26f, 0.36f), new Vector2(12.5f, 3.5f), new Vector2(5f, 5f), -4);
                eye = CreateSprite("Eye", bodyRoot, _circle, Sodium, new Vector2(12.2f, 8.2f), Vector2.one * 1.3f, -3);
                CreateSprite("Pupil", eye.transform, _circle, Color.black, new Vector2(12.0f, 8.2f), Vector2.one * 0.5f, -2);
                bodyTint = new[] { torso.GetComponent<SpriteRenderer>(), head.GetComponent<SpriteRenderer>() };
                phaseTints = new[] { phase1Tint, new Color(0.48f, 0.27f, 0.38f), new Color(0.62f, 0.16f, 0.22f) };
            }

            var foot = CreateBossPart("Foot", boss.transform, new Vector2(9.5f, groundY + 1f), new Vector2(4f, 2f), limbColor, 2);
            var hand = CreateBossPart("Hand", boss.transform, new Vector2(9f, 1f), new Vector2(3f, 2f), limbColor * 1.1f, 2);

            var shadow = CreateSprite("Stomp Shadow", boss.transform, _circle, Blood, new Vector2(0f, groundY), new Vector2(4.5f, 0.6f), 1);
            var waves = new[]
            {
                CreateHazard("Shockwave L", boss.transform, _triangle, new Vector2(1.2f, 1f), new Color(1f, 0.55f, 0.4f), 1, 4).GetComponent<DamageZone>(),
                CreateHazard("Shockwave R", boss.transform, _triangle, new Vector2(1.2f, 1f), new Color(1f, 0.55f, 0.4f), 1, 4).GetComponent<DamageZone>(),
            };
            var sightLine = CreateSprite("Beam Sight", boss.transform, _square, Blood, Vector2.zero, Vector2.one, 6);
            var beam = CreateHazard("Beam", boss.transform, _square, Vector2.one, new Color(1f, 0.85f, 0.55f), 2, 7);
            var stripe = CreateSprite("Swipe Warning", boss.transform, _square, Blood, new Vector2(-3f, groundY + 1f), new Vector2(26f, 2f), 0);

            var stomp = boss.AddComponent<StompAttack>();
            stomp.Configure(foot.transform, foot.GetComponent<DamageZone>(), shadow.GetComponent<SpriteRenderer>(), waves);
            SetString(stomp, "displayName", "Топот");

            var beamAttack = boss.AddComponent<BeamAttack>();
            beamAttack.Configure(eye.transform, eye.GetComponent<SpriteRenderer>(), sightLine.GetComponent<SpriteRenderer>(),
                beam.GetComponent<SpriteRenderer>(), beam.GetComponent<DamageZone>());
            SetString(beamAttack, "displayName", "Луч");
            SetFloat(beamAttack, "recoverySeconds", 1.1f);

            var swipe = boss.AddComponent<SwipeAttack>();
            swipe.Configure(hand.transform, hand.GetComponent<DamageZone>(), stripe.GetComponent<SpriteRenderer>());
            SetString(swipe, "displayName", "Взмах");
            SetFloat(swipe, "weight", 1.5f);

            // Random boss phrases during the fight (2D: he fills half the screen anyway).
            var bossVoiceSource = boss.AddComponent<AudioSource>();
            bossVoiceSource.playOnAwake = false;
            bossVoiceSource.spatialBlend = 0f;
            var bossVoice = boss.AddComponent<RandomSoundEmitter>();
            bossVoice.Configure(AudioAssetImporter.Find("BOSSrandom", "BOSSrandom1"), new Vector2(8f, 12f), 1f, bossVoiceSource, silenceAfterClip: true);

            var controller = boss.AddComponent<BossController>();
            controller.Voice = bossVoice;
            controller.Configure("Колосс", new[]
                {
                    new BossPhase { Name = "Гнев стопы", StartsBelowHealth = 1f, Attacks = new BossAttack[] { stomp },
                        IdleSeconds = 1.4f, Speed = 1f, Tint = phaseTints[0] },
                    new BossPhase { Name = "Пылающее око", StartsBelowHealth = 0.66f, Attacks = new BossAttack[] { stomp, beamAttack },
                        IdleSeconds = 1.1f, Speed = 1.1f, Tint = phaseTints[1], Roar = "Я ВИЖУ ТЕБЯ, МАЛЕНЬКИЙ ВОР." },
                    new BossPhase { Name = "Лавина", StartsBelowHealth = 0.33f, Attacks = new BossAttack[] { stomp, beamAttack, swipe },
                        IdleSeconds = 0.8f, Speed = 1.25f, Tint = phaseTints[2], Roar = "ТОГДА ВСЯ ГОРА РУХНЕТ ВМЕСТЕ С ТОБОЙ!" },
                },
                bodyRoot, bodyTint,
                groundY, -14f, 8f);

            boss.AddComponent<BossHealthBar>().Configure(bossHealth, "КОЛОСС ОЛИМПА");
            boss.AddComponent<DamageFeedback>();

            return SaveScene(scene, SceneNames.MountOlympus);
        }

        // =====================================================================
        // Building blocks
        // =====================================================================

        private sealed class TopDownLevel
        {
            public readonly Dictionary<char, List<Vector2>> Markers = new Dictionary<char, List<Vector2>>();

            public Vector2 Cell(int column, int row) => new Vector2(column + 0.5f, -row + 0.5f);

            public Vector2 Marker(char c) => Markers.TryGetValue(c, out var list) && list.Count > 0 ? list[0] : Vector2.zero;

            public IEnumerable<Vector2> All(char c) =>
                Markers.TryGetValue(c, out var list) ? list : (IEnumerable<Vector2>)Array.Empty<Vector2>();
        }

        private static TopDownLevel BuildTopDownLevel(string[] map, Color floorColor, Color wallColor)
        {
            var level = new TopDownLevel();

            var grid = new GameObject("Grid", typeof(Grid));
            var wallsGo = new GameObject("Walls", typeof(Tilemap), typeof(TilemapRenderer));
            wallsGo.transform.SetParent(grid.transform, false);
            wallsGo.layer = EnvironmentLayer;

            var walls = wallsGo.GetComponent<Tilemap>();
            walls.color = wallColor;
            wallsGo.GetComponent<TilemapRenderer>().sortingOrder = 0;

            var width = 0;
            for (var row = 0; row < map.Length; row++)
            {
                width = Mathf.Max(width, map[row].Length);
                for (var col = 0; col < map[row].Length; col++)
                {
                    var ch = map[row][col];
                    if (ch == '#' || ch == 'c') walls.SetTile(new Vector3Int(col, -row, 0), _wallTile); // crates are solid too
                    if (ch == '#') continue;
                    if (ch == '.') continue;

                    if (!level.Markers.TryGetValue(ch, out var list)) level.Markers[ch] = list = new List<Vector2>();
                    list.Add(level.Cell(col, row));
                }
            }

            // One composite collider for all walls: cheap, and gives clean edges for sight raycasts.
            var tileCollider = wallsGo.AddComponent<TilemapCollider2D>();
            tileCollider.usedByComposite = true;
            var body = wallsGo.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            var composite = wallsGo.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            wallsGo.AddComponent<NavGrid2D>();

            var center = new Vector2(width * 0.5f, -map.Length * 0.5f + 1f);
            CreateSprite("Floor", null, _square, floorColor, center, new Vector2(width, map.Length), -10);
            return level;
        }

        /// <summary>
        /// Character = unscaled root (Rigidbody2D, colliders, logic) + "Visual" child. The visual is the imported
        /// drawing from perosnalsource if it exists (scaled to artHeight, flipped to face movement),
        /// otherwise the placeholder shape.
        /// </summary>
        private static (GameObject Root, SpriteRenderer Visual) CreateCharacter(string name, Vector2 position, string artName,
            float artHeight, bool artFacesRight, Sprite fallbackSprite, Color fallbackColor, Vector2 fallbackSize, int order)
        {
            var root = new GameObject(name);
            root.transform.position = position;
            root.AddComponent<Rigidbody2D>();

            var art = CharacterArtImporter.Load(artName);
            var visual = art != null
                ? CreateSprite("Visual", root.transform, art, Color.white, position, Vector2.one * artHeight, order)
                : CreateSprite("Visual", root.transform, fallbackSprite, fallbackColor, position, fallbackSize, order);
            var renderer = visual.GetComponent<SpriteRenderer>();

            if (art != null) root.AddComponent<SpriteFacing2D>().Configure(renderer, artFacesRight);
            return (root, renderer);
        }

        private static GameObject CreatePlatformerPlayer(Vector2 position, string defeatCause)
        {
            var player = CreateCharacter("Player", position, "Hero", 1.2f, true,
                _square, new Color(0.95f, 0.3f, 0.35f), new Vector2(0.8f, 1f), 10).Root;
            player.tag = "Player";
            player.layer = PlayerLayer;
            player.AddComponent<BoxCollider2D>().size = new Vector2(0.8f, 1f);
            player.AddComponent<InputReader>();
            var platformer = player.AddComponent<PlatformerController2D>();
            player.AddComponent<FootstepAudio>();
            SetMask(platformer, "groundMask", 1 << EnvironmentLayer);
            var health = player.AddComponent<Health>();
            health.Configure(Team.Player, 3, 1f);
            var relay = player.AddComponent<PlayerHealthRelay>();
            SetString(relay, "defeatCause", defeatCause);
            var hurtFeedback = player.AddComponent<DamageFeedback>();
            SetBool(hurtFeedback, "hurtVfx", true);
            return player;
        }

        private static GameObject CreateTopDownPlayer(Vector2 position)
        {
            var player = CreateCharacter("Player", position, "Hero", 0.9f, true,
                _circle, new Color(0.95f, 0.3f, 0.35f), Vector2.one * 0.7f, 10).Root;
            player.tag = "Player";
            player.layer = PlayerLayer;
            player.AddComponent<CircleCollider2D>().radius = 0.32f;
            player.AddComponent<InputReader>();
            player.AddComponent<PlayerTopDownController>();
            player.AddComponent<Interactor>();
            player.AddComponent<FootstepAudio>();
            return player;
        }

        private static GameObject CreateEnemy(string name, Vector2 position, string artName, float artHeight, bool artFacesRight,
            Color color, Sprite sprite, Vector2 size, DialogueDatabase dialogue, Vector2[] patrol, InteractionPoint[] points,
            string catchMessage, float baseGlow)
        {
            var character = CreateCharacter(name, position, artName, artHeight, artFacesRight, sprite, color, size, 9);
            var enemy = character.Root;
            enemy.layer = EnemyLayer;
            var col = enemy.AddComponent<CircleCollider2D>();
            col.radius = 0.38f;

            var perception = enemy.AddComponent<EnemyPerception>();
            perception.ObstacleMask = 1 << EnvironmentLayer;

            var audio = enemy.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0.7f;

            var trigger = enemy.AddComponent<DialogueTrigger>();
            trigger.Database = dialogue;

            var waypointRoot = new GameObject($"{name} Patrol").transform;
            var waypoints = new Transform[patrol.Length];
            for (var i = 0; i < patrol.Length; i++)
            {
                var wp = new GameObject($"Waypoint {i}").transform;
                wp.SetParent(waypointRoot, false);
                wp.position = patrol[i];
                waypoints[i] = wp;
            }

            var ai = enemy.AddComponent<EnemyAI>();
            ai.Configure(waypoints, points ?? Array.Empty<InteractionPoint>(), trigger);
            SetString(ai, "catchMessage", catchMessage);

            // Vision cone child (mesh is built in this object's local space; the character root is unscaled).
            var cone = new GameObject("Vision Cone", typeof(MeshFilter), typeof(MeshRenderer));
            cone.transform.SetParent(enemy.transform, false);
            var coneRenderer = cone.GetComponent<MeshRenderer>();
            coneRenderer.sharedMaterial = _unlitMaterial;
            coneRenderer.sortingOrder = -1;
            cone.AddComponent<VisionConeRenderer>().Perception = perception;

            // Red glow: faint ambient for the Keeper, flares up (with a screen shake) when the player is spotted.
            var glow = CreateLight($"{name} Alert Glow", enemy.transform, Light2D.LightType.Point, new Color(1f, 0.1f, 0.08f), baseGlow, 2.6f);
            enemy.AddComponent<EnemyAlertFeedback>().Configure(new[] { character.Visual }, glow, baseGlow);

            return enemy;
        }

        private static void CreateEmbers(string name, Vector2 center, Vector2 area, float rate)
        {
            var go = new GameObject(name);
            go.transform.position = center;
            ParticlePresets.ConfigureEmbers(go.AddComponent<ParticleSystem>(), area, _particleSoft, rate);
        }

        private static GameObject CreateCollectible(string itemName, string objectName, int value, Vector2 position, Color color)
        {
            var go = CreateSprite(objectName, null, _square, color, position, Vector2.one * 0.45f, 3);
            go.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.9f;
            go.AddComponent<Collectible>().Configure(itemName, value);
            return go;
        }

        private static GameObject CreateExit(string name, IEnumerable<Vector2> cells, MissionId mission, ObjectiveTracker objective,
            string lockedMessage, Color color)
        {
            var bounds = new Bounds();
            var first = true;
            foreach (var c in cells)
            {
                if (first) { bounds = new Bounds(c, Vector3.one); first = false; }
                else bounds.Encapsulate(new Bounds(c, Vector3.one));
            }

            var go = CreateSprite(name, null, _square, new Color(color.r, color.g, color.b, 0.35f), bounds.center, bounds.size, -9);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            go.AddComponent<MissionExitTrigger>().Configure(mission, objective, lockedMessage);

            var glow = CreateLight($"{name} Glow", go.transform, Light2D.LightType.Point, color, 0.2f, Mathf.Max(bounds.size.x, bounds.size.y) + 1.5f);
            go.AddComponent<ExitBeacon>().Configure(objective, go.GetComponent<SpriteRenderer>(), glow);
            return go;
        }

        private static GameObject CreateSolid(string name, Vector2 position, Vector2 size, Color color, int order)
        {
            var go = CreateSprite(name, null, _square, color, position, size, order);
            go.layer = EnvironmentLayer;
            go.AddComponent<BoxCollider2D>();
            if (color.a <= 0f) go.GetComponent<SpriteRenderer>().enabled = false;
            return go;
        }

        /// <summary>Boss limb: visible, hittable (hurtbox) and dangerous when its DamageZone is active.</summary>
        private static GameObject CreateBossPart(string name, Transform parent, Vector2 position, Vector2 size, Color color, int damage)
        {
            var go = CreateHazard(name, parent, _square, size, color, damage, 3);
            go.transform.position = position;
            go.AddComponent<BossHurtbox>();
            return go;
        }

        private static GameObject CreateHazard(string name, Transform parent, Sprite sprite, Vector2 size, Color color, int damage, int order)
        {
            var go = CreateSprite(name, parent, sprite, color, Vector2.zero, size, order);
            go.layer = EnemyLayer;
            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            var zone = go.AddComponent<DamageZone>();
            zone.Damage = damage;
            return go;
        }

        private static GameObject CreateSprite(string name, Transform parent, Sprite sprite, Color color, Vector2 position, Vector2 scale, int order)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return go;
        }

        private static Camera CreateCamera(Color background, float size, bool follow)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.position = new Vector3(0f, 0f, -10f);
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = size;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            go.AddComponent<AudioListener>();
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true; // bloom/vignette from PostFxService
            var rig = go.AddComponent<CameraRig2D>();
            SetBool(rig, "followPlayer", follow);
            return cam;
        }

        private static Light2D CreateLight(string name, Transform parent, Light2D.LightType type, Color color, float intensity, float radius)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var light = go.AddComponent<Light2D>();
            light.lightType = type;
            light.color = color;
            light.intensity = intensity;
            if (type == Light2D.LightType.Point)
            {
                light.pointLightOuterRadius = radius;
                light.pointLightInnerRadius = radius * 0.2f;
            }

            // Light every sorting layer (AddComponent from script doesn't always populate this).
            var so = new SerializedObject(light);
            var layers = so.FindProperty("m_ApplyToSortingLayers");
            if (layers != null)
            {
                var all = SortingLayer.layers;
                layers.arraySize = all.Length;
                for (var i = 0; i < all.Length; i++) layers.GetArrayElementAtIndex(i).intValue = all[i].id;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return light;
        }

        private static DialogueDatabase LoadDialogue(string name)
        {
            var db = AssetDatabase.LoadAssetAtPath<DialogueDatabase>($"{DialogueImporter.OutputFolder}/{name}.asset");
            if (db == null) Debug.LogWarning($"[PrototypeSceneBuilder] Dialogue '{name}' missing. Check source/dialogue/{name}.csv.");
            return db;
        }

        private static Scene NewScene() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        private static string SaveScene(Scene scene, string name)
        {
            var path = $"{SceneFolder}/{name}.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        // =====================================================================
        // Project setup: layers and placeholder art
        // =====================================================================

        private static void EnsureLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            layers.GetArrayElementAtIndex(EnvironmentLayer).stringValue = "Environment";
            layers.GetArrayElementAtIndex(PlayerLayer).stringValue = "Player";
            layers.GetArrayElementAtIndex(EnemyLayer).stringValue = "Enemy";
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreatePlaceholderArt()
        {
            Directory.CreateDirectory(ArtFolder);

            _square = MakeSprite("Square", 16, (u, v) => 1f, FilterMode.Point);
            _circle = MakeSprite("Circle", 128, (u, v) =>
            {
                var d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                return Mathf.Clamp01((0.5f - d) * 128f);
            }, FilterMode.Bilinear);
            // Isosceles triangle pointing up: the basic low-poly shard.
            _triangle = MakeSprite("Triangle", 128, (u, v) =>
            {
                var halfWidth = (1f - v) * 0.5f;
                return Mathf.Clamp01((halfWidth - Mathf.Abs(u - 0.5f)) * 128f);
            }, FilterMode.Bilinear);

            // Particle materials in Resources so VfxService can load them in builds.
            Directory.CreateDirectory("Assets/Resources/Vfx");
            _particleSoft = MakeParticleMaterial("Assets/Resources/Vfx/ParticleSoft.mat", _circle.texture);
            MakeParticleMaterial("Assets/Resources/Vfx/ParticleShard.mat", _triangle.texture);

            var tilePath = $"{ArtFolder}/WallTile.asset";
            _wallTile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
            if (_wallTile == null)
            {
                _wallTile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(_wallTile, tilePath);
            }
            _wallTile.sprite = _square;
            _wallTile.colliderType = Tile.ColliderType.Grid;
            EditorUtility.SetDirty(_wallTile);

            var matPath = $"{ArtFolder}/VisionCone.mat";
            _unlitMaterial = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (_unlitMaterial == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
                _unlitMaterial = new Material(shader);
                AssetDatabase.CreateAsset(_unlitMaterial, matPath);
            }

            AssetDatabase.SaveAssets();
        }

        private static Material MakeParticleMaterial(string path, Texture texture)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.mainTexture = texture;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Sprite MakeSprite(string name, int size, Func<float, float, float> alpha, FilterMode filter)
        {
            var path = $"{ArtFolder}/{name}.png";
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var a = alpha((x + 0.5f) / size, (y + 0.5f) / size);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
            tex.SetPixels32(pixels);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = size; // every placeholder is exactly 1x1 world unit
            importer.filterMode = filter;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>
        /// Application icon (taskbar, window, exe) and the boot screen's emblem: the hero's face on a dark red
        /// disc with a glowing ring. Written to Assets/Resources/UI/AppIcon.png and set as the default icon.
        /// </summary>
        private static void CreateAppIcon()
        {
            const int size = 256;
            const string path = "Assets/Resources/UI/AppIcon.png";
            Directory.CreateDirectory(Path.GetDirectoryName(path));

            Texture2D hero = null;
            var heroFile = Directory.Exists(CharacterArtImporter.SourceFolder)
                ? Array.Find(Directory.GetFiles(CharacterArtImporter.SourceFolder, "*.png"),
                    f => Path.GetFileName(f).StartsWith("HERO", StringComparison.OrdinalIgnoreCase))
                : null;
            if (heroFile != null)
            {
                hero = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!hero.LoadImage(File.ReadAllBytes(heroFile))) hero = null;
            }

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            var center = new Vector2(size * 0.5f, size * 0.5f);
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) / (size * 0.5f);
                var disc = Mathf.Clamp01((0.98f - d) * 60f);
                var bg = Color.Lerp(new Color(0.45f, 0.04f, 0.07f), new Color(0.06f, 0.01f, 0.03f), Mathf.Pow(d, 1.4f));
                var ring = Mathf.Exp(-Mathf.Pow((d - 0.86f) / 0.035f, 2f));
                var c = Color.Lerp(bg, new Color(1f, 0.3f, 0.2f), ring * 0.9f);
                c.a = disc;
                pixels[y * size + x] = c;
            }

            if (hero != null)
            {
                // Fit the hero (nearest neighbour, it is pixel art) into the inner 62% of the disc.
                var scale = Mathf.Min(size * 0.62f / hero.width, size * 0.62f / hero.height);
                var w = Mathf.RoundToInt(hero.width * scale);
                var h = Mathf.RoundToInt(hero.height * scale);
                var ox = (size - w) / 2;
                var oy = (size - h) / 2 - 6;
                for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var src = hero.GetPixel(Mathf.Min(hero.width - 1, (int)(x / scale)), Mathf.Min(hero.height - 1, (int)(y / scale)));
                    if (src.a <= 0.05f) continue;
                    var i = (oy + y) * size + ox + x;
                    pixels[i] = Color.Lerp(pixels[i], new Color(src.r, src.g, src.b, 1f), src.a);
                }
                Object.DestroyImmediate(hero);
            }

            tex.SetPixels(pixels);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icon });
            PlayerSettings.productName = "Lunina";
        }

        // =====================================================================
        // SerializedObject helpers for private [SerializeField]s
        // =====================================================================

        private static void SetFloat(Object target, string field, float value) =>
            Set(target, field, p => p.floatValue = value);

        private static void SetBool(Object target, string field, bool value) =>
            Set(target, field, p => p.boolValue = value);

        private static void SetString(Object target, string field, string value) =>
            Set(target, field, p => p.stringValue = value);

        private static void SetMask(Object target, string field, int mask) =>
            Set(target, field, p => p.intValue = mask);

        private static void Set(Object target, string field, Action<SerializedProperty> assign)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[PrototypeSceneBuilder] {target.GetType().Name} has no serialized field '{field}'.");
                return;
            }
            assign(prop);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
