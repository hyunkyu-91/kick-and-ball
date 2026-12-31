#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // A stationary thumb is never pixel perfect. The end is sampled on
    // every update, not just one single jitter on a quiet lift.
    bool SettledTest(){
        if(scenario!="rest"&&scenario!="restprobe")return false;
        if(frame<4)return true;
        var r=new System.Random(701530);
        float Step()=>((float)r.NextDouble()*2-1)*1.45f;
        var a=new Flick();
        int starts=0,flips=0,lean=0,stale=0,tap=0,mid=0,changed=0,maxProblem=0,recovered=0;
        float most=0,peak=0,axis=0;
        using(var log=new StreamWriter(Path.Combine(qaDir,"rest.csv"))){
            log.WriteLine("rate,size,side,shape,trials,class,angleErr,service,pace");
            foreach(int hz in new[]{15,20,24,30,45,50,60,90,120,144})
            foreach(float size in new[]{103,135,137,182,223})
            foreach(int side in new[]{-1,1})
            for(int shape=0;shape<3;shape++){
                int stageFlips=0,plate=0;
                float d=0,speed=0;
                for(int k=0;k<8;k++){
                    Vector2 from=new Vector2(270,780),ray=Kick.Ray(side*17);
                    Vector2 Position(float t)=>from+size*(ray*t+Vector2.right*(side*(shape==0?0:shape==1?-.31f:.46f)*t*(1-t)));
                    float step=1f/hz;
                    int beats=Max(3,CeilToInt((.15f+k*.022f)*hz));
                    a.Begin(from,0);
                    for(int i=1;i<=beats;i++)a.Move(Position(i/(float)beats),step*i);
                    float initial=Kick.Aim(a.Vector);
                    bool soft=a.Vector.magnitude<Kick.CutLimit;
                    var target=Delivery.From(a,1,0,0);
                    int hold=CeilToInt(.33f*hz);
                    bool shifted=false;
                    for(int i=1;i<=hold;i++){
                        Vector2 p=Position(1)+new Vector2(Step(),Step());
                        a.Move(p,(beats+i)*step,i==hold);
                        if((a.Vector.magnitude<Kick.CutLimit)!=soft)shifted=true;
                    }
                    if(shifted)mid++;
                    if((a.Vector.magnitude<Kick.CutLimit)!=soft)stageFlips++;
                    var after=Delivery.From(a,1,0,0);
                    if(after.Legal!=target.Legal)plate++;
                    float err=Abs(DeltaAngle(Kick.Aim(a.Vector),initial));
                    d=Max(d,err);axis=Max(axis,Abs(after.Target-target.Target));
                    speed=Max(speed,a.Pace);
                    if(err>1.5f)lean++;
                    if(a.Pace>290)stale++;
                    if(!a.Valid)tap++;
                    // Resume forward motion, then let go. No previous stroke can survive a rollback.
                    a.Move(Position(1)+new Vector2(side*8,-8),step*(beats+hold+1));
                    if(a.Vector.magnitude>size+4)changed++;
                    a.Move(from,step*(beats+hold+2),true);
                    if(!a.Valid&&a.Withdrawn)recovered++;
                    starts++;
                }
                log.WriteLine($"{hz},{size},{side},{shape},8,{stageFlips},{d:F3},{plate},{speed:F1}");
                flips+=stageFlips;maxProblem+=plate;most=Max(most,d);peak=Max(peak,speed);
            }
        }
        Debug.Log($"KB08 REST n={starts} flicker={mid} classChange={flips} angle1.5={lean} max={most:F3} rollChange={maxProblem} drift={axis:F4} maxPace={peak:F1} stale={stale} lost={tap} adjusted={changed} returns={recovered}");
        Check03(starts==2400&&tap==0&&stale==0&&changed==starts&&recovered==starts,"hold/correct/withdraw");
        if(scenario=="rest"){
            Check03(mid==0&&flips==0&&lean==0&&maxProblem==0,"resting thumb unstable");
            int moves=0,seen=0;
            float drift=0;
            foreach(int h in new[]{15,24,30,60,90,120,144})
            foreach(int side in new[]{-1,1})
            foreach(float delta in new[]{.27f,.52f,1.2f,2.1f,2.8f,4.8f}){
                var origin=new Vector2(270,840);
                a.Begin(origin,0);
                var p=origin+new Vector2(0,-124);
                a.Move(p,.18f);
                int steps=CeilToInt(34/delta);
                for(int i=1;i<=steps;i++){
                    p+=new Vector2(delta*side*.84f,-delta);
                    a.Move(p,.18f+i/(float)h);
                    drift=Max(drift,Abs(a.RollAxis-Kick.Aim(p-origin)));
                }
                moves++;
                if(a.Valid&&a.Vector.magnitude>141&&a.RollAxis*side>7)seen++;
            }
            Debug.Log($"KB08 SLOW accepted={seen}/{moves} largestLag={drift:F3}");
            Check03(seen==moves&&drift<1.5f,"slow correction blocked");
        }
        Finish03();return true;
    }
}
}
#endif
