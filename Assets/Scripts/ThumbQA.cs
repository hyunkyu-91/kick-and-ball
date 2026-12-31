#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    int thumbTrial,thumbStep;
    Vector2 thumbBase;
    bool TestThumb(){
        if(scenario=="pull"){
            int n=0,repeat=0,preserved=0;
            foreach(int hz in new[]{15,20,30,45,60,90,120,144})
            foreach(int length in new[]{70,105,146,224})
            foreach(float angle in new[]{-36f,0,36})
            foreach(float rest in new[]{0,.03f,.12f,.41f})
            foreach(float distance in new[]{.33f,.5f,1f}){
                var o=new Vector2(236,820);var stroke=Kick.Ray(angle)*length;
                var g=new Flick();
                g.Begin(o,0);
                int s=Max(3,RoundToInt(hz*.20f));
                for(int i=1;i<=s;i++)g.Move(o+stroke*i/s,i*.20f/s);
                Check03(g.Valid,"test forward");
                var back=o+stroke*(1-distance);
                g.Move(back,.25f);g.Move(back,.25f+rest,true);
                Check03(!g.Valid&&g.Withdrawn,"cancelled swipe revived "+hz+" "+length+" "+angle+" "+distance);
                n++;
                g.Begin(o,0);g.Move(o+stroke,.2f);g.Move(o+stroke+new Vector2(1,2),.2f+1f/hz,true);
                Check03(g.Valid&&!g.Withdrawn,"lift noise lost a swipe");
                preserved++;
                g.Begin(o,0);g.Move(o+stroke,.2f);g.Move(o,.36f);g.Move(o+stroke,.60f,true);
                Check03(g.Valid&&!g.Withdrawn&&Abs(Kick.Aim(g.Vector)-angle)<.015f,"retry angle");repeat++;
            }
            Debug.Log($"KB08 WITHDRAW blocked={n} preserved={preserved} sameFingerRetry={repeat}");
            Finish03();return true;
        }
        if(scenario!="thumb")return false;
        if(clock>55){Check03(false,"thumb timeout "+thumbTrial+"/"+thumbStep);Finish03();return true;}
        if(phase==Phase.Title&&age>.5f){TapLobby(LobbyItem.Practice);return true;}
        if(phase==Phase.Ready){
            if(age<.60f)return true;
            Check03(practice&&!course&&!pitchMode,"practice mode expected");
            if(thumbTrial==0&&age<.60f+Time.deltaTime*1.1f){Snap("pad");return true;}
            thumbBase=new Vector2(thumbTrial%2==0?91:300,readyY+93);
            Touch(thumbBase,0);
            Check03(phase==Phase.Roll&&aiming&&lastAttempt==Attempt.None,"down must begin");
            thumbStep=0;return true;
        }
        var p=thumbBase;
        if(phase==Phase.Roll){
            if(thumbStep==0&&age>.15f){
                if(thumbTrial==0)Touch(p+new Vector2(12,-103),2);
                if(thumbTrial==1)Touch(p+new Vector2(4,-18),2);
                if(thumbTrial==2)Touch(p+new Vector2(-62,-11),2);
                if(thumbTrial==3){Touch(p+new Vector2(12,-96),1);Touch(p,2);}
                if(thumbTrial==4){Touch(p+new Vector2(4,-75),1);Touch(p+new Vector2(2,-83),3);}
                if(thumbTrial==5)Touch(p,2);
                var reason=new[]{Attempt.Early,Attempt.Tiny,Attempt.Sideways,Attempt.Returned,Attempt.None,Attempt.None}[thumbTrial];
                Check03(phase==Phase.Roll&&!aiming&&lastAttempt==reason,"release type "+thumbTrial);
                Snap("rejected"+thumbTrial);
                thumbStep=1;
            }
            if(thumbTrial==0||thumbTrial==4||thumbTrial==5){
                if(thumbStep==1&&age>.74f){Touch(p,0);thumbStep=2;}
                if(thumbStep==2&&age>wind+.19f){Snap("path"+thumbTrial);thumbStep=3;}
                if(thumbStep==3&&age>=point-.205f){
                    float travel=Clamp01((age-point+.205f)/.205f);
                    bool small=thumbTrial==4;
                    Touch(p+(small?Kick.Ray(34)*112:Kick.Ray(0)*223)*travel,1);
                    if(travel>.69f&&travel<.69f+Time.deltaTime/.205f)Snap("drag"+thumbTrial);
                    if(age>=point-.0001f){
                        int saved=pitchNo;
                        Touch(p+(small?Kick.Ray(34)*112:Kick.Ray(0)*223),2);
                        Check03(phase==Phase.Impact&&pitchNo==saved&&lastAttempt==Attempt.None&&kick.distance>0,"retry failed");
                        Check03(kick.placed==small,"length mismatch");
                        thumbStep=4;
                    }
                }
            }
        }
        if(phase==Phase.Recap&&age>.4f){
            if(thumbStep<6){
                if(thumbTrial==1||thumbTrial==2)Check03(ExplainMiss&&WatchLabel()!="공을 지켜봤어요","not explained");
                if(thumbTrial==3)Check03(!ExplainMiss&&WatchLabel()=="킥을 취소했어요","intentional cancel");
                Debug.Log($"KB08 THUMB {thumbTrial} last={lastAttempt} result={result} distance={kick.distance:F1} pitch={pitchNo} reason={(kick.error>=8?WatchLabel():Name(result))}");
                Snap("after"+thumbTrial);thumbStep=6;return true;
            }
            if(++thumbTrial==6){Finish03();return true;}
            Tap(257,Bottom-63);
        }
        return true;
    }
}
}
#endif
