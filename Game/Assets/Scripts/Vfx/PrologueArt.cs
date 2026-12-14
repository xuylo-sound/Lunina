using UnityEngine;

namespace Lunina.Vfx
{
    internal static partial class PixelArt
    {
        public static Sprite OpeningPlate(int shot) =>
            Illustration("Opening " + shot, 400, 160, s => PaintOpening(s, shot));

        private static void PaintOpening(Sheet s, int shot)
        {
            var night = Ink(0x100F21);
            var shadow = Ink(0x21182B);
            var plum = Ink(0x422638);
            var red = Ink(0x973F43);
            var lit = Ink(0xF39760);
            var ivory = Ink(0xFFE0A0);
            var cool = Ink(0x64CCC7);
            var rng = new System.Random(2359);
            for (int y=0;y<160;y++)
                s.Box(0,y,400,1,Color.Lerp(Ink(0xEC7350),night,y/155f));
            for (int i=0;i<190;i++) s.Dot(rng.Next(400),rng.Next(160),Ink(0xC98980));
            s.Ring(158,105,34,lit,true);
            s.Ring(158,105,31,ivory,true);
            for (int i=0;i<23;i++) s.Box(rng.Next(370),rng.Next(50,127),rng.Next(7,61),1,Ink(0xAC5457));
            for (int z=0;z<3;z++)
            {
                var shade=z==0?Ink(0x72374B):z==1?plum:shadow;
                for (int x=0;x<400;)
                {
                    int w=rng.Next(12,33), h=rng.Next(51,94)-z*19;
                    s.Box(x,0,w,h,shade);
                    s.Box(x+4,h,w/3,4,shade);
                    if (rng.Next(3)==0) s.Box(x+6,h,1,15,shade);
                    for (int j=5;j<h-3;j+=6)
                    for (int k=x+3;k<x+w-2;k+=5)
                        if (rng.Next(5)==0) s.Box(k,j,2,3,rng.Next(4)==0?lit:red);
                    x+=w+1;
                }
            }

            // Bank clock tower above the tram wires.
            s.Box(221,0,58,108,night);
            for (int x=225;x<279;x+=9)
            {
                s.Box(x,0,5,72,plum);
                s.Box(x,47,2,19,lit);
            }
            for (int j=0;j<34;j++) s.Box(216+j,116+j,69-2*j,1,night);
            s.Box(249,140,3,18,night);
            s.Dot(250,158,lit);
            s.Box(217,71,66,50,night);
            s.Box(218,119,64,2,lit);
            s.Box(218,72,64,2,red);
            s.Ring(250,96,23,plum,true);
            s.Clock(250,96,22,lit,ivory);
            if (shot==0)
            {
                for (int x=0;x<400;x++)
                {
                    int y=27+(x-198)*(x-198)/800;
                    s.Dot(x,y,night); s.Dot(x,y+5,night);
                }
                for (int x=28;x<400;x+=309)
                {
                    s.Box(x,0,6,96,night); s.Box(x-15,84,37,4,night);
                    for (int k=-12;k<22;k+=10) s.Box(x+k,84,3,10,night);
                }
                s.Box(0,0,400,11,night);
                return;
            }

            // The same apartment window, seen from the workbench.
            for (int x=0;x<400;x+=98) s.Box(x,0,7,160,night);
            s.Box(0,126,400,6,night);
            s.Box(0,0,400,54,night);
            s.Box(0,52,400,2,lit);
            for(int j=0;j<72;j++) s.Box(rng.Next(390),rng.Next(52),rng.Next(4,58),1,shadow);
            for(int x=0;x<55;x+=8)
            {
                s.Box(x,54,8,105,plum);
                s.Box(x,54,3,105,shadow);
                s.Box(392-x,54,8,106,plum);
                s.Box(392-x,54,3,106,shadow);
            }
            if (shot==1)
            {
                // A pair of enamel mugs and the unanswered desk phone.
                for (int i=0;i<2;i++)
                {
                    int x=90+46*i,y=33+8*i;
                    var enamel=i==0?cool:lit;
                    s.Ring(x+33,y+16,10,enamel);
                    s.Ring(x+33,y+16,9,enamel);
                    s.Box(x,y,32,33,shadow);
                    s.Box(x,y+3,27,28,enamel);
                    s.Box(x+1,y+3,7,28,plum);
                    s.Box(x-1,y+31,34,2,ivory);
                    s.Box(x+19,y+6,3,20,ivory);
                }
                for(int x=130;x<232;x++) s.Dot(x,18+Mathf.RoundToInt(5*Mathf.Sin(x*.35f)),red);
                s.Box(213,21,107,48,shadow);
                s.Box(217,26,99,36,plum);
                s.Box(218,61,97,2,lit);
                s.Box(231,47,68,11,night);
                for(int k=0;k<14;k++) s.Box(238+k*4,50,2,rng.Next(1,7),cool);
                for(int k=0;k<6;k++) s.Box(233+k*11,33,7,6,red);
                s.Box(211,67,111,12,night);
                s.Box(211,77,111,2,lit);
                s.Box(207,63,23,13,night); s.Box(301,63,24,13,night);
            }
            else
            {
                s.Line(136,96,92,155,night); s.Line(137,96,93,155,night);
                s.Box(120,25,158,74,night); s.Box(125,29,148,65,plum);
                s.Box(124,96,150,2,lit); s.Box(132,99,23,5,night);
                s.Box(232,99,27,4,night); s.Box(135,70,126,17,night);
                for(int k=0;k<38;k++) s.Box(141+k*3,74,1,k%5==0?9:4,lit);
                s.Box(205,71,2,15,cool);
                for(int k=0;k<8;k++) s.Box(136,35+4*k,76,2,night);
                s.Ring(241,50,17,night,true); s.Ring(241,50,14,lit);
                s.Line(241,50,249,61,ivory);
                s.Box(117,20,164,5,shadow);
            }
        }
    }
}
