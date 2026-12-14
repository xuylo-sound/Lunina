using System.Collections;
using Lunina.Audio;
using Lunina.Core;
using Lunina.Utils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Lunina.UI
{
    /// <summary>
    /// Main menu UI (built in code, like the rest of the UI): title, ИГРАТЬ / НАСТРОЙКИ / МАГАЗИН / ВЫХОД, and a shop page
    /// with the donation picture and "donation alert xuyloexe". Works with mouse, keyboard and gamepad
    /// through the Input System UI module. The hero and the Keeper standing behind him are scene objects.
    /// The title breathes and glitches now and then; the buttons slide in one after another.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        public const string DonationLabel = "donation alert xuyloexe";

        [SerializeField] private string title = "LUNINA";
        [Tooltip("Optional full donation picture (perosnalsource/DONATE*.png). If empty, a heart card is drawn.")]
        [SerializeField] private Sprite donationPicture;
        [SerializeField] private Sprite heartSprite;

        private GameObject _mainPage;
        private GameObject _shopPage;
        private Button _playButton;
        private Button _shopBackButton;
        private Text _title;
        private RectTransform[] _mainButtons;
        private float _nextGlitch;
        private bool _starting;

        public bool ShopOpen => _shopPage != null && _shopPage.activeSelf;

        public void Configure(Sprite donation, Sprite heart)
        {
            donationPicture = donation;
            heartSprite = heart;
        }

        private void Awake()
        {
            EnsureEventSystem();
            var canvas = UiFactory.CreateCanvas("MenuCanvas", transform, 200).transform;
            canvas.gameObject.AddComponent<GraphicRaycaster>();

            BuildMainPage(canvas);
            BuildShopPage(canvas);
            CloseShop();
        }

        // ---------- Actions (public so tests and other UI can drive them) ----------

        public void Play()
        {
            if (_starting) return;
            _starting = true; // the button itself plays the start sound
            if (GameManager.Instance != null) GameManager.Instance.ChangeState(GameStateId.BankHeist);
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

        public void OpenShop()
        {
            _mainPage.SetActive(false);
            _shopPage.SetActive(true);
            AudioService.PlayCue(Sfx.UiOpen);
            Select(_shopBackButton);
        }

        public void CloseShop()
        {
            _shopPage.SetActive(false);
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

            _playButton = UiFactory.CreateButton("Play", page, "ИГРАТЬ", new Vector2(0.62f, 0.53f), new Vector2(0.87f, 0.62f), Play, clickSound: Sfx.UiStart);
            var settings = UiFactory.CreateButton("Settings", page, "НАСТРОЙКИ", new Vector2(0.62f, 0.42f), new Vector2(0.87f, 0.51f), OpenSettings);
            var shop = UiFactory.CreateButton("Shop", page, "МАГАЗИН", new Vector2(0.62f, 0.31f), new Vector2(0.87f, 0.4f), OpenShop);
            var quit = UiFactory.CreateButton("Quit", page, "ВЫХОД", new Vector2(0.62f, 0.2f), new Vector2(0.87f, 0.29f), Quit, clickSound: Sfx.UiBack);
            _mainButtons = new[]
            {
                (RectTransform)_playButton.transform, (RectTransform)settings.transform, (RectTransform)shop.transform, (RectTransform)quit.transform,
            };
        }

        private void BuildShopPage(Transform canvas)
        {
            _shopPage = UiFactory.CreateRect("ShopPage", canvas, Vector2.zero, Vector2.one).gameObject;
            var page = _shopPage.transform;

            UiFactory.CreateImage("Dim", page, new Color(0f, 0f, 0f, 0.7f), Vector2.zero, Vector2.one);
            var header = UiFactory.CreateText("Header", page, 90, TextAnchor.MiddleCenter, new Color(0.93f, 0.9f, 0.84f),
                new Vector2(0.2f, 0.84f), new Vector2(0.8f, 0.96f));
            header.text = "МАГАЗИН";
            header.fontStyle = FontStyle.Bold;

            BuildDonationPicture(page);

            var label = UiFactory.CreateText("DonationLabel", page, 54, TextAnchor.MiddleCenter, new Color(1f, 0.82f, 0.3f),
                new Vector2(0.15f, 0.2f), new Vector2(0.85f, 0.28f));
            label.text = DonationLabel;

            _shopBackButton = UiFactory.CreateButton("Back", page, "НАЗАД", new Vector2(0.4f, 0.05f), new Vector2(0.6f, 0.14f), CloseShop,
                clickSound: Sfx.UiBack);
        }

        /// <summary>The "поддержать донатом" picture: the supplied image if any, otherwise a drawn card.</summary>
        private void BuildDonationPicture(Transform page)
        {
            var frame = UiFactory.CreateImage("DonationPicture", page, new Color(1f, 0.82f, 0.3f),
                new Vector2(0.3f, 0.31f), new Vector2(0.7f, 0.82f));

            if (donationPicture != null)
            {
                frame.sprite = donationPicture;
                frame.color = Color.white;
                frame.preserveAspect = true;
                return;
            }

            // Drawn card: gold frame, dark-red plate, big heart, caption.
            UiFactory.CreateImage("Plate", frame.transform, new Color(0.45f, 0.04f, 0.07f), Vector2.zero, Vector2.one,
                new Vector2(10f, 10f), new Vector2(-10f, -10f));
            var heart = UiFactory.CreateImage("Heart", frame.transform, new Color(1f, 0.25f, 0.3f),
                new Vector2(0.28f, 0.34f), new Vector2(0.72f, 0.9f));
            heart.sprite = heartSprite;
            heart.preserveAspect = true;
            heart.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(6f, -6f);

            var caption = UiFactory.CreateText("Caption", frame.transform, 58, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.75f),
                new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.32f));
            caption.text = "ПОДДЕРЖАТЬ\nДОНАТОМ";
            caption.fontStyle = FontStyle.Bold;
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
