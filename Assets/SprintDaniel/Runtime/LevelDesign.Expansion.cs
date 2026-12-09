using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    public sealed partial class LevelDesign
    {
        void R(int x,int y,EnemyRole role,int dx,int dy,string encounter="")
        { Enemies.Add(new EnemyPlan(x,y,role==EnemyRole.Stalker,new Vector2(dx,dy),encounter){Role=role}); }
        void EntranceExpansion()
        {
            Objective="Enciende los dos faros, recupera la llave y abre el paso a la Cripta.";
            Room("Depósito de las raíces",5,43,18,13);
            Room("Taller de las linternas",29,43,18,14);
            Room("Galería de los juramentos",54,43,18,14);
            Room("Bóveda de la llave",79,40,17,16);
            Passage(11,32,11,43,3); Passage(22,49,29,49,3);
            Passage(36,33,36,43,3); Passage(46,49,54,49,3); Passage(71,48,79,48,2);
            Solid(11,47,2,2); Solid(34,47,2,2); Solid(62,47,2,3); Solid(87,44,2,2);
            Features.Find(f=>f.Kind==FeatureKind.Key).Cell=new Vector2Int(91,49);
            F(FeatureKind.Sign,35,30,text:"LA LLAVE HA SIDO TRASLADADA\nSube al taller. Dos faros despiertan la bóveda del este.\nEl depósito se alcanza también desde el archivo.");
            F(FeatureKind.Sign,8,45,text:"LOS DOS FAROS\nEnciende este faro y el del taller con E.\nSu luz abre la galería de la bóveda.\nLas vasijas se rompen con la espada; algunas guardan curación.");
            F(FeatureKind.Brazier,9,52,"lanterns"); F(FeatureKind.Brazier,40,52,"lanterns");
            F(FeatureKind.Door,75,48,"lanterns",1);
            F(FeatureKind.Shrine,44,54); F(FeatureKind.Heal,65,53); F(FeatureKind.Heal,83,43);
            F(FeatureKind.Relic,18,52); F(FeatureKind.Relic,68,54);
            F(FeatureKind.Chest,93,53,text:"La guardiana dejó esta llave para quien volviera a encender los faros.\nAhora regresa a la cisterna y abre el paso oriental.");
            F(FeatureKind.Spike,50,49,value:1); F(FeatureKind.Spike,50,50,value:2);
            R(15,48,EnemyRole.Shadow,3,0); R(18,45,EnemyRole.Stalker,0,4);
            R(33,51,EnemyRole.Shadow,3,0); R(42,47,EnemyRole.Watcher,0,3);
            R(58,48,EnemyRole.Sentinel,0,4); R(67,46,EnemyRole.Stalker,0,4);
            R(68,52,EnemyRole.Watcher,-3,0); R(83,47,EnemyRole.Shadow,0,4);
            R(90,52,EnemyRole.Sentinel,-3,0);
            P(7,53,"Prop_Root_G"); P(20,53,"Prop_TreeC"); P(31,54,"Prop_Pipe_B");
            P(45,45,"Item_Hammer"); P(57,54,"Item_Shield"); P(69,54,"Env_Elder");
            P(82,53,"Prop_Env_K"); P(93,42,"Prop_Env_J");
        }
        void CryptExpansion()
        {
            Objective="Recupera dos cristales, abre las válvulas y cruza el acueducto.";
            Room("Osario de los nombres",5,44,17,14);
            Room("Sala de las válvulas",72,21,20,15);
            Room("Acueducto de las brasas",70,44,23,15);
            Room("Campanario del eco",51,66,19,14);
            Passage(10,35,10,44,3); Passage(63,27,72,27,3);
            Passage(81,35,81,44,3); Passage(80,58,80,72,3); Passage(69,72,80,72,3);
            Solid(76,25,2,2); Solid(85,29,2,2); Solid(75,49,2,3); Solid(85,52,2,3);
            Features.Find(f=>f.Kind==FeatureKind.Exit).Cell=new Vector2Int(61,75);
            F(FeatureKind.Sign,36,48,text:"EL ECO CONTINÚA AL ESTE\nEl ascenso quedó inundado. Cruza el claustro y abre las dos válvulas.\nEl acueducto conduce al campanario y al Santuario.");
            F(FeatureKind.Sign,74,23,text:"EL ACUEDUCTO\nGira ambas válvulas con E para retirar el sello del puente.\nLas rejillas de brasas brillan antes de arder. Espera o esquiva.\nLos Vigías apuntan antes de disparar: muévete hacia un lado.");
            F(FeatureKind.Valve,75,32,"aqueduct"); F(FeatureKind.Valve,88,25,"aqueduct");
            F(FeatureKind.Door,81,40,"aqueduct");
            F(FeatureKind.FlameJet,80,48,value:0); F(FeatureKind.FlameJet,83,51,value:2);
            F(FeatureKind.FlameJet,79,55,value:1); F(FeatureKind.FlameJet,81,63,value:3);
            F(FeatureKind.Shrine,56,76); F(FeatureKind.Heal,89,33); F(FeatureKind.Heal,89,56);
            F(FeatureKind.Heal,18,55); F(FeatureKind.Relic,8,54); F(FeatureKind.Relic,65,76);
            F(FeatureKind.Chest,18,47,text:"LOS NOMBRES DEL OSARIO\nUna compañía resistió aquí hasta apagar la última brasa.\nUn refugio espera al final del acueducto.");
            R(14,50,EnemyRole.Sentinel,0,3); R(18,52,EnemyRole.Watcher,-3,0);
            R(34,48,EnemyRole.Stalker,4,0); R(73,28,EnemyRole.Shadow,0,4);
            R(80,31,EnemyRole.Watcher,3,0); R(88,29,EnemyRole.Sentinel,0,3);
            R(74,47,EnemyRole.Stalker,0,5); R(89,47,EnemyRole.Watcher,0,4);
            R(82,56,EnemyRole.Shadow,-3,0); R(65,70,EnemyRole.Sentinel,-3,0);
            R(55,71,EnemyRole.Stalker,0,3);
            P(7,56,"Env_GraveEars"); P(20,56,"Prop_Hand"); P(74,33,"Prop_Pipe_C");
            P(90,23,"Prop_Pipe_B"); P(72,55,"Prop_Env_I"); P(91,55,"Prop_Env_X");
            P(53,77,"Prop_Chain_A"); P(67,77,"Prop_Chain_B"); P(59,78,"Env_Altar");
        }
        void SanctuaryExpansion()
        {
            Objective="Restaura los astros, libera el observatorio y afronta al Custodio.";
            Features.Find(f=>f.Kind==FeatureKind.Sign&&f.Cell==new Vector2Int(33,48)).Text="EL CUSTODIO\nCírculo rojo: mandoble. Línea ámbar: embestida.\nOndas: cruza los huecos. Marcas violetas: lluvia astral.\nRompe los dos sellos que aparecen en la segunda fase.\nAtaca durante su recuperación; al final encadena mandobles.";
            Room("Patio de los duelistas",56,4,19,12);
            Room("Galería de los espejos",56,22,18,15);
            Room("Observatorio del regreso",80,22,17,16);
            Room("Claustro de la promesa",61,45,18,15);
            Passage(44,9,56,9,3); Passage(44,30,56,30,2); Passage(73,30,80,30,2);
            Passage(88,37,88,52,3); Passage(78,52,88,52,3);
            Passage(62,40,62,45,3); Passage(38,40,62,40,2);
            Solid(62,7,2,2); Solid(62,28,2,2); Solid(86,27,2,2); Solid(66,50,2,2);
            var crystal=Features.Find(f=>f.Kind==FeatureKind.Crystal);
            crystal.Cell=new Vector2Int(91,33); crystal.Id="observatory";
            F(FeatureKind.Sign,39,32,text:"LA LUZ SE HA ALEJADO\nEl tercer cristal permanece en el observatorio, al este.\nEnciende los dos sellos astrales y vence a sus guardianes.\nEl claustro abre un regreso al santuario de descanso.");
            F(FeatureKind.Sign,58,6,text:"LOS DUELISTAS\nLos Centinelas levantan el martillo antes de atacar.\nSal de la marca roja y responde durante su recuperación.\nTu espada puede golpear con cada pulsación.");
            F(FeatureKind.Brazier,59,33,"astral"); F(FeatureKind.Brazier,70,25,"astral");
            F(FeatureKind.Door,77,30,"astral",1); F(FeatureKind.Door,62,43,"observatory");
            F(FeatureKind.Sign,82,25,text:"EL OBSERVATORIO\nLos Vigías cubren la distancia; los Centinelas protegen el cristal.\nUsa los pilares para cortar sus disparos.\nAl vencerlos, el claustro abre el camino de regreso.");
            F(FeatureKind.Shrine,64,56); F(FeatureKind.Heal,70,12); F(FeatureKind.Heal,70,33);
            F(FeatureKind.Heal,94,25); F(FeatureKind.Relic,71,6); F(FeatureKind.Relic,75,56);
            F(FeatureKind.FlameJet,88,41,value:0); F(FeatureKind.FlameJet,89,44,value:2);
            R(61,11,EnemyRole.Sentinel,0,2); R(70,8,EnemyRole.Stalker,0,4);
            R(59,27,EnemyRole.Shadow,0,4); R(68,32,EnemyRole.Watcher,-3,0);
            R(84,30,EnemyRole.Sentinel,0,3,"observatory"); R(92,29,EnemyRole.Watcher,0,3,"observatory");
            R(90,35,EnemyRole.Stalker,-4,0,"observatory"); R(65,54,EnemyRole.Shadow,0,3);
            R(75,48,EnemyRole.Stalker,0,5);
            F(FeatureKind.Ward,36,53,"boss"); F(FeatureKind.Ward,50,51,"boss");
            P(58,13,"Item_Sword"); P(72,13,"Item_Hammer"); P(58,34,"Decal_AyeA");
            P(72,34,"Decal_AyeB"); P(82,35,"Decal_Star"); P(94,35,"Env_Elder");
            P(63,57,"Prop_TreeA"); P(76,57,"Prop_TreeB");
        }
        void DressExpansion()
        {
            // Dress the room perimeter; collision-free props keep every authored route usable.
            for(int i=0;i<Rooms.Count;i++)
            {
                var b=Rooms[i].Bounds;
                P(b.xMax-2,b.yMin+1,i%3==0?"Prop_Shrooms":i%3==1?"Prop_Vase_E":"Item_Scroll_Yellow");
                P(b.xMin+1,b.yMin+2,i%2==0?"Prop_GrassA":"Prop_Candles");
                Urn(b.xMax-3,b.yMin+2,i%3);
                if(i>=5) Urn(b.xMin+2,b.yMax-3,(i+1)%3);
            }
        }
        void Urn(int x,int y,int value)
        {
            var cell=new Vector2Int(x,y);
            if(Features.Exists(f=>f.Cell==cell)||Props.Exists(p=>p.Cell==cell)||Enemies.Exists(e=>e.Cell==cell||e.Cell+Vector2Int.RoundToInt(e.Patrol)==cell)) return;
            F(FeatureKind.Urn,x,y,value:value);
        }
    }
}
