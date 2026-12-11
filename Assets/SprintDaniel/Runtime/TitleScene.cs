using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    static class TitleScene
    {
        static Color Ink(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        public static Texture2D Draw()
        {
            var stone=new Texture2D(320,180,TextureFormat.RGBA32,false);
            stone.filterMode=FilterMode.Point;
            const int axis=235;
            void Block(int x,int y,int w,int h,int rgb)
            {
                Color color=Ink(rgb);
                for(int u=Mathf.Max(0,x);u<Mathf.Min(320,x+w);u++)
                    for(int v=Mathf.Max(0,y);v<Mathf.Min(180,y+h);v++) stone.SetPixel(u,v,color);
            }

            Block(0,0,320,180,0x100f21);
            for(int row=0;row<12;row++)
            {
                int y=40+row*13;
                for(int x=120+row%2*12;x<320;x+=26)
                {
                    Block(x,y,25,12,0x29253c);
                    Block(x,y+11,25,1,0x373049);
                    Block(x,y,25,2,0x201d32);
                }
            }
            // Recessed arch and the two temple pillars.
            for(int x=-47;x<=47;x++)
            {
                int height=82+Mathf.RoundToInt(Mathf.Sqrt(47*47-x*x));
                Block(axis+x,40,1,height,0x151328);
                Block(axis+x,40+height-8,1,8,0x413751);
                Block(axis+x,40+height-9,1,1,0x635067);
                if(Mathf.Abs(x)<39)
                {
                    int ceiling=82+Mathf.RoundToInt(Mathf.Sqrt(39*39-x*x));
                    Block(axis+x,40,1,ceiling,0x0d1022);
                    Block(axis+x,40+ceiling-1,1,1,0x282542);
                }
            }
            for(int i=0;i<3;i++)
            {
                Block(177+i*6,32+i*4,117-i*12,4,0x282338);
                Block(177+i*6,35+i*4,117-i*12,1,0x5b4858);
            }
            for(int y=0;y<32;y++)
            {
                int spread=36-y/2;
                Block(130,y,190,1,y%11==0?0x151326:0x282339);
                Block(axis-spread,y,spread*2+1,1,0x632638);
                Block(axis-spread+2,y,1,1,0xc17e49);
                Block(axis+spread-2,y,1,1,0xc17e49);
            }
            for(int side=-1;side<=1;side+=2)
            {
                int x=axis+side*52;
                Block(x-8,40,17,88,0x161327);
                Block(x-6,40,13,88,0x41354c);
                Block(x-4,40,2,88,0x594459);
                Block(x+4,40,2,88,0x292136);
                foreach(int y in new[]{38,120})
                {
                    Block(x-11,y,23,9,0x191729);
                    Block(x-10,y+2,21,6,0x554357);
                    Block(x-10,y+7,21,1,0x856350);
                }
                Block(x-2,77,5,12,0x251422);
                Block(x-6,87,13,4,0x150f1f);
                Block(x-6,90,13,1,0xef9e42);
                for(int i=0;i<15;i++)
                {
                    int r=4-i/3;
                    int drift=(i/4)%2;
                    Block(x-r+drift,91+i,2*r+1,1,0xf36226);
                    if(i<10) Block(x-r/2,91+i,r+1,1,0xffdf75);
                }
            }
            for(int y=-12;y<=12;y++)
            {
                int width=12-Mathf.Abs(y);
                Block(axis-width,139+y,2*width+1,1,0xd1964f);
                if(width>=2) Block(axis-width+2,139+y,2*width-3,1,0x221e36);
                if(width>=6) Block(axis-width+6,139+y,2*width-11,1,0xffcf74);
            }
            for(int x=0;x<320;x++) for(int y=0;y<180;y++)
            {
                Color c=stone.GetPixel(x,y);
                float d=Vector2.Distance(new Vector2(Mathf.Abs(x-axis),y),new Vector2(52,96));
                float glow=Mathf.Pow(Mathf.Clamp01(1-Mathf.Floor(d/3)/14),2);
                c+=new Color(.67f,.25f,.04f,0)*glow;
                if(y<32 && new Vector2((x-axis)/34f,(y-24)/5f).sqrMagnitude<1) c=Ink(0x140f21);
                float fade=Mathf.SmoothStep(0,1,(x-119)/65f);
                stone.SetPixel(x,y,Color.Lerp(Ink(0x100f21),c,.04f+.96f*fade));
            }
            stone.Apply();
            return stone;
        }
    }
}
