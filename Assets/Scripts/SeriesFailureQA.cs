#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using System;
using System.IO;

namespace KickAndBall {
public sealed partial class Game {
    bool CheckpointQA(){
        if(scenario!="twice"&&scenario!="lost"&&scenario!="oldplay"&&scenario!="finishlost"&&scenario!="dropbackup"&&scenario!="readbackup")return false;
        if(clock<.55f)return true;
        try{
            switch(scenario){
                case "twice": case "lost": WriteFailures(scenario=="twice");break;
                case "oldplay": case "finishlost": RecoverFailure(scenario=="finishlost");break;
                case "dropbackup": FailedDrop();break;
                case "readbackup":
                    Check03(!HasResume&&card.played==2&&card.choice==1&&book.games==2&&JsonUtility.ToJson(book)==File.ReadAllText(FileProof),"abandoned record returned");
                    Debug.Log("KB07 ABANDON after restart: no match, 2 settled fixtures, earlier choice retained");
                    break;
            }
        }catch(Exception e){Debug.LogException(e);Check03(false,"fault injection error");}
        Finish03();
        return true;
    }
    void WriteFailures(bool allowRetry){
        DeskTwo(Match.Role.Kicker,5);
        CoachPick(2);LaunchFixture();AtTurn();
        string before=JsonUtility.ToJson(book);
        File.WriteAllText(TrialReceipt,before);
        QAJournalSwap=NotWritableQA;
        ScriptTurn();
        Check03(lostCheckpoint&&CanJournal&&PauseCheckpoint().Contains("저장 실패"),"incorrect pause promise");
        TogglePause();Snap("offline");TogglePause();
        QAJournalSwap=null;
        RememberBoard();
        Check03(!lostCheckpoint,"resave during auto");
        QAJournalSwap=()=>{if(m.Done)NotWritableQA();};
        store.QABeforeSwap=NotWritableQA;
        StageMatch();
        var archive=ReadTicket(lastSide);
        var prev=FreshReader().Read();
        Check03(pendingSave&&unwrittenFinal!=null&&lostCheckpoint&&archive!=null&&!archive.Recreate(prev).Done&&JsonUtility.ToJson(prev)==before,"dual failure");
        Check03(unwrittenFinal.ValidFor(prev)&&unwrittenFinal.Recreate(prev).Done,"final snapshot mutated");
        Snap("bothBlocked");
        Debug.Log($"KB07 BOTH last={archive.tape.Length} finalTape={m.Tape.Length} finalWrites={book.revision} inMemory={card.played} persisted={prev.series.played}");
        File.WriteAllText(expectedLedger,archive.tape);
        if(allowRetry){
            File.WriteAllText(FileProof,JsonUtility.ToJson(book));
            QAJournalSwap=null;RetrySave();
            var now=ReadTicket(lastSide);
            Check03(!lostCheckpoint&&pendingSave&&unwrittenFinal==null&&now.ValidFor(prev)&&now.Recreate(prev).Done,"retry did not restore final");
            Check03(JsonUtility.ToJson(prev)==JsonUtility.ToJson(FreshReader().Read()),"premature award");
            Debug.Log($"KB07 PRESSURE RELEASED only last play persisted gen={serialPage} rev={book.revision}");
        }
    }
    void RecoverFailure(bool done){
        Check03(HasResume&&pausedMatch.Done==done&&card.played==2&&JsonUtility.ToJson(book)==File.ReadAllText(TrialReceipt),"wrong fallback chapter");
        if(done){AwardCard();return;}
        Check03(pendingRound.tape==File.ReadAllText(expectedLedger),"stale fallback");
        int xp=book.xp;
        OpenContinuation();
        Check03(!awarded&&card.played==2&&book.xp==xp,"invented result");
        StageMatch();
        Check03(awarded&&book.xp==xp+gain&&card.Complete&&book.games==3&&!pendingSave,"replayed result");
        Debug.Log($"KB07 FALLBACK last confirmed action -> new verified final xp={xp}+{gain}={book.xp}");
    }
    void FailedDrop(){
        DeskTwo(Match.Role.Kicker,7);
        CoachPick(1);LaunchFixture();AtTurn();BackToTitle();
        int prior=book.revision,xp=book.xp;
        QAJournalSwap=NotWritableQA;
        AbandonRound();
        Check03(HasResume&&!pendingRound.abandoned&&pendingRound.ValidFor(book)&&book.revision==prior,"first write fault erased game");
        int changes=0;
        QAJournalSwap=()=>{if(++changes==2)NotWritableQA();};
        AbandonRound();
        Check03(!HasResume&&changes==2&&book.revision==prior+1&&book.xp==xp&&book.games==2&&card.played==2,"backup not written");
        QAJournalSwap=null;
        Check03(ReadTicket(lastSide).abandoned&&ReadTicket(1-lastSide)!=null&&!ReadTicket(1-lastSide).abandoned,"wrong test setup");
        File.WriteAllText(SlotName(lastSide),"{truncated");
        FindRound();
        Check03(!HasResume&&!ReadTicket(1-lastSide).ValidFor(book),"surrendered game returned");
        File.WriteAllText(FileProof,JsonUtility.ToJson(book));
        Debug.Log($"KB07 ABANDON 1st write blocked retains match; 2nd blocked + lost marker safely rotates edition {prior} -> {book.revision}");
    }
}
}
#endif
