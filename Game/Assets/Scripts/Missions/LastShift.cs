using System.Collections.Generic;
using Lunina.Audio;
using Lunina.Core;
using Lunina.UI;
using Lunina.Vfx;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Lunina.Missions
{
    public sealed partial class LastShift : MonoBehaviour
    {
        private const int W=480,H=270, Radius=108, MaxLife=360;
        private static readonly Vector2 Center=new Vector2(240,135);
        private enum Move { Sweep, Stamp, Rewind, Shutters, Minutes }
        private static readonly Move[][] Patterns={
            new[]{Move.Sweep,Move.Stamp,Move.Shutters},
            new[]{Move.Rewind,Move.Minutes,Move.Stamp,Move.Sweep,Move.Shutters}
        };
        private static readonly string[] Intro={
            "ТАБЛИЧКА    Смена заканчивается в полночь",
            "МАГНАТ    Магнат Времени. Банк минут я основал ещё при жизни.",
            "МАГНАТ    А когда умер, мне здесь зачитали список моих грехов. Девятьсот сорок томов.",
            "МАГНАТ    Я сразу понял, что здешней конторе нужен управляющий.",
            "ЛУ    Так Колосс работал на тебя?",
            "МАГНАТ    Он собирал годы. Я их проживал.",
            "МАГНАТ    Прекрасный работник твой отец. За три ночи ни разу не попросился домой.",
            "ОТЕЦ    Я просился. Ты мне каждый раз включал начало разговора.",
            "ЛУ    Пап, отойди от часов.",
            "ОТЕЦ    Я бы с удовольствием, сынок."
        };
        private readonly List<Vector2> _trail=new List<Vector2>();
        private WaterTank _tank=new WaterTank();
        private const float RewindDuration=5.8f;
        private readonly List<(Vector2 hero,Vector2 boss,float time)> _history=new List<(Vector2,Vector2,float)>();
        private float _rewind=-1, _nextSample;
        public bool Rewinding => _rewind>=0;
        private float ReverseProgress => Mathf.SmoothStep(0,1,Mathf.InverseLerp(.65f,RewindDuration-.4f,_rewind));
        private Vector2 _jetFrom;
        private readonly Vector2[] _jets=new Vector2[5];
        private int _jetCount;
        private float _jetAge=1;
        private Vector2 _hero=Center+Vector2.up*80, _boss=Center, _aim=Vector2.down, _mark;
        private int _health=3, _life=MaxLife, _turn, _introIndex, _chimes, _minute;
        private float _time,_introAge,_clock,_windup,_span,_bearing,_hurt,_hit,_gap,_phaseTime,_end=-1;
        private Move _move;
        private bool _fighting,_done,_strike,_padAim;
        private string _speech;
        private Text _objective,_vitals,_title,_skip;
        private readonly Image[] _hearts=new Image[3];
        private RectTransform _hud,_bossFill;
        private RectTransform _viewport;
        private AudioClip _bell;
        public int Phase { get; private set; }
        public bool Fighting => _fighting;
        public int Chimes => _chimes;
        public Vector2 ToBoss => new Vector2(_boss.x-_hero.x,_hero.y-_boss.y);

        private Text Label(string id,float x,float y,float w,float h,int size,Color tint)
        {
            var label=UiFactory.CreateText(id,_viewport,size,TextAnchor.MiddleCenter,tint,
                new Vector2(x,y),new Vector2(x+w,y+h));
            label.resizeTextForBestFit=true;
            label.resizeTextMinSize=10;
            label.resizeTextMaxSize=size;
            label.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(2,-3);
            return label;
        }

        private void Start()
        {
            var ui=UiFactory.CreateCanvas("Полночь",transform,55).transform;
            _viewport=UiFactory.CreateRect("Arena",ui,Vector2.zero,Vector2.one);
            var fit=_viewport.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio=W/(float)H;
            SetupArt();
            var gold=new Color(1,.8f,.44f);
            _objective=Label("Goal",.005f,.81f,.226f,.16f,46,gold);
            _title=Label("Name",.31f,.95f,.38f,.046f,32,gold);
            _hud=UiFactory.CreateRect("Fight HUD",_viewport,Vector2.zero,Vector2.one);
            for(int i=0;i<3;i++)
            {
                float x=.035f+i*.06f;
                _hearts[i]=UiFactory.CreateImage("Life "+i,_hud,Color.white,
                    new Vector2(x,.717f),new Vector2(x+.048f,.795f));
                _hearts[i].preserveAspect=true;
            }
            var drop=UiFactory.CreateImage("Water",_hud,Color.white,new Vector2(.026f,.058f),new Vector2(.062f,.14f));
            drop.sprite=PixelArt.WaterDrop();
            drop.preserveAspect=true;
            _vitals=Label("Lou",.071f,.045f,.16f,.105f,74,Color.cyan);
            _vitals.alignment=TextAnchor.MiddleLeft;
            _vitals.rectTransform.SetParent(_hud,false);
            var frame=UiFactory.CreateImage("Boss health",_hud,gold,new Vector2(.774f,.452f),new Vector2(.982f,.517f));
            var track=UiFactory.CreateImage("Track",frame.transform,new Color32(50,16,36,255),
                Vector2.zero,Vector2.one,new Vector2(5,5),new Vector2(-5,-5));
            _bossFill=UiFactory.CreateImage("Remaining",track.transform,Color.red,Vector2.zero,Vector2.one).rectTransform;
            UiFactory.CreateImage("Shine",_bossFill,new Color(1,1,1,.22f),new Vector2(0,.75f),Vector2.one);
            UiFactory.CreateImage("Half",track.transform,gold,new Vector2(.495f,0),new Vector2(.505f,1));
            _hud.gameObject.SetActive(false);
            _skip=Label("Keys",.76f,.76f,.23f,.15f,24,Color.white);
            _objective.text="ОСВОБОДИТЬ\nОТЦА";
            _skip.text="Пробел / A   •   дальше\nEnter / Y   •   к бою";
            _speech=Intro[0];
            _bell=Bell();
            Draw();
        }

        private static AudioClip Bell()
        {
            const int rate=22050;
            var data=new float[rate*2];
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)rate, a=t*2*Mathf.PI*196;
                data[i]=(.43f*Mathf.Sin(a)+.23f*Mathf.Sin(a*2.01f)+.13f*Mathf.Sin(a*3.71f))*Mathf.Exp(-2.6f*t);
            }
            var clip=AudioClip.Create("Midnight",data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }

        private void Introduction(float dt)
        {
            _introAge+=dt;
            var k=Keyboard.current;
            var pad=Gamepad.current;
            if(k?.enterKey.wasPressedThisFrame==true || pad?.buttonNorth.wasPressedThisFrame==true)
                _introIndex=Intro.Length;
            else if(_introAge>Mathf.Max(2.5f,Intro[_introIndex].Length*.065f) ||
                k?.spaceKey.wasPressedThisFrame==true || pad?.buttonSouth.wasPressedThisFrame==true)
            {
                _introIndex++;
                _introAge=0;
            }
            if(_introIndex<Intro.Length)
            {
                _speech=Intro[_introIndex];
                return;
            }
            BeginFight();
        }

        private void StartPhase(int number)
        {
            Phase=number;
            _turn=0;
            _phaseTime=0;
            _title.text=number==1?"МАГНАТ ВРЕМЕНИ":"МАГНАТ ВРЕМЕНИ\nВ ЯРОСТИ";
            _title.color=number==1?new Color(1,.8f,.44f):new Color(1,.36f,.24f);
            _speech=number==1?"":"МАГНАТ    Хватит! Я заберу у вас каждую секунду!";
            AudioService.PlayCue(Sfx.BossPhase);
            BeginAttack();
        }

        private void BeginAttack()
        {
            var sequence=Patterns[Phase-1];
            _move=sequence[_turn++%sequence.Length];
            _strike=false;
            _clock=0;
            _trail.Clear();
            float pace=Phase==1?.92f:.78f;
            _windup=(_move==Move.Rewind ? 1.85f : _move==Move.Shutters ? 1.55f : 1.18f)*pace;
            _span=(_move==Move.Stamp ? .32f : _move==Move.Rewind ? 1.28f : _move==Move.Shutters ? 1.4f : 1.04f)*pace;
            _mark=_hero;
            _bearing=Mathf.Atan2(_hero.y-Center.y,_hero.x-Center.x);
            _gap=_hero.y>Center.y ? 105 : 165;
            _minute=(_turn+1)%3;
            AudioService.PlayCue(_move==Move.Shutters?Sfx.KeyPickup:Sfx.BossBeamCharge,.62f);
        }

        private static Vector2 Unit(float a) => new Vector2(Mathf.Cos(a),Mathf.Sin(a));
        private float Progress => Mathf.Clamp01((_clock-_windup)/_span);
        private Vector2 Hand => Unit(_bearing+(Progress-.5f)*1.85f);
        private float Rail => Center.x+Mathf.Lerp(-119,119,Progress);
        private int TrailIndex => Mathf.RoundToInt((1-Progress)*(_trail.Count-1));
        private static float DistanceToRay(Vector2 p,Vector2 dir,float start)
            => (p-dir*Mathf.Clamp(Vector2.Dot(p,dir),start,Radius)).magnitude;
        private Vector2 FireLine(int i) => Unit((_minute+i*3-3)*Mathf.PI/6);

        private bool Danger()
        {
            Vector2 p=_hero-Center;
            switch(_move)
            {
                case Move.Sweep: return DistanceToRay(p,Hand,0)<10;
                case Move.Stamp: return (_hero-_mark).magnitude<32;
                case Move.Rewind:
                    for(int j=TrailIndex;j<_trail.Count && j<=TrailIndex+3;j++)
                        if((_hero-_trail[j]).magnitude<14) return true;
                    break;
                case Move.Shutters: return Mathf.Abs(_hero.x-Rail)<11 && Mathf.Abs(_hero.y-_gap)>19;
                case Move.Minutes:
                    for(int i=0;i<4;i++)
                        if(DistanceToRay(p,FireLine(i),Radius*Mathf.Clamp01(1-Progress*2))<12) return true;
                    break;
            }
            return false;
        }

        private void Attack(float dt)
        {
            _clock+=dt;
            if(_move==Move.Rewind && _clock<_windup-.34f && _trail.Count<=_clock*18) _trail.Add(_hero);
            if(_clock>=_windup && !_strike)
            {
                _strike=true;
                AudioService.PlayCue(_move==Move.Stamp?Sfx.BossStomp:_move==Move.Rewind?Sfx.Checkpoint:Sfx.BossSwipe);
            }
            if(_strike && _clock<=_windup+_span && Danger() && _hurt<=0)
            {
                _hurt=1.55f;
                AudioService.PlayCue(Sfx.PlayerHurt);
                _health=Mathf.Max(0,_health-(Phase==2?2:1));
                if(_health==0)
                {
                    _history.Add((_hero,_boss,_time));
                    _rewind=0;
                    _fighting=false;
                    _hurt=_hit=0;
                    _objective.text=_vitals.text=_skip.text="";
                    _title.rectTransform.anchorMin=new Vector2(.31f,.95f);
                    _title.rectTransform.anchorMax=new Vector2(.69f,.996f);
                    _title.text="ОБРАТНЫЙ ХОД";
                    _speech="МАГНАТ    Знаешь, Лу, ваша история меня тронула.";
                    GameManager.Instance.Audio.Play(_bell,.9f);
                    return;
                }
            }
            float pause=(_move==Move.Stamp?.33f:.16f)*(Phase==2?.55f:1);
            if(_clock>_windup+_span+pause) BeginAttack();
        }

        private void ReverseFight(float dt)
        {
            float previous=_rewind;
            _rewind+=dt;
            if(previous<2.7f && _rewind>=2.7f)
            {
                _speech="МАГНАТ    Так тронула, что я хочу убить тебя ещё раз.";
                AudioService.PlayCue(Sfx.Checkpoint);
            }
            float sample=(1-ReverseProgress)*(_history.Count-1);
            int i=(int)sample;
            var a=_history[i];
            var b=_history[Mathf.Min(i+1,_history.Count-1)];
            _hero=Vector2.Lerp(a.hero,b.hero,sample-i);
            _boss=Vector2.Lerp(a.boss,b.boss,sample-i);
            _time=Mathf.Lerp(a.time,b.time,sample-i);
            if(_rewind<RewindDuration) return;
            _history.Clear();
            _rewind=-1;
            _nextSample=0;
            _tank=new WaterTank();
            _health=3;
            _life=MaxLife;
            _hero=Center+Vector2.up*80;
            _boss=Center;
            _aim=Vector2.down;
            _jetAge=1;
            BeginFight();
        }

        private void BeginFight()
        {
            _objective.text="ОСВОБОДИТЬ\nОТЦА";
            _skip.text="";
            _title.rectTransform.anchorMin=new Vector2(.77f,.52f);
            _title.rectTransform.anchorMax=new Vector2(.99f,.68f);
            _title.resizeTextMaxSize=44;
            _fighting=true;
            StartPhase(1);
        }

        private void Control(float dt)
        {
            var k=Keyboard.current;
            var pad=Gamepad.current;
            var mouse=Mouse.current;
            var move=pad?.leftStick.ReadValue() ?? Vector2.zero;
            if(k!=null)
            {
                if(k.wKey.isPressed) move.y++;
                if(k.sKey.isPressed) move.y--;
                if(k.aKey.isPressed) move.x--;
                if(k.dKey.isPressed) move.x++;
            }
            move.y=-move.y;
            var next=_hero+Vector2.ClampMagnitude(move,1)*dt*111;
            if((next-_boss).magnitude<32) next=_boss+(next-_boss).normalized*32;
            _hero=Center+Vector2.ClampMagnitude(next-Center,Radius-6);
            Vector2 stick=pad?.rightStick.ReadValue() ?? Vector2.zero;
            if(stick.sqrMagnitude>.08f)
            {
                _aim=new Vector2(stick.x,-stick.y).normalized;
                _padAim=true;
            }
            if(mouse!=null && (mouse.delta.ReadValue()!=Vector2.zero || mouse.leftButton.isPressed || mouse.rightButton.isPressed)) _padAim=false;
            if(!_padAim && mouse!=null &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_viewport,mouse.position.ReadValue(),null,out var local))
            {
                Vector2 d=Center+new Vector2(local.x,-local.y)*(W/_viewport.rect.width)-_hero;
                if(d.sqrMagnitude>1) _aim=d.normalized;
            }
            _jetAge+=dt;
            bool burst=mouse?.rightButton.isPressed==true || pad?.leftTrigger.isPressed==true;
            if(!_tank.Fire(_time,mouse?.leftButton.isPressed==true || pad?.rightTrigger.isPressed==true,burst)) return;
            _jetAge=0;
            _jetFrom=_hero+_aim*11;
            Vector2 delta=_boss-_jetFrom;
            float along=Vector2.Dot(delta,_aim);
            const float range=58;
            bool hit=burst ? WaterTank.InCone(_boss-_hero,_aim,range) :
                along>=0 && delta.sqrMagnitude-along*along<=23*23;
            _jetCount=burst?5:1;
            Vector2 offset=_jetFrom-Center;
            for(int j=0;j<_jetCount;j++)
            {
                Vector2 dir=burst?Unit(Mathf.Atan2(_aim.y,_aim.x)+(j-2)*WaterTank.HalfAngle*.5f):_aim;
                float projection=Vector2.Dot(offset,dir);
                float edge=Mathf.Sqrt(Mathf.Max(0,projection*projection+Radius*Radius-offset.sqrMagnitude))-projection;
                float distance=burst?Mathf.Min(range-11,edge):hit?along:edge;
                _jets[j]=_jetFrom+dir*Mathf.Max(0,distance);
            }
            if(!hit) return;
            _hit=.13f;
            _life=Mathf.Max(0,_life-(burst?9:3));
            if(_life==0)
            {
                _fighting=false;
                _end=0;
                _title.rectTransform.anchorMin=new Vector2(.31f,.95f);
                _title.rectTransform.anchorMax=new Vector2(.69f,.996f);
                _title.color=new Color(1,.8f,.44f);
                _objective.text=_skip.text=_title.text=_vitals.text=_speech="";
                GameManager.Instance.BeginFinale();
                return;
            }
            if(Phase==1 && _life<=MaxLife/2) StartPhase(2);
        }

        private void Update()
        {
            var gm=GameManager.Instance;
            if(_done || gm==null || gm.IsTransitioning || gm.Current?.Id!=GameStateId.LastShift ||
                Time.timeScale<=0 || PauseMenu.BlocksGameplayInput) return;
            float dt=Mathf.Min(.06f,Time.deltaTime);
            _time+=dt;
            if(Rewinding) ReverseFight(dt);
            else if(_end>=0) Midnight(dt);
            else if(!_fighting) Introduction(dt);
            else
            {
                if(_time>=_nextSample)
                {
                    _history.Add((_hero,_boss,_time));
                    _nextSample=_time+.06f;
                }
                _hurt-=dt;
                _hit-=dt;
                _phaseTime+=dt;
                if(_phaseTime>3) _speech="";
                if(Phase==2) _boss=Center+new Vector2(Mathf.Sin(_phaseTime*1.4f)*14,-Mathf.Min(17,_phaseTime*2));
                Control(dt);
                if(!_fighting) { Draw(); return; }
                Attack(dt);
            }
            gm.Dialogue.SetTimedCaption(_speech,_end<0 && _hero.y>H*.72f);
            Draw();
        }

        private void OnDisable()
        {
            if(GameManager.Instance!=null && GameManager.Instance.Dialogue!=null) GameManager.Instance.Dialogue.SetTimedCaption(null);
        }
    }
}
