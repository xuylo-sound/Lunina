using UnityEngine;
using Lunina.Core;
using Lunina.Player;
using Lunina.Audio;
using Lunina.Vfx;

namespace Lunina.Missions
{
    public sealed class StreetWatch : MonoBehaviour
    {
        public PlayerTopDownController Hero;
        public TrashBin Bin, CourtyardBin;
        public Transform Patrol, Sentry, Beam;
        public Transform[] Entrance;
        private CrossingPatrol _entrance;
        private WatchGuard _patrol, _sentry, _responder, _handler;
        private readonly System.Collections.Generic.List<Vector2> _dogPath=new System.Collections.Generic.List<Vector2>();
        public Transform Handler { get; private set; }
        private Vector2[] _previous;
        public SpriteRenderer[] Dogs;
        public const float Radius = 1.8f;
        public const float Lane = -5.5f;
        public BankArchive Archive;
        public bool CodeExpired => _returnTime > 0 && Time.time >= _returnTime;
        public float SecondsLeft => Mathf.Max(0, _returnTime - Time.time);
        public bool IsClear => _active < 0 && !Pursued && !_done;
        public bool Barking { get; private set; }
        public bool Held { get; private set; }
        public bool Pursued => _handler?.Chasing==true || _entrance?.Chasing==true || _responder!=null || (InsideBank ? Archive.Pursued :
            (_patrol!=null && (_patrol.Chasing || _sentry.Chasing)));
        public bool Distracted => _sentry!=null && _sentry.Listening;
        public float Danger { get; private set; }
        public bool Detected { get; private set; }
        private int _active = -1, _presses;
        private int _restingDog = -1;
        private float _start = -1, _nextBark, _lastPress, _returnTime, _rest, _grace, _lost;
        private bool _done;
        private Vector2 _coin, _post;
        private string _goal;
        private InputReader _input;
        private AudioSource _sound;
        private AudioClip _bark, _growl;
        private Sprite[] _frames;
        private TrashBin _sortingBin;
        private bool InsideBank => Archive != null && !Archive.InPassage;
        private Vector2 Player => Hero.transform.position;

        public void ResetPassage()
        {
            Bin.Eject();
            _sortingBin.Eject();
            Release();
            _start = _active = -1;
            _returnTime = _rest = _grace = _lost = 0;
            Danger = 0;
            _goal = null;
            Detected = false;
            _responder = null;
            _patrol.Reset(true);
            _sentry.Reset(true);
            Patrol.position = new Vector2(15,Lane);
            Patrol.gameObject.SetActive(true);
            Dogs[0].transform.position = new Vector2(16,-4.5f);
            Dogs[0].gameObject.SetActive(true);
            Sentry.position = _post;
            Beam.gameObject.SetActive(true);
        }

        public void HideWatch()
        {
            foreach (var dog in Dogs) dog.gameObject.SetActive(false);
            Patrol.gameObject.SetActive(false);
            Sentry.gameObject.SetActive(false);
            Beam.gameObject.SetActive(false);
            Danger = 0;
            gameObject.SetActive(false);
        }

        public string DogWarning => Barking ? "Пёс зовёт ГБР! Выходи и беги!" :
            Held ? "Быстро нажимай E / Y   " + _presses + "/5" :
            Pursued ? "Оторвись от ГБР   Shift / LB" : _active >= 0 ? "Пёс догоняет! Беги!" : null;

        private void OnEnable() => EventBus.Subscribe<NoiseEvent>(Hear);
        private void OnDisable() => EventBus.Unsubscribe<NoiseEvent>(Hear);

