#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // Sample the same stroke by geometric path fraction at multiple poll
    // rates. Vary the lift's phase in the frame independently of its speed.
    bool PathProbe(){
        if(scenario!="arcprobe"&&scenario!="arctest")return false;
        if(frame<5)return true;
        bool enforce=scenario=="arctest";
        int total=0,wobble=0,dropped=0,drift=0,changed=0;
        float maxArmed=0,maxRelaxed=0,maxSpread=0,maxDrop=0,maxRoll=0;
        var g=new Flick();
        using(var log=new StreamWriter(Path.Combine(qaDir,"arcs.csv"))){
            log.WriteLine("Hz,case,seconds,side,phase,kick,end,hold,postNoise,rollAngleAfter,rollAngleNow,velocity,power");
            foreach(int hz in new[]{15,20,24,30,45,50,60,90,120,144})
            foreach(int side in new[]{-1,1})
            for(int shape=0;shape<4;shape++){
                float a=180,b=-180;
                foreach(float seconds in new[]{.155f,.21f,.26f,.31f,.36f,.51f,.62f})
                for(int i=0;i<8;i++){
                    float phase=i/(8f*hz);
                    Vector2 Position(float u){
                        float horizontal=shape==0?92*u*u*u-81*u:
                            shape==1?71*u*u*u:
                            shape==2?83*u*u-30*u:64*u;
                        return new Vector2(265+side*horizontal,841-208*u);
                    }
                    g.Begin(Position(0),0);
                    float finish=0;
                    for(int f=1;f<=CeilToInt(seconds*hz)+1;f++){
                        float t=(float)f/hz-phase;
                        g.Move(Position(Clamp01(t/seconds)),t,t>=seconds);
                        if(t>=seconds){finish=t;break;}
                    }
                    Check03(g.Valid,"arc input invalid");
                    float now=Kick.Aim(g.Vector)*side,roll=g.RollTurn*side;
                    float speed=g.Pace,power=g.Vector.magnitude;
                    float likely=g.RollAxis*side+roll;
                    if(shape==3&&Abs(g.Turn)>.02f)wobble++;
                    a=Min(a,now);b=Max(b,now);
                    var end=Position(1);
                    for(int r=1;r<=CeilToInt(.35f*hz);r++)
                        g.Move(end,finish+r/(float)hz);
                    float after=Kick.Aim(g.Vector)*side;
                    if(Abs(after-now)>.05f)drift++;
                    if(g.Pace>290)dropped++;
                    maxDrop=Max(maxDrop,Abs(after-now));
                    // A one or two pixel position wobble when the resting thumb lifts.
                    g.Move(end+new Vector2(1.25f*side,-1.75f),finish+.45f,true);
                    float noisy=Kick.Aim(g.Vector)*side,afterRoll=g.RollTurn*side;
                    if(Abs(noisy-now)>3)changed++;
                    maxArmed=Max(maxArmed,Abs(now-likely));
                    maxRelaxed=Max(maxRelaxed,Abs(noisy-now));
                    maxRoll=Max(maxRoll,Abs(afterRoll-roll));
                    log.WriteLine($"{hz},{shape},{seconds},{side},{i},{now:F4},{likely:F4},{after:F4},{noisy:F4},{afterRoll:F4},{roll:F4},{speed:F2},{power:F2}");
                    total++;
                }
                maxSpread=Max(maxSpread,b-a);
            }
        }
        Debug.Log($"KB08 ARCPATH samples={total} spread={maxSpread:F2} pathDelta={maxArmed:F2} holdDrift={drift} maxHold={maxDrop:F2} lift3deg={changed} maxNoise={maxRelaxed:F2} spinNoise={maxRoll:F2} straightNoise={wobble} stale={dropped}");
        Check03(total==4480&&wobble==0&&dropped==0,"reference path incomplete");
        if(enforce)Check03(drift==0&&changed==0&&maxRoll<3&&maxSpread<2.5f,"cross-rate gesture inconsistency");
        Finish03();return true;
    }
}
}
#endif
