using System.Collections.Generic;
using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    public enum FeatureKind { Sign, Door, Key, Crystal, Heal, Spike, Block, Plate, Rune, Reset, Exit, Checkpoint, Chest, Brazier, Valve, Shrine, Urn, Relic, FlameJet, Ward }
    public enum EnemyRole { Shadow, Stalker, Watcher, Sentinel }
    public sealed class RoomPlan
    {
        public string Name;
        public RectInt Bounds;
        public RoomPlan(string name, int x, int y, int width, int height) { Name = name; Bounds = new RectInt(x,y,width,height); }
    }
    public sealed class FeaturePlan
    {
        public FeatureKind Kind;
        public Vector2Int Cell;
        public string Id, Text;
        public int Value;
        public FeaturePlan(FeatureKind kind, int x, int y, string id = "", int value = 0, string text = "")
        { Kind = kind; Cell = new Vector2Int(x,y); Id = id; Value = value; Text = text; }
    }
    public sealed class EnemyPlan
    {
        public Vector2Int Cell;
        public bool Fast;
        public EnemyRole Role;
        public Vector2 Patrol;
        public string Encounter;
        public EnemyPlan(int x, int y, bool fast, Vector2 patrol, string encounter = "")
        { Cell = new Vector2Int(x,y); Fast = fast; Role=fast?EnemyRole.Stalker:EnemyRole.Shadow; Patrol = patrol; Encounter = encounter; }
    }
    public sealed class PropPlan
    {
        public Vector2Int Cell;
        public string Sprite;
        public PropPlan(int x,int y,string sprite) { Cell = new Vector2Int(x,y); Sprite = sprite; }
    }

    /// <summary>Authored rooms and encounters, not a randomized maze. Coordinates are tile cells.</summary>
    public sealed partial class LevelDesign
    {
        public int Index, Width = 100, Height = 88;
        public string Title, Subtitle, Objective, Opening;
        public Color Tint, Accent;
        public Vector2Int Spawn, BossSpawn;
        public bool[,] Floor;
        public List<RoomPlan> Rooms = new List<RoomPlan>();
        public List<FeaturePlan> Features = new List<FeaturePlan>();
        public List<EnemyPlan> Enemies = new List<EnemyPlan>();
        public List<PropPlan> Props = new List<PropPlan>();
        public bool IsFloor(Vector2Int c) { return c.x >= 0 && c.y >= 0 && c.x < Width && c.y < Height && Floor[c.x,c.y]; }
        public static Vector2 Center(Vector2Int c) { return new Vector2(c.x + .5f,c.y + .5f); }
        public void Room(string name,int x,int y,int w,int h)
        {
            Rooms.Add(new RoomPlan(name,x,y,w,h));
            for(int xx=x;xx<x+w;xx++) for(int yy=y;yy<y+h;yy++) Floor[xx,yy]=true;
        }
        public void Passage(int x1,int y1,int x2,int y2,int width=2)
        {
            for(int x=Mathf.Min(x1,x2);x<=Mathf.Max(x1,x2);x++)
                for(int y=Mathf.Min(y1,y2);y<=Mathf.Max(y1,y2);y++)
                    for(int a=0;a<width;a++) for(int b=0;b<width;b++) Floor[x+a,y+b]=true;
        }
        void Solid(int x,int y,int width,int height)
        {
            for(int xx=x;xx<x+width;xx++) for(int yy=y;yy<y+height;yy++) Floor[xx,yy]=false;
        }
        void F(FeatureKind k,int x,int y,string id="",int value=0,string text="")
        { Features.Add(new FeaturePlan(k,x,y,id,value,text)); }
        void E(int x,int y,bool fast,int dx,int dy,string encounter="")
        { Enemies.Add(new EnemyPlan(x,y,fast,new Vector2(dx,dy),encounter)); }
        void P(int x,int y,string sprite) { Props.Add(new PropPlan(x,y,sprite)); }

        public static LevelDesign Create(int index)
        {
            var d = new LevelDesign { Index = index };
            d.Floor = new bool[d.Width,d.Height];
            if(index==0) d.Entrance(); else if(index==1) d.Crypt(); else d.Sanctuary();
            if(index==0) d.EntranceExpansion(); else if(index==1) d.CryptExpansion(); else d.SanctuaryExpansion();
            d.DressExpansion();
            return d;
        }
        void Entrance()
        {
            Title="I · LA ENTRADA"; Subtitle="El archivo de los guardianes";
            Objective="Encuentra la llave del archivo y abre el paso a la Cripta.";
            Opening="El sello se ha roto.\nMeraz, aprendiz de guardián, despierta bajo las ruinas.\nTres cristales pueden devolver la luz al santuario.";
            Tint=new Color(.9f,.78f,.63f); Accent=new Color(1f,.68f,.30f); Spawn=new Vector2Int(9,8);
            Room("Umbral de los guardianes",4,4,13,10);
            Room("Galería de las sombras",24,4,17,12);
            Room("Archivo derrumbado",5,22,14,11);
            Room("La cisterna seca",25,22,16,12);
            Room("Vestíbulo del sello",48,21,15,13);
            Passage(16,8,24,8,3); Passage(10,13,10,22,3);
            Passage(32,15,32,22,3); Passage(18,27,25,27,2); Passage(40,27,48,27,2);
            Solid(28,7,2,2); Solid(34,11,2,2); Solid(30,28,2,2);
            F(FeatureKind.Sign,8,10,text:"MERAZ\nWASD / flechas: moverte. Mouse: apuntar.\nClic izquierdo o Espacio: espada hacia el cursor.\nShift: esquiva. E: interactuar. Tab: mapa.\nLas vasijas azules restauran vida.");
            F(FeatureKind.Sign,26,6,text:"No des la espalda a las Sombras.\nSu luz roja anuncia peligro. Un golpe las hace retroceder.");
            F(FeatureKind.Sign,8,29,text:"ARCHIVO DE LOS GUARDIANES\n«La Cripta conserva dos fragmentos.\nEl tercero permanece en el Santuario.\nSin los tres, el Custodio no romperá su juramento».");
            F(FeatureKind.Chest,15,29,"archivo",text:"Hallaste el diario de un guardián.\nLas trampas avisan con luz ámbar antes de activarse.");
            F(FeatureKind.Heal,7,24); F(FeatureKind.Heal,38,6);
            F(FeatureKind.Key,37,29);
            F(FeatureKind.Sign,29,24,text:"La llave brilla al fondo de la cisterna.\nLas losas ámbar avisan antes de que salgan las púas.");
            F(FeatureKind.Spike,32,26,value:0); F(FeatureKind.Spike,33,26,value:1);
            F(FeatureKind.Door,45,27,"key",1);
            F(FeatureKind.Exit,58,28);
            E(29,9,false,5,0); E(36,12,false,-4,0);
            E(29,29,false,0,-4); E(37,25,false,-5,0);
            P(6,6,"Prop_Root_A"); P(14,12,"Env_Grave"); P(26,13,"Env_GraveB");
            P(39,6,"Prop_Skull"); P(26,31,"Prop_Pipe_B"); P(38,31,"Prop_Pipe_C");
            P(7,31,"Item_Book_Blue"); P(17,24,"Prop_Web"); P(60,31,"Env_Altar");
            P(6,25,"Item_Book_Red"); P(6,27,"Item_Book_Green"); P(16,31,"Prop_Candles");
            P(26,5,"Prop_Vase_C"); P(39,13,"Prop_Vase_D"); P(39,24,"Prop_Pipe_a");
            P(49,31,"Prop_Env_C_L"); P(61,31,"Prop_Env_C_R"); P(50,23,"Prop_Candles");
        }
        void Crypt()
        {
            Title="II · LA CRIPTA"; Subtitle="El peso de los recuerdos";
            Objective="Resuelve los contrapesos y recupera los dos cristales de la Cripta.";
            Opening="La Cripta respira bajo la piedra.\nDos cristales sostienen su equilibrio.\nAquí las Sombras corren… y los guardianes dejaron un acertijo.";
            Tint=new Color(.48f,.70f,.86f); Accent=new Color(.28f,.86f,.96f); Spawn=new Vector2Int(9,8);
            Room("Descenso azul",4,4,13,11); Room("Cámara de los contrapesos",4,22,17,14);
            Room("Relicario del primer cristal",29,22,15,13); Room("Claustro de los acechadores",50,21,14,15);
            Room("Refugio del escriba",29,4,15,11); Room("Escalinata del eco",29,43,15,11);
            Passage(10,14,10,22,3); Passage(20,27,29,27,2); Passage(43,27,50,27,3);
            Passage(35,14,35,22,3); Passage(35,34,35,43,3);
            Solid(32,25,2,2); Solid(39,30,2,2); Solid(55,30,2,2);
            F(FeatureKind.Sign,8,11,text:"DOS FRAGMENTOS, DOS PRUEBAS\nEl primero responde al peso.\nEl segundo espera en el claustro custodiado.\nLos Acechadores se detienen antes de lanzarse.");
            F(FeatureKind.Sign,7,24,text:"CONTRAPESOS\nColoca un bloque sobre cada placa dorada: I y II.\nAcércate al bloque y presiona E para empujarlo.\nLa palanca del rincón devuelve ambos al inicio.");
            F(FeatureKind.Block,11,27,"weights"); F(FeatureKind.Block,16,27,"weights");
            F(FeatureKind.Plate,10,32,"weights",0); F(FeatureKind.Plate,17,32,"weights",1);
            F(FeatureKind.Reset,6,24,"weights");
            F(FeatureKind.Door,25,27,"weights",1);
            F(FeatureKind.Crystal,38,29,"",0);
            F(FeatureKind.Crystal,59,30,"ambush",1);
            F(FeatureKind.Sign,32,8,text:"REFUGIO DEL ESCRIBA\n«El Custodio anuncia cada golpe.\nCuando el suelo se encienda, abandona el círculo.\nEntre sus ataques hay un instante para acercarse».");
            F(FeatureKind.Heal,39,8); F(FeatureKind.Heal,6,32); F(FeatureKind.Heal,61,24);
            F(FeatureKind.Chest,33,12,"escriba",text:"Una página conservada:\n«El orden de los astros es memoria, luz y regreso».");
            F(FeatureKind.Spike,35,38,value:0); F(FeatureKind.Spike,36,38,value:1);
            F(FeatureKind.Spike,35,40,value:2); F(FeatureKind.Spike,36,40,value:3);
            F(FeatureKind.Spike,46,27,value:1); F(FeatureKind.Spike,47,28,value:3);
            F(FeatureKind.Exit,36,49,"crystals");
            E(11,18,true,0,3); E(33,28,false,4,0);
            E(54,26,true,0,5,"ambush"); E(60,25,false,-4,0,"ambush"); E(59,32,true,-4,0,"ambush");
            P(5,6,"Env_GraveA"); P(15,12,"Env_GraveB"); P(31,32,"Prop_Chain_A");
            P(42,32,"Prop_Chain_B"); P(52,33,"Env_Grave"); P(62,33,"Env_GraveC");
            P(41,46,"Prop_Candles"); P(31,51,"Env_Altar"); P(31,5,"Item_Book_Green");
            P(5,34,"Prop_Chain_A"); P(19,34,"Prop_Chain_B"); P(31,12,"Item_Book_Blue");
            P(42,12,"Prop_Candles"); P(51,23,"Env_GraveA"); P(62,29,"Env_GraveD");
            P(31,44,"Prop_Vase_A"); P(42,51,"Prop_Vase_B");
        }
        void Sanctuary()
        {
            Title="III · EL SANTUARIO"; Subtitle="El juramento del Custodio";
            Objective="Descifra las runas, reúne el último cristal y libera el sello.";
            Opening="Meraz alcanza el Santuario.\nEl Custodio todavía protege un juramento roto.\nLa memoria de los astros abre la última cámara.";
            Tint=new Color(.75f,.56f,.85f); Accent=new Color(.85f,.52f,1f); Spawn=new Vector2Int(10,8);
            BossSpawn=new Vector2Int(43,53);
            Room("Atrio de la noche",4,4,14,11); Room("Memoria de los astros",5,24,18,14);
            Room("Cámara del tercer cristal",31,24,14,14); Room("Jardín de las cenizas",30,5,15,10);
            Room("Arena del Custodio",31,45,24,16);
            Passage(10,14,10,24,3); Passage(17,9,30,9,3);
            Passage(22,30,31,30,2); Passage(36,37,36,45,3);
            Solid(10,28,2,2); Solid(33,29,2,2);
            Solid(35,49,2,2); Solid(49,54,2,2);
            F(FeatureKind.Sign,8,11,text:"EL ÚLTIMO JURAMENTO\nTres astros guardan una memoria.\nUn santuario ofrece descanso antes del combate.\nEl Custodio debe caer para liberar la salida.");
            F(FeatureKind.Sign,13,26,text:"MEMORIA DE LOS ASTROS\n«Primero, la LUNA recuerda la noche.\nDespués, el SOL rompe el silencio.\nPor último, la ESTRELLA nos guía a casa».\nActiva los pedestales con E.");
            F(FeatureKind.Rune,9,31,"runes",0); F(FeatureKind.Rune,14,34,"runes",1);
            F(FeatureKind.Rune,19,31,"runes",2);
            F(FeatureKind.Door,27,30,"runes",1);
            F(FeatureKind.Crystal,39,32,"",2);
            F(FeatureKind.Heal,38,9);
            F(FeatureKind.Sign,33,8,text:"JARDÍN DE LAS CENIZAS\n«El Custodio no guarda un tesoro.\nGuarda la promesa de que alguien volverá».");
            F(FeatureKind.Chest,42,12,"jardin",text:"El sello lleva el nombre de tu maestro.\nMeraz comprende por qué debe terminar este viaje.");
            F(FeatureKind.Spike,10,18,value:0); F(FeatureKind.Spike,11,18,value:1);
            F(FeatureKind.Spike,11,21,value:2); F(FeatureKind.Spike,12,21,value:3);
            F(FeatureKind.Checkpoint,37,39);
            F(FeatureKind.Door,36,43,"crystals",0);
            F(FeatureKind.Sign,33,48,text:"EL CUSTODIO\nMandoble: abandona la zona roja.\nOndas: esquiva entre las luces.\nAtaca durante su recuperación.");
            E(16,28,true,0,5); E(35,32,false,5,0); E(42,28,true,0,5);
            P(6,6,"Prop_Env_C_D"); P(16,12,"Prop_Candles"); P(7,35,"Env_GraveC");
            P(21,35,"Env_GraveD"); P(33,35,"Prop_Chain_A"); P(43,35,"Prop_Chain_B");
            P(32,58,"Prop_Env_C_L"); P(53,58,"Prop_Env_C_R");
            P(34,47,"Env_Grave"); P(52,47,"Env_Grave"); P(42,59,"Env_Altar");
            P(7,26,"Prop_Candles"); P(21,26,"Prop_Candles"); P(32,35,"Prop_Env_C_D");
            P(43,36,"Prop_Env_C_D"); P(32,12,"Prop_Vase_D"); P(43,6,"Prop_Vase_B");
        }
    }
}
