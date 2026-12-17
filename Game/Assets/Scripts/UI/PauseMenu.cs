using System.Collections;
using Lunina.Audio;
using Lunina.Core;
using Lunina.Core.States;
using Lunina.Utils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Lunina.UI
{
    /// <summary>
    /// Esc / gamepad Start during a mission: freezes time, ducks the music and shows
    /// ПРОДОЛЖИТЬ / НАСТРОЙКИ / ЗАНОВО / ГЛАВНОЕ МЕНЮ. Owned by the GameManager.
    /// Gameplay input is blocked while paused (see <see cref="Player.InputReader"/>).
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        public const int SortingOrder = 1050;

        private GameManager _manager;
        private SettingsMenu _settings;
        private CanvasGroup _group;
        private RectTransform _column;
        private Button _resume;
        private Text _journal;
        private Text _evidenceTitle;
        private Text _evidence;
        private Text _controls;
        private Coroutine _anim;
        private float _savedTimeScale = 1f;
        private static int _unpausedFrame = -10;

        public static bool IsPaused { get; private set; }
        /// <summary>True while paused and for two frames after, so the click that resumes isn't also a punch.</summary>
        public static bool BlocksGameplayInput => IsPaused || Time.frameCount - _unpausedFrame <= 2;

        public void Configure(GameManager manager, SettingsMenu settings)
        {
            _manager = manager;
            _settings = settings;
        }

        private void Awake()
        {
            var canvas = UiFactory.CreateCanvas("PauseCanvas", transform, SortingOrder);
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            _group = canvas.gameObject.AddComponent<CanvasGroup>();

            UiFactory.CreateImage("Dim", canvas.transform, new Color(.025f, .019f, .055f, .95f), Vector2.zero, Vector2.one).raycastTarget = true;
            _column = UiFactory.CreateRect("Column", canvas.transform, new Vector2(0.35f, 0.15f), new Vector2(0.65f, 0.85f));

            var title = UiFactory.CreateText("Title", _column, 110, TextAnchor.MiddleCenter, new Color(0.85f, 0.12f, 0.12f),
                new Vector2(-0.2f, 0.8f), new Vector2(1.2f, 1f));
            title.text = "ПАУЗА";
            title.fontStyle = FontStyle.Bold;

            _controls = UiFactory.CreateText("Controls", canvas.transform, 27, TextAnchor.MiddleCenter,
                new Color(.93f, .88f, .77f), new Vector2(.03f, .015f), new Vector2(.97f, .145f));

            var journal = UiFactory.CreateImage("Log", canvas.transform, new Color(.06f,.045f,.085f,.96f),
                new Vector2(.035f,.31f), new Vector2(.31f,.74f)).transform;
            UiFactory.CreateImage("Line", journal, new Color(1f,.68f,.27f), new Vector2(.08f,.77f), new Vector2(.3f,.778f));
            UiFactory.CreateText("Time", journal, 30, TextAnchor.MiddleLeft, new Color(1f,.76f,.42f),
                new Vector2(.08f,.79f), new Vector2(.94f,.99f)).text = "23:59    /    ЗАПИСИ ЛУ";
            _journal = UiFactory.CreateText("Entry", journal, 30, TextAnchor.UpperLeft, Color.white,
                new Vector2(.08f,.06f), new Vector2(.92f,.71f));
            _journal.verticalOverflow = VerticalWrapMode.Truncate;
            _journal.resizeTextForBestFit = true;
            _journal.resizeTextMinSize = 17;
            _journal.resizeTextMaxSize = 30;

            var file = UiFactory.CreateImage("Evidence",canvas.transform,new Color(.045f,.055f,.095f,.96f),
                new Vector2(.69f,.31f),new Vector2(.965f,.74f)).transform;
            var mint = new Color(.49f,.87f,.80f);
            UiFactory.CreateImage("Line",file,mint,new Vector2(.08f,.77f),new Vector2(.3f,.778f));
            _evidenceTitle = UiFactory.CreateText("Source",file,28,TextAnchor.MiddleLeft,mint,
                new Vector2(.08f,.79f),new Vector2(.94f,.99f));
            _evidence = UiFactory.CreateText("Transcript",file,29,TextAnchor.UpperLeft,Color.white,
                new Vector2(.08f,.06f),new Vector2(.92f,.71f));
            foreach (var t in new[] {_evidenceTitle,_evidence})
            {
                t.verticalOverflow=VerticalWrapMode.Truncate;
                t.resizeTextMinSize=17;
                t.resizeTextMaxSize=t.fontSize;
                t.resizeTextForBestFit=true;
            }

            _resume = UiFactory.CreateButton("Resume", _column, "ПРОДОЛЖИТЬ", new Vector2(0f, 0.6f), new Vector2(1f, 0.72f), Resume);
            UiFactory.CreateButton("Settings", _column, "НАСТРОЙКИ", new Vector2(0f, 0.44f), new Vector2(1f, 0.56f), OpenSettings);
            UiFactory.CreateButton("Restart", _column, "НАЧАТЬ ЗАНОВО", new Vector2(0f, 0.28f), new Vector2(1f, 0.4f), Restart);
            UiFactory.CreateButton("Menu", _column, "ГЛАВНОЕ МЕНЮ", new Vector2(0f, 0.12f), new Vector2(1f, 0.24f), ToMainMenu, clickSound: Sfx.UiBack);

            var hint = UiFactory.CreateText("Hint", _column, 26, TextAnchor.MiddleCenter, new Color(0.7f, 0.66f, 0.6f),
                new Vector2(-0.3f, -0.05f), new Vector2(1.3f, 0.06f));
            hint.text = "Esc — вернуться в игру";

            _group.alpha = 0f;
            canvas.gameObject.SetActive(false);
        }

        private bool CanPause =>
            _manager != null && !_manager.IsTransitioning && _manager.Current is MissionState && _manager.Fader.Alpha < 0.5f;

        private void Update()
        {
            var pressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            pressed |= Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;

            if (IsPaused)
            {
                // A state change (e.g. defeat queued before the pause) must never leave the game frozen.
                if (!(_manager.Current is MissionState)) Hide(restoreTime: false);
                else if (pressed && !_settings.IsOpen && _settings.ClosedFrame != Time.frameCount) Resume();
                return;
            }

            if (pressed && CanPause) Pause();
        }

        public void Pause()
        {
            if (IsPaused) return;
            IsPaused = true;
            _controls.text = _manager.Current.Id switch
            {
                GameStateId.Stairs => "A / D   •   движение       Пробел / A   •   прыжок       Ещё раз в воздухе   •   эхо",
                GameStateId.LastShift => "WASD / LS   •   движение       Мышь / RS   •   прицел       ЛКМ / RT   •   вода",
                GameStateId.LowerArchive => "WASD / LS   •   шаг       Мышь / RS   •   поворот       ЛКМ / RT   •   вода",
                GameStateId.BossFight => "A / D   •   движение       Пробел / A   •   прыжок       J / ЛКМ / X   •   удар",
                _ => "WASD   •   движение       Shift / LB   •   бег       E / Y   •   действие       Q / RB   •   приманка"
            };
            // The archive is limited to what Lou has uncovered in this chapter.
            (_evidenceTitle.text, _evidence.text) = _manager.Current.Id switch
            {
                GameStateId.BankHeist => ("01   /   ЗАЯВКА № 17", "Лу, мастер связи. Башня Банка минут.\n\nЖалоба жильцов — третью ночь часы стоят на 23:59. В трубках слышен чужой разговор."),
                GameStateId.Alleys => ("02   /   НАКЛАДНАЯ", "Три мешка. На пломбах моё имя.\n\nПолучатель — архив под башней. Фургон для перевозки должников. Пассажирское место одно."),
                GameStateId.Dungeon => ("03   /   ЛИЧНОЕ ДЕЛО", "Часовщик. Повторный набор номера сына. Счёт исчерпан.\n\nНазначен Хранителем. Снять форму разрешается после отказа от повтора."),
                GameStateId.Stairs => ("04   /   ЗАПИСКА ОТЦА", "Лу, оригинал записи у директора. Поднимайся на Олимп.\n\nЕсли включишь громкую связь, попроси передать мне весточку. Папа."),
                GameStateId.LastShift => ("10   /   ПОЛНОЧЬ", "Смена заканчивается в полночь. Нужно освободить отца."),
                GameStateId.LowerArchive => ("09   /   ДОМАШНЯЯ ЛИНИЯ", "Папа обматывал наш кабель белой изолентой. Он идёт через приёмную, галерею часов и мост к двойной двери."),
                GameStateId.HiddenRoom => ("08   /   ПЛАН БАНКА", FindObjectOfType<Lunina.Missions.BankArchive>()?.Journal ?? ""),
                GameStateId.ServiceStreet => ("07   /   КИНОЛОГИЧЕСКАЯ СЛУЖБА", "Собаки чуют со всех сторон. У баков лают, пока не придёт наряд. Укус слышно только вблизи."),
                GameStateId.Courtyards => ("06   /   УКАЗАНИЕ ГБР", "Фургон оставить у служебного входа. Проверить двор прачечной дважды. Бумагу вывезут утром."),
                _ => ("05   /   ПРИКАЗ № 1", "Конец каждого звонка хранить отдельно. При повторе выдавать запись до обрыва.\n\nПодпись — Колосс, директор Банка минут.")
            };
            switch (_manager.Current.Id)
            {
                case GameStateId.BankHeist:
                    _journal.text = "В тот вечер я не взял трубку. От папы осталось полфразы.\n\nПять ценностей за запись. Q / RB — бросить приманку по ходу движения.";
                    break;
                case GameStateId.Alleys:
                    _journal.text = "На каждой купюре дата исчезновения папы. Зачем им моё имя?\n\nТри мешка. Фургон на северо-востоке. Прожектор не слышит приманку.";
                    break;
                case GameStateId.Dungeon:
                    _journal.text = "Хранитель — мой отец. Пока на нём форма, он обязан меня ловить.\n\nПодобрать ключ и найти лестницу. За стеной меня не видно.";
                    break;
                case GameStateId.LastShift:
                    _journal.text = "Папа совсем рядом. Осталось остановить Магната и забрать его отсюда.\n\nЛКМ / RT — обычная струя. ПКМ / LT — пять струй вблизи за 5 зарядов. R / X — заправка.";
                    break;
                case GameStateId.LowerArchive:
                    _journal.text = "R / X — заправка за 1,5 с. После десяти выстрелов она начнётся сама. ПКМ / LT — мощный выстрел вблизи за 5 зарядов. Иди по кабелю с белыми метками.";
                    break;
                case GameStateId.HiddenRoom:
                    _journal.text = "Обыщи кабинеты и найди тайный проход. Записка сохраняется при поимке. Порядок символов смотри на часах.";
                    break;
                case GameStateId.ServiceStreet:
                    _journal.text = "В баке пропусти бойца и сразу выходи вниз. Обойди круги собак. Если схватили, быстро нажимай E / Y. За постом два патруля и кинолог с собакой. Пройди мимо них в банк.";
                    break;
                case GameStateId.Courtyards:
                    _journal.text = "За прачечной есть калитка к банку. E / Y — залезть в бак и вылезти. Пропусти бойца. У арки брось приманку вверх в нишу (Q / RB).";
                    break;
                case GameStateId.Stairs:
                    _journal.text = $"Монет найдено — {_manager.StairCoins} из 5.\nЛюбой урон возвращает в начало лестницы. Монеты придётся собрать заново.\n\nСобери все пять монет, чтобы открыть дверь и включить громкую связь.";
                    break;
                default:
                    _journal.text = "Колосс говорил со мной по рации. Надо забрать у него полную запись." +
                        "\n\nПерепрыгни волну. Пока Колосс отдыхает, бей по руке или стопе.";
                    break;
            }
            _manager.Dialogue.PauseAudio(true);
            _savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            _manager.Audio.DuckMusic(0.35f, 0.25f);
            AudioService.PlayCue(Sfx.UiOpen);
            _group.gameObject.SetActive(true);
            Animate(true);
            UiButtonFx.SelectSilently(_resume);
        }

        public void Resume()
        {
            if (!IsPaused) return;
            AudioService.PlayCue(Sfx.UiClose);
            _manager.Audio.DuckMusic(1f, 0.3f);
            Hide(restoreTime: true);
        }

        private void Hide(bool restoreTime)
        {
            IsPaused = false;
            _manager.Dialogue.PauseAudio(false);
            _unpausedFrame = Time.frameCount;
            if (restoreTime) Time.timeScale = _savedTimeScale;
            if (_settings != null && _settings.IsOpen) _settings.Close();
            Animate(false);
        }

        private void OpenSettings()
        {
            _group.interactable = false;
            _settings.Open(() =>
            {
                _group.interactable = true;
                UiButtonFx.SelectSilently(_resume);
            });
        }

        private void Restart()
        {
            var mission = _manager.Current.Id;
            StartCoroutine(Leave(() =>
            {
                _manager.ForceReloadNextScene = true;
                _manager.ChangeState(mission);
            }));
        }

        private void ToMainMenu() => StartCoroutine(Leave(() => _manager.ChangeState(GameStateId.MainMenu)));

        /// <summary>Fade to black while still frozen, then unpause and switch state.</summary>
        private IEnumerator Leave(System.Action change)
        {
            _group.interactable = false;
            _manager.Audio.StopMusic(0.5f);
            AudioService.PlayCue(Sfx.Whoosh);
            yield return _manager.Fader.FadeOut(0.5f);
            Hide(restoreTime: false);
            _manager.Dialogue.Clear();
            change();
        }

        private void Animate(bool show)
        {
            if (_anim != null) StopCoroutine(_anim);
            _anim = StartCoroutine(AnimateRoutine(show));
        }

        private IEnumerator AnimateRoutine(bool show)
        {
            const float seconds = 0.2f;
            var from = _group.alpha;
            var to = show ? 1f : 0f;
            _group.interactable = show;
            for (var t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                var k = Mathf.Clamp01(t / seconds);
                _group.alpha = Mathf.Lerp(from, to, k);
                _column.anchoredPosition = new Vector2(0f, show ? Mathf.Lerp(-40f, 0f, Tween.Evaluate(Ease.OutBack, k)) : Mathf.Lerp(0f, 30f, k));
                yield return null;
            }
            _group.alpha = to;
            _column.anchoredPosition = Vector2.zero;
            if (!show) _group.gameObject.SetActive(false);
            _anim = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad()
        {
            IsPaused = false;
            _unpausedFrame = -10;
        }
    }
}
