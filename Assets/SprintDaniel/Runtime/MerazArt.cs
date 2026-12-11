using System.IO;
using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    public static class MerazArt
    {
        static Sprite portrait;
        static Sprite[] steps;
        public static Sprite Portrait
        {
            get
            {
                if(portrait==null) Load();
                return portrait;
            }
        }

        public static Sprite Frame(bool moving)
        {
            if(portrait==null) Load();
            return moving ? steps[(int)(Time.time*11)%4] : steps[0];
        }

        static void Load()
        {
            var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
            source.LoadImage(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"MerazPortada.png")));
            source.filterMode=FilterMode.Point;
            source.wrapMode=TextureWrapMode.Clamp;
            portrait=Sprite.Create(source,new Rect(0,0,source.width,source.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);

            // Crop transparent padding. Sample several points per cell to preserve the glasses.
            const int width=32,height=56;
            var pixels=new Color32[width*height];
            for(int y=0;y<height;y++)
            for(int x=0;x<width;x++)
            {
                Color sum=Color.clear;
                for(int i=0;i<4;i++) for(int j=0;j<4;j++)
                {
                    Color c=source.GetPixel(242+22*x+3+5*i,46+22*y+3+5*j);
                    sum+=c*c.a;
                }
                if(sum.a<7) continue;
                sum/=sum.a;
                pixels[y*width+x]=sum;
            }
            Sprite Pose(int stride)
            {
                var frame=new Color32[pixels.Length];
                for(int y=0;y<height;y++)
                for(int x=0;x<width;x++)
                {
                    int side=x<16?-1:1;
                    int sy=y, sx=x;
                    if(y<10 && side==stride)
                    {
                        sy-=Mathf.RoundToInt(3*Mathf.Clamp01((10-y)/5f));
                        if(y<6) sx-=side;
                    }
                    // Opposite hand swings forward as the boot rises.
                    if((x<11 || x>21) && y>=8 && y<21)
                    {
                        float swing=Mathf.Clamp01((21-y)/5f);
                        sy-=Mathf.RoundToInt(-side*stride*swing);
                    }
                    if(sy>=0 && sx>=0 && sx<width) frame[y*width+x]=pixels[sy*width+sx];
                }
                var sheet=new Texture2D(width,height,TextureFormat.RGBA32,false);
                sheet.filterMode=FilterMode.Point;
                sheet.wrapMode=TextureWrapMode.Clamp;
                sheet.SetPixels32(frame);
                sheet.Apply(false,true);
                return Sprite.Create(sheet,new Rect(0,0,width,height),new Vector2(.5f,1f/height),44,0,SpriteMeshType.FullRect);
            }
            var idle=Pose(0);
            steps=new[]{idle,Pose(1),idle,Pose(-1)};
        }
    }
}
