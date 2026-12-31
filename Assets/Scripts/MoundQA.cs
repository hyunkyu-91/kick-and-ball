#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    bool pendingThrow,beganToss;
    int served,calls,framesAtHome;
    float armStarted;
    string savedBefore;
    bool MoundQA(){
        if(scenario!="mix"&&scenario!="arm"&&scenario!="middle"&&scenario!="closer"&&scenario!="defend"&&scenario!="bullpen"&&scenario!="armload"&&scenario!="contact"&&scenario!="leadbat")return false;
        if(clock>280){Check03(false,"arm timeout "+phase+" "+stage);Finish03();return true;}
        if(scenario=="armload"){
            if(clock>.42f){
                Check03(book.pitchGames==1&&book.games==0&&book.force==1&&book.Bank==0&&book.xp>0&&book.outsPitched==6&&book.strikeouts<=6&&selectedDuty==Match.Role.Starter,"arm reload");
                Tap(75,topPad+53);Snap("restoredPitch");
                Debug.Log($"KB06 READ {selectedDuty} k={book.strikeouts} outs={book.outsPitched} force={book.force} rev={book.revision}");
                Finish03();
            }
            return true;
        }
        if(phase==Phase.Title&&stage==0&&clock>.34f){Snap("lobby");stage=1;savedBefore=JsonUtility.ToJson(book);}
        else if(phase==Phase.Title&&stage==1&&clock>.99f){TapLobby(LobbyItem.Staff);stage=2;}
        else if(phase==Phase.Staff){
            if(stage==2&&age>.33f){Snap("coach");stage=3;}
            if(stage==3&&age>.84f){if(scenario=="leadbat")Tap(110,StaffTop+91);else Tap(398,StaffTop);stage=4;}
            if(stage==4&&age>1.20f){
                if(scenario=="middle")Tap(198,StaffTop+173);
                if(scenario=="closer"||scenario=="defend")Tap(198,StaffTop+255);
                Snap("duty");stage=5;
            }
            if(stage==5&&age>1.85f){Tap(232,Bottom-74);stage=6;}
        }else if(phase==Phase.Title&&stage==6){
            if(age>.31f&&++framesAtHome==1)Snap("pitchTitle");
            if(age>.94f){
                if(scenario=="bullpen")TapLobby(LobbyItem.Practice);
                else if(scenario=="defend")TapLobby(LobbyItem.Clutch);
                else TapLobby(LobbyItem.Match);
                stage=7;
            }
        }else if(phase==Phase.Auto){
            if(age>.60f&&++calls==1)Snap("board");
            if(age>(record?1.85f:.81f))Tap(175,Bottom-82);
        }else if(phase==Phase.Ready&&scenario=="leadbat"){
            Check03(selectedDuty==Match.Role.Kicker&&selectedSlot==1&&m.Order==1&&m.MyBat&&!m.OnStaff,"leadoff");
            Snap("leadoff");Finish03();
        }else if(phase==Phase.Ready&&scenario=="contact"){
            if(age>.44f){
                if(attempts>=9){Finish03();return true;}
                Check03(m.MyPitch&&m.Order==attempts+1,"sheet order");
                var p=Delivery.Roll(attempts%2==0?12:-12,0,792);
                LetGo(p);
                read=new PlateRead{swing=true,contact=true,guess=p.Target,flight=Kick.Solve(.046f,new Vector2(0,-195),.205f,-p.Target,1)};
                kick=read.flight;
            }
        }else if(phase==Phase.Ready){
            Check03(m.MyPitch&&pitchMode&&!m.MyBat,"wrong duty");
            if(stage==7&&age>.39f){
                if(!record){Snap("mound");stage=70;}else stage=8;
            }else if(stage==70&&age>.60f){
                if(!record){
                    var startPoint=new Vector2(260,Bottom-146);
                    Touch(startPoint,0);Touch(startPoint-Vector2.up*66,3);
                    Check03(!pressed&&!aiming&&phase==Phase.Ready,"cancelled pitch");
                    Touch(startPoint,0);Touch(startPoint-Vector2.up*92,1);
                    OnApplicationPause(true);OnApplicationPause(false);
                    Check03(paused&&!pressed&&!aiming&&phase==Phase.Ready,"app pause lost touch");
                    TogglePause();Touch(startPoint-Vector2.up*151,2);
                    Touch(startPoint,0);Touch(startPoint+new Vector2(0,50),2);
                    Check03(!pressed&&!aiming&&phase==Phase.Ready&&m.Pitches==0,"phantom pitch");
                }
                stage=8;
            }
            if(!beganToss&&stage==8&&age>(served==0?1.18f:record?.48f:.22f)){
                if(bullpen&&served==7){
                    Check03(JsonUtility.ToJson(book)==savedBefore,"bullpen changed book");
                    Tap(489,topPad+54);Check03(paused,"pause");Tap(218,693);
                    Check03(!pitchMode&&phase==Phase.Title,"bullpen exit");Finish03();return true;
                }
                beganToss=true;armStarted=clock;
                Touch(new Vector2(270,Bottom-145),0);
            }else if(beganToss){
                int laneN=(served+1)%6;
                bool mix=scenario=="mix";
                int plan=served%4;
                float speed=mix?(plan==2?.43f:plan==1?.185f:.212f):(laneN==1||laneN==4?.32f:laneN==3||laneN==5?.269f:.167f);
                float t=Clamp01((clock-armStarted)/speed);
                float v=laneN==1?-75*t:laneN==2?54*t:laneN==3?97*t*t*t-82*t:laneN==4?67*t:laneN==5?-91*t*t*t+69*t:0;
                if(mix)v=(served%2==0?1:-1)*(plan==0?75*t:plan==1?102*t*t*t-91*t:plan==2?92*t*t*t-80*t:128*t*t*t-83*t);
                Touch(new Vector2(270+v,Bottom-145-(laneN==1&&!mix?180:208)*t),t>=1?2:1);
                if(t>=1){
                    Check03(phase==Phase.Roll&&!pressed,"mound launch");served++;beganToss=false;pendingThrow=false;
                }
                else if(t>.52f&&t<=.72f&&served<4)Snap("aim"+served);
            }
        }else if(phase==Phase.Roll){
            if(scenario=="contact"){
                if(!pendingThrow&&age>=delivery.Travel){
                    pendingThrow=true;Snap("contact"+attempts);
                    Check03(opponent==attempts&&read.contact,"wrong batter");
                }
                if(age>delivery.Travel+.10f){
                    pendingThrow=false;attempts++;
                    m.Play(Result.Single);OnMound();
                }
            }else {
                if(served<=4)FreezeQA("roll"+served,.42f*delivery.Travel);
                if(age>=delivery.Travel&&!pendingThrow){
                    pendingThrow=true;Snap("foot"+served);
                    Touch(new Vector2(244,Bottom-78),2);
                    Check03(m.Pitches==served-1,"premature delivery");
                }
            }
        }else if(phase==Phase.Field){
            FreezeQA("field"+served,.46f);
            FreezeQA("bag"+served,kick.duration+.94f);
        }else if(phase==Phase.Recap){
            if(age>.24f&&pendingThrow){
                pendingThrow=false;Snap("call"+served);
                Check03(m.PA+m.AB+m.RBI+m.HR+m.Runs==0,"batter leak");
                Check03(bullpen||served==m.Pitches,"double pitch");
                for(int i=0;i<3;i++)Check03((m.RunnerAt(i+1)!=0)==((m.Bases&(1<<i))!=0),"wrong runner");
            }
            if(!record&&age>.42f){
                bool on=m.MyPitch;
                var n=m.Pitches;
                Tap(273,Bottom-95);
                if(on)Check03(phase==Phase.Ready&&n==m.Pitches&&!pressed&&!aiming&&
                    !(clock<noticeUntil&&message=="공을 위로 밀어 놓으세요"),"tap from call posted warning");
            }
        }else if(phase==Phase.Final){
            if(stage==8&&age>.45f){
                Snap("final");stage=9;
                int revision=book.revision;
                Settle(false);Settle(false);
                Check03(book.revision==revision&&m.Done&&m.Faced==m.Retired+m.Walked+m.Allowed,"record changed");
                Check03(m.Retired==(selectedDuty==Match.Role.Starter?6:3),"pitch outs");
                if(protect)Check03(book.pitchGames==0&&JsonUtility.ToJson(book)==savedBefore,"protect credit");
                else Check03(book.pitchGames==1&&gameNo==0&&book.strikeouts==m.Ks&&book.outsPitched==m.Retired&&book.runsAllowed==m.Conceded&&book.Bank==1&&book.xp==gain,"lost arm credit");
                Debug.Log($"KB06 GAME {scenario} team={m.Ours}-{m.Theirs} pitches={m.Pitches} K={m.Ks} hits={m.Allowed} outs={m.Retired} runs={m.Conceded} xp={book.xp} rev={book.revision}");
            }
            if(stage==9&&age>1.98f){
                if(protect){Tap(277,Bottom-65);Check03(phase==Phase.Title,"practice exit");Finish03();return true;}
                Tap(AwardRow.center.x,AwardRow.center.y);
            }
        }else if(phase==Phase.Clubhouse&&stage==9){
            if(age>.46f){Snap("armBook");stage=10;}
        }else if(phase==Phase.Clubhouse&&stage==10&&age>1.06f){
            if(scenario=="mix"&&showArmTitles&&book.KnowsPitch(1))Tap(405,TitleLine(1));
            Tap(134,375);Check03(rwTraining&&!rwTechnical&&book.force==0&&book.Bank==1,"arm preview");stage=11;
        }else if(phase==Phase.Clubhouse&&stage==11&&age>1.6f){
            Tap(TrainApply.center.x,TrainApply.center.y);
            Check03(book.force==1&&book.Bank==0,"arm training");Snap("armTrain");stage=12;
        }else if(phase==Phase.Clubhouse&&stage==12&&age>3.18f){
            Tap(TrainClose.center.x,TrainClose.center.y);Check03(!rwTraining,"close training");stage=13;
        }else if(phase==Phase.Clubhouse&&stage==13&&age>3.7f){
            Tap(272,Bottom-50);Check03(phase==Phase.Final,"final return");Finish03();
        }
        return true;
    }
}
}
#endif
