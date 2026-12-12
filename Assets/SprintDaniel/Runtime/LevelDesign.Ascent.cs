using System.Collections.Generic;
using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    public sealed partial class LevelDesign
    {
        public readonly List<RoomPlan> Trials = new List<RoomPlan>();
        public const int TrialCount = 5;
        public static readonly Vector2Int Refuge = new Vector2Int(37,129);

        void BuildAscent()
        {
            int x = Index == 0 ? 86 : Index == 1 ? 61 : 37;
            int start = Index == 0 ? 63 : Index == 1 ? 84 : 45;
            string[] names = {
                "Guardia de las raíces", "Lumbre errante", "Patio del herrero", "Las tres linternas", "Vigilia de bronce",
                "Puente del olvido", "Pozo de los ecos", "Cauce helado", "Los cuatro vientos", "Guardia del campanario",
                "Pórtico lunar", "Coro de las estrellas", "La corona solar", "Eclipse de ceniza", "Vigilia del alba"
            };
            if (Index == 1)
            {
                // Each side passage has its own temporary gate, independent of the puzzle doors.
                F(FeatureKind.Door,27,27,"relicario",1);
                F(FeatureKind.Door,35,20,"relicario");
                F(FeatureKind.Door,35,36,"relicario");
                F(FeatureKind.Door,45,27,"relicario",2);
                F(FeatureKind.Door,48,27,"ambush",2);
                F(FeatureKind.Door,65,27,"ambush",2);
                F(FeatureKind.Door,60,81,"fragments",0);
            }
            if (Index == 2)
            {
                F(FeatureKind.Door,79,30,"observatory",1);
                F(FeatureKind.Door,88,39,"observatory");
                F(FeatureKind.Door,36,43,"temple");
            }
            Passage(x-1,start-8,x-1,start,3);
            for (int i = 0; i < TrialCount; i++)
            {
                int y = start + 17*i;
                int shift = (i%2 == 0 ? 1 : -1) * (Index == 0 ? -2 : 2);
                int width = i%2 == 0 ? 17 : 15;
                int left = x - width/2 + shift;
                Room(names[Index*TrialCount+i],left,y,width,13);
                Trials.Add(Rooms[Rooms.Count-1]);
                Passage(x-1,y+12,x-1,y+17,3);
                F(FeatureKind.Door,x-1,y-1,"in"+i);
                F(FeatureKind.Door,x-1,y+14,"out"+i);
                P(left+1,y+6,"Env_Altar");
                P(left+width-2,y+6,"Env_Altar");
                P(x-2,y+11,"Prop_Candles");
                P(x+2,y+11,"Prop_Candles");
                if (i%2 == 1)
                {
                    Solid(left+4,y+5,1,3);
                    Solid(left+width-5,y+5,1,3);
                }
                if (i>=2)
                {
                    F(FeatureKind.FlameJet,left+5,y+4,value:Index);
                    F(FeatureKind.FlameJet,left+width-6,y+8,value:Index+2);
                }
            }
            int top = start+TrialCount*17;
            if (Index < 2)
            {
                Room(Index==0?"Escalera de cobre":"Escalera de cristal",x-5,top,11,7);
                Features.Find(f=>f.Kind==FeatureKind.Exit).Cell=new Vector2Int(x,top+4);
                P(x-3,top+4,"Prop_Candles");
                P(x+3,top+4,"Prop_Candles");
            }
            else
            {
                Passage(36,126,36,135,3);
                Room("Descanso del guardián",33,127,9,5);
                Passage(41,150,41,160,3);
                F(FeatureKind.Door,41,152,"dawn");
                Room("Santuario de la cumbre",34,160,17,13);
                F(FeatureKind.Exit,42,169,"dawn");
                for (int i=0;i<4;i++)
                {
                    P(38,162+i*3,"Prop_Candles");
                    P(46,162+i*3,"Prop_Candles");
                }
            }
        }
    }
}
