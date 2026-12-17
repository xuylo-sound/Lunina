using System.Collections;
using Lunina.Audio;
using Lunina.Core;
using Lunina.Player;
using Lunina.AI;
using Lunina.Utils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Lunina.UI
{
    /// <summary>
    /// Minimal gameplay HUD driven entirely by EventBus events: objective counter,
    /// interaction prompt (with hold progress) and player health. Also the presentation beats:
    /// the chapter title card when a level starts, a flash on objective progress, the
    /// "ЦЕЛЬ ВЫПОЛНЕНА" banner, and a shake + red flash on the health pips when hurt.
    /// </summary>
    public sealed class HudUI : MonoBehaviour
    {
        private static readonly Color PaleColor = new Color(0.9f, 0.88f, 0.8f);
        private static readonly Color Gold = new Color(1f, 0.82f, 0.3f);
        private static readonly Color HealthColor = new Color(0.85f, 0.2f, 0.25f);

        private Canvas _hud;
        private Image _plate;
        private Text _objective;
        private Text _lure;
        private Image _danger, _stamina;

        internal static Image CreateStamina(Transform parent, Vector2 offset)
        {
            Vector2 origin = Vector2.up;
            var panel = UiFactory.CreateImage("Sprint", parent, new Color(.05f,.04f,.035f,.9f),
                origin, origin, offset, offset + new Vector2(354,36));
            UiFactory.CreateText("Label", panel.transform, 19, TextAnchor.MiddleLeft, PaleColor,
                Vector2.zero, new Vector2(.51f,1), new Vector2(10,0)).text = "ВЫНОСЛИВОСТЬ";
            var track = UiFactory.CreateImage("Track", panel.transform, new Color(.24f,.17f,.14f),
                new Vector2(.51f,.32f), new Vector2(.97f,.68f));
            return UiFactory.CreateImage("Stamina", track.transform, Gold, Vector2.zero, Vector2.one);
        }

        internal static void DrawStamina(Image fill, SprintStamina stamina)
        {
            fill.rectTransform.anchorMax = new Vector2(stamina.Fraction, 1);
            fill.color = stamina.Exhausted ? HealthColor : Gold;
        }
        private EnemyPerception[] _eyes;
        private Lunina.Missions.CourtyardWatch _yard;
        private Lunina.Missions.StreetWatch _street;
        private PlayerTopDownController _stealth;
        private PlatformerController2D _climber;
        private int _seconds = -1;

        private void Update()
        {
            bool show = !PauseMenu.IsPaused && Time.timeScale > 0;
            if (_hud.enabled != show) _hud.enabled = show;
            if (!show) return;
            if (_climber != null)
            {
                _lure.text = _climber.EchoReady ? "ЭХО  •  Второй прыжок готов" : "ЭХО  •  Коснись площадки";
                return;
            }
            if (_stealth == null) return;
            DrawStamina(_stamina, _stealth.Stamina);
            int seconds = Mathf.CeilToInt(_stealth.LureRemaining);
            if (seconds != _seconds)
            {
                _seconds = seconds;
                _lure.text = seconds > 0 ? $"Приманка   /   {seconds} с" : "Q / RB   •   Бросить приманку";
            }
            float danger = _street != null ? _street.Danger : _yard != null ? _yard.Danger : 0;
            foreach (var eye in _eyes)
                if (eye != null && eye.isActiveAndEnabled) danger = Mathf.Max(danger, eye.AlertLevel);
            if (Mathf.Approximately(_danger.rectTransform.anchorMax.x, danger)) return;
            _danger.rectTransform.anchorMax = new Vector2(danger, 1);
            _danger.color = Color.Lerp(Gold, HealthColor, danger);
        }

        private Text _prompt;
        private Image _promptProgress;
        private Text _health;
        private readonly Image[] _hearts = new Image[3];

        private CanvasGroup _titleGroup;
        private Text _titleChapter;
        private Text _titleName;
        private RectTransform _titleRule;
        private CanvasGroup _bannerGroup;
        private Text _banner;

        private Coroutine _titleRoutine, _bannerRoutine, _objectiveFlash, _healthShake;
        private int _lastObjective = -1;
        private int _lastHealth = int.MaxValue;
        private bool _objectiveDone;
        private Vector2 _healthOrigin;

        private void Awake()
        {
            _hud = UiFactory.CreateCanvas("HudCanvas", transform, 100);
            var canvas = _hud.transform;

            _plate = UiFactory.CreateImage("Objective plate", canvas, new Color(.02f,.025f,.06f,.81f),
                new Vector2(0,1), new Vector2(0,1), new Vector2(20,-118), new Vector2(522,-19));
            UiFactory.CreateImage("Copper",_plate.transform,Gold,Vector2.zero, new Vector2(.009f,1));
            _objective = UiFactory.CreateText("Objective", canvas, 34, TextAnchor.MiddleLeft, PaleColor,
                new Vector2(0f, 1f), new Vector2(0, 1f), new Vector2(40f, -72f), new Vector2(503f, -24f));
            // Each row owns its own box.
            _objective.horizontalOverflow = HorizontalWrapMode.Overflow;
            _objective.verticalOverflow = VerticalWrapMode.Truncate;

            _health = UiFactory.CreateText("Health", canvas, 34, TextAnchor.UpperRight, HealthColor,
                new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(0f, -120f), new Vector2(-40f, -30f));
            _prompt = UiFactory.CreateText("Prompt", canvas, 32, TextAnchor.MiddleCenter, PaleColor,
                new Vector2(0.3f, 0.3f), new Vector2(0.7f, 0.36f));

            var barBg = UiFactory.CreateImage("PromptBar", canvas, new Color(0f, 0f, 0f, 0.6f),
                new Vector2(0.42f, 0.285f), new Vector2(0.58f, 0.295f));
            _promptProgress = UiFactory.CreateImage("Fill", barBg.transform, PaleColor, Vector2.zero, new Vector2(0f, 1f));

            _lure = UiFactory.CreateText("Decoy", canvas, 25, TextAnchor.MiddleLeft, Gold,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -112), new Vector2(503, -75));
            _lure.verticalOverflow = VerticalWrapMode.Truncate;
            _stamina = CreateStamina(_plate.transform, new Vector2(0,-139));
            var meter = UiFactory.CreateImage("Alert", canvas, new Color(.22f, .19f, .25f, .95f),
                new Vector2(.4f, .945f), new Vector2(.6f, .955f));
            _danger = UiFactory.CreateImage("Level", meter.transform, Gold, Vector2.zero, Vector2.up);
            UiFactory.CreateText("Alert label", meter.transform, 20, TextAnchor.MiddleCenter, PaleColor,
                new Vector2(0, -3f), Vector2.right).text = "ТРЕВОГА";
            meter.gameObject.SetActive(false);

            _healthOrigin = _health.rectTransform.anchoredPosition;
            for (int i=0;i<_hearts.Length;i++)
            {
                float x=(i-2)*74;
                _hearts[i]=UiFactory.CreateImage("Lu heart "+i,_health.transform,Color.white,
                    Vector2.one,Vector2.one,new Vector2(x-66,-60),new Vector2(x,0));
                _hearts[i].enabled=false;
            }
            BuildTitleCard(canvas);
            BuildBanner(canvas);

            _objective.text = _prompt.text = _health.text = string.Empty;
            barBg.gameObject.SetActive(false);
        }

        private void BuildTitleCard(Transform canvas)
        {
            var root = UiFactory.CreateRect("Title Card", canvas, new Vector2(0.1f, 0.515f), new Vector2(0.9f, 0.695f));
            _titleGroup = root.gameObject.AddComponent<CanvasGroup>();
            _titleGroup.alpha = 0f;
            _titleChapter = UiFactory.CreateText("Chapter", root, 40, TextAnchor.LowerCenter, new Color(0.85f, 0.2f, 0.22f),
                new Vector2(0f, 0.62f), new Vector2(1f, 1f));
            _titleChapter.fontStyle = FontStyle.Bold;
            _titleName = UiFactory.CreateText("Name", root, 104, TextAnchor.MiddleCenter, new Color(0.95f, 0.92f, 0.85f),
                new Vector2(0f, 0.1f), new Vector2(1f, 0.66f));
            _titleName.fontStyle = FontStyle.Bold;
            _titleName.resizeTextForBestFit = true;
            _titleName.resizeTextMinSize = 36;
            _titleName.resizeTextMaxSize = 104;
            _titleRule = UiFactory.CreateImage("Rule", root, new Color(0.85f, 0.2f, 0.22f), new Vector2(0.3f, 0.04f), new Vector2(0.7f, 0.06f)).rectTransform;
        }

        private void BuildBanner(Transform canvas)
        {
            var plate = UiFactory.CreateImage("Banner", canvas, new Color(0f, 0f, 0f, 0.55f), new Vector2(0f, 0.7f), new Vector2(1f, 0.78f));
            _bannerGroup = plate.gameObject.AddComponent<CanvasGroup>();
            _bannerGroup.alpha = 0f;
            _banner = UiFactory.CreateText("Text", plate.transform, 54, TextAnchor.MiddleCenter, Gold, Vector2.zero, Vector2.one);
            _banner.fontStyle = FontStyle.Bold;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ObjectiveProgressEvent>(OnObjective);
            EventBus.Subscribe<InteractionPromptEvent>(OnPrompt);
            EventBus.Subscribe<PlayerHealthChangedEvent>(OnHealth);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ObjectiveProgressEvent>(OnObjective);
            EventBus.Unsubscribe<InteractionPromptEvent>(OnPrompt);
            EventBus.Unsubscribe<PlayerHealthChangedEvent>(OnHealth);
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        // ---------- Title card ----------

        /// <summary>"ГЛАВА 2" over "ПОДВОРОТНИ": slides up, the rule grows, holds, fades. Played as a level starts.</summary>
        public void ShowTitle(string chapter, string title)
        {
            if (string.IsNullOrEmpty(title)) return;
            if (_titleRoutine != null) StopCoroutine(_titleRoutine);
            _titleRoutine = StartCoroutine(TitleRoutine(chapter, title));
        }

        public string CurrentTitle => _titleGroup.alpha > 0f ? _titleName.text : string.Empty;

        private IEnumerator TitleRoutine(string chapter, string title)
        {
            _titleChapter.text = chapter;
            _titleName.text = title;
            AudioService.PlayCue(Sfx.LevelTitle);
            var rt = (RectTransform)_titleGroup.transform;

            for (var t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
            {
                var k = t / 0.6f;
                _titleGroup.alpha = Mathf.Clamp01(k * 2f);
                rt.anchoredPosition = new Vector2(0f, Mathf.Lerp(-40f, 0f, Tween.Evaluate(Ease.OutBack, k)));
                _titleRule.localScale = new Vector3(Tween.Evaluate(Ease.OutQuad, k), 1f, 1f);
                _titleName.color = Color.Lerp(new Color(1f, 0.3f, 0.25f), new Color(0.95f, 0.92f, 0.85f), k);
                yield return null;
            }
            _titleGroup.alpha = 1f;
            rt.anchoredPosition = Vector2.zero;
            _titleRule.localScale = Vector3.one;

            yield return new WaitForSecondsRealtime(1.15f);
            for (var t = 0f; t < 0.7f; t += Time.unscaledDeltaTime)
            {
                _titleGroup.alpha = 1f - t / 0.7f;
                rt.anchoredPosition = new Vector2(0f, t * 30f);
                yield return null;
            }
            _titleGroup.alpha = 0f;
            _titleRoutine = null;
        }

        // ---------- Objective ----------

        private void OnObjective(ObjectiveProgressEvent e)
        {
            _objective.text = e.Required > 0 ? $"{e.Label}: {e.Current}/{e.Required}" : e.Label;

            // Measure once when the objective changes, including the final exit prompt.
            _objective.fontSize = 34;
            float width = _objective.preferredWidth;
            if (width > 460f)
                _objective.fontSize = Mathf.Max(16, Mathf.FloorToInt(34f * 460f / width));

            var complete = e.Required == 0 && !string.IsNullOrEmpty(e.Label);
            if (complete && !_objectiveDone && _lastObjective >= 0) ShowBanner("ЦЕЛЬ ВЫПОЛНЕНА");
            if (e.Current > _lastObjective && _lastObjective >= 0 || complete && !_objectiveDone && _lastObjective >= 0)
                Restart(ref _objectiveFlash, Flash(_objective, Gold, PaleColor));

            _objectiveDone = complete;
            _lastObjective = e.Required > 0 ? e.Current : int.MaxValue;
        }

        private void ShowBanner(string text)
        {
            _banner.text = text;
            Restart(ref _bannerRoutine, BannerRoutine());
        }

        private IEnumerator BannerRoutine()
        {
            var rt = (RectTransform)_bannerGroup.transform;
            for (var t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                var k = t / 0.3f;
                _bannerGroup.alpha = k;
                rt.localScale = new Vector3(1f, Tween.Evaluate(Ease.OutBack, k), 1f);
                yield return null;
            }
            _bannerGroup.alpha = 1f;
            rt.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(1.6f);
            for (var t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
            {
                _bannerGroup.alpha = 1f - t / 0.4f;
                yield return null;
            }
            _bannerGroup.alpha = 0f;
            _bannerRoutine = null;
        }

        /// <summary>Highlight progress without changing the label bounds.</summary>
        private static IEnumerator Flash(Text text, Color flash, Color rest)
        {
            for (float t = 0; t < .45f; t += Time.unscaledDeltaTime)
            {
                text.color = Color.Lerp(flash, rest, t / .45f);
                yield return null;
            }
            text.color = rest;
        }

        // ---------- Prompt and health ----------

        private void OnPrompt(InteractionPromptEvent e)
        {
            _prompt.text = e.Text ?? string.Empty;
            var showBar = !string.IsNullOrEmpty(e.Text) && e.Progress >= 0f;
            var bar = _promptProgress.rectTransform.parent.gameObject;
            bar.SetActive(showBar);
            if (showBar) _promptProgress.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(e.Progress), 1f);
        }

        // Pips for small pools, a number for large ones (keeps the Text mesh tiny).
        private void OnHealth(PlayerHealthChangedEvent e)
        {
            if (_climber != null) return;
            bool arena=SceneManager.GetActiveScene().name==SceneNames.MountOlympus;
            for(int i=0;i<_hearts.Length;i++)
            {
                _hearts[i].enabled=arena;
                if(arena) _hearts[i].sprite=Lunina.Vfx.PixelArt.Heart(i<e.Current);
            }
            _health.text = arena ? string.Empty : e.Max <= 12
                ? new string('■', Mathf.Max(0, e.Current)) + new string('□', Mathf.Max(0, e.Max - e.Current))
                : $"ЗДОРОВЬЕ {e.Current}/{e.Max}";
            if (e.Current < _lastHealth && _lastHealth != int.MaxValue) Restart(ref _healthShake, ShakeHealth());
            _lastHealth = e.Current;
        }

        private IEnumerator ShakeHealth()
        {
            var rt = _health.rectTransform;
            var origin = _healthOrigin;
            for (var t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
            {
                var k = 1f - t / 0.4f;
                rt.anchoredPosition = origin + Random.insideUnitCircle * 10f * k;
                _health.color = Color.Lerp(HealthColor, Color.white, k);
                yield return null;
            }
            rt.anchoredPosition = origin;
            _health.color = HealthColor;
        }

        private void Restart(ref Coroutine routine, IEnumerator next)
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(next);
        }

        // sceneLoaded fires after the new scene's Awake/OnEnable but before Start, so publishers
        // (which report in Start) are never wiped. Clears text left over from the previous scene.
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _plate.gameObject.SetActive(scene.name != SceneNames.LastShift && scene.name != SceneNames.LowerArchive && scene.name != SceneNames.MountOlympus && scene.name != SceneNames.MainMenu);
            _climber = scene.name == SceneNames.Stairs ? FindObjectOfType<PlatformerController2D>() : null;
            _stealth = FindObjectOfType<PlayerTopDownController>();
            _street = FindObjectOfType<Lunina.Missions.StreetWatch>();
            _yard = FindObjectOfType<Lunina.Missions.CourtyardWatch>();
            _eyes = FindObjectsOfType<EnemyPerception>();
            _danger.transform.parent.gameObject.SetActive(_stealth != null);
            _stamina.transform.parent.parent.gameObject.SetActive(_stealth != null);
            _lure.text = string.Empty;
            _seconds = -1;
            _objective.text = _health.text = string.Empty;
            _lastObjective = -1;
            foreach(var heart in _hearts) heart.enabled=false;
            _lastHealth = int.MaxValue;
            _objectiveDone = false;
            OnPrompt(default);
        }
    }
}
