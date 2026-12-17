using UnityEngine;
using Lunina.UI;
using UnityEngine.UI;

namespace Lunina.Missions
{
    public sealed partial class LowerArchive
    {
        private const int W=384,H=216,F=203,Mid=103;
        private readonly Color32[] _pixels=new Color32[W*H];
        private readonly float[] _depth=new float[W];
        private Texture2D _frame;
        private RawImage _screen;
        private Image _hands,_keeper,_lou;
        private static Color32 Ink(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        private static Color32 Shade(int rgb,int light) => new Color32(
            (byte)(((rgb>>16)*light)>>8),(byte)((((rgb>>8)&255)*light)>>8),(byte)(((rgb&255)*light)>>8),255);

        private void InitScreen(Transform ui)
        {
            _screen=UiFactory.CreateRect("View",ui,Vector2.zero,Vector2.one).gameObject.AddComponent<RawImage>();
            _frame=new Texture2D(W,H,TextureFormat.RGBA32,false) {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            _screen.texture=_frame;
            _screen.uvRect=new Rect(0,1,1,-1);
            _screen.raycastTarget=false;
            _hands=FinalArt.Layer(ui,"OT_BEDRA");
            _keeper=FinalArt.Layer(ui,"CHIKATILOperson");
            _lou=FinalArt.Layer(ui,"HEROperson");
            DrawView();
        }

        private void OnDestroy()
        {
            if(_frame!=null) Destroy(_frame);
            if(_alarm!=null) Destroy(_alarm);
            if(_hiss!=null) Destroy(_hiss);
        }

        private void Present()
        {
            _frame.SetPixels32(_pixels);
            _frame.Apply(false);
        }

        // DDA returns camera depth for screen rays, world distance for unit rays.
        private float Trace(Vector2 start,Vector2 ray,out int x,out int y,out bool side)
        {
            x=(int)start.x;
            y=(int)start.y;
            int sx=ray.x<0?-1:1, sy=ray.y<0?-1:1;
            float dx=1/Mathf.Max(.000001f,Mathf.Abs(ray.x)), dy=1/Mathf.Max(.000001f,Mathf.Abs(ray.y));
            float tx=(sx>0?x+1-start.x:start.x-x)*dx, ty=(sy>0?y+1-start.y:start.y-y)*dy;
            float distance;
            do
            {
                side=ty<tx;
                if(side) { y+=sy; distance=ty; ty+=dy; }
                else { x+=sx; distance=tx; tx+=dx; }
            } while(!Wall(x,y));
            return distance;
        }

        private int Stone(int x,int y,int u,int v,int pulse)
        {
            if(x==ExitX && y==ExitY)
            {
                int edge=Mathf.Min(u,63-u);
                if(edge<4 || v<4 || v>60) return 0xF39846;
                if(edge>29 || v==12 || v==53) return 0x301A30;
                if(edge>23 && v>28 && v<40) return 0xFFE3A2;
                return u%5==1 ? 0xAC4538 : 0x65223B;
            }
            // Embossed ribs, brass rails and furnace openings.
            if(v<=4 || v>58) return v==4 || v==59 ? 0xCE6845 : 0x281B2D;
            if(u<5 || u>58) return u==2 || u==61 ? 0xA35B47 : 0x402636;
            if(v==8 || v==49) return 0xD4814B;
            if(v>50 && v<58)
            {
                if(u%16==6 || u%16==7) return 0xFBA84F;
                return v==52 ? 0x996041 : v<56 ? 0x503042 : 0x23182E;
            }
            if(x>=15 && x<=17 && v<39)
            {
                int a=u-32,b=v-23,r=a*a+b*b;
                if(r<196)
                {
                    if(r>144) return 0xE9A050;
                    float phase=_time*(x==16 ? 1.2f : .33f)+y;
                    if((Mathf.Abs(a*Mathf.Cos(phase)+b*Mathf.Sin(phase))<1 &&
                        a*Mathf.Sin(phase)-b*Mathf.Cos(phase)>0) || (a>=0 && b==0)) return 0x271934;
                    return 0xFFDE93;
                }
            }
            if(x>=8 && x<15 && v<42)
            {
                int cable=(u+4)%21;
                int drop=20+(u/21)*6;
                if(v<drop && cable<2) return 0x151322;
                if(v>=drop && v<drop+8 && (cable<13 && (v<drop+3 || cable<4 || cable>8)))
                    return v==drop ? 0xF1C494 : 0x241527;
            }
            else if((x+y)%3!=0 && v>15 && v<48 && u>13 && u<51)
            {
                if(u%8<3 || v<=18 || v>45) return 0x261322;
                return v>38+pulse ? 0xFFCD55 : v>31+pulse ? 0xFF641C : v>23+pulse ? 0xB12D27 : 0x531C2E;
            }
            int seam=(u+v/8*12)%24;
            if(seam==0 || v%8==0) return 0x2A1D2C;
            if(v%8==1) return 0x92515A;
            return ((u*13+v*7)%9)<4 ? 0x62364B : 0x713E4D;
        }

        private void Floor(Vector2 right)
        {
            for(int row=0;row<H;row++)
            {
                int dy=row-Mid;
                float d=F*.5f/Mathf.Max(1,Mathf.Abs(dy));
                Vector2 step=right*(d/F);
                var p=_pos+_dir*d-step*(W/2);
                int light=(int)(240/(1+.19f*d));
                for(int col=0;col<W;col++,p+=step)
                {
                    int x=(int)p.x,y=(int)p.y,u=((int)(p.x*64))&63,v=((int)(p.y*64))&63;
                    int color;
                    if(dy<0)
                    {
                        color=u<4 || v<4 ? 0x522539 : u==5 || v==5 ? 0xBF4733 : 0x241A30;
                        if((x+y)%3==0 && u>13 && u<51 && v>25 && v<39)
                            color=u%9<2 ? 0x25142D : v<29 ? 0xF5682A : 0xFFD185;
                    }
                    else
                    {
                        color=u==0 || v==0 ? 0xFF6825 : u<3 || v<3 ? 0x772F31 :
                            ((u/16+v/16)%2==0 ? 0x584151 : 0x503849);
                        if(x>=18 && x<=21 && y==3)
                            color=u%8<2 || v%12<3 ? 0x938181 : 0xC33B19;
                        if(!Wall(x,y))
                        {
                            byte shape=_wire[x,y];
                            int mark=-1;
                            if(Mathf.Abs(v-14)<5 && (shape&(u>=14?1:8))!=0) mark=u;
                            if(Mathf.Abs(u-14)<5 && (shape&(v>=14?2:4))!=0) mark=v;
                            if(mark>=0)
                            {
                                int cross=Mathf.Min(Mathf.Abs(v-14),Mathf.Abs(u-14));
                                color=mark%32<10 ? 0xFFFFEB : mark%32==10 ? 0xD6A058 :
                                    cross==2 ? 0x45506B : 0x101327;
                            }
                        }
                    }
                    _pixels[row*W+col]=Shade(color,light);
                }
            }
        }

        private void DrawView()
        {
            Vector2 right=Vector2.Perpendicular(_dir);
            Floor(right);
            for(int col=0;col<W;col++)
            {
                var ray=_dir+right*((col-W/2)/(float)F);
                float d=Trace(_pos,ray,out int x,out int y,out bool side);
                _depth[col]=d;
                int u=((int)((side?_pos.x+ray.x*d:_pos.y+ray.y*d)*64))&63;
                float glow=.5f+.5f*Mathf.Sin(_time*4+x+y);
                int light=(int)((side?214+30*glow:254)/(1+.098f*d));
                int pulse=(int)(4*Mathf.Sin(_time*7+u*.4f));
                int top=Mathf.Max(0,(int)(Mid-F*.5f/d)), end=Mathf.Min(H,(int)(Mid+F*.5f/d)+1);
                for(int row=top;row<end;row++)
                {
                    int v=Mathf.Clamp(32+(int)((row-Mid)*d*64/F),0,63);
                    int tone=Stone(x,y,u,v,pulse);
                    if(tone==0xFF641C || tone==0xFFCD55)
                    {
                        _pixels[row*W+col]=Ink(tone);
                        continue;
                    }
                    _pixels[row*W+col]=Shade(tone,tone>=0xFF0000 ? Mathf.Max(175,light) : light);
                }
            }
            foreach(var e in _foes)
            {
                if(Dormant(e)) continue;
                Vector2 to=e.Pos-_pos;
                float d=Vector2.Dot(to,_dir);
                if(d<.2f) continue;
                int cx=W/2+(int)(Vector2.Dot(to,right)*F/d), size=(int)(F*1.09f/d);
                int bottom=Mid+(int)(F*.48f/d);
                for(int col=Mathf.Max(0,cx-size/2);col<Mathf.Min(W,cx+size/2);col++)
                {
                    if(_depth[col]<=d) continue;
                    int u=(col-cx)*32/size;
                    for(int row=Mathf.Max(0,bottom-size);row<Mathf.Min(H,bottom);row++)
                    {
                        int v=(bottom-row)*32/size;
                        int ink=Demon(u,v,e.Heat,e.Steam);
                        if(ink!=0) _pixels[row*W+col]=Ink(ink);
                    }
                    if(e.Heat>0) _depth[col]=d;
                }
            }
            Hands();
            if(_hurt>1)
            {
                for(int i=0;i<W*H;i++)
                    if(i%W<9 || i%W>W-10 || i/W<8 || i/W>H-26) _pixels[i]=Ink(0xCF3542);
            }
            Present();
        }

        private int Demon(int u,int v,int heat,float steam)
        {
            int a=Mathf.Abs(u);
            if(steam>0 && (u*17+v*31+(int)(_time*80))%11==0 && a<10 && v<27) return 0xC3FAFF;
            if(heat==0)
            {
                if(u>=-3 && u<=3 && v>1 && v<7) return v==4 && a<2 ? 0x773355 : 0xFFDEA1;
                return a<12 && v<4-a/4 ? 0x312434 : 0;
            }
            int fire=(int)(Mathf.Sin(_time*12+u*1.45f)*2)+(heat+1)/2;
            if(a>5 && a<=11 && v>19 && v<30 && a==6+(v-19)/2) return 0xFFECC5;
            if(v>17 && v<27+fire-a/2 && a<8)
            {
                if(v>18 && v<23 && a>0 && a<6 && v>=18+a/2) return 0xFFFBE1;
                return v<23 ? 0x45152C : v<25+fire-a/2 ? 0xFFBB29 : 0xFF4820;
            }
            if(v>13 && v<=17 && a<6) return a%2==0 && v>15 ? 0xFFE0A5 : 0x291226;
            if(v>=6 && v<=15 && a<5+v/4) return a<3 && v>7 ? 0xFFF57F : a<5 ? 0xFF8C12 : 0xD83123;
            if(a>=7 && a<14 && v>4+fire/2 && v<16-(a-8)/2) return v<9 ? 0xFFCE47 : 0xA62A29;
            if(v<7 && a>1 && a<7) return v<2 ? 0xFF5424 : 0x722037;
            return 0;
        }
    }
}
