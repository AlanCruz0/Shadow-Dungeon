using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    public sealed class CustodianActor : CombatActor
    {
        protected override float HitImmunitySeconds => .23f;
        protected override string HitCue { get { return "impacto_metal"; } }
        public bool Active { get; private set; }
        public int CompletedAttacks { get; private set; }
        public int PatternMask { get; private set; }
        public int Phase { get { return Health<=MaxHealth/3?3:Health<=MaxHealth*2/3?2:1; } }
        public bool Enraged { get { return Phase>=2; } }
        public bool Guarded
        {
            get { foreach(var f in Game.Features) if(f.WardActive) return true; return false; }
        }
        bool busy;
        GameObject sanctuary;
        int pattern,lastPhase=1;
        float nextAttack,routeAt;
        Vector2 forcedVelocity;
        List<Vector2> route=new List<Vector2>();
        int routeIndex;
        SpriteRenderer shield,hammer,crown;
        readonly Transform[] orbit=new Transform[6];
        float nextPulse;
        public void Configure(DungeonGame game)
        {
            Initialize(game,game.assets.Sprite("Char_Skeletone"),198);
            Presentation.SetSize(Vector3.one*2.95f);
            Visual.transform.localScale=Vector3.one*2.95f;
            baseColor=new Color(1,.74f,.37f); Visual.color=baseColor;
            GetComponent<CircleCollider2D>().radius=.62f; Body.mass=10;
            shield=game.Disk(transform.position,1.15f,new Color(.6f,.4f,1,.24f),8).GetComponent<SpriteRenderer>(); shield.transform.SetParent(transform,true);
            hammer=game.SpriteObject("Martillo del Custodio",game.assets.Sprite("Item_Hammer"),transform.position,15).GetComponent<SpriteRenderer>();
            hammer.transform.SetParent(transform,true); hammer.transform.localScale=Vector3.one*2; hammer.enabled=false;
            crown=game.SpriteObject("Corona solar",AscentIcons.Crown,transform.position,16).GetComponent<SpriteRenderer>();
            crown.transform.SetParent(transform,true);
            crown.transform.localScale=Vector3.one*1.6f;
            for(int i=0;i<orbit.Length;i++)
            {
                var fragment=game.SpriteObject("Fragmento astral",i%2==0?game.assets.Sprite("Item_Dimond"):AscentIcons.Star,transform.position,12);
                fragment.transform.SetParent(transform,true);
                orbit[i]=fragment.transform;
            }
            game.PointLight(transform,Vector2.up,5,1.1f,new Color(.9f,.45f,.9f));
        }
        void Update()
        {
            if(Game==null||!Game.CanPlay||Dead) return;
            shield.enabled=Guarded;
            Color fire=Phase==1?new Color(1,.74f,.33f):Phase==2?new Color(.85f,.48f,1):new Color(1,.3f,.18f);
            baseColor=fire;
            crown.color=fire;
            crown.transform.localPosition=Vector3.up*(2.5f+.14f*Mathf.Sin(Time.time*4));
            for(int i=0;i<orbit.Length;i++)
            {
                float angle=Time.time*(.9f+.45f*Phase)+Mathf.PI*2*i/orbit.Length;
                orbit[i].localPosition=new Vector3(Mathf.Cos(angle)*1.95f,1.25f+Mathf.Sin(angle)*1.55f,0);
                orbit[i].localScale=Vector3.one*(Guarded?1.1f:.65f);
                orbit[i].GetComponent<SpriteRenderer>().color=fire;
            }
            if(Active && Time.time>=nextPulse)
            {
                nextPulse=Time.time+2.6f-.45f*Phase;
                Game.Effects.Pulse(Body.position,2.1f,fire);
            }
            if(!Active)
            {
                var p=Game.Player.Body.position;
                if(p.y>136&&p.y<151&&p.x>31&&p.x<55&&CampaignState.AllCrystals)
                { Active=true; Game.Shake(.26f); Game.Effects.Pulse(Body.position,5,fire); nextAttack=Time.time+1.4f; Game.StartBossFight(); }
                return;
            }
            if(Phase>lastPhase)
            {
                if(lastPhase==1) foreach(var f in Game.Features) if(f.Plan.Kind==FeatureKind.Ward) f.AwakenWard();
                lastPhase=Phase; Visual.color=fire; Game.Shake(.28f); Game.Effects.Pulse(Body.position,6,fire);
                Game.DropPotion(Game.Player.Body.position,2);
                Game.Sound("aviso_custodio");
                Game.Toast(Phase==2?"FASE II · rompe los dos sellos laterales para retirar su armadura.":"FASE III · los mandobles se encadenan. Esquiva y espera su recuperación.",2);
                Game.Burst(transform.position,new Color(.8f,.4f,1),35);
            }
            if(!busy&&Time.time>=nextAttack) StartCoroutine(AttackPattern());
        }
        void FixedUpdate()
        {
            if(Body==null) return;
            if(!Active||Dead||!Game.CanPlay) { Body.linearVelocity=Vector2.zero; return; }
            if(busy) { Body.linearVelocity=forcedVelocity; return; }
            Vector2 p=Game.Player.Body.position;
            if(Vector2.Distance(p,Body.position)<2.7f) { Body.linearVelocity=Vector2.zero; return; }
            if(Time.time>=routeAt) { route=Game.FindPath(Body.position,p); routeIndex=0; routeAt=Time.time+.6f; }
            while(routeIndex<route.Count&&Vector2.Distance(Body.position,route[routeIndex])<.18f) routeIndex++;
            Body.linearVelocity=routeIndex<route.Count?(route[routeIndex]-Body.position).normalized*(Phase==3?2.05f:1.5f):Vector2.zero;
        }
        IEnumerator AttackPattern()
        {
            busy=true; forcedVelocity=Vector2.zero; Body.linearVelocity=Vector2.zero;
            int current=pattern++%6;
            if(current==0) yield return Slam();
            else if(current==1) yield return Waves();
            else if(current==2) yield return Dash();
            else if(current==3) yield return Eclipse();
            else if(current==4) yield return FallingStars();
            else yield return Spiral();
            if(Dead) yield break;
            CompletedAttacks++; PatternMask|=1<<current;
            Game.UI.BossIntent(Guarded?"SELLOS ACTIVOS · rompe los dos sellos laterales":"RECUPERACIÓN · acércate y ataca");
            hammer.enabled=false; forcedVelocity=Vector2.zero;
            yield return new WaitForSeconds(Phase==3?.68f:.95f);
            busy=false; nextAttack=Time.time+.4f;
        }
        IEnumerator Eclipse()
        {
            Game.UI.BossIntent("ECLIPSE · entra en el refugio azul");
            Game.Sound("aviso_custodio");
            Vector2 player=Game.Player.Body.position;
            Vector2 refuge=new Vector2(player.x<43?40:46,player.y<143?140:146);
            sanctuary=Game.Disk(refuge,2.1f,new Color(.1f,.88f,1,.68f),6);
            var sigil=Game.SpriteObject("Refugio",Game.assets.Sprite("Item_Shield"),refuge,7);
            sigil.transform.SetParent(sanctuary.transform,true);
            float duration=Phase==3?2.1f:2.65f;
            for(float elapsed=0;elapsed<duration;elapsed+=.35f)
            {
                Game.Effects.Pulse(refuge,2.2f,Color.cyan);
                Game.Effects.Pulse(Body.position,2+elapsed*4,Color.red);
                yield return new WaitForSeconds(.35f);
            }
            Destroy(sanctuary);
            Game.Shake(.22f);
            Game.Sound("mandoble");
            if(Vector2.Distance(Game.Player.Body.position,refuge)>2.1f) Game.Player.TakeHit(4,Body.position);
        }
        IEnumerator Spiral()
        {
            Game.UI.BossIntent("ESPIRAL · gira entre los rayos");
            Game.Telegraph(Body.position,2,.7f,Color.red);
            yield return new WaitForSeconds(.7f);
            for(int step=0;step<5+Phase;step++)
            {
                Game.Effects.Pulse(Body.position,1.8f,Color.magenta);
                for(int ray=0;ray<4;ray++)
                {
                    Vector2 heading=Quaternion.Euler(0,0,step*15+ray*90)*Vector2.right;
                    Game.Projectile(Body.position,heading,4.6f,2,Color.magenta);
                }
                yield return new WaitForSeconds(.23f);
            }
        }
        IEnumerator Slam()
        {
            int repeats=Phase==3?3:Phase==2?2:1;
            for(int i=0;i<repeats;i++)
            {
                Game.UI.BossIntent(repeats>1?"MANDOBLES · cambia de posición":"MANDOBLE · sal del círculo rojo");
                Game.Sound("aviso_custodio");
                Vector2 direction=(Game.Player.Body.position-Body.position).normalized;
                Vector2 impact=Body.position+Vector2.ClampMagnitude(Game.Player.Body.position-Body.position,4);
                Presentation.Pose(-direction,.95f); SetHammer(direction);
                Game.Telegraph(impact,1.85f,.95f,new Color(1,.3f,.15f,.4f));
                yield return new WaitForSeconds(.95f); if(Dead) yield break;
                Presentation.Pose(direction,.25f);
                Game.Effects.Slash(Body.position,direction,new Color(1,.62f,.3f),2.2f);
                hammer.transform.localPosition=(Vector3)direction*1.7f;
                hammer.transform.Rotate(0,0,102);
                Game.Effects.Pulse(impact,2.1f,Color.yellow);
                Game.Effects.Impact(impact,new Color(1,.7f,.4f));
                Game.Burst(impact,new Color(1,.53f,.2f),28); Game.Shake(.2f); Game.Sound("mandoble");
                if(Vector2.Distance(Game.Player.Body.position,impact)<1.85f&&Game.LineClear(impact,Game.Player.Body.position)) Game.Player.TakeHit(3,impact,6);
                yield return new WaitForSeconds(.22f);
            }
        }
        IEnumerator Waves()
        {
            Game.UI.BossIntent("ONDAS DEL SELLO · busca los huecos");
            Game.Telegraph(Body.position,1.35f,.95f,new Color(.9f,.35f,1,.4f));
            Presentation.Pose(Vector2.up,.95f);
            yield return new WaitForSeconds(.95f); if(Dead) yield break;
            ShootWave(pattern*13);
            if(Phase>=2) { yield return new WaitForSeconds(.5f); if(!Dead) ShootWave(pattern*13+22.5f); }
            if(Phase==3) { yield return new WaitForSeconds(.42f); if(!Dead) ShootWave(pattern*13+45); }
        }
        IEnumerator Dash()
        {
            Game.UI.BossIntent("EMBESTIDA · sal de la línea ámbar");
            Vector2 direction=(Game.Player.Body.position-Body.position).normalized;
            Game.Effects.Aim(Body.position,Body.position+direction*7,.95f,new Color(1,.72f,.3f));
            Game.Sound("aviso_custodio"); SetHammer(direction); Presentation.Pose(-direction,.95f);
            yield return new WaitForSeconds(.95f); if(Dead) yield break;
            Game.Sound("mandoble");
            for(float t=0;t<.7f;t+=Time.fixedDeltaTime)
            {
                Vector2 next=Body.position+direction*.8f;
                if(next.x<32||next.x>54||next.y<136||next.y>150||!Game.Walkable(Vector2Int.FloorToInt(next))) break;
                forcedVelocity=direction*7;
                if(Vector2.Distance(Body.position,Game.Player.Body.position)<1.2f) Game.Player.TakeHit(3,Body.position,5);
                if(Mathf.FloorToInt(t*50)%5==0) Game.Effects.Echo(Visual,.25f);
                yield return new WaitForFixedUpdate();
            }
            forcedVelocity=Vector2.zero; Body.linearVelocity=Vector2.zero;
            Game.Burst(Body.position,baseColor,20);
        }
        IEnumerator FallingStars()
        {
            Game.UI.BossIntent("LLUVIA ASTRAL · abandona las tres marcas");
            Vector2 center=Game.Player.Body.position;
            var marks=new[]{center,center+new Vector2(2.7f,1),center+new Vector2(-2.7f,-1)};
            for(int i=0;i<marks.Length;i++)
            {
                marks[i]=new Vector2(Mathf.Clamp(marks[i].x,32.5f,53.5f),Mathf.Clamp(marks[i].y,136.5f,149.5f));
                Game.Telegraph(marks[i],1.25f,1.1f+i*.18f,new Color(.8f,.45f,1,.4f));
            }
            Game.Sound("aviso_custodio");
            yield return new WaitForSeconds(1.1f);
            foreach(var p in marks)
            {
                if(Dead) yield break;
                Game.Effects.Pulse(p,1.4f,new Color(.8f,.48f,1));
                Game.Effects.Impact(p,new Color(.85f,.6f,1)); Game.Burst(p,new Color(.75f,.45f,1),22); Game.Sound("onda_sello");
                if(Vector2.Distance(p,Game.Player.Body.position)<1.25f) Game.Player.TakeHit(2,p);
                yield return new WaitForSeconds(.18f);
            }
        }
        void SetHammer(Vector2 direction)
        { hammer.enabled=true; hammer.transform.localPosition=(Vector3)direction*1.1f+Vector3.up*.8f; hammer.transform.rotation=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.up,direction)-35); }
        void ShootWave(float offset)
        {
            Game.Sound("onda_sello");
            for(int i=0;i<8;i++)
            {
                float a=(offset+i*45)*Mathf.Deg2Rad;
                Game.Projectile(Body.position+Vector2.up*.3f,new Vector2(Mathf.Cos(a),Mathf.Sin(a)),Phase==3?5.1f:4.1f,2);
            }
        }
        public override bool TakeHit(int amount,Vector2 origin,float force=4)
        {
            if(!Active || Guarded || Phase>lastPhase) return false;
            int floor=Phase==1?MaxHealth*2/3:Phase==2?MaxHealth/3:0;
            return base.TakeHit(Mathf.Min(amount,Health-floor),origin,0);
        }
        protected override void Die()
        {
            StopAllCoroutines(); if(sanctuary!=null) Destroy(sanctuary); Body.linearVelocity=Vector2.zero;
            Game.Burst(transform.position,new Color(1,.8f,.35f),60);
            Game.Sound("muerte_custodio"); Visual.enabled=false; hammer.enabled=shield.enabled=false;
            Active=false; GetComponent<CircleCollider2D>().enabled=false;
            crown.enabled=false;
            foreach(var gem in orbit) gem.gameObject.SetActive(false);
            foreach(var shot in FindObjectsByType<SealProjectile>(FindObjectsSortMode.None)) Destroy(shot.gameObject);
            Game.UI.HideBoss();
            Game.Audio.SetMusic("santuario",1.3f);
            Game.Player.Heal(6);
            StartCoroutine(Dawn());
        }
        IEnumerator Dawn()
        {
            Game.Effects.Death(Visual);
            Game.Shake(.32f);
            for(int i=0;i<3;i++)
            {
                Game.Effects.Pulse(Body.position,3+i*2,new Color(1,.8f,.4f));
                Game.Burst(Body.position,Color.yellow,28);
                yield return new WaitForSeconds(.38f);
            }
            foreach(var door in Game.Features)
                if(door.Plan.Kind==FeatureKind.Door && door.Plan.Id=="dawn") door.OpenDoor(false);
            Game.Sound("portal");
            Game.Toast("El juramento se ha roto.\nSube al Santuario y cruza la puerta del amanecer.",5);
        }
    }
}
