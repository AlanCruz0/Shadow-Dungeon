using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace ShadowDungeon.SprintDaniel
{
    /// <summary>Explicit opt-in integration harness. Normal play never instantiates this component.</summary>
    public sealed class CampaignRuntimeChecks : MonoBehaviour
    {
        [Serializable] sealed class Report
        {
            public string status,utc;
            public List<string> checks=new List<string>();
            public List<string> errors=new List<string>();
        }
        readonly Report report=new Report();
        string output;
        bool capture;
        Keyboard testKeyboard;
        Mouse testMouse;
        readonly List<Mouse> physicalMice=new List<Mouse>();
        Vector2? aimTarget;
        DungeonGame Game { get { return DungeonGame.Current; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            var args=Environment.GetCommandLineArgs();
            if(!args.Contains("--campaign-self-test")) return;
            CampaignState.SuppressCheckpointWrites=true;
            var runner=new GameObject("Campaign integration checks").AddComponent<CampaignRuntimeChecks>();
            DontDestroyOnLoad(runner.gameObject);
            runner.capture=args.Contains("--campaign-capture");
            int index=Array.IndexOf(args,"--report-dir");
            runner.output=index>=0&&index+1<args.Length?args[index+1]:Path.Combine(Application.persistentDataPath,"CampaignChecks");
            Directory.CreateDirectory(runner.output);
            Application.logMessageReceived+=runner.OnLog;
            Application.runInBackground=true;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            runner.testKeyboard=InputSystem.AddDevice<Keyboard>("CampaignValidationKeyboard");
            runner.testKeyboard.MakeCurrent();
            foreach(var mouse in InputSystem.devices.OfType<Mouse>().ToArray())
                if(mouse.enabled) { runner.physicalMice.Add(mouse); InputSystem.DisableDevice(mouse); }
            runner.testMouse=InputSystem.AddDevice<Mouse>("CampaignValidationMouse");
            runner.testMouse.MakeCurrent();
            InputSystem.onAfterUpdate+=runner.TrackTestCursor;
            Screen.SetResolution(1280,720,FullScreenMode.Windowed);
        }
        void OnLog(string text,string stack,LogType type)
        {
            if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert) report.errors.Add(text+"\n"+stack);
        }
        IEnumerator Start()
        {
            var sequences=new Stack<IEnumerator>(); sequences.Push(Run());
            while(sequences.Count>0)
            {
                object next;
                try
                {
                    var sequence=sequences.Peek();
                    if(!sequence.MoveNext()) { sequences.Pop(); continue; }
                    next=sequence.Current;
                }
                catch(Exception e) { report.errors.Add(e.ToString()); Finish(false); yield break; }
                if(next is IEnumerator nested) sequences.Push(nested); else yield return next;
            }
            Finish(report.errors.Count==0);
        }
        void Finish(bool success)
        {
            report.status=success?"PASS":"FAIL"; report.utc=DateTime.UtcNow.ToString("O");
            File.WriteAllText(Path.Combine(output,"CampaignRuntimeChecks.json"),JsonUtility.ToJson(report,true));
            Application.logMessageReceived-=OnLog;
            InputSystem.onAfterUpdate-=TrackTestCursor;
            if(testKeyboard!=null) InputSystem.RemoveDevice(testKeyboard);
            if(testMouse!=null) InputSystem.RemoveDevice(testMouse);
            foreach(var mouse in physicalMice) if(mouse.added) InputSystem.EnableDevice(mouse);
            Debug.Log("SPRINT_DANIEL_SELF_TEST_"+report.status+": "+report.checks.Count+" comprobaciones; "+report.errors.Count+" errores.");
            Application.Quit(success?0:1);
        }
        void Check(bool condition,string message)
        {
            if(!condition) throw new InvalidOperationException(message);
            report.checks.Add(message); Debug.Log("CHECK PASS: "+message);
        }
        DungeonFeature Feature(FeatureKind kind,int value=-1,string id=null)
        {
            return Game.Features.First(f=>f.Plan.Kind==kind&&(value<0||f.Plan.Value==value)&&(id==null||f.Plan.Id==id));
        }
        void Configure()
        {
            Check(Game!=null&&Game.Initialized,"La escena "+SceneManager.GetActiveScene().name+" se inicializa");
            Game.Automated=true; Game.Player.Automated=true;
            Game.UI.Prompt("");
        }
        void FreezeEnemies()
        {
            foreach(var enemy in Game.Enemies) { enemy.enabled=false; enemy.Body.linearVelocity=Vector2.zero; }
        }
        void MovePlayer(Vector2 point)
        {
            Game.Player.Body.position=point; Game.Player.transform.position=point;
            Game.Player.Body.linearVelocity=Vector2.zero; Physics2D.SyncTransforms();
        }
        IEnumerator RenderFrame(string name)
        {
            var camera=Game.ViewCamera;
            var canvas=FindFirstObjectByType<Canvas>();
            var target=RenderTexture.GetTemporary(1280,720,24);
            var previous=RenderTexture.active;
            camera.targetTexture=target;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=camera;
            canvas.planeDistance=1;
            yield return new WaitForEndOfFrame();
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active=target;
            var pixels=new Texture2D(1280,720,TextureFormat.RGB24,false);
            pixels.ReadPixels(new Rect(0,0,1280,720),0,0);
            pixels.Apply();
            File.WriteAllBytes(Path.Combine(output,name+".png"),pixels.EncodeToPNG());
            Destroy(pixels);
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            camera.targetTexture=null;
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(target);
        }
        IEnumerator Capture(string name)
        {
            if(!capture) yield break;
            yield return new WaitForSecondsRealtime(.8f);
            yield return new WaitForEndOfFrame();
            yield return RenderFrame(name);
            yield return new WaitForSecondsRealtime(.25f);
        }
        IEnumerator CaptureFrame(string name)
        {
            if(!capture) yield break;
            yield return new WaitForEndOfFrame();
            yield return RenderFrame(name);
            yield return new WaitForSecondsRealtime(.25f);
        }
        IEnumerator PushBlock(DungeonFeature block,Vector2Int direction)
        {
            MovePlayer((Vector2)block.transform.position-direction);
            block.Interact(Game.Player);
            yield return new WaitForSeconds(.25f);
        }
        IEnumerator Press(Key key,float hold=.1f)
        {
            InputSystem.QueueStateEvent(testKeyboard,new KeyboardState(key));
            yield return new WaitForSecondsRealtime(hold);
            InputSystem.QueueStateEvent(testKeyboard,new KeyboardState());
            yield return new WaitForSecondsRealtime(.1f);
        }
        IEnumerator RapidPress(Key key)
        {
            InputSystem.QueueStateEvent(testKeyboard,new KeyboardState(key));
            yield return new WaitForSecondsRealtime(.025f);
            InputSystem.QueueStateEvent(testKeyboard,new KeyboardState());
            yield return new WaitForSecondsRealtime(.025f);
        }
        IEnumerator AimAt(Vector2 world)
        {
            aimTarget=world;
            yield return new WaitForSecondsRealtime(.35f);
            Vector2 screen=Game.ViewCamera.WorldToScreenPoint(world);
            InputSystem.QueueStateEvent(testMouse,new MouseState{position=screen});
            yield return null;
        }
        void TrackTestCursor()
        {
            // Fixture teleports move the camera. Keep the test pointer on the chosen
            // world target while still exercising the real screen-to-world input path.
            if(!aimTarget.HasValue||testMouse==null||Game==null||Game.ViewCamera==null) return;
            InputState.Change(testMouse.position,(Vector2)Game.ViewCamera.WorldToScreenPoint(aimTarget.Value));
        }
        IEnumerator Click(float hold=.05f,MouseButton button=MouseButton.Left)
        {
            Vector2 screen=testMouse.position.ReadValue();
            InputSystem.QueueStateEvent(testMouse,new MouseState{position=screen}.WithButton(button));
            yield return new WaitForSecondsRealtime(hold);
            InputSystem.QueueStateEvent(testMouse,new MouseState{position=screen});
            yield return new WaitForSecondsRealtime(.04f);
        }
        IEnumerator CheckCursorCombat()
        {
            FreezeEnemies(); MovePlayer(LevelDesign.Center(Game.Design.Spawn));
            Game.Player.Automated=false;
            yield return AimAt(Game.Player.Body.position+Vector2.up*.3f+Vector2.right*4);
            Check(Game.Player.Facing.x>.98f&&!Game.Player.Visual.flipX,"El cursor orienta al personaje a la derecha estando quieto");
            yield return AimAt(Game.Player.Body.position+Vector2.up*.3f+Vector2.left*4);
            Check(Game.Player.Facing.x<-.98f&&Game.Player.Visual.flipX,"El cursor gira al personaje a la izquierda sin caminar");
            yield return AimAt(Game.Player.Body.position+Vector2.up*4);
            Check(Game.Player.Facing.y>.98f,"El cursor permite apuntar verticalmente hacia arriba");
            yield return AimAt(Game.Player.Body.position+new Vector2(3.5f,-3.2f));
            Check(Game.Player.Facing.x>.6f&&Game.Player.Facing.y<-.6f,"La mira admite direcciones diagonales libres");
            Vector2 previousAim=Game.Player.Facing;
            yield return AimAt(Game.Player.Body.position+Vector2.up*.3f);
            Check(Vector2.Dot(previousAim,Game.Player.Facing)>.99f,"El cursor sobre el personaje conserva una dirección válida y estable");
            yield return AimAt(Game.Player.Body.position+Vector2.up*.3f+Vector2.right*5);
            InputSystem.QueueStateEvent(testKeyboard,new KeyboardState(Key.A));
            yield return new WaitForSecondsRealtime(.08f);
            InputSystem.QueueStateEvent(testMouse,new MouseState{position=testMouse.position.ReadValue()}.WithButton(MouseButton.Left));
            yield return new WaitForSecondsRealtime(.04f);
            Check(Game.Player.Body.linearVelocity.x<-3&&Game.Player.LastAttackDirection.x>.9f,"Se puede caminar a la izquierda y golpear a la derecha con clic");
            InputSystem.QueueStateEvent(testKeyboard,new KeyboardState());
            InputSystem.QueueStateEvent(testMouse,new MouseState{position=testMouse.position.ReadValue()});
            yield return new WaitForSecondsRealtime(.08f);
            InputSystem.QueueStateEvent(testKeyboard,new KeyboardState(Key.A,Key.LeftShift));
            yield return new WaitForSecondsRealtime(.055f);
            Check(Game.Player.Body.linearVelocity.x<-7.5f&&Game.Player.Facing.x>.9f,"La esquiva sigue el movimiento y no la dirección del cursor");
            InputSystem.QueueStateEvent(testKeyboard,new KeyboardState());
            yield return new WaitForSecondsRealtime(.25f);
            var target=new GameObject("Objetivo de puntería con cursor").AddComponent<ShadowActor>();
            target.transform.position=new Vector2(30.5f,12.5f);
            target.Initialize(Game,Game.assets.Sprite("Char_Trader"),30);
            target.enabled=false; target.Body.constraints=RigidbodyConstraints2D.FreezeAll;
            MovePlayer((Vector2)target.transform.position+Vector2.right*1.2f);
            yield return AimAt((Vector2)target.transform.position+Vector2.up*.2f);
            Vector2 stationary=Game.Player.Body.position;
            int count=Game.Player.AttackCount,health=target.Health;
            yield return Click();
            Check(Game.Player.AttackCount==count+1&&target.Health==health-2,"Clic izquierdo golpea y causa daño hacia el cursor");
            Check(Vector2.Distance(stationary,Game.Player.Body.position)<.02f,"Apuntar y golpear no desplaza al personaje");
            count=Game.Player.AttackCount; health=target.Health;
            yield return RapidPress(Key.Space); yield return Click(.025f); yield return Click(.025f);
            Check(Game.Player.AttackCount==count+3,"Espacio y dos clics rápidos generan tres golpes: "+(Game.Player.AttackCount-count));
            Check(target.Health==health-6,"Cada golpe de la secuencia mixta causa daño: "+(health-target.Health));
            Check(Game.Player.Swinging&&Game.Player.SwordVisible,"El último clic reinicia el arco animado de la espada");
            yield return CaptureFrame("02d-espada-cursor");
            count=Game.Player.AttackCount;
            InputSystem.QueueStateEvent(testKeyboard,new KeyboardState(Key.Space));
            InputSystem.QueueStateEvent(testMouse,new MouseState{position=testMouse.position.ReadValue()}.WithButton(MouseButton.Left));
            yield return new WaitForSecondsRealtime(.04f);
            InputSystem.QueueStateEvent(testKeyboard,new KeyboardState());
            InputSystem.QueueStateEvent(testMouse,new MouseState{position=testMouse.position.ReadValue()});
            yield return new WaitForSecondsRealtime(.05f);
            Check(Game.Player.AttackCount==count+1,"Clic y Espacio simultáneos producen un solo golpe");
            count=Game.Player.AttackCount; yield return Click(.3f);
            Check(Game.Player.AttackCount==count+1,"Mantener el clic no crea ataques automáticos");
            count=Game.Player.AttackCount; yield return Click(.05f,MouseButton.Right);
            Check(Game.Player.AttackCount==count && Game.Player.Bow.Shots==1,"El botón derecho dispara el arco sin activar la espada");
            yield return new WaitForSeconds(.3f);
            health=target.Health;
            yield return AimAt(Game.Player.Body.position+Vector2.right*5);
            yield return Press(Key.Space);
            Check(target.Health==health&&Game.Player.LastAttackDirection.x>.9f,"Espacio respeta el cursor y no daña un enemigo situado detrás");
            count=Game.Player.AttackCount;
            Game.UI.ToggleMap(); yield return Click();
            Check(Game.UI.MapOpen&&Game.Player.AttackCount==count,"El clic sobre el mapa pausado no ataca");
            Game.UI.CloseDialog(); yield return new WaitForSecondsRealtime(.08f);
            aimTarget=null;
            Game.Pause(); yield return null;
            var resume=FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None).First(b=>b.name=="CONTINUAR");
            InputSystem.QueueStateEvent(testMouse,new MouseState{position=(Vector2)resume.transform.position});
            yield return null; yield return Click(.08f);
            Check(Game.CanPlay&&Game.Player.AttackCount==count,"Clic en Continuar reanuda sin provocar un golpe accidental");
            yield return AimAt((Vector2)target.transform.position+Vector2.up*.2f);
            yield return Click();
            Check(Game.Player.AttackCount==count+1,"La espada vuelve a responder tras cerrar la pausa");
            Game.Player.Automated=true; Destroy(target.gameObject);
            aimTarget=null;
            MovePlayer(LevelDesign.Center(Game.Design.Spawn));
        }
        IEnumerator CheckDiagonal(Key first,Key second,string description)
        {
            MovePlayer(LevelDesign.Center(Game.Design.Spawn));
            InputSystem.QueueStateEvent(testKeyboard,new KeyboardState(first));
            yield return new WaitForSecondsRealtime(.08f);
            InputSystem.QueueStateEvent(testKeyboard,new KeyboardState(first,second));
            yield return new WaitForSecondsRealtime(.16f);
            Vector2 velocity=Game.Player.Body.linearVelocity;
            Check(velocity.x>.5f&&velocity.y>.5f,description);
            Check(Mathf.Abs(velocity.magnitude-3.8f)<.05f,"La diagonal mantiene la velocidad normal: "+description);
            InputSystem.QueueStateEvent(testKeyboard,new KeyboardState());
            yield return new WaitForSecondsRealtime(.08f);
        }
        IEnumerator ClearCrystal(int value)
        {
            var crystal=Feature(FeatureKind.Crystal,value);
            string id=crystal.Plan.Id;
            Check(!crystal.Visual.enabled && !crystal.Collect(Game.Player),"Cristal oculto antes del combate "+value);
            MovePlayer((Vector2)crystal.transform.position+Vector2.left*2);
            yield return null;
            yield return null;
            var doors=Game.Features.Where(f=>f.Plan.Kind==FeatureKind.Door&&f.Plan.Id==id).ToArray();
            Check(doors.All(d=>d.Visual.enabled && (Vector2)d.Visual.bounds.size==(d.Plan.Value==0?new Vector2(3,1):new Vector2(1,d.Plan.Value+1))),"Puertas completas en "+id);
            Check(doors.Length>=2 && doors.All(f=>!f.Open && !Game.Walkable(f.Plan.Cell)),"Sala sellada "+id);
            Check(Game.Audio.CurrentMusic=="grieg","Música de prueba "+id);
            yield return Capture("prueba-"+id);
            for(int wave=0;wave<value+2;wave++)
            {
                var guards=Game.Enemies.Where(e=>e!=null&&e.Encounter==id).ToArray();
                Check(guards.Length>0 && !crystal.Visual.enabled,"Guardianes de "+id+" en oleada "+(wave+1));
                foreach(var guard in guards) guard.TakeHit(100,Game.Player.Body.position);
                yield return new WaitForSeconds(1.45f);
            }
            yield return new WaitForSeconds(.8f);
            Check(crystal.Visual.enabled && doors.All(f=>f.Open),"Cristal visible y salidas abiertas "+id);
            Check(Game.Audio.CurrentMusic==(value==2?"santuario":"cripta"),"Vuelve la música de exploración");
            Check(crystal.Collect(Game.Player),"Cristal obtenido "+value);
        }
        IEnumerator Ascend()
        {
            var start=CampaignState.Seconds;
            var exit=Feature(FeatureKind.Exit);
            Check(Game.FindPath(Game.Player.Body.position,exit.transform.position).Count==0,"El ascenso protege la salida");
            for(int i=0;i<5;i++)
            {
                var room=Game.Design.Trials[i].Bounds;
                Vector2 center=room.center;
                Check(Game.FindPath(Game.Player.Body.position,center).Count>0,"Camino a la prueba "+i);
                MovePlayer(center);
                yield return null; yield return null;
                Check(Game.InTrial && !Game.DoorOpen("in"+i) && !Game.DoorOpen("out"+i),"Prueba cerrada "+i);
                if(i==0) yield return Capture("ascenso-"+Game.levelIndex);
                if(i==1 || i==3)
                {
                    var target=Game.GlyphPoint;
                    MovePlayer(target+Vector2.down*2);
                    Game.Player.Bow.Fire(Vector2.up);
                    yield return new WaitForSeconds(.4f);
                    Check(!Game.HasGlyph,"El arco rompe la runa de hielo");
                }
                float timeout=Time.time+120;
                Time.captureDeltaTime=.1f;
                while(Game.InTrial && Time.time<timeout)
                {
                    Game.Player.Heal(6);
                    var spark=GameObject.Find("Luz del ascenso");
                    if(spark!=null) MovePlayer(spark.transform.position);
                    foreach(var e in Game.Enemies.ToArray())
                        if(e!=null && e.Encounter==Game.Battle) e.TakeHit(100,Game.Player.Body.position);
                    yield return null;
                }
                Time.captureDeltaTime=0;
                Check(CampaignState.CompletedTrials==i+1 && Game.DoorOpen("out"+i),"Prueba superada "+i+" "+Game.TrialHint+" "+CampaignState.Seconds);
            }
            Check(CampaignState.Seconds>=CampaignState.AscentSeconds[Game.levelIndex],"Tiempo acumulado "+CampaignState.Seconds+" s. Tramos "+(CampaignState.Seconds-start)+" s");
            var destination=Game.levelIndex==2?Feature(FeatureKind.Checkpoint):exit;
            Check(Game.FindPath(Game.Player.Body.position,destination.transform.position).Count>0,"Ruta libre al final del ascenso");
            MovePlayer(destination.transform.position);
            yield return null;
        }
        IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            Check(SceneManager.GetActiveScene().name=="SD_Menu","El ejecutable comienza en el menú de campaña");
            var audio=CampaignAudio.Instance;
            Check(audio!=null&&audio.CurrentMusic=="menu"&&audio.MusicPlaying,"El menú reproduce su banda sonora");
            Check(DungeonGame.Current.assets.music.Length==6,"Hay seis temas originales, incluida la segunda fase del jefe");
            float musicVolume=audio.MusicVolume,sfxVolume=audio.SfxVolume;
            audio.SetVolumes(.18f,.42f);
            Check(Mathf.Abs(audio.MusicVolume-.18f)<.001f&&Mathf.Abs(audio.SfxVolume-.42f)<.001f,"Música y efectos tienen controles de volumen independientes");
            audio.SetVolumes(musicVolume,sfxVolume);
            Check(Enumerable.Range(0,20).Count(i=>CampaignState.GrantPotion())==17,"17 pociones por cada 20 oportunidades");
            yield return Capture("00-menu");
            int saved=CampaignState.SavedLevel;
            Game.Tutorial();
            yield return new WaitForSecondsRealtime(1.4f);
            Configure();
            Check(Game.Training && Game.Design.Rooms.Count==1 && Game.Player.Health==4,"Sala de práctica independiente");
            yield return Capture("tutorial");
            Feature(FeatureKind.Reset,-1,"spar").Interact(Game.Player);
            Check(Game.EncounterAlive("spar"),"Invocación de práctica");
            var rival=Game.Enemies[0];
            MovePlayer(rival.Body.position+Vector2.down*2);
            Game.Player.Bow.Fire(Vector2.up);
            yield return new WaitForSeconds(.3f);
            Check(rival.Health==rival.MaxHealth-4,"El arco lunar inflige cuatro puntos");
            rival.enabled=false;
            var contact=new GameObject("Contacto").AddComponent<ShadowActor>();
            contact.transform.position=new Vector2(15,13);
            contact.Configure(Game,new EnemyPlan(15,13,true,Vector2.zero));
            contact.Body.constraints=RigidbodyConstraints2D.FreezeAll;
            MovePlayer(contact.Body.position+Vector2.down*.85f);
            yield return new WaitForSeconds(1.15f);
            Check(Game.Player.Health==5,"Un segundo de cercanía causa daño "+Game.Player.Health);
            Destroy(contact.gameObject);
            Game.Enemies[0].TakeHit(100,Game.Player.Body.position);
            Check(Game.Released("spar"),"Cristal de práctica");
            Game.ReturnMenu();
            yield return new WaitForSecondsRealtime(1.5f);
            Check(!Game.Training && saved==CampaignState.SavedLevel,"Salida del tutorial");
            yield return Press(Key.Enter);
            yield return new WaitForSecondsRealtime(1);
            Configure(); yield return Capture("01-entrada");
            Check(Game.Design.Rooms.Count==15&&Game.Enemies.Count>=12,"La Entrada ampliada tiene quince salas y más encuentros");
            Check(Game.UI.PromptHasBackdrop,"Las instrucciones contextuales tienen un recuadro opaco");
            Check(SceneManager.GetActiveScene().name=="SD_Entrada","Enter activa Nueva aventura desde el menú");
            Check(Game.levelIndex==0&&Game.Player.Health==6,"La Entrada empieza con vida completa");
            Game.Automated=false; Game.Player.Automated=false;
            Check(ReferenceEquals(audio,Game.Audio)&&audio.CurrentMusic=="entrada","La música cambia a Entrada sin duplicar el director de audio");
            yield return CheckDiagonal(Key.W,Key.D,"W y después D");
            yield return CheckDiagonal(Key.D,Key.W,"D y después W");
            yield return CheckDiagonal(Key.UpArrow,Key.RightArrow,"Flechas arriba y derecha");
            InputSystem.QueueStateEvent(testKeyboard,new KeyboardState(Key.W,Key.S,Key.A,Key.D));
            yield return new WaitForSecondsRealtime(.12f);
            Check(Game.Player.Body.linearVelocity.sqrMagnitude<.001f,"Las direcciones opuestas se cancelan");
            InputSystem.QueueStateEvent(testKeyboard,new KeyboardState());
            yield return new WaitForSecondsRealtime(.08f);
            MovePlayer(LevelDesign.Center(Game.Design.Spawn));
            yield return Press(Key.Tab);
            Check(Game.UI.MapOpen,"Tab abre el mapa mediante Input System");
            yield return Press(Key.Escape);
            Check(!Game.UI.MapOpen&&Game.CanPlay,"Escape cierra el mapa mediante Input System");
            yield return Press(Key.Escape);
            Check(Game.Status==CampaignStatus.Paused,"Escape abre la pausa mediante Input System");
            yield return Press(Key.Escape);
            Check(Game.CanPlay,"Escape reanuda mediante Input System");
            Vector2 inputStart=Game.Player.Body.position;
            yield return Press(Key.W,.28f);
            Check(Game.Player.Body.position.y>inputStart.y+.3f,"W mueve al personaje mediante Input System");
            MovePlayer(new Vector2(26.5f,6.5f));
            yield return Press(Key.E);
            Check(Game.UI.DialogOpen,"E lee la inscripción cercana mediante Input System");
            yield return Capture("01b-lectura");
            yield return Press(Key.Escape);
            Check(Game.CanPlay&&!Game.UI.DialogOpen,"Escape cierra la lectura y devuelve el control");
            Game.Automated=true; Game.Player.Automated=true;
            Game.Pause(); Check(Time.timeScale==0&&Game.Status==CampaignStatus.Paused,"Pausa detiene el tiempo");
            Game.UI.ShowAudioSettings();
            yield return null;
            var sliders=FindObjectsByType<UnityEngine.UI.Slider>(FindObjectsSortMode.None);
            var musicSlider=sliders.First(s=>s.name=="MÚSICA");
            var effectsSlider=sliders.First(s=>s.name=="EFECTOS");
            musicSlider.value=.23f; effectsSlider.value=.51f;
            Check(Mathf.Abs(audio.MusicVolume-.23f)<.001f&&Mathf.Abs(audio.SfxVolume-.51f)<.001f,"Los deslizadores de sonido actualizan los volúmenes reales");
            yield return Capture("01c-sonido");
            musicSlider.value=musicVolume; effectsSlider.value=sfxVolume;
            Game.UI.CloseDialog(); Check(Time.timeScale==1&&Game.CanPlay,"Cerrar los ajustes restaura la simulación");
            Game.UI.ToggleMap(); Check(Game.UI.MapOpen&&Time.timeScale==0,"El mapa se abre con la partida detenida");
            Game.UI.CloseDialog(); Check(Game.CanPlay&&!Game.UI.MapOpen,"Cerrar el mapa devuelve el control");
            yield return CheckCursorCombat();
            int health=Game.Player.Health;
            Check(Game.Player.TakeHit(1,Game.Player.transform.position+Vector3.right),"El jugador recibe daño");
            Check(!Game.Player.TakeHit(1,Game.Player.transform.position+Vector3.right)&&Game.Player.Health==health-1,"La invulnerabilidad evita daño repetido");
            int potionSounds=audio.Count("pocion");
            Check(!Game.Features.Any(f=>f.Plan.Kind==FeatureKind.Heal),"Sin pociones iniciales");
            var drops=Game.Enemies.Skip(1).Where(e=>e.Role==EnemyRole.Shadow).Take(2).ToArray();
            foreach(var e in drops) e.TakeHit(100,Game.Player.Body.position);
            Check(Game.Features.Count(f=>f.Plan.Kind==FeatureKind.Heal)==1,"Las bajas conceden una poción al estar herido");
            Check(Feature(FeatureKind.Heal).Collect(Game.Player)&&audio.Count("pocion")==potionSounds+1,"Beber una poción restaura vida y reproduce su efecto propio");
            yield return new WaitForSeconds(1.1f); Game.Player.Heal(6);
            var enemy=Game.Enemies[0];
            enemy.enabled=false; enemy.Body.linearVelocity=Vector2.zero;
            enemy.Body.constraints=RigidbodyConstraints2D.FreezeAll;
            MovePlayer((Vector2)enemy.transform.position+Vector2.up*1.2f);
            Game.Player.Automated=false;
            yield return Press(Key.S,.08f);
            yield return AimAt((Vector2)enemy.transform.position+Vector2.up*.2f);
            int before=enemy.Health;
            yield return Press(Key.Space);
            Game.Player.Automated=true;
            Check(enemy.Health==before-2,"La espada alcanza a una Sombra en su zona de impacto");
            Game.Player.Attack();
            Check(enemy.Health==before-4,"Otro golpe se ejecuta sin esperar el ataque anterior");
            enemy.Body.constraints=RigidbodyConstraints2D.FreezeRotation;
            enemy.Body.linearVelocity=Vector2.zero; enemy.enabled=true;
            enemy.Body.position=new Vector2(30,10);
            MovePlayer(new Vector2(38,10));
            float distance=Vector2.Distance(Game.Player.transform.position,enemy.transform.position);
            yield return new WaitForSeconds(1.4f);
            Check(Vector2.Distance(Game.Player.transform.position,enemy.transform.position)<distance-.3f,"El mago persigue hasta entrar en alcance de hechizo");
            FreezeEnemies(); MovePlayer(new Vector2(32.5f,10.5f));
            yield return Capture("02-entrada-galeria");
            var dummy=new GameObject("Objetivo de comprobación").AddComponent<ShadowActor>();
            dummy.transform.position=new Vector2(30.5f,12.5f);
            dummy.Initialize(Game,Game.assets.Sprite("Char_Trader"),20);
            dummy.enabled=false; dummy.Body.constraints=RigidbodyConstraints2D.FreezeAll;
            MovePlayer((Vector2)dummy.transform.position+Vector2.up*1.2f);
            Game.Player.Automated=false;
            yield return Press(Key.S,.08f);
            yield return AimAt((Vector2)dummy.transform.position+Vector2.up*.2f);
            int strikes=Game.Player.AttackCount,swordSounds=audio.Count("espada");
            yield return RapidPress(Key.Space);
            yield return RapidPress(Key.Space);
            yield return RapidPress(Key.Space);
            Check(Game.Player.AttackCount==strikes+3,"Tres pulsaciones rápidas generan tres golpes");
            Check(dummy.Health==14,"Cada golpe rápido causa daño, sin invulnerabilidad artificial del enemigo");
            Check(audio.Count("espada")==swordSounds+3,"Cada pulsación rápida reproduce un nuevo sonido de espada");
            Check(Game.Player.SwordVisible&&Game.Player.Swinging,"La última pulsación reinicia la animación de espada");
            yield return CaptureFrame("02c-estela-espada");
            Game.Player.Automated=true; Destroy(dummy.gameObject);
            Check(Game.Effects.Slashes>=strikes+3,"Los golpes producen estelas de ataque visibles");
            var urn=Feature(FeatureKind.Urn);
            MovePlayer((Vector2)urn.transform.position+Vector2.down*1.2f);
            Game.Player.Automated=false; yield return Press(Key.W,.08f); yield return AimAt(urn.transform.position); yield return Press(Key.Space);
            Game.Player.Automated=true;
            Check(urn.Collected,"La espada rompe vasijas reales del escenario");
            var faros=Game.Features.Where(f=>f.Plan.Kind==FeatureKind.Brazier).ToArray();
            var faroDoor=Feature(FeatureKind.Door,-1,"lanterns");
            Check(!faroDoor.Open&&Game.FindPath(LevelDesign.Center(Game.Design.Spawn),Feature(FeatureKind.Key).transform.position).Count==0,"La bóveda de la llave queda protegida por los faros");
            faros[0].Interact(Game.Player); Check(!faroDoor.Open,"Un solo faro no abre la bóveda");
            faros[1].Interact(Game.Player);
            Check(faroDoor.Open&&Game.FindPath(LevelDesign.Center(Game.Design.Spawn),Feature(FeatureKind.Key).transform.position).Count>0,"Los dos faros abren una ruta física hasta la llave");
            MovePlayer(new Vector2(39.5f,49.5f)); yield return Capture("02b-taller-faros");
            var watcher=Game.Enemies.First(e=>e!=null&&e.Role==EnemyRole.Watcher);
            MovePlayer((Vector2)watcher.transform.position+Vector2.left*4.8f);
            watcher.enabled=true;
            yield return new WaitForSeconds(.2f);
            Check(audio.CurrentMusic=="grieg","El combate de pasillo inicia la música de batalla");
            Check(watcher.WindingUp,"El Vigía anuncia su disparo antes de atacar");
            MovePlayer(Game.Player.Body.position+Vector2.down*2.5f);
            yield return new WaitForSeconds(.95f);
            Check(watcher.ShotsFired>0,"El Vigía dispara un proyectil después del aviso");
            watcher.enabled=false; watcher.Body.linearVelocity=Vector2.zero;
            var attackers=new List<ShadowActor>();
            MovePlayer(new Vector2(36.5f,51.5f));
            foreach(var cell in new[]{new Vector2Int(41,51),new Vector2Int(40,54),new Vector2Int(42,54)})
            {
                var subject=new GameObject("Vigía de prueba de concurrencia").AddComponent<ShadowActor>();
                subject.transform.position=LevelDesign.Center(cell);
                subject.Configure(Game,new EnemyPlan(cell.x,cell.y,false,Vector2.zero){Role=EnemyRole.Watcher}); attackers.Add(subject);
            }
            int peak=0; bool bounded=true;
            for(float elapsed=0;elapsed<4.4f;elapsed+=.08f)
            {
                peak=Mathf.Max(peak,Game.ActiveEnemyAttacks); bounded&=Game.ActiveEnemyAttacks<=2;
                Game.Player.Heal(6); yield return new WaitForSeconds(.08f);
            }
            Check(bounded&&peak==2,"Tres Vigías próximos respetan el límite real de dos ataques simultáneos en Entrada");
            foreach(var subject in attackers) Destroy(subject.gameObject);
            yield return null;
            Check(Game.ActiveEnemyAttacks==0,"Al retirar enemigos se liberan sus turnos de ataque");
            Check(Game.Enemies.Any(e=>e!=null&&e.Role==EnemyRole.Sentinel),"Hay Centinelas con martillo y recuperación");
            var shrine=Feature(FeatureKind.Shrine);
            MovePlayer(LevelDesign.Center(Game.Design.Spawn));
            yield return new WaitForSeconds(1.2f);
            Game.Player.Heal(6);
            shrine.Interact(Game.Player);
            Check(!shrine.Activated,"La vida completa conserva el manantial");
            Game.Player.TakeHit(1,Game.Player.Body.position+Vector2.right);
            shrine.Interact(Game.Player);
            Check(shrine.Activated&&!shrine.Interactive&&Game.Player.Health==Game.Player.MaxHealth,"El manantial cura y consume su único uso");
            int relics=CampaignState.Relics;
            Check(Feature(FeatureKind.Relic).Collect(Game.Player)&&CampaignState.Relics==relics+1,"Explorar permite recuperar recuerdos opcionales");
            var cursed=Feature(FeatureKind.Chest,-1,"archivo");
            cursed.Interact(Game.Player);
            Check(!cursed.Open && Game.EncounterAlive("archivo"),"El cofre maldito despierta a sus guardianes");
            foreach(var guard in Game.Enemies.Where(e=>e.Encounter=="archivo").ToArray())
                guard.TakeHit(100,Game.Player.Body.position);
            cursed.Interact(Game.Player);
            Game.UI.CloseDialog();
            Check(Game.Player.Shielded && cursed.Open,"El cofre entrega un escudo");
            yield return new WaitForSeconds(1.1f);
            Game.Player.TakeHit(2,Game.Player.Body.position+Vector2.right);
            Check(!Game.Player.Shielded && Game.Player.Health==6,"El escudo absorbe un impacto");
            var keyDoor=Feature(FeatureKind.Door);
            keyDoor.Interact(Game.Player); Check(!keyDoor.Open,"La puerta no abre sin llave");
            Check(Feature(FeatureKind.Key).Collect(Game.Player),"La llave se recoge");
            keyDoor.Interact(Game.Player);
            Check(keyDoor.Open&&Game.Player.Keys==0,"La puerta consume la llave y retira el bloqueo");
            Check(audio.Count("desbloqueo")>0,"Abrir una puerta reproduce el desbloqueo de piedra");
            yield return Ascend();
            Game.Travel(); yield return new WaitForSecondsRealtime(1.4f);
            Configure();
            Check(Game.levelIndex==1,"La salida de Entrada conduce a Cripta");
            Check(Game.Design.Rooms.Count==16&&Game.Enemies.Count>=15,"La Cripta ampliada contiene dieciséis salas y encuentros variados");
            Check(ReferenceEquals(audio,Game.Audio)&&audio.CurrentMusic=="cripta","La Cripta reproduce su tema con continuidad entre escenas");
            Check(Game.Enemies.Any(e=>e.Fast)&&Game.Enemies.Any(e=>!e.Fast),"La Cripta contiene Sombras y Acechadores");
            FreezeEnemies(); MovePlayer(new Vector2(13.5f,25.5f));
            yield return Capture("03-cripta-contrapesos");
            var blocks=Game.Features.Where(f=>f.Plan.Kind==FeatureKind.Block).OrderBy(f=>f.Plan.Cell.x).ToArray();
            var plates=Game.Features.Where(f=>f.Plan.Kind==FeatureKind.Plate).OrderBy(f=>f.Plan.Cell.x).ToArray();
            yield return PushBlock(blocks[0],Vector2Int.left);
            for(int i=0;i<5;i++) yield return PushBlock(blocks[0],Vector2Int.up);
            Game.CheckWeightPuzzle();
            Check(Game.PlateOccupied(plates[0])&&!Game.WeightSolved,"Una sola placa ocupada mantiene el sello cerrado");
            Game.ResetWeights();
            Check(Vector2.Distance(blocks[0].transform.position,LevelDesign.Center(blocks[0].OriginalCell))<.01f,"La palanca recupera un bloque y evita bloqueos del acertijo");
            yield return PushBlock(blocks[0],Vector2Int.left);
            for(int i=0;i<5;i++) yield return PushBlock(blocks[0],Vector2Int.up);
            yield return PushBlock(blocks[1],Vector2Int.right);
            for(int i=0;i<5;i++) yield return PushBlock(blocks[1],Vector2Int.up);
            Game.CheckWeightPuzzle();
            Check(Game.WeightSolved&&Feature(FeatureKind.Door,-1,"weights").Open,"Dos contrapesos abren el relicario");
            yield return ClearCrystal(0);
            MovePlayer(new Vector2(37.5f,27.5f)); yield return Capture("04-cripta-relicario");
            Check(!Feature(FeatureKind.Crystal,1).Collect(Game.Player),"El segundo cristal permanece sellado con enemigos vivos");
            MovePlayer(new Vector2(55.5f,28.5f)); yield return Capture("05-cripta-claustro");
            yield return ClearCrystal(1);
            Check(audio.Count("muerte_sombra")>0&&audio.Count("muerte_acechador")>0,"Los dos tipos de enemigos tienen efectos de muerte");
            Check(CampaignState.CrystalCount==2,"Vencer a los guardianes permite recuperar el segundo cristal");
            var valves=Game.Features.Where(f=>f.Plan.Kind==FeatureKind.Valve).ToArray();
            var bridge=Feature(FeatureKind.Door,-1,"aqueduct");
            valves[0].Interact(Game.Player); Check(!bridge.Open,"Una sola válvula mantiene cerrado el acueducto");
            valves[1].Interact(Game.Player);
            Check(bridge.Open&&Game.FindPath(new Vector2(82.5f,34.5f),new Vector2(61.5f,75.5f)).Count>0,"Las dos válvulas permiten cruzar hasta el nuevo campanario");
            yield return null;
            Check(Game.UI.ObjectiveText.Contains("campanario"),"El objetivo del HUD cambia al reunir los cristales y abrir el acueducto");
            MovePlayer(new Vector2(82.5f,46.5f)); yield return Capture("05b-acueducto");
            var jet=Feature(FeatureKind.FlameJet);
            bool hot=false,cool=false;
            for(float elapsed=0;elapsed<5;elapsed+=.1f) { hot|=jet.HazardActive; cool|=!jet.HazardActive; yield return new WaitForSeconds(.1f); }
            Check(hot&&cool,"Las brasas alternan peligro y ventanas seguras");
            yield return Ascend();
            Game.Travel(); yield return new WaitForSecondsRealtime(1.4f);
            Configure(); FreezeEnemies();
            Check(Game.levelIndex==2,"La Cripta conduce al Santuario");
            Check(Game.Design.Rooms.Count==16&&Game.Enemies.Count>=12,"El Templo contiene dieciséis salas y nuevas rutas");
            Check(audio.CurrentMusic=="santuario","El Santuario tiene su propia música");
            MovePlayer(new Vector2(14.5f,29.5f)); yield return Capture("06-santuario-runas");
            Check(!Game.ActivateRune(Feature(FeatureKind.Rune,2))&&Game.RuneProgress==0,"Una secuencia incorrecta reinicia las runas");
            Check(!Feature(FeatureKind.Door,-1,"runes").Open,"El sello de runas comienza cerrado");
            Game.ActivateRune(Feature(FeatureKind.Rune,0)); Game.ActivateRune(Feature(FeatureKind.Rune,1)); Game.ActivateRune(Feature(FeatureKind.Rune,2));
            Check(Game.RuneSolved&&Feature(FeatureKind.Door,-1,"runes").Open,"Luna, Sol y Estrella abren la cámara del tercer cristal");
            Feature(FeatureKind.Door,-1,"crystals").Interact(Game.Player);
            Check(!Feature(FeatureKind.Door,-1,"crystals").Open,"La arena requiere los tres cristales");
            Check(!Game.FinishCampaign(),"La victoria exige cristales y Custodio derrotado");
            var astros=Game.Features.Where(f=>f.Plan.Kind==FeatureKind.Brazier).ToArray();
            astros[0].Interact(Game.Player); Check(!Feature(FeatureKind.Door,-1,"astral").Open,"El observatorio exige ambos sellos astrales");
            astros[1].Interact(Game.Player); Check(Feature(FeatureKind.Door,-1,"astral").Open,"Los dos sellos astrales abren el observatorio");
            Check(!Feature(FeatureKind.Crystal,2).Collect(Game.Player),"Los guardianes del observatorio protegen el último cristal");
            yield return ClearCrystal(2);
            Check(Feature(FeatureKind.Door,-1,"shortcut").Open,"Liberar el observatorio abre el atajo de regreso");
            MovePlayer(new Vector2(88.5f,31.5f)); yield return Capture("06b-observatorio");
            Check(CampaignState.AllCrystals,"Los tres cristales se conservan durante la campaña");
            yield return Ascend();
            Feature(FeatureKind.Checkpoint).Interact(Game.Player);
            Check(CampaignState.BossCheckpoint,"El santuario registra el punto de reintento del jefe");
            Game.Player.TakeHit(100,Game.Player.transform.position+Vector3.right);
            Check(Game.Status==CampaignStatus.Defeated,"La vida a cero activa la derrota");
            yield return Capture("07-derrota");
            Game.Retry(); yield return new WaitForSecondsRealtime(1);
            Configure(); FreezeEnemies();
            Check(Game.Player.Health==6&&Vector2.Distance(Game.Player.transform.position,new Vector2(37.5f,129.5f))<.2f,"Reintentar restaura la vida y vuelve al santuario");
            Feature(FeatureKind.Door,-1,"crystals").Interact(Game.Player);
            Check(Feature(FeatureKind.Door,-1,"crystals").Open,"El sello final abre con los tres cristales");
            MovePlayer(new Vector2(43.5f,138.5f));
            yield return new WaitForSeconds(2);
            Check(Game.Boss.Active,"Entrar en la arena despierta al Custodio");
            Check(audio.CurrentMusic=="boss","El combate del Custodio cambia a música de batalla");
            Check(!Feature(FeatureKind.Door,-1,"crystals").Open,"La arena se cierra durante el combate");
            yield return Capture("08-custodio-mandoble");
            MovePlayer(new Vector2(33.5f,149.5f));
            for(float elapsed=0;elapsed<32&&Game.Boss.PatternMask!=63;elapsed+=.2f) { Game.Player.Heal(6); yield return new WaitForSeconds(.2f); }
            Check(Game.Boss.PatternMask==63,"El Custodio ejecuta mandoble, ondas, embestida, eclipse, lluvia y espiral");
            Check(Game.Boss.TakeHit(66,Game.Player.transform.position)&&Game.Boss.Enraged,"El Custodio entra en su segunda fase al perder un tercio de vida");
            yield return new WaitForSeconds(.2f);
            Check(audio.CurrentMusic=="boss_enraged","La segunda fase del jefe intensifica la banda sonora");
            Check(Game.Boss.Guarded&&Game.Features.Count(f=>f.WardActive)==2,"La segunda fase despierta dos sellos destructibles");
            yield return CaptureFrame("08c-custodio-sellos");
            int guardedHealth=Game.Boss.Health;
            Game.Boss.TakeHit(2,Game.Player.Body.position);
            Check(Game.Boss.Health==guardedHealth,"Los sellos bloquean el daño hasta romperlos");
            foreach(var ward in Game.Features.Where(f=>f.Plan.Kind==FeatureKind.Ward)) { ward.Strike(); ward.Strike(); ward.Strike(); }
            Check(!Game.Boss.Guarded,"Romper ambos sellos retira la armadura del jefe");
            yield return new WaitForSeconds(.3f);
            Game.Boss.TakeHit(66,Game.Player.Body.position);
            Check(Game.Boss.Phase==3,"El último tercio activa la tercera fase");
            int completed=Game.Boss.CompletedAttacks;
            for(float elapsed=0;elapsed<32&&Game.Boss.CompletedAttacks<completed+4;elapsed+=.2f) { Game.Player.Heal(6); yield return new WaitForSeconds(.2f); }
            Check(Game.Boss.CompletedAttacks>=completed+4,"La tercera fase conserva recuperación y completa sus cuatro dinámicas");
            yield return Capture("08b-custodio-fase-tres");
            Game.Boss.TakeHit(100,Game.Player.transform.position);
            Check(Game.CanPlay && !Game.FinishCampaign(),"El jefe no sustituye la salida del templo");
            yield return new WaitForSeconds(1.7f);
            var summit=Feature(FeatureKind.Exit);
            Check(Game.FindPath(Game.Player.Body.position,summit.transform.position).Count>0,"Camino al santuario libre");
            MovePlayer(summit.transform.position);
            yield return Capture("09-cumbre");
            summit.Interact(Game.Player);
            Check(Game.Status==CampaignStatus.Victory && CampaignState.Seconds>=900,"Victoria en la cumbre a los "+CampaignState.Seconds+" s");
            Check(audio.Count("muerte_custodio")>0&&audio.Count("victoria")>0,"La muerte del Custodio y la victoria tienen efectos de cierre");
            yield return Capture("09-final");
        }
    }
}
