using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    public sealed partial class LevelDesign
    {
        public static LevelDesign Practice()
        {
            var d=new LevelDesign {
                Index=0, Title="TUTORIAL", Subtitle="Patio de entrenamiento",
                Spawn=new Vector2Int(18,8), Tint=new Color(.88f,.82f,.74f),
                Accent=new Color(1,.7f,.32f), Floor=new bool[100,180]
            };
            d.Room("Patio de entrenamiento",4,4,29,23);
            d.F(FeatureKind.Sign,18,9,text:"BIENVENIDO AL PATIO\nWASD o flechas para moverte. E para leer y activar.\nApunta con el ratón. Clic izquierdo o Espacio para atacar.\nTres golpes rápidos amplían el último tajo.\nShift para impulsarte. Tab muestra el mapa. Esc pausa.");
            d.F(FeatureKind.Sign,9,8,text:"BOTIQUÍN\nLa botella azul cura al tocarla. Con vida completa se conserva.\nEl manantial verde restaura toda tu vida una vez con E.\nRompe vasijas para buscar gotas. También las sueltan enemigos.\nEl cofre maldito otorga un escudo al vencer a sus guardianes.");
            d.F(FeatureKind.Heal,7,9,value:2);
            d.F(FeatureKind.Shrine,11,9);
            d.F(FeatureKind.Urn,8,6);
            d.F(FeatureKind.Chest,6,12,"archivo",text:"Escudo activado. Absorbe el siguiente golpe.");
            d.F(FeatureKind.Sign,26,8,text:"PASO SEGURO\nCruza las púas con Shift cuando se iluminen.\nEl impulso sigue tu movimiento durante la esquiva.\nToca la estrella dorada para acelerar y recuperar la esquiva.\nLa llave abre la puerta del norte con E.");
            d.F(FeatureKind.Key,30,8);
            for(int i=0;i<5;i++) d.F(FeatureKind.Spike,24+i,11,value:i/2);
            d.F(FeatureKind.FlameJet,29,11);
            d.F(FeatureKind.Sign,9,16,text:"PESOS Y ASTROS\nColócate debajo de cada bloque y empuja con E hasta la placa.\nLa palanca reinicia los bloques.\nActiva los altares de arriba en orden Luna, Sol y Estrella.");
            d.F(FeatureKind.Reset,6,16);
            for(int i=0;i<2;i++)
            {
                d.F(FeatureKind.Block,7+i*5,18,"weights");
                d.F(FeatureKind.Plate,7+i*5,20,"weights",i);
                d.F(FeatureKind.Brazier,24+i*6,18,"lanterns");
                d.F(FeatureKind.Valve,24+i*6,23,"aqueduct");
            }
            for(int i=0;i<3;i++) d.F(FeatureKind.Rune,6+i*4,23,"runes",i);
            d.F(FeatureKind.Sign,27,20,text:"MECANISMOS\nEnciende ambos faros y gira ambas válvulas con E.\nLos mecanismos funcionan por parejas.\nDispara a la gema azul con clic derecho para congelar enemigos.\nLos sellos violetas se rompen con el arco o la espada.");
            d.F(FeatureKind.Ward,22,15,"practice");
            d.F(FeatureKind.Sign,18,14,text:"COMBATE\nPulsa E en la palanca central para invocar un rival.\nClic derecho dispara el arco lunar. Evita círculos y proyectiles.\nTras un segundo junto al enemigo recibes daño.\nEl cristal aparece al terminar el combate. Prueba los cuatro rivales.");
            d.F(FeatureKind.Reset,18,17,"spar");
            d.F(FeatureKind.Door,17,23,"key");
            d.F(FeatureKind.Exit,18,25);
            return d;
        }
    }

    public sealed partial class DungeonGame
    {
        static bool training;
        public bool Training => training;
        int opponent;
        GameObject lessonStar;
        public void Tutorial()
        {
            training=true;
            bool previous=CampaignState.SuppressCheckpointWrites;
            CampaignState.SuppressCheckpointWrites=true;
            CampaignState.NewRun();
            CampaignState.SuppressCheckpointWrites=previous;
            LoadLevel(0);
        }
        void StartLesson()
        {
            Player.TakeHit(2,Player.Body.position,0);
            foreach(var f in Features) if(f.Plan.Kind==FeatureKind.Ward) f.AwakenWard();
            lessonStar=SpriteObject("Estrella",AscentIcons.Star,new Vector2(26.5f,13.5f),13);
            WorldLabel("COMBATE",new Vector2(18.5f,18.6f),.8f);
            WorldLabel("SALIDA",new Vector2(18.5f,26),.75f);
            Toast("Lee los carteles con E. Practica a tu ritmo.\nEsc y Volver al menú para salir en cualquier momento.",5);
        }
        void PracticeUpdate()
        {
            if(lessonStar!=null && Vector2.Distance(Player.Body.position,lessonStar.transform.position)<.85f)
            {
                Player.StarBoost();
                Destroy(lessonStar);
                Toast("Velocidad extra durante tres segundos y esquiva lista.");
            }
            if(!EncounterAlive("spar") && !EncounterAlive("archivo") && Time.time>dangerUntil)
                Audio.SetMusic(Exploration);
        }
        public void Summon()
        {
            if(EncounterAlive("spar")) return;
            var plan=new EnemyPlan(18,21,false,Vector2.zero,"spar"){Role=(EnemyRole)(opponent++%4)};
            var enemy=new GameObject("Rival").AddComponent<ShadowActor>();
            enemy.transform.position=LevelDesign.Center(plan.Cell);
            enemy.Configure(this,plan);
            Enemies.Add(enemy);
            Player.Heal(6);
            if(!HasGlyph)
            {
                glyph=SpriteObject("Hielo",assets.Sprite("Item_Dimond"),new Vector2(21.5f,20.5f),14);
                glyph.transform.localScale=Vector3.one*1.8f;
            }
            AlertCombat();
        }
        void PracticeReward()
        {
            if(Released("spar")) return;
            released.Add("spar");
            var reward=new GameObject("Cristal de práctica").AddComponent<DungeonFeature>();
            reward.transform.position=new Vector2(18.5f,20.5f);
            reward.Initialize(this,new FeaturePlan(FeatureKind.Crystal,18,20,"spar"));
            Features.Add(reward);
            reward.Reveal();
            Toast("Recoge el cristal. La palanca invoca otro tipo de rival.");
        }
    }
}
