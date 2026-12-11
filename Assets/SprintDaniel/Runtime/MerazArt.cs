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
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            texture.LoadImage(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"Meraz.png")));
            texture.filterMode=FilterMode.Point;
            texture.wrapMode=TextureWrapMode.Clamp;
            var rect=new Rect(0,0,texture.width,texture.height);
            portrait=Sprite.Create(texture,rect,Vector2.one*.5f,126,0,SpriteMeshType.FullRect);
            Vector2 feet=new Vector2(.5f,.14f);
            var idle=Sprite.Create(texture,rect,feet,126,0,SpriteMeshType.FullRect);
            steps=new[]{idle,Step(texture,1,feet),idle,Step(texture,-1,feet)};
        }

        static Sprite Step(Texture2D source,int direction,Vector2 feet)
        {
            int w=source.width,h=source.height;
            var pose=new Texture2D(w,h,TextureFormat.RGBA32,false);
            pose.filterMode=FilterMode.Point;
            var pixels=source.GetPixels32();
            var frame=new Color32[pixels.Length];
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                int side=x<w/2?-1:1;
                int lift=side==direction?8:0;
                int dy=y<35?Mathf.RoundToInt(lift*(1-Mathf.SmoothStep(0,1,y/35f))):0;
                int dx=y<30?direction*side*2:0;
                if(y>30 && y<78 && (x<23 || x>76))
                    dy=Mathf.RoundToInt(-side*direction*4*Mathf.Sin((y-30)*Mathf.PI/48));
                int sx=Mathf.Clamp(x-dx,0,w-1);
                int sy=y-dy;
                if(sy>=0) frame[y*w+x]=pixels[sy*w+sx];
            }
            pose.SetPixels32(frame);
            pose.Apply();
            return Sprite.Create(pose,new Rect(0,0,w,h),feet,126,0,SpriteMeshType.FullRect);
        }
    }
}
