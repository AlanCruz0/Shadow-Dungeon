using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    static class AscentIcons
    {
        static Sprite star, crown, portal;
        public static Sprite Portal => portal!=null?portal:portal=Draw(new[]{
            "............w............",
            "...........gwg...........",
            "..........ggwgg..........",
            ".........ggwwwgg.........",
            "...g....gaagwgaag....g...",
            "..gwg..gaaaagaaaag..gwg..",
            "...g..gaaggwwwggaag..g...",
            "..ogoogaagwwwwwgaagoogo..",
            ".gggggaagwwwwwwwgaaggggg.",
            ".oaaaoagwwwwwwwwwgaoaaao.",
            "..gagagwwwwwwwwwwwgagag..",
            "..gagagwwwwwwwwwwwgagag..",
            "..gagagwwwwwwwwwwwgagag..",
            "..gagagwwwwwwwwwwwgagag..",
            "..gagagwwwwwwwwwwwgagag..",
            "..gagagwwwwwwwwwwwgagag..",
            "..gagagwwwwwwwwwwwgagag..",
            "..gagagwwwwwwwwwwwgagag..",
            "..gagagwwwwwwwwwwwgagag..",
            ".ogggogwwwwwwwwwwwgogggo.",
            ".oaaaogwwwwwwwwwwwgoaaao.",
            "ogggggggwwwwwwwwwgggggggo",
            "oaaaaaaagggggggggaaaaaaao"
        });
        public static Sprite Star => star!=null?star:star=Draw(new[]{
            ".......o.......",
            "......ogo......",
            "......owo......",
            ".....ogwgo.....",
            ".....ogwgo.....",
            "...oogwwwgoo...",
            ".ogggwwwwwgggo.",
            "ogwwwwwwwwwwwgo",
            ".oagggwwwgggao.",
            "...ooagwgaoo...",
            ".....ogwgo.....",
            ".....oagao.....",
            "......ogo......",
            "......oao......",
            ".......o......."
        });
        public static Sprite Crown => crown!=null?crown:crown=Draw(new[]{
            "........g........",
            ".......gwg.......",
            "g.......g.......g",
            "wg..g..gwg..g..gw",
            "agg.gagwwwgag.gga",
            ".aggggggwgggggga.",
            ".agaaagggggaaaga.",
            "..ggwgagwgagwgg..",
            "..aaaaaaaaaaaaa..",
            "..gwwggwwwggwwg.."
        });
        static Sprite Draw(string[] rows)
        {
            int width=rows[0].Length;
            var texture=new Texture2D(width,rows.Length,TextureFormat.RGBA32,false);
            texture.filterMode=FilterMode.Point;
            for(int y=0;y<rows.Length;y++) for(int x=0;x<width;x++)
            {
                Color c=rows[y][x] switch {
                    'o'=>new Color(.39f,.13f,.16f),
                    'a'=>new Color(.94f,.43f,.1f),
                    'g'=>new Color(1,.81f,.27f),
                    'w'=>new Color(1,1,.85f),
                    _=>Color.clear
                };
                texture.SetPixel(x,rows.Length-1-y,c);
            }
            texture.Apply();
            return Sprite.Create(texture,new Rect(0,0,width,rows.Length),Vector2.one*.5f,16);
        }
    }
}
