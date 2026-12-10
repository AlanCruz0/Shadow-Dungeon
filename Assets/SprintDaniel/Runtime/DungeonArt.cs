using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    static class DungeonArt
    {
        static readonly Sprite[] gates=new Sprite[3];
        static Sprite bow;

        static Sprite Bake(Texture2D texture)
        {
            texture.filterMode=FilterMode.Point;
            texture.wrapMode=TextureWrapMode.Clamp;
            texture.Apply();
            return Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.one*.5f,16,0,SpriteMeshType.FullRect);
        }

        public static Sprite Gate(int layout)
        {
            if(gates[layout]!=null) return gates[layout];
            bool vertical=layout!=0;
            int length=layout==1?32:48;
            var texture=new Texture2D(vertical?16:length,vertical?length:16,TextureFormat.RGBA32,false);
            Color32 outline=new Color32(22,14,35,255), gold=new Color32(254,189,86,255);
            for(int u=0;u<length;u++) for(int v=0;v<16;v++)
            {
                int edge=Mathf.Min(u,length-1-u);
                int rail=Mathf.Min(v,15-v);
                Color32 pixel=new Color32(91,43,56,255);
                if(edge%6==1) pixel=new Color32(153,74,63,255);
                if(edge%6==0 || edge==length/2-1) pixel=outline;
                if(rail<=3 || edge<=3)
                {
                    pixel=new Color32(65,58,81,255);
                    if(v==2||v==13||edge==1) pixel=new Color32(131,122,147,255);
                    if(rail==0||edge==0||rail==3||edge==3) pixel=outline;
                    if(rail==2 && edge%6==2) pixel=gold;
                }
                int diamond=Mathf.Abs(u-length/2)+Mathf.Abs(v-8);
                if(diamond<=6) pixel=outline;
                if(diamond<=5) pixel=gold;
                if(diamond<=3) pixel=new Color32(186,40,65,255);
                if(diamond<=1) pixel=new Color32(255,229,156,255);
                texture.SetPixel(vertical?v:u,vertical?u:v,pixel);
            }
            return gates[layout]=Bake(texture);
        }

        public static Sprite Bow()
        {
            if(bow!=null) return bow;
            var texture=new Texture2D(16,20,TextureFormat.RGBA32,false);
            for(int y=0;y<20;y++) for(int x=0;x<16;x++)
            {
                int distance=Mathf.Min(y,19-y);
                int arc=4+Mathf.RoundToInt(7*Mathf.Sin(distance*.175f));
                Color pixel=Color.clear;
                if(x==4) pixel=new Color(.64f,.82f,1);
                if(x==arc-1 || x==arc+1) pixel=new Color(.32f,.14f,.18f);
                if(x==arc) pixel=new Color(1,.72f,.29f);
                if(distance>=8 && x>=10 && x<=12) pixel=Color.cyan;
                texture.SetPixel(x,y,pixel);
            }
            return bow=Bake(texture);
        }
    }
}
