using System.IO;
using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    static class TitleScene
    {
        public static Texture2D Torch()
        {
            var sheet=new Texture2D(2,2,TextureFormat.RGBA32,false);
            sheet.LoadImage(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"Antorcha.png")),true);
            sheet.filterMode=FilterMode.Point;
            sheet.wrapMode=TextureWrapMode.Clamp;
            return sheet;
        }

        // The lower strip holds seven frames. Keep the handle fixed as the flame moves.
        public static Rect FlameFrame(Texture2D sheet)
        {
            int frame=(int)(Time.unscaledTime*9)%7;
            return new Rect(frame*16f/sheet.width,0,16f/sheet.width,18f/sheet.height);
        }

        static Color32 Ink(int c) => new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);

        // 54 screen pixels for the hero's 56 texels. All masonry uses the same grid.
        public static Texture2D Background()
        {
            const int w=192,h=108;
            const int dark=0x10121c, seam=0x211a31, edge=0x3e3b65;
            var pixels=new Color32[w*h];
            void Fill(int x,int y,int width,int height,int color)
            {
                var c=Ink(color);
                for(int j=Mathf.Max(y,0);j<Mathf.Min(y+height,h);j++)
                    for(int i=Mathf.Max(x,0);i<Mathf.Min(x+width,w);i++) pixels[j*w+i]=c;
            }
            Fill(0,0,w,h,seam);
            int[] tones={0x35304c,0x302b45,0x39334e,0x322e49};
            for(int row=0;row<8;row++)
            for(int col=0;col<10;col++)
            {
                int x=col*24-12*(row%2),y=14+row*13;
                int k=(row*13+col*7+row*col)%17;
                Fill(x,y,23,12,tones[k%4]);
                Fill(x+1,y+11,21,1,edge);
                Fill(x,y,23,2,0x282339);
                Fill(x,y+2,1,9,0x2b263d);
                if(k%4==0)
                {
                    Fill(x+15,y+9,6,1,edge);
                    Fill(x+17,y+8,2,1,edge);
                    Fill(x+4,y+3,3,1,0x282339);
                }
                if(k==3 || k==7)
                {
                    Fill(x+8,y+9,1,3,seam);
                    Fill(x+9,y+8,2,1,seam);
                    Fill(x+11,y+6,1,2,seam);
                }
            }
            // Shadow over the menu, stepped along the left edge of the lit room.
            for(int y=14;y<h;y++) for(int x=0;x<112;x++)
            {
                int d=x+((y/13)%2)*3;
                float light=d<78?.04f:d<88?.13f:d<94?.32f:d<101?.62f:d<106?.85f:1;
                pixels[y*w+x]=Color.Lerp(Ink(0x160f23),pixels[y*w+x],light);
            }
            // The right pillar and its stepped capital.
            Fill(171,14,18,94,dark);
            Fill(173,14,14,94,0x29253e);
            Fill(174,14,2,94,edge);
            Fill(184,14,3,94,seam);
            foreach(int y in new[]{14,96})
            {
                Fill(169,y,22,10,dark);
                Fill(170,y+1,20,8,0x322d49);
                Fill(170,y+8,20,1,0x504868);
                Fill(172,y+3,16,1,seam);
            }
            // Wine-red cloth, gold trim and the diamond from the temple seal.
            Fill(106,98,21,2,dark);
            Fill(107,99,19,1,0xa26d3f);
            for(int i=-7;i<=7;i++)
            {
                int x=116+i,y=70+Mathf.Abs(i);
                Fill(x+1,y-1,1,99-y,seam);
                Fill(x,y,1,99-y,0x6b2643);
                Fill(x,y+2,1,94-y,i<3?0xa62b49:0x87273f);
                if(Mathf.Abs(i)==5) Fill(x,y+3,1,92-y,0xce9248);
                Fill(x,y+1,1,1,0xdab163);
            }
            foreach(int x in new[]{109,120}) Fill(x,96,3,4,0x6b2643);
            for(int y=-5;y<=5;y++)
            {
                int r=4-Mathf.Abs(y)*4/5;
                Fill(116-r,86+y,2*r+1,1,0xe8d282);
                if(r>1) Fill(118-r,86+y,2*r-3,1,0x6b2643);
            }
            Fill(116,86,1,1,0xf3a833);
            for(int y=33;y<86;y++) for(int x=139;x<w;x++)
            {
                int d=(x-165)*(x-165)+(y-60)*(y-60);
                float glow=d<36?.5f:d<100?.31f:d<225?.17f:d<400?.085f:d<625?.035f:0;
                pixels[y*w+x]=Color.Lerp(pixels[y*w+x],Ink(0xf38b38),glow);
            }
            Fill(0,0,w,14,dark);
            for(int x=0;x<w;x+=16)
            {
                Fill(x,0,15,13,0x2b263e);
                Fill(x,10,15,3,edge);
                Fill(x+1,12,13,1,0x675777);
                Fill(x+1,8,14,2,seam);
                if(x%48==0) Fill(x+9,10,3,1,0x504868);
            }
            Fill(124,11,25,2,dark);
            Fill(128,10,17,4,dark);
            var wall=new Texture2D(w,h,TextureFormat.RGBA32,false);
            wall.filterMode=FilterMode.Point;
            wall.wrapMode=TextureWrapMode.Clamp;
            wall.SetPixels32(pixels);
            wall.Apply(false,true);
            return wall;
        }
    }
}
