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
            // Match Dungeon Tale's Hero cell, feet pivot and world scale.
            Sprite Cell(int index,Vector2 pivot)
            {
                return Sprite.Create(texture,new Rect(index*19,0,19,21),pivot,16,0,SpriteMeshType.FullRect);
            }
            var feet=new Vector2(.5f,0);
            var idle=Cell(0,feet);
            steps=new[]{idle,Cell(1,feet),idle,Cell(2,feet)};
            var cover=new Texture2D(2,2,TextureFormat.RGBA32,false);
            cover.LoadImage(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"MerazPortada.png")));
            cover.filterMode=FilterMode.Point;
            portrait=Sprite.Create(cover,new Rect(0,0,cover.width,cover.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        }
    }
}
