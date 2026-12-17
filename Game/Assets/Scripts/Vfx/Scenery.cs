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
                Ring(x,y,2,accent,true);
            }
        }

        private static Color32 Ink(int rgb, byte a=255) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,a);

        public static Sprite KeeperEcho() => Illustration("Distant footfall",48,48,s =>
        {
            s.Ring(24,24,21,Ink(0xE2A769,150));
            s.Ring(24,24,20,Ink(0xE2A769,75));
            s.Ring(24,24,14,Ink(0xE2A769,90));
        });

        public static Sprite DungeonFog() => Illustration("Dungeon mist",800,384,s =>
        {
            for(int y=0;y<s.H;y++)
            for(int x=0;x<s.W;x++)
            {
                float density=Mathf.PerlinNoise(x*.015f,y*.038f)*.7f+Mathf.PerlinNoise(x*.04f,y*.1f)*.3f;
                s.Dot(x,y,Ink(0x544F49,(byte)Mathf.Clamp((density-.25f)*175,0,102)));
            }
        });

        public static Sprite WaterDrop() => Illustration("Water drop",19,25,s =>
        {
            s.Ring(9,9,9,Ink(0x29CCFF),true);
            for(int i=0;i<13;i++)
            {
                int r=i*8/12;
                s.Box(9-r,24-i,1+r*2,1,Ink(0x29CCFF));
            }
            s.Box(4,7,2,6,Ink(0xDCFFFF));
            s.Box(6,5,3,2,Ink(0xDCFFFF));
        });

        public static Sprite Heart(bool full) => Illustration(full?"Life":"Lost life",15,13,s =>
        {
            int[] widths={1,3,5,7,9,11,13,15,15,15,15,13,11};
            bool Inside(int x,int y) => y>=0 && y<13 && Mathf.Abs(x-7)<=widths[y]/2 &&
                (y<10 || Mathf.Abs(x-7)>y-10);
            for(int y=0;y<13;y++)
            for(int x=0;x<15;x++)
            {
                if(!Inside(x,y)) continue;
                bool rim=!Inside(x-1,y)||!Inside(x+1,y)||!Inside(x,y-1)||!Inside(x,y+1);
                s.Dot(x,y,Ink(rim?0xFFF1CE:!full?0x312032:y<5?0xB41D45:0xFF3852));
            }
            if(full) s.Box(3,9,2,1,Ink(0xFFDFDF));
        });

        public static Sprite Seal(int id) => Illustration("Seal"+id,24,24,s =>
        {
            var gold=Ink(0xFFC569);
            var paper=Ink(0xFFF0CC);
            s.Box(1,1,22,22,gold); s.Box(2,2,20,20,Ink(0x382544));
            if(id==0)
            {
                s.Ring(12,13,5,paper,true); s.Box(7,8,11,5,paper);
                s.Box(5,7,15,2,gold); s.Box(11,5,3,2,paper);
            }
            else if(id==1)
            {
                s.Box(4,7,16,11,paper); s.Line(4,17,12,11,Color.black); s.Line(12,11,19,17,Color.black);
            }
            else if(id==2)
            {
                s.Box(11,5,2,14,paper); s.Box(5,15,14,2,gold); s.Box(8,5,8,2,gold);
                foreach(int x in new[]{6,17}) { s.Box(x,10,1,6,paper); s.Box(x-2,9,5,2,gold); }
            }
            else { s.Ring(8,15,4,paper); s.Line(10,12,17,5,gold); s.Line(11,12,18,5,gold); s.Box(15,7,4,2,gold); }
        });

        // Render the arms into a single reusable transparent layer in front of Lu.
        internal sealed class Undertow
        {
            private readonly Sheet _s=new Sheet(280,120);
            private readonly Texture2D _frame=new Texture2D(280,120,TextureFormat.RGBA32,false)
                { filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp };
            private readonly RectTransform _clip;
            private readonly UnityEngine.UI.Image _hero;
            private int _last=-1;

            public Undertow(Transform parent)
            {
                _clip=Lunina.UI.UiFactory.CreateRect("Undertow",parent,Vector2.zero,Vector2.one);
                var fit=_clip.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
                fit.aspectMode=UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio=280f/120;
                _clip.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
                _hero=Lunina.Missions.FinalArt.Layer(_clip,"HEROperson");
                var arms=Lunina.UI.UiFactory.CreateRect("Claws",_clip,Vector2.zero,Vector2.one)
                    .gameObject.AddComponent<UnityEngine.UI.RawImage>();
                arms.texture=_frame;
                arms.raycastTarget=false;
                _clip.gameObject.SetActive(false);
            }

            public void Hide() => _clip.gameObject.SetActive(false);
            public void Dispose() => Object.Destroy(_frame);

            private void Stroke(Vector2 a,Vector2 b,int radius,int color)
            {
                int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)));
                for(int j=0;j<=n;j++)
                {
                    var p=Vector2.Lerp(a,b,j/(float)n);
                    _s.Ring(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.y),radius,Ink(color),true);
                }
            }

            private void Claw(int side,float reach,float grip,float drop,float sway)
            {
                Vector2 root=new Vector2(140+side*98,-4);
                Vector2 palm=new Vector2(140+side*Mathf.Lerp(80,14,reach)+sway,Mathf.Lerp(-13,50,reach)-drop);
                Vector2 elbow=new Vector2(140+side*57,32*reach-drop*.8f);
                Stroke(root,elbow,11,0x190F22);
                Stroke(elbow,palm,8,0x190F22);
                Stroke(elbow+Vector2.up*6,palm+Vector2.up*5,2,0xAD3028);
                Stroke(root+Vector2.up*7,elbow+Vector2.up*8,1,0xFF8C39);
                Stroke(palm,palm+Vector2.up*6,10,0x210F21);
                for(int k=0;k<4;k++)
                {
                    var knuckle=palm+new Vector2(side*(k*4-6),10);
                    var joint=knuckle+new Vector2(side*((k-2)*2-5*grip),9-Mathf.Abs(k-1)*2);
                    var tip=joint+new Vector2(-side*(3+5*grip),6-12*grip);
                    Stroke(knuckle,joint,2,0x260F20);
                    Stroke(joint,tip,2,0x260F20);
                    Stroke(joint+Vector2.up*2,tip+Vector2.up*2,1,0xDB4927);
                    Stroke(tip,tip+new Vector2(-side*3,-3),1,0xFFCA66);
                }
                Stroke(palm,palm+new Vector2(-side*12,3+grip*4),3,0x371126);
                Stroke(palm+new Vector2(-side*12,3+grip*4),palm+new Vector2(-side*14,10),1,0xFFD275);
            }

            public void Draw(float t)
            {
                _clip.gameObject.SetActive(true);
                int frame=(int)(t*96);
                if(frame==_last) return;
                _last=frame;
                System.Array.Clear(_s.Data,0,_s.Data.Length);
                float Ease(float start,float end)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));
                float drop=108*Ease(.50f,.95f);
                float sway=3*Mathf.Sin(t*31)*Ease(.22f,.4f);
                Lunina.Missions.FinalArt.Place(_hero,280,120,new Vector2(140+sway,58+drop),88);
                _hero.rectTransform.localRotation=Quaternion.Euler(0,0,sway*2+drop*.18f);
                Claw(-1,Ease(.02f,.34f),Ease(.31f,.45f),drop,sway);
                Claw(1,Ease(.10f,.42f),Ease(.39f,.51f),drop,sway);
                for(int i=0;i<42;i++)
                {
                    float age=Mathf.Repeat(t*1.8f+i*.617f,1);
                    int x=140+(int)(Mathf.Sin(i*37f)*(33+age*57));
                    int y=(int)(age*(28+i%7*9));
                    _s.Box(x,y,1,3,Ink(i%3==0 ? 0xFFDF83 : 0xFF6224));
                }
                _frame.SetPixels32(_s.Data);
                _frame.Apply(false);
            }
        }

        public static Sprite Reflection(int stage) => Illustration("Reflection"+stage,280,120,s =>
        {
            var ink=Ink(0x110F20);
            var copper=Ink(0xD77447);
            var rim=Ink(0xFFCB71);
            var ice=Ink(0x70EAFF);
            s.Box(0,0,280,120,ink);
            for(int y=0;y<120;y+=12)
                for(int x=-24;x<280;x+=48)
                    s.Box(x+(y/12%2)*24,y,47,11,Ink(0x292037));
            s.Box(18,80,244,24,Ink(0x511F31));
            s.Box(18,102,244,2,copper);
            for(int y=0;y<64;y++)
            {
                int w=(int)(Mathf.Sqrt(1-Mathf.Pow((y-32)/32f,2))*117);
                s.Box(140-w,7+y,w*2,1,stage<2?Ink(0x18475D):Ink(0xB63A27));
                if (y%9==0) s.Box(140-w,7+y,w*2,1,stage<2?ice:rim);
            }
            if (stage<2)
            {
                s.Box(201,53,29,30,ink); s.Box(204,56,23,24,Ink(0x497682));
                s.Box(198,80,34,4,ice);
                s.Box(45,57,36,8,ink); s.Box(49,64,16,26,ink);
                s.Box(69,62,10,3,ice);
                s.Ring(139,39,11,ice); s.Ring(139,39,6,ice);
                return;
            }
            for(int n=0;n<5;n++)
            {
                int x=58+n*41, y=35+(n%2)*13;
                int r=stage==2 ? 7 : 17;
                s.Ring(x,y,r,ink,true);
                for(int j=0;j<r;j++)
                {
                    s.Box(x-r,y+j,r-j, r,ink);
                    s.Box(x+j,y+j,r-j, r,ink);
                }
                foreach(int side in new[]{-1,1}) s.Box(x+side*r/2-2,y,5,3,rim);
            }
            if(stage==4)
            {
                s.Box(128,24,24,39,Ink(0x564359)); s.Box(130,29,20,31,ice);
                s.Box(129,22,25,11,Ink(0xAC3224));
            }
        });

        public static Sprite Hound(int stride) => Illustration("Hound " + stride, 24, 18, s =>
        {
            var coat = Ink(0x331F2B);
            var tan = Ink(0xE69848);
            s.Box(5,5,14,7,tan);
            s.Box(6,8,12,4,coat);
            s.Box(3,8,6,7,coat);
            s.Box(0,8,6,3,tan);
            s.Box(0,9,2,2,coat);
            s.Box(4,12,2,1,Color.white);
            s.Box(6,14,2,4,coat);
            s.Box(8,7,2,6,Ink(0xFA3449));
            for(int i=0;i<4;i++)
            {
                s.Box(5+i%2*2 + (i/2)*9,3,2,3,coat);
                s.Box(5+i%2*2 + (i/2)*9 + (i%2==0?-stride:stride),1,2,3,tan);
                s.Box(18+i,9+i,2,2,coat);
            }
        });

        public static Sprite Bin(bool occupied) => Illustration(occupied ? "Occupied" : "Bin", 24, 20, s =>
        {
            var ink = Ink(0x101524);
            s.Box(3,0,4,4,ink); s.Box(17,0,4,4,ink);
            s.Box(1,3,22,14,ink); s.Box(2,4,20,11,Ink(0x247064));
            for (int x=3;x<22;x+=4) s.Box(x,5,2,9,Ink(0x42AD8B));
            s.Box(0,16,24,4,ink); s.Box(1,17,22,2,Ink(0x7CE5B0));
            s.Box(8,7,8,6,Ink(0xF7D38A)); s.Box(9,9,6,2,ink);
            if (occupied) { s.Box(2,13,20,4,ink); s.Box(9,14,2,2,Color.white); s.Box(14,14,2,2,Color.white); }
        });

        public static Sprite ClockPanel(bool lift) => Illustration(lift ? "Lift" : "Clock", 54, 72, s =>
        {
            var gold = Ink(0xEAB165);
            var dark = Ink(0x20172C);
            var red = Ink(0xAC3942);
            s.Box(0, 0, 54, 72, dark);
            if (lift)
            {
                s.Box(3, 2, 48, 66, Ink(0x53435D));
                s.Box(26, 2, 2, 65, dark);
                for (int x = 4; x < 50; x += 6) s.Box(x, 2, 2, 64, dark);
                s.Box(15, 34, 24, 24, dark);
                s.Box(25, 41, 4, 14, red);
                for (int y = 0; y < 9; y++) s.Box(26-y, 37+y, 2*y+2, 2, red);
                return;
            }
            s.Box(1, 1, 52, 70, gold);
            s.Box(4, 4, 46, 64, Ink(0x672F3B));
            s.Clock(27, 38, 20, dark, gold);
            s.Box(13, 9, 28, 3, gold);
        });

        // Three pixel poses against the skyline after the Olympus fight.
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
                    int rows = Object.FindObjectOfType<UnityEngine.Tilemaps.Tilemap>().cellBounds.size.y;
                    Layer(Illustration("The exchange",384,16*rows,Shaft),12,1-rows*.5f,-27);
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
                    Layer(Illustration("Switchboard",544,208,s =>
                    {
                        Prison(s);
                        for(int i=0;i<s.Data.Length;i++)
                            s.Data[i]=Color.Lerp(s.Data[i],Ink(0x100D0A),.26f);
                    }),17,-5.5f,-8);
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
                s.Box(x,0,7,s.H,Ink(0x221A30));s.Box(x+7,0,1,s.H,Ink(0x47273B));
                for(int y=0;y<s.H;y+=48)s.Box(x-2,y,12,4,Ink(0x372137));
            }
            for(int y=24;y<s.H-4;y+=144)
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
            foreach (int x in new[] { 116, 347 })
                s.Clock(x,143,41,Ink(0x997F59,135),Ink(0xBD9054,135));

            // Subtle downward chevron centred above the vault dial.
            var hint = Ink(0xD5E6DA, 158);
            for (int i = -4; i <= 4; i++)
                s.Box(311 + i, 68 + Mathf.Abs(i), 1, 2, hint);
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
