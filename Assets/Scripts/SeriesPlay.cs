using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    [Serializable] struct PerkLog {
        public int applied,prev,next;
        public bool changed;
        public bool Valid(int option)=>applied>=0&&applied<=65536&&(applied==0||option>0)
           &&(changed?applied>0&&prev>=0&&prev<=1450&&next>=0&&next<=1450:prev==0&&next==0);
    }
    bool seriesGame,seriesCoach,keepSingle;
    PerkLog seriesLog;
    Match.Role singleDuty;
    int singleSlot;
    SeriesCard card=>book.series;
    bool ThirdFixture=>seriesGame&&FreeRound&&!awarded&&card.played==2&&card.choice!=0;
    bool IsSeriesResult=>seriesGame&&awarded&&!practice&&card.Exists&&card.played>0&&gameTag==card.Line(card.played-1).matchId;
    string NextFixture=>card.Complete?"스카우트 평가":card.played==2?"감독과 작전 회의":(card.played+1)+"차전 준비";
    string BookBack=>returnPage==Phase.Final?"경기 결산으로":returnPage==Phase.Series?"3연전으로":returnPage==Phase.RallyResult?"도전 결과로":"선수 홈으로";
    string PositionOf(SeriesCard s)=>Position(s.duty,s.slot);
    void HoldQuickDuty(){
        if(keepSingle)return;
        singleDuty=selectedDuty;singleSlot=selectedSlot;keepSingle=true;
    }
    void ReleaseFixture(){
        seriesGame=seriesCoach=false;seriesLog=default;
        if(keepSingle&&!HasResume){
            selectedDuty=singleDuty;selectedSlot=singleSlot;keepSingle=false;
        }
    }
    bool WritableSeries(){
        if(HasResume){Notice("진행 중인 경기부터 마쳐 주세요",3);return false;}
        if(!MayBegin(false))return false;
        if(holdJournal||store.Locked){Notice("기록 보호 중   ·   저장이 필요해요",4);return false;}
        return true;
    }
    bool SaveCard(SeriesCard changed){
        if(!WritableSeries())return false;
        var previous=card;
        book.series=changed;
        if(!Save()){
            book.series=previous;
            Notice("저장이 안 돼서 이전 선택을 유지했어요",4);
            return false;
        }
        if(qa)Debug.Log($"KB07 CARD series={card.number} {card.duty} order={card.slot} completed={card.played} choice={card.choice} rev={book.revision}");
        return true;
    }
    void NewSeries(){
        if(card.Exists&&!card.Complete){OpenSeries();return;}
        if(card.number>=999999){Notice("3연전 기록 한도에 도달했어요");return;}
        if(!SaveCard(SeriesCard.Start(card.number+1,trialDuty,trialSlot)))return;
        OpenSeries();
    }
    void SeriesMeeting(){
        if(card.Exists&&!card.Complete){OpenSeries();return;}
        ReleaseFixture();OpenStaff();seriesCoach=true;
        if(card.Complete){trialDuty=card.duty;trialSlot=card.slot;}
    }
    void OpenSeries(){
        if(HasResume)return;
        if(!card.Exists){SeriesMeeting();return;}
        RetrySave();HoldQuickDuty();
        DropPlayer();pitchMode=practice=bullpen=protect=seriesGame=seriesCoach=false;
        seriesLog=default;selectedDuty=card.duty;selectedSlot=card.slot;
        Go(Phase.Series);FX(0);
    }
    void CoachPick(int option){
        if(phase!=Phase.Series||!card.Exists||card.played!=2||option<1||option>2)return;
        if(card.choice==option){FX(0);return;}
        var draft=card;
        draft.choice=option;
        if(SaveCard(draft)){message="";FX(1);}
    }
    void LaunchFixture(){
        if(phase!=Phase.Series||!card.Exists||!WritableSeries())return;
        if(card.Complete){SeriesMeeting();return;}
        if(card.played==2&&card.choice==0){Notice("마지막 경기에 쓸 작전을 골라 주세요",2);return;}
        HoldQuickDuty();
        selectedDuty=card.duty;selectedSlot=card.slot;
        seriesGame=true;seriesLog=default;
        StartMatch();
        if(qa)Debug.Log($"KB07 START {card.number}/{card.played+1} role={selectedDuty} slot={selectedSlot} choice={card.choice} call={playCall}");
    }
    bool RegisterFixture(){
        if(!seriesGame)return true;
        if(!FreeRound||card.Complete||selectedSlot!=card.slot||m.Assignment!=card.duty)return InvalidCard();
        var entry=SeriesLine.Capture(m,gameTag,m.OnStaff?maxPitch:Decimetres(best),seriesLog.applied,seriesLog.prev,seriesLog.next,seriesLog.changed);
        if(!book.series.Add(entry))return InvalidCard();
        if(qa)Debug.Log($"KB07 RESULT {card.number}/{card.played} {m.Assignment} team={m.Ours}-{m.Theirs} onBase={entry.OnBase} turns={entry.turns} hits={entry.hits} HR={entry.homers} outs={entry.outs} K={entry.struck} run={entry.conceded} uses={entry.uses} changed={entry.changed} interest={card.Interest}");
        return true;
    }
    bool InvalidCard(){
        store.SessionOnly();
        Notice("이번 결과를 확인할 수 없어 원본을 보존했어요",8);
        if(qa)Debug.LogError("KB07 bad series line");
        return false;
    }
    void CarryCoachPlan(){
        if(ThirdFixture&&!pitchMode)playCall=(Call)card.choice;
    }
    // Toggle just the chosen tactic. Keep level, training, badge, focus and
    // the exact stroke including its bend, difficulty and starting defence.
    void MeasurePlan(Vector2 delta,float seconds,float error){
        bool soft=delta.magnitude<Kick.CutLimit;
        if(!ThirdFixture||pitchMode||soft!=(card.choice==1))return;
        // Timing grace can turn a miss into a foul. Count that contact,
        // but only attribute a hit when the identical raw attempt was an out.
        if(kick.distance<=0&&(!soft||kick.result!=Result.Foul))return;
        seriesLog.applied++;
        if(seriesLog.changed||kick.distance<=0)return;
        var plain=Kick.Solve(error,delta,seconds,lane,Level,shift,book.AddedMetres(scoring)+contactPower,
            book.AddedTime(soft),book.force+book.ExtraForce(scoring),book.touch+book.ExtraTouch(soft),hook);
        bool changed=soft?kick.result==Result.Single&&plain.result!=Result.Single:!plain.Homer&&kick.Homer;
        if(!changed)return;
        seriesLog.changed=true;
        seriesLog.prev=Decimetres(plain.distance);
        seriesLog.next=Decimetres(kick.distance);
    }
    bool EarlyHeat=>ThirdFixture&&pitchMode&&card.choice==2&&m.Balls+m.Strikes==0;
    bool LateBend=>ThirdFixture&&pitchMode&&card.choice==1;
    bool PerkOn(Delivery ball)=>(EarlyHeat&&ball.speed>31.001f)||(LateBend&&ball.Curved);
    void CountUse(Delivery ball){
        if(PerkOn(ball))seriesLog.applied++;
    }

}
}
