using System;
using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    // Native pixel coordinates, origin at the lower left.
    static class TitleScene
    {
        static Color Ink(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        public static Texture2D Draw()
        {
            var sky=new Texture2D(480,270,TextureFormat.RGBA32,false);
            sky.filterMode=FilterMode.Point;
            var random=new System.Random(177);
            void Rect(int x,int y,int w,int h,int rgb)
            {
                Color c=Ink(rgb);
                for(int u=Mathf.Max(0,x);u<Mathf.Min(480,x+w);u++)
                    for(int v=Mathf.Max(0,y);v<Mathf.Min(270,y+h);v++) sky.SetPixel(u,v,c);
            }
            for(int x=0;x<480;x++) for(int y=0;y<270;y++)
            {
                float d=Vector2.Distance(new Vector2(x,y),new Vector2(354,169));
                float band=Mathf.Floor(d/6)*6;
                Color c=Color.Lerp(Ink(0x261e54),Ink(0x0c102c),Mathf.Clamp01((y-172)/105f));
                c=Color.Lerp(c,Ink(0xd55672),Mathf.Clamp01((142-band)/99));
                if(d<=69) c=Color.Lerp(Ink(0xff784d),Ink(0xffedb0),(y/4*4-101)/132f);
                if(d<=69 && d>=67) c=Ink(0xffc378);
                sky.SetPixel(x,y,c);
            }
            for(int i=0;i<410;i++)
            {
                int x=random.Next(480),y=random.Next(90,270);
                if(Vector2.Distance(new Vector2(x,y),new Vector2(354,169))<70) continue;
                Rect(x,y,1,1,i%3==0?0xffdf96:0x8779ac);
                if(i%17==0) { Rect(x-1,y,3,1,0xffdb94); Rect(x,y-2,1,5,0xffedc7); }
            }
            for(int i=0;i<32;i++)
            {
                int y=random.Next(117,214), x=random.Next(215,450);
                int w=random.Next(13,51);
                Rect(x,y,w,1,0xe58b89);
                Rect(x+w/4,y+1,w/2,1,0xffb587);
                if(i%3==0) Rect(x-8,y-2,w/2,1,0xac5879);
            }
            for(int layer=0;layer<3;layer++) for(int x=0;x<480;x++)
            {
                int ridge=130-24*layer+(int)(22*Mathf.Sin(x*.051f+layer)+12*Mathf.Sin(x*.12f)+4*Mathf.Sin(x*.38f));
                ridge+=random.Next(3);
                Rect(x,0,1,ridge,layer==0?0x653864:layer==1?0x392850:0x211c41);
            }
            void Tower(int x,int y,int r,int roof)
            {
                Rect(x-r,94,r*2+1,y-94,0x191634);
                Rect(x-r+1,94,2,y-94,0x663456);
                Rect(x+2,94,r-2,y-94,0x322047);
                Rect(x+r,94,1,y-94,0xa94a5e);
                for(int h=0;h<roof;h++)
                {
                    int w=Mathf.CeilToInt((r+3)*Mathf.Pow(1-h/(float)roof,1.55f));
                    Rect(x-w,y+h,w*2+1,1,0x16132d);
                    Rect(x+w,y+h,1,1,0x983859);
                }
                Rect(x,y+roof,1,10,0x19142e);
                for(int k=0;k<14;k++) Rect(x+1+k,y+roof+5+(int)(Mathf.Sin(k*.43f)*1.3f),1,5-k/3,0xaf304a);
                Rect(x-r-3,y-2,r*2+7,2,0x0e0e26);
                Rect(x-r-3,y,r*2+7,1,0xc25c54);
                for(int row=y-10;row>105;row-=15)
                {
                    for(int i=x-r+3;i<x+r-1;i+=5)
                    {
                        Rect(i,row,2,5,0x080c22);
                        if(random.Next(4)>0) Rect(i,row,1,4,0xffac57);
                    }
                    Rect(x-r,row-5,r*2,1,0x43213f);
                }
            }
            Tower(318,155,7,23); Tower(388,153,8,25);
            Tower(333,175,8,29); Tower(374,174,8,31);
            Tower(354,193,12,37);
            for(int i=0;i<5;i++) Tower(307+i*24,136+((i+1)%2)*8,9,19);
            Rect(298,88,113,35,0x16142d);
            for(int x=298;x<410;x+=7) Rect(x,122,4,5,0x16142d);
            for(int x=302;x<410;x+=8) Rect(x,107,2,6,0xde6c4b);
            for(int r=17;r>=9;r-=2)
            {
                int color=r==17?0x61304c:r==15?0x100e29:r==13?0xbd5350:r==11?0xff9840:0xffed9a;
                for(int x=-r;x<=r;x++) Rect(354+x,92,1,21+r-Mathf.Abs(x),color);
            }
            for(int i=0;i<34;i++)
            {
                int w=12+i*2;
                Rect(354-w,96-i*3,w*2,3,0x302043);
                Rect(354-w,98-i*3,w*2,1,0x97506a);
                Rect(348-i,96-i*3,12+i*2,2,0x77213f);
                Rect(348-i,98-i*3,12+i*2,1,0xdc694d);
            }
            void Pine(int x,int y,int height,int color)
            {
                Rect(x-1,y,3,height,color);
                for(int i=1;i<height;i++)
                {
                    int w=(int)(i*.17f*(.45f+(i%9)/11f))+random.Next(2);
                    Rect(x-w,y+height-i,2*w+1,2,color);
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<42;i++)
                {
                    int d=random.Next(35,147);
                    int y=97-d/2+random.Next(5);
                    Pine(354+side*d,y,random.Next(14,45),0x12122c);
                    Rect(354+side*d-7,0,15,y+4,0x12122c);
                }
                for(int i=0;i<4;i++)
                {
                    int x=354+side*(23+i*18), y=86-i*23;
                    Rect(x-6,0,13,y+16,0x100d24);
                    Rect(x-4,0,2,y+16,0x582542);
                    Rect(x-8,y+14,17,4,0x33182d);
                    Rect(x-8,y+18,17,1,0xff8f43);
                    for(int j=0;j<13;j++)
                    {
                        int w=4-j/3;
                        Rect(x-w+j/5,y+19+j,2*w+1,1,0xfa512d);
                        if(j<9) Rect(x-w/2,y+19+j,w+1,1,0xffdf72);
                    }
                }
                Pine(354+side*119,-4,197,0x090b20);
                Pine(354+side*102,-5,135,0x0b0d25);
            }
            for(int x=0;x<270;x++) for(int y=0;y<270;y++)
            {
                float weight=Mathf.SmoothStep(0,1,(x-155)/114f);
                var shade=Color.Lerp(Ink(0x090b1c),Ink(0x1b1436),y/270f);
                sky.SetPixel(x,y,Color.Lerp(shade,sky.GetPixel(x,y),.08f+.92f*weight));
            }
            sky.Apply();
            return sky;
        }
    }
}
