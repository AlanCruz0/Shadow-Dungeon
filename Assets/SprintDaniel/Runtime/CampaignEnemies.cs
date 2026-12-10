using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    public sealed class ShadowActor : CombatActor
    {
        public EnemyRole Role { get; private set; }
        public bool Fast { get { return Role==EnemyRole.Stalker; } }
        public string Encounter { get; private set; }
        public int AttacksStarted { get; private set; }
        public int ShotsFired { get; private set; }
        public bool WindingUp { get; private set; }
        protected override string DeathCue { get { return Fast?"muerte_acechador":"muerte_sombra"; } }
        Vector2 patrolA,patrolB,target;
        List<Vector2> path=new List<Vector2>();
        int pathIndex;
        float repathAt,nextAttack;
        bool chase,attacking;
        public bool Engaged => isActiveAndEnabled && !Dead && (attacking || chase);
        Coroutine attack;
        SpriteRenderer weapon;
        public void Configure(DungeonGame game,EnemyPlan plan)
        {
            Role=plan.Role; Encounter=plan.Encounter;
            string sprite=Role==EnemyRole.Watcher?"Char_Eye":Role==EnemyRole.Sentinel?"Char_Skeletone":Fast?"Char_Snake":"Char_Trader";
            Initialize(game,game.assets.Sprite(sprite),Role==EnemyRole.Sentinel?16:Role==EnemyRole.Shadow?10:8);
            baseColor=Role==EnemyRole.Watcher?new Color(.9f,.53f,1):Role==EnemyRole.Sentinel?new Color(1,.72f,.44f):Fast?new Color(.48f,.88f,.96f):new Color(.8f,.66f,.94f);
            Visual.color=baseColor;
            patrolA=transform.position; patrolB=patrolA+plan.Patrol; target=patrolB;
            nextAttack=Time.time+1.05f+plan.Cell.x%3*.15f;
            game.PointLight(transform,Vector2.up*.3f,1.4f,.28f,baseColor);
            weapon=game.SpriteObject("Arma enemiga",game.assets.Sprite(Role==EnemyRole.Sentinel?"Item_Hammer":"Item_Sword"),transform.position,14).GetComponent<SpriteRenderer>();
            weapon.transform.SetParent(transform,true); weapon.transform.localScale=Vector3.one*.8f; weapon.enabled=false;
        }
        void FixedUpdate()
        {
            if(Game==null||!Game.CanPlay||Dead) { if(Body!=null) Body.linearVelocity=Vector2.zero; return; }
            if(Time.time<knockUntil||attacking) return;
            Vector2 player=Game.Player.Body.position;
            float distance=Vector2.Distance(Body.position,player);
            if(distance>19) { Body.linearVelocity=Vector2.zero; chase=false; return; }
            bool visible=Game.LineClear(Body.position,player);
            if(distance<9&&visible) chase=true;
            if(Encounter=="archivo" || Encounter=="escriba" || Encounter=="jardin") chase=true;
            if(distance>12) chase=false;
            if(Game.Battle==Encounter && !string.IsNullOrEmpty(Encounter)) chase=true;
            if(chase&&visible&&Time.time>=nextAttack&&distance<(Role==EnemyRole.Watcher?7:Fast?4.2f:1.65f)&&Game.TryEnemyAttack(this))
            { attacking=true; attack=StartCoroutine(AttackRoutine(player)); return; }
            if(chase)
            {
                target=player;
                if(Role==EnemyRole.Watcher&&visible&&distance>3.8f&&distance<6) { Body.linearVelocity=Vector2.zero; return; }
                if(Role==EnemyRole.Watcher&&distance<3.8f)
                {
                    var retreat=Body.position+(Body.position-player).normalized*2;
                    if(Game.Walkable(Vector2Int.FloorToInt(retreat))) target=retreat;
                }
            }
            else if(Vector2.Distance(Body.position,target)<.3f) target=Vector2.Distance(target,patrolB)<.1f?patrolA:patrolB;
            if(Time.time>=repathAt) { path=Game.LineClear(Body.position,target)?new List<Vector2>{target}:Game.FindPath(Body.position,target); pathIndex=0; repathAt=Time.time+.4f; }
            while(pathIndex<path.Count&&Vector2.Distance(Body.position,path[pathIndex])<.18f) pathIndex++;
            Vector2 direction=pathIndex<path.Count?(path[pathIndex]-Body.position).normalized:Vector2.zero;
            float speed=Role==EnemyRole.Sentinel?1.2f:Fast?2.35f:1.65f;
            Body.linearVelocity=direction*(chase?speed*(1.17f+.075f*Game.levelIndex):speed*.65f);
            if(direction.x!=0) Visual.flipX=direction.x<0;
        }
        IEnumerator AttackRoutine(Vector2 targetPoint)
        {
            AttacksStarted++; WindingUp=true; Body.linearVelocity=Vector2.zero;
            Vector2 direction=(targetPoint-Body.position).normalized;
            float windup=Role==EnemyRole.Watcher?.72f:Role==EnemyRole.Sentinel?.72f:Fast?.54f:.47f;
            bool charge=Fast&&Vector2.Distance(targetPoint,Body.position)>1.5f;
            Presentation.Pose(-direction,windup);
            Visual.color=new Color(1,.42f,.32f); Game.Sound("aviso_acechador");
            if(Role==EnemyRole.Watcher||charge) Game.Effects.Aim(Body.position,targetPoint,windup,new Color(1,.52f,.2f));
            else Game.Telegraph(Body.position+direction*.7f,Role==EnemyRole.Sentinel?1.35f:1,windup,new Color(1,.4f,.2f,.5f));
            weapon.enabled=Role!=EnemyRole.Watcher; weapon.transform.localPosition=(Vector3)direction*.6f+Vector3.up*.4f;
            weapon.transform.rotation=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.up,direction)-55);
            for(float t=0;t<windup;t+=Time.deltaTime)
            {
                float p=t/windup;
                weapon.transform.localPosition=(Vector3)direction*(.65f-p*.4f)+Vector3.up*(.4f+p*.6f);
                weapon.transform.rotation=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.up,direction)-55-65*p);
                Visual.color=Color.Lerp(baseColor,new Color(1,.28f,.16f),.4f+p*.6f);
                yield return null;
            }
            weapon.transform.localPosition=(Vector3)direction*.93f+Vector3.up*.28f;
            weapon.transform.rotation=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.up,direction)+45);
            WindingUp=false; Visual.color=baseColor; Presentation.Pose(direction,.25f);
            if(Role==EnemyRole.Watcher)
            { Game.Projectile(Body.position+direction*.5f,direction,4.6f); Game.Effects.Pulse(Body.position,.74f,baseColor); ShotsFired++; Game.Sound("onda_sello"); }
            else if(charge)
            {
                Game.Effects.Slash(Body.position,direction,baseColor,1);
                for(float t=0;t<.42f;t+=Time.fixedDeltaTime)
                {
                    Body.linearVelocity=direction*7f;
                    if(Mathf.FloorToInt(t*50)%4==0) Game.Effects.Echo(Visual);
                    if(Vector2.Distance(Body.position,Game.Player.Body.position)<.9f) Game.Player.TakeHit(1,Body.position);
                    yield return new WaitForFixedUpdate();
                }
            }
            else
            {
                float range=Role==EnemyRole.Sentinel?1.9f:1.5f;
                Game.Effects.Slash(Body.position+Vector2.up*.3f,direction,baseColor,range*.8f);
                if(Role==EnemyRole.Sentinel) Game.Effects.Pulse(Body.position+direction*.7f,1.35f,baseColor);
                Game.Sound(Role==EnemyRole.Sentinel?"mandoble":"espada");
                if(Vector2.Distance(Body.position,Game.Player.Body.position)<range&&Vector2.Dot(direction,(Game.Player.Body.position-Body.position).normalized)>.2f&&Game.LineClear(Body.position,Game.Player.Body.position))
                    Game.Player.TakeHit(Role==EnemyRole.Sentinel?2:1,Body.position);
            }
            Body.linearVelocity=Vector2.zero;
            yield return new WaitForSeconds(.14f);
            weapon.enabled=false;
            yield return new WaitForSeconds(Role==EnemyRole.Sentinel?.9f:.65f);
            attacking=false; attack=null; nextAttack=Time.time+(Role==EnemyRole.Watcher?1.15f:.52f); Game.EndEnemyAttack(this);
        }
        public void Freeze()
        {
            CeaseAttack();
            Body.linearVelocity=Vector2.zero;
            nextAttack=knockUntil=Time.time+2.5f;
            Game.Effects.Pulse(Body.position,.9f,Color.cyan);
        }
        public void CeaseAttack()
        {
            if(attack!=null) StopCoroutine(attack);
            attack=null; attacking=false; WindingUp=false;
            if(weapon!=null) weapon.enabled=false;
            if(Game!=null) Game.EndEnemyAttack(this);
        }
        public override bool TakeHit(int amount,Vector2 origin,float force=4)
        {
            bool braced=WindingUp && (Role==EnemyRole.Sentinel || (AttacksStarted%2==0 && Game.levelIndex>0));
            if(!base.TakeHit(amount,origin,braced?0:force)) return false;
            Game.AlertCombat();
            if(braced && !Dead) return true;
            CeaseAttack(); nextAttack=Time.time+.36f; return true;
        }
        void OnDisable() { CeaseAttack(); }
    }
}
