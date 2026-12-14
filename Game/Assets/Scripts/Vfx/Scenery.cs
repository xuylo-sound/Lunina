using Lunina.Core;
using UnityEngine;

namespace Lunina.Vfx
{
    // One cached, point-sampled illustration per set. No scene colliders or pathfinding tiles are changed.
    internal static partial class PixelArt
    {
        private sealed class Sheet
        {
            public readonly int W, H;
            public readonly Color32[] Data;
            public Sheet(int w, int h) { W = w; H = h; Data = new Color32[w*h]; }

            public void Dot(int x, int y, Color32 c)
            {
                if ((uint)x < W && (uint)y < H) Data[y*W+x] = c;
            }

            public void Box(int x, int y, int w, int h, Color32 c)
            {
                for (int j = Mathf.Max(0,y); j < Mathf.Min(H,y+h); j++)
                for (int i = Mathf.Max(0,x); i < Mathf.Min(W,x+w); i++) Data[j*W+i] = c;
            }

            public void Line(int x, int y, int x2, int y2, Color32 c)
            {
                int n = Mathf.Max(1, Mathf.Abs(x-x2), Mathf.Abs(y-y2));
                for (int i=0; i<=n; i++)
                    Dot(x+Mathf.RoundToInt((x2-x)*(float)i/n),y+Mathf.RoundToInt((y2-y)*(float)i/n),c);
            }

            public void Ring(int x, int y, int r, Color32 c, bool solid=false)
            {
                for(int j=-r;j<=r;j++)
                {
                    int u=Mathf.RoundToInt(Mathf.Sqrt(r*r-j*j));
                    if(solid) Box(x-u,y+j,2*u+1,1,c);
                    else
                    {
                        Dot(x-u,y+j,c); Dot(x+u,y+j,c);
                        Dot(x+j,y-u,c); Dot(x+j,y+u,c);
                    }
                }
            }

            public void Clock(int x,int y,int r,Color32 rim,Color32 accent)
            {
                Ring(x,y,r,rim); Ring(x,y,r-3,rim); Ring(x,y,r*3/4,rim);
                for (int i=0;i<60;i++)
                {
                    float a=i*Mathf.PI/30;
                    int d=r-5, k=d-(i%5==0?r/8:1);
                    Line(x+Mathf.RoundToInt(d*Mathf.Sin(a)),y+Mathf.RoundToInt(d*Mathf.Cos(a)),
                        x+Mathf.RoundToInt(k*Mathf.Sin(a)),y+Mathf.RoundToInt(k*Mathf.Cos(a)),i%5==0?accent:rim);
                }
                Line(x,y,x-r/10,y+r*4/5,accent); Line(x,y,x,y+r/2,accent);
                Line(x,y,x+r/3,y-r/3,rim); Ring(x,y,2,accent,true);
            }
        }

        private static Color32 Ink(int rgb, byte a=255) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,a);

        private static Sprite Illustration(string key, int w, int h, System.Action<Sheet> paint, bool unit = false)
        {
            if (Cache.TryGetValue(key,out var sprite) && sprite!=null) return sprite;
            var sheet=new Sheet(w,h);
            paint(sheet);
            if (unit)
            {
                // Scaled, unit-square scene roots need unit sprites. Keep collider dimensions intact.
                var square = new Color32[w*w];
                for(int y=0;y<w;y++)
                    System.Array.Copy(sheet.Data, y*h/w*w, square, y*w, w);
                return Make(key,w,w,w,square);
            }
            return Make(key,w,h,16,sheet.Data);
        }

        private static void Layer(Sprite sprite, float x, float y, int order)
        {
            var sr=new GameObject(sprite.name).AddComponent<SpriteRenderer>();
            sr.transform.position=new Vector3(x,y,0);
            sr.sortingOrder=order;
            sr.sprite=sprite;
        }

        private static void Skin(SpriteRenderer sr,Sprite sprite)
        {
            // Keep the original root and scale: the boss uses both to calculate the attack lanes.
            sr.sprite=sprite;
            sr.drawMode=SpriteDrawMode.Simple;
            sr.color=Color.white;
        }

