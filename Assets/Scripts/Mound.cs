using UnityEngine;
using System;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    Match.Role selectedDuty=Match.Role.Kicker,trialDuty;
    int selectedSlot=4,trialSlot;
    bool pitchMode,bullpen,protect,fromCall;
    Delivery delivery;
    Battery history;
    PlateRead read;
    int pitchHit,streakK,maxPitch;
    // Legacy pitch tickets still contain on[3]. The journal, not this copy,
    // supplies runner identities for every camera and resume.
    int[] TicketRunners21()=>m.OnStaff&&m.MyPitch?
        new[]{m.RunnerAt(1),m.RunnerAt(2),m.RunnerAt(3)}:new int[3];
    string gameTag="";
    const float ReliefIntro=.93f;
    bool AtRelief=>pitchMode&&phase==Phase.Auto&&m.MyPitch&&m.Pitches==0&&m.Assignment!=Match.Role.Starter;
    string awayMark=>pitchMode?"Bolt":"Mint";
    string homeMark=>pitchMode?"Mint":"Bolt";
    // Broadcast ink is a bright variant of each club uniform. Dark navy
    // shirts need a lighter accent to remain distinct on a black LED panel.
    static readonly Color32[] boardInk21={
        new Color32(255,211,111,255),new Color32(130,191,255,255),
        new Color32(105,236,218,255),new Color32(103,225,151,255),
        new Color32(255,161,88,255),new Color32(255,119,131,255),
        new Color32(108,220,255,255),new Color32(211,163,255,255)
    };
    Color ScoreInk21(bool ours){
        int club=ours?HomeClub18:AwayClub18;
        return club<0?(ours?Teal:Red):(Color)boardInk21[club];
    }
    Color awayInk=>ScoreInk21(!pitchMode);
    Color homeInk=>ScoreInk21(pitchMode);
    bool FinishedSpell=>m!=null&&m.Retired>=(m.Assignment==Match.Role.Starter?6:3);
    static string RoleName(Match.Role role)=>role==Match.Role.Starter?"선발":role==Match.Role.Middle?"중계":role==Match.Role.Closer?"마무리":"키커";
    static string Assigned(Match.Role role)=>role==Match.Role.Starter?"1~2회":role==Match.Role.Middle?"6회":"9회";
    static string Innings(int outs)=>outs/3+(outs%3>0?"  "+outs%3+"/3":"");
    void StartMatch(){
        if(!StartAllowed18())return;
        if(selectedDuty==Match.Role.Kicker)Begin(false);
        else Arm(false,false);
    }
    void Arm(bool warm,bool protectOne){
        if(!warm&&protectOne)return;
        if(!MayBegin(warm))return;
        gameTag=warm?"":Guid.NewGuid().ToString("N");
        derby=drivePlayed=driveUnlock=driveWon=revisiting=false;
        chance=default;example=candidate=default;receipt="";clearedBy="";
        ResetCourse();challenge=0;practice=warm;practiceLevel=level;
        paused=usedFocus=focused=assistSpent=planComplete=justMet=awarded=false;
        playCall=Call.None;spirit=shift=seasonBits=newTitles=earned=0;
        oldLevel=level;gain=0;runnerScored=false;
        last=recent=summary="";lane=curve=wind=hook=0;rollTime=1;pitchNo=0;
        armUnlocks=0;best=0;topSpeed=lastDirection=0;trial=pitchHit=streakK=maxPitch=0;
        protect=protectOne;bullpen=warm&&!protectOne;
        pitchMode=true;
        seed=warm?(protectOne?1723:7161):Draw18(unchecked(971+book.pitchGames*3571),false);
        history=default;read=default;delivery=default;kick=default;

        var role=protect?Match.Role.Closer:bullpen?Match.Role.Starter:selectedDuty;
        m=Match.Pitching(seed,role,protect);
        StartJournal();FX(0);
        if(m.Mine)OnMound();
        else {
            // Keep exactly the standard innings and RNG sequence. A reliever
            // opens on the score at handoff, not a tour of all prior at-bats.
            for(int i=0;i<512&&!m.Done&&!m.MyPitch;i++)m.Auto();
            Go(Phase.Auto);autoTimer=ReliefIntro;
            Bookmark();
            if(qa)Debug.Log($"KB06 START {selectedDuty} inning={m.Inning} score={m.Ours}-{m.Theirs} intro={autoTimer:F2} mine={m.MyPitch}");
        }
    }
    void OnMound(){
        if(!m.MyPitch)return;
        last="";kick=default;pitchHit=0;
        PreloadPlayer(m.Order-1);
        Go(Phase.Ready);
        if(qa)Debug.Log($"KB06 READY role={m.Assignment} order={m.Order} inning={m.Inning} pitches={m.Pitches} B{m.Balls} S{m.Strikes} O{m.Outs}");
    }
    bool MoundGesture(Vector2 pos,int action){
        if(phase!=Phase.Ready&&phase!=Phase.Recap)return false;
        if(action==0){
            if(pos.y<457||pos.y>Bottom+12||pos.x<0||pos.x>540)return false;
            fromCall=phase==Phase.Recap;
            if(fromCall){
                if(age<.29f||!m.MyPitch)return false;
                int held=finger;MoundNext();finger=held;
                if(phase!=Phase.Ready)return true;
            }
            start=pos;pressed=aiming=true;
            strokeEpoch=Time.unscaledTimeAsDouble;flick.Begin(pos,GestureNow);return true;
        }
        if(!aiming||!pressed)return false;
        if(action!=3)flick.Move(pos,GestureNow,action==2);
        if(flick.Valid&&message=="공을 위로 밀어 놓으세요")noticeUntil=0;
        if(action<2)return true;
        aiming=pressed=false;
        if(action==2&&m.MyPitch&&flick.Valid&&pos.y<flick.Anchor.y-25)LetGo(ArmedRoll());
        else if(action==2&&!flick.Withdrawn&&(!fromCall||(pos-start).sqrMagnitude>42*42))Notice("공을 위로 밀어 놓으세요",1.1f);
        return true;
    }
    void LetGo(Delivery toss){
        if(phase!=Phase.Ready||!m.MyPitch)return;
        if(message=="공을 위로 밀어 놓으세요")noticeUntil=0;
        CountUse(toss);delivery=toss;rollOrigin=Pull();
        read=PlateRead.Judge(toss,history,seed,m.Order,m.Balls,m.Strikes);
        history.Add(toss);
        pitchNo++;trial++;pitchHit=0;strikeDelay=0;
        kick=read.flight;result=kick.result;
        hook=0;lane=-toss.Target;kickedAt=1;rollTime=toss.Travel;wind=0;
        maxPitch=Max(maxPitch,RoundToInt(toss.speed));
        FX(7,.72f);Go(Phase.Roll);
        if(qa)Debug.Log($"KB06 ROLL {pitchNo} order={m.Order} lane={toss.Target:F3} speed={toss.speed:F1} bend={toss.bend:F3} guess={read.guess:F3} kick={read.swing}/{read.contact} {result}");
    }
    float strikeDelay;
    // Absorb dropped time on the first contact tick, before either the
    // ball or the instep advances. Swing outcome and pitch logic are final.
    float StrikeTime=>age-delivery.Travel-(read.contact?strikeDelay:0);
    void StepMound(){
        switch(phase){
        case Phase.Roll:
            if(age>=delivery.Travel&&pitchHit==0){
                pitchHit=1;
                strikeDelay=Max(0,age-delivery.Travel-.022f);
                if(read.contact)FX(2,.64f);else if(read.swing)FX(7,.34f);
            }
            if(StrikeTime>=(read.Live?.147f:.34f)){
                if(read.Live){catchFx=false;Go(Phase.Field);}
                else ClosePitch();
            }
            break;
        case Phase.Field:
            FieldStep21();
            break;
        case Phase.Recap:
            if(age>(m.LastRuns>0?2.34f:changeBatter?1.74f:1.21f))MoundNext();
            break;
        }
    }
    bool changeBatter=>result!=Result.Ball&&result!=Result.Foul&&result!=Result.Strike;
    bool gotOut=>result==Result.GroundOut||result==Result.FlyOut||result==Result.Strikeout;
    bool changeSides=>gotOut&&m.LastOuts==2;
    void CommitPitch21(){
        result=m.Play(kick.result);
        streakK=m.StrikeRun;
        if(!practice)Bookmark();
        if(m.Done&&!practice)Settle(false);
    }
    void ClosePitch(){
        if(!pitchMode||phase!=Phase.Roll&&phase!=Phase.Field)return;
        if(!Ruled21){
            if(!m.MyPitch)return;
            CommitPitch21();
        }
        Go(Phase.Recap);
        if(result==Result.Strikeout){FX(5,.84f);FX(14,.42f);}
        else FX(gotOut||result==Result.Strike?1:result==Result.Ball||result==Result.Foul?0:6,.69f);
        if(qa)Debug.Log($"KB06 RESOLVE {result} outs={m.Outs} next={m.Order} bases={m.Bases} record={m.Faced}/{m.Ks}/{m.Conceded} auto={!m.Mine} done={m.Done}");
    }
    void MoundNext(){
        if(phase!=Phase.Recap)return;
        if(bullpen&&changeSides){
            m=Match.Pitching(seed,Match.Role.Starter);
            OnMound();return;
        }
        if(m.Done){
            if(protect){Go(Phase.Final);FX(m.Ours>m.Theirs?5:6);}
            else Finish();
        }else if(m.MyPitch)OnMound();
        else {last="";Go(Phase.Auto);autoTimer=.16f;}
    }
    static int ArmCredit(Match match)=>new MatchCredit(match).Total;
    void SettleStaff(){
        if(awarded||practice||protect||bullpen||!FreeRound||!m.Done||!m.OnStaff)return;
        awarded=true;int before=book.Bank;
        gain=ArmCredit(m);
        points=Min(300000000,points+gain);level=Min(10,1+points/100);
        int prior=book.armHonours;book.AwardArm(m);armUnlocks=book.armHonours&~prior;
        book.pitchGames++;book.outsPitched+=m.Retired;book.strikeouts+=m.Ks;
        book.hitsAllowed+=m.Allowed;book.runsAllowed+=m.Conceded;book.walksIssued+=m.Walked;
        book.careerPitches+=m.Pitches;book.xp=points;
        earned=book.Bank-before;pendingSave=!Save()&&store.Retryable;
        if(qa)Debug.Log($"KB06 PAID role={m.Assignment} gain={gain} pitchGames={book.pitchGames} bank={book.Bank} revision={book.revision} pending={pendingSave}");
    }
}
}
