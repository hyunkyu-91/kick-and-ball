#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using System;
using UnityEngine;
using System.IO;
namespace KickAndBall {
public sealed partial class Game {
    void SimMound(Result r){
        if(phase!=Phase.Ready||!m.MyPitch){Check03(false,"sim pitch not ready");return;}
        LetGo(Delivery.Roll(17,0,750));
        kick=new Kick{result=r};ClosePitch();MoundNext();
    }
    string Ledger()=>ReviewScore()+" "+m.Tape+" "+m.Pitches+" "+m.Conceded+" "+m.Retired+" "+history.count+" "+maxPitch;
    string expectedLedger=>Path.Combine(qaDir,"saved.txt");
    bool JournalQA(){
        if(scenario=="relay"||scenario=="groundfinish"||scenario=="cross")return CrossQA();
        if(scenario=="armbadge"||scenario=="armcheck")return ArmBadgeQA();
        if(scenario!="freeze"&&scenario!="renew"&&scenario!="seal"&&scenario!="reread"&&scenario!="hang"&&scenario!="rejoin"&&
           scenario!="again"&&scenario!="switchoff"&&scenario!="hitter"&&scenario!="hitterload"&&scenario!="pitchlegacy"&&scenario!="pitchcorrupt")return false;
        if(clock<.53f)return true;
        if(clock>8){Check03(false,"resume timeout");Finish03();return true;}
        if(scenario=="pitchlegacy"){LedgerCompatibility();Finish03();return true;}
        if(scenario=="pitchcorrupt"){
            Check03(HasResume&&pausedMatch.Pitches==2,"previous ticket missing");
            OpenContinuation();
            Check03(m.Pitches==2&&m.Bases==1&&m.Strikes==1&&history.count==2&&m.MyPitch,"journal recovery");
            Debug.Log($"KB06 FALLBACK generation={serialPage} pitches={m.Pitches}");
            Finish03();return true;
        }
        if(scenario=="freeze"||scenario=="hang"){
            selectedDuty=Match.Role.Starter;StartMatch();
            SimMound(Result.Single);SimMound(Result.Strike);SimMound(Result.Ball);
            Check03(m.Pitches==3&&m.Bases==1&&m.Strikes==1&&m.Balls==1&&m.MyPitch&&m.Faced==1&&history.count==3,"suspended state");
            File.WriteAllText(expectedLedger,Ledger());
            if(scenario=="hang")File.WriteAllText(SlotName(lastSide),"{ incomplete latest");
            // Touch-up without an umpire call has no history or effect on restore.
            LetGo(Delivery.Roll(-12,0,735));
            OnApplicationPause(true);
            Check03(paused&&!pressed&&m.Pitches==3&&pitchNo==4,"interrupted toss should remain uncommitted");
            Debug.Log($"KB06 SUSPEND gen={serialPage} closed={m.Pitches} flight={pitchNo} tag={gameTag} damaged={scenario=="hang"}");
            Finish03();return true;
        }
        if(scenario=="renew"||scenario=="switchoff"){
            if(stage==0){
                Check03(HasResume&&pausedMatch.Pitches==3,"offer absent");
                Snap("resume");stage=1;return true;
            }
            if(clock<1)return true;
            if(scenario=="switchoff"){
                if(stage==1){
                    Tap(60,Bottom-91);Tap(60,Bottom-91);Tap(480,Bottom-91);
                    Check03(HasResume&&!confirmLoss,"outside hit abandon");
                    Tap(253,Bottom-90);Check03(HasResume&&confirmLoss,"confirm abandon");
                    Tap(149,Bottom-208);Check03(HasResume&&!confirmLoss,"cancel abandon");
                    Tap(270,Bottom-91);Tap(270,Bottom-91);Tap(390,Bottom-206);
                    Check03(HasResume&&confirmLoss,"double tap or immediate erase");
                    Touch(new Vector2(390,Bottom-206),0);
                    stage=2;return true;
                }
                if(clock<dropReadyAt+.12f)return true;
                if(stage==2){
                    Touch(new Vector2(390,Bottom-206),2);
                    Tap(270,Bottom-91);Tap(270,Bottom-206);
                    Check03(HasResume&&confirmLoss,"early down late release or gap");
                    Snap("protected");stage=3;return true;
                }
                if(clock<dropReadyAt+.5f)return true;
                Check03(HasResume&&pendingRound.ValidFor(book)&&pausedMatch.Pitches==3,"pending game lost");
                Debug.Log("KB09 DISCARD corners, double, hold, gap ignored. Pause record valid, cancel works");
                Tap(393,Bottom-206);FindRound();
                Check03(!HasResume&&book.xp==0&&book.pitchGames==0,"abandoned round reappeared");
                Debug.Log($"KB06 ABANDON gen={serialPage} noCredit={book.xp==0}");
                Finish03();return true;
            }
            if(stage==1){Tap(253,Bottom-208);stage=2;
            Check03(m.MyPitch&&phase==Phase.Ready&&history.count==3&&m.RunnerAt(1)==1&&TicketRunners21()[0]==1&&Ledger()==File.ReadAllText(expectedLedger),"pitch resume");
            Snap("rejoined");return true;}
            if(clock<1.36f)return true;
            // Force the first promotion to fail exactly as the game closes.
            store.QABeforeSwap=()=>throw new IOException("blocked official result");
            int guard=0;
            while(!m.Done&&guard++<250){
                if(m.MyPitch&&phase==Phase.Ready)SimMound(Result.Strike);
                else AutoStep();
            }
            Check03(m.Done&&m.Retired==6&&m.Ks==6&&m.Conceded==0&&awarded&&pendingSave&&book.pitchGames==1&&book.revision==0,"unsettled final");
            File.WriteAllText(expectedLedger,Ledger());
            var completed=m;
            var slot0=File.ReadAllText(SlotName(0));var slot1=File.ReadAllText(SlotName(1));
            int closed=serialPage;
            Arm(false,false);
            Check03(ReferenceEquals(m,completed)&&pendingSave&&closed==serialPage,"next pitcher game erased pending");
            Begin(false);
            Check03(ReferenceEquals(m,completed)&&book.pitchGames==1&&book.xp==gain&&closed==serialPage&&pendingSave,"next hitter game erased pending");
            Begin(false,1);
            Check03(ReferenceEquals(m,completed)&&pendingSave&&closed==serialPage,"challenge erased pending");
            OpenDrive();
            Check03(ReferenceEquals(m,completed)&&pendingSave&&closed==serialPage,"challenge records rotated");
            Check03(slot0==File.ReadAllText(SlotName(0))&&slot1==File.ReadAllText(SlotName(1)),"pending pages changed");
            Debug.Log("KB06 RETRY official pitcher and hitter, rally, five refused while pending, both generations unchanged");
            Debug.Log($"KB06 BROKEN PROMOTION gen={serialPage} pitches={m.Pitches} award={book.xp} memory={book.pitchGames} file={book.revision} retry={pendingSave}");
            Finish03();return true;
        }
        if(scenario=="seal"){
            Check03(HasResume&&pausedMatch.Done,"unclaimed official result missing");
            OpenContinuation();
            Check03(phase==Phase.Final&&awarded&&book.pitchGames==1&&book.revision==1&&book.sealedGame==gameTag&&Ledger()==File.ReadAllText(expectedLedger),"final restored incorrectly");
            int xp=book.xp;
            awarded=false;Settle(false);FindRound();
            Check03(book.pitchGames==1&&book.xp==xp&&book.Bank==1&&book.revision==1&&awarded&&!HasResume,"paid twice after interrupted promotion");
            Snap("sealed");
            Debug.Log($"KB06 RESTORED tag={gameTag} games={book.pitchGames} revision={book.revision} xp={xp} K={book.strikeouts}");
            Finish03();return true;
        }
        if(scenario=="reread"){
            Check03(!HasResume&&book.pitchGames==1&&book.Bank==1&&book.strikeouts==6&&book.armHonours==7&&book.xp==135&&book.revision==1,"stale result offered");
            Debug.Log($"KB06 PAID ONCE revision={book.revision} total={book.pitchGames} XP={book.xp} K={book.strikeouts}");
            Finish03();return true;
        }
        if(scenario=="hitter"){
            selectedSlot=1;Begin(false);AutoStep();Pitch();
            kick=new Kick{result=Result.Foul};FinishPitch();Next();
            kick=new Kick{result=Result.Strike};FinishPitch();Next();
            kick=new Kick{result=Result.Ball};FinishPitch();
            Check03(m.Strikes==2&&m.Balls==1&&m.PA==0&&pitchNo==3,"hitter state");
            File.WriteAllText(expectedLedger,Ledger());
            TogglePause();Tap(213,694);
            Check03(phase==Phase.Title&&HasResume,"title in-memory resume");
            Snap("homeAfter");
            Finish03();return true;
        }
        if(scenario=="hitterload"){
            Check03(HasResume&&pendingRound.seat==1,"batter resume absent");
            Tap(253,Bottom-208);
            Check03(phase==Phase.Ready&&m.MyBat&&m.Order==1&&!pitchMode&&m.Strikes==2&&m.Balls==1&&Ledger()==File.ReadAllText(expectedLedger),"batter restore");
            Pitch();kick=Kick.Strike(.4f);FinishPitch();Next();
            Check03(m.Outs==1&&m.PA==1&&!m.Done&&phase==Phase.Auto,"resumed first out");
            Debug.Log($"KB06 BAT RESUME PA={m.PA} out={m.Outs} pitch={pitchNo} next={m.Order} done={m.Done}");
            Finish03();return true;
        }
        if(scenario=="rejoin"||scenario=="again"){
            Check03(!HasResume&&book.xp==0,"stale ticket");Finish03();return true;
        }
        return true;
    }
    void LedgerCompatibility(){
        string baseDir=Path.Combine(qaDir,"Player02");
        Check03(book.Opener&&book.driveRounds>0&&book.pitchGames==0,"copy old five-ball first");
        string old=JsonUtility.ToJson(book);
        int prior=book.revision,oldScore=FiveBalls.Score(book.driveBest),oldGames=book.games;
        selectedDuty=Match.Role.Closer;StartMatch();
        int guard=0;
        while(!m.Done&&guard++<250){
            if(m.MyPitch&&phase==Phase.Ready)SimMound(Result.Strike);
            else AutoStep();
        }
        var restored=new BookStore(baseDir).Read();
        Check03(restored!=null&&restored.revision==prior+1&&restored.Format==3&&restored.Opener&&restored.pitchGames==1&&restored.strikeouts==3&&restored.games==oldGames&&FiveBalls.Score(restored.driveBest)==oldScore,"upgrade lost data");
        string newest=Path.Combine(baseDir,"wings0.json");
        if(JsonUtility.FromJson<PortShell>(File.ReadAllText(newest)).format!=3)newest=Path.Combine(baseDir,"wings1.json");
        string safe=File.ReadAllText(newest);
        for(int index=0;index<=11;index++){
            var page=JsonUtility.FromJson<PortShell>(safe);
            var trial=restored.Draft();
            switch(index){
                case 0:trial.outsPitched=4;break;
                case 1:trial.strikeouts=4;break;
                case 2:trial.runsAllowed=1;break;
                case 3:trial.careerPitches=1;break;
                case 4:trial.walksIssued=-1;break;
                case 5:page.format=2;break;
            }
            page.data=JsonUtility.ToJson(trial);
            if(index>=6){
                string key=new[]{"hitsAllowed","version","cleared","longest","armHonours","armWorn"}[index-6];
                string before=page.data;
                page.data=System.Text.RegularExpressions.Regex.Replace(before,"\""+key+"\":[0-9]+,","");
                Check03(before!=page.data,"unchanged payload "+key);
            }
            page.check=Hash128.Compute(page.data).ToString();
            File.WriteAllText(newest,JsonUtility.ToJson(page));
            var b=new BookStore(baseDir);
            var oldAgain=b.Read();
            Check03(b.Recovered&&!b.Locked&&oldAgain!=null&&JsonUtility.ToJson(oldAgain)==old,"fallback "+index);
        }
        File.WriteAllText(newest,safe);
        Debug.Log($"KB06 COMPAT old={prior} new={restored.revision} from=2 to=3 K={restored.strikeouts} opener={restored.Opener} rejected=12");
    }
}
}
#endif
