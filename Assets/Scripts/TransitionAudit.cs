#if UNITY_EDITOR
using System;
using System.Text;
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    static void TransitionAudit(StringBuilder log){
        void Assert(bool ok,string what){if(!ok)throw new System.Exception("KB16: "+what);}
        Kick Input(int dx,int dy,int hz,int side,int pause=0){
            var f=new Flick();
            int n=hz/5;
            var anchor=new Vector2(270,846);
            f.Begin(anchor,0);
            for(int j=1;j<=n+pause;j++)f.Move(anchor+new Vector2(dx,-dy)*(Min(1,j/(float)n)/.9f),j/(float)hz,j==n+pause);
            return Kick.Solve(0,f.Vector,f.Seconds,0,1,side,bend:f.Turn);
        }
        int modeChanges=0,verdictChanges=0,pairs=0;
        float worst=0,maxLaunch=0;
        foreach(int hz in new[]{30,60,120})foreach(int x in new[]{0,20,40,50,60,68,75,80})foreach(int s in new[]{-1,1}){
            int y=FloorToInt(Sqrt(Pow(136*.9f,2)-x*x));
            var a=Input(x,y,hz,s);var b=Input(x,y+1,hz,s);
            pairs++;if(a.result!=b.result)verdictChanges++;
            if(a.low!=b.low)modeChanges++;
            worst=Max(worst,Abs(a.distance-b.distance));
            if(hz==60&&s==-1&&(x==0||x==68))log.AppendLine($"edge {x},{y}: {a.result} {a.distance:F3} -> {b.result} {b.distance:F3}");
        }
        log.AppendLine($"old boundary {pairs} pairs, outcomes changed={verdictChanges} physical modes changed={modeChanges} max delta={worst:F4}m");
        Assert(modeChanges==0&&worst<.4f&&verdictChanges==0,"sudden stop or lift near 136");
        foreach(float heading in new[]{0,33.8f,44.95f,-34}){
            foreach(float ms in new[]{0,74,158}){
                float last=0;
                for(int n=120;n<=178;n++){
                    var k=Kick.Solve(ms/1000,Kick.Ray(heading)*n,.2f,0,1,-1);
                    if(n!=120)maxLaunch=Max(maxLaunch,Abs(k.carry-last));
                    last=k.carry;
                }
            }
        }
        log.AppendLine($"continuous launch: len 120..178, peak adjacent carry gap {maxLaunch:F4}m");
        Assert(maxLaunch<2.2f,"launch discontinuity");
        int crossings=0,abrupt=0;
        foreach(int side in new[]{-1,0,1})foreach(int lv in new[]{1,10})
        foreach(int ms in new[]{-180,-135,-115,-105,-90,-50,0,50,90,105,115,135,180})
        for(int heading=-45;heading<=45;heading++){
            Kick prev=default;
            for(int len=120;len<=178;len++){
                var k=Kick.Solve(.001f*ms,Kick.Ray(heading)*len,.20f,0,lv,side);
                if(len>120){
                    crossings++;
                    if(prev.Ground&&Kick.Value(k.result)>=2||k.Ground&&Kick.Value(prev.result)>=2){
                        if(abrupt++<3)log.AppendLine($"jump lv={lv} shift={side} ms={ms} angle={heading} len={len} {prev.result}->{k.result}");
                    }
                }
                if(side==-1&&heading==0&&ms==0&&lv==1&&k.result!=prev.result)
                    log.AppendLine($"straight len={len} {k.result} travel={k.distance:F3} carry={k.carry:F3}");
                prev=k;
            }
        }
        log.AppendLine($"infield sweep: {crossings} adjacent pairs, direct ground out to extra base switches={abrupt}");
        Assert(abrupt==0,"ground out to extra base");
        int near39=0,weak=0,fast=0;
        foreach(int n in new[]{155,156,162,168,180,210,238})
        for(int t=50;t<=156;t++)
        foreach(float angle in new[]{0,8,17,22,34,-34})
        foreach(int step in new[]{0,6}){
            var k=Kick.Solve(t*.001f,Kick.Ray(angle)*n,.20f,0,step==0?1:10,-1,step*1.25f,0,step);
            if(k.carry>=38&&k.carry<=40)near39++;
            if(k.distance>=55)fast++;
            if(k.distance<55){
                weak++;
                Assert(Kick.Value(k.result)<2,"extra base for short carry");
            }
        }
        Assert(near39>0&&weak>0&&fast>0,"missing weak drive probes");
        log.AppendLine($"weak drives: 38..40 m carry={near39} short stops={weak} extra bases below 55 m=0 deep={fast}");
        float worstTrained=0,latest=0;
        int landings=0;
        foreach(int level in new[]{6,10})
        foreach(float aim in new[]{0,-22}){
            for(int px=120;px<=152;px++){
                var k=Kick.Solve(.05f,Kick.Ray(aim)*(px/.9f),.20f,aim==0?0:-.7f,level,-1,2.5f,.008f,2,2);
                if(px>120)worstTrained=Max(worstTrained,Abs(k.carry-latest));
                latest=k.carry;
                if(k.firstBounce<=0)continue;
                landings++;
                Assert(k.controlled&&!k.Homer&&Kick.Value(k.result)>0&&k.firstBounce<1
                    &&Abs(k.Elevation(k.firstBounce))<.01f&&Abs(k.Elevation(1))<.01f
                    &&Abs(Vector2.Distance(Kick.Home,k.landing)-k.distance*10)<.1f,"invalid skip");
            }
        }
        log.AppendLine($"trained boundary: max adjacent carry delta={worstTrained:F4}m, controlled skips={landings}");
        Assert(landings>0&&worstTrained<3.6f,"trained carry jump");
        foreach(int frames in new[]{0,3,4,5,6,11}){
            var k=Input(0,207,60,-1,frames);
            log.AppendLine($"hold {frames}/60: {k.distance:F2}m {k.result}");
            if(frames<=4)Assert(k.Homer,"early speed loss");
            if(frames==11)Assert(!k.Homer,"stale speed");
        }
        int foul=0;
        foreach(float heading in new[]{0,-45f,45f,46f,-46f})foreach(float offset in new[]{-.211f,-.210f,-.209f,.209f,.210f,.211f}){
            var k=Kick.Solve(offset,Kick.Ray(heading)*220,.20f,0,1,-1);
            Assert((k.result==Result.Foul)==(Abs(heading)>45||Abs(offset)>.21f),"foul threshold");
            if(k.result==Result.Foul){
                Assert(k.TimingFoul==(Abs(heading)<=45),"foul direction");
                Assert(FoulAdvice(k).Contains(Abs(heading)>45?"가운데":offset<0?"늦게":"일찍"),"wrong advice");
                foul++;
            }
        }
        Assert(ReadOpponent(8)=="오른쪽 선호"&&ReadOpponent(5)=="강한 킥","batting order");
        log.AppendLine($"timing and direction 30 cases, {foul} foul messages checked");
        void Proof(float ms,int p,int t,int badge,bool? recent,string expected){
            var stats=new RecordBook{force=p,touch=t,equipped=badge,homers=5,badges=badge==0?0:8};
            var d=new DriveSample{timing=.001f*ms,delta=Vector2.down*230,seconds=.2f,shade=-1};
            var k=ReplayDrive(d,1,stats,0);d.old=k.distance;
            string text=HomeRunCause(d,1,stats,recent,0,0);
            log.AppendLine($"growth {ms}ms {k.distance:F3} {text}");
            Assert(k.Homer&&text==expected,"growth: "+text);
        }
        Proof(46,1,0,0,true,"장타 훈련  ·  2루타 → 홈런");
        Proof(48,0,1,0,false,"정확도 훈련  ·  2루타 → 홈런");
        Proof(53,1,0,4,true,"장타 훈련 + 홈런왕 칭호");
        Proof(0,1,0,4,true,"");
        Assert(Input(58,86,60,-1).result==Result.Single,"short control");
        Assert(Abs(Input(0,207,60,-1).distance-93)<.01f,"power control");
        Debug.Log("KB16 TRANSITION PASS");
    }
}
}
#endif
