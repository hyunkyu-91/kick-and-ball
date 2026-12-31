#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    void HookCases(){
        int outsideCount=0,heldOutside=0;
        int oldIn=0,newIn=0,samples=0,backward=0;
        float least=5,most=0,saved=0;
        int[] rates={15,20,24,30,45,50,60,90,120,144};
        using(var w=new StreamWriter(Path.Combine(qaDir,"hooks.csv"))){
            w.WriteLine("rate,duration,side,releasePhase,legacy,newTarget,newSpeed,afterHold");
            foreach(int hz in rates)foreach(int side in new[]{1,-1})foreach(float seconds in new[]{.18f,.215f,.269f,.33f,.51f})
            for(int n=0;n<8;n++){
                float t0=n*.125f/hz;
                var path=new Flick();
                Vector2 Curve(float z)=>new Vector2(262+side*(97*z*z*z-82*z),808-208*z);
                path.Begin(Curve(0),0);
                for(int j=1;j<hz*seconds+3;j++){
                    float t=j/(float)hz-t0;
                    path.Move(Curve(Clamp01(t/seconds)),t,t>=seconds);
                    if(t>=seconds)break;
                }
                var before=Delivery.Roll(path.RollAxis,path.TimeBasedTurn,path.Pace);
                var after=Delivery.From(path,1,0,0);
                if(before.Legal)oldIn++;
                if(after.Legal)newIn++;
                float target=side*after.Target;
                least=Min(target,least);most=Max(target,most);
                for(int j=1;j<=45;j++)path.Move(Curve(1),seconds+(j+1f)/hz,j==45);
                var hold=Delivery.From(path,1,0,0);
                saved=Max(Abs(after.Target-hold.Target),saved);
                w.WriteLine($"{hz},{seconds},{side},{n},{before.Target:F5},{after.Target:F5},{after.speed:F2},{hold.Target:F5}");
                samples++;
                // A second arc ends further to either side. This should
                // still miss the corridor, regardless of tempo or lift time.
                Vector2 Outside(float z)=>new Vector2(262+side*(128*z*z*z-83*z),808-208*z);
                path.Begin(Outside(0),0);
                for(int j=1;j<hz*seconds+3;j++){
                    float t=j/(float)hz-t0;
                    path.Move(Outside(Clamp01(t/seconds)),t,t>=seconds);
                    if(t>=seconds)break;
                }
                var away=Delivery.From(path,1,0,0);
                var stronger=Delivery.From(path,10,6,6);
                if(!away.Legal&&side*away.Target>1&&side*away.bend>.11f)outsideCount++;
                if(!stronger.Legal&&Abs(away.Target-stronger.Target)<.00001f)heldOutside++;
                w.WriteLine($"{hz},{seconds},{side},{n},wide,{away.Target:F5},{away.speed:F2},{stronger.Target:F5}");
            }
        }
        int steps=0;
        foreach(float d in new[]{.56f,.78f,.9f,1.11f,1.235f}){
            Vector2 former=Kick.Home;
            for(int i=0;i<=200;i++){
                var p=GroundRun((d+SlideAt)*i/200,d);steps++;
                if(p.x+1e-4f<former.x||p.y>former.y+.0001f)backward++;
                former=p;
            }
            Check03((former-(Kick.First+new Vector2(-EntryBack,49))).sqrMagnitude<.0001f,"jump at first");
        }
        Debug.Log($"KB06 CURVE N={samples} oldIn={oldIn} newIn={newIn} outside={outsideCount} outsideUpgraded={heldOutside} range={least:F4}..{most:F4} driftAfterHold={saved:F6} approach={steps} backwards={backward}");
        Check03(outsideCount==samples&&heldOutside==samples&&newIn==samples&&least>.51f&&most<=1&&saved<.0001f&&backward==0,"inconsistent late bend");
    }
}
}
#endif
