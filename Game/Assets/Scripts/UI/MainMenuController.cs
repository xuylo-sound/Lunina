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
            GameStateId.Stairs, GameStateId.BossFight, GameStateId.Courtyards, GameStateId.ServiceStreet, GameStateId.HiddenRoom, GameStateId.LowerArchive, GameStateId.LastShift
        };
        private readonly Button[] _chapters = new Button[Chapters.Length];
        private GameObject _mainPage;
        private GameObject _chaptersPage;
        private GameObject _musicPage;
        private Button _chooseMusic, _outro, _intro;
        private RectTransform _playing;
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
            if (GameManager.Instance?.Completed == true) BuildMusicPicker(canvas);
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
            if (!_starting &&
                (Keyboard.current?.escapeKey.wasPressedThisFrame == true || Gamepad.current?.buttonEast.wasPressedThisFrame == true))
            {
                if (ChaptersOpen) CloseChapters();
                else if (_musicPage != null && _musicPage.activeSelf) CloseMusic();
            }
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

        private void BuildMusicPicker(Transform canvas)
        {
            var gold = new Color(1f, .8f, .57f);
            var block = UiFactory.CreateRect("AfterCompletion", _mainPage.transform,
                new Vector2(.62f, .025f), new Vector2(.87f, .165f));
            System.Array.Resize(ref _mainButtons, _mainButtons.Length + 1);
            _mainButtons[_mainButtons.Length - 1] = block;
            UiFactory.CreateText("Heading", block, 25, TextAnchor.MiddleCenter, gold,
                new Vector2(0, .66f), Vector2.one).text = "ПОСЛЕ ПРОХОЖДЕНИЯ";
            _chooseMusic = UiFactory.CreateButton("ChooseMusic", block, "ВЫБРАТЬ МУЗЫКУ",
                Vector2.zero, new Vector2(1, .62f), OpenMusic, 36);

            var page = UiFactory.CreateRect("MusicPage", canvas, Vector2.zero, Vector2.one);
            _musicPage = page.gameObject;
            UiFactory.CreateImage("Dim", page, new Color(0, 0, 0, .72f), Vector2.zero, Vector2.one);
            var panel = UiFactory.CreateImage("MusicPanel", page, new Color(.085f, .055f, .09f, .98f),
                new Vector2(.2f, .24f), new Vector2(.8f, .76f)).rectTransform;
            UiFactory.CreateImage("Rule", panel, new Color(.8f, .09f, .09f), new Vector2(0, .99f), Vector2.one);
            UiFactory.CreateText("Heading", panel, 46, TextAnchor.MiddleCenter, gold,
                new Vector2(0, .76f), new Vector2(1, .97f)).text = "МУЗЫКА ГЛАВНОГО МЕНЮ";
            _outro = UiFactory.CreateButton("Serenity", panel, "quintum - sense of serenity (end theme)",
                new Vector2(.07f, .54f), new Vector2(.93f, .72f), () => ChooseTheme(true), 36);
            _intro = UiFactory.CreateButton("Aspersion", panel, "quintum - aspersion (default theme)",
                new Vector2(.07f, .32f), new Vector2(.93f, .50f), () => ChooseTheme(false), 36);
            _playing = UiFactory.CreateImage("Playing", _outro.transform, gold,
                new Vector2(.044f, .5f), new Vector2(.044f, .5f), new Vector2(-7, -7), new Vector2(7, 7)).rectTransform;
            _playing.localRotation = Quaternion.Euler(0, 0, 45);
            UiFactory.CreateButton("MusicBack", panel, "НАЗАД", new Vector2(.32f, .07f),
                new Vector2(.68f, .24f), CloseMusic, 34, Sfx.UiBack);
            _musicPage.SetActive(false);
        }

        private void OpenMusic()
        {
            if (_starting || !GameManager.Instance.Completed) return;
            _mainPage.SetActive(false);
            _musicPage.SetActive(true);
            var active = GameManager.Instance.UseMenuOutro ? _outro : _intro;
            _playing.SetParent(active.transform, false);
            Select(active);
        }

        private void ChooseTheme(bool outro)
        {
            GameManager.Instance.SelectMenuTheme(outro);
            _playing.SetParent((outro ? _outro : _intro).transform, false);
        }

        private void CloseMusic()
        {
            _musicPage.SetActive(false);
            _mainPage.SetActive(true);
            Select(_chooseMusic);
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

            string[] names = { "Ограбление", "Подворотни", "Подземелье", "Шепчущая лестница", "Олимп", "Дворы после закрытия", "Служебная улица", "Комната за планом", "Нижний архив", "Последняя смена" };
            for (int i = 0; i < names.Length; i++)
            {
                int chapter = i + 1;
                float y = .776f - .061f * i;
                bool available = chapter <= MissionState.Unlocked;
                var label = $"{chapter:00}     " + (available ? names[i] : "Закрыто");
                var button = UiFactory.CreateButton("Chapter " + chapter, page, label,
                    new Vector2(.27f, y), new Vector2(.73f, y + .056f),
                    () => PlayChapter(chapter), clickSound: Sfx.UiStart);
                var palette = button.colors;
                palette.disabledColor = new Color(.13f, .12f, .16f, .9f);
                button.colors = palette;
                button.interactable = available;
                if (!available) button.GetComponentInChildren<Text>().color = new Color(.64f, .6f, .63f);
                _chapters[i] = button;
            }
            UiFactory.CreateText("Hint", page, 28, TextAnchor.MiddleCenter, Color.white,
                new Vector2(.1f, .16f), new Vector2(.9f, .218f)).text = "Прогресс сохраняется в начале каждой главы";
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
