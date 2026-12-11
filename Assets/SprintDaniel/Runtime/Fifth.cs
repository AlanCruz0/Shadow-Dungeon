using System;
using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    // Beethoven, Symphony No. 5, op. 67, I. Opening motives, Breitkopf & Härtel (1809).
    // Octave doubling, tremolo bass and percussion for two battle intensities.
    static class Fifth
    {
        const int Rate=24000;
        static readonly int[] Motif={
            0,67,67,67,63,-1,-1,-1,-1,-1,-1,-1,
            0,65,65,65,62,-1,-1,-1,-1,-1,-1,-1,
            0,67,67,67,63,68,68,68,67,75,75,75,72,-1,-1,-1,
            0,67,67,67,62,65,65,65,63,72,72,72,60,-1,-1,-1
        };
        public static AudioClip Render(bool intense)
        {
            const int step=4200;
            var buffer=new float[step*Motif.Length*2];
            var noise=new System.Random(67);
            double phase=0;
            for(int i=0;i<buffer.Length;i++)
            {
                int beat=i/step;
                int note=Motif[beat%Motif.Length];
                if(note==0) continue;
                int k=i%step;
                if(k==0 && note>0) phase=0;
                int j=beat%Motif.Length;
                while(Motif[j]<0) j--;
                double hz=440*Math.Pow(2,(Motif[j]-69)/12.0);
                phase+=2*Math.PI*hz/Rate;
                double t=k/(double)Rate;
                double env=Math.Min(1,k/90.0)*Math.Min(1,(step-k)/320.0);
                double strings=.18*Math.Sin(phase)+.09*Math.Sin(phase*2)+.06*Math.Sin(phase*3);
                double bass=.21*Math.Sin(phase*.25)+.13*Math.Sin(phase*.5);
                double drums=.35*Math.Sin(2*Math.PI*(112-285*t)*t)*Math.Exp(-19*t);
                if(beat%4==2) drums+=(noise.NextDouble()-.5)*.45*Math.Exp(-29*t);
                if(intense || beat>=Motif.Length) strings+=.11*Math.Sin(phase*1.005)+.08*Math.Sin(phase*4);
                buffer[i]=(float)(env*(strings*(note<0?.68:1)+bass+(beat%2==0 || intense?drums:0)));
            }
            var clip=AudioClip.Create("Beethoven · Quinta",buffer.Length,1,Rate,false);
            clip.SetData(buffer,0);
            return clip;
        }
    }
}
