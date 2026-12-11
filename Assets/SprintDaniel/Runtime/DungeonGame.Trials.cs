using System.Collections.Generic;
using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    public sealed partial class DungeonGame
    {
        public string TrialHint { get; private set; }
        public string Battle { get; private set; }
        public bool InTrial => Battle != null;
        readonly HashSet<string> released = new HashSet<string>();
        readonly List<DungeonFeature> crystals = new List<DungeonFeature>();
        readonly List<DungeonFeature> temporaryDoors = new List<DungeonFeature>();
        RectInt bounds;
        int round, trial, pickups, killsSinceDrop;
        float waveAt, endAt, nextMark;
        GameObject spark, glyph;
        public Vector2 GlyphPoint => glyph.transform.position;
        public bool HasGlyph => glyph!=null;
        public bool HitGlyph(Vector2 point)
        {
            if(!HasGlyph || Vector2.Distance(point,GlyphPoint)>.68f) return false;
            Effects.Pulse(GlyphPoint,2,Color.cyan);
            Destroy(glyph);
            glyph=null;
            Sound("acertijo");
            Toast("Runa rota. El pulso de hielo detiene a la guardia.",2);
            foreach(var enemy in Enemies)
                if(enemy!=null && (Training || enemy.Encounter==Battle)) enemy.Freeze();
            return true;
        }
        DungeonFeature prize;
        string Exploration => levelIndex==0?"entrada":levelIndex==1?"cripta":"santuario";
        public bool Released(string id) => released.Contains(id);

        Vector2 RetryPoint()
        {
            var room=Design.Trials[CampaignState.CompletedTrials-1].Bounds;
            return LevelDesign.Center(new Vector2Int(levelIndex==0?86:levelIndex==1?61:37,room.yMax-2));
        }

        void InitializeTrials()
        {
            foreach (var feature in Features)
            {
                if (feature.Plan.Kind!=FeatureKind.Crystal) continue;
                crystals.Add(feature);
                if (feature.Collected) released.Add(feature.Plan.Id);
            }
            foreach (var door in Features)
            {
                if (door.Plan.Kind!=FeatureKind.Door) continue;
                string id=door.Plan.Id;
                if (crystals.Exists(c=>c.Plan.Id==id) || id.StartsWith("in"))
                {
                    temporaryDoors.Add(door);
                    door.OpenDoor(false);
                }
                if (id.StartsWith("out") && int.Parse(id.Substring(3))<CampaignState.CompletedTrials)
                    door.OpenDoor(false);
                if (CampaignState.CompletedTrials>0 && (id=="key"||id=="aqueduct")) door.OpenDoor(false);
                if (id=="shortcut" && CampaignState.HasCrystal(2)) door.OpenDoor(false);
            }
            foreach (var enemy in Enemies)
                if (!string.IsNullOrEmpty(enemy.Encounter)) enemy.gameObject.SetActive(false);
        }

        void OpenGate(string id)
        {
            foreach (var f in Features)
                if (f.Plan.Kind==FeatureKind.Door && f.Plan.Id==id) f.OpenDoor(false);
        }

        float dangerUntil;
        public void AlertCombat()
        {
            if(InTrial || (Boss!=null && Boss.Active)) return;
            dangerUntil=Time.time+3;
            Audio.SetMusic("grieg",.25f);
        }

        void UpdateTrials()
        {
            if(Training) { PracticeUpdate(); return; }
            if (!InTrial)
            {
                if(Boss==null || !Boss.Active)
                {
                    if(Enemies.Exists(e=>e!=null && e.Engaged)) AlertCombat();
                    else if(Time.time>=dangerUntil) Audio.SetMusic(Exploration,.85f);
                }
                if (levelIndex==1 && (CampaignState.CrystalMask&3)==3 && !DoorOpen("fragments")) OpenGate("fragments");
                if (levelIndex==2 && CampaignState.AllCrystals && !DoorOpen("temple")) OpenGate("temple");
                var cell=Vector2Int.FloorToInt(Player.Body.position);
                foreach (var crystal in crystals)
                {
                    if (crystal.Collected || Released(crystal.Plan.Id)) continue;
                    var room=Design.Rooms.Find(r=>r.Bounds.Contains(crystal.Plan.Cell));
                    if (room.Bounds.Contains(cell)) { BeginTrial(room.Bounds,crystal); return; }
                }
                int i=CampaignState.CompletedTrials;
                if (i<Design.Trials.Count && Design.Trials[i].Bounds.Contains(cell))
                    BeginTrial(Design.Trials[i].Bounds,null);
                return;
            }
            if (prize==null)
            {
                if (spark!=null && Vector2.Distance(Player.Body.position,spark.transform.position)<.95f)
                {
                    Sound("runa_"+(1+pickups%3));
                    Burst(spark.transform.position,Design.Accent,14);
                    Player.StarBoost();
                    Destroy(spark); spark=null;
                    if (++pickups<Goal) PlaceSpark();
                }
                if (Time.time>=nextMark && (trial+levelIndex)%3!=0)
                {
                    nextMark=Time.time+5.4f-levelIndex*.45f;
                    StartCoroutine(Starfall(Player.Body.position,Battle));
                    if(trial>=3)
                    {
                        Vector2 across=Player.Body.position+Vector2.right*(Player.Body.position.x<bounds.center.x?2.6f:-2.6f);
                        StartCoroutine(Starfall(across,Battle));
                    }
                }
            }
            int living=0;
            foreach (var enemy in Enemies)
                if (enemy!=null && !enemy.Dead && enemy.Encounter==Battle) living++;
            if (living==0 && (Time.time>=waveAt || (prize==null && CampaignState.Seconds>=endAt && pickups>=Goal)))
            {
                if (prize!=null ? round>=2+prize.Plan.Value : CampaignState.Seconds>=endAt && pickups>=Goal && !HasGlyph)
                {
                    CompleteTrial();
                    return;
                }
                if (prize!=null || CampaignState.Seconds<endAt) SpawnWave();
                else waveAt=Time.time+.5f;
            }
            TrialHint=HasGlyph?"RUNA AZUL   ·   Apunta y dispara con clic derecho    /    Luces "+pickups+" de "+Goal:prize!=null
                ? "CRISTAL   /   Oleada "+round+" de "+(2+prize.Plan.Value)+"    ·    Derrota a los guardianes"
                : "TRAMO "+(trial+1)+" / 5    ·    Luces "+pickups+" / "+Goal+"    ·    "+
                    (endAt>CampaignState.Seconds?"Resiste "+Mathf.CeilToInt(endAt-CampaignState.Seconds)+" s":
                    pickups<Goal?"Toca la estrella dorada":"Acaba con la guardia");
        }

        int Goal => 2+(trial+levelIndex)%3;

        void BeginTrial(RectInt room,DungeonFeature crystal)
        {
            bounds=room; prize=crystal; trial=CampaignState.CompletedTrials;
            Battle=prize!=null?prize.Plan.Id:"in"+trial;
            foreach (var door in temporaryDoors)
            {
                if (door.Plan.Id!=Battle) continue;
                door.CloseDoor();
                Burst(door.InteractionPosition,Color.red,10);
            }
            Sound("cerrada");
            Audio.SetMusic("grieg",.24f);
            round=0; waveAt=0; pickups=0; nextMark=Time.time+4;
            if (prize!=null)
            {
                foreach (var enemy in Enemies)
                    if (enemy!=null && enemy.Encounter==Battle) enemy.gameObject.SetActive(true);
                round=1;
                Toast("Las puertas se han cerrado.\nDerrota a todas las oleadas para revelar el cristal.",2.6f);
            }
            else
            {
                float remaining=CampaignState.AscentSeconds[levelIndex]-CampaignState.Seconds;
                endAt=CampaignState.Seconds+Mathf.Max(12,remaining/(LevelDesign.TrialCount-trial));
                PlaceSpark();
                if(trial==1 || trial==3)
                {
                    Vector2 point=new Vector2(bounds.center.x,bounds.yMax-2.5f);
                    glyph=SpriteObject("Runa de hielo",assets.Sprite("Item_Dimond"),point,14);
                    glyph.transform.localScale=Vector3.one*1.8f;
                    PointLight(glyph.transform,Vector2.zero,3,1.3f,Color.cyan);
                    var halo=Disk(point,.85f,new Color(.1f,.8f,1,.42f),9);
                    halo.transform.SetParent(glyph.transform,true);
                }
                SpawnWave();
                if(HasGlyph) Toast("Rompe la runa azul del norte con el arco.\nApunta y pulsa clic derecho para congelar a los enemigos.",3);
                else Toast("Cada estrella dorada te da 3 s de velocidad.\nResiste y elimina a los guardianes para subir.",2.4f);
            }
        }

        void PlaceSpark()
        {
            int corner=(trial+levelIndex+pickups*3)%4;
            Vector2 point=new Vector2(corner%2==0?bounds.xMin+3.5f:bounds.xMax-3.5f,
                corner<2?bounds.yMax-3.5f:bounds.yMin+3.5f);
            spark=SpriteObject("Luz del ascenso",AscentIcons.Star,point,12);
            spark.transform.localScale=Vector3.one*1.4f;
            PointLight(spark.transform,Vector2.zero,3,1.7f,new Color(1,.73f,.18f));
            Effects.Pulse(point,1.6f,Color.yellow);
        }

        System.Collections.IEnumerator Starfall(Vector2 point,string room)
        {
            Telegraph(point,1.25f,1.15f,new Color(1,.35f,.16f));
            yield return new WaitForSeconds(1.15f);
            if (Battle!=room) yield break;
            Effects.Impact(point,Color.yellow);
            Effects.Pulse(point,1.25f,new Color(1,.55f,.2f));
            if (Vector2.Distance(Player.Body.position,point)<1.25f) Player.TakeHit(1,point);
        }

        void SpawnWave()
        {
            int count=levelIndex==0 && trial==0?1:2;
            if (levelIndex==2 && round%3==2) count++;
            for (int i=0;i<count;i++)
            {
                Vector2Int cell=Vector2Int.RoundToInt(bounds.center);
                for (int tries=0;tries<50;tries++)
                {
                    var c=new Vector2Int(Random.Range(bounds.xMin+2,bounds.xMax-2),Random.Range(bounds.yMin+2,bounds.yMax-2));
                    var point=LevelDesign.Center(c);
                    if (!Walkable(c)||Vector2.Distance(point,Player.Body.position)<4 ||
                        Enemies.Exists(e=>e!=null && Vector2.Distance(e.Body.position,point)<1.5f)) continue;
                    cell=c; break;
                }
                var role=(EnemyRole)((round+trial+levelIndex+i)%4);
                var plan=new EnemyPlan(cell.x,cell.y,false,Vector2.zero,Battle){Role=role};
                var enemy=new GameObject("Guardia · "+role).AddComponent<ShadowActor>();
                enemy.transform.position=LevelDesign.Center(cell);
                enemy.Configure(this,plan);
                Enemies.Add(enemy);
                Effects.Pulse(enemy.transform.position,1.2f,Design.Accent);
            }
            round++;
            waveAt=Time.time+(prize==null?8.5f:1.2f);
        }

        void CompleteTrial()
        {
            OpenGate(Battle);
            if (prize!=null)
            {
                released.Add(Battle);
                if (Battle=="observatory") OpenGate("shortcut");
                prize.Reveal();
                Toast("Cristal revelado. Acércate a la luz azul.",3);
            }
            else
            {
                OpenGate("out"+trial);
                CampaignState.CompletedTrials++;
                CampaignState.SaveLevel(levelIndex);
                int before=Player.Health;
                Player.Heal(1);
                Toast("Tramo superado. Sube por el norte.  ·  Progreso anclado"+
                    (Player.Health>before?"  ·  +1 vida":""),2.2f);
            }
            Battle=null; TrialHint=null; prize=null;
            Sound("desbloqueo"); dangerUntil=0; Audio.SetMusic(Exploration);
        }

        public void AwakenChest(DungeonFeature chest)
        {
            var room=Design.Rooms.Find(r=>r.Bounds.Contains(chest.Plan.Cell)).Bounds;
            foreach(int side in new[]{-1,1})
            {
                int x=side<0?room.xMin+3:room.xMax-4;
                int y=room.yMin+3;
                var plan=new EnemyPlan(x,y,false,Vector2.zero,chest.Plan.Id)
                {
                    Role=side<0?EnemyRole.Watcher:EnemyRole.Stalker
                };
                var guard=new GameObject("Guardián del cofre").AddComponent<ShadowActor>();
                guard.transform.position=LevelDesign.Center(plan.Cell);
                guard.Configure(this,plan);
                Enemies.Add(guard);
                Effects.Pulse(guard.Body.position,1.5f,Color.red);
            }
            AlertCombat();
            Sound("aviso_custodio");
            Toast("Cofre maldito · Vence a ambos guardianes.\\nVuelve a abrirlo con E para conseguir un escudo.",3);
        }

        void RewardDefeat(ShadowActor enemy)
        {
            if(Training && enemy.Encounter=="spar") PracticeReward();
            if (enemy.Encounter==Battle && !EncounterAlive(Battle)) waveAt=Mathf.Max(waveAt,Time.time+1.1f);
            if ((enemy.Encounter=="archivo" || enemy.Encounter=="escriba" || enemy.Encounter=="jardin") && !EncounterAlive(enemy.Encounter))
                Toast("Maldición rota. Regresa al cofre y pulsa E.",3);
            if (Player.Health>=Player.MaxHealth) return;
            killsSinceDrop++;
            if (Player.Health>2 && killsSinceDrop<2) return;
            DropPotion(enemy.Body.position,2);
        }

        public void DropPotion(Vector2 point,int amount)
        {
            if (Player.Health==Player.MaxHealth) return;
            foreach (var f in Features)
                if (f.Plan.Kind==FeatureKind.Heal && !f.Collected && Vector2.Distance(f.transform.position,point)<5) return;
            killsSinceDrop=0;
            if(!Training && !CampaignState.GrantPotion()) return;
            var cell=Vector2Int.FloorToInt(point);
            var drop=new GameObject("Poción de vida").AddComponent<DungeonFeature>();
            drop.transform.position=LevelDesign.Center(cell);
            drop.Initialize(this,new FeaturePlan(FeatureKind.Heal,cell.x,cell.y,value:amount));
            Features.Add(drop);
            Effects.Pulse(point,.85f,Color.cyan);
        }
    }
}
