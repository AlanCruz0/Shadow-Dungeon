using System.Collections;
using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    /// <summary>Short lived, readable combat shapes and frame animation using the project's pixel art.</summary>
    public sealed class CampaignEffects : MonoBehaviour
    {
        public DungeonGame Game;
        public int Slashes { get; private set; }
        public void Slash(Vector2 point,Vector2 direction,Color color,float radius=1.1f,bool reverse=false)
        { Slashes++; StartCoroutine(SlashRoutine(point,direction,color,radius,reverse)); }
        LineRenderer Stroke(string title,Color color,float width)
        {
            var line=new GameObject(title,typeof(LineRenderer)).GetComponent<LineRenderer>();
            line.sharedMaterial=Game.assets.particleMaterial; line.useWorldSpace=true;
            line.startWidth=width; line.endWidth=width*.3f;
            line.startColor=color; line.endColor=new Color(color.r,color.g,color.b,.05f);
            line.sortingOrder=18; line.numCapVertices=2; return line;
        }
        IEnumerator SlashRoutine(Vector2 point,Vector2 direction,Color color,float radius,bool reverse)
        {
            var line=Stroke("Estela de ataque",color,.16f); line.positionCount=18;
            float heading=Mathf.Atan2(direction.y,direction.x);
            for(float t=0;t<.20f;t+=Time.deltaTime)
            {
                float progress=t/.20f;
                for(int i=0;i<18;i++)
                {
                    float a=heading+Mathf.Lerp(-1.15f,1.15f,(float)i/17)*(reverse?-1:1)+progress*.35f;
                    line.SetPosition(i,point+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius*(.75f+progress*.25f));
                }
                line.startColor=new Color(color.r,color.g,color.b,1-progress);
                yield return null;
            }
            Destroy(line.gameObject);
        }
        public void Area(Vector2 point,float radius,float duration,Color color)
        { StartCoroutine(AreaRoutine(point,radius,duration,color)); }
        IEnumerator AreaRoutine(Vector2 point,float radius,float duration,Color color)
        {
            var fill=Game.Disk(point,radius,new Color(color.r,color.g,color.b,.15f),3);
            var ring=Stroke("Contorno de peligro",new Color(color.r,color.g,color.b,.9f),.065f);
            ring.loop=true; ring.positionCount=48; ring.sortingOrder=4;
            for(float t=0;t<duration;t+=Time.deltaTime)
            {
                float progress=t/duration;
                for(int i=0;i<48;i++)
                {
                    float a=i*Mathf.PI*2/48;
                    ring.SetPosition(i,point+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius);
                }
                fill.transform.localScale=Vector3.one*radius*2*(.5f+.5f*progress);
                fill.GetComponent<SpriteRenderer>().color=new Color(color.r,color.g,color.b,.12f+.3f*progress);
                yield return null;
            }
            Destroy(fill); Destroy(ring.gameObject);
        }
        public void Aim(Vector2 from,Vector2 to,float duration,Color color)
        { StartCoroutine(AimRoutine(from,to,duration,color)); }
        IEnumerator AimRoutine(Vector2 from,Vector2 to,float duration,Color color)
        {
            var line=Stroke("Línea de trayectoria",color,.09f); line.positionCount=2;
            line.SetPosition(0,from); line.SetPosition(1,to);
            yield return new WaitForSeconds(duration); Destroy(line.gameObject);
        }
        public void Impact(Vector2 point,Color color) { StartCoroutine(ImpactRoutine(point,color)); }
        IEnumerator ImpactRoutine(Vector2 point,Color color)
        {
            var frames=Game.assets.impactFrames;
            if(frames==null||frames.Length==0) yield break;
            var sprite=Game.SpriteObject("Impacto animado",frames[0],point,20).GetComponent<SpriteRenderer>();
            sprite.color=color; sprite.transform.localScale=Vector3.one*1.4f;
            foreach(var frame in frames) { sprite.sprite=frame; yield return new WaitForSeconds(.045f); }
            Destroy(sprite.gameObject);
        }
        public void Echo(SpriteRenderer body,float seconds=.2f)
        { StartCoroutine(FadeCopy(body,seconds,false)); }
        public void Death(SpriteRenderer body) { StartCoroutine(FadeCopy(body,.45f,true)); }
        IEnumerator FadeCopy(SpriteRenderer body,float seconds,bool death)
        {
            var copy=Game.SpriteObject(death?"Disolución del enemigo":"Eco de esquiva",body.sprite,body.transform.position,9).GetComponent<SpriteRenderer>();
            Vector3 scale=body.transform.lossyScale; copy.transform.localScale=scale; copy.flipX=body.flipX;
            Color color=death?body.color:new Color(.55f,.85f,1);
            for(float t=0;t<seconds;t+=Time.deltaTime)
            {
                float p=t/seconds;
                copy.color=new Color(color.r,color.g,color.b,(death?1:.4f)*(1-p));
                copy.transform.localScale=scale*(death?1-p*.75f:1);
                if(death) copy.transform.position+=Vector3.up*Time.deltaTime*.5f;
                yield return null;
            }
            Destroy(copy.gameObject);
        }
    }

    public sealed class CombatPresentation : MonoBehaviour
    {
        CombatActor actor;
        Vector3 size;
        float poseUntil,poseDuration,hitUntil;
        Vector2 direction;
        SpriteRenderer healthTrack,healthFill;
        public void Initialize(CombatActor owner)
        {
            actor=owner; size=transform.localScale;
            if(owner is PlayerActor||owner is CustodianActor) return;
            healthTrack=owner.Game.Box("Vida enemiga",owner.transform.position+Vector3.up*1.25f,new Vector2(.85f,.09f),new Color(.07f,.03f,.09f),21);
            healthTrack.transform.SetParent(owner.transform,true);
            healthFill=owner.Game.Box("Vida restante",healthTrack.transform.position,new Vector2(.81f,.055f),new Color(.85f,.33f,.40f),22);
            healthFill.transform.SetParent(owner.transform,true);
        }
        public void Pose(Vector2 facing,float duration) { direction=facing; poseDuration=duration; poseUntil=Time.time+duration; }
        public void SetSize(Vector3 scale) { size=scale; }
        public void Hit() { hitUntil=Time.time+.13f; }
        void LateUpdate()
        {
            if(actor==null||actor.Body==null) return;
            float moving=Mathf.Clamp01(actor.Body.linearVelocity.magnitude);
            float bounce=Mathf.Abs(Mathf.Sin(Time.time*11))*moving;
            float pose=poseUntil>Time.time?Mathf.Sin((1-(poseUntil-Time.time)/poseDuration)*Mathf.PI):0;
            float hurt=hitUntil>Time.time?Mathf.Sin((hitUntil-Time.time)*24):0;
            transform.localPosition=Vector3.up*(bounce*.07f)+(Vector3)direction*pose*.12f;
            transform.localScale=new Vector3(size.x*(1+pose*.14f+hurt*.1f),size.y*(1-pose*.12f-hurt*.12f+bounce*.035f),size.z);
            transform.localRotation=Quaternion.Euler(0,0,pose*direction.x*-13);
            if(healthTrack!=null)
            {
                bool visible=actor.Health<actor.MaxHealth&&!actor.Dead;
                healthTrack.enabled=healthFill.enabled=visible;
                healthFill.transform.localScale=new Vector3(.81f*actor.Health/actor.MaxHealth,.055f,1);
            }
        }
    }
}
