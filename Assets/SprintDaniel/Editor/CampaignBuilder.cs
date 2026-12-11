using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ShadowDungeon.SprintDaniel;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShadowDungeon.SprintDaniel.Editor
{
    public static class CampaignBuilder
    {
        const string Root="Assets/SprintDaniel";
        const string Pack="Assets/Tileset/Dungeon Tale/Assets/";
        public const string ResourcePath=Root+"/Resources/CampaignAssets.asset";
        public static readonly string[] SceneNames={"SD_Menu","SD_Entrada","SD_Cripta","SD_Santuario"};

        [MenuItem("Shadow Dungeon/Sprint Daniel/Construir campaña completa")]
        public static void BuildCampaign()
        {
            if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(Root+"/Resources"); Directory.CreateDirectory(Root+"/Scenes");
            Directory.CreateDirectory("Logs"); AssetDatabase.Refresh();
            ConfigureAudioImports();
            var data=AssetDatabase.LoadAssetAtPath<CampaignAssets>(ResourcePath);
            if(data==null) { data=ScriptableObject.CreateInstance<CampaignAssets>(); AssetDatabase.CreateAsset(data,ResourcePath); }
            var sprites=new List<CampaignAssets.SpriteEntry>();
            foreach(var sprite in AssetDatabase.LoadAllAssetsAtPath(Pack+"Sprites/Atlas.png").OfType<Sprite>())
                sprites.Add(new CampaignAssets.SpriteEntry { name=sprite.name,sprite=sprite });
            var animations=new List<CampaignAssets.AnimationEntry>();
            foreach(string name in new[]{"Hero","Torch","Fx","Spikes","Coin","Bubbles"})
            {
                var all=AssetDatabase.LoadAllAssetsAtPath(Pack+"Animations/"+name+".ase");
                var first=all.OfType<Sprite>().FirstOrDefault();
                if(first!=null) sprites.Add(new CampaignAssets.SpriteEntry { name="anim:"+name,sprite=first });
                animations.Add(new CampaignAssets.AnimationEntry { name=name,controller=all.OfType<RuntimeAnimatorController>().FirstOrDefault() });
            }
            data.sprites=sprites.ToArray(); data.animations=animations.ToArray();
            data.impactFrames=AssetDatabase.LoadAllAssetsAtPath(Pack+"Animations/Fx.ase").OfType<Sprite>().Take(5).ToArray();
            data.sounds=Directory.GetFiles("Assets/Audio","*.ogg")
                .Concat(Directory.GetFiles(Root+"/Audio/SFX","*.wav"))
                .Select(AudioEntry).GroupBy(entry=>entry.name).Select(group=>group.Last()).ToArray();
            data.music=Directory.GetFiles(Root+"/Audio/Music","*.wav").OrderBy(path=>path).Select(AudioEntry).ToArray();
            data.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fuentes/KenneyMiniSquare.ttf");
            data.floorDirt=AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.TileBase>(Pack+"Tiles/Floor Dirt.asset");
            data.floorMetal=AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.TileBase>(Pack+"Tiles/Floor Metal.asset");
            data.floorRed=AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.TileBase>(Pack+"Tiles/Floor Red.asset");
            data.wall=AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.TileBase>(Pack+"Tiles/Wall.asset");
            data.spriteMaterial=AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
            var particles=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Resources/SealParticles.mat");
            if(particles==null)
            {
                var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if(shader==null) shader=Shader.Find("Particles/Standard Unlit");
                if(shader==null) throw new InvalidOperationException("No se encontró un shader para los efectos de partículas.");
                particles=new Material(shader); AssetDatabase.CreateAsset(particles,Root+"/Resources/SealParticles.mat");
            }
            data.particleMaterial=particles;
            foreach(int index in new[]{0,1,2}) foreach(var prop in LevelDesign.Create(index).Props)
                Require(data.Sprite(prop.Sprite)!=null,"Sprite de decoración disponible: "+prop.Sprite);
            foreach(string name in new[]{"Char_Eye","Item_Hammer","anim:Coin","anim:Bubbles","Env_Lever_On"}) Require(data.Sprite(name)!=null,"Recurso de expansión: "+name);
            EditorUtility.SetDirty(data); AssetDatabase.SaveAssets();
            Require(data.font!=null&&data.wall!=null&&data.floorDirt!=null&&data.floorMetal!=null&&data.floorRed!=null&&data.spriteMaterial!=null,"Recursos de mundo completos");
            foreach(string name in new[]{"Hero","Char_Trader","Char_Snake","Char_Skeletone","Item_Sword","Item_Dimond","Env_Key","Spikes","Spikes_Act","Env_Door_H","Env_Door_V","Env_Altar","Env_GraveB","Env_Heart","Env_Chess_A","Env_Lever_Off","Env_Ladder_Down","Env_Ladder_Up","anim:Torch"})
                Require(data.Sprite(name)!=null,"Sprite disponible: "+name);
            for(int i=0;i<SceneNames.Length;i++)
            {
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("Shadow Dungeon · "+SceneNames[i],typeof(DungeonGame)).GetComponent<DungeonGame>();
                root.levelIndex=i-1; root.assets=data;
                EditorSceneManager.SaveScene(scene,Root+"/Scenes/"+SceneNames[i]+".unity");
            }
            var scenes=SceneNames.Select(name=>new EditorBuildSettingsScene(Root+"/Scenes/"+name+".unity",true)).ToList();
            foreach(string legacy in new[]{"Assets/Scenes/Menu.unity","Assets/Scenes/Nivel1_Entrada.unity"})
                if(File.Exists(legacy)) scenes.Add(new EditorBuildSettingsScene(legacy,true));
            EditorBuildSettings.scenes=scenes.ToArray();
            PlayerSettings.productName="Shadow Dungeon";
            PlayerSettings.companyName="Shadow Dungeon Team";
            PlayerSettings.bundleVersion="1.13.0-daniel";
            PlayerSettings.defaultScreenWidth=1280; PlayerSettings.defaultScreenHeight=720;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.resizableWindow=true; PlayerSettings.runInBackground=false;
            PlayerSettings.colorSpace=ColorSpace.Linear;
            AssetDatabase.SaveAssets();
            ValidateCampaign();
            EditorSceneManager.OpenScene(Root+"/Scenes/SD_Menu.unity");
            Debug.Log("SPRINT_DANIEL_BUILD_SCENES_PASS: cuatro escenas nuevas; escenas originales conservadas.");
        }
        static CampaignAssets.SoundEntry AudioEntry(string path)
        {
            return new CampaignAssets.SoundEntry { name=Path.GetFileNameWithoutExtension(path),
                clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path.Replace('\\','/')) };
        }
        static void ConfigureAudioImports()
        {
            foreach(var path in Directory.GetFiles(Root+"/Audio","*.wav",SearchOption.AllDirectories))
            {
                var importer=AssetImporter.GetAtPath(path.Replace('\\','/')) as AudioImporter;
                if(importer==null) throw new InvalidOperationException("No se puede importar el audio: "+path);
                bool music=path.Replace('\\','/').Contains("/Music/");
                var settings=importer.defaultSampleSettings;
                var load=music?AudioClipLoadType.Streaming:AudioClipLoadType.DecompressOnLoad;
                var format=music?AudioCompressionFormat.Vorbis:AudioCompressionFormat.PCM;
                if(settings.loadType==load&&settings.compressionFormat==format) continue;
                settings.loadType=load; settings.compressionFormat=format; settings.quality=.75f;
                importer.defaultSampleSettings=settings; importer.SaveAndReimport();
            }
        }

        [MenuItem("Shadow Dungeon/Sprint Daniel/Validar diseño y progresión")]
        public static void ValidateCampaign()
        {
            var lines=new List<string>();
            int totalCrystals=0,totalFast=0,totalSlow=0,totalTraps=0;
            var roles=new Dictionary<EnemyRole,int>();
            for(int index=0;index<3;index++)
            {
                var d=LevelDesign.Create(index);
                Require(d.Trials.Count==LevelDesign.TrialCount,d.Title+": cinco tramos de ascenso");
                Require(d.Features.First(f=>f.Kind==FeatureKind.Exit).Cell.y>d.Trials.Last().Bounds.yMax,d.Title+": salida superior");
                Require(!d.Features.Any(f=>f.Kind==FeatureKind.Heal),d.Title+": curación dinámica");
                Require(d.IsFloor(d.Spawn),d.Title+": inicio transitable");
                var reachable=Reachable(d,d.Spawn,new HashSet<Vector2Int>());
                int floorCount=0; for(int x=0;x<d.Width;x++) for(int y=0;y<d.Height;y++) if(d.Floor[x,y]) floorCount++;
                Require(reachable.Count==floorCount,d.Title+": todas las salas están conectadas");
                Require(d.Rooms.Count>=9&&floorCount>=1800,d.Title+": ampliación sustancial del recorrido");
                foreach(var feature in d.Features) Require(d.IsFloor(feature.Cell),d.Title+": objeto dentro del recorrido "+feature.Kind+" "+feature.Cell);
                foreach(var enemy in d.Enemies)
                {
                    Require(d.IsFloor(enemy.Cell),d.Title+": enemigo en una casilla transitable "+enemy.Cell);
                    Require(d.IsFloor(enemy.Cell+Vector2Int.RoundToInt(enemy.Patrol)),d.Title+": destino de patrulla transitable "+enemy.Cell);
                    if(enemy.Fast) totalFast++; else totalSlow++;
                    if(!roles.ContainsKey(enemy.Role)) roles[enemy.Role]=0;
                    roles[enemy.Role]++;
                }
                foreach(var group in d.Features.Where(f=>f.Kind==FeatureKind.Brazier||f.Kind==FeatureKind.Valve).GroupBy(f=>f.Id))
                {
                    Require(group.Count()==2,"Mecanismo completo: "+group.Key);
                    var mechanismGate=d.Features.First(f=>f.Kind==FeatureKind.Door&&f.Id==group.Key);
                    var cells=new HashSet<Vector2Int>();
                    if(mechanismGate.Value==1) { cells.Add(mechanismGate.Cell); cells.Add(mechanismGate.Cell+Vector2Int.up); }
                    else for(int x=0;x<3;x++) cells.Add(mechanismGate.Cell+Vector2Int.right*x);
                    var beforeMechanism=Reachable(d,d.Spawn,cells);
                    Require(group.All(f=>beforeMechanism.Contains(f.Cell)),"Ambos controles se alcanzan antes del sello: "+group.Key);
                }
                totalCrystals+=d.Features.Count(f=>f.Kind==FeatureKind.Crystal);
                totalTraps+=d.Features.Count(f=>f.Kind==FeatureKind.Spike);
                var gate=d.Features.First(f=>f.Kind==FeatureKind.Door);
                var blocked=new HashSet<Vector2Int>();
                if(gate.Value==1) { blocked.Add(gate.Cell); blocked.Add(gate.Cell+Vector2Int.up); }
                else for(int x=0;x<3;x++) blocked.Add(gate.Cell+Vector2Int.right*x);
                var beforeGate=Reachable(d,d.Spawn,blocked);
                if(index==0)
                {
                    Require(beforeGate.Contains(d.Features.First(f=>f.Kind==FeatureKind.Key).Cell),"La llave se alcanza antes de abrir su puerta");
                    Require(!beforeGate.Contains(d.Features.First(f=>f.Kind==FeatureKind.Exit).Cell),"La puerta protege la salida de Entrada");
                }
                if(index==1)
                {
                    Require(d.Features.Count(f=>f.Kind==FeatureKind.Block)==2&&d.Features.Count(f=>f.Kind==FeatureKind.Plate)==2,"Acertijo de dos contrapesos completo");
                    Require(!beforeGate.Contains(d.Features.First(f=>f.Kind==FeatureKind.Crystal&&f.Value==0).Cell),"El primer cristal está protegido por el acertijo");
                }
                if(index==2)
                {
                    Require(d.Features.Count(f=>f.Kind==FeatureKind.Rune)==3,"Acertijo de tres astros completo");
                    Require(!beforeGate.Contains(d.Features.First(f=>f.Kind==FeatureKind.Crystal).Cell),"Las runas protegen el último cristal");
                    Require(d.IsFloor(d.BossSpawn),"Arena y posición del Custodio transitables");
                }
                lines.Add(d.Title+": "+d.Rooms.Count+" salas, "+floorCount+" casillas transitables, "+d.Enemies.Count+" enemigos. Conectividad y puertas correctas.");
            }
            Require(totalCrystals==3,"Tres cristales únicos");
            Require(totalFast>0&&totalSlow>0,"Dos tipos de enemigos");
            Require(totalTraps>=8,"Trampas distribuidas en la campaña");
            Require(roles.Count==4,"Cuatro roles enemigos en la campaña ampliada");
            lines.Add("TOTAL: "+totalCrystals+" cristales; "+string.Join("; ",roles.Select(pair=>pair.Key+" "+pair.Value))+"; "+totalTraps+" losas de púas.");
            lines.Add("Las validaciones de combate, acertijos, derrota y victoria se ejecutan con --campaign-self-test.");
            Directory.CreateDirectory("Logs");
            File.WriteAllLines("Logs/CampaignDesignChecks.txt",lines);
            Debug.Log("SPRINT_DANIEL_DESIGN_PASS\n"+string.Join("\n",lines));
        }
        public static HashSet<Vector2Int> Reachable(LevelDesign d,Vector2Int start,HashSet<Vector2Int> blocked)
        {
            var visited=new HashSet<Vector2Int>(); var queue=new Queue<Vector2Int>();
            queue.Enqueue(start); visited.Add(start);
            while(queue.Count>0)
            {
                var c=queue.Dequeue();
                foreach(var dir in new[]{Vector2Int.right,Vector2Int.left,Vector2Int.up,Vector2Int.down})
                {
                    var next=c+dir;
                    if(d.IsFloor(next)&&!blocked.Contains(next)&&visited.Add(next)) queue.Enqueue(next);
                }
            }
            return visited;
        }
        static void Require(bool condition,string message)
        { if(!condition) throw new InvalidOperationException("Validación de campaña: "+message); }

        [MenuItem("Shadow Dungeon/Sprint Daniel/Exportar Windows")]
        public static void BuildWindows()
        {
            BuildCampaign();
            Directory.CreateDirectory("Builds/Windows");
            var options=new BuildPlayerOptions
            {
                scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),
                locationPathName="Builds/Windows/ShadowDungeon.exe",
                target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.None
            };
            var report=BuildPipeline.BuildPlayer(options);
            if(report.summary.result!=BuildResult.Succeeded) throw new InvalidOperationException("Falló la exportación: "+report.summary.result);
            Debug.Log("SPRINT_DANIEL_WINDOWS_PASS: "+report.summary.totalSize+" bytes; "+report.summary.totalErrors+" errores.");
        }
    }
}