        private static void Decorate(string scene)
        {
            switch(scene)
            {
                case SceneNames.MainMenu:
                    Layer(Illustration("Midnight",448,184,s=>Sky(s,true)),0,0,-40);
                    break;
                case SceneNames.MountOlympus:
                    Layer(Illustration("Observatory",768,368,s=>Sky(s,false)),0,0,-40);
                    foreach(var sr in Object.FindObjectsOfType<SpriteRenderer>())
                    {
                        if(sr.name=="Foot" || sr.name=="Hand")
                        {
                            bool foot=sr.name=="Foot";
                            Skin(sr,Illustration(foot?"Boot":"Gauntlet",foot?64:48,32,s=>Brass(s,foot),true));
                        }
                        if(sr.name=="Summit" || sr.name.StartsWith("Ledge "))
                            Skin(sr,Illustration(sr.name=="Summit"?"Roof":"Cornice",sr.name=="Summit"?576:64,sr.name=="Summit"?48:8,Platform,true));
                    }
                    break;
                case SceneNames.Stairs:
                    Layer(Illustration("The exchange",384,704,Shaft),12,-21,-27);
                    foreach(var sr in Object.FindObjectsOfType<SpriteRenderer>())
                    {
                        if(sr.name=="Ledge") Skin(sr,Illustration("Step",16,5,Platform,true));
                        if(sr.name=="Moving Ledge") Skin(sr,Illustration("Lift",48,6,Platform,true));
                    }
                    break;
                case SceneNames.BankHeist:
                    Layer(Illustration("Bank inlay",480,208,Bank),15,-5.5f,-8);
                    break;
                case SceneNames.Alleys:
                    Layer(Illustration("Road markings",640,224,Street),20,-6,-8);
                    break;
                case SceneNames.Dungeon:
                    Layer(Illustration("Switchboard",544,208,Prison),17,-5.5f,-8);
                    break;
            }
        }

        private static void Sky(Sheet s,bool menu)
        {
            var random=new System.Random(2359);
            int w=s.W,h=s.H;
            for(int y=0;y<h;y++)
            {
                var shade=Color.Lerp(menu?Ink(0x612434):Ink(0xD17B71),menu?Ink(0x110F20):Ink(0x191733),Mathf.Clamp01((float)y/h*1.32f));
                s.Box(0,y,w,1,shade);
            }
            for(int n=0;n<340;n++)s.Dot(random.Next(w),random.Next(h),Ink(0xCA9895));
            if(menu)
            {
                int cx=w/2-47,cy=h/2+12;
                s.Ring(cx,cy,62,Ink(0x462035),true);
                s.Clock(cx,cy,62,Ink(0x854150),Ink(0xE99769));
                s.Ring(cx,cy,68,Ink(0x632D40));
            }
            else
            {
                s.Clock(w/2-144,h/2+80,48,Ink(0xDD9684),Ink(0xFFE6A5));
                for(int i=0;i<30;i++)
                {
                    int x=random.Next(w),y=random.Next(h/2,h*3/4);
                    s.Box(x,y,random.Next(16,74),1,Ink(0xA96978));
                }
            }
            for(int z=0;z<3;z++)
            {
                var shade=menu?Ink(new[]{0x37182C,0x231325,0x120E19}[z]):Ink(new[]{0x613959,0x402D50,0x241D38}[z]);
                for(int x=0;x<w;)
                {
                    int b=random.Next(9,25);
                    int top=(int)(h*(menu ? .15f:.27f))+random.Next(h/7)-z*h/17;
                    s.Box(x,0,b,top,shade);s.Box(x+2,top,b/2,3,shade);
                    if(random.Next(3)==0) s.Box(x+4,top,1,random.Next(6,23),shade);
                    for(int j=top-4;j>0;j-=5)
                    for(int i=x+2;i<x+b-2;i+=4)
                        if(random.Next(7)==0)s.Box(i,j,2,2,random.Next(4)==0?Ink(0xDD8154):Ink(0x814655));
                    x+=b+1;
                }
            }
        }

        private static void Platform(Sheet s)
        {
            int top=s.H-1;
            s.Box(0,0,s.W,s.H,Ink(0x281C31));
            for(int i=0;i<s.W;i+=16)
            {
                s.Box(i+1,1,15,s.H-2,Ink(0x614554));
                s.Box(i+1,top-3,15,2,Ink(0xAE7157));
                s.Box(i,top,16,1,Ink(0xFFCE8D));
                if(top>6)s.Dot(i+8,top-5,Ink(0xFFAC66));
                if(top>20)
                {
                    s.Box(i+3,0,10,top-10,Ink(0x322235));
                    s.Box(i+1,top-8,15,1,Ink(0xDA955F));
                }
            }
        }

