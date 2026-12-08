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
        }
        public virtual bool TakeHit(int amount, Vector2 origin, float force=4f)
        {
            if(Dead || !Game.CanPlay || Time.time<immuneUntil) return false;
            Health=Mathf.Max(0,Health-amount); immuneUntil=Time.time+HitImmunitySeconds;
            Vector2 push=((Vector2)transform.position-origin).normalized;
            if(push.sqrMagnitude<.1f) push=Vector2.down;
            Body.linearVelocity=push*force; knockUntil=Time.time+.16f;
            Game.Burst(transform.position+Vector3.up*.4f,baseColor,8);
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
            Game.ActorDefeated(this);
            Destroy(gameObject);
        }
    }

    public sealed class PlayerActor : CombatActor
    {
        public Vector2 Facing { get; private set; } = Vector2.down;
        public int Keys;
        public bool Automated;
        public int AttackCount { get; private set; }
        public bool SwordVisible { get { return sword!=null&&sword.enabled; } }
        public float DodgeCooldown { get { return Mathf.Max(0,nextDodge-Time.time); } }
        Vector2 input;
        float nextDodge, dodgeUntil;
        Coroutine swordSwing;
        protected override float HitImmunitySeconds { get { return 1f; } }
        protected override string HitCue { get { return "dano"; } }
        Animator animator;
        SpriteRenderer sword;
        DungeonFeature selected;
        public override void Initialize(DungeonGame game,Sprite sprite,int health)
        {
            base.Initialize(game,sprite,health); gameObject.tag="Player";
            animator=Visual.gameObject.AddComponent<Animator>(); animator.runtimeAnimatorController=game.assets.Animation("Hero");
            sword=game.SpriteObject("Espada",game.assets.Sprite("Item_Sword"),transform.position,15).GetComponent<SpriteRenderer>();
            sword.transform.SetParent(transform,true); sword.enabled=false;
            game.PointLight(transform,Vector2.up*.5f,6f,.72f,new Color(1,.84f,.59f));
        }
        void Update()
        {
            if(Game==null || !Game.CanPlay || Dead || Automated) { input=Vector2.zero; return; }
            var k=Keyboard.current; if(k==null) return;
            input=new Vector2(
                (k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0),
                (k.wKey.isPressed||k.upArrowKey.isPressed?1:0)-(k.sKey.isPressed||k.downArrowKey.isPressed?1:0));
            input=Vector2.ClampMagnitude(input,1);
            if(input.sqrMagnitude>0) Facing=input;
            if(Facing.x!=0) Visual.flipX=Facing.x<0;
            if(animator!=null) animator.Play(input.sqrMagnitude>0?"Move":"Idle");
            if(k.spaceKey.wasPressedThisFrame) Attack();
            if((k.leftShiftKey.wasPressedThisFrame||k.rightShiftKey.wasPressedThisFrame)&&Time.time>=nextDodge)
            {
                dodgeUntil=Time.time+.18f; immuneUntil=dodgeUntil; nextDodge=Time.time+1.15f;
                Game.Sound("esquiva");
                Game.Burst(transform.position,new Color(.7f,.85f,1,.65f),6);
            }
            selected=Game.NearestFeature(transform.position);
            Game.UI.Prompt(selected==null?"":selected.Prompt);
            if(k.eKey.wasPressedThisFrame&&selected!=null) selected.Interact(this);
            if(Time.time<immuneUntil) Visual.color=new Color(1,1,1,.35f+Mathf.PingPong(Time.time*8,.65f));
            else Visual.color=Color.white;
        }
        void FixedUpdate()
        {
            if(Game==null||!Game.CanPlay||Dead) { if(Body!=null) Body.linearVelocity=Vector2.zero; return; }
            if(Time.time<knockUntil) return;
            Body.linearVelocity=Time.time<dodgeUntil?Facing*8f:input*3.8f;
        }
        public void Attack()
        {
            if(Game==null||!Game.CanPlay||Dead) return;
            AttackCount++; Game.Sound("espada");
            Vector2 center=(Vector2)transform.position+Vector2.up*.3f+Facing*.78f;
            if(swordSwing!=null) StopCoroutine(swordSwing);
            swordSwing=StartCoroutine(SwingSword(Facing));
            var hit=new HashSet<CombatActor>();
            foreach(var collider in Physics2D.OverlapCircleAll(center,.64f))
            {
                var actor=collider.GetComponent<CombatActor>();
                if(actor!=null&&actor!=this&&hit.Add(actor)&&Game.LineClear(transform.position,actor.transform.position))
                    actor.TakeHit(2,transform.position);
            }
        }
        IEnumerator SwingSword(Vector2 direction)
        {
            sword.enabled=true;
            for(float elapsed=0;elapsed<.16f;elapsed+=Time.deltaTime)
            {
                float sweep=Mathf.Lerp(-65,65,elapsed/.16f);
                Vector2 arc=Quaternion.Euler(0,0,sweep)*direction;
                sword.transform.position=transform.position+Vector3.up*.3f+(Vector3)(arc*.78f);
                sword.transform.rotation=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.up,direction)+sweep+45);
                yield return null;
            }
            sword.enabled=false; swordSwing=null;
        }
        public override bool TakeHit(int amount,Vector2 origin,float force=4f)
        {
            if(!base.TakeHit(amount,origin,force)) return false;
            Game.Shake(.18f);
            return true;
        }
        public void Heal(int amount) { Health=Mathf.Min(MaxHealth,Health+amount); }
        protected override void Die() { Body.linearVelocity=Vector2.zero; Game.Defeat(); }
    }

    public sealed class ShadowActor : CombatActor
    {
        public bool Fast { get; private set; }
        protected override string DeathCue { get { return Fast?"muerte_acechador":"muerte_sombra"; } }
        public string Encounter { get; private set; }
        Vector2 patrolA,patrolB,target,chargeDirection;
        List<Vector2> path=new List<Vector2>();
        int pathIndex;
        float repathAt, chargeAt, windupUntil, chargingUntil;
        bool chase, winding;
        public void Configure(DungeonGame game,EnemyPlan plan)
        {
            Initialize(game,game.assets.Sprite(plan.Fast?"Char_Snake":"Char_Trader"),plan.Fast?4:6);
            Fast=plan.Fast; Encounter=plan.Encounter;
            baseColor=Fast?new Color(.48f,.88f,.96f):new Color(.8f,.66f,.94f); Visual.color=baseColor;
            patrolA=transform.position; patrolB=patrolA+plan.Patrol; target=patrolB;
            chargeAt=Time.time+2;
            game.PointLight(transform,Vector2.up*.3f,1.4f,.28f,baseColor);
        }
        void FixedUpdate()
        {
            if(Game==null||!Game.CanPlay||Dead) { if(Body!=null) Body.linearVelocity=Vector2.zero; return; }
            if(Time.time<knockUntil) return;
            if(Time.time<chargingUntil) { Body.linearVelocity=chargeDirection*5.8f; return; }
            if(winding)
            {
                Body.linearVelocity=Vector2.zero;
                if(Time.time>=windupUntil) { winding=false; chargingUntil=Time.time+.38f; chargeAt=Time.time+2.3f; Visual.color=baseColor; }
                return;
            }
            float distance=Vector2.Distance(transform.position,Game.Player.transform.position);
            if(distance<7.5f&&Game.LineClear(transform.position,Game.Player.transform.position)) chase=true;
            if(distance>11f) chase=false;
            if(chase)
            {
                target=Game.Player.transform.position;
                if(Fast&&distance<4.3f&&distance>1.1f&&Time.time>=chargeAt&&Game.LineClear(transform.position,target))
                {
                    winding=true; windupUntil=Time.time+.6f;
                    chargeDirection=(target-(Vector2)transform.position).normalized;
                    Visual.color=new Color(1,.35f,.22f);
                    Game.Sound("aviso_acechador");
                    Game.Telegraph((Vector2)transform.position+chargeDirection*1.4f,.8f,.6f,new Color(1,.47f,.17f,.3f));
                    Body.linearVelocity=Vector2.zero; return;
                }
            }
            else if(Vector2.Distance(transform.position,target)<.3f) target=Vector2.Distance(target,patrolB)<.1f?patrolA:patrolB;
            if(Time.time>=repathAt)
            {
                path=Game.FindPath(transform.position,target); pathIndex=0; repathAt=Time.time+.4f;
            }
            while(pathIndex<path.Count&&Vector2.Distance(Body.position,path[pathIndex])<.17f) pathIndex++;
            Vector2 direction=pathIndex<path.Count?(path[pathIndex]-Body.position).normalized:Vector2.zero;
            Body.linearVelocity=direction*(chase?(Fast?2.35f:1.65f):(Fast?1.45f:1f));
            if(direction.x!=0) Visual.flipX=direction.x<0;
        }
        void OnCollisionStay2D(Collision2D collision)
        {
            var player=collision.gameObject.GetComponent<PlayerActor>();
            if(player!=null&&!Dead&&Game.CanPlay) player.TakeHit(1,transform.position);
        }
    }

    public sealed class CustodianActor : CombatActor
    {
        protected override string HitCue { get { return "impacto_metal"; } }
        public bool Active { get; private set; }
        public int CompletedAttacks { get; private set; }
        public bool Enraged { get { return Health<=MaxHealth/2; } }
        bool busy;
        float nextAttack;
        int pattern;
        float routeAt;
        List<Vector2> route=new List<Vector2>();
        int routeIndex;
        public void Configure(DungeonGame game)
        {
            Initialize(game,game.assets.Sprite("Char_Skeletone"),36);
            Visual.transform.localScale=Vector3.one*2.4f;
            baseColor=new Color(1,.74f,.37f); Visual.color=baseColor;
            GetComponent<CircleCollider2D>().radius=.62f;
            Body.mass=10;
            game.PointLight(transform,Vector2.up,5f,1.1f,new Color(.9f,.45f,.9f));
        }
        void Update()
        {
            if(Game==null||!Game.CanPlay||Dead) return;
            if(!Active)
            {
                if(Game.Player.transform.position.y>46&&CampaignState.AllCrystals)
                {
                    Active=true; nextAttack=Time.time+1.4f;
                    Game.StartBossFight();
                }
                return;
            }
            if(!busy&&Time.time>=nextAttack) StartCoroutine(AttackPattern());
        }
        void FixedUpdate()
        {
            if(Body==null) return;
            if(!Active||busy||Dead||!Game.CanPlay) { Body.linearVelocity=Vector2.zero; return; }
            Vector2 p=Game.Player.transform.position;
            if(Vector2.Distance(p,Body.position)<=3f) { Body.linearVelocity=Vector2.zero; return; }
            if(Time.time>=routeAt) { route=Game.FindPath(Body.position,p); routeIndex=0; routeAt=Time.time+.55f; }
            while(routeIndex<route.Count&&Vector2.Distance(Body.position,route[routeIndex])<.18f) routeIndex++;
            Body.linearVelocity=routeIndex<route.Count?(route[routeIndex]-Body.position).normalized*.9f:Vector2.zero;
        }
        IEnumerator AttackPattern()
        {
            busy=true; Body.linearVelocity=Vector2.zero;
            if(pattern++%2==0)
            {
                Game.UI.BossIntent("MANDOBLE · sal de la marca");
                Game.Sound("aviso_custodio");
                Vector2 impact=Body.position+Vector2.ClampMagnitude((Vector2)Game.Player.transform.position-Body.position,3.3f);
                Game.Telegraph(impact,1.9f,.95f,new Color(1,.25f,.22f,.42f));
                yield return new WaitForSeconds(.95f);
                if(Dead) yield break;
                Game.Burst(impact,new Color(1,.53f,.2f),28); Game.Shake(.2f); Game.Sound("mandoble");
                if(Vector2.Distance(Game.Player.Body.position,impact)<1.9f&&Game.LineClear(impact,Game.Player.Body.position))
                    Game.Player.TakeHit(2,impact,6f);
            }
            else
            {
                Game.UI.BossIntent("ONDAS DEL SELLO · busca un hueco");
                Game.Telegraph(Body.position,1.3f,.9f,new Color(.9f,.35f,1,.4f));
                yield return new WaitForSeconds(.9f);
                if(Dead) yield break;
                ShootWave(pattern*11f);
                if(Enraged)
                {
                    yield return new WaitForSeconds(.3f);
                    if(!Dead) ShootWave(pattern*11f+22.5f);
                }
            }
            CompletedAttacks++;
            Game.UI.BossIntent(Enraged?"EL SELLO SE FRACTURA · aprovecha su recuperación":"RECUPERACIÓN · acércate y ataca");
            yield return new WaitForSeconds(Enraged?.85f:1.15f);
            busy=false; nextAttack=Time.time+.45f;
        }
        void ShootWave(float offset)
        {
            Game.Sound("onda_sello");
            for(int i=0;i<8;i++)
            {
                float a=(offset+i*45)*Mathf.Deg2Rad;
                Game.Projectile(Body.position+Vector2.up*.3f,new Vector2(Mathf.Cos(a),Mathf.Sin(a)),Enraged?4.3f:3.6f);
            }
        }
        public override bool TakeHit(int amount,Vector2 origin,float force=4f)
        {
            if(!Active) return false;
            return base.TakeHit(amount,origin,0);
        }
        protected override void Die()
        {
            StopAllCoroutines(); Body.linearVelocity=Vector2.zero;
            Game.Burst(transform.position,new Color(1,.8f,.35f),60);
            Game.Sound("muerte_custodio"); Visual.enabled=false;
            Game.FinishCampaign();
        }
    }

    public sealed class SealProjectile : MonoBehaviour
    {
        public DungeonGame Game;
        public Vector2 Direction;
        public float Speed;
        float age;
        void Update()
        {
            if(Game==null||!Game.CanPlay) return;
            age+=Time.deltaTime;
            transform.position+=(Vector3)(Direction*Speed*Time.deltaTime);
            if(age>5f||!Game.Walkable(Vector2Int.FloorToInt(transform.position))) { Destroy(gameObject); return; }
            if(Vector2.Distance(transform.position,Game.Player.transform.position+Vector3.up*.2f)<.48f)
            { Game.Player.TakeHit(1,transform.position); Destroy(gameObject); }
        }
    }
}
