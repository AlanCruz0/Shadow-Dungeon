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
        bool Cursed => Plan.Kind==FeatureKind.Chest && (Plan.Id=="archivo" || Plan.Id=="escriba" || Plan.Id=="jardin");
        bool wardAwake;
        public int Durability { get; private set; } = 6;
        public bool WardActive { get { return Plan.Kind==FeatureKind.Ward&&wardAwake&&!Collected; } }
        public bool HazardActive { get; private set; }
        public bool Interactive
        {
            get
            {
                if(Collected) return false;
                switch(Plan.Kind)
                {
                    case FeatureKind.Sign: case FeatureKind.Block: case FeatureKind.Reset:
                    case FeatureKind.Rune: case FeatureKind.Exit: case FeatureKind.Checkpoint: case FeatureKind.Chest: return true;
                    case FeatureKind.Brazier: case FeatureKind.Valve: case FeatureKind.Shrine: return !Activated;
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
                    case FeatureKind.Reset: return Plan.Id=="spar"?"E · invocar rival":"E · reiniciar contrapesos";
                    case FeatureKind.Rune: return "E · activar "+new[]{"LUNA","SOL","ESTRELLA"}[Plan.Value];
                    case FeatureKind.Exit: return Game.Training?"E · terminar tutorial":Game.levelIndex==0?"E · subir a la Cripta":Game.levelIndex==1?"E · subir al Templo":"E · cruzar el umbral y salir";
                    case FeatureKind.Checkpoint: return "E · descansar y anclar el recuerdo";
                    case FeatureKind.Chest: return Open?"E · releer diario":Cursed?"E · cofre maldito  /  Vence a dos guardianes por un escudo":"E · abrir cofre";
                    case FeatureKind.Brazier: return "E · encender "+(Plan.Id=="astral"?"sello astral":"faro");
                    case FeatureKind.Valve: return "E · girar válvula del acueducto";
                    case FeatureKind.Shrine: return "E · restaurar vida · un uso";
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
                case FeatureKind.Door: sprite=plan.Value!=0?"Env_Door_V":"Env_Door_H"; break;
                case FeatureKind.Key: sprite="Env_Key"; break;
                case FeatureKind.Crystal: sprite="Item_Dimond"; break;
                case FeatureKind.Heal: sprite="Item_Poition_Blue"; break;
                case FeatureKind.Spike: sprite="Spikes"; order=2; break;
                case FeatureKind.Block: sprite="Env_GraveB"; break;
                case FeatureKind.Plate: sprite="Floor_Metal"; order=1; break;
                case FeatureKind.Rune: sprite="Env_Altar"; break;
                case FeatureKind.Reset: sprite="Env_Lever_Off"; break;
                case FeatureKind.Exit: sprite="Env_Ladder_Up"; order=2; break;
                case FeatureKind.Checkpoint: sprite="Env_Heart"; break;
                case FeatureKind.Chest: sprite="Env_Chess_A"; break;
                case FeatureKind.Brazier: sprite="Env_Altar"; break;
                case FeatureKind.Valve: sprite="Env_Lever_Off"; break;
                case FeatureKind.Shrine: sprite="Item_Poition_Green"; break;
                case FeatureKind.Urn: sprite="Prop_Vase_E"; break;
                case FeatureKind.Relic: sprite="anim:Coin"; break;
                case FeatureKind.FlameJet: sprite="Env_Spot"; order=2; break;
                case FeatureKind.Ward: sprite="Char_Heat"; break;
            }
            Visual=game.SpriteObject(plan.Kind.ToString(),game.assets.Sprite(sprite),transform.position,order).GetComponent<SpriteRenderer>();
            Visual.transform.SetParent(transform,true);
            if(plan.Kind==FeatureKind.Urn||plan.Kind==FeatureKind.Ward)
            {
                var box=gameObject.AddComponent<BoxCollider2D>(); box.size=Vector2.one*.62f;
                box.isTrigger=plan.Kind==FeatureKind.Ward; solid=box;
                if(plan.Kind==FeatureKind.Ward) { solid.enabled=false; Visual.enabled=false; }
            }
            if(Cursed) game.PointLight(transform,Vector2.zero,2.5f,.85f,new Color(1,.14f,.4f));
            if(plan.Kind==FeatureKind.Relic)
            {
                var animator=Visual.gameObject.AddComponent<Animator>(); animator.runtimeAnimatorController=game.assets.Animation("Coin");
                if(CampaignState.HasRelic(game.levelIndex,plan.Cell)) { Collected=true; gameObject.SetActive(false); }
            }
            if(plan.Kind==FeatureKind.FlameJet)
            {
                var disk=game.Disk(transform.position,1.05f,new Color(.6f,.3f,.1f,.12f),2);
                disk.transform.SetParent(transform,true); glow=disk.GetComponent<SpriteRenderer>();
                var bubbles=game.SpriteObject("Brasas animadas",game.assets.Sprite("anim:Bubbles"),transform.position,3);
                bubbles.transform.SetParent(transform,true);
                bubbles.GetComponent<SpriteRenderer>().color=new Color(1,.55f,.25f,.7f);
                bubbles.AddComponent<Animator>().runtimeAnimatorController=game.assets.Animation("Bubbles");
            }
            if(plan.Kind==FeatureKind.Brazier||plan.Kind==FeatureKind.Valve)
                game.WorldLabel(plan.Kind==FeatureKind.Valve?"VÁLVULA":plan.Id=="astral"?"SELLO":"FARO",transform.position+Vector3.up*1.1f,.7f);
            if(plan.Kind==FeatureKind.Door)
            {
                var box=gameObject.AddComponent<BoxCollider2D>(); solid=box;
                box.size=plan.Value==2?new Vector2(.7f,3):plan.Value==1?new Vector2(.7f,2f):new Vector2(3f,.7f);
                box.offset=plan.Value==2?Vector2.up:plan.Value==1?new Vector2(0,.5f):new Vector2(1,0);
                Visual.transform.localPosition=box.offset;
                Visual.sprite=DungeonArt.Gate(plan.Value);
                Visual.sortingOrder=13;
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
                Visual.enabled=false;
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
            if(plan.Kind==FeatureKind.Exit && plan.Id=="dawn")
            {
                Visual.sprite=AscentIcons.Portal;
                Visual.transform.localScale=Vector3.one*3;
                Visual.transform.localPosition=Vector3.up*1.6f;
                game.PointLight(transform,Vector2.up,6,2.8f,new Color(1,.8f,.48f));
                for(int i=0;i<3;i++)
                {
                    var crystal=game.SpriteObject("Luz recuperada",game.assets.Sprite("Item_Dimond"),
                        transform.position+new Vector3((i-1)*1.7f,i==1?4.6f:3.7f,0),13);
                    crystal.transform.localScale=Vector3.one*1.6f;
                }
            }
            else if(plan.Kind==FeatureKind.Exit) game.PointLight(transform,Vector2.zero,3f,.6f,new Color(.45f,1,.68f));
        }
        bool fullNotice;
        float visibleAt;
        public void Reveal()
        {
            Visual.enabled=true;
            visibleAt=Time.time+.65f;
            Game.PointLight(transform,Vector2.up*.2f,3f,1.2f,new Color(.35f,.85f,1));
            Game.Burst(transform.position,Color.cyan,35);
            Game.Effects.Pulse(transform.position,2.3f,Color.cyan);
        }
        void Update()
        {
            if(Game==null||!Game.CanPlay||Collected||Game.Player==null) return;
            if(Plan.Kind==FeatureKind.Crystal && (!Visual.enabled || Time.time<visibleAt)) return;
            float distance=Vector2.Distance(transform.position,Game.Player.transform.position);
            if(Plan.Kind==FeatureKind.Heal)
            {
                if(distance>1) fullNotice=false;
                if(distance<.7f && Game.Player.Health==Game.Player.MaxHealth && !fullNotice)
                {
                    fullNotice=true;
                    Game.UI.PotionNotice("Vida completa. La poción se queda aquí.  +"+Plan.Value+" vida");
                }
            }
            if(Plan.Kind==FeatureKind.Exit && Plan.Id=="dawn" && distance<10)
                Visual.color=Color.Lerp(Color.white,new Color(1,.8f,.5f),Mathf.PingPong(Time.time,.65f));
            if(Plan.Kind==FeatureKind.Key||Plan.Kind==FeatureKind.Crystal||Plan.Kind==FeatureKind.Heal||Plan.Kind==FeatureKind.Relic)
            {
                Visual.transform.localPosition=Vector3.up*(.14f+Mathf.Sin(Time.time*2.5f+bob)*.08f);
                if(distance<.7f) Collect(Game.Player);
            }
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
            if(Plan.Kind==FeatureKind.FlameJet)
            {
                float phase=(Time.time+Plan.Value*.8f)%4.8f;
                HazardActive=phase>=3.2f&&phase<4f;
                glow.color=HazardActive?new Color(1,.22f,.05f,.65f):phase>=2.2f?new Color(1,.75f,.18f,.35f):new Color(.4f,.35f,.18f,.12f);
                Visual.transform.localScale=Vector3.one*(HazardActive?1.3f:1);
                if(HazardActive&&distance<1.05f) Game.Player.TakeHit(1,transform.position,3);
            }
            if(WardActive) Visual.transform.localPosition=Vector3.up*(.4f+Mathf.Sin(Time.time*4)*.12f);
        }
        public void Interact(PlayerActor player)
        {
            if(!Game.CanPlay) return;
            switch(Plan.Kind)
            {
                case FeatureKind.Sign: Game.Sound("pagina"); Game.UI.Lore(Plan.Text); break;
                case FeatureKind.Chest:
                    if(Cursed && !Open)
                    {
                        if(!Activated)
                        {
                            Activated=true;
                            Game.AwakenChest(this);
                            break;
                        }
                        if(Game.EncounterAlive(Plan.Id))
                        {
                            Game.Toast("Derrota a los guardianes del cofre.",2);
                            break;
                        }
                        player.GiveShield();
                        Visual.sprite=Game.assets.Sprite("Env_Chess_B");
                    }
                    if(!Open) { Open=true; player.Heal(2); Game.Sound("cofre"); Game.Burst(transform.position,new Color(1,.8f,.3f),12); }
                    Game.UI.Lore(Plan.Text); break;
                case FeatureKind.Checkpoint: Rest(player); break;
                case FeatureKind.Exit:
                    if(Game.Training) { Game.ReturnMenu(); break; }
                    if(Game.levelIndex==1&&(CampaignState.CrystalMask&3)!=3) Game.Toast("Todavía faltan cristales en la Cripta.",3);
                    else if(Game.levelIndex==2) Game.FinishCampaign();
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
                    else Game.Toast(Plan.Id switch {
                        "weights"=>"Empuja cada bloque una casilla hacia fuera y cinco al norte.",
                        "runes"=>"Activa Luna, Sol y Estrella, en ese orden.",
                        "astral"=>"Enciende los dos altares de la galería.",
                        "lanterns"=>"Busca los faros del depósito y del taller.",
                        "aqueduct"=>"Gira las válvulas del noroeste y del sureste.",
                        "temple" or "fragments"=>"Reúne los cristales de esta etapa para poder subir.",
                        "shortcut"=>"Libera el observatorio al este.",
                        "dawn"=>"El Custodio guarda la salida de la cumbre.",
                        _=>"Derrota a los guardianes y completa la prueba."
                    },3);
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
                case FeatureKind.Reset: if(Plan.Id=="spar") Game.Summon(); else Game.ResetWeights(); break;
                case FeatureKind.Rune: Game.ActivateRune(this); break;
                case FeatureKind.Brazier: case FeatureKind.Valve:
                    if(!Activated)
                    {
                        Activated=true;
                        Visual.sprite=Game.assets.Sprite(Plan.Kind==FeatureKind.Valve?"Env_Lever_On":"anim:Torch");
                        if(Plan.Kind==FeatureKind.Brazier) Visual.gameObject.AddComponent<Animator>().runtimeAnimatorController=Game.assets.Animation("Torch");
                        Game.PointLight(transform,Vector2.up*.5f,4,.8f,Game.Design.Accent);
                        Game.Sound("runa_1"); Game.Burst(transform.position,Game.Design.Accent,15);
                        Game.CheckMechanisms(Plan.Id);
                    }
                    break;
                case FeatureKind.Shrine:
                    if(player.Health==player.MaxHealth) { Game.UI.PotionNotice("Vida completa. Puedes volver al manantial después."); break; }
                    if(!Activated) { Activated=true; player.Heal(6); Visual.color=new Color(.4f,.5f,.5f); Game.Sound("santuario"); Game.Toast("El manantial restaura tu vida. Su luz se ha consumido.",3); }
                    break;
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
        public void AwakenWard()
        {
            if(Plan.Kind!=FeatureKind.Ward||Collected) return;
            wardAwake=true; Visual.enabled=true; solid.enabled=true;
            Visual.color=new Color(.65f,.5f,1); Visual.transform.localScale=Vector3.one*1.5f;
            Game.PointLight(transform,Vector2.zero,2.5f,.75f,new Color(.65f,.4f,1));
        }
        public bool Strike()
        {
            if(Collected||!Game.CanPlay) return false;
            if(Plan.Kind!=FeatureKind.Urn&&!WardActive) return false;
            Durability-=Plan.Kind==FeatureKind.Urn?6:2;
            Game.Effects.Impact(transform.position,new Color(1,.8f,.5f)); Game.Sound("impacto_metal");
            if(Durability>0) return true;
            Collected=true; if(solid!=null) solid.enabled=false;
            Game.Burst(transform.position,Game.Design.Accent,18); Visual.enabled=false;
            if(Plan.Kind==FeatureKind.Urn&&Plan.Value==0) Game.DropPotion(transform.position,1);
            if(Plan.Kind==FeatureKind.Ward) { Game.Sound("desbloqueo"); Game.Toast("Un sello del Custodio se ha roto.",2); }
            return true;
        }
        public bool Collect(PlayerActor player)
        {
            if(Collected) return false;
            string cue="llave";
            if(Plan.Kind==FeatureKind.Heal)
            {
                if(player.Health==player.MaxHealth) return false;
                int restored=Mathf.Min(player.MaxHealth-player.Health,Plan.Value);
                cue="pocion"; player.Heal(restored); Game.UI.PotionNotice("Poción azul   +"+restored+" vida     "+player.Health+" / "+player.MaxHealth);
            }
            else if(Plan.Kind==FeatureKind.Key) { player.Keys++; Game.Toast("Llave obtenida. Abre la puerta al norte de la bóveda.",3); }
            else if(Plan.Kind==FeatureKind.Crystal)
            {
                if(!Game.Released(Plan.Id)||!Visual.enabled||Time.time<visibleAt) return false;
                cue="cristal"; CampaignState.Collect(Plan.Value);
                Game.Toast("CRISTAL RECUPERADO · "+CampaignState.CrystalCount+" / 3",4);
            }
            else if(Plan.Kind==FeatureKind.Relic) { if(!CampaignState.CollectRelic(Game.levelIndex,Plan.Cell)) return false; cue="cristal"; Game.Toast("Recuerdo de los guardianes recuperado · "+CampaignState.Relics,2); }
            else return false;
            Collected=true; Game.Sound(cue); Game.Burst(transform.position,Game.Design.Accent,18);
            gameObject.SetActive(false); return true;
        }
        public void OpenDoor(bool announce=true)
        {
            if(Open) return;
            Open=true; if(solid!=null) solid.enabled=false;
            Visual.enabled=false;
            if(announce) { Game.Sound("desbloqueo"); Game.Burst(InteractionPosition,Game.Design.Accent,14); Game.Toast("El sello se ha abierto.",2); }
        }
        public void CloseDoor()
        {
            Open=false; if(solid!=null) solid.enabled=true; Visual.enabled=true; Visual.color=Color.white;
        }
        public bool BlocksCell(Vector2Int cell)
        {
            if(Plan.Kind==FeatureKind.Block) return cell==Vector2Int.FloorToInt(transform.position);
            if(Plan.Kind==FeatureKind.Urn&&!Collected) return cell==Plan.Cell;
            if(Plan.Kind!=FeatureKind.Door||Open) return false;
            if(Plan.Value!=0) return cell.x==Plan.Cell.x&&cell.y>=Plan.Cell.y&&cell.y<=Plan.Cell.y+Plan.Value;
            return cell.y==Plan.Cell.y&&cell.x>=Plan.Cell.x&&cell.x<Plan.Cell.x+3;
        }
    }
}
