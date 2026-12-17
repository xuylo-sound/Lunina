using UnityEngine;
using UnityEngine.UI;
using Lunina.UI;

namespace Lunina.Missions
{
    public sealed partial class LastShift
    {
        private const int Gold=0xF4B761, Dark=0x180F21, Fire=0xFF5025, Ivory=0xFFF0B4;
        private readonly Color32[] _image=new Color32[W*H];
        private readonly Color32[] _background=new Color32[W*H];
        private Texture2D _frame;
        private Image _fade,_lou,_father,_magnate,_hug,_gun;
        private Text _stamp;
        private static Color32 Tint(int c) => new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);

        private void SetupArt()
        {
            var view=UiFactory.CreateRect("Clock",_viewport,Vector2.zero,Vector2.one).gameObject.AddComponent<RawImage>();
            view.raycastTarget=false;
            _frame=new Texture2D(W,H,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            view.texture=_frame;
            _father=FinalArt.Layer(_viewport,"CHIKATILOperson");
            _magnate=FinalArt.Layer(_viewport,"MAGNAT");
            _lou=FinalArt.Layer(_viewport,"HEROperson");
            _gun=FinalArt.Layer(_viewport,"GUN");
            _hug=FinalArt.Layer(_viewport,"END");
            _stamp=Label("Stamp",0,0,.12f,.05f,30,Color.white);
            _stamp.text="ОПЛАЧЕНО";
            _fade=UiFactory.CreateImage("Dusk",_viewport,Color.clear,Vector2.zero,Vector2.one);
            Dial(1);
            System.Array.Copy(_image,_background,_image.Length);
        }

        private void OnDestroy()
        {
            if(_frame!=null) Destroy(_frame);
            if(_bell!=null) Destroy(_bell);
        }

        private void Rect(int x,int y,int w,int h,int c)
        {
            Color32 color=Tint(c);
            int end=Mathf.Min(x+w,W),bottom=Mathf.Min(y+h,H);
            for(int j=Mathf.Max(0,y);j<bottom;j++)
            for(int i=Mathf.Max(0,x);i<end;i++) _image[(H-1-j)*W+i]=color;
        }

        private void Disc(Vector2 p,int r,int c)
        {
            for(int j=-r;j<=r;j++)
            {
                int a=(int)Mathf.Sqrt(r*r-j*j);
                Rect((int)p.x-a,(int)p.y+j,2*a+1,1,c);
            }
        }

        private void Stroke(Vector2 a,Vector2 b,int w,int c)
        {
            int steps=Mathf.Max(1,Mathf.CeilToInt((b-a).magnitude));
            for(int i=0;i<=steps;i++)
            {
                Vector2 p=Vector2.Lerp(a,b,i/(float)steps);
                Rect((int)p.x-w/2,(int)p.y-w/2,w,w,c);
            }
        }

        private static readonly string[] Digits={"75557","26227","71747","71717","55711","74717","74757","71111","75757","75717"};
        private void Number(int x,int y,int n,int color)
        {
            if(n>=10) { Number(x-3,y,1,color); x+=3; }
            string s=Digits[n%10];
            for(int j=0;j<5;j++)
            for(int i=0;i<3;i++) if(((s[j]-'0')&(4>>i))!=0) Rect(x+i-1,y+j-2,1,1,color);
        }

        private void Dial(float scale)
        {
            Rect(0,0,W,H,0x160E1C);
            for(int j=0;j<2;j++)
            for(int i=0;i<6;i++)
            {
                int x=j==0 ? i*24 : W-24-i*24;
                Rect(x,0,22,H,0x321A2C);
                Rect(x+3,0,2,H,0x633037);
                for(int y=4;y<H;y+=33)
                {
                    Rect(x+6,y,15,29,0x1F172A);
                    Rect(x+7,y+1,13,2,0x7D433D);
                    Rect(x+8,y+5,11,21,0x432235);
                    Rect(x+10,y+12,7,2,0xB76C45);
                }
            }
            int r=(int)(Radius*scale);
            Disc(Center,r+14,0x100C18);
            Disc(Center,r+10,0xAA5738);
            Disc(Center,r+7,0x472438);
            Disc(Center,r+3,Gold);
            Disc(Center,r+1,0x24172A);
            Disc(Center,r-11,0xAD6247);
            Disc(Center,r-12,0x503043);
            Disc(Center,r-27,0x392238);
            Disc(Center,r-29,0x482741);
            for(int i=0;i<60;i++)
            {
                Vector2 u=Unit(i*Mathf.PI/30);
                Stroke(Center+u*r,Center+u*(r-(i%5==0 ? 9:4)),i%5==0 ? 2:1,Gold);
                if(i%5!=0) continue;
                Stroke(Center+u*16,Center+u*(r-29),1,0x653345);
                Vector2 p=Center+u*(r-19);
                Number((int)p.x,(int)p.y,(i/5+2)%12+1,Ivory);
                Disc(Center+u*(r+8),2,Gold);
            }
            Disc(Center,21,0xB36141);
            Disc(Center,19,0x231929);
        }

        private void Telegraph()
        {
            bool warning=!_strike,active=_clock<=_windup+_span;
            int pulse=Mathf.Sin(_time*18)>0 ? Gold : 0xFD7644;
            if(!active && _move!=Move.Stamp) return;
            switch(_move)
            {
                case Move.Sweep:
                    if(warning) for(int i=-10;i<=10;i++)
                    {
                        var u=Unit(_bearing+i*.0925f);
                        Stroke(Center+u*24,Center+u*Radius,2,Mathf.Abs(i)==10?pulse:0x9F3839);
                    }
                    var tip=Center+Hand*Radius;
                    Stroke(Center,tip,15,Dark);
                    Stroke(Center,tip,10,warning?0x914547:Fire);
                    Stroke(Center,tip,3,Ivory);
                    Disc(tip,8,Gold);
                    break;
                case Move.Stamp:
                    Disc(_mark,32,active?pulse:0x4A2B39);
                    Disc(_mark,30,warning?0x742336:active?Fire:0x301B2C);
                    if(active)
                    {
                        Vector2 top=_mark-Vector2.up*(warning?Mathf.Lerp(88,47,_clock/_windup):15);
                        Stroke(top,top-Vector2.up*19,12,Dark);
                        Disc(top-Vector2.up*18,9,Gold);
                        Stroke(top-Vector2.right*25,top+Vector2.right*25,10,0x7A352F);
                        Stroke(top-Vector2.right*26,top+Vector2.right*26,4,Gold);
                        var anchor=new Vector2(_mark.x/W,1-_mark.y/H);
                        _stamp.rectTransform.anchorMin=anchor-new Vector2(.06f,.025f);
                        _stamp.rectTransform.anchorMax=anchor+new Vector2(.06f,.025f);
                        _stamp.enabled=true;
                    }
                    else Steam(_mark);
                    break;
                case Move.Rewind:
                    for(int i=0;i<_trail.Count;i++)
                    {
                        bool burning=!warning && i>=TrailIndex && i<=TrailIndex+3;
                        if(!warning && i>TrailIndex+3) continue;
                        var p=_trail[i];
                        Disc(p,burning?14:6,burning?Fire:0xBA5363);
                        Disc(p,burning?6:2,burning?Ivory:pulse);
                    }
                    break;
                case Move.Shutters:
                    for(int x=135;x<350;x+=13)
                    {
                        Rect(x,(int)_gap-19,8,2,0x52F3FF);
                        Rect(x,(int)_gap+18,8,2,0x52F3FF);
                    }
                    for(int s=-1;s<=1;s+=2)
                    {
                        float y=_gap+s*24;
                        Stroke(new Vector2(120,y),new Vector2(360,y),2,pulse);
                        for(int bar=-1;bar<=1;bar++)
                        {
                            float x=Rail+bar*5;
                            Stroke(new Vector2(x,y),new Vector2(x,s<0?25:245),4,Dark);
                            Stroke(new Vector2(x,y),new Vector2(x,s<0?25:245),2,warning?Gold:Fire);
                        }
                        Rect((int)Rail-8,(int)y-2,17,5,Ivory);
                    }
                    break;
                case Move.Minutes:
                    for(int i=0;i<4;i++)
                    {
                        var u=FireLine(i);
                        var p=Center+u*89;
                        Stroke(Center,Center+u*Radius,20,0x692333);
                        Stroke(Center,Center+u*Radius,3,pulse);
                        if(!warning)
                        {
                            var tail=Center+u*(Radius*Mathf.Clamp01(1-Progress*2));
                            Stroke(tail,Center+u*Radius,16,Fire);
                            Stroke(tail,Center+u*Radius,7,Ivory);
                        }
                        Disc(p,8,Fire);
                        Number((int)p.x,(int)p.y,(i*3+_minute+11)%12+1,Ivory);
                    }
                    break;
            }
        }

        private void Steam(Vector2 origin)
        {
            for(int i=0;i<9;i++)
            {
                float age=(_time*1.45f+i*.23f)%1;
                Disc(origin+new Vector2(Mathf.Sin(i*13+age)*15,-34*age),1+(int)(age*3),age>.6f?0x9C8890:0xFCE1C0);
            }
        }

        private void Glasses(int x,int y)
        {
            Rect(x-11,y-1,23,2,Gold);
            foreach(int dx in new[]{-7,7})
            {
                var p=new Vector2(x+dx,y);
                Disc(p,6,Gold); Disc(p,5,Dark);
                if(_end<0) {Disc(p,3,Fire); Disc(p+Vector2.up,2,Ivory);}
            }
        }

        private void Clockwork()
        {
            if (!_fighting && _introIndex==0) return;
            Vector2 hub=_boss+new Vector2(0,-23);
            float angle=_time*(.22f+Phase*.14f);
            float radius=35+Phase*2+Mathf.Sin(_time*3);
            // Two counter-rotating brass rings and a fan of lifted clock hands.
            for(int side=-1;side<=1;side+=2)
            for(int i=0;i<5;i++)
            {
                float a=-.04f-i*.23f+.055f*Mathf.Sin(_time*3+i);
                Vector2 dir=new Vector2(side*Mathf.Cos(a),Mathf.Sin(a));
                Vector2 tip=hub+dir*(46+Phase*4+i*2);
                Stroke(hub,tip,6,Dark);
                Stroke(hub,tip,3,0xAD673E);
                Stroke(hub,tip,1,Gold);
                Disc(tip,3,Dark);
                Disc(tip,2,Phase==2?0xE17BFF:Ivory);
            }
            for(int i=0;i<72;i++)
            {
                var u=Unit(angle+i*Mathf.PI/36);
                Stroke(hub+u*(radius-3),hub+u*(radius+(i%3==0?4:0)),3,0x8E4B39);
                Stroke(hub+u*(radius-1),hub+u*radius,2,Gold);
                if(i%6==0)
                {
                    var v=Unit(i*Mathf.PI/36-angle);
                    Disc(hub+v*(radius-5),2,Phase>1?0xDE97FF:Ivory);
                }
            }
            for(int i=0;i<12*Phase;i++)
            {
                float t=Mathf.Repeat(_time*.59f+i*.618f,1);
                int x=(int)hub.x+(int)(Mathf.Sin(38*i+t*2)*42);
                Rect(x,(int)(hub.y+16-69*t),1,2,i%3==0?Ivory:0xD489FE);
            }
        }

        private void Spray()
        {
            if(_jetAge>=.16f) return;
            for(int j=0;j<_jetCount;j++) DrawJet(_jets[j]);
        }

        private void DrawJet(Vector2 end)
        {
            var delta=end-_jetFrom;
            var normal=Vector2.Perpendicular(delta.normalized);
            float fade=1-_jetAge/.16f;
            var last=_jetFrom;
            int n=Mathf.CeilToInt(delta.magnitude/3);
            for(int i=1;i<=n;i++)
            {
                float t=i/(float)n;
                var point=_jetFrom+delta*t+normal*Mathf.Sin(i*.82f+_time*50)*1.4f;
                Stroke(last,point,2+(int)(3*fade),0x179CDF);
                Stroke(last,point,1,0xCAFFFF);
                if(i%3==0) Disc(point+normal*(i%2==0?3:-3),1,0x79E9FF);
                last=point;
            }
            for(int i=0;i<8;i++) Disc(end+Unit(i*.7854f)*(4+11*(1-fade)),1,0x97F6FF);
        }

        private void Magnate()
        {
            int x=(int)_boss.x,y=(int)_boss.y+(int)(Mathf.Sin(_time*4)*2);
            if(_end>=0 && _end>1.4f)
            {
                Glasses(260,154);
                if(_end<2.7f) Steam(_boss);
                return;
            }
            if(!_fighting && _introIndex==0) return;
            float collapse=_end<0 ? 0 : Mathf.Clamp01(_end/1.4f);
            float growth=_introIndex==1 ? Mathf.SmoothStep(.3f,1,_introAge*2) : 1;
            FinalArt.Place(_magnate,W,H,new Vector2(x,y-13+collapse*25),(92+Phase*3)*growth*(1-.7f*collapse));
            _magnate.color=_hit>0 ? new Color(.46f,.91f,1) :
                new Color(1,Phase==2?.56f:1,Phase==2?.43f:1,1-collapse);
            if(Phase==2)
            {

                if(_phaseTime<2) Steam(_boss);
            }
            if(_end>=0)
            {
                Steam(_boss);
                for(int i=0;i<52;i++)
                    Rect(x-24+(i*19)%49,y-32+(int)(_end*32)+i%14,4,5,Dark);
            }
        }

        private void Person(Vector2 p,bool father,float scale=1)
        {
            FinalArt.Place(father?_father:_lou,W,H,p-Vector2.up*((father?6:3)*scale),
                (father?41:28)*scale);
        }

        private void DrawGun()
        {
            FinalArt.Place(_gun,W,H,_hero+_aim*11,9);
            float angle=Mathf.Atan2(-_aim.y,_aim.x)*Mathf.Rad2Deg;
            bool right=_aim.x>0;
            _gun.rectTransform.localScale=new Vector3(right?-1:1,1,1);
            _gun.rectTransform.localRotation=Quaternion.Euler(0,0,right?angle:angle-180);
        }

        private void ReverseDial()
        {
            float t=ReverseProgress;
            // Screen coordinates grow downwards. Decreasing angles run counterclockwise.
            float angle=-Mathf.PI*.5f-t*8*Mathf.PI;
            for(int i=8;i>=0;i--)
            {
                var tip=Center+Unit(angle+i*.066f)*(Radius-3);
                Stroke(Center,tip,i==0 ? 4 : 1,i==0 ? 0xAEFCFF : 0x466182);
            }
            Stroke(Center,Center+Unit(-1.68f-t*2*Mathf.PI)*74,4,Gold);
            for(int i=0;i<60;i++)
            {
                var u=Unit(i*Mathf.PI/30);
                Stroke(Center+u*(Radius+2),Center+u*(Radius+(i%5==0?12:6)),2,
                    i<60*(1-t) ? 0x89F7FF : 0x593B68);
            }
            int cursor=(int)((1-t)*(_history.Count-1));
            for(int j=1;j<=12 && cursor+j<_history.Count;j++)
                Disc(_history[cursor+j].hero,Mathf.Max(1,5-j/3),j<5 ? 0x7DEFFC : 0x426585);
            for(int i=0;i<5;i++)
            {
                int y=(int)(H*Mathf.Repeat(.2f*i-_rewind*.38f,1));
                Rect(0,y,W,1,0x604377);
            }
        }

        private void Draw()
        {
            if(_hud.gameObject.activeSelf!=_fighting) _hud.gameObject.SetActive(_fighting);
            if(_fighting)
            {
                _vitals.text=_tank.Ammo;
                _vitals.color=_tank.Remaining(_time)>0?new Color(0,1,1,.65f):Color.cyan;
                for(int i=0;i<_hearts.Length;i++) _hearts[i].sprite=Lunina.Vfx.PixelArt.Heart(i<_health);
                _bossFill.anchorMax=new Vector2(_life/(float)MaxLife,1);
            }
            System.Array.Copy(_background,_image,_image.Length);
            _stamp.enabled=false;
            _father.enabled=_lou.enabled=_magnate.enabled=_gun.enabled=_hug.enabled=false;
            if(_end>=0) FinaleArt();
            else
            {
                var pivot=new Vector2(240,29);
                if(Rewinding) ReverseDial();
                else
                {
                    Stroke(Center,pivot,3,0xA7543E);
                    Stroke(Center,Center+Unit(-1.68f)*95,3,Gold);
                }
                Person(pivot,true);
                Stroke(pivot+new Vector2(-11,-4),pivot+new Vector2(11,-4),3,Gold);
                Clockwork();
                if(_fighting) Telegraph();
                Magnate();
                if(_hurt<=0 || (int)(_time*11)%2==0) Person(_hero,false);
                if(_fighting)
                {
                    DrawGun();
                    Spray();
                }
            }
            _frame.SetPixels32(_image);
            _frame.Apply(false);
        }
    }
}
