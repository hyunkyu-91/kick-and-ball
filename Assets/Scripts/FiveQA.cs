#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    int fiveBefore;
    void DriveTrial(){
        bool none=scenario=="fivemiss",again=scenario=="fiveagain",quit=scenario=="fivequit";
        if(phase==Phase.Title&&stage==0&&age>.71f){
            fiveBefore=book.revision;
            if(scenario=="fiveload"){
                Check03(book.driveRounds>0&&book.Opener&&book.Bank==0&&book.games==0,"round not recovered");
                Check03(!FiveBalls.Valid(1,new[]{100,0,100,0,-1})&&!FiveBalls.Valid(1,new[]{500})&&
                    FiveBalls.Valid(0,null)&&FiveBalls.Valid(1,book.driveBest),"range validation");
                TapLobby(LobbyItem.Match);
                Tap(137,Bottom-93);
                Check03(phase==Phase.Ready&&!practice&&m.PA==0&&Charged,"regular opener did not unlock");
                Snap("unlocked");stage=7;return;
            }
            TapLobby(LobbyItem.Derby);
            Check03(phase==Phase.DriveHub&&!drivePlayed,"event entry");
            stage=1;return;
        }
        if(stage==7){
            if(age>.62f){
                Tap(389,readyY+93);
                Check03(phase==Phase.Roll&&focused&&spirit==0,"could not spend opener");
                BackToTitle();Begin(false,1);
                Check03(!Charged&&book.revision==fiveBefore,"leaked into clutch");
                Debug.Log($"KB05 REOPEN best={FiveBalls.Score(book.driveBest)} shots={string.Join(",",book.driveBest)} rounds={book.driveRounds} focus=true");
                Finish03();
            }
            return;
        }
        if(stage==1&&phase==Phase.DriveHub){
            FreezeQA("card",.61f);
            if(age>1.31f){
                Tap(210,Bottom-153);
                Check03(derby&&practice&&!Charged&&!offerCall&&phase==Phase.Ready,"round start");stage=2;
            }
            return;
        }
        if(stage==2&&phase==Phase.Ready){
            FreezeQA("first",.55f);
            if(age>.95f){
                Tap(117,topPad+57);
                Check03(practicePreset==0&&phase==Phase.Ready,"free max preset in event");
                Touch(new Vector2(270,readyY+93),0);
                Check03(phase==Phase.Roll&&pressed&&aiming&&trial==0,"event hold");
            }
            return;
        }
        if(stage==2&&phase==Phase.Roll){
            int i=trial;
            Check03(Abs(lane-driveLine[i])<.001f&&pitchNo==i+1,"rotation");
            FreezeQA("hold"+i,wind+rollTime*.53f);
            if(none||again){
                if(age>.15f&&pressed)Touch(start,2);
                return;
            }
            float t=Clamp01((age-point+.201f)/.19f);
            float dist=i==1?126:i==3?176:225;
            float dir=lane*30;
            Vector2 delta=Kick.Ray(dir)*dist;
            Touch(start+delta*t,t>=1?2:1);
            if(t>=1)Check03(phase==Phase.Impact&&!pressed,"drive did not commit");
            return;
        }
        if(stage==2&&phase==Phase.Field){
            FreezeQA("flightStage"+driveIndex,kick.duration*.83f);
            FreezeQA("landStage"+driveIndex,kick.duration+.03f);
            if(age<kick.duration){
                Check03(!driveCredited&&book.revision==fiveBefore,"premature credit");
                return;
            }
            Check03(driveCredited&&trial==pitchNo&&driveIndex==pitchNo-1,"landing credit mismatch");
            if(pitchNo<5){
                Check03(book.revision==fiveBefore,"unfinished round persisted");
                return;
            }
            Check03(drivePlayed&&book.revision==fiveBefore+1,"fifth landing not saved");
            if(scenario=="fiveland"){
                var saved=new BookStore(Path.Combine(qaDir,"Player02")).Read();
                Check03(saved.driveRounds==1&&saved.Opener&&FiveBalls.Homers(saved.driveBest)==3&&trialHR==3,"landing file");
                Debug.Log($"KB09 LAND dt={age-kick.duration:F4} rev={saved.revision} HR={trialHR} attempts={saved.driveRounds}");
                Tap(482,topPad+53);
                Check03(paused&&driveFinish,"pause at landing");Snap("pausedAtLanding");stage=8;
            }
            return;
        }
        if(stage==8){
            Tap(273,695);
            Check03(phase==Phase.Title&&!derby&&book.revision==fiveBefore+1&&book.driveRounds==1,"last shot lost on exit");
            Finish03();return;
        }
        if(stage==2&&phase==Phase.Recap){
            FreezeQA("kick"+trial,.69f);
            if(trial<5){
                Check03(book.revision==fiveBefore,"partial round saved");
                if(age>(trial==1&&none?.19f:.98f)){
                    if(quit){
                        Tap(482,topPad+53);Tap(273,695);Check03(phase==Phase.Title&&book.revision==fiveBefore&&!derby,"abort");Finish03();return;
                    }
                    int n=trial;Touch(new Vector2(257,Bottom-87),0);
                    Check03(phase==Phase.Roll&&aiming&&trial==n&&pitchNo==n+1,"one thumb next");
                }
            }else if(age>.76f){
                Check03(drivePlayed&&book.revision==fiveBefore+1,"final frame missing");
                int score=FiveBalls.Score(book.driveBest);
                DriveCredit();
                Check03(book.revision==fiveBefore+1&&score==FiveBalls.Score(book.driveBest),"duplicate payout");
                if(none||again||scenario=="five"){
                    Tap(270,Bottom-92);Tap(270,Bottom-92);
                    Check03(phase==Phase.DriveHub&&drivePlayed,"double click closed the results");
                    Debug.Log("KB09 DRIVE double click preserved results");
                }
            }
            return;
        }
        if(stage==2&&phase==Phase.DriveHub&&drivePlayed){
            FreezeQA("full",.68f);
            if(age<1.71f)return;
            Check03(book.games==0&&book.xp==0&&book.rbis==0&&book.hits==0&&book.homers==0&&book.cleared==0&&book.badges==0&&book.Bank==0,"match contaminated");
            var row=new BookStore(Path.Combine(qaDir,"Player02")).Read();
            Check03(row!=null&&row.driveRounds==priorRounds+1&&row.revision==fiveBefore+1&&FiveBalls.Score(row.driveBest)==FiveBalls.Score(book.driveBest),"best file changed");
            if(none)Check03(!driveWon&&!driveUnlock&&trialHR==0&&!book.Opener&&FiveBalls.Total(row.driveBest)==0,"zero shot reward");
            else if(again)Check03(!driveWon&&!driveUnlock&&book.Opener&&trialHR==0&&FiveBalls.Score(book.driveBest)==FiveBalls.Score(priorFive),"lost record");
            else Check03(driveWon&&trialHR==3&&driveUnlock&&book.Opener&&FiveBalls.Homers(row.driveBest)==3,"missing event credit");
            Tap(270,Bottom-152);
            Check03(derby&&!drivePlayed&&FiveBalls.Score(driveShots)==0&&trial==0&&trialHR==0&&priorRounds==book.driveRounds,"restart");
            Finish03();
        }
    }
}
}
#endif
