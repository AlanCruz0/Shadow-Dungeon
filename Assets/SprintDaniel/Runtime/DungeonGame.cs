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

    public sealed class DungeonGame : MonoBehaviour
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
        AudioSource audioSource, ambience;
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
            Design=LevelDesign.Create(levelIndex<0?2:levelIndex);
            audioSource=gameObject.AddComponent<AudioSource>(); audioSource.playOnAwake=false; audioSource.volume=.65f;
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
                gameCamera.transform.position=new Vector3(37,53,-10);
                gameCamera.orthographicSize=10;
                var statue=SpriteObject("El Custodio",assets.Sprite("Char_Skeletone"),new Vector2(43,53),10);
                statue.transform.localScale=Vector3.one*4;
                PointLight(statue.transform,Vector2.up,7,1.2f,new Color(.7f,.4f,1));
                UI.BuildMenu();
            }
            else
            {
                if(levelIndex==2&&CampaignState.CrystalMask==0) { CampaignState.Collect(0); CampaignState.Collect(1); }
                CampaignState.SaveLevel(levelIndex);
                BuildActorsAndFeatures();
                Status=CampaignStatus.Playing; UI.BuildHUD();
                SnapCamera();
                Toast(Design.Opening,7);
            }
            CreateAmbience();
        }
        void BuildWorld()
        {
            UnityEngine.Random.InitState(140+Design.Index);
            var grid=new GameObject("Arquitectura",typeof(Grid)).GetComponent<Grid>();
            Tilemap floor=TileLayer("Pavimento",grid.transform,0);
            Tilemap walls=TileLayer("Muros",grid.transform,4);
            Tilemap collision=TileLayer("Colisiones",grid.transform,0);
            collision.GetComponent<TilemapRenderer>().enabled=false;
            collision.gameObject.AddComponent<TilemapCollider2D>();
            var colliderTile=ScriptableObject.CreateInstance<Tile>(); colliderTile.colliderType=Tile.ColliderType.Grid;
            TileBase floorAsset=Design.Index==0?assets.floorDirt:Design.Index==1?assets.floorMetal:assets.floorRed;
            floor.color=Design.Tint; walls.color=Color.Lerp(Color.white,Design.Tint,.2f);
            int minX=Design.Width,minY=Design.Height,maxX=0,maxY=0;
            for(int x=0;x<Design.Width;x++) for(int y=0;y<Design.Height;y++)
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
            if(levelIndex==2&&CampaignState.BossCheckpoint) spawn=LevelDesign.Center(new Vector2Int(37,39));
            Player=new GameObject("Meraz").AddComponent<PlayerActor>(); Player.transform.position=spawn;
            Player.Initialize(this,assets.Sprite("Hero"),6); Player.Automated=Automated;
            foreach(var plan in Design.Features)
            {
                var feature=new GameObject(plan.Kind+" · "+plan.Id).AddComponent<DungeonFeature>();
                feature.transform.position=LevelDesign.Center(plan.Cell); feature.Initialize(this,plan); Features.Add(feature);
            }
            foreach(var plan in Design.Enemies)
            {
                var enemy=new GameObject(plan.Fast?"Acechador":"Sombra").AddComponent<ShadowActor>();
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
            if(CanPlay)
            {
                CampaignState.Seconds+=Time.deltaTime;
                CheckWeightPuzzle();
                foreach(var light in torches) if(light!=null) light.intensity=.68f+Mathf.Sin(Time.time*3+light.transform.position.x)*.055f;
            }
        }
        void LateUpdate()
        {
            if(!Initialized||Player==null) return;
            Vector3 target=CameraTarget();
            gameCamera.transform.position=Vector3.Lerp(gameCamera.transform.position,target,1-Mathf.Exp(-6*Time.unscaledDeltaTime));
            gameCamera.orthographicSize=Mathf.Lerp(gameCamera.orthographicSize,Boss!=null&&Boss.Active?10.3f:7.3f,Time.unscaledDeltaTime*3);
            if(Time.unscaledTime<shakeUntil) gameCamera.transform.position+=(Vector3)(UnityEngine.Random.insideUnitCircle*shakeStrength);
        }
        Vector3 CameraTarget()
        {
            if(Boss!=null&&Boss.Active) return new Vector3(43,53,-10);
            Vector2 target=(Vector2)Player.transform.position+Vector2.up*.6f;
            float halfY=gameCamera.orthographicSize,halfX=halfY*gameCamera.aspect;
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
        public bool LineClear(Vector2 from,Vector2 to)
        {
            float length=Vector2.Distance(from,to);
            for(float t=.3f;t<length;t+=.35f) if(!Walkable(Vector2Int.FloorToInt(Vector2.Lerp(from,to,t/length)))) return false;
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
            if(levelIndex!=1||WeightSolved) return;
            int count=0; foreach(var f in Features) if(f.Plan.Kind==FeatureKind.Plate&&PlateOccupied(f)) count++;
            if(count>=2)
            {
                WeightSolved=true;
                foreach(var f in Features) if(f.Plan.Kind==FeatureKind.Door&&f.Plan.Id=="weights") f.OpenDoor();
                Toast("CONTRAPESOS RESUELTOS · el relicario se abre.",4);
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
                Sound("puerta_cerrada"); Toast("La memoria se apaga. Relee la inscripción.",3); return false;
            }
            rune.SetRune(true); RuneProgress++; Sound("llave");
            if(RuneProgress==3)
            {
                RuneSolved=true;
                foreach(var f in Features) if(f.Plan.Kind==FeatureKind.Door&&f.Plan.Id=="runes") f.OpenDoor();
                Toast("MEMORIA RESTAURADA · el último cristal te espera.",4);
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
        public void ActorDefeated(CombatActor actor)
        {
            CampaignState.DefeatedEnemies++;
            var shadow=actor as ShadowActor;
            if(shadow!=null&&!string.IsNullOrEmpty(shadow.Encounter)&&!EncounterAlive(shadow.Encounter)) Toast("Los guardianes han caído. El cristal despierta.",4);
        }
        public void StartBossFight()
        {
            foreach(var f in Features) if(f.Plan.Kind==FeatureKind.Door&&f.Plan.Id=="crystals") f.CloseDoor();
            Toast("EL CUSTODIO · guardián del último juramento",4);
            UI.ShowBoss();
        }
        public bool FinishCampaign()
        {
            if(!CampaignState.AllCrystals||Boss==null||!Boss.Dead) return false;
            Status=CampaignStatus.Victory; Time.timeScale=0; UI.ShowVictory(); return true;
        }
        public void Defeat() { Status=CampaignStatus.Defeated; Time.timeScale=0; Sound("derrota"); UI.ShowDefeat(); }
        public void Pause() { if(!CanPlay) return; Status=CampaignStatus.Paused; Time.timeScale=0; UI.ShowPause(); }
        public void PauseForDialog() { if(CanPlay) { Status=CampaignStatus.Paused; Time.timeScale=0; } }
        public void Resume() { if(Status!=CampaignStatus.Paused) return; UI.HideModal(); Status=CampaignStatus.Playing; Time.timeScale=1; }
        public void Retry()
        {
            CampaignState.PrepareRetry(levelIndex); Time.timeScale=1;
            SceneManager.LoadScene(CampaignState.Scenes[levelIndex]);
        }
        public void NewRun() { CampaignState.NewRun(); LoadLevel(0); }
        public void ContinueRun() { CampaignState.ContinueRun(); LoadLevel(CampaignState.SavedLevel); }
        public void LoadLevel(int level)
        {
            Time.timeScale=1; SceneManager.LoadScene(CampaignState.Scenes[Mathf.Clamp(level,0,2)]);
        }
        public void ReturnMenu() { Time.timeScale=1; SceneManager.LoadScene("SD_Menu"); }
        public void Travel()
        {
            if(!CanPlay||levelIndex>=2) return;
            if(levelIndex==1&&(CampaignState.CrystalMask&3)!=3) return;
            Status=CampaignStatus.Transition;
            StartCoroutine(Transition());
        }
        IEnumerator Transition()
        {
            Sound("puerta_abrir"); yield return UI.FadeOut(.55f);
            CampaignState.SaveLevel(levelIndex+1); LoadLevel(levelIndex+1);
        }
        public void Toast(string text,float seconds=3) { if(UI!=null) UI.Toast(text,seconds); }
        public void Sound(string name) { var clip=assets.Sound(name); if(clip!=null&&audioSource!=null) audioSource.PlayOneShot(clip); }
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
            var text=new GameObject(label,typeof(TextMesh)).GetComponent<TextMesh>(); text.transform.position=point;
            text.text=label; text.font=assets.font; text.fontSize=32; text.characterSize=.06f*size;
            text.anchor=TextAnchor.MiddleCenter; text.color=new Color(.92f,.86f,1);
            text.GetComponent<MeshRenderer>().sharedMaterial=assets.font.material;
            text.GetComponent<MeshRenderer>().sortingOrder=12;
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
        { var mark=Disk(point,radius,color); Destroy(mark,duration); }
        public void Projectile(Vector2 point,Vector2 direction,float speed)
        {
            var obj=Disk(point,.16f,new Color(1,.55f,.9f),15);
            var shot=obj.AddComponent<SealProjectile>(); shot.Game=this; shot.Direction=direction; shot.Speed=speed;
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
        void CreateAmbience()
        {
            const int sampleRate=22050; const int seconds=8;
            var samples=new float[sampleRate*seconds]; float root=levelIndex<0?55:levelIndex==0?65.406f:levelIndex==1?49:55;
            for(int i=0;i<samples.Length;i++)
            {
                float t=(float)i/sampleRate;
                float envelope=Mathf.Pow(Mathf.Sin(Mathf.PI*t/seconds),2);
                samples[i]=(Mathf.Sin(2*Mathf.PI*root*t)*.3f+Mathf.Sin(2*Mathf.PI*root*1.5f*t)*.15f+Mathf.Sin(2*Mathf.PI*root*2*t)*.08f)*envelope;
            }
            var clip=AudioClip.Create("Ambiente del sello",samples.Length,1,sampleRate,false); clip.SetData(samples,0);
            ambience=gameObject.AddComponent<AudioSource>(); ambience.clip=clip; ambience.loop=true; ambience.volume=.075f; ambience.Play();
        }
    }
}
