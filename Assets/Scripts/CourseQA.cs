#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    int lessonTest;
    void CourseTest(){
        if(phase==Phase.Title&&age>.61f){TapLobby(LobbyItem.Practice);return;}
        if(phase==Phase.Ready){
            if(lessonTest==0&&age>.42f){Tap(435,readyY+92);lessonTest++;Check03(course,"course entry");return;}
            if(lessonTest==5&&age>.43f){
                Check03(personalFewest==4&&attemptCount==0&&gate==1,"practice course restart");
                Tap(433,readyY+94);
                Check03(!course&&drill==0&&book.games==0&&book.revision==0&&book.xp==0,"course exit");
                Finish03();return;
            }
            FreezeQA("tee"+lessonTest,.46f);
            if(age<.87f)return;
            Tap(176,readyY+93);
            if(lessonTest==1)Stroke(0,91);
            else if(lessonTest==2)Stroke(62,94);
            else if(lessonTest==3)Stroke(-62,94);
            else Stroke(0,235,-.011f);
        }
        if(phase==Phase.Roll){
            FreezeQA("lane"+lessonTest,wind+rollTime*.61f);
            FreezeQA("trace"+lessonTest,point-.097f);
        }
        if(phase==Phase.Recap){
            FreezeQA("card"+lessonTest,.85f);
            if(age<1.16f)return;
            Check03(gateCleared==(lessonTest>1)&&attemptCount==lessonTest,"training gate "+lessonTest);
            Tap(270,Bottom-62);lessonTest++;
        }
    }
    void RouteTest(){
        int hooks=0,evaded=0,outs=0,punished=0,bank=0,repeated=0,gates=0,blocked=0;
        for(int a=-42;a<=42;a++){
            for(int h=-22;h<=22;h+=2){
                if(h==0)continue;
                for(int sh=-1;sh<=1;sh++){
                    var input=Kick.Ray(a)*109;
                    var line=Kick.Solve(0,input,.18f,0,1,sh);
                    var arc=Kick.Solve(0,input,.18f,0,1,sh,bend:h);
                    hooks++;
                    if(arc.threaded){
                        Check03(line.Ground&&!arc.Ground,"fake evasion");
                        evaded++;
                    }
                    if(!line.Ground&&arc.Ground)punished++;
                    if(arc.Ground){
                        outs++;
                        if(arc.cutAt>0){
                            Check03(Vector2.Distance(Kick.Home+Kick.PathPoint(arc.fullRoll,arc.cutAt,h),arc.landing)<.1f,"curve mismatch");
                            bank++;
                        }
                    }
                }
            }
        }
        Check03(evaded>0&&punished>0&&bank>0,"curl outcome missing");
        for(int sh=-1;sh<=1;sh+=2)for(int a=31;a<=38;a++)for(int i=-5;i<=5;i++){
            var d=Kick.Ray(sh*a)*106;
            var repeat=Kick.Solve(i*.01f,d,.19f,0,1,sh);
            var gap=Kick.Solve(i*.01f,new Vector2(-d.x,d.y),.19f,0,1,sh);
            if(repeat.result==Result.Single)repeated++;
            if(gap.result==Result.Single)gates++;
            blocked++;
        }
        Check03(gates>repeated,"shift does not matter");
        Check03(Metres(89.999f)=="89.9"&&Metres(90)=="90.0","wall reading");
        Debug.Log($"KB04 ROUTE samples={hooks} evaded={evaded} blockedByCurve={punished} outs={outs} endpointChecks={bank}");
        Debug.Log($"KB04 SHADE equalPairs={blocked} repeatedHits={repeated} otherSideHits={gates}");
    }
}
}
#endif
