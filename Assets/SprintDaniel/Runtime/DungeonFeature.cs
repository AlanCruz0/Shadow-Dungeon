using System.Collections;
using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    public sealed class DungeonFeature : MonoBehaviour
    {
        public DungeonGame Game { get; private set; }
        public FeaturePlan Plan { get; private set; }
        public SpriteRenderer Visual { get; private set; }
        public bool Open { get; private set; }
        public bool Collected { get; private set; }
        public bool Moving { get; private set; }
        public bool Activated { get; private set; }
        public Vector2Int OriginalCell { get { return Plan.Cell; } }
        public Vector2 InteractionPosition { get { return Plan.Kind==FeatureKind.Door&&Visual!=null?Visual.transform.position:transform.position; } }
        Vector3 originalPosition;
        Collider2D solid;
        SpriteRenderer glow;
        float bob;
        bool lastOccupied;
        public bool Interactive
        {
            get
            {
                if(Collected) return false;
                switch(Plan.Kind)
                {
                    case FeatureKind.Sign: case FeatureKind.Block: case FeatureKind.Reset:
                    case FeatureKind.Rune: case FeatureKind.Exit: case FeatureKind.Checkpoint: case FeatureKind.Chest: return true;
                    case FeatureKind.Door: return !Open;
                    default: return false;
                }
            }
        }
        public string Prompt
        {
            get
            {
                switch(Plan.Kind)
                {
                    case FeatureKind.Sign: return "E · leer inscripción";
                    case FeatureKind.Block: return "E · empujar bloque";
                    case FeatureKind.Reset: return "E · reiniciar contrapesos";
                    case FeatureKind.Rune: return "E · activar "+new[]{"LUNA","SOL","ESTRELLA"}[Plan.Value];
                    case FeatureKind.Exit: return "E · "+(Game.levelIndex==0?"descender a la Cripta":"subir al Santuario");
                    case FeatureKind.Checkpoint: return "E · descansar y anclar el recuerdo";
                    case FeatureKind.Chest: return Open?"E · releer diario":"E · abrir cofre";
                    case FeatureKind.Door: return Plan.Id=="key"?"E · abrir con una llave":Plan.Id=="crystals"?"E · abrir el sello de los tres cristales":"Sello · resuelve el acertijo";
                    default: return "";
                }
            }
        }
        public void Initialize(DungeonGame game,FeaturePlan plan)
        {
            Game=game; Plan=plan; originalPosition=transform.position; bob=plan.Cell.x*.4f+plan.Cell.y;
            string sprite="Env_Sign"; int order=10;
            switch(plan.Kind)
            {
                case FeatureKind.Door: sprite=plan.Value==1?"Env_Door_V":"Env_Door_H"; break;
                case FeatureKind.Key: sprite="Env_Key"; break;
                case FeatureKind.Crystal: sprite="Item_Dimond"; break;
                case FeatureKind.Heal: sprite="Item_Poition_Blue"; break;
                case FeatureKind.Spike: sprite="Spikes"; order=2; break;
                case FeatureKind.Block: sprite="Env_GraveB"; break;
                case FeatureKind.Plate: sprite="Floor_Metal"; order=1; break;
                case FeatureKind.Rune: sprite="Env_Altar"; break;
                case FeatureKind.Reset: sprite="Env_Lever_Off"; break;
                case FeatureKind.Exit: sprite=game.levelIndex==0?"Env_Ladder_Down":"Env_Ladder_Up"; order=2; break;
                case FeatureKind.Checkpoint: sprite="Env_Heart"; break;
                case FeatureKind.Chest: sprite="Env_Chess_A"; break;
            }
            Visual=game.SpriteObject(plan.Kind.ToString(),game.assets.Sprite(sprite),transform.position,order).GetComponent<SpriteRenderer>();
            Visual.transform.SetParent(transform,true);
            if(plan.Kind==FeatureKind.Door)
            {
                var box=gameObject.AddComponent<BoxCollider2D>(); solid=box;
                box.size=plan.Value==1?new Vector2(.7f,2f):new Vector2(3f,.7f);
                box.offset=plan.Value==1?new Vector2(0,.5f):new Vector2(1,0);
                Visual.transform.localPosition=box.offset;
                if(Visual.sprite!=null)
                {
                    Vector2 desired=plan.Value==1?new Vector2(1,2):new Vector2(3,1.5f);
                    Visual.transform.localScale=new Vector3(desired.x/Visual.sprite.bounds.size.x,desired.y/Visual.sprite.bounds.size.y,1);
                }
                if((plan.Id=="runes"&&CampaignState.HasCrystal(2))||(plan.Id=="weights"&&CampaignState.HasCrystal(0))) OpenDoor(false);
            }
            if(plan.Kind==FeatureKind.Block)
            {
                var box=gameObject.AddComponent<BoxCollider2D>(); box.size=Vector2.one*.76f; solid=box;
                var rb=gameObject.AddComponent<Rigidbody2D>(); rb.bodyType=RigidbodyType2D.Kinematic;
                Visual.color=new Color(.7f,.85f,.95f);
            }
            if(plan.Kind==FeatureKind.Plate||plan.Kind==FeatureKind.Spike||plan.Kind==FeatureKind.Rune)
            {
                var disk=game.Disk(transform.position,.46f,new Color(.25f,.65f,.8f,.25f),2);
                disk.transform.SetParent(transform,true); glow=disk.GetComponent<SpriteRenderer>();
            }
            if(plan.Kind==FeatureKind.Crystal)
            {
                Visual.color=new Color(.4f,.95f,1f);
                Visual.transform.localScale=Vector3.one*1.2f;
                game.PointLight(transform,Vector2.up*.2f,3f,.65f,new Color(.35f,.85f,1));
                if(CampaignState.HasCrystal(plan.Value)) { Collected=true; gameObject.SetActive(false); }
            }
            if(plan.Kind==FeatureKind.Rune)
            {
                game.WorldLabel(new[]{"LUNA","SOL","ESTRELLA"}[plan.Value],transform.position+Vector3.up*1.3f,.75f);
                Visual.color=new[]{new Color(.55f,.7f,1),new Color(1,.8f,.35f),new Color(.85f,.55f,1)}[plan.Value];
            }
            if(plan.Kind==FeatureKind.Plate)
            {
                Visual.color=new Color(1,.76f,.35f);
                Visual.transform.localScale=Vector3.one*.82f;
                game.WorldLabel(plan.Value==0?"I":"II",transform.position+Vector3.up*.6f,.95f);
            }
            if(plan.Kind==FeatureKind.Exit) game.PointLight(transform,Vector2.zero,3f,.6f,new Color(.45f,1,.68f));
        }
        void Update()
        {
            if(Game==null||!Game.CanPlay||Collected||Game.Player==null) return;
            float distance=Vector2.Distance(transform.position,Game.Player.transform.position);
            if(Plan.Kind==FeatureKind.Key||Plan.Kind==FeatureKind.Crystal||Plan.Kind==FeatureKind.Heal)
            {
                Visual.transform.localPosition=Vector3.up*(.14f+Mathf.Sin(Time.time*2.5f+bob)*.08f);
                if(distance<.7f) Collect(Game.Player);
            }
            if(Plan.Kind==FeatureKind.Crystal&&!string.IsNullOrEmpty(Plan.Id))
                Visual.color=Game.EncounterAlive(Plan.Id)?new Color(.35f,.38f,.5f):new Color(.4f,.95f,1);
            if(Plan.Kind==FeatureKind.Spike)
            {
                float phase=(Time.time+Plan.Value*.55f)%3.3f;
                bool warning=phase>=1.5f&&phase<2.35f;
                bool active=phase>=2.35f&&phase<2.9f;
                Visual.sprite=Game.assets.Sprite(active?"Spikes_Act":"Spikes");
                glow.color=active?new Color(1,.18f,.12f,.65f):warning?new Color(1,.67f,.15f,.3f+Mathf.PingPong(Time.time*3,.4f)):new Color(.25f,.4f,.55f,.12f);
                if(active&&distance<.64f) Game.Player.TakeHit(1,transform.position,3);
            }
            if(Plan.Kind==FeatureKind.Plate)
            {
                bool occupied=Game.PlateOccupied(this);
                glow.color=occupied?new Color(.35f,1,.65f,.7f):new Color(1,.72f,.25f,.42f);
                if(occupied&&!lastOccupied) Game.Sound("placa");
                lastOccupied=occupied;
            }
            if(Plan.Kind==FeatureKind.Checkpoint&&distance<1.2f&&CampaignState.AllCrystals&&!CampaignState.BossCheckpoint)
                Rest(Game.Player);
        }
        public void Interact(PlayerActor player)
        {
            if(!Game.CanPlay) return;
            switch(Plan.Kind)
            {
                case FeatureKind.Sign: Game.Sound("pagina"); Game.UI.Lore(Plan.Text); break;
                case FeatureKind.Chest:
                    if(!Open) { Open=true; player.Heal(2); Game.Sound("cofre"); Game.Burst(transform.position,new Color(1,.8f,.3f),12); }
                    Game.UI.Lore(Plan.Text); break;
                case FeatureKind.Checkpoint: Rest(player); break;
                case FeatureKind.Exit:
                    if(Game.levelIndex==1&&(CampaignState.CrystalMask&3)!=3) Game.Toast("Todavía faltan cristales en la Cripta.",3);
                    else Game.Travel();
                    break;
                case FeatureKind.Door:
                    if(Plan.Id=="key")
                    {
                        if(player.Keys>0) { player.Keys--; OpenDoor(); }
                        else { Game.Sound("cerrada"); Game.Toast("La puerta necesita la llave del archivo.",3); }
                    }
                    else if(Plan.Id=="crystals")
                    {
                        if(Game.Boss!=null&&Game.Boss.Active) return;
                        if(CampaignState.AllCrystals) OpenDoor();
                        else Game.Toast("El sello responde a los tres cristales.",3);
                    }
                    else Game.Toast(Plan.Id=="weights"?"Dos pesos deben ocupar las dos placas.":"La memoria de los astros abre este sello.",3);
                    break;
                case FeatureKind.Block:
                    if(!Moving)
                    {
                        Vector2 away=(Vector2)transform.position-player.Body.position;
                        Vector2Int dir=Mathf.Abs(away.x)>Mathf.Abs(away.y)?new Vector2Int(away.x>0?1:-1,0):new Vector2Int(0,away.y>0?1:-1);
                        Vector2Int next=Vector2Int.FloorToInt(transform.position)+dir;
                        if(Game.Walkable(next)) StartCoroutine(PushTo(next)); else Game.Toast("El bloque no puede avanzar. La palanca permite reiniciar.",2);
                    }
                    break;
                case FeatureKind.Reset: Game.ResetWeights(); break;
                case FeatureKind.Rune: Game.ActivateRune(this); break;
            }
        }
        void Rest(PlayerActor player)
        {
            player.Heal(player.MaxHealth);
            if(CampaignState.AllCrystals)
            {
                CampaignState.BossCheckpoint=true;
                Game.Toast("Recuerdo anclado. Si caes, volverás a este santuario.",4);
            }
            else Game.Toast("La luz restaura tu vida. Reúne los tres cristales.",3);
            Game.Sound("santuario");
        }
        IEnumerator PushTo(Vector2Int target)
        {
            Moving=true; Vector3 start=transform.position,end=LevelDesign.Center(target);
            for(float t=0;t<1;t+=Time.deltaTime/.17f) { transform.position=Vector3.Lerp(start,end,t); yield return null; }
            transform.position=end; Moving=false; Physics2D.SyncTransforms(); Game.Sound("piedra");
        }
        public void ResetBlock()
        {
            StopAllCoroutines(); Moving=false; transform.position=originalPosition; Physics2D.SyncTransforms();
        }
        public void SetRune(bool enabled)
        {
            Activated=enabled;
            if(glow!=null) glow.color=enabled?new Color(.55f,1,.7f,.8f):new Color(.3f,.4f,.7f,.2f);
        }
        public bool Collect(PlayerActor player)
        {
            if(Collected) return false;
            string cue="llave";
            if(Plan.Kind==FeatureKind.Heal)
            {
                if(player.Health==player.MaxHealth) return false;
                cue="pocion"; player.Heal(3); Game.Toast("La luz restaura 3 puntos de vida.",2);
            }
            else if(Plan.Kind==FeatureKind.Key) { player.Keys++; Game.Toast("Llave del archivo obtenida. Busca el paso al este.",3); }
            else if(Plan.Kind==FeatureKind.Crystal)
            {
                if(Game.EncounterAlive(Plan.Id)) { Game.Toast("El cristal está velado. Derrota a sus guardianes.",2); return false; }
                cue="cristal"; CampaignState.Collect(Plan.Value);
                Game.Toast("CRISTAL RECUPERADO · "+CampaignState.CrystalCount+" / 3",4);
            }
            else return false;
            Collected=true; Game.Sound(cue); Game.Burst(transform.position,Game.Design.Accent,18);
            gameObject.SetActive(false); return true;
        }
        public void OpenDoor(bool announce=true)
        {
            if(Open) return;
            Open=true; if(solid!=null) solid.enabled=false;
            Visual.color=new Color(.45f,.85f,.7f,.24f);
            if(announce) { Game.Sound("desbloqueo"); Game.Burst(transform.position,Game.Design.Accent,14); Game.Toast("El sello se ha abierto.",2); }
        }
        public void CloseDoor()
        {
            Open=false; if(solid!=null) solid.enabled=true; Visual.color=new Color(.9f,.4f,.45f);
        }
        public bool BlocksCell(Vector2Int cell)
        {
            if(Plan.Kind==FeatureKind.Block) return cell==Vector2Int.FloorToInt(transform.position);
            if(Plan.Kind!=FeatureKind.Door||Open) return false;
            if(Plan.Value==1) return cell.x==Plan.Cell.x&&cell.y>=Plan.Cell.y&&cell.y<Plan.Cell.y+2;
            return cell.y==Plan.Cell.y&&cell.x>=Plan.Cell.x&&cell.x<Plan.Cell.x+3;
        }
    }
}
