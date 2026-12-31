#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // Let the real scorekeeper reach the last automatic action, then remove the
    // broadcast window entirely. Reload from disk, not from the in-memory book.
    void LastOutTest(){
        int count=0,walkoffs=0,skips=0,checks=0,absent=0;
        string saved=Path.Combine(qaDir,"Player02");
        muted=true;
        for(int id=0;id<280&&count<24;id++){
            Begin(false);m=new Match(76001+id);
            int oldRevision=book.revision,total=book.games;
            int budget=420;
            while(!m.Done&&--budget>0){
                if(m.Mine){
                    m.Play(id%3==0?Result.HomeRun:Result.GroundOut);
                    if(m.Done)break;
                }else {
                    if(m.Inning==9&&(count%4==1)){Tap(143,Bottom-80);if(m.Done)skips++;}
                    else AutoStep();
                    if(!m.Done&&phase==Phase.Ready)Go(Phase.Auto);
                }
            }
            Check03(budget>0,"inning guard");
            if(!m.Done||m.LastTop&&m.LastOrder==4)continue;
            if(m.LastRuns>0&&!m.LastTop)walkoffs++;
            int expected=45+m.Hits*13+m.HR*17+m.RBI*5+(m.Away>m.Home?20:0);
            int xp=points;
            // No more Update calls before losing focus, including on a walk-off.
            OnApplicationPause(true);
            var disk=new BookStore(saved).Read();
            bool okay=awarded&&book.games==total+1&&book.revision==oldRevision+1&&gain==expected&&
                disk!=null&&disk.games==book.games&&disk.xp==xp&&disk.revision==book.revision;
            if(!okay)absent++;
            if(count<2||!okay)Debug.Log($"KB05 FINALFRAME {id} score={m.Away}-{m.Home} end={phase} ok={okay} before={oldRevision} disk={disk?.revision}");
            OnApplicationPause(false);if(paused)TogglePause();
            if(phase==Phase.Auto&&count%2==0&&okay){
                TogglePause();Tap(234,684);
                Check03(phase==Phase.Title,"pause exit");checks++;
            }else{
                Finish();Finish();
                Check03(phase==Phase.Final&&awarded&&book.revision==oldRevision+1,"duplicate settlement");
            }
            count++;
        }
        Debug.Log($"KB05 END samples={count} absent={absent} walkoffs={walkoffs} skips={skips} left={checks}");
        Check03(absent==0&&count==24&&skips>0&&checks>0,"missed settlement on app pause");
    }
    void AwardRetryTest(){
        Check03(isolatedProfile&&book.games==0,"fresh retry test");
        // Force the last regular pitch to be a computer walk-off using an
        // independently selected seed, without editing scores or saved state.
        int chosen=-1;
        for(int i=0;i<4000;i++){
            var game=new Match(4100+i);
            while(!game.Done){if(game.Mine)game.Play(Result.Single);else game.Auto();}
            if(game.LastInning==9&&!game.LastTop&&game.LastRuns>0&&game.Home>game.Away){
                chosen=4100+i;break;
            }
        }
        Check03(chosen!=-1,"no walkoff fixture");
        string obstruction=Path.Combine(qaDir,"file-not-directory");
        File.WriteAllText(obstruction,"IO failure fixture");
        var actual=store;
        store=new BookStore(obstruction);
        muted=true;Begin(false);
        m=new Match(chosen);
        while(!m.Done){
            if(m.Mine)m.Play(Result.Single);else AutoStep();
        }
        int paid=book.xp;
        Check03(phase==Phase.Auto&&pendingSave&&awarded&&book.revision==0&&book.games==1&&paid>0,"missing unsaved award");
        Finish();Finish();Settle(false);
        Check03(pendingSave&&phase==Phase.Final&&book.games==1&&book.revision==0&&points==paid,"repeated payout during fault");
        store=actual;
        OnApplicationPause(true);OnApplicationPause(false);
        RetrySave();Finish();Settle(false);
        var disk=new BookStore(Path.Combine(qaDir,"Player02")).Read();
        Check03(!pendingSave&&disk!=null&&disk.revision==1&&disk.games==1&&disk.xp==paid&&disk.Bank==1,"retry not exact");
        Debug.Log($"KB05 WALKOFF seed={chosen} score={m.Away}-{m.Home} xp={paid} games={disk?.games} bank={disk?.Bank} revision={disk?.revision}");
    }
    void AimCheck(){
        int drifts=0,cases=0;
        foreach(int side in new[]{-1,1})
        for(int a=0;a<=45;a++)for(int dt=-120;dt<=120;dt+=10){
            var d=Kick.Ray(a*side)*220;
            var k=Kick.Solve(dt*.001f,d,.204f,0,1);
            if(Abs(k.angle-a*side)>.001f)drifts++;
            cases++;
        }
        Begin(false,1);book.badges|=2;book.equipped=2;
        Touch(new Vector2(270,readyY+93),0);
        var line=Kick.Ray(34)*112;
        clock+=.19f;age=point+.060f;
        Touch(start+line,1);
        // LastOutTest completed at least 24 games, so the placement title is tier III.
        Check03(book.games>=24&&book.Grade(false,2)==3&&book.touch==0,"placement tier fixture");
        Check03(TargetLow&&Abs(PerfectWindow(TargetLow)-.076f)<.0001f,"wrong ring on placement bonus");
        Touch(start+line,2);
        Check03(kick.placed&&kick.result==Result.Single&&Abs(kick.error)<PerfectWindow(kick.placed),"target judgement differs");
        Debug.Log($"KB05 AIM tested={cases} drift={drifts}");
        Check03(drifts==0,"direction differs from swipe");
        // Compare the actual range and the v0.4 candidate before changing
        // the gold cue. All cases use a square, full-length, fast gesture.
        int before=0,after=0,senior=0,trained=0,assured=0,misses=0;
        for(int i=-150;i<=150;i++){
            float ms=.001f*i;
            float raw=InverseLerp(.013f,.175f,Abs(ms));
            if(93*(1-.83f*SmoothStep(0,1,raw))>=90)before++;
            var aim=new Vector2(0,-221);
            if(Kick.FlightAt(ms,aim,.185f,0,1,0,0,0).Homer)after++;
            if(Kick.FlightAt(ms,aim,.185f,0,10,0,0,0).Homer)senior++;
            if(Kick.FlightAt(ms,aim,.185f,0,10,0,7.5f,.024f).Homer)trained++;
        }
        foreach(float row in driveLine)foreach(int steps in new[]{0,1,4,6})
        for(int i=-44-steps*4;i<=44+steps*4;i++){
            var k=Kick.FlightAt(.001f*i,Kick.Ray(row*30)*221,.185f,row,1,0,0,.004f*steps);
            if(!k.Homer)misses++;
            assured++;
        }
        Check03(after==89&&before<after&&after<senior&&senior<trained&&trained<241&&misses==0,"gold cue mismatch");
        Debug.Log($"KB05 RELEASE fullStroke 1ms old={before} new={after} level10={senior} trained={trained} matched={assured} missed={misses}");
    }
}
}
#endif
