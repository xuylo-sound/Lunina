using Lunina.Audio;
using Lunina.Core;
using Lunina.Player;
using Lunina.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Lunina.Missions
{
    internal sealed class WaterTank
    {
        public const float RefillTime=1.5f;
        private const float Interval=.2f;
        private const int Capacity=10;
        private int _water=Capacity;
        private float _ready, _refill;
        public float Remaining(float now) => Mathf.Max(0,_refill-now);
        public string Status(float now) => _refill>now ? $"ЗАПРАВКА {Remaining(now):0.0} с" : $"ВОДА  {_water}/{Capacity}";

        public const float HalfAngle=24*Mathf.Deg2Rad;
        public bool Burst { get; private set; }
        public string Ammo => $"{_water}/{Capacity}";
        public static bool InCone(Vector2 offset,Vector2 aim,float range)
        {
            return offset.sqrMagnitude<=range*range &&
                Vector2.Dot(offset,aim)>=offset.magnitude*Mathf.Cos(HalfAngle);
        }

        public bool Fire(float now,bool held,bool burst)
        {
            if (now<_refill) return false;
            if (_refill>0)
            {
                _refill=0;
                _water=Capacity;
                AudioService.PlayCue(Sfx.UiClick);
            }
            if (_water<Capacity && (Keyboard.current?.rKey.wasPressedThisFrame==true ||
                Gamepad.current?.buttonWest.wasPressedThisFrame==true))
            {
                _refill=now+RefillTime;
                return false;
            }
            if ((!held && !burst) || now<_ready) return false;
            int cost=burst?5:1;
            if(_water<cost) return false;
            Burst=burst;
            _water-=cost;
            _ready=now+(burst?.66f:Interval);
            if (_water==0) _refill=now+RefillTime;
            AudioService.PlayCue(Sfx.Splash,burst?.65f:.28f);
            return true;
        }
    }

    // World coordinates use map columns and rows. Positive rotation turns right.
    public sealed partial class LowerArchive : MonoBehaviour
    {
        private const int Columns=60, Rows=29, ExitX=58, ExitY=17;
        private const float BurnTime=3f;
        private readonly WaterTank _tank=new WaterTank();
        private float _burn;
        private readonly bool[,] _open = new bool[Columns,Rows];
        private readonly byte[,] _wire = new byte[Columns,Rows];
        private Vector2 _pos = new Vector2(2.5f,3.5f), _dir = Vector2.right;
        private float _angle, _time, _steps, _hurt, _jet, _nextSound, _flash;
        private int _stage;
        private float _call=-1, _exit=-1, _noticeUntil;
        private bool _done, _first, _firing, _burst;
        private Text _status, _goal, _line;
        private readonly SprintStamina _stamina=new SprintStamina();
        private Image _staminaFill;
        private string _notice;
        public int Extinguished { get; private set; }
        public Vector2 Location => _pos;
        public Vector2 Heading => _dir;

        private sealed class Ember
        {
            public Vector2 Pos;
            public int Heat=6;
            public float Steam;
            public readonly bool Ambush;
            public Ember(int x,int y,bool ambush=false)
            {
                Pos = new Vector2(x+.5f,y+.5f);
                Ambush = ambush;
            }
        }

        private readonly Ember[] _foes = {
            new Ember(6,3), new Ember(9,6), new Ember(6,7), new Ember(14,9),
            new Ember(16,6), new Ember(17,3), new Ember(23,6),
            new Ember(22,10,true), new Ember(24,11,true), new Ember(28,13),
            new Ember(4,12), new Ember(13,16), new Ember(30,4),
            new Ember(33,18), new Ember(38,21), new Ember(41,15),
            new Ember(41,9), new Ember(47,7), new Ember(50,13),
            new Ember(55,17), new Ember(36,25), new Ember(47,23),
            new Ember(55,5), new Ember(37,10)
        };

        private void Hall(int left,int top,int right,int bottom)
        {
            for(int x=left;x<=right;x++)
            for(int y=top;y<=bottom;y++) _open[x,y]=true;
        }

        private void Cable(int x,int y,int endX,int endY)
        {
            int dx=System.Math.Sign(endX-x), dy=System.Math.Sign(endY-y);
            while(x!=endX || y!=endY)
            {
                _wire[x,y] |= (byte)(dx>0 ? 1 : dy>0 ? 2 : 4);
                x+=dx;
                y+=dy;
                _wire[x,y] |= (byte)(dx>0 ? 8 : dy>0 ? 4 : 2);
            }
        }

        private AudioClip _alarm, _hiss;

        private static AudioClip Cue(bool bell)
        {
            const int rate=22050;
            var samples=new float[bell ? rate : rate/2];
            var rng=new System.Random(17);
            float last=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate;
                if(bell)
                    samples[i]=Mathf.Exp(-23*(t%.125f))*(.38f*Mathf.Sin(2*Mathf.PI*1352*t)+
                        .18f*Mathf.Sin(2*Mathf.PI*2112*t));
                else
                {
                    float noise=(float)rng.NextDouble()-.5f;
                    samples[i]=(noise-last)*.46f*Mathf.Exp(-7*t);
                    last=noise;
                }
            }
            var clip=AudioClip.Create(bell?"Kitchen alarm":"Steam",samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        private void Start()
        {
            _alarm=Cue(true);
            _hiss=Cue(false);
            Hall(1,2,10,4);
            Hall(3,5,3,7);
            Hall(4,7,9,7);
            Hall(8,5,10,10);
            Hall(11,8,17,10);
            Hall(12,5,16,5);
            Hall(12,6,12,7);
            Hall(15,2,17,7);
            Hall(18,3,21,3);
            Hall(22,2,24,8);
            Hall(23,9,23,12);
            Hall(21,10,22,10);
            Hall(24,11,25,11);
            Hall(22,12,30,14);
            Hall(27,9,29,11);
            // Side tunnels before the bridge end at furnaces away from the cable.
            Hall(1,7,2,13); Hall(3,12,6,13);
            Hall(5,10,7,10); Hall(5,11,5,12);
            Hall(12,11,13,17); Hall(8,16,11,17);
            Hall(15,11,15,14); Hall(16,14,19,14);
            Hall(25,4,30,4); Hall(29,5,30,7);
            Hall(26,1,26,3); Hall(27,1,33,1);
            // The cable crosses a second bank of furnaces in a long switchback.
            Hall(31,12,34,14); Hall(32,15,34,22);
            Hall(35,20,42,22); Hall(40,6,42,19);
            Hall(43,6,51,8); Hall(49,9,51,18);
            Hall(52,16,57,18);
            // Blind alleys, a loop and a false exit under the last gallery.
            Hall(33,6,33,11); Hall(34,6,37,7); Hall(37,8,37,11);
            Hall(35,13,37,13); Hall(37,14,37,16);
            Hall(25,18,31,18); Hall(25,19,26,23); Hall(27,23,29,23);
            Hall(32,23,33,26); Hall(34,25,38,26); Hall(38,23,38,24);
            Hall(41,23,41,26); Hall(42,26,46,26);
            Hall(43,15,46,15); Hall(46,16,47,23); Hall(44,22,45,23);
            Hall(41,2,42,5); Hall(43,2,46,2);
            Hall(45,9,45,12); Hall(43,12,44,12);
            Hall(50,3,50,5); Hall(51,3,55,3); Hall(55,4,56,7);
            Hall(52,11,56,11); Hall(54,12,54,13);
            Hall(50,19,50,25); Hall(51,24,55,25); Hall(55,21,55,23);
            Cable(2,3,9,3);
            Cable(9,3,9,9);
            Cable(9,9,16,9);
            Cable(16,9,16,3);
            Cable(16,3,23,3);
            Cable(23,3,23,13);
            Cable(23,13,33,13);
            Cable(33,13,33,21);
            Cable(33,21,41,21);
            Cable(41,21,41,7);
            Cable(41,7,50,7);
            Cable(50,7,50,ExitY);
            Cable(50,ExitY,ExitX,ExitY);

            var ui = UiFactory.CreateCanvas("Домашняя линия",transform,50).transform;
            InitScreen(ui);
            var dark = new Color(.055f,.035f,.075f,.94f);
            UiFactory.CreateImage("Panel",ui,dark,Vector2.zero,new Vector2(1,.083f));
            UiFactory.CreateImage("Edge",ui,new Color(1,.43f,.14f),new Vector2(0,.08f),new Vector2(1,.084f));
            _status=Label(ui,"Vitals",.02f,0,.51f,.08f,TextAnchor.MiddleLeft,34);
            _goal=Label(ui,"District",.5f,0,.98f,.08f,TextAnchor.MiddleRight,30);
            _line=Label(ui,"Call",.01f,.89f,.99f,.97f,TextAnchor.MiddleCenter,30);
            _line.color=new Color(.37f,1,1);
            _staminaFill=HudUI.CreateStamina(ui,new Vector2(30,-158));

            GameManager.Instance.Audio.PlayLineSignal(false);
        }

        private static Text Label(Transform parent,string id,float l,float b,float r,float t,TextAnchor align,int size)
        {
            var label=UiFactory.CreateText(id,parent,size,align,Color.white,new Vector2(l,b),new Vector2(r,t));
            label.resizeTextForBestFit=true;
            label.resizeTextMinSize=12;
            label.resizeTextMaxSize=size;
            return label;
        }

        private bool Wall(int x,int y) => x<0 || y<0 || x>=Columns || y>=Rows || !_open[x,y];

        private bool Free(Vector2 p)
        {
            const float r=.18f;
            return !Wall((int)(p.x-r),(int)(p.y-r)) && !Wall((int)(p.x+r),(int)(p.y-r)) &&
                !Wall((int)(p.x-r),(int)(p.y+r)) && !Wall((int)(p.x+r),(int)(p.y+r));
        }

        private void Notice(string message,float seconds=3)
        {
            _notice=message;
            _noticeUntil=_time+seconds;
        }

        private void Move(float dt)
        {
            var k=Keyboard.current;
            var pad=Gamepad.current;
            var mouse=Mouse.current;
            Vector2 motion=pad?.leftStick.ReadValue() ?? Vector2.zero;
            float yaw=pad?.rightStick.x.ReadValue() ?? 0;
            if(k!=null)
            {
                if(k.wKey.isPressed || k.upArrowKey.isPressed) motion.y++;
                if(k.sKey.isPressed || k.downArrowKey.isPressed) motion.y--;
                if(k.aKey.isPressed) motion.x--;
                if(k.dKey.isPressed) motion.x++;
                if(k.rightArrowKey.isPressed) yaw++;
                if(k.leftArrowKey.isPressed) yaw--;
            }
            _angle+=yaw*2.45f*dt+(mouse?.delta.x.ReadValue() ?? 0)*.0036f;
            _dir=new Vector2(Mathf.Cos(_angle),Mathf.Sin(_angle));
            motion=Vector2.ClampMagnitude(motion,1);
            bool held=k?.leftShiftKey.isPressed==true || k?.rightShiftKey.isPressed==true || pad?.leftShoulder.isPressed==true;
            bool fast=_stamina.Tick(held && motion.sqrMagnitude>.01f,dt);
            HudUI.DrawStamina(_staminaFill,_stamina);
            var delta=(_dir*motion.y+Vector2.Perpendicular(_dir)*motion.x)*((fast?SprintStamina.Speed:3.15f)*dt);
            if(Free(_pos+new Vector2(delta.x,0))) _pos.x+=delta.x;
            if(Free(_pos+new Vector2(0,delta.y))) _pos.y+=delta.y;
            _steps+=delta.magnitude*4;
            _burst=mouse?.rightButton.isPressed==true || pad?.leftTrigger.isPressed==true;
            _firing=mouse?.leftButton.isPressed==true || pad?.rightTrigger.isPressed==true || k?.spaceKey.isPressed==true;
        }

        private bool Dormant(Ember e) => e.Ambush && _stage<4;

#if UNITY_EDITOR
        // PlayMode steering observes enemies without changing combat or moving the player.
        public Vector2 VisibleThreat()
        {
            Vector2 closest=Vector2.zero;
            float range=6;
            foreach(var e in _foes)
            {
                if(e.Heat==0 || Dormant(e)) continue;
                Vector2 offset=e.Pos-_pos;
                float d=offset.magnitude;
                if(d>=range || Trace(_pos,offset.normalized,out _,out _,out _)<d) continue;
                closest=offset;
                range=d;
            }
            return closest;
        }
#endif

        private void Douse(Ember target,int damage)
        {
            _flash=.12f;
            target.Heat=Mathf.Max(0,target.Heat-damage);
            target.Steam=target.Heat==0?.58f:.17f;
            if(target.Heat>0) return;
            Extinguished++;
            GameManager.Instance.Audio.Play(_hiss,.85f);
            if(!_first) { _first=true; Notice("ЛУ    Ладно. Ведро зря оставил."); }
        }

        private void Fight(float dt)
        {
            bool fired=_tank.Fire(_time,_firing,_burst);
            if(fired) _jet=_tank.Burst?.16f:.11f;
            float stop=fired && !_tank.Burst ? Trace(_pos,_dir,out _,out _,out _) : 0;
            Ember target=null;
            foreach(var e in _foes)
            {
                e.Steam=Mathf.Max(0,e.Steam-dt);
                if(!fired || e.Heat==0 || Dormant(e)) continue;
                Vector2 offset=e.Pos-_pos;
                if(_tank.Burst)
                {
                    // Test each visible enemy once, independently of the five visual streams.
                    if(WaterTank.InCone(offset,_dir,3.5f) &&
                        Trace(_pos,offset.normalized,out _,out _,out _)>=offset.magnitude) Douse(e,3);
                    continue;
                }
                float depth=Vector2.Dot(offset,_dir);
                if(depth<=0 || depth>=stop || Mathf.Abs(Vector2.Dot(offset,Vector2.Perpendicular(_dir)))>.39f) continue;
                if(Trace(_pos,offset.normalized,out _,out _,out _)<offset.magnitude) continue;
                target=e;
                stop=depth;
            }
            if(target!=null) Douse(target,1);
            foreach(var e in _foes)
            {
                if(e.Heat==0 || Dormant(e)) continue;
                Vector2 gap=_pos-e.Pos;
                float d=gap.magnitude;
                if(d>5.8f || Trace(e.Pos,gap.normalized,out _,out _,out _)<d) continue;
                if(d>.49f)
                {
                    Vector2 next=e.Pos+gap.normalized*dt*(e.Ambush?1.55f:1.05f);
                    if(Free(next)) e.Pos=next;
                }
                else if(_hurt<=0)
                {
                    _hurt=1.25f;
                    AudioService.PlayCue(Sfx.PlayerHurt);
                    if(_burn>0)
                    {
                        _done=true;
                        GameManager.Instance.Dialogue.SetTimedCaption(null);
                        EventBus.Publish(new PlayerDefeatedEvent { Cause="После многочисленных ожогов ты больше не смог противостоять демонам." });
                        return;
                    }
                    _burn=BurnTime;
                }
            }
        }

        private static readonly string[] CallLines={
            "ОТЕЦ    Лу, я здесь уже третью ночь стою. Ног не чувствую.",
            "ОТЕЦ    Только отпущу рукоять — и всё сначала. Даже вздохнуть не дают.",
            "ОТЕЦ    Найди двойную дверь, сынок. Я слышу твои шаги за ней.",
            "ОТЕЦ    Помнишь, как я пометил наш провод? Иди по белой изоленте до конца."
        };
        private int _spoken;
        private float _nextLine;

        private void ContinueCall()
        {
            if (_call<0 || _spoken>=CallLines.Length || _time<_nextLine || _time<_noticeUntil) return;
            Notice(CallLines[_spoken++],3.25f);
            _nextLine=_time+3.55f;
        }

        private void Story()
        {
            if(_stage==0 && _pos.x>7)
            {
                _stage=1;
                Notice("ЛУ    Белая изолента… Это папин провод.",4);
                GameManager.Instance.Audio.PlayLineSignal(false);
            }
            if(_stage==1 && _pos.x>13)
            {
                _stage=2;
                Notice("ЛУ    Наш кухонный будильник. Там, за решёткой.");
                GameManager.Instance.Audio.Play(_alarm,.65f);
            }
            if(_stage==2 && _pos.x>18 && _pos.y<4)
            {
                _stage=3;
                _call=_time;
                _nextLine=_time+8.35f;
                _burn=_hurt=0;
                GameManager.Instance.Audio.PlayLineSignal(true);
            }
            if(_stage==3 && _pos.x>21 && _pos.y>8)
            {
                _stage=4;
                if (_time>=_noticeUntil) Notice("ЛУ    Они лезут из ниш! К двойной двери!",2);
            }
            if(_stage==4 && _pos.x>52 && _time>_nextSound)
            {
                AudioService.PlayCue(Sfx.BossStomp,.5f);
                _nextSound=_time+1.5f;
            }
            if(_stage==4 && _pos.x>ExitX-1 && Mathf.Abs(_pos.y-ExitY-.5f)<.85f)
            {
                _exit=_time;
                AudioService.PlayCue(Sfx.VaultOpen);
            }
        }

        private static readonly string[] Areas={"ПЕЧЬ","←  ПРИЁМНАЯ  →","ГАЛЕРЕЯ ЧАСОВ","КОММУТАТОР","ДВОЙНАЯ ДВЕРЬ"};
        private void Update()
        {
            var gm=GameManager.Instance;
            bool play=!_done && gm!=null && !gm.IsTransitioning && gm.Current?.Id==GameStateId.LowerArchive &&
                !PauseMenu.BlocksGameplayInput && Time.timeScale>0;
            Cursor.lockState=play ? CursorLockMode.Locked : CursorLockMode.None;
            if(!play) return;
            float dt=Mathf.Min(Time.deltaTime,.08f);
            _time+=dt;
            _hurt-=dt;
            _jet=Mathf.Max(0,_jet-dt);
            _burn=Mathf.Max(0,_burn-dt);
            _flash-=dt;
            float callAge=_call<0 ? 100 : _time-_call;
            if(_exit>=0)
            {
                DrawDial(_time-_exit);
                if(_time-_exit>3)
                {
                    _done=true;
                    EventBus.Publish(new MissionCompletedEvent { Mission=MissionId.LowerArchive });
                }
                return;
            }
            if(callAge<8)
            {
                DrawBridge(callAge);
                gm.Dialogue.SetTimedCaption(callAge<2 ? "ЛУ    Та самая дверь… Архив банка уже в аду." :
                    callAge<4 ? "ОТЕЦ    Лу! Слышишь меня?" : callAge<5.4f ? "ЛУ    Слышу!" : "ОТЕЦ    Тогда не клади трубку!");
            }
            else
            {
                Move(dt);
                Fight(dt);
                if(_done) return;
                Story();
                ContinueCall();
                _keeper.enabled=false;
                DrawView();
                gm.Dialogue.SetTimedCaption(_noticeUntil>_time ? _notice : null,true);
            }
            _goal.text=Areas[_stage]+"     /     ПО БЕЛЫМ МЕТКАМ";
            string health=_burn>0 ? $"ОЖОГ {_burn:0.0} с" : "ЛУ  2/2";
            string ammo=_tank.Status(_time);
            _status.color=_burn>0 ? new Color(1,.43f,.29f) : Color.white;
            _status.text=$"{health}    •    {ammo}    •    ПОГАШЕНО  {Extinguished}";
            if(_call>=0) _line.text="ПАПА    •    "+System.TimeSpan.FromSeconds(_time-_call).ToString(@"mm\:ss");
            else if(_time<6) _line.text="WASD / LS   •   шаг     Мышь / RS   •   поворот     ЛКМ / RT   •   вода     ПКМ / LT   •   залп     R / X   •   заправка";
            else _line.text="";
            if(_exit>=0)
            {
                _goal.text=_status.text="";
                _staminaFill.transform.parent.parent.gameObject.SetActive(false);
                gm.Dialogue.Clear();
            }
        }

        private void OnDisable()
        {
            Cursor.lockState=CursorLockMode.None;
            if(GameManager.Instance!=null && GameManager.Instance.Dialogue!=null) GameManager.Instance.Dialogue.SetTimedCaption(null);
        }
    }
}