        private void Start()
        {
            _input = Hero.GetComponent<InputReader>();
            _post = Sentry.position;
            _patrol = new WatchGuard(Patrol);
            if (Archive==null)
            {
                _entrance=new CrossingPatrol(Entrance);
                Handler=Instantiate(Patrol,new Vector3(38.5f,Lane,0),Quaternion.identity);
                Handler.name="Кинолог";
                _handler=new WatchGuard(Handler);
                var hound=Instantiate(Dogs[0],Handler.position+Vector3.down*.9f,Quaternion.identity);
                Dogs=new[]{Dogs[0],Dogs[1],hound};
            }
            _sentry = new WatchGuard(Sentry);
            _frames = new[] { PixelArt.Hound(0), PixelArt.Hound(1) };
            _sound = gameObject.AddComponent<AudioSource>();
            _sound.playOnAwake = false;
            _bark = Resources.Load<AudioClip>("Street/Bark");
            _growl = Resources.Load<AudioClip>("Street/Growl");
            if (Archive == null) Goal("В бак до прохода ГБР   E / Y");
            else
            {
                _sortingBin = Instantiate(Bin,new Vector3(4,-25.5f,0),Quaternion.identity);
                Dogs = new[] { Dogs[0], Dogs[1], Instantiate(Dogs[0],new Vector3(3,-25.5f,0),Quaternion.identity),
                    Instantiate(Dogs[1],new Vector3(29,-25.5f,0),Quaternion.identity) };
            }
            _previous = System.Array.ConvertAll(Dogs,d => (Vector2)d.transform.position);
        }

        private void UpdateDogFacing()
        {
            for (int i=0;i<Dogs.Length;i++)
            {
                var dog = Dogs[i];
                Vector2 now = dog.transform.position;
                Vector2 delta = now - _previous[i];
                _previous[i] = now;
                if (delta.sqrMagnitude < .000000001f) continue;
                dog.flipX = Mathf.Abs(delta.y)>Mathf.Abs(delta.x) ? delta.y<0 : delta.x>0;
            }
        }

        private void Goal(string text)
        {
            if (text == _goal) return;
            _goal = text;
            EventBus.Publish(new ObjectiveProgressEvent { Label = text });
        }

        private void Hear(NoiseEvent e)
        {
            if (_patrol == null) return;
            if (e.IsBark && Barking && _responder==null)
            {
                if (InsideBank) _responder = Archive.Nearest(e.Position);
                else _responder = Vector2.Distance(_patrol.Position,e.Position) <
                    Vector2.Distance(_sentry.Position,e.Position) ? _patrol : _sentry;
                if(_entrance!=null)
                {
                    if((_handler.Position-e.Position).sqrMagnitude<(_responder.Position-e.Position).sqrMagnitude)
                        _responder=_handler;
                    _responder=_entrance.Nearest(e.Position,_responder);
                }
                _responder.Reset();
                _lost = 0;
                return;
            }
            if (!e.IsLure) return;
            if (InsideBank) { Archive.Distract(e); return; }
            _entrance?.Hear(e);
            _handler?.Listen(e);
            if (_responder != _patrol) _patrol.Listen(e);
            float duration=Archive!=null ? 12 : 6;
            if (Archive!=null && _returnTime>0) duration=SecondsLeft;
            if (_responder == _sentry || !_sentry.Listen(e,duration)) return;
            _coin = e.Position;
            _returnTime = Time.time + duration;
        }

        private void Catch(string message)
        {
            _done = true;
            Detected = true;
            if (Archive != null) { Archive.Alarm(message); _done = false; return; }
            Hero.LockAfterCapture();
            EventBus.Publish(new PlayerDefeatedEvent { Cause = message });
        }

        internal bool Responding(WatchGuard guard) => guard == _responder;

        private void UpdateGuard()
        {
            if (_responder==null) return;
            float distance = Vector2.Distance(_responder.Position, Player);
            if (!Hero.Hidden && (distance > 7 || Physics2D.Linecast(_responder.Position,Player,1<<8))) _lost += Time.deltaTime;
            else _lost = 0;
            if (_lost > 1.5f)
            {
                _responder.Reset();
                _responder = null;
                return;
            }
            // A guard already chasing Lu sees him climb back into the same bin.
            _responder.FollowBark(Hero);
            if (distance > .72f || Physics2D.Linecast(_responder.Position,Player,1<<8)) return;
            if (Hero.Hidden)
            {
                // Only the occupied bin releases Lu.
                Bin.Eject();
                CourtyardBin?.Eject();
                _sortingBin?.Eject();
                Release();
                _grace = Time.time + 1.4f;
                VfxService.Popup("Беги!", Player, Color.yellow);
            }
            else if (Time.time > _grace) Catch("ГБР догнала Лу. Уходи с зажатым Shift / LB.");
        }

