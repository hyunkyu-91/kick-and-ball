#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // Measure active motion separately from the held-thumb test. Noise here
    // moves both the path and the release, and is in 540-wide canvas units.
    bool MovingTest(){
        if(scenario!="moves"&&scenario!="moveprobe")return false;
        if(frame<5)return true;
        var fx=new Flick();
        var none=new Flick();
        var rng=new System.Random(70384);
        int n=0,badSoft=0,badDrive=0,badSign=0,fair=0,rollSwap=0;
        float[] error=new float[25000];
        float Error(int r)=>(float)((rng.NextDouble()*2-1)*r);
        using(var file=new StreamWriter(Path.Combine(qaDir,"motion.csv"))){
            file.WriteLine("hz,range,noise,shape,span,n,flip,kick95,kickMax,zoneChange,foulChange,spinChange");
            foreach(int hz in new[]{15,20,24,30,45,50,60,90,120,144})
            foreach(int length in new[]{86,110,131,140,166,216})
            foreach(int fuzz in new[]{0,2})
            for(int shape=0;shape<3;shape++)
            foreach(float span in new[]{.125f,.18f,.26f,.43f}){
                int size=0,flip=0,zone=0,changed=0,switched=0;
                foreach(int side in new[]{-1,1})for(int offset=0;offset<8;offset++){
                    Vector2 Pos(float u){
                        float x=shape==0?.26f*u:shape==1?.422f*u*u*u-.36f*u:.328f*u*u;
                        return new Vector2(250+length*side*x,836-u*length);
                    }
                    fx.Begin(Pos(0),0);none.Begin(Pos(0),0);
                    for(int i=1;i<=CeilToInt(hz*span)+1;i++){
                        float t=(i-offset*.125f)/hz;
                        var p=Pos(Min(1,t/span));bool end=t>=span;
                        var v=new Vector2(Error(fuzz),Error(fuzz));
                        fx.Move(p+v,t,end);none.Move(p,t,end);
                        if(end)break;
                    }
                    Check03(fx.Valid&&none.Valid,"forward lost "+shape+" "+length);
                    float a=Kick.Aim(fx.Vector),b=Kick.Aim(none.Vector);
                    error[n+size]=Abs(DeltaAngle(a,b));
                    if(a*side<=0)flip++;
                    if((fx.Vector.magnitude<Kick.CutLimit)!=(none.Vector.magnitude<Kick.CutLimit))zone++;
                    if((Abs(a)>45)!=(Abs(b)>45))changed++;
                    if(Delivery.From(fx,1,0,0).Legal!=Delivery.From(none,1,0,0).Legal)switched++;
                    size++;
                }
                Array.Sort(error,n,size);
                file.WriteLine(FormattableString.Invariant($"{hz},{length},{fuzz},{shape},{span:F3},{size},{flip},{error[n+FloorToInt(.95f*(size-1))]:F3},{error[n+size-1]:F3},{zone},{changed},{switched}"));
                if(fuzz==0)Check03(error[n+size-1]==0,"identical data disagreement");
                badSign+=flip;rollSwap+=switched;fair+=changed;n+=size;
            }
        }
        int steady=0;
        foreach(float angle in new[]{-42,-32,-17,0,17,32,42})
        foreach(float length in new[]{95,122,130,134,135,135.7f,136.3f,137,140,146,163,225})
        foreach(int hz in new[]{15,20,24,30,45,50,60,90,120,144})
        foreach(float duration in new[]{.067f,.095f,.113f,.156f,.22f,.36f}){
            fx.Begin(Vector2.zero,0);
            for(int j=1;j<=CeilToInt(hz*duration);j++){
                float t=j/(float)hz;
                fx.Move(Kick.Ray(angle)*(length*Clamp01(t/duration)),t,t>=duration);
            }
            if(!fx.Valid||length<Kick.CutLimit&&fx.Vector.magnitude>=Kick.CutLimit)badSoft++;
            if(length>Kick.CutLimit&&fx.Vector.magnitude<Kick.CutLimit)badDrive++;
            steady++;
        }
        Array.Sort(error,0,n);
        Debug.Log($"KB08 MOVE count={n} direction={badSign} foul={fair} changedRollZone={rollSwap} delta95={error[FloorToInt(.95f*(n-1))]:F2} max={error[n-1]:F2} cleanSteps={steady} raised={badSoft} lowered={badDrive}");
        Check03(steady==5040&&badSoft==0&&badDrive==0&&n==23040,"straight kick length threshold");
        if(scenario=="moves")Check03(badSign==0&&fair==0,"active motion deflection");
        Finish03();return true;
    }
}
}
#endif
