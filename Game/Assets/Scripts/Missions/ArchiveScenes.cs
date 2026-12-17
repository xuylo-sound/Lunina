using UnityEngine;

namespace Lunina.Missions
{
    public sealed partial class LowerArchive
    {
        private void Box(int x,int y,int width,int height,int color)
        {
            var c=Ink(color);
            int right=Mathf.Min(W,x+width), bottom=Mathf.Min(H,y+height);
            for(int j=Mathf.Max(0,y);j<bottom;j++)
            for(int i=Mathf.Max(0,x);i<right;i++) _pixels[j*W+i]=c;
        }

        private void Hands()
        {
            // Align the jet with the painted nozzle, including sway and recoil.
            Rect viewport=((RectTransform)_hands.transform.parent).rect;
            float w=.84f*(4f/3)*W*viewport.height/Mathf.Max(1,viewport.width);
            var center=new Vector2(W-w*.5f+2+2*Mathf.Sin(_steps),
                H*.52f+2*Mathf.Sin(2*_steps)-_jet*19+24*Mathf.Sin(Mathf.PI*Mathf.Clamp01(_tank.Remaining(_time)/WaterTank.RefillTime)));
            FinalArt.Place(_hands,W,H,center,H*.84f);
            if(_jet>0)
            {
                Vector2 nozzle=center+new Vector2(.015f*w,.085f*H*.84f);
                int spread=_tank.Burst?2:0;
                for(int j=-spread;j<=spread;j++)
                {
                    float angle=j*WaterTank.HalfAngle*.5f;
                    Stream(new Vector2(W/2+F*Mathf.Tan(angle),Mid),nozzle);
                }
            }
            int c=_flash>0 ? 0xFF6F36 : 0xEAFFFF;
            Box(W/2-6,Mid,4,1,c); Box(W/2+3,Mid,4,1,c);
            Box(W/2,Mid-6,1,4,c); Box(W/2,Mid+3,1,4,c);
        }

        private void Stream(Vector2 from,Vector2 nozzle)
        {
                int steps=Mathf.CeilToInt(Vector2.Distance(from,nozzle));
                for(int i=0;i<=steps;i++)
                {
                    float t=i/(float)steps;
                    Vector2 p=Vector2.Lerp(from,nozzle,t);
                    int r=1+(int)(t*3);
                    int x=(int)p.x,y=(int)(p.y+Mathf.Sin(i*.31f+_time*45)*1.4f);
                    Box(x-r,y-r,2*r,2*r,0x27C9FF);
                    Box(x,y-r,2,r,0xD8FFFF);
                    if(i%7==0) Box(x,y-2*r,2,2,0x7CF8FF);
                }
        }

        private void DrawBridge(float t)
        {
            Box(0,0,W,H,0x21172C);
            for(int i=0;i<12;i++)
            {
                Box(i*34,0,32,104,0x4D283D);
                Box(i*34,7,3,97,0xAA4535);
                Box(i*34,94,33,4,0xF48640);
                Box(i*34,142,33,3,0xD44525);
            }
            Box(40,26,56,77,0x160F23);
            for(int j=0;j<6;j++) Box(44+j*9,30,3,73,0x815567);
            Box(40,75,56,5,0xA17666);
            for(int j=0;j<3;j++) Box(58+j*7,40,3,15,0xFFDB7D);
            for(int i=0;i<60;i++)
            {
                float a=i*Mathf.PI/30;
                Box(301+(int)(40*Mathf.Sin(a)),56+(int)(40*Mathf.Cos(a)),4,4,0xFFAE54);
            }
            Box(301,22,3,36,0xFFD175); Box(281,56,22,3,0xFFD175);
            int x=(int)Mathf.Lerp(92,279,Mathf.SmoothStep(0,1,Mathf.Clamp01(t/3)*.47f+Mathf.Clamp01((t-5)/3)*.53f));
            Box(x,102,302-x,2,0xF1AC4F);
            _hands.enabled=false;
            FinalArt.Place(_keeper,W,H,new Vector2(x,103),64);
            Box(0,0,W,12,0x140E20);
            Box(0,156,W,60,0x160F25);
            for(int i=0;i<W;i+=48) Box(i,0,5,158,0x130E20);
            Box(0,67,W,5,0x130E20);
            Present();
        }

        private void DrawDial(float time)
        {
            float t=Mathf.SmoothStep(0,1,time/2.7f);
            float radius=Mathf.Lerp(480,88,t);
            Box(0,0,W,H,0x180F23);
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                float dx=x-W/2,dy=y-98+(1-t)*260;
                float r=Mathf.Sqrt(dx*dx+dy*dy)/radius;
                if(r<1) _pixels[y*W+x]=Ink(r>.96f || Mathf.Abs(r-.7f)<.012f ? 0xCB7944 :
                    r>.74f ? 0x4F2B39 : 0x312038);
            }
            for(int i=0;i<60;i++)
            {
                float a=i*Mathf.PI/30;
                int length=i%5==0?16:5;
                for(int j=0;j<length;j++)
                    Box(191+(int)((radius-6-j)*Mathf.Sin(a)),97-(int)((radius-6-j)*Mathf.Cos(a)+(1-t)*260),3,3,0xFFDA82);
            }
            if(t>.6f) { Box(191,34,3,65,0xD29346); Box(151,98,42,3,0xD29346); }
            _hands.enabled=_keeper.enabled=false;
            FinalArt.Place(_lou,W,H,new Vector2(192,110+t*32),44-18*t);
            Present();
        }
    }
}
