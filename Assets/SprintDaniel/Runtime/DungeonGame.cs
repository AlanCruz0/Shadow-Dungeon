using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace ShadowDungeon.SprintDaniel
{
    public enum CampaignStatus { Menu, Playing, Paused, Defeated, Transition, Victory }

    public sealed partial class DungeonGame : MonoBehaviour
    {
        public static DungeonGame Current { get; private set; }
        public CampaignAssets assets;
        public int levelIndex=-1;
        public LevelDesign Design { get; private set; }
        public PlayerActor Player { get; private set; }
        public CustodianActor Boss { get; private set; }
        public CampaignUI UI { get; private set; }
        public CampaignStatus Status { get; private set; }
        public bool CanPlay { get { return Status==CampaignStatus.Playing; } }
        public readonly List<DungeonFeature> Features=new List<DungeonFeature>();
        public readonly List<ShadowActor> Enemies=new List<ShadowActor>();
        public int RuneProgress { get; private set; }
        public bool WeightSolved { get; private set; }
        public bool RuneSolved { get; private set; }
        public bool Automated;
        public bool Initialized { get; private set; }
        Camera gameCamera;
        public Camera ViewCamera { get { return gameCamera; } }
        public CampaignAudio Audio { get; private set; }
        public CampaignEffects Effects { get; private set; }
        readonly HashSet<ShadowActor> attackingEnemies=new HashSet<ShadowActor>();
        public int ActiveEnemyAttacks { get { return attackingEnemies.Count; } }
        readonly HashSet<Vector2Int> obstacles=new HashSet<Vector2Int>();
        readonly List<Light2D> torches=new List<Light2D>();
        Rect worldBounds;
        float shakeUntil, shakeStrength;
        static Sprite circle;
        static readonly Vector2Int[] Directions={Vector2Int.right,Vector2Int.up,Vector2Int.left,Vector2Int.down};
        void Start() { InitializeWorld(); }
        public void InitializeWorld()
        {
            if(Initialized) return;
            Initialized=true; Current=this; Time.timeScale=1;
            if(assets==null) throw new InvalidOperationException("La escena no tiene recursos de campaña.");
            Design=training?LevelDesign.Practice():LevelDesign.Create(levelIndex<0?2:levelIndex);
            Audio=CampaignAudio.Ensure(assets);
            Effects=gameObject.AddComponent<CampaignEffects>(); Effects.Game=this;
            Audio.SetMusic(levelIndex<0?"menu":new[]{"entrada","cripta","santuario"}[levelIndex]);
            gameCamera=new GameObject("Cámara de campaña",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
            gameCamera.tag="MainCamera"; gameCamera.orthographic=true; gameCamera.orthographicSize=7.3f;
            gameCamera.backgroundColor=new Color(.035f,.035f,.065f);
            gameCamera.clearFlags=CameraClearFlags.SolidColor;
            gameCamera.transparencySortMode=TransparencySortMode.CustomAxis;
            gameCamera.transparencySortAxis=new Vector3(0,1,0);
            BuildWorld();
            UI=gameObject.AddComponent<CampaignUI>(); UI.Initialize(this);
            if(levelIndex<0)
            {
                Status=CampaignStatus.Menu;
                gameObject.AddComponent<TitleScene>().Initialize(this);
                UI.BuildMenu();
            }
            else
            {
                if(levelIndex==2&&CampaignState.CrystalMask==0) { CampaignState.Collect(0); CampaignState.Collect(1); }
                CampaignState.EnterLevel(levelIndex);
                if(!training) CampaignState.SaveLevel(levelIndex);
                BuildActorsAndFeatures();
                InitializeTrials();
                Status=CampaignStatus.Playing; UI.BuildHUD();
                SnapCamera();
                if(training) StartLesson();
                else if(CampaignState.CompletedTrials>0) Toast("Recuerdo restaurado. Sigue hacia el norte.",2);
                else if(levelIndex>0) Toast(Design.Opening,6);
            }
        }
        void BuildWorld()
        {
            bool preview=levelIndex<0;
            var view=preview?Design.Rooms.Find(r=>r.Name=="Observatorio del regreso").Bounds:new RectInt(0,0,Design.Width,Design.Height);
            UnityEngine.Random.InitState(140+Design.Index);
            var grid=new GameObject("Arquitectura",typeof(Grid)).GetComponent<Grid>();
            Tilemap floor=TileLayer("Pavimento",grid.transform,0);
            Tilemap walls=TileLayer("Muros",grid.transform,4);
            Tilemap collision=TileLayer("Colisiones",grid.transform,0);
            collision.GetComponent<TilemapRenderer>().enabled=false;
            if(!preview) collision.gameObject.AddComponent<TilemapCollider2D>();
            var colliderTile=ScriptableObject.CreateInstance<Tile>(); colliderTile.colliderType=Tile.ColliderType.Grid;
            TileBase floorAsset=Design.Index==0?assets.floorDirt:Design.Index==1?assets.floorMetal:assets.floorRed;
            floor.color=Design.Tint; walls.color=Color.Lerp(Color.white,Design.Tint,.2f);
            int minX=Design.Width,minY=Design.Height,maxX=0,maxY=0;
            int border=preview?1:0;
            for(int x=view.xMin-border;x<view.xMax+border;x++) for(int y=view.yMin-border;y<view.yMax+border;y++)
            {
                var cell=new Vector2Int(x,y); var tileCell=new Vector3Int(x,y,0);
                if(Design.IsFloor(cell))
                {
                    floor.SetTile(tileCell,floorAsset);
                    minX=Mathf.Min(minX,x); minY=Mathf.Min(minY,y); maxX=Mathf.Max(maxX,x); maxY=Mathf.Max(maxY,y);
                }
                else
                {
                    bool near=false;
                    for(int a=-1;a<=1;a++) for(int b=-1;b<=1;b++) if(Design.IsFloor(cell+new Vector2Int(a,b))) near=true;
                    if(near) { walls.SetTile(tileCell,assets.wall); collision.SetTile(tileCell,colliderTile); }
                }
            }
            worldBounds=Rect.MinMaxRect(minX-1,minY-1,maxX+2,maxY+2);
            var global=new GameObject("Luz ambiental",typeof(Light2D)).GetComponent<Light2D>();
            global.lightType=Light2D.LightType.Global; global.intensity=Design.Index==0?.53f:.43f;
            global.color=Color.Lerp(Color.white,Design.Tint,.35f);
            foreach(var room in Design.Rooms)
            {
                if(preview && !view.Contains(room.Bounds.min)) continue;
                int y=room.Bounds.yMax-1;
                Torch(new Vector2(room.Bounds.xMin+2.5f,y+.5f));
                Torch(new Vector2(room.Bounds.xMax-2.5f,y+.5f));
                if(room.Name.Contains("Vestíbulo")||room.Name.Contains("Relicario")||room.Name.Contains("Arena")||room.Name.Contains("Atrio"))
                {
                    var carpet=SpriteObject("Alfombra ceremonial",assets.Sprite("Env_Carpet_Large"),new Vector2(room.Bounds.center.x,room.Bounds.yMin+2),1);
                    carpet.GetComponent<SpriteRenderer>().color=new Color(.7f,.68f,.8f,.8f);
                }
                for(int i=0;i<3;i++)
                {
                    Vector2 p=new Vector2(room.Bounds.xMin+1.5f+i*2,room.Bounds.yMin+1.5f);
                    var details=SpriteObject("Vestigio",assets.Sprite(i%2==0?"Prop_Bone":"Prop_Dirt"),p,1);
                    details.GetComponent<SpriteRenderer>().color=new Color(.7f,.7f,.8f,.6f);
                }
            }
            foreach(var prop in Design.Props)
            {
                if(preview && !view.Contains(prop.Cell)) continue;
                var obj=SpriteObject("Vestigio · "+prop.Sprite,assets.Sprite(prop.Sprite),LevelDesign.Center(prop.Cell),10);
                if(prop.Sprite.StartsWith("Env_Grave"))
                {
                    var box=obj.AddComponent<BoxCollider2D>(); box.size=new Vector2(.65f,.5f);
                    obstacles.Add(prop.Cell);
                }
            }
        }
        Tilemap TileLayer(string title,Transform parent,int order)
        {
            var obj=new GameObject(title,typeof(Tilemap),typeof(TilemapRenderer)); obj.transform.SetParent(parent);
            var renderer=obj.GetComponent<TilemapRenderer>(); renderer.sortingOrder=order; renderer.sharedMaterial=assets.spriteMaterial;
            return obj.GetComponent<Tilemap>();
        }
        void Torch(Vector2 position)
        {
            var torch=SpriteObject("Antorcha",assets.Sprite("anim:Torch"),position,10);
            var animator=torch.AddComponent<Animator>(); animator.runtimeAnimatorController=assets.Animation("Torch"); animator.Play("Play");
            var light=PointLight(torch.transform,Vector2.up*.5f,4.8f,.7f,Design.Accent); torches.Add(light);
        }
        void BuildActorsAndFeatures()
        {
            Vector2 spawn=LevelDesign.Center(Design.Spawn);
            if(levelIndex==2&&CampaignState.BossCheckpoint) spawn=LevelDesign.Center(LevelDesign.Refuge);
            else if(CampaignState.CompletedTrials>0) spawn=RetryPoint();
            Player=new GameObject("Meraz").AddComponent<PlayerActor>(); Player.transform.position=spawn;
            Player.Initialize(this,MerazArt.Frame(false),6); Player.Automated=Automated;
            foreach(var plan in Design.Features)
            {
                var feature=new GameObject(plan.Kind+" · "+plan.Id).AddComponent<DungeonFeature>();
                feature.transform.position=LevelDesign.Center(plan.Cell); feature.Initialize(this,plan); Features.Add(feature);
            }
            foreach(var plan in Design.Enemies)
            {
                var enemy=new GameObject(plan.Role.ToString()).AddComponent<ShadowActor>();
                enemy.transform.position=LevelDesign.Center(plan.Cell); enemy.Configure(this,plan); Enemies.Add(enemy);
            }
            if(levelIndex==2)
            {
                Boss=new GameObject("El Custodio").AddComponent<CustodianActor>();
                Boss.transform.position=LevelDesign.Center(Design.BossSpawn); Boss.Configure(this);
            }
        }
        void Update()
        {
            if(!Initialized) return;
            var k=Keyboard.current;
            if(!Automated&&levelIndex>=0&&k!=null)
            {
                if(k.escapeKey.wasPressedThisFrame)
                {
                    if(UI.DialogOpen) UI.CloseDialog();
                    else if(Status==CampaignStatus.Playing) Pause();
                    else if(Status==CampaignStatus.Paused) Resume();
                }
                if(k.rKey.wasPressedThisFrame&&(Status==CampaignStatus.Defeated||Status==CampaignStatus.Paused)) Retry();
                if(k.mKey.wasPressedThisFrame&&Status==CampaignStatus.Paused) ReturnMenu();
                if(k.tabKey.wasPressedThisFrame&&(CanPlay||UI.MapOpen)) UI.ToggleMap();
            }
            if(CanPlay || Status==CampaignStatus.Menu)
                foreach(var lamp in torches) if(lamp!=null) lamp.intensity=.68f+Mathf.Sin(Time.time*3+lamp.transform.position.x)*.055f;
            if(CanPlay)
            {
                CampaignState.Seconds+=Time.deltaTime;
                CheckWeightPuzzle();
                UpdateTrials();
            }
        }
        void LateUpdate()
        {
            if(!Initialized||Player==null) return;
            Vector3 target=CameraTarget();
            gameCamera.transform.position=Vector3.Lerp(gameCamera.transform.position,target,1-Mathf.Exp(-6*Time.unscaledDeltaTime));
            gameCamera.orthographicSize=Mathf.Lerp(gameCamera.orthographicSize,Boss!=null&&Boss.Active?11.8f:7.3f,Time.unscaledDeltaTime*3);
            if(Time.unscaledTime<shakeUntil) gameCamera.transform.position+=(Vector3)(UnityEngine.Random.insideUnitCircle*shakeStrength);
        }
        Vector3 CameraTarget()
        {
            if(Boss!=null&&Boss.Active) return new Vector3(43,145.4f,-10);
            Vector2 target=(Vector2)Player.transform.position+Vector2.up*.6f;
            float halfY=gameCamera.orthographicSize,halfX=halfY*gameCamera.aspect;
            if(levelIndex==2 && target.y>159) return new Vector3(42.5f,Mathf.Min(target.y+1,170),-10);
            target.x=worldBounds.width>halfX*2?Mathf.Clamp(target.x,worldBounds.xMin+halfX,worldBounds.xMax-halfX):worldBounds.center.x;
            target.y=worldBounds.height>halfY*2?Mathf.Clamp(target.y,worldBounds.yMin+halfY,worldBounds.yMax-halfY):worldBounds.center.y;
            return new Vector3(target.x,target.y,-10);
        }
        void SnapCamera() { gameCamera.transform.position=CameraTarget(); }
        public bool Walkable(Vector2Int cell)
        {
            if(!Design.IsFloor(cell)||obstacles.Contains(cell)) return false;
            foreach(var feature in Features) if(feature!=null&&feature.BlocksCell(cell)) return false;
            return true;
        }
        public bool LineClear(Vector2 from,Vector2 to,bool ignoreDestination=false)
        {
            float length=Vector2.Distance(from,to);
            var destination=Vector2Int.FloorToInt(to);
            for(float t=.3f;t<length;t+=.35f)
            {
                var cell=Vector2Int.FloorToInt(Vector2.Lerp(from,to,t/length));
                if(ignoreDestination&&cell==destination) continue;
                if(!Walkable(cell)) return false;
            }
            return true;
        }
        public List<Vector2> FindPath(Vector2 from,Vector2 to)
        {
            var result=new List<Vector2>();
            Vector2Int start=Vector2Int.FloorToInt(from),end=Vector2Int.FloorToInt(to);
            if(start==end) { result.Add(to); return result; }
            var previous=new Dictionary<Vector2Int,Vector2Int>(); var queue=new Queue<Vector2Int>();
            previous[start]=start; queue.Enqueue(start);
            while(queue.Count>0)
            {
                var current=queue.Dequeue();
                if(current==end) break;
                foreach(var direction in Directions)
                {
                    var next=current+direction;
                    if(previous.ContainsKey(next)||!Walkable(next)) continue;
                    previous[next]=current; queue.Enqueue(next);
                }
            }
            if(!previous.ContainsKey(end)) return result;
            for(var c=end;c!=start;c=previous[c]) result.Add(LevelDesign.Center(c));
            result.Reverse(); return result;
        }
        public DungeonFeature NearestFeature(Vector2 point)
        {
            DungeonFeature nearest=null; float distance=1.55f;
            foreach(var f in Features)
            {
                if(f==null||!f.Interactive) continue;
                float d=Vector2.Distance(f.InteractionPosition,point);
                if(d<distance) { distance=d; nearest=f; }
            }
            return nearest;
        }
        public bool PlateOccupied(DungeonFeature plate)
        {
            foreach(var f in Features)
                if(f!=null&&f.Plan.Kind==FeatureKind.Block&&!f.Moving&&Vector2.Distance(f.transform.position,plate.transform.position)<.2f) return true;
            return false;
        }
        public void CheckWeightPuzzle()
        {
            if((levelIndex!=1&&!training)||WeightSolved) return;
            int count=0; foreach(var f in Features) if(f.Plan.Kind==FeatureKind.Plate&&PlateOccupied(f)) count++;
            if(count>=2)
            {
                WeightSolved=true;
                foreach(var f in Features) if(f.Plan.Kind==FeatureKind.Door&&f.Plan.Id=="weights") f.OpenDoor();
                Sound("acertijo"); Toast("CONTRAPESOS RESUELTOS · el relicario se abre.",4);
            }
        }
        public void ResetWeights()
        {
            foreach(var f in Features) if(f.Plan.Kind==FeatureKind.Block) f.ResetBlock();
            Toast("Los bloques regresan a su posición inicial.",2);
        }
        public bool ActivateRune(DungeonFeature rune)
        {
            if(RuneSolved) return true;
            if(rune.Plan.Value!=RuneProgress)
            {
                RuneProgress=0; foreach(var f in Features) if(f.Plan.Kind==FeatureKind.Rune) f.SetRune(false);
                Sound("runa_error"); Toast("La memoria se apaga. Relee la inscripción.",3); return false;
            }
            rune.SetRune(true); RuneProgress++; Sound("runa_"+RuneProgress);
            if(RuneProgress==3)
            {
                RuneSolved=true;
                foreach(var f in Features) if(f.Plan.Kind==FeatureKind.Door&&f.Plan.Id=="runes") f.OpenDoor();
                Sound("acertijo"); Toast("MEMORIA RESTAURADA · el último cristal te espera.",4);
            }
            else Toast("Una runa responde · "+RuneProgress+" / 3",2);
            return true;
        }
        public bool EncounterAlive(string group)
        {
            if(string.IsNullOrEmpty(group)) return false;
            foreach(var enemy in Enemies) if(enemy!=null&&!enemy.Dead&&enemy.Encounter==group) return true;
            return false;
        }
        public bool TryEnemyAttack(ShadowActor enemy)
        {
            if(attackingEnemies.Count>=(levelIndex==0?2:3)) return false;
            return attackingEnemies.Add(enemy);
        }
        public void EndEnemyAttack(ShadowActor enemy) { attackingEnemies.Remove(enemy); }
        public bool DoorOpen(string id)
        { foreach(var f in Features) if(f.Plan.Kind==FeatureKind.Door&&f.Plan.Id==id) return f.Open; return false; }
        public void CheckMechanisms(string group)
        {
            int total=0,active=0;
            foreach(var f in Features) if(f.Plan.Id==group&&(f.Plan.Kind==FeatureKind.Brazier||f.Plan.Kind==FeatureKind.Valve)) { total++; if(f.Activated) active++; }
            if(total==0) return;
            Toast((group=="aqueduct"?"VÁLVULAS":group=="astral"?"SELLOS ASTRALES":"FAROS")+" · "+active+" / "+total,3);
            if(active<total) return;
            foreach(var f in Features) if(f.Plan.Kind==FeatureKind.Door&&f.Plan.Id==group) f.OpenDoor();
            Sound("acertijo");
        }
        public void ActorDefeated(CombatActor actor)
        {
            CampaignState.DefeatedEnemies++;
            var shadow=actor as ShadowActor;
            if(shadow==null) return;
            EndEnemyAttack(shadow);
            Enemies.Remove(shadow);
            RewardDefeat(shadow);
        }
        public void StartBossFight()
        {
            Audio.SetMusic("boss",.9f);
            foreach(var f in Features) if(f.Plan.Kind==FeatureKind.Door&&f.Plan.Id=="crystals") f.CloseDoor();
            Toast("EL CUSTODIO · guardián del último juramento",1.25f);
            UI.ShowBoss();
        }
        public bool FinishCampaign()
        {
            if(!CampaignState.AllCrystals||Boss==null||!Boss.Dead||!DoorOpen("dawn")||CampaignState.Seconds<900||Vector2.Distance(Player.Body.position,new Vector2(42.5f,169.5f))>1.6f) return false;
            Sound("victoria"); Audio.SetMusic("santuario",2f);
            Status=CampaignStatus.Victory; Time.timeScale=0; UI.ShowVictory(); return true;
        }
        public void Defeat() { Status=CampaignStatus.Defeated; Time.timeScale=0; Sound("derrota"); UI.ShowDefeat(); }
        public void Pause() { if(!CanPlay) return; Status=CampaignStatus.Paused; Time.timeScale=0; UI.ShowPause(); }
        public void PauseForDialog() { if(CanPlay) { Status=CampaignStatus.Paused; Time.timeScale=0; } }
        public void Resume() { if(Status!=CampaignStatus.Paused) return; UI.HideModal(); Player.ResetAttackInput(); Status=CampaignStatus.Playing; Time.timeScale=1; }
        public void Retry()
        {
            if(training) { Tutorial(); return; }
            CampaignState.PrepareRetry(levelIndex); Time.timeScale=1;
            SceneManager.LoadScene(CampaignState.Scenes[levelIndex]);
        }
        public void NewRun() { CampaignState.NewRun(); LoadLevel(0); }
        public void ContinueRun() { CampaignState.ContinueRun(); LoadLevel(CampaignState.SavedLevel); }
        public void LoadLevel(int level)
        {
            Time.timeScale=1; SceneManager.LoadScene(CampaignState.Scenes[Mathf.Clamp(level,0,2)]);
        }
        public void ReturnMenu() { training=false; Time.timeScale=1; SceneManager.LoadScene("SD_Menu"); }
        public void Travel()
        {
            if(!CanPlay||levelIndex>=2||CampaignState.CompletedTrials!=LevelDesign.TrialCount) return;
            if(levelIndex==1&&(CampaignState.CrystalMask&3)!=3) return;
            Status=CampaignStatus.Transition;
            StartCoroutine(Transition());
        }
        IEnumerator Transition()
        {
            Sound("portal"); yield return UI.FadeOut(.55f);
            CampaignState.SaveLevel(levelIndex+1); LoadLevel(levelIndex+1);
        }
        public void Toast(string text,float seconds=3) { if(UI!=null) UI.Toast(text,seconds); }
        public void Sound(string name) { if(Audio!=null) Audio.Play(name); }
        public void Shake(float amount) { shakeUntil=Time.unscaledTime+.22f; shakeStrength=amount; }
        public GameObject SpriteObject(string title,Sprite sprite,Vector2 position,int order)
        {
            var obj=new GameObject(title,typeof(SpriteRenderer)); obj.transform.position=position;
            var renderer=obj.GetComponent<SpriteRenderer>(); renderer.sprite=sprite; renderer.sortingOrder=order;
            renderer.sharedMaterial=assets.spriteMaterial; renderer.spriteSortPoint=SpriteSortPoint.Pivot;
            return obj;
        }
        public Light2D PointLight(Transform parent,Vector2 offset,float radius,float strength,Color color)
        {
            var light=new GameObject("Luz",typeof(Light2D)).GetComponent<Light2D>();
            light.transform.SetParent(parent,false); light.transform.localPosition=offset;
            light.lightType=Light2D.LightType.Point; light.pointLightInnerRadius=radius*.2f;
            light.pointLightOuterRadius=radius; light.intensity=strength; light.color=color; return light;
        }
        public void WorldLabel(string label,Vector2 point,float size)
        {
            Box("Recuadro · "+label,point,new Vector2(Mathf.Max(1.5f,label.Length*.52f*size+.3f),.85f*size+.12f),new Color(.025f,.025f,.05f,.99f),11);
            var text=new GameObject(label,typeof(TextMesh)).GetComponent<TextMesh>(); text.transform.position=point;
            text.text=label; text.font=assets.font; text.fontSize=32; text.characterSize=.24f*size;
            text.anchor=TextAnchor.MiddleCenter; text.color=new Color(.92f,.86f,1);
            text.GetComponent<MeshRenderer>().sharedMaterial=assets.font.material;
            text.GetComponent<MeshRenderer>().sortingOrder=12;
        }
        static Sprite square;
        public SpriteRenderer Box(string title,Vector2 point,Vector2 size,Color color,int order=3)
        {
            if(square==null)
            {
                var texture=new Texture2D(1,1); texture.SetPixel(0,0,Color.white); texture.Apply();
                square=Sprite.Create(texture,new Rect(0,0,1,1),new Vector2(.5f,.5f),1);
            }
            var renderer=SpriteObject(title,square,point,order).GetComponent<SpriteRenderer>();
            renderer.color=color; renderer.transform.localScale=new Vector3(size.x,size.y,1); return renderer;
        }
        static Sprite CircleSprite()
        {
            if(circle!=null) return circle;
            var texture=new Texture2D(32,32,TextureFormat.RGBA32,false); texture.filterMode=FilterMode.Point;
            for(int x=0;x<32;x++) for(int y=0;y<32;y++)
                texture.SetPixel(x,y,Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(16,16))<=15?Color.white:Color.clear);
            texture.Apply(); circle=Sprite.Create(texture,new Rect(0,0,32,32),new Vector2(.5f,.5f),32); return circle;
        }
        public GameObject Disk(Vector2 point,float radius,Color color,int order=3)
        {
            var obj=SpriteObject("Marca",CircleSprite(),point,order);
            obj.GetComponent<SpriteRenderer>().color=color; obj.transform.localScale=Vector3.one*radius*2; return obj;
        }
        public void Telegraph(Vector2 point,float radius,float duration,Color color)
        { Effects.Area(point,radius,duration,color); }
        public void Projectile(Vector2 point,Vector2 direction,float speed,int damage=1,Color? tint=null)
        {
            var obj=SpriteObject("Magia",AscentIcons.Star,point,15);
            obj.transform.localScale=Vector3.one*.72f;
            obj.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
            obj.GetComponent<SpriteRenderer>().color=tint??new Color(1,.55f,.9f);
            var shot=obj.AddComponent<SealProjectile>(); shot.Game=this; shot.Direction=direction; shot.Speed=speed; shot.Damage=damage;
        }
        public void Burst(Vector2 point,Color color,int count)
        {
            var obj=new GameObject("Partículas del sello",typeof(ParticleSystem)); obj.transform.position=point;
            var ps=obj.GetComponent<ParticleSystem>(); ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main; main.duration=.4f; main.loop=false; main.startLifetime=new ParticleSystem.MinMaxCurve(.18f,.5f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(.6f,2.2f); main.startSize=new ParticleSystem.MinMaxCurve(.04f,.12f);
            main.startColor=color; main.gravityModifier=0;
            var emission=ps.emission; emission.enabled=false;
            var shape=ps.shape; shape.enabled=false;
            var renderer=ps.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial=assets.particleMaterial; renderer.sortingOrder=16;
            ps.Emit(count); Destroy(obj,1.2f);
        }
    }
}
