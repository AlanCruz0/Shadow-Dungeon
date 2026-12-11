using System.IO;
using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    static class TitleScene
    {
        public static Texture2D Background()
        {
            var wall=new Texture2D(2,2,TextureFormat.RGBA32,false);
            wall.LoadImage(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"Muro.png")));
            wall.filterMode=FilterMode.Point;
            wall.wrapMode=TextureWrapMode.Clamp;
            // Stepped contact shadow below the boots on the stone ledge.
            int cx=Mathf.RoundToInt(wall.width*.71f);
            int cy=Mathf.RoundToInt(wall.height*.112f);
            int unit=Mathf.Max(1,wall.height/160);
            for(int y=-2*unit;y<2*unit;y++)
            {
                int span=(y>=-unit && y<unit?16:12)*unit;
                for(int x=-span;x<span;x++)
                    wall.SetPixel(cx+x,cy+y,new Color32(41,20,46,255));
            }
            wall.Apply(false,true);
            return wall;
        }
    }
}