        private static void Move(Transform actor, Vector2 destination, float speed)
        {
            Vector2 from = actor.position;
            Vector2 next = Vector2.MoveTowards(from,destination,speed*Time.deltaTime);
            if (Physics2D.Linecast(from,next,1<<8).collider == null) actor.position = next;
            else actor.position = Vector2.MoveTowards(from,new Vector2(from.x,Lane),speed*Time.deltaTime);
        }

        private void Release()
        {
            if (Held) Hero.HoldLeg(false);
            Held = Barking = false;
            _presses = 0;
            _restingDog = _active;
            _rest = Time.time + 2.5f;
            _active = -1;
        }

        private void MoveHound(Transform dog,Vector2 goal,float speed)
        {
            Vector2 from=dog.position;
            if (Physics2D.Linecast(from,goal,1<<8))
            {
                var grid=Lunina.AI.NavGrid2D.Active;
                if (grid==null || !grid.FindPath(from,goal,_dogPath) || _dogPath.Count<2) return;
                goal=_dogPath[1];
            }
            dog.position=Vector2.MoveTowards(from,goal,speed*Time.deltaTime);
        }

        private void UpdateDogs()
        {
            MoveDogs();
            UpdateDogFacing();
        }

        private void MoveDogs()
        {
            for (int i=0;i<Dogs.Length;i++)
            {
                var dog = Dogs[i];
                var t = dog.transform;
                dog.sprite = _frames[(int)(Time.time*8)%2];
                if (!dog.gameObject.activeSelf || i == _active) continue;
                if (i==2 && _handler!=null)
                {
                    Vector2 partner=_handler.Position;
                    Vector2 beside=partner+Vector2.down*.9f;
                    MoveHound(t,Physics2D.Linecast(partner,beside,1<<8) ? partner : beside,3.6f);
                }
                else if (i >= 2)
                {
                    float x = i==2 ? 2.5f : 20.5f;
                    Move(t,new Vector2(x+Mathf.PingPong(Time.time*1.9f,10),-25.5f),3);
                }
                if (i == 0 && _start >= 0 && Time.time-_start > 2)
                {
                    t.position += Vector3.left * (1.65f * Time.deltaTime);
                    if (t.position.x < 1.5f) { dog.gameObject.SetActive(false); continue; }
                }
                if (i == 1)
                {
                    float y = -7.55f + Mathf.PingPong(Time.time*1.25f,4.1f);
                    Move(t,new Vector2(20,y),2.5f);
                }
                if (Archive!=null && InsideBank != (i>=2)) continue;
                float distance = Vector2.Distance(t.position,Player);
                if (_active != -1 || (i == _restingDog && Time.time < _rest) || Physics2D.Linecast(t.position,Player,1<<8)) continue;
                Danger = Mathf.Max(Danger,Mathf.InverseLerp(4,Radius,distance));
                if (distance > Radius) continue;
                Detected = true;
                _active = i;
            }
            if (_active < 0) return;
            Danger = 1;
            var hunter = Dogs[_active];
            float gap = Vector2.Distance(hunter.transform.position,Player);
            if (Hero.Hidden)
            {
                Barking = true;
                if (Time.time >= _nextBark)
                {
                    _nextBark = Time.time + .64f;
                    _sound.PlayOneShot(_bark,GameSettings.SfxVolume);
                    VfxService.Popup("ГАВ!",hunter.transform.position,Color.yellow);
                    EventBus.Publish(new NoiseEvent { Position = Player, Radius = 10, IsBark = true });
                }
                return;
            }
            if (Barking) { Release(); return; }
            if (Held)
            {
                if (Time.time - _lastPress > .6f) _presses = 0;
                if (_input.InteractPressed)
                {
                    _lastPress = Time.time;
                    if (++_presses == 5) { Release(); return; }
                }
                return;
            }
            if (gap > 6) { Release(); return; }
            if (_handler!=null && _active==2) MoveHound(hunter.transform,Player,4);
            else Move(hunter.transform,Player,4);
            if (gap > .65f || Physics2D.Linecast(hunter.transform.position,Player,1<<8)) return;
            Held = true;
            Hero.HoldLeg(true);
            _sound.PlayOneShot(_growl,.35f*GameSettings.SfxVolume);
        }

