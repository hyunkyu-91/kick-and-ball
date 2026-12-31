#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // Fault injection and prescribed outcomes. Never used for a gameplay film.
    string TrialReceipt=>Path.Combine(qaDir,"after-two.txt");
    string FileProof=>Path.Combine(qaDir,"ledger-final.txt");
    BookStore FreshReader()=>new BookStore(Path.Combine(profileRoot,"Player02"));
    static void NotWritableQA(){throw new IOException("Cannot promote test save.");}
    void DeskTwo(Match.Role duty,int seat){
        Check03(!HasResume&&!card.Exists,"unexpected card");
        SeriesMeeting();trialDuty=duty;trialSlot=seat;NewSeries();
        Check03(phase==Phase.Series&&card.played==0&&card.duty==duty&&card.slot==seat,"setup");
        for(int j=1;j<=2;j++){
            LaunchFixture();
            StageMatch();
            Check03(!pendingSave&&awarded&&card.played==j&&card.choice==0&&IsSeriesResult&&book.Valid(),"payout #"+j);
            OpenSeries();
        }
    }
    void CardSeed(bool arm){
        if(arm)Check03(!store.Locked&&book.Format==3&&book.armWorn==1&&book.pitchGames==1&&book.revision==3&&book.force==1&&book.xp==102,"0.5 migration from mix12");
        DeskTwo(arm?Match.Role.Starter:Match.Role.Kicker,arm?4:6);
        var before=JsonUtility.ToJson(book);
        LaunchFixture();
        Check03(phase==Phase.Series&&JsonUtility.ToJson(book)==before,"no tactic");
        int pick=arm?2:1;
        CoachPick(pick);
        string selected=JsonUtility.ToJson(book);
        store.QABeforeSwap=NotWritableQA;
        CoachPick(3-pick);
        Check03(card.choice==pick&&JsonUtility.ToJson(book)==selected&&JsonUtility.ToJson(FreshReader().Read())==selected,"failed pick rollback");
        store.QABeforeSwap=null;
        Check03(!store.Locked&&!pendingSave,"no transient lock");
        File.WriteAllText(TrialReceipt,selected);
        Snap("afterTwo");
        Debug.Log($"KB07 PICK {card.duty} stored={card.choice} denied={3-pick} profileVersion={book.Format} revision={book.revision}");
    }
    void AtTurn(){
        int i=0;
        while(phase==Phase.Auto&&i++<130)AutoStep();
        Check03(phase==Phase.Ready&&m.Mine,"no turn");
    }
    void PauseCard(){
        bool arm=card.Pitching;
        Check03(!HasResume&&card.played==2&&card.choice==(arm?2:1)&&JsonUtility.ToJson(book)==File.ReadAllText(TrialReceipt),"previous choice");
        OpenSeries();LaunchFixture();AtTurn();
        Check03(ThirdFixture&&seriesLog.applied==0,"entry");
        CoachPick(3-card.choice);
        Check03(card.choice==(arm?2:1),"locked choice");
        if(arm){
            float cap=Delivery.Ceiling(level,book.force);
            var p=RollWithPerk(0,0,1470);
            Check03(EarlyHeat&&book.armWorn==1&&Abs(p.speed-cap-5)<.001f,"+3 and +2");
            LetGo(p);kick=new Kick{result=Result.Strike};ClosePitch();MoundNext();
            Check03(!EarlyHeat&&seriesLog.applied==1&&Abs(RollWithPerk(0,0,1470).speed-cap)<.001f,"next pitch");
            File.WriteAllText(expectedLedger,Ledger());
            LetGo(RollWithPerk(0,0,1300));
        }else{
            Check03(playCall==Call.Place&&Abs(quickTouch-.016f)<.00001f,"first short perk");
            Pitch();lane=0;aiming=false;Commit(new Vector2(30,-81),.12f,0);FinishPitch();Next();AtTurn();
            Check03(!offerCall&&playCall==Call.Place&&seriesLog.applied==1&&m.PA==1,"second batter received a second offer");
            File.WriteAllText(expectedLedger,Ledger());
            Pitch();
        }
        OnApplicationPause(true);
        Check03(paused&&pitchNo==2,"second is in flight");
        var entry=ReadTicket(lastSide);
        Check03(entry!=null&&entry.ValidFor(book)&&entry.round==3&&entry.perk==card.choice&&entry.rolls==1&&entry.uses.applied==1,"last confirmed action");
        entry.seat=entry.seat==1?2:1;Check03(!entry.ValidFor(book),"wrong seat");
        entry=ReadTicket(lastSide);entry.duty=Match.Role.Closer;Check03(!entry.ValidFor(book),"wrong role");
        entry=ReadTicket(lastSide);entry.perk=3-entry.perk;Check03(!entry.ValidFor(book),"wrong option");
        Debug.Log($"KB07 HALFWAY {card.duty} revision={book.revision} actual={pitchNo} confirmed={entry.rolls} book={book.xp} ledger={serialPage}");
    }
    void DenyCard(){
        Check03(HasResume&&pendingRound.round==3&&pendingRound.rolls==1&&pendingRound.perk==card.choice&&!pausedMatch.Done,"resume #3");
        OpenContinuation();
        Check03(ThirdFixture&&pitchNo==1&&seriesLog.applied==1&&Ledger()==File.ReadAllText(expectedLedger),"changed results");
        Check03(card.Pitching?!EarlyHeat&&m.Strikes==1:m.PA==1&&playCall==Call.Place&&!offerCall,"lost perk");
        store.QABeforeSwap=NotWritableQA;
        StageMatch();
        Check03(awarded&&pendingSave&&card.Complete&&IsSeriesResult&&m.Done,"result not pending");
        var old=FreshReader().Read();
        Check03(JsonUtility.ToJson(old)==File.ReadAllText(TrialReceipt),"two-game data lost");
        var ticket=ReadTicket(lastSide);
        Check03(ticket.ValidFor(old)&&ticket.Recreate(old).Done,"no last play");
        string l=File.ReadAllText(SlotName(0)),r=File.ReadAllText(SlotName(1));
        int prior=serialPage;
        Begin(false);Arm(false,false);OpenDrive();SeriesMeeting();NewSeries();
        Check03(pendingSave&&l==File.ReadAllText(SlotName(0))&&r==File.ReadAllText(SlotName(1))&&prior==serialPage&&card.Complete,"overwrote pending entry");
        File.WriteAllText(FileProof,JsonUtility.ToJson(book));
        Snap("deferred");
        Debug.Log($"KB07 DEFER memory={card.played} disc={old.series.played} XP={book.xp} savedXP={old.xp} retained={prior}");
    }
    void AwardCard(){
        Check03(HasResume&&pausedMatch.Done&&pendingRound.round==3&&card.played==2,"unclaimed final");
        var wanted=JsonUtility.FromJson<RecordBook>(File.ReadAllText(FileProof));
        OpenContinuation();
        Check03(phase==Phase.Final&&IsSeriesResult&&awarded&&card.Complete&&!pendingSave&&book.sealedGame==gameTag,"promote final");
        Check03(wanted.revision+1==book.revision&&wanted.series.edition!=card.edition,"edition not renewed");
        wanted.revision=book.revision;wanted.series.edition=card.edition;
        Check03(JsonUtility.ToJson(wanted)==JsonUtility.ToJson(book),"different award than interrupted");
        awarded=false;Settle(false);FindRound();
        Check03(!HasResume&&awarded&&JsonUtility.ToJson(wanted)==JsonUtility.ToJson(book),"second credit");
        File.WriteAllText(FileProof,JsonUtility.ToJson(book));
        Snap("awarded");
        Debug.Log($"KB07 FINAL {card.duty} 2 -> 3 credit once XP={book.xp} games={book.games}/{book.pitchGames} revision={book.revision}");
    }
    void NextCard(){
        Check03(!HasResume&&card.Complete&&JsonUtility.ToJson(book)==File.ReadAllText(FileProof),"reload after promotion");
        var old=card;int bank=book.Bank;
        OpenSeries();PlayerPage();
        Check03(TrainOnce(true)&&book.Bank==bank-1,"between cards training");
        OpenSeries();BackToTitle();
        Check03(!seriesGame&&!keepSingle&&selectedDuty==Match.Role.Kicker&&selectedSlot==4,"quick setting leaked");
        int games=book.games;
        StartMatch();StageMatch();
        Check03(!seriesGame&&!IsSeriesResult&&book.games==games+1&&book.Bank==bank,"quick match");
        BackToTitle();OpenSeries();
        Check03(card.Report==old.Report&&card.ScoutReason==old.ScoutReason&&card.choice==old.choice&&card.seriesId==old.seriesId&&card.Interest==old.Interest,"report changed");
        var previous=book.Draft();
        SeriesMeeting();trialDuty=card.Pitching?Match.Role.Kicker:Match.Role.Closer;trialSlot=8;
        store.QABeforeSwap=NotWritableQA;NewSeries();
        Check03(phase==Phase.Staff&&JsonUtility.ToJson(previous)==JsonUtility.ToJson(book),"replacement before commit");
        store.QABeforeSwap=null;NewSeries();
        Check03(phase==Phase.Series&&card.number==old.number+1&&card.Pitching!=old.Pitching&&card.slot==8&&card.seriesId!=old.seriesId&&card.played==0&&card.choice==0,"new assignment");
        previous.revision++;previous.series=card;
        Check03(JsonUtility.ToJson(book)==JsonUtility.ToJson(previous)&&JsonUtility.ToJson(book)==JsonUtility.ToJson(FreshReader().Read()),"career data lost");
        Snap("newterm");
        Debug.Log($"KB07 CHANGE prior={old.Report} to={card.duty} bank={book.Bank} xp={book.xp} quick={games}->{book.games} armTitle={book.armWorn}");
    }
    string BookPathQA(int side)=>Path.Combine(profileRoot,"Player02","wings"+side+".json");
    void BookFork(){
        DeskTwo(Match.Role.Kicker,3);
        CoachPick(1);
        Check03(TrainOnce(true),"train A");
        int gen=book.revision;
        string ed=card.edition;
        LaunchFixture();AtTurn();
        var journal=ReadTicket(lastSide);
        Check03(journal.ValidFor(book)&&journal.round==3,"no branch");
        int side=File.ReadAllText(BookPathQA(0)).Contains(ed)?0:1;
        File.WriteAllText(BookPathQA(side),"{truncated");
        ReadBook();FindRound();
        Check03(!HasResume&&store.Recovered&&book.revision==gen-1&&book.force==0,"failed to fall back");
        Check03(TrainOnce(false)&&book.revision==gen&&book.touch==1&&card.edition!=ed&&card.choice==1,"train B");
        FindRound();
        Check03(!HasResume&&!journal.ValidFor(book),"old game offered against another training");
        Debug.Log($"KB07 FORK revision={gen} -> {gen-1} -> {gen} role={card.duty} choice={card.choice} staleResume={HasResume}");
        string clean=File.ReadAllText(BookPathQA(side));
        File.WriteAllText(BookPathQA(side),"{\"format\":5}");
        var lockTest=FreshReader();var old=lockTest.Read();
        Check03(lockTest.Locked&&old!=null&&!lockTest.Write(book)&&File.ReadAllText(BookPathQA(side))=="{\"format\":5}","future ledger overwritten");
        File.WriteAllText(BookPathQA(side),clean);
        File.WriteAllText(SlotName(0),"{\"version\":3}");
        FindRound();
        Check03(holdJournal&&store.Locked&&!HasResume&&!SaveCard(card)&&File.ReadAllText(SlotName(0))=="{\"version\":3}","future journal overwritten");
        Debug.Log("KB07 PROTECT future ledger 5 and journal 3 untouched");
    }
    void AutoSaveQA(){
        selectedSlot=9;selectedDuty=Match.Role.Kicker;StartMatch();
        AutoStep();
        Check03(phase==Phase.Auto&&!m.Mine&&m.Tape.Length==1,"opening");
        OnApplicationPause(true);
        var t=ReadTicket(lastSide);
        Check03(paused&&t.tape==m.Tape&&t.Recreate(book).Tape==m.Tape,"suspended automatic play");
        OnApplicationPause(false);TogglePause();
        AutoStep();
        string live=m.Tape;
        TogglePause();BackToTitle();
        Check03(HasResume&&pausedMatch.Tape==live,"manual pause");
        OpenContinuation();
        Check03(phase==Phase.Auto&&m.Tape==live,"wrong continuation");
        int frames=0;
        while(phase!=Phase.Final&&frames++<400){
            if(phase==Phase.Auto&&!m.Mine&&!m.Done){
                AutoStep();
                if(m.LastRuns>0&&!m.Done){
                    t=ReadTicket(lastSide);
                    var after=t.Recreate(book);
                    Check03(after!=null&&t.tape==m.Tape&&after.Ours==m.Ours&&after.Theirs==m.Theirs&&after.Bases==m.Bases,"score not saved");
                    int generation=serialPage;
                    RememberBoard();RememberBoard();
                    Check03(generation==serialPage,"duplicate page on pause");
                    File.WriteAllText(expectedLedger,Ledger());
                    Debug.Log($"KB07 SCORE frame={m.Inning} {m.Ours}-{m.Theirs} bases={m.Bases} tape={m.Tape.Length} gen={generation}");
                    return;
                }
            }else ScriptTurn();
        }
        Check03(false,"must include auto score");
    }
    void RestoreScoreQA(){
        Check03(HasResume&&!pausedMatch.Done,"paused score missing");
        OpenContinuation();
        Check03(Ledger()==File.ReadAllText(expectedLedger)&&!awarded,"wrong automatic scoreboard");
        Debug.Log($"KB07 SCORE AFTER RELAUNCH frame={m.Inning} {m.Ours}-{m.Theirs} bases={m.Bases} tape={m.Tape.Length} gen={serialPage}");
        StageMatch();Check03(book.games==1&&book.Bank==1&&!pendingSave,"score re-entry");
    }
    bool CardRecovery(){
        if(scenario!="autopoint"&&scenario!="readscores"&&scenario!="seedbat"&&scenario!="seedarm"&&scenario!="pausecard"&&scenario!="denycard"&&scenario!="awardcard"&&scenario!="changecard"&&scenario!="fork")return false;
        if(clock<.54f)return true;
        try{
            switch(scenario){
                case "seedbat":case "seedarm":CardSeed(scenario=="seedarm");break;
                case "pausecard":PauseCard();break;
                case "denycard":DenyCard();break;
                case "awardcard":AwardCard();break;
                case "changecard":NextCard();break;
                case "fork":BookFork();break;
                case "autopoint":AutoSaveQA();break;
                case "readscores":RestoreScoreQA();break;
            }
        }catch(Exception e){Debug.LogException(e);Check03(false,"interrupted fault test");}
        Finish03();
        return true;
    }
}
}
#endif
