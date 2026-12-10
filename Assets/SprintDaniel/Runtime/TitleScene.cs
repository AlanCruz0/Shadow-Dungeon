using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    // The menu uses a 320 x 180 pixel canvas, with the atlas characters in front.
    static class TitleScene
    {
        static Color Ink(int hex) => new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);

        public static Texture2D Draw()
        {
            var sky=new Texture2D(320,180,TextureFormat.RGBA32,false);
            sky.filterMode=FilterMode.Point;
            void Block(int x,int y,int w,int h,int color)
            {
                for(int a=Mathf.Max(0,x);a<Mathf.Min(x+w,320);a++)
                    for(int b=Mathf.Max(0,y);b<Mathf.Min(y+h,180);b++)
                        sky.SetPixel(a,b,Ink(color));
            }
            var random=new System.Random(114);
            for(int x=0;x<320;x++) for(int y=0;y<180;y++)
            {
                float d=Vector2.Distance(new Vector2(x,y),new Vector2(235,117));
                float glow=Mathf.Clamp01(1-Mathf.Floor(d/5)*.045f);
                var color=Color.Lerp(Ink(0x100f27),Ink(0x73519b),glow);
                if(d<41) color=Ink(0xf7bc83);
                if(d<39) color=Color.Lerp(Ink(0xe77665),Ink(0xffedb0),Mathf.Floor((y-76)/5)/16);
                sky.SetPixel(x,y,color);
            }
            for(int i=0;i<175;i++)
            {
                int x=random.Next(128,320),y=random.Next(52,180);
                if(Vector2.Distance(new Vector2(x,y),new Vector2(235,117))<43) continue;
                Block(x,y,1,1,i%3==0?0xffdf9a:0xab93c7);
                if(i%13==0) { Block(x-1,y,3,1,0xffdda3); Block(x,y-1,1,3,0xffdda3); }
            }
            for(int i=0;i<20;i++)
            {
                int x=random.Next(150,320),y=random.Next(71,136);
                Block(x,y,random.Next(8,38),1,0x916195);
                Block(x+4,y+1,random.Next(4,15),1,0x916195);
            }
            for(int layer=0;layer<3;layer++)
            {
                for(int x=0;x<320;x++)
                {
                    int y=(int)(72-layer*18+13*Mathf.Sin(x*.078f+layer*5)+9*Mathf.Cos(x*.14f+layer)+random.Next(3));
                    Block(x,0,1,y,layer==0?0x49366c:layer==1?0x2e2451:0x191733);
                }
            }
            for(int t=-2;t<=2;t++)
            {
                int x=235+t*17;
                int height=127-Mathf.Abs(t)*14;
                Block(x-7,70,15,height-70,0x19132f);
                Block(x-6,70,2,height-70,0x51345e);
                for(int i=0;i<11;i++) Block(x-10+i,height+i*2,21-i*2,2,0x19132f);
                Block(x,height+21,1,7,0x201630);
                Block(x-10,height,21,1,0xb66066);
                for(int j=0;j<3;j++) Block(x-4+j*4,height-8,1,4,0xffb863);
            }
            Block(191,65,89,22,0x17122d);
            for(int x=192;x<279;x+=6) Block(x,86,4,4,0x17122d);
            for(int i=0;i<8;i++) Block(225+i,80+i*2,21-2*i,2,0xffcc81);
            Block(225,68,21,14,0xffcc81);
            Block(229,68,13,18,0xffedbb);
            for(int i=0;i<24;i++)
            {
                int w=12+i*2;
                Block(235-w,67-3*i,w*2,3,0x392649);
                Block(235-w,69-3*i,w*2,1,0xb16a72);
                Block(230-i/2,67-3*i,10+i,2,0x782f50);
            }
            for(int side=-1;side<=1;side+=2)
                for(int i=0;i<4;i++)
                {
                    int x=235+side*(23+i*15);
                    int y=54-i*14;
                    Block(x-5,0,11,y+27,0x100e24);
                    Block(x-6,y+25,13,3,0x251a37);
                    Block(x-4,y+28,9,1,0xe88357);
                    Block(x-2,y+29,5,5,0xec684d);
                    Block(x-1,y+30,3,7,0xffcf72);
                    Block(x,y+34,1,6,0xffdc80);
                }
            for(int x=0;x<190;x++) for(int y=0;y<180;y++)
                sky.SetPixel(x,y,Color.Lerp(Ink(0x0d0c20),sky.GetPixel(x,y),Mathf.SmoothStep(0,1,(x-96)/94f)));
            sky.Apply();
            return sky;
        }
    }
}
