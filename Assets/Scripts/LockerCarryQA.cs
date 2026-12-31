#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
namespace KickAndBall {
public sealed partial class Game {
    string oldMatches;int startingRevision,startingXp;
    string ProgressSignature(){
        string sign="";
        foreach(string p in new[]{Path.Combine(profileRoot,"Player02","wings0.json"),Path.Combine(profileRoot,"Player02","wings1.json"),
            SlotName(0),SlotName(1),RosterFile,SwitchFile})
            sign+=Path.GetFileName(p)+":"+(File.Exists(p)?Hash128.Compute(File.ReadAllText(p)).ToString()+"@"+File.GetLastWriteTimeUtc(p).Ticks:"none")+"\n";
        return sign;
    }
    bool LockerCarryQA(){
        bool resuming=scenario=="lockerresume";
        bool oldSeason=scenario=="lockerold";
        bool second=scenario=="lockeragain";
        bool opening=scenario=="lockeropening";
        bool returning=scenario=="lockercarry";
        if(!resuming&&!oldSeason&&!second&&!opening&&!returning)return false;
        if(clock>25){Check03(false,"carry timeout "+stage+" "+phase);Finish03();return true;}
        if(clock<.49f||clock<nextPanel)return true;
        nextPanel=clock+.49f;
        void Back()=>Keys(true,false,false,false,false);
        if(opening){
            switch(stage++){
                case 0:
                    Check03(Editing&&freshPlayer&&uniforms.Sequence==0,"journal fresh QA");
                    // State produced by the title of the version before player registration.
                    Go(Phase.Title);StartMatch();break;
                case 1:if(phase==Phase.Auto)PressOn(AdvanceFace);break;
                case 2:Check03(phase==Phase.Ready&&m.Mine,"first plate");BackToTitle();break;
                case 3:
                    Check03(HasResume&&!uniforms.Found&&book.games==0&&book.revision==0,"first game journal");
                    Debug.Log($"KB11 JOURNAL first game sequence={serialPage} turn={pendingRound.tape.Length} inning={pausedMatch.Inning} career={book.revision}");
                    Snap("existing");break;
                default:Finish03();break;
            }
            return true;
        }
        if(second){
            Check03(!Editing&&phase==Phase.Title&&uniforms.Sequence==1&&PlayerName=="한별"&&PlayerNumber=="23"&&
                player.style==1&&player.hair==1&&player.eyes==3&&selectedDuty==Match.Role.Starter,"restart lost uniform or role");
            if(stage++==0)Snap("restart");else Finish03();
            return true;
        }
        if(returning){
            switch(stage++){
                case 0:Check03(phase==Phase.Title&&HasResume&&uniforms.Sequence==1&&player.style==2&&PlayerNumber=="68"&&
                    PlayerName=="새별킥볼왕","reopen both files");Snap("saved");break;
                case 1:Tap(270,Bottom-206);break;
                case 2:
                    Check03(phase==Phase.Ready&&m.Mine&&m.Inning==1&&book.revision==0,"resume after two launches");
                    Debug.Log($"KB11 RESUME restored {PlayerName} {PlayerNumber} turn={m.Tape.Length} mine={m.Mine} inning={m.Inning} career={book.revision}");
                    Snap("atbat");break;
                default:Finish03();break;
            }
            return true;
        }
        void Unchanged(){
            Check03(ProgressSignature()==oldMatches&&book.revision==startingRevision&&book.xp==startingXp,"player edit changed match data");
        }
        switch(stage++){
            case 0:
                Check03(phase==Phase.Title&&!Editing&&!uniforms.Found&&player.Equals(Athlete.Original),"forced legacy creation");
                Check03(resuming?HasResume&&book.games==0:book.series.Exists&&!HasResume,"fixture mismatch");
                oldMatches=ProgressSignature();startingRevision=book.revision;startingXp=book.xp;
                Debug.Log($"KB11 EXISTING career={startingRevision} xp={startingXp} resume={HasResume} games={book.games} series={book.series.played}");
                Snap("before");break;
            case 1:PressOn(LobbyFace(LobbyItem.Player));break;
            case 2:if(!resuming)PressOn(EditPlayer);break;
            case 3:
                Check03(Editing&&!freshPlayer&&editingWhileAway==resuming,"previous career edit");
                draftName="　";PressOn(SignSave);break;
            case 4:Check03(Editing&&!string.IsNullOrEmpty(lockerError)&&uniforms.Sequence==0,"empty allowed");
                Snap("invalidname");break;
            case 5:focusRequest=0;draftName="새별킥볼왕";draftNumber="00";PressOn(SignSave);break;
            case 6:Check03(Editing&&uniforms.Sequence==0&&!string.IsNullOrEmpty(lockerError),"zero");
                Snap("invalidnumber");break;
            case 7:
                Unchanged();focusRequest=0;draftNumber="68";draft.number=68;
                PressOn(StyleFace(2));PressOn(DyeFace(4,true));PressOn(DyeFace(1,false));
                Debug.Log("KB11 INJECT stopping first promotion. Expect WriteFailed with no profile change before explicit retry.");
                uniforms.BeforeCommit=()=>throw new IOException("QA write stopped");
                PressOn(SignSave);break;
            case 8:
                Check03(Editing&&showRetryChoice&&uniforms.Sequence==0&&player.Equals(Athlete.Original),"failed save mutated player");
                Unchanged();Snap("retry");break;
            case 9:uniforms.BeforeCommit=null;PressOn(SignSave);PressOn(SignSave);break;
            case 10:
                Check03(phase==(resuming?Phase.Title:Phase.Clubhouse)&&HasResume==resuming&&!confirmLoss&&
                    uniforms.Sequence==1&&PlayerName=="새별킥볼왕"&&PlayerNumber=="68"&&player.style==2&&player.hair==4&&player.eyes==1,"second write");
                Unchanged();break;
            case 11:
                Unchanged();
                Debug.Log($"KB11 UNCHANGED sequence={uniforms.Sequence} before={Hash128.Compute(oldMatches)} after={Hash128.Compute(ProgressSignature())} career={startingRevision} xp={book.xp} resume={HasResume}");
                Snap("after");break;
            case 12:
                if(!resuming){Back();TapLobby(LobbyItem.Series);}
                else{Tap(270,Bottom-91);Check03(confirmLoss,"confirm expected");PressOn(LobbyFace(LobbyItem.Player));Check03(!Editing&&HasResume,"confirmation bypass");Back();}
                break;
            case 13:
                Unchanged();Check03(resuming?HasResume&&!confirmLoss&&phase==Phase.Title:phase==Phase.Series,"old journey");
                Snap("check");break;
            default:Finish03();break;
        }
        return true;
    }
}
}
#endif
