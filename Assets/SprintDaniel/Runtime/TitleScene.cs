using System.IO;
using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    static class TitleScene
    {
        public static Texture2D Draw()
        {
            var art=new Texture2D(2,2,TextureFormat.RGBA32,false);
            art.LoadImage(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"Ascenso.png")));
            art.filterMode=FilterMode.Point;
            art.wrapMode=TextureWrapMode.Clamp;
            // Ground the hero on the illuminated stone landing.
            int cx=(int)(art.width*.68f), cy=(int)(art.height*.202f);
            int rx=art.width/16, ry=art.height/65;
            for(int y=-ry;y<=ry;y++) for(int x=-rx;x<=rx;x++)
            {
                float r=x*x/(float)(rx*rx)+y*y/(float)(ry*ry);
                if(r<1) art.SetPixel(cx+x,cy+y,Color.Lerp(art.GetPixel(cx+x,cy+y),new Color(.05f,.025f,.1f),r<.6f?.81f:.45f));
            }
            art.Apply(false,true);
            return art;
        }
    }
}
