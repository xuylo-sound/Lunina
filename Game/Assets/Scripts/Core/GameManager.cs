using System;
using System.Collections;
using System.Collections.Generic;
using Lunina.Audio;
using Lunina.Core.States;
using Lunina.Dialogue;
using Lunina.UI;
using Lunina.Vfx;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace Lunina.Core
{
    /// <summary>
    /// Persistent root of the game. Owns the active <see cref="GameState"/> and the shared services
    /// states need (fader, dialogue, scene loading). It is created automatically before the first
    /// scene loads, so pressing Play in any mission scene starts that mission directly.
    ///
    /// Flow: MainMenu -> BankHeist -> BankToAlleys -> Alleys -> HeistToDungeon (abrupt cut) -> Dungeon
    /// -> DungeonToStairs -> Stairs -> StairsToMountain -> BossFight -> Victory -> Courtyards -> ServiceStreet -> HiddenRoom -> Reflection -> LowerArchive -> LastShift -> Ending -> MainMenu,
    /// with GameOver looping back to the failed mission. Also owns the settings and pause menus, post-processing
    /// and the persistent EventSystem the menus navigate with.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public const string CompletedKey = "Lunina.Completed";
        public const string MenuThemeKey = "Lunina.MenuOutro";
        public bool Completed => PlayerPrefs.GetInt(CompletedKey, 0) == 1;
        public bool UseMenuOutro => Completed && PlayerPrefs.GetInt(MenuThemeKey, 1) == 1;

        public void SelectMenuTheme(bool outro)
        {
            if (!Completed || Current?.Id != GameStateId.MainMenu) return;
            Audio.PlayTheme(outro);
            PlayerPrefs.SetInt(MenuThemeKey, outro ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void BeginFinale()
        {
            Dialogue.Clear();
            Audio.PlayTheme(outro: true);
            PlayerPrefs.SetInt(CompletedKey, 1);
            PlayerPrefs.Save();
        }

        public const string LineKey = "Lunina.PublicLine";
        public bool PublicLine => PlayerPrefs.GetInt(LineKey, 0) == 1;
        public int StairCoins { get; set; }
        public void SaveLine()
        {
            PlayerPrefs.SetInt(LineKey, StairCoins >= 5 ? 1 : 0);
            PlayerPrefs.Save();
        }

        public ScreenFader Fader { get; private set; }
        public DialogueSystem Dialogue { get; private set; }
        public AudioService Audio { get; private set; }
        public HudUI Hud { get; private set; }
        public SettingsMenu Settings { get; private set; }
        public PauseMenu Pause { get; private set; }
        public GameState Current { get; private set; }
        public bool IsTransitioning => _isTransitioning;

        /// <summary>Mission to restart after GameOver.</summary>
        public GameStateId RetryState { get; set; } = GameStateId.BankHeist;
        public string LastDefeatCause { get; set; }
        /// <summary>When set, the next LoadScene reloads even if that scene is already active.</summary>
        public bool ForceReloadNextScene { get; set; }

        private readonly Dictionary<GameStateId, Func<GameState>> _stateFactory = new Dictionary<GameStateId, Func<GameState>>();
        private DialogueDatabase _narrative;
        private bool _isTransitioning;
        private GameStateId _pendingState = GameStateId.None;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;

            var root = new GameObject("[Systems]");
            DontDestroyOnLoad(root);
            root.AddComponent<GameManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            GameSettings.Load();
            EnsureEventSystem();
            Fader = gameObject.AddComponent<ScreenFader>();
            Dialogue = gameObject.AddComponent<DialogueSystem>();
            Audio = gameObject.AddComponent<AudioService>();
            gameObject.AddComponent<VfxService>();
            gameObject.AddComponent<PostFxService>();
            Hud = gameObject.AddComponent<HudUI>();
            Settings = gameObject.AddComponent<SettingsMenu>();
            Pause = gameObject.AddComponent<PauseMenu>();
            Pause.Configure(this, Settings);
            _narrative = Resources.Load<DialogueDatabase>("Dialogue/narrative");

            SceneManager.sceneLoaded += PixelArt.DressScene;
            RegisterStates();
        }

        private void OnDestroy() => SceneManager.sceneLoaded -= PixelArt.DressScene;

        private void RegisterStates()
        {
            _stateFactory[GameStateId.MainMenu] = () => new MainMenuState(this);
            _stateFactory[GameStateId.BankHeist] = () => new BankHeistState(this);
            _stateFactory[GameStateId.BankToAlleys] = () => new TransitionState(this,
                GameStateId.BankToAlleys, GameStateId.Alleys, SceneNames.Alleys,
                sequence: "seq_alley", abruptCut: false, holdSeconds: 0.5f);
            _stateFactory[GameStateId.Alleys] = () => new AlleysState(this);
            _stateFactory[GameStateId.HeistToDungeon] = () => new TransitionState(this,
                GameStateId.HeistToDungeon, GameStateId.Dungeon, SceneNames.Dungeon,
                sequence: "seq_wake", abruptCut: true, holdSeconds: 2.5f);
            _stateFactory[GameStateId.Dungeon] = () => new DungeonState(this);
            _stateFactory[GameStateId.DungeonToStairs] = () => new TransitionState(this,
                GameStateId.DungeonToStairs, GameStateId.Stairs, SceneNames.Stairs,
                sequence: "seq_stairs", abruptCut: false, holdSeconds: 1f);
            _stateFactory[GameStateId.Stairs] = () => new StairsState(this);
            _stateFactory[GameStateId.StairsToMountain] = () => new TransitionState(this,
                GameStateId.StairsToMountain, GameStateId.BossFight, SceneNames.MountOlympus,
                sequence: "seq_ascend", abruptCut: false, holdSeconds: 1f);
            _stateFactory[GameStateId.HiddenRoom] = () => new BankReturnState(this);
            _stateFactory[GameStateId.ServiceStreet] = () => new StreetState(this);
            _stateFactory[GameStateId.Courtyards] = () => new CourtyardsState(this);
            _stateFactory[GameStateId.BossFight] = () => new BossFightState(this);
            _stateFactory[GameStateId.GameOver] = () => new GameOverState(this);
            _stateFactory[GameStateId.Victory] = () => new VictoryState(this);
            _stateFactory[GameStateId.Reflection] = () => new ReflectionState(this);
            _stateFactory[GameStateId.LowerArchive] = () => new LowerArchiveState(this);
            _stateFactory[GameStateId.LastShift] = () => new LastShiftState(this);
            _stateFactory[GameStateId.Ending] = () => new EndingState(this);
        }

        private void Start()
        {
            // Start in whichever mission scene is open, so each can be tested in isolation.
            var initial = StateForScene(SceneManager.GetActiveScene().name);
            if (initial != GameStateId.None)
            {
                Fader.CutToBlack();
                ChangeState(initial);
            }
        }

        private void Update()
        {
            if (!_isTransitioning) Current?.Tick(Time.deltaTime);
        }

        /// <summary>Requests a state change. Safe to call from inside another state's Enter (it is queued).</summary>
        public void ChangeState(GameStateId id)
        {
            if (!_stateFactory.ContainsKey(id))
            {
                Debug.LogError($"[GameManager] No state registered for {id}");
                return;
            }

            if (_isTransitioning)
            {
                _pendingState = id;
                return;
            }

            StartCoroutine(TransitionRoutine(id));
        }

        private IEnumerator TransitionRoutine(GameStateId id)
        {
            _isTransitioning = true;

            var previous = Current;
            if (previous != null) yield return previous.Exit();

            Current = _stateFactory[id]();
            EventBus.Publish(new GameStateChangedEvent { From = previous?.Id ?? GameStateId.None, To = id });
            yield return Current.Enter();

            _isTransitioning = false;

            if (_pendingState != GameStateId.None)
            {
                var next = _pendingState;
                _pendingState = GameStateId.None;
                ChangeState(next);
            }
        }

        /// <summary>Loads a scene asynchronously. Skips the load if it is already active (unless a reload was forced).</summary>
        public IEnumerator LoadScene(string sceneName)
        {
            var alreadyActive = SceneManager.GetActiveScene().name == sceneName;
            if (alreadyActive && !ForceReloadNextScene) yield break;

            ForceReloadNextScene = false;
            var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (op == null)
            {
                Debug.LogError($"[GameManager] Scene '{sceneName}' is not in Build Settings. Run Lunina > Build Prototype Scenes.");
                yield break;
            }

            Fader.SetLoading(true);
            while (!op.isDone)
            {
                Fader.SetProgress(op.progress / 0.9f);
                yield return null;
            }
            Fader.SetProgress(1f);
            Fader.SetLoading(false);
        }

        /// <summary>One EventSystem for the whole session, so the pause and settings menus work in every scene.</summary>
        private void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.transform.SetParent(transform, false);
            go.AddComponent<InputSystemUIInputModule>(); // default UI actions (mouse, keyboard, gamepad)
        }

        /// <summary>Returns the ordered lines of a narrative sequence (by context) from Resources/Dialogue/narrative.</summary>
        public List<DialogueLine> GetNarrative(string context)
        {
            var lines = new List<DialogueLine>();
            if (_narrative == null || string.IsNullOrEmpty(context)) return lines;

            foreach (var entry in _narrative.Entries)
                if (entry.Context == context) lines.Add(entry.ToLine());
            return lines;
        }

        private static GameStateId StateForScene(string sceneName)
        {
            switch (sceneName)
            {
                case SceneNames.MainMenu: return GameStateId.MainMenu;
                case SceneNames.BankHeist: return GameStateId.BankHeist;
                case SceneNames.Alleys: return GameStateId.Alleys;
                case SceneNames.Dungeon: return GameStateId.Dungeon;
                case SceneNames.Stairs: return GameStateId.Stairs;
                case SceneNames.LastShift: return GameStateId.LastShift;
                case SceneNames.LowerArchive: return GameStateId.LowerArchive;
                case SceneNames.HiddenRoom: return GameStateId.HiddenRoom;
                case SceneNames.ServiceStreet: return GameStateId.ServiceStreet;
                case SceneNames.Courtyards: return GameStateId.Courtyards;
                case SceneNames.MountOlympus: return GameStateId.BossFight;
                default: return GameStateId.None;
            }
        }
    }
}
