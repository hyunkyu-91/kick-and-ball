#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using System;
using System.IO;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // Only touch events are sent from this routine. No override to Match.Play,
    // opponent reactions, earned levels or results. The timings are scripted.
    int deskStep,observedAt=-1,attempt=-1,handRoll,seenTurns;
    bool stick;
    float firstTouch;
    bool ActualSeries(){
        bool arm=scenario=="reliefset"||scenario=="firstpairarm"||scenario=="openerpack"||scenario=="armlast";
        bool later=scenario=="armlast"||scenario=="lastbat";
        bool firstPair=scenario=="firstpair"||scenario=="firstpairarm";
        if(!arm&&scenario!="gameset"&&!later&&!firstPair)return false;
        if(clock>630){Check03(false,"fixture timed out "+phase+" stage="+stage);Finish03();return true;}
        if(phase==Phase.Title&&stage==0&&age>.85f){
            if(later)Check03(card.played==2&&!HasResume&&!card.Complete&&card.Pitching==arm,"load two");
            else Check03(!card.Exists&&!HasResume,"new fixture set");
            TapLobby(LobbyItem.Series);stage=1;return true;
        }
        if(phase==Phase.Staff){
            if(stage==1&&age>.46f){
                if(arm)Tap(396,StaffTop);
                else Tap(104,StaffTop+173);
                stage=2;
            }else if(stage==2&&age>.78f){
                if(arm&&scenario!="openerpack")Tap(230,StaffTop+173);
                Snap("seasonRole");stage=3;
            }else if(stage==3&&age>1.54f){Tap(266,Bottom-74);stage=4;}
            return true;
        }
        if(phase==Phase.Series){
            if(age<.44f)return true;
            if(card.Complete){
                if(age>.82f&&stage!=90){Snap("scout");stage=90;}
                if(age>2.82f){
                    Check03(!pendingSave&&card.finale.uses>0&&card.duty==selectedDuty&&card.played==3,"third perk and credit");
                    Check03(arm?book.games==0&&book.pitchGames==3&&card.OutCount==(card.duty==Match.Role.Starter?18:9):
                        book.pitchGames==0&&book.games==3&&card.Turns>=9&&card.Homers==book.homers,"official count mismatch");
                    var data=new BookStore(Path.Combine(qaDir,"Player02")).Read();
                    Check03(data!=null&&data.revision==book.revision&&data.series.Complete&&data.series.Report==card.Report,"final file");
                    Debug.Log($"KB07 LIVE {scenario} role={card.duty} scores={card.TeamRecord} line={card.Report} interest={card.Interest} lastBonus={PickSummary()} xp={book.xp} train={book.force}/{book.touch} saved={book.revision} turnsThisRun={seenTurns}");
                    Finish03();
                }
                return true;
            }
            if(observedAt!=card.played){
                observedAt=card.played;deskStep=0;
                Snap("desk"+observedAt);
            }
            if(firstPair&&card.played==2){
                if(age>1.33f){
                    Check03(!card.Complete&&card.choice==0&&!HasResume&&book.force==1&&card.played==2&&!pendingSave,"two live fixtures");
                    Debug.Log($"KB07 FIRST TWO {card.duty} team={card.TeamRecord} me={card.Report} xp={book.xp} motions={seenTurns}");
                    Finish03();
                }
                return true;
            }
            if(card.played==1&&deskStep==0&&age>1.03f){Tap(118,Bottom-70);deskStep=1;return true;}
            if(card.played==2&&deskStep==0&&age>1.13f){
                Tap(173,PickCentre(arm?1:2));
                Check03(card.choice==(arm?1:2),"coach selection");
                deskStep=1;return true;
            }
            if(card.played==2&&deskStep==1&&age>1.54f){Snap("chosen");deskStep=2;}
            if(age>(card.played==2?2.36f:1.36f)){
                attempt=-1;pitchQueued=false;handRoll=0;stick=false;
                Tap(382,Bottom-74);
                Check03(seriesGame&&selectedDuty==card.duty&&selectedSlot==card.slot,"fixture entry");
                stage=8;
            }
            return true;
        }
        if(phase==Phase.Clubhouse){
            if(deskStep==1&&age>.63f){
                Tap(145,354);deskStep=2;
                Check03(book.force==1&&card.played==1,"train");
            }
            if(deskStep==2&&age>1.30f){Snap("practiceGain");deskStep=3;}
            if(deskStep==3&&age>2.31f){Tap(257,Bottom-52);deskStep=4;}
            return true;
        }
        if(phase==Phase.Auto){
            if(age>(record?1.12f:.51f))Tap(121,Bottom-84);
            return true;
        }
        if(phase==Phase.Final){
            if(stage==8&&age>.82f){
                Check03(m.Done&&m.Inning==9&&awarded&&IsSeriesResult&&!pendingSave&&card.played==observedAt+1,"fixture paid once");
                Snap("finish"+card.played);
                Debug.Log($"KB07 ROUND {card.played} PA={m.PA} touches={attempt} pitches={m.Pitches} score={m.Ours}-{m.Theirs} xp={gain} level={level}");
                stage=9;
            }else if(stage==9&&record&&age>1.76f){
                Tap(446,579);Check03(breakdown,"XP panel missing");stage=10;
            }else if(stage==10&&age>2.42f){Snap("earned"+card.played);stage=11;}
            else if(stage==11&&age>4.07f){
                Tap(446,579);Check03(!breakdown,"scoreboard missing");stage=12;
            }else if(stage==12&&age>5.35f||!record&&stage==9&&age>1.34f)Tap(148,Bottom-64);
            return true;
        }
        if(phase==Phase.Ready){
            if(attempt<0&&age>.32f){
                Check03(!arm?m.MyBat&&m.Order==selectedSlot&&DisplayedOrder==selectedSlot+"번 키커":m.MyPitch,"wrong actor or slot");
                if(card.played==2)Check03(ThirdFixture&&(arm?LateBend:playCall==Call.Drive&&longKick==3f),"first turn bonus");
                Snap("first"+(card.played+1));attempt=0;
            }
            if(offerCall){
                Check03(card.played<2,"duplicate coach plan");
                if(age>.75f)Tap(193,callY+157*(card.played%2));
                return true;
            }
            if(arm){
                if(!stick&&age>(attempt==0?.86f:.30f)){
                    firstTouch=clock;stick=true;Touch(new Vector2(270,Bottom-147),0);
                }else if(stick){
                    int which=handRoll%4;
                    float t=Clamp01((clock-firstTouch)/(which==2?.43f:which==1?.185f:.212f));
                    float delta=(handRoll%2==0?1:-1)*(which==0?75*t:which==1?102*t*t*t-91*t:which==2?92*t*t*t-80*t:128*t*t*t-83*t);
                    Touch(new Vector2(270+delta,Bottom-147-208*t),t>=1?2:1);
                    if(t>=1){
                        Check03(phase==Phase.Roll&&!pressed,"release");handRoll++;stick=false;attempt++;seenTurns++;
                    }
                }
                return true;
            }
            if(age>.77f){
                if(Charged&&m.PA>=2)Tap(398,readyY+90);else Tap(154,readyY+91);
                Check03(phase==Phase.Roll,"start pitch");
            }
            return true;
        }
        if(phase!=Phase.Roll)pitchQueued=false;
        if(phase==Phase.Roll){
            if(arm){
                if(handRoll<=2)FreezeQA("toss"+card.played+"_"+handRoll,.4f);
                return true;
            }
            if(!pitchQueued&&age<.15f){
                pitchQueued=true;
                if(outside)return true;
                int slot=attempt++;
                seenTurns++;
                if(slot==0&&card.played==0)Stroke(18,77,.106f);
                else if(slot==1&&card.played!=2)Stroke(-52,90,.027f);
                else if(slot>=3&&(slot+card.played)%3!=0)Stroke(-shift*85-24,167,.061f);
                else{
                    float a=(lane*30+(slot==0?10:slot==2?-15:2))*Deg2Rad;
                    Stroke(228*Sin(a),228*Cos(a),slot==0?.021f:slot==2?.038f:-.011f);
                }
            }
        }else if(phase==Phase.Impact&&kick.Homer&&Beat>.95f&&Beat<.95f+Time.deltaTime)Snap("cut"+card.played+"_"+attempt);
        else if(phase==Phase.Recap){
            if(attempt<3)FreezeQA("ball"+card.played+"_"+attempt,.39f);
            if(age>(record?.89f:.45f))Tap(270,Bottom-73);
        }
        return true;
    }

    // Nine different quick selections through the real meeting, without an
    // actual player profile. Team advances prior batters until our own slot.
    bool AllSeats(){
        if(scenario!="orders")return false;
        if(clock>=45){Check03(false,"order timeout");Finish03();return true;}
        if(phase==Phase.Title&&age>.22f){
            if(HasResume){
                if(!confirmLoss){Check03(false,"missing abandon dialog");Finish03();return true;}
                if(clock<dropReadyAt+.05f)return true;
                Tap(390,Bottom-206);
                Check03(!HasResume&&book.games==0&&book.xp==0,"empty exit");
                return true;
            }
            if(stage==9){Debug.Log("KB07 ORDERS UI and Match.Order 1..9 incl. pause and abandon, no PA awarded");Finish03();return true;}
            TapLobby(LobbyItem.Staff);
            Tap(110+160*(stage%3),StaffTop+91+82*(stage/3));Tap(270,Bottom-74);
            TapLobby(LobbyItem.Match);
            if(phase==Phase.Auto)Tap(150,Bottom-81);
            if(phase==Phase.Auto)AutoStep();
        }
        if(phase==Phase.Ready&&age>.31f&&attempt!=stage){
            int n=stage+1;
            Check03(!seriesGame&&m.MyBat&&selectedSlot==n&&m.Order==n&&DisplayedOrder==n+"번 키커","offered order "+n);
            Snap("seat"+n);attempt=stage;
        }else if(phase==Phase.Ready&&age>.53f){
            stage++;Tap(477,topPad+52);Tap(240,695);
            Check03(HasResume&&phase==Phase.Title,"suspended");
            Tap(270,Bottom-94);Tap(270,Bottom-94);
            Check03(HasResume&&confirmLoss,"double tapped exit");
        }
        return true;
    }
}
}
#endif