        private static void Brass(Sheet s,bool foot)
        {
            var dark=Ink(0x231828); var mid=Ink(0x935039); var light=Ink(0xE8A95F);
            void Plate(int x,int y,int w,int h)
            {
                s.Box(x,y,w,h,dark);s.Box(x+1,y+2,w-2,h-3,mid);
                s.Box(x+2,y+h-3,w-4,2,light);s.Box(x+1,y+2,w-2,2,Ink(0x583039));
                s.Dot(x+3,y+h-2,Ink(0xFFF0B7));
            }
            if(foot)
            {
                Plate(1,2,62,14);Plate(17,9,38,12);Plate(30,12,32,20);
                for(int x=1;x<62;x+=8)s.Box(x,0,7,4,dark);
                for(int i=0;i<4;i++)s.Line(11+i*5,6,17+i*5,15,light);
            }
            else
            {
                Plate(10,4,36,26);
                for(int j=0;j<4;j++) Plate(1+Mathf.Abs(2-j)*2,1+j*7,18,8);
                Plate(11,20,19,11);
                Plate(37,2,11,28);
            }
            int cx=foot?46:29;
            s.Ring(cx,16,11,dark,true);s.Ring(cx,16,9,light);
            s.Ring(cx,16,6,Ink(0xBE4A33),true);
            s.Ring(cx,16,3,Ink(0xFFE4A0),true);
        }

        private static void Shaft(Sheet s)
        {
            for(int x=24;x<384;x+=56)
            {
                s.Box(x,0,7,704,Ink(0x221A30));s.Box(x+7,0,1,704,Ink(0x47273B));
                for(int y=0;y<704;y+=48)s.Box(x-2,y,12,4,Ink(0x372137));
            }
            for(int y=24;y<700;y+=144)
            {
                int x=y%288==24?110:260;
                s.Ring(x,y+47,66,Ink(0x23182E),true);
                s.Clock(x,y+47,64,Ink(0x603048),Ink(0x99504F));
                for(int j=-1;j<=1;j+=2)
                for(int k=0;k<110;k+=5)
                    s.Ring(x+j*60,y+47-k,2,Ink(0x68394D));
            }
        }

        private static void Bank(Sheet s)
        {
            var brass=Ink(0xBD9054,135);
            foreach(int x in new[]{116,347})
            {
                s.Clock(x,143,41,Ink(0x997F59,135),brass);
                for(int j=-1;j<=1;j+=2)
                {
                    s.Box(x-75,143+45*j,150,1,brass);
                    s.Box(x+60*j,138,3,11,brass);
                    s.Box(x+55*j,143,13,1,brass);
                }
            }
            for(int x=20;x<465;x+=8)s.Box(x,43,5,1,brass);
            for(int x=250;x<440;x+=24)s.Box(x,63,12,2,brass);
            s.Box(305,64,13,16,Ink(0x71354A));
        }

        private static void Street(Sheet s)
        {
            var stripe=Ink(0xDAB47F,150);
            for(int x=18;x<620;x+=30)s.Box(x,84,17,2,stripe);
            for(int x=0;x<8;x++)s.Box(480+x*7,66,4,35,Ink(0xACC6D5,95));
            foreach(int x in new[]{42,229,407,570})
            {
                s.Ring(x,73,7,Ink(0x141829),true);
                s.Ring(x,73,7,Ink(0x586579));
                for(int y=-4;y<6;y+=2)s.Box(x-4,73+y,9,1,Ink(0x536076));
            }
            for(int x=100;x<592;x+=210)
            {
                s.Line(x,78,x+6,85,stripe);s.Line(x+6,85,x,92,stripe);
                s.Line(x+5,78,x+11,85,stripe);s.Line(x+11,85,x+5,92,stripe);
            }
        }

        private static void Prison(Sheet s)
        {
            for(int j=0;j<3;j++)
            {
                var wire=Ink(j==1?0xA15D4F:0x564054,200);
                int y=24+3*j;
                s.Box(38,y,170,1,wire);s.Box(207,y,1,70+j*3,wire);
                s.Box(207,93+6*j,160,1,wire);s.Box(366,93+6*j,1,35,wire);
                s.Ring(38,y,2,wire);
                for(int x=48;x<180;x+=13)s.Box(x,y-1,2,3,Ink(0xA36A55));
            }
            for(int x=35;x<200;x+=64)
            {
                for(int k=0;k<6;k++)s.Box(x+k*4,144,2,42,Ink(0x452736));
                s.Box(x,152,22,2,Ink(0x845252));
            }
        }
    }
}
