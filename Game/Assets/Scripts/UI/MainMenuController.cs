using System.Collections;
using Lunina.Audio;
using Lunina.Core;
using Lunina.Core.States;
using UnityEngine.InputSystem;
using Lunina.Utils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Lunina.UI
{
    /// <summary>Start a new run or revisit a chapter reached on this device.</summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private string title = "LUNINA";
        private static readonly GameStateId[] Chapters = {
            GameStateId.BankHeist, GameStateId.Alleys, GameStateId.Dungeon,
            GameStateId.Stairs, GameStateId.BossFight
        };
        private readonly Button[] _chapters = new Button[Chapters.Length];
        private GameObject _mainPage;
        private GameObject _chaptersPage;
        private Button _playButton;
        private Text _title;
        private RectTransform[] _mainButtons;
        private float _nextGlitch;
        private bool _starting;

        public bool ChaptersOpen => _chaptersPage != null && _chaptersPage.activeSelf;

        private void Awake()
        {
            EnsureEventSystem();
            var canvas = UiFactory.CreateCanvas("MenuCanvas", transform, 200).transform;
            canvas.gameObject.AddComponent<GraphicRaycaster>();

            BuildMainPage(canvas);
            BuildChaptersPage(canvas);
            CloseChapters();
        }

        // ---------- Actions (public so tests and other UI can drive them) ----------

        public void Play()
        {
            if (_starting || !(GameManager.Instance?.Current is MainMenuState menu)) return;
            menu.ShowPrologue = true;
            PlayChapter(1);
        }

        public void PlayChapter(int chapter)
        {
            if (_starting || chapter < 1 || chapter > MissionState.Unlocked) return;
            _starting = true;
            _mainPage.SetActive(false);
            _chaptersPage.SetActive(false);
            if (GameManager.Instance != null) GameManager.Instance.ChangeState(Chapters[chapter - 1]);
        }

        public void OpenSettings()
        {
            var manager = GameManager.Instance;
            if (manager == null || manager.Settings.IsOpen) return;
            _mainPage.SetActive(false);
            manager.Settings.Open(() =>
            {
                if (this == null) return; // menu scene already unloaded
                _mainPage.SetActive(true);
                Select(_playButton);
            });
        }

        public void OpenChapters()
        {
            _mainPage.SetActive(false);
            _chaptersPage.SetActive(true);
            AudioService.PlayCue(Sfx.UiOpen);
            Select(_chapters[MissionState.Unlocked - 1]);
        }

        public void CloseChapters()
        {
            _chaptersPage.SetActive(false);
            _mainPage.SetActive(true);
            Select(_playButton);
        }

        private void Start() => StartCoroutine(SlideIn());

        /// <summary>Buttons slide in from the right one after another, with a whoosh.</summary>
        private IEnumerator SlideIn()
        {
            foreach (var b in _mainButtons) b.anchoredPosition = new Vector2(900f, 0f);
            yield return new WaitForSecondsRealtime(0.5f);
            AudioService.PlayCue(Sfx.WhooshFast, 0.6f);
            for (var t = 0f; t < 1.1f; t += Time.unscaledDeltaTime)
            {
                for (var i = 0; i < _mainButtons.Length; i++)
                {
                    var k = Mathf.Clamp01((t - i * 0.09f) / 0.45f);
                    _mainButtons[i].anchoredPosition = new Vector2(Mathf.LerpUnclamped(900f, 0f, Tween.Evaluate(Ease.OutBack, k)), 0f);
                }
                yield return null;
            }
            foreach (var b in _mainButtons) b.anchoredPosition = Vector2.zero;
        }

        private void Update()
        {
            if (ChaptersOpen && !_starting &&
                (Keyboard.current?.escapeKey.wasPressedThisFrame == true || Gamepad.current?.buttonEast.wasPressedThisFrame == true))
                CloseChapters();
            if (_title == null) return;
            // Slow breathing glow, and every few seconds a horror flicker with a jolt.
            var t = Time.unscaledTime;
            var glitching = t < _nextGlitch + 0.18f && t >= _nextGlitch;
            if (t > _nextGlitch + 0.18f) _nextGlitch = t + Random.Range(3f, 7f);

            var breathe = 0.5f + 0.5f * Mathf.Sin(t * 1.6f);
            var red = Color.Lerp(new Color(0.6f, 0.06f, 0.08f), new Color(0.95f, 0.15f, 0.12f), breathe);
            _title.color = glitching && Random.value < 0.5f ? new Color(0.95f, 0.92f, 0.85f, 0.4f) : red;
            _title.rectTransform.anchoredPosition = glitching ? Random.insideUnitCircle * 12f : Vector2.zero;
            _title.rectTransform.localScale = Vector3.one * (1f + 0.02f * breathe);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- Layout ----------

        private void BuildMainPage(Transform canvas)
        {
            _mainPage = UiFactory.CreateRect("MainPage", canvas, Vector2.zero, Vector2.one).gameObject;
            var page = _mainPage.transform;

            var titleText = UiFactory.CreateText("Title", page, 140, TextAnchor.MiddleCenter, new Color(0.85f, 0.12f, 0.12f),
                new Vector2(0.52f, 0.68f), new Vector2(0.97f, 0.9f));
            titleText.text = title;
            titleText.fontStyle = FontStyle.Bold;
            var glow = titleText.gameObject.AddComponent<Outline>();
            glow.effectColor = new Color(1f, 0.1f, 0.05f, 0.25f);
            glow.effectDistance = new Vector2(4f, -4f);
            _title = titleText;
            var subtitle = UiFactory.CreateText("Subtitle", page, 25, TextAnchor.MiddleCenter,
                new Color(1f, .8f, .57f), new Vector2(.51f,.635f), new Vector2(.98f,.7f));
            subtitle.text = "23:59    /    ОДНА ПРОПУЩЕННАЯ МИНУТА";
            subtitle.resizeTextForBestFit = true;
            subtitle.resizeTextMinSize = 14;
            subtitle.resizeTextMaxSize = 25;

            _playButton = UiFactory.CreateButton("Play", page, "ИГРАТЬ", new Vector2(0.62f, 0.53f), new Vector2(0.87f, 0.62f), Play, clickSound: Sfx.UiStart);
            var settings = UiFactory.CreateButton("Settings", page, "НАСТРОЙКИ", new Vector2(0.62f, 0.42f), new Vector2(0.87f, 0.51f), OpenSettings);
            var chapters = UiFactory.CreateButton("Chapters", page, "ГЛАВЫ", new Vector2(0.62f, 0.31f), new Vector2(0.87f, 0.4f), OpenChapters);
            var quit = UiFactory.CreateButton("Quit", page, "ВЫХОД", new Vector2(0.62f, 0.2f), new Vector2(0.87f, 0.29f), Quit, clickSound: Sfx.UiBack);
            _mainButtons = new[]
            {
                (RectTransform)_playButton.transform, (RectTransform)settings.transform, (RectTransform)chapters.transform, (RectTransform)quit.transform,
            };
        }

        private void BuildChaptersPage(Transform canvas)
        {
            _chaptersPage = UiFactory.CreateRect("ChaptersPage", canvas, Vector2.zero, Vector2.one).gameObject;
            var page = _chaptersPage.transform;

            UiFactory.CreateImage("Dim", page, new Color(0f, 0f, 0f, 0.7f), Vector2.zero, Vector2.one);
            var header = UiFactory.CreateText("Header", page, 90, TextAnchor.MiddleCenter, new Color(0.93f, 0.9f, 0.84f),
                new Vector2(0.2f, 0.84f), new Vector2(0.8f, 0.96f));
            header.text = "ГЛАВЫ";
            header.fontStyle = FontStyle.Bold;

            string[] names = { "Ограбление", "Подворотни", "Подземелье", "Шепчущая лестница", "Олимп" };
            for (int i = 0; i < names.Length; i++)
            {
                int chapter = i + 1;
                float y = .69f - .105f * i;
                bool available = chapter <= MissionState.Unlocked;
                var label = $"{chapter:00}     " + (available ? names[i] : "Закрыто");
                var button = UiFactory.CreateButton("Chapter " + chapter, page, label,
                    new Vector2(.27f, y), new Vector2(.73f, y + .085f),
                    () => PlayChapter(chapter), clickSound: Sfx.UiStart);
                var palette = button.colors;
                palette.disabledColor = new Color(.13f, .12f, .16f, .9f);
                button.colors = palette;
                button.interactable = available;
                if (!available) button.GetComponentInChildren<Text>().color = new Color(.64f, .6f, .63f);
                _chapters[i] = button;
            }
            UiFactory.CreateText("Hint", page, 28, TextAnchor.MiddleCenter, Color.white,
                new Vector2(.1f, .16f), new Vector2(.9f, .24f)).text = "Прогресс сохраняется в начале каждой главы";
            UiFactory.CreateButton("Back", page, "НАЗАД", new Vector2(.4f, .05f), new Vector2(.6f, .14f),
                CloseChapters, clickSound: Sfx.UiBack);
        }

        private static void Select(Selectable selectable) => UiButtonFx.SelectSilently(selectable);

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.AddComponent<InputSystemUIInputModule>(); // assigns default UI actions (mouse, keyboard, gamepad)
        }
    }
}
