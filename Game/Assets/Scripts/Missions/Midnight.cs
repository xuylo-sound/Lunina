using Lunina.Core;
using UnityEngine;

namespace Lunina.Missions
{
    public sealed partial class LastShift
    {
        private void Midnight(float dt)
        {
            _end+=dt;
            // Keep the visual clock timing while OUTRO plays alone.
            if(_chimes<12 && _end>=2+_chimes*1.55f) _chimes++;
            if(_end<5.5f) _speech="";
            else if(_end<9) _speech="ОТЕЦ    Ну вот. Теперь я могу не работать на банк.";
            else if(_end<11.7f) _speech="ЛУ    И что ты теперь будешь делать?";
            else if(_end<15.7f) _speech="ОТЕЦ    Для начала хотел бы обнять сына. Ты мне телефон в ухо вдавил.";
            else if(_end<21) _speech="";
            else if(_end<24) _speech="ОТЕЦ    Лу, поставь чайник. Я скоро…";
            else if(_end<27) _speech="ЛУ    Я подожду. Вместе пойдём.";
            else _speech="";
            _title.text=_end>=17 ? "" : "ПАПА     •     "+System.TimeSpan.FromSeconds(_time).ToString(@"mm\:ss");
            _fade.color=new Color(0,0,0,Mathf.InverseLerp(30,32,_end));
            if(_end<32) return;
            _done=true;
            EventBus.Publish(new MissionCompletedEvent { Mission=MissionId.LastShift });
        }

        private void FinaleArt()
        {
            float lift=Mathf.SmoothStep(0,1,(_end-19)/11);
            float zoom=1-.47f*lift;
            if(lift>0) Dial(zoom);
            Stroke(Center,Center+Unit(Mathf.Lerp(-1.68f,-Mathf.PI/2,Mathf.Clamp01(_end/2)))*96*zoom,3,Gold);
            if(_end<19)
            {
                Magnate();
                float a=Mathf.Min(_end,4)*3.14f;
                var grip=new Vector2(240,23);
                Stroke(grip-Unit(a)*12,grip+Unit(a)*12,3,Gold);
            }
            if(_chimes==12)
            {
                float light=Mathf.Clamp01((_end-19)/1.9f);
                for(int y=0;y<160;y++)
                {
                    int width=(int)((22+y*.36f)*light);
                    Rect(240-width,y,width*2,1,0xBE763F);
                    Rect(240-width*3/4,y,width*3/2,1,0xFFD789);
                    Rect(240-width/2,y,width,1,0xFFF1C5);
                }
                for(int j=0;j<Mathf.Min(13,(int)((_end-19)*5));j++)
                {
                    Rect(209+j,124-j*10,62-2*j,6,Gold);
                    Rect(209+j,122-j*10,62-2*j,4,0xFFFFE2);
                }
                for(int i=0;i<48;i++)
                {
                    int x=240+(int)(Mathf.Sin(15*i+_time*.35f)*95);
                    Rect(x,166-(int)((i*37+_time*22)%165),2,2,Ivory);
                }
            }
            float approach=Mathf.SmoothStep(0,1,(_end-3.5f)/3);
            float hug=Mathf.SmoothStep(0,1,(_end-15.6f)/1.3f);
            float leave=Mathf.SmoothStep(0,1,(_end-26.6f)/4);
            float step=Mathf.SmoothStep(0,1,(_end-20)/1.2f)-Mathf.SmoothStep(0,1,(_end-25)/1.2f);
            Vector2 dad=Vector2.Lerp(new Vector2(240,29),Center+Vector2.right*(14-9*hug),approach);
            Vector2 son=Vector2.Lerp(_hero,Center-Vector2.right*(14-9*hug),approach);
            dad.y-=step*11+leave*99;
            son.y-=leave*99;
            if(_end>=15.6f && _end<20)
            {
                float close=Mathf.SmoothStep(0,1,Mathf.Clamp01((_end-15.6f)*2));
                float pullBack=Mathf.SmoothStep(0,1,Mathf.Clamp01(_end-19));
                FinalArt.Place(_hug,W,H,Center,Mathf.Lerp(42,147,close*(1-pullBack)));
            }
            else
            {
                float scale=zoom*(1-.45f*leave);
                Person(dad,true,scale);
                Person(son,false,scale);
            }
        }
    }
}
