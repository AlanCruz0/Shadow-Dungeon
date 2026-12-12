using System;
using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    // Edvard Grieg, Peer Gynt I, op. 46, IV. Peters plate 7188, Leipzig, 1888.
    // Loop of the opening theme arranged for pulse, triangle bass and noise.
    static class MountainKing
    {
        static readonly int[] Theme = {
            47,49,50,52,54,50,54,0, 53,49,53,0,52,48,52,0,
            47,49,50,52,54,50,54,59,57,54,50,54,57,0,0,0,
            47,49,50,52,54,50,54,0, 53,49,53,0,52,48,52,0,
            47,49,50,52,54,50,54,59,58,56,58,56,58,0,0,0
        };
        const int Rate=24000;
        public static AudioClip Render()
        {
            int[] steps={5400,5000,4500,4000};
            var samples=new float[Theme.Length*18900];
            int index=0;
            var noise=new System.Random(46);
            for (int part=0;part<steps.Length;part++)
            {
                int length=steps[part];
                for (int i=0;i<Theme.Length;i++)
                {
                    double frequency=440*Math.Pow(2,(Theme[i]+12-69)/12.0);
                    double bass=i%32>=24?92.499:61.735;
                    for (int k=0;k<length;k++)
                    {
                        double t=k/(double)Rate;
                        double envelope=Math.Min(1,k/60.0)*Math.Min(1,(length-k)/200.0);
                        double phase=t*frequency;
                        double pulse=Math.Sin(phase*2*Math.PI)+.26*Math.Sin(phase*6*Math.PI);
                        double lead=Theme[i]==0?0:.28*pulse*Math.Exp(-7*t);
                        if (part>=2 && Theme[i]>0) lead+=.09*Math.Sin(phase*4*Math.PI)*Math.Exp(-4*t);
                        double low=.19*Math.Asin(Math.Sin(2*Math.PI*bass*t))*Math.Exp(-6*t);
                        double kick=i%4==0?.36*Math.Sin(2*Math.PI*(95-180*t)*t)*Math.Exp(-19*t):0;
                        double tick=(noise.NextDouble()-.5)*(i%4==2?.42:.16)*Math.Exp(-45*t);
                        samples[index++]=(float)((lead+low+kick+tick)*envelope);
                    }
                }
            }
            var clip=AudioClip.Create("Grieg · El rey de la montaña",samples.Length,1,Rate,false);
            clip.SetData(samples,0);
            return clip;
        }
    }
}
