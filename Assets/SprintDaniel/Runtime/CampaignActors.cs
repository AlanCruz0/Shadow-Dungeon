using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShadowDungeon.SprintDaniel
{
    public abstract class CombatActor : MonoBehaviour
    {
        public DungeonGame Game { get; protected set; }
        public int Health { get; protected set; }
        public int MaxHealth { get; protected set; }
        public bool Dead { get { return Health <= 0; } }
        public Rigidbody2D Body { get; protected set; }
        public SpriteRenderer Visual { get; protected set; }
        public CombatPresentation Presentation { get; private set; }
        protected Color baseColor = Color.white;
        protected float knockUntil, immuneUntil;
        protected virtual float HitImmunitySeconds { get { return 0; } }
        protected virtual string HitCue { get { return "impacto"; } }
        protected virtual string DeathCue { get { return "muerte_sombra"; } }
        public virtual void Initialize(DungeonGame game, Sprite sprite, int health)
        {
            Game=game; Health=MaxHealth=health;
            Body=gameObject.AddComponent<Rigidbody2D>();
            Body.gravityScale=0; Body.freezeRotation=true;
            Body.interpolation=RigidbodyInterpolation2D.Interpolate;
            Body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            var collider=gameObject.AddComponent<CircleCollider2D>();
            collider.radius=.26f; collider.offset=new Vector2(0,.2f);
            Visual=game.SpriteObject("Cuerpo",sprite,transform.position,10).GetComponent<SpriteRenderer>();
            Visual.transform.SetParent(transform,true);
            var shadow=game.Disk(transform.position+Vector3.down*.05f,.36f,new Color(0,0,0,.35f),3);
            shadow.name="Sombra del cuerpo"; shadow.transform.localScale=new Vector3(.72f,.28f,1);
            shadow.transform.SetParent(transform,true);
            Presentation=Visual.gameObject.AddComponent<CombatPresentation>(); Presentation.Initialize(this);
        }
        public virtual bool TakeHit(int amount, Vector2 origin, float force=4f)
        {
            if(Dead || !Game.CanPlay || Time.time<immuneUntil) return false;
            Health=Mathf.Max(0,Health-amount); immuneUntil=Time.time+HitImmunitySeconds;
            Vector2 push=((Vector2)transform.position-origin).normalized;
            if(push.sqrMagnitude<.1f) push=Vector2.down;
            Body.linearVelocity=push*force; knockUntil=Time.time+.16f;
            Game.Burst(transform.position+Vector3.up*.4f,baseColor,8);
            Presentation.Hit(); Game.Effects.Impact(transform.position+Vector3.up*.4f,Color.white);
            Game.Sound(HitCue);
            if(Dead) Die(); else StartCoroutine(Flash());
            return true;
        }
        IEnumerator Flash()
        {
            Visual.color=Color.white;
            yield return new WaitForSeconds(.09f);
            if(Visual!=null) Visual.color=baseColor;
        }
        protected virtual void Die()
        {
            Body.linearVelocity=Vector2.zero;
            Game.Burst(transform.position+Vector3.up*.4f,new Color(.6f,.7f,1f),18);
            Game.Sound(DeathCue);
            Game.Effects.Death(Visual);
            Game.ActorDefeated(this);
            Destroy(gameObject);
        }
    }

    public sealed class PlayerActor : CombatActor
    {
        public Vector2 Facing { get; private set; } = Vector2.down;
        public int Keys;
        public bool Shielded { get; private set; }
        public void GiveShield() { Shielded=true; }
        public bool Automated;
        public int AttackCount { get; private set; }
        public bool SwordVisible { get { return sword!=null&&sword.enabled; } }
        public bool Swinging { get { return swordSwing!=null; } }
        public Vector2 LastAttackDirection { get; private set; }
        public float DodgeCooldown { get { return Mathf.Max(0,nextDodge-Time.time); } }
        Vector2 input;
        Vector2 lastMoveDirection=Vector2.down,dodgeDirection=Vector2.down;
        bool waitForAttackRelease=true;
        float nextDodge, dodgeUntil;
        float nextEcho, comboUntil, speedUntil;
        public void StarBoost() { speedUntil=Time.time+3; nextDodge=Time.time; }
        int combo;
        Coroutine swordSwing;
        protected override float HitImmunitySeconds { get { return 1f; } }
        protected override string HitCue { get { return "dano"; } }
        Animator animator;
        SpriteRenderer sword;
        public RuneBow Bow { get; private set; }
        DungeonFeature selected;
        public override void Initialize(DungeonGame game,Sprite sprite,int health)
        {
            base.Initialize(game,sprite,health); gameObject.tag="Player";
            Bow=gameObject.AddComponent<RuneBow>(); Bow.Equip(this);
            animator=Visual.gameObject.AddComponent<Animator>(); animator.runtimeAnimatorController=game.assets.Animation("Hero");
            sword=game.SpriteObject("Espada",game.assets.Sprite("Item_Sword"),transform.position,15).GetComponent<SpriteRenderer>();
            sword.transform.SetParent(transform,true); sword.enabled=false;
            game.PointLight(transform,Vector2.up*.5f,6f,.72f,new Color(1,.84f,.59f));
        }
        void Update()
        {
            if(Game==null || !Game.CanPlay || Dead || Automated) { input=Vector2.zero; return; }
            var k=Keyboard.current;
            input=k==null?Vector2.zero:new Vector2(
                (k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0),
                (k.wKey.isPressed||k.upArrowKey.isPressed?1:0)-(k.sKey.isPressed||k.downArrowKey.isPressed?1:0));
            input=Vector2.ClampMagnitude(input,1);
            if(input.sqrMagnitude>0) lastMoveDirection=input.normalized;
            UpdateAim();
            if(Facing.x!=0) Visual.flipX=Facing.x<0;
            if(animator!=null) animator.Play(input.sqrMagnitude>0?"Move":"Idle");
            if((Time.time<dodgeUntil||Time.time<speedUntil)&&Time.time>=nextEcho) { nextEcho=Time.time+(Time.time<dodgeUntil?.045f:.115f); Game.Effects.Echo(Visual); }
            var mouse=Mouse.current;
            bool spaceHeld=k!=null&&k.spaceKey.isPressed;
            bool clickHeld=mouse!=null&&mouse.leftButton.isPressed;
            if(!waitForAttackRelease && !clickHeld && !spaceHeld) Bow.ReadInput(mouse);
            if(waitForAttackRelease) { if(!spaceHeld&&!clickHeld) waitForAttackRelease=false; }
            else if((k!=null&&k.spaceKey.wasPressedThisFrame)||(mouse!=null&&mouse.leftButton.wasPressedThisFrame)) Attack();
            if(k!=null&&(k.leftShiftKey.wasPressedThisFrame||k.rightShiftKey.wasPressedThisFrame)&&Time.time>=nextDodge)
            {
                dodgeDirection=lastMoveDirection;
                dodgeUntil=Time.time+.18f; immuneUntil=Mathf.Max(immuneUntil,dodgeUntil);
                Presentation.Dash(dodgeDirection); nextDodge=Time.time+1.15f;
                Game.Sound("esquiva");
                Game.Burst(transform.position,new Color(.7f,.85f,1,.65f),6);
            }
            selected=Game.NearestFeature(transform.position);
            Game.UI.Prompt(selected==null?"":selected.Prompt);
            if(k!=null&&k.eKey.wasPressedThisFrame&&selected!=null) selected.Interact(this);
            if(Time.time<immuneUntil) Visual.color=new Color(1,1,1,.35f+Mathf.PingPong(Time.time*8,.65f));
            else Visual.color=Color.white;
        }
        void FixedUpdate()
        {
            if(Game==null||!Game.CanPlay||Dead) { if(Body!=null) Body.linearVelocity=Vector2.zero; return; }
            if(Time.time<knockUntil) return;
            Body.linearVelocity=Time.time<dodgeUntil?dodgeDirection*8.8f:input*(Time.time<speedUntil?4.8f:3.8f);
        }
        void UpdateAim()
        {
            if(Mouse.current==null||Game.ViewCamera==null) return;
            Ray ray=Game.ViewCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
            float distance;
            if(!new Plane(Vector3.forward,Vector3.zero).Raycast(ray,out distance)) return;
            Vector2 direction=(Vector2)ray.GetPoint(distance)-((Vector2)transform.position+Vector2.up*.3f);
            // Keep the last valid direction if the cursor is exactly on the character.
            if(direction.sqrMagnitude>.0025f) Facing=direction.normalized;
        }
        public void ResetAttackInput() { waitForAttackRelease=true; }
        void LateUpdate()
        {
            if(sword==null||Game==null||swordSwing!=null) return;
            sword.enabled=!Dead && !Bow.Visible;
            sword.color=new Color(1,1,1,.85f);
            sword.sortingOrder=Facing.y>.1f?8:15;
            sword.transform.position=transform.position+Vector3.up*.3f+(Vector3)Facing*.55f;
            sword.transform.rotation=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.up,Facing)+45);
        }
        public void Attack()
        {
            if(Game==null||!Game.CanPlay||Dead) return;
            UpdateAim(); LastAttackDirection=Facing;
            AttackCount++; Game.Sound("espada");
            combo=Time.time>comboUntil?1:combo%3+1;
            comboUntil=Time.time+.63f;
            bool finisher=combo==3;
            Presentation.Pose(Facing,finisher?.29f:.2f);
            if(finisher) Game.Effects.Echo(Visual);
            Game.Effects.Slash((Vector2)transform.position+Vector2.up*.3f,Facing,finisher?new Color(1,.75f,.25f):new Color(.4f,.88f,1),finisher?1.33f:1.01f,combo==2);
            Vector2 center=(Vector2)transform.position+Vector2.up*.3f+Facing*.78f;
            if(swordSwing!=null) StopCoroutine(swordSwing);
            swordSwing=StartCoroutine(SwingSword(Facing));
            var hit=new HashSet<CombatActor>();
            foreach(var collider in Physics2D.OverlapCircleAll(center,finisher?.765f:.549f))
            {
                var actor=collider.GetComponent<CombatActor>();
                if(actor!=null&&actor!=this&&hit.Add(actor)&&Game.LineClear(transform.position,actor.transform.position))
                    actor.TakeHit(2,transform.position,finisher?5.5f:2.4f);
                var feature=collider.GetComponent<DungeonFeature>();
                if(feature!=null&&Game.LineClear(transform.position,feature.transform.position,true)) feature.Strike();
            }
        }
        IEnumerator SwingSword(Vector2 direction)
        {
            sword.enabled=true; sword.color=Color.white; sword.sortingOrder=15;
            float duration=combo==3?.29f:.21f;
            for(float elapsed=0;elapsed<duration;elapsed+=Time.deltaTime)
            {
                float p=elapsed/duration;
                float swing=Mathf.SmoothStep(0,1,Mathf.Clamp01((p-.08f)*1.6f));
                float sweep=Mathf.Lerp(combo==3?-106:-74,combo==3?110:72,swing)*(combo==2?-1:1);
                Vector2 arc=Quaternion.Euler(0,0,sweep)*direction;
                float reach=.54f+Mathf.Sin(p*Mathf.PI)*(combo==3?.65f:.39f);
                sword.transform.position=transform.position+Vector3.up*.3f+(Vector3)(arc*reach);
                sword.transform.rotation=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.up,direction)+sweep+45);
                yield return null;
            }
            sword.enabled=false; swordSwing=null;
        }
        public override bool TakeHit(int amount,Vector2 origin,float force=4f)
        {
            if(Shielded && Game.CanPlay && !Dead && Time.time>=immuneUntil)
            {
                Shielded=false;
                immuneUntil=Time.time+.85f;
                Game.Sound("impacto_metal");
                Game.Effects.Pulse(Body.position,1.7f,Color.cyan);
                Game.UI.PotionNotice("El escudo absorbió el golpe.");
                return false;
            }
            if(!base.TakeHit(amount,origin,force)) return false;
            Game.Shake(.18f);
            return true;
        }
        public void Heal(int amount) { Health=Mathf.Min(MaxHealth,Health+amount); }
        protected override void Die() { Body.linearVelocity=Vector2.zero; Game.Defeat(); }
    }

    public sealed class SealProjectile : MonoBehaviour
    {
        public DungeonGame Game;
        public Vector2 Direction;
        public float Speed;
        public int Damage=1;
        float age;
        void Update()
        {
            if(Game==null||!Game.CanPlay) return;
            if(Game.Boss!=null && Game.Boss.Dead) { Destroy(gameObject); return; }
            age+=Time.deltaTime;
            transform.position+=(Vector3)(Direction*Speed*Time.deltaTime);
            if(age>5f||!Game.Walkable(Vector2Int.FloorToInt(transform.position))) { Destroy(gameObject); return; }
            if(Vector2.Distance(transform.position,Game.Player.transform.position+Vector3.up*.2f)<.48f)
            { Game.Player.TakeHit(Damage,transform.position); Destroy(gameObject); }
        }
    }
}
