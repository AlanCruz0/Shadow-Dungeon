using UnityEngine;
using UnityEngine.InputSystem;

namespace ShadowDungeon.SprintDaniel
{
    public sealed class RuneBow : MonoBehaviour
    {
        PlayerActor owner;
        SpriteRenderer visual;
        float readyAt, showUntil;
        public int Shots { get; private set; }
        public bool Visible => visual!=null && visual.enabled;
        public float Cooldown => Mathf.Max(0,readyAt-Time.time);

        public void Equip(PlayerActor player)
        {
            owner=player;
            visual=player.Game.SpriteObject("Arco lunar",DungeonArt.Bow(),transform.position,15).GetComponent<SpriteRenderer>();
            visual.transform.SetParent(transform,true);
            visual.enabled=false;
        }
        public void ReadInput(Mouse mouse)
        {
            if(mouse!=null && mouse.rightButton.isPressed && !owner.Swinging) Fire(owner.Facing);
        }
        public void Fire(Vector2 direction)
        {
            if(Cooldown>0 || !owner.Game.CanPlay || owner.Dead) return;
            readyAt=Time.time+.83f;
            showUntil=Time.time+.38f;
            Shots++;
            visual.enabled=true;
            owner.Presentation.Pose(-direction,.16f);
            owner.Game.Sound("onda_sello");
            var bolt=owner.Game.SpriteObject("Flecha lunar",owner.Game.assets.Sprite("Arrow_Shot"),transform.position+Vector3.up*.25f,18);
            bolt.GetComponent<SpriteRenderer>().color=Color.cyan;
            bolt.transform.rotation=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.right,direction));
            bolt.AddComponent<MoonBolt>().Launch(owner.Game,direction.normalized);
        }
        void LateUpdate()
        {
            if(owner==null) return;
            visual.enabled=Time.time<showUntil && !owner.Swinging && !owner.Dead;
            visual.transform.localPosition=Vector3.up*.3f+(Vector3)owner.Facing*.54f;
            visual.transform.rotation=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.right,owner.Facing));
        }
    }

    public sealed class MoonBolt : MonoBehaviour
    {
        DungeonGame game;
        Vector2 direction;
        float remaining=9;
        public void Launch(DungeonGame world,Vector2 heading) { game=world; direction=heading; }
        void Update()
        {
            if(!game.CanPlay) return;
            float distance=Mathf.Min(remaining,12*Time.deltaTime);
            while(distance>0)
            {
                float step=Mathf.Min(distance,.16f);
                distance-=step;
                remaining-=step;
                transform.position+=(Vector3)(direction*step);
                Vector2 point=transform.position;
                if(!game.Walkable(Vector2Int.FloorToInt(point)) || game.HitGlyph(point) || Hit(point))
                {
                    game.Effects.Impact(point,Color.cyan);
                    Destroy(gameObject);
                    return;
                }
            }
            if(remaining<.001f) Destroy(gameObject);
        }
        bool Hit(Vector2 point)
        {
            foreach(var hit in Physics2D.OverlapCircleAll(point,.16f))
            {
                var actor=hit.GetComponent<CombatActor>();
                if(actor!=null && actor!=game.Player && !actor.Dead)
                {
                    actor.TakeHit(2,point-direction,1);
                    return true;
                }
                var feature=hit.GetComponent<DungeonFeature>();
                if(feature!=null && feature.WardActive) return feature.Strike();
            }
            return false;
        }
    }
}
