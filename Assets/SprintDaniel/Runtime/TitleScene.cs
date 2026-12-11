using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    // The menu uses the temple tilemap. Only visual actors run here.
    public sealed class TitleScene : MonoBehaviour
    {
        Camera view;
        Transform hero,crystal,watcher;
        SpriteRenderer body;
        Vector3 gemOrigin,eyeOrigin;

        public void Initialize(DungeonGame game)
        {
            view=game.ViewCamera;
            FrameRoom();
            var room=game.Design.Rooms.Find(r=>r.Name=="Observatorio del regreso").Bounds;
            foreach(var plan in game.Design.Features)
            {
                if(!room.Contains(plan.Cell)) continue;
                Vector2 point=LevelDesign.Center(plan.Cell);
                if(plan.Kind==FeatureKind.Crystal)
                {
                    game.SpriteObject("Altar",game.assets.Sprite("Env_Altar"),point,9);
                    gemOrigin=point+Vector2.up*1.1f;
                    crystal=game.SpriteObject("Cristal",game.assets.Sprite("Item_Dimond"),gemOrigin,12).transform;
                    game.PointLight(crystal,Vector2.zero,4,1.45f,new Color(.26f,.83f,1));
                }
                if(plan.Kind==FeatureKind.Sign || plan.Kind==FeatureKind.Urn)
                    game.SpriteObject("Detalle",game.assets.Sprite(plan.Kind==FeatureKind.Sign?"Env_Sign":"Prop_Vase_E"),point,10);
            }
            foreach(var plan in game.Design.Enemies)
            {
                if(!room.Contains(plan.Cell)) continue;
                string key=plan.Role==EnemyRole.Sentinel?"Char_Skeletone":plan.Role==EnemyRole.Watcher?"Char_Eye":"Char_Snake";
                var guard=game.SpriteObject(key,game.assets.Sprite(key),LevelDesign.Center(plan.Cell),10);
                var sprite=guard.GetComponent<SpriteRenderer>();
                sprite.flipX=plan.Cell.x>88;
                sprite.color=plan.Role==EnemyRole.Sentinel?new Color(1,.72f,.44f):plan.Role==EnemyRole.Watcher?new Color(.9f,.53f,1):new Color(.48f,.88f,.96f);
                game.PointLight(guard.transform,Vector2.up*.35f,2.5f,.65f,sprite.color);
                if(plan.Role==EnemyRole.Watcher) { watcher=guard.transform; eyeOrigin=watcher.position; }
            }
            hero=game.SpriteObject("Meraz",MerazArt.Frame(false),new Vector2(88.5f,29.5f),10).transform;
            body=hero.GetComponent<SpriteRenderer>();
            var shadow=game.Disk(hero.position,.36f,new Color(0,0,0,.35f),3);
            shadow.transform.localScale=new Vector3(.72f,.28f,1);
            shadow.transform.SetParent(hero,true);
            game.PointLight(hero,Vector2.up*.5f,4.25f,1.25f,new Color(1,.85f,.68f));
        }

        void FrameRoom()
        {
            view.orthographicSize=Mathf.Max(7.3f,11.75f/view.aspect);
            view.transform.position=new Vector3(88.8f-.46f*view.orthographicSize*view.aspect,31.1f,-10);
        }

        void Update()
        {
            FrameRoom();
            float t=Time.unscaledTime;
            if(crystal!=null) crystal.position=gemOrigin+Vector3.up*(.12f*Mathf.Sin(t*2.6f));
            if(watcher!=null) watcher.position=eyeOrigin+Vector3.up*(.26f+.14f*Mathf.Sin(t*3));
            float phase=t%10;
            float travel=Mathf.Clamp01((phase-1)/2)-Mathf.Clamp01((phase-6)/2);
            hero.position=new Vector3(88.5f+travel*1.5f,29.5f+travel*2,0);
            body.flipX=phase>=6 && phase<9;
            body.sprite=MerazArt.Frame(travel>0 && travel<1);
        }

        public static Texture2D Shade()
        {
            var fade=new Texture2D(256,1,TextureFormat.RGBA32,false);
            fade.wrapMode=TextureWrapMode.Clamp;
            for(int i=0;i<256;i++)
                fade.SetPixel(i,0,new Color(.038f,.028f,.084f,1-Mathf.SmoothStep(0,1,(i/255f-.365f)/.215f)));
            fade.Apply(false,true);
            return fade;
        }
    }
}
