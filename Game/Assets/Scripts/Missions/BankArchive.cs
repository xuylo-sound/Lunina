using Lunina.Audio;
using Lunina.Core;
using Lunina.Player;
using Lunina.UI;
using Lunina.Vfx;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Lunina.Missions
{
    public sealed class BankArchive : MonoBehaviour
    {
        public StreetWatch Watch;
        public Transform[] Plates, Sweeps;
        public Transform Display, Desk, Clock, Hatch, CoverTable;
        // First tile of each two-tile entrance, grouped by patrol.
        private static readonly int[][] OfficeRoutes = {
            new[]{3,10}, new[]{5,10,16}, new[]{28,22,16}, new[]{30,23}
        };
        public static bool IsOfficeEntrance(int column,bool north)
        {
            for(int i=north ? 0 : 1;i<OfficeRoutes.Length;i+=2)
                foreach(int x in OfficeRoutes[i])
                    if(column==x || column==x+1) return true;
            return false;
        }
        private static readonly int[] NoteOrder = { 2, 0, 3, 1 };
        private bool _revealed;
        public GameObject Chamber;
        public bool InPassage { get; private set; }
        public bool Safe { get; private set; }
        public bool EnteringCode { get; private set; }
        public int Found { get; private set; }
        public int Alarms { get; private set; }
        private const string Code = "5923";
        private static readonly string[] Symbols = { "Колокол", "Конверт", "Весы", "Ключ" };
        private static readonly string[] Rooms = { "Пост охраны", "Сортировочная", "Кассовый зал", "Мастерская" };
        private static readonly string[] Hints = {
            "О смерти директора сообщать директору в письменной форме.",
            "Письма, которые никто не успел отправить.",
            "Часовщик. Остаток — 0. Срок службы — до полуночи.",
            "Папин верстак. Два следа от наших кружек."
        };
        private readonly bool[] _known = new bool[4];
        private string _digits = "", _goal, _padMessage;
        private int _selected;
        private GameObject _panel;
        private Text _readout;
        private GameObject _notes;
        private readonly Text[] _entries = new Text[4];
        private WatchGuard[] _guards;
        internal float Danger { get; private set; }
        internal bool Pursued
        {
            get
            {
                if (_guards!=null)
                    foreach (var guard in _guards) if (guard.Chasing) return true;
                return false;
            }
        }

        internal WatchGuard Nearest(Vector2 sound)
        {
            var closest = _guards[0];
            foreach (var guard in _guards)
                if ((guard.Position-sound).sqrMagnitude < (closest.Position-sound).sqrMagnitude)
                    closest = guard;
            return closest;
        }

        internal void Distract(NoiseEvent noise)
        {
            foreach (var guard in _guards)
                if (!Watch.Responding(guard)) guard.Listen(noise);
        }
        private InputReader _input;
        private Rigidbody2D _body;
        private PlayerTopDownController Hero => Watch.Hero;
        private bool _finished;

        public string Journal
        {
            get
            {
                string plan = "";
                foreach (int i in NoteOrder)
                    plan += Symbols[i] + " — " + (_known[i] ? Code[i].ToString() : "?") + "   /   " + Rooms[i] + "\n";
                return plan;
            }
        }

        private void Start()
        {
            _body = Hero.GetComponent<Rigidbody2D>();
            _input = Hero.GetComponent<InputReader>();
            Chamber.SetActive(false);
            Hatch.gameObject.SetActive(false);
            Display.GetComponent<SpriteRenderer>().sprite = FinalArt.Load("GUN");
            Display.localScale = Vector3.one*1.64f;
            Clock.GetComponent<SpriteRenderer>().sprite = PixelArt.ClockPanel(false);
            for (int i=0;i<4;i++) Plates[i].GetComponent<SpriteRenderer>().sprite = PixelArt.Seal(i);
            _guards = System.Array.ConvertAll(Sweeps,t => new WatchGuard(t));
            var notes = UiFactory.CreateCanvas("Clues",transform,390);
            _notes = notes.gameObject;
            var card = UiFactory.CreateImage("Seals",notes.transform,new Color(.04f,.05f,.10f,.9f),
                new Vector2(.015f,.52f),new Vector2(.197f,.76f)).transform;
            for (int row=0;row<NoteOrder.Length;row++)
            {
                int i=NoteOrder[row];
                float bottom = .75f - row*.25f;
                var icon = UiFactory.CreateImage(Symbols[i],card,Color.white,new Vector2(.04f,bottom+.025f),
                    new Vector2(.22f,bottom+.225f));
                icon.sprite = Plates[i].GetComponent<SpriteRenderer>().sprite;
                icon.preserveAspect = true;
                var label = UiFactory.CreateText("Digit",card,26,TextAnchor.MiddleLeft,Color.white,
                    new Vector2(.26f,bottom),new Vector2(.97f,bottom+.25f));
                label.resizeTextForBestFit = true;
                label.resizeTextMaxSize = 26;
                label.resizeTextMinSize = 10;
                label.text = Symbols[i] + "  —  ?";
                _entries[i] = label;
            }
            _notes.SetActive(false);
            var canvas = UiFactory.CreateCanvas("Keypad",transform,400);
            _panel = canvas.gameObject;
            UiFactory.CreateImage("Glass",canvas.transform,new Color(.035f,.045f,.09f,.97f),
                new Vector2(.24f,.31f),new Vector2(.76f,.71f));
            _readout = UiFactory.CreateText("Entry",canvas.transform,36,TextAnchor.MiddleCenter,
                new Color(1,.83f,.52f),new Vector2(.26f,.32f),new Vector2(.74f,.7f));
            _readout.resizeTextForBestFit = true;
            _readout.resizeTextMinSize = 16;
            _readout.resizeTextMaxSize = 36;
            _panel.SetActive(false);
        }

        private void Goal(string value)
        {
            if (_goal == value) return;
            _goal = value;
            EventBus.Publish(new ObjectiveProgressEvent { Label = value });
        }

        private void Place(float x,float y)
        {
            Hero.HoldLeg(false);
            _body.position = new Vector2(x,y);
            Hero.transform.position = _body.position;
        }

        public void Alarm(string reason)
        {
            if (Safe) return;
            Alarms++;
            _digits = "";
            _panel.SetActive(false);
            EnteringCode = InPassage = false;
            Danger=0;
            foreach (var guard in _guards) guard.Reset(true);
            Watch.ResetPassage();
            Place(16, -21.5f);
            AudioService.PlayCue(Sfx.Spotted);
            VfxService.Popup("ТРЕВОГА",_body.position,Color.red);
            Lunina.Dialogue.DialogueSystem.Say(new Lunina.Dialogue.DialogueLine("ГБР",reason,2.4f),6);
        }

        private void LateUpdate()
        {
            bool show = Found > 0 && !Safe && !PauseMenu.BlocksGameplayInput && Time.timeScale > 0;
            if (_notes.activeSelf != show) _notes.SetActive(show);
        }

        private void Update()
        {
            if (_finished || Time.timeScale == 0 || PauseMenu.BlocksGameplayInput) return;
            Vector2 p = _body.position;
            if (Safe)
            {
                if (Vector2.Distance(p,Display.position)<1.5f)
                {
                    Goal("Забрать винтовку   E / Y");
                    if (_input.InteractPressed)
                    {
                        _finished = true;
                        Display.gameObject.SetActive(false);
                        AudioService.PlayCue(Sfx.Splash);
                        EventBus.Publish(new MissionCompletedEvent { Mission = MissionId.HiddenRoom });
                    }
                }
                else if (Vector2.Distance(p,Desk.position)<1.8f)
                    Goal("Хранитель • Конец смены — чайник");
                else Goal("Здесь безопасно. Осмотри витрину");
                return;
            }
            if (InPassage)
            {
                if (Watch.CodeExpired)
                {
                    AudioService.Instance?.Play(Sfx.SearchlightAlarm);
                    Alarm("Время вышло. ГБР задержала Лу. Все цифры сохранены.");
                    return;
                }
                if (EnteringCode) { Keypad(); return; }
                if (p.x >= 28 && Watch.IsClear && Watch.Distracted)
                {
                    bool near = Vector2.Distance(p,Clock.position) < 1.65f;
                    Goal((near ? "Панель часов   E / Y" : "К панели часов") + "   " + Mathf.CeilToInt(Watch.SecondsLeft) + " с");
                    if (near && _input.InteractPressed)
                    {
                        Hero.HoldLeg(true);
                        EnteringCode = true;
                        _selected = 0;
                        _padMessage = "Введи четыре цифры";
                        _panel.SetActive(true);
                        DrawCode();
                    }
                }
                return;
            }
            Danger=0;
            for (int i=0;i<Sweeps.Length;i++)
            {
                var guard = _guards[i];
                if (Watch.Responding(guard)) continue;
                if (guard.InspectOffices(Hero,OfficeRoutes[i],i%2==0,1.65f+i*.21f))
                {
                    Alarm("Зайди за спину патрулю. Найденные цифры сохранены.");
                    return;
                }
                Danger=Mathf.Max(Danger,guard.Alert);
            }
            if (!Watch.IsClear) { Goal(Watch.DogWarning); return; }
            if (Hero.Hidden) { Goal("Выйди до подхода собаки"); return; }
            for (int i=0;i<4;i++)
            {
                if (Vector2.Distance(p,Plates[i].position)>1.45f) continue;
                Goal(_known[i] ? Symbols[i] + "   /   " + Code[i] : Rooms[i] + "   E / Y");
                if (!_known[i] && _input.InteractPressed)
                {
                    _known[i] = true;
                    Found++;
                    _entries[i].text = Symbols[i] + "  —  " + Code[i];
                    _entries[i].color = new Color(.45f,1,.72f);
                    Plates[i].GetComponent<SpriteRenderer>().color = new Color(.45f,1,.72f);
                    AudioService.PlayCue(Sfx.KeyPickup);
                    VfxService.Popup(Symbols[i]+"   "+Code[i],p,Color.yellow);
                    Lunina.Dialogue.DialogueSystem.Say(new Lunina.Dialogue.DialogueLine("ЛУ",Hints[i],3f),4);
                }
                return;
            }
            Goal(Found==4 ? (_revealed ? "Спустись в люк" : "Найди тайный проход") : "Ищи таблички в кабинетах   " + Found + "/4");
            if (Found!=4 || Vector2.Distance(p,Hatch.position)>1.55f || !_input.InteractPressed) return;
            if (!_revealed)
            {
                _revealed=true;
                StartCoroutine(SlideTable());
                return;
            }
            if (!Hatch.gameObject.activeSelf) return;
            Place(2.5f,StreetWatch.Lane);
            InPassage=true;
            _goal=null;
        }

        private System.Collections.IEnumerator SlideTable()
        {
            AudioService.PlayCue(Sfx.VaultOpen);
            Vector3 start=CoverTable.position;
            Vector3 end=start+Vector3.down*1.7f;
            for(float t=0;t<1;t+=Time.deltaTime/.42f)
            {
                CoverTable.position=Vector3.Lerp(start,end,Mathf.SmoothStep(0,1,t));
                yield return null;
            }
            CoverTable.position=end;
            Hatch.gameObject.SetActive(true);
        }

        private void DrawCode()
        {
            string text = "";
            for(int i=0;i<4;i++) text += (i < _digits.Length ? _digits[i].ToString() : "—") + "    ";
            _readout.text = $"КОЛОКОЛ    КОНВЕРТ    ВЕСЫ    КЛЮЧ\n\n{text.Trim()}\n\n{_padMessage}    /    {Mathf.CeilToInt(Watch.SecondsLeft)} с\n0–9   или   <  {_selected}  >    A — ввод    B — стереть";
        }

        private void Keypad()
        {
            if (!Watch.Distracted || Watch.Pursued)
            {
                EnteringCode=false;
                _digits="";
                _panel.SetActive(false);
                if (!Watch.Held) Hero.HoldLeg(false);
                Goal("Уйди от погони");
                return;
            }
            var k = Keyboard.current;
            var pad = Gamepad.current;
            if (pad?.dpad.left.wasPressedThisFrame == true) _selected = (_selected+9)%10;
            if (pad?.dpad.right.wasPressedThisFrame == true) _selected = (_selected+1)%10;
            if (k?.backspaceKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true)
                if (_digits.Length>0) _digits = _digits.Substring(0,_digits.Length-1);
            int digit = pad?.buttonSouth.wasPressedThisFrame == true ? _selected : -1;
            if (k != null)
                for(int i=0;i<10;i++)
                    if (k[i==0 ? Key.Digit0 : (Key)((int)Key.Digit1+i-1)].wasPressedThisFrame || k[(Key)((int)Key.Numpad0+i)].wasPressedThisFrame)
                        digit = i;
            if (digit >= 0)
            {
                _digits += digit.ToString();
                AudioService.PlayCue(Sfx.UiClick);
                if (_digits.Length==4)
                {
                    if (_digits == Code && Found == 4)
                    {
                        Safe = true;
                        EnteringCode = InPassage = false;
                        _panel.SetActive(false);
                        Watch.HideWatch();
                        Chamber.SetActive(true);
                        Place(44,-6);
                        AudioService.PlayCue(Sfx.VaultOpen);
                        return;
                    }
                    _digits = "";
                    _padMessage = "Неверный код. Ещё раз";
                    AudioService.PlayCue(Sfx.Locked);
                }
            }
            DrawCode();
        }
    }
}