        private void Update()
        {
            if (_done || Time.timeScale == 0 || Hero == null) return;
            if (InsideBank)
            {
                Danger = Archive.Danger;
                if (Archive.Pursued) Detected=true;
                UpdateDogs();
                UpdateGuard();
                return;
            }
            Danger = 0;
            var p = Player;
            if (_start < 0 && p.x >= 4.5f) _start = Time.time;
            if ((_start >= 0 || _patrol.Listening || _patrol.Chasing) && !Responding(_patrol))
            {
                if (_patrol.Patrol(Hero,new Vector2(1.4f,Lane),new Vector2(15,Lane),2.4f,4))
                {
                    Catch("Патруль перекрывает проезд. Спрячься в баке.");
                    return;
                }
                Danger = _patrol.Alert;
                if (_patrol.Chasing) Detected=true;
            }
            UpdateDogs();
            UpdateGuard();
            if (_done || InsideBank) return;
            Vector2 g = Sentry.position;
            bool niche = Distracted && _coin.y < -8;
            Vector2 target = niche ? (g.x>27.55f ? new Vector2(27.55f,Lane) :
                g.y>-8 ? new Vector2(27.55f,_coin.y) : _coin) : Distracted ? _coin : _post;
            if (Responding(_sentry)) Beam.gameObject.SetActive(false);
            else if (_sentry.Post(Hero,Beam,p.x>=28 && p.x<=33,target,niche ? Vector2.down : Vector2.zero))
            {
                Catch(Archive!=null ? "Часовой задержал Лу. Цифры сохранены." : "Часовой догнал Лу.");
                return;
            }
            if (_entrance!=null)
            {
                if (!Responding(_handler) && _handler.Patrol(Hero,new Vector2(54.5f,Lane),new Vector2(38.5f,Lane),1.95f,.85f))
                {
                    Catch("Кинолог задержал Лу у банка.");
                    return;
                }
                Danger=Mathf.Max(Danger,_handler.Alert);
                if (_handler.Chasing) Detected=true;
                if (_entrance.Caught(Hero,_responder)) { Catch("ГБР задержала Лу у входа в банк."); return; }
                Danger=Mathf.Max(Danger,_entrance.Alert);
                if (_entrance.Chasing) Detected=true;
            }
            if (_sentry.Chasing) Detected=true;
            Danger = Mathf.Max(Danger,_sentry.Alert);
            if (Archive != null && p.x >= 28 && IsClear) return;
            if (!IsClear) Goal(DogWarning);
            else if (Hero.Hidden && p.x>34) Goal("Пропусти патруль у банка");
            else if (Hero.Hidden) Goal(Patrol.position.x < p.x-.6f ? "Выходи! Уходи вниз" : "Пропусти бойца");
            else if (p.x < 8 && Patrol.position.x > p.x) Goal("В бак до прохода ГБР   E / Y");
            else if (p.x < 23) Goal("Обходи круги собак");
            else if (Archive != null) Goal(_returnTime>0 ? "Код часов   " + Mathf.CeilToInt(SecondsLeft) + " с" : "Пройди к часам");
            else if (p.x > 33) Goal("Пройди мимо ГБР ко входу в банк →");
            else if (Distracted) Goal("Подожди, пока часовой свернёт");
            else Goal("Пройди мимо часового");
            if (Archive != null || p.x < 57 || _active >= 0 || Pursued) return;
            _done = true;
            EventBus.Publish(new MissionCompletedEvent { Mission = MissionId.ServiceStreet });
        }
    }
}
