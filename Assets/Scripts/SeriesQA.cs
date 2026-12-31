#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using System;
using System.IO;
using static UnityEngine.Mathf;

namespace KickAndBall {
public sealed partial class Game {
    // This walkthrough drives the actual buttons. It shortens the fixtures
    // with prescribed results, and is deliberately excluded from the films.
    void ScriptTurn(bool walk=false){
        if(phase==Phase.Auto){AutoStep();return;}
        if(phase==Phase.Ready&&m.MyPitch){
            var p=RollWithPerk(0,history.count%2==0?14:-14,1290);
            LetGo(p);
            kick=new Kick{result=m.Retired==0&&m.Faced==0?Result.Strike:Result.GroundOut};
            ClosePitch();MoundNext();
        }else if(m.MyBat){
            if(offerCall)Choose(Call.Drive);
            if(phase==Phase.Ready)Pitch();
            if(phase!=Phase.Roll){Check03(false,"off-script turn "+phase);return;}
            if(walk){kick=new Kick{result=Result.Ball};}
            else{
                bool early=m.PA==0;
                var ball=new Vector2(3,-217);
                kick=new Kick{result=early?Result.HomeRun:Result.GroundOut,distance=early?96:26,angle=1};
                if(ThirdFixture&&!card.Pitching){
                    lane=0;aiming=false;Commit(ball,.213f,early?0:.14f);
                }
            }
            FinishPitch();Next();
        }else AutoStep();
    }
    void StageMatch(bool walk=false){
        int n=0;
        while(phase!=Phase.Final&&n++<380)ScriptTurn(walk);
        Check03(phase==Phase.Final&&m.Done&&awarded,"incomplete staged fixture");
    }
    bool TourWalk(){
        bool arm=scenario=="armtour";
        if(!arm&&scenario!="tour"&&scenario!="readcard")return false;
        if(clock>22){Check03(false,"tour timeout "+stage);Finish03();return true;}
        if(scenario=="readcard"){
            if(stage==0&&age>.38f){
                Check03(card.Complete&&!HasResume,"restart card");
                int ver=book.revision;
                TapLobby(LobbyItem.Series);
                Check03(phase==Phase.Series&&book.revision==ver&&card.played==3,"restart payout");
                stage=1;
            }else if(stage==1&&age>.7f){
                Snap("storyAgain");
                Debug.Log($"KB07 READ report={card.Report} choice={card.choice} revision={book.revision}");
                Finish03();
            }
            return true;
        }
        if(stage==0&&clock>.46f){TapLobby(LobbyItem.Series);stage++;}
        else if(stage==1&&phase==Phase.Staff&&age>.41f){
            Check03(seriesCoach,"single coach");
            if(arm){Tap(390,StaffTop);Tap(250,StaffTop+173);}
            else Tap(265,StaffTop+92);
            Snap("role");stage++;
        }else if(stage==2&&age>1.05f){Tap(270,Bottom-74);stage++;}
        else if(stage==3&&age>.71f){
            Check03(phase==Phase.Series&&card.played==0&&card.duty==(arm?Match.Role.Middle:Match.Role.Kicker)&&
                (arm||card.slot==2)&&book.Format==4,"card start");
            Snap("plan");stage++;
        }else if(stage==4&&age>1.07f){Tap(375,Bottom-75);stage++;}
        else if(stage==5&&seriesGame){StageMatch();stage++;}
        else if(stage==6&&age>.43f){
            Check03(!pendingSave&&card.played==1&&book.Bank==1&&IsSeriesResult,"unpaid first");
            Snap("result"+card.played);stage++;
        }else if(stage==7&&age>.81f){Tap(152,Bottom-68);stage++;}
        else if(stage==8&&phase==Phase.Series&&age>.65f){Snap("training");stage++;}
        else if(stage==9&&age>.98f){
            if(arm)Tap(DeskTrain.center.x,DeskTrain.center.y);
            else Tap(120,Bottom-74);
            Check03(arm?rwTraining&&phase==Phase.Series:phase==Phase.Clubhouse,"series training route");
            stage++;
        }else if(stage==10&&(arm?age>1.51f:age>.45f)){
            if(!arm)Tap(140,359);
            Check03(rwTraining&&!rwTechnical&&book.force==0&&book.Bank==1,"preview consumed");
            compareNext=clock+.7f;stage=31;
        }else if(stage==31&&clock>=compareNext){
            Snap("beforeSession");stage=32;
        }else if(stage==32&&clock>compareNext+.32f){
            Tap(TrainApply.center.x,TrainApply.center.y);
            Check03(book.force==1&&book.Bank==0&&card.played==1,"training a series");
            compareNext=clock+.9f;stage=33;
        }else if(stage==33&&clock>compareNext){
            Tap(TrainBack.center.x,TrainBack.center.y);
            Check03(!rwTraining&&phase==(arm?Phase.Series:Phase.Clubhouse),"series return");
            compareNext=clock+.48f;stage=11;
        }else if(stage==11&&clock>=compareNext){
            if(!arm)Tap(270,Bottom-52);
            stage++;
        }
        else if(stage==12&&phase==Phase.Series&&age>.33f){
            Tap(378,Bottom-71);StageMatch();
            Check03(!pendingSave&&card.played==2&&card.choice==0&&IsSeriesResult&&!pageNotice&&!(clock<=noticeUntil&&message.Contains("훈련")),"second game or old training notice");
            stage++;
        }else if(stage==13&&age>.46f){Snap("result2");stage++;}
        else if(stage==14&&age>.77f){Tap(132,Bottom-71);stage++;}
        else if(stage==15&&phase==Phase.Series&&age>.64f){Snap("choose");stage++;}
        else if(stage==16&&age>.96f){
            Tap(377,Bottom-71);Check03(phase==Phase.Series&&!seriesGame,"must choose");
            var held=new Vector2(374,Bottom-74);
            Touch(held,0);
            Keys(false,false,false,!arm,arm);
            Touch(held,2);
            Check03(phase==Phase.Series&&!seriesGame&&card.choice==(arm?2:1),"key pick released a disabled launch");
            Tap(212,PickCentre(arm?2:1));stage++;
        }else if(stage==17&&age>1.21f){
            Tap(212,PickCentre(arm?1:2));Check03(card.choice==(arm?1:2),"swapped choice");
            stage++;
        }else if(stage==18&&age>3.1f){Snap("picked");stage++;}
        else if(stage==19&&age>3.42f){
            Tap(378,Bottom-71);
            int guard=0;
            while(phase==Phase.Auto&&guard++<75)AutoStep();
            Check03(phase==Phase.Ready&&seriesGame&&ThirdFixture&&(arm?LateBend:playCall==Call.Drive&&longKick==3),"first turn perk");
            stage++;
        }else if(stage==20&&age>.4f){Snap("benefit");stage++;}
        else if(stage==21&&age>.7f){
            StageMatch();Check03(!pendingSave&&card.played==3&&card.finale.uses>0&&IsSeriesResult,"third game");
            stage++;
        }else if(stage==22&&age>.53f){Snap("result3");stage++;}
        else if(stage==23&&age>.79f){Tap(129,Bottom-71);stage++;}
        else if(stage==24&&phase==Phase.Series&&age>.8f){
            Snap("report");stage++;
        }else if(stage==25&&age>1.22f){
            string old=JsonUtility.ToJson(book);
            Tap(380,Bottom-71);Check03(seriesCoach&&phase==Phase.Staff&&card.Complete,"new interview");
            Tap(380,Bottom-71);
            Check03(phase==Phase.Staff&&card.Complete&&JsonUtility.ToJson(book)==old,"second click replaced report");
            Tap(54,topPad+53);
            Check03(phase==Phase.Series&&JsonUtility.ToJson(book)==old,"old report");
            Tap(50,topPad+55);
            Check03(phase==Phase.Series&&JsonUtility.ToJson(book)==old,"second click closed report");
            stage++;
        }else if(stage==26&&age>.50f){
            Tap(50,topPad+55);Check03(phase==Phase.Title&&selectedDuty==Match.Role.Kicker&&selectedSlot==4,"return to single");
            Snap("single");stage++;
        }else if(stage==27&&age>.5f){
            var stored=new BookStore(Path.Combine(profileRoot,"Player02")).Read();
            Check03(stored!=null&&stored.series.Complete&&stored.series.played==3&&book.Valid()&&stored.revision==book.revision,"read card");
            Debug.Log($"KB07 TOUR role={card.duty} team={card.TeamRecord} me={card.Report} choice={card.choice} applied={card.finale.uses} report={card.Interest} xp={book.xp} revision={book.revision}");
            Finish03();
        }
        return true;
    }
}
}
#endif
