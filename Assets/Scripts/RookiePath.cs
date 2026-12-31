using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    RookieStore18 pass18;
    Debut18 data18,fit18;
    Page18 page18;
    string root18;
    bool legacy18,guard18,drawer18,editingLater18,drag18,rotating18;
    float oldClock18,seqClock18,rotateStart18;
    int tab18,choice18,spot18,sort18,soundStep18=-1;
    string warning18="";
    float warnTill18;
    RecordBook frozen18;
    readonly List<int> ink18=new List<int>();
    bool RookieLook=>pass18!=null&&data18!=null;
    bool Story18=>RookieLook&&page18!=Page18.Off;
    bool Editing18=>Story18&&page18==Page18.Create;
    bool ShowName18=>Editing18;
    bool Drilling18=>page18==Page18.Test||page18==Page18.KickLesson||page18==Page18.PitchLesson;
    int HomeClub18=>RookieLook&&data18.Signed?data18.club:-1;
    int slate18;
    int AwayClub18=>HomeClub18<0?-1:RookieClubs.Opponent(HomeClub18,slate18);
    Debut18 Appearance18=>Editing18&&fit18!=null?fit18:data18;
    int Skin18=>RookieLook?Appearance18.skin:0;
    int Face18=>RookieLook?Appearance18.face:0;
    bool Female18=>RookieLook&&Appearance18.female;
    bool Left18=>RookieLook&&Appearance18.left;
    bool BlockWrites18=>RookieLook&&(guard18||pass18.Blocked||pass18.Conflict||store==null||store.Locked||store.Conflict||holdJournal);
    bool FirstDeal18=>RookieLook&&data18.Assigned&&!data18.settled;
    int Fixtures18=>book==null?0:book.games+book.pitchGames;
    int Club18=>Max(0,data18.club);
    int Preview18=>data18.peek<0?data18.PreferredRole:data18.peek;
    string HomeName18=>HomeClub18<0?"민트 윙스":RookieClubs.Name(HomeClub18);
    string AwayName18=>AwayClub18<0?"레드 볼츠":RookieClubs.Name(AwayClub18);
    string HomeShort18=>HomeClub18<0?"윙스":RookieClubs.Short(HomeClub18);
    string AwayShort18=>AwayClub18<0?"볼츠":RookieClubs.Short(AwayClub18);
    RecordBook DealStats18=>data18.settled?(frozen18??(frozen18=JsonUtility.FromJson<RecordBook>(data18.finalStats))):book;
    // The player, score and journal roots must agree before any of the three readers runs.
    void SelectSlot18(){
        if(qa&&!(Arg("-kb03")??"").StartsWith("debut",StringComparison.Ordinal))return;
#if UNITY_EDITOR
        if(UnityEditor.SessionState.GetBool(OpenLockerOnce,false))return;
#endif
        root18=profileRoot;
        legacy18=MightHaveRecord(Path.Combine(root18,"single-role.txt"))||Pref("games")>0||Pref("xp")>0;
        for(int i=0;i<2;i++)
            legacy18|=MightHaveRecord(Path.Combine(root18,"Uniform01","player"+i+".json"))||
                      MightHaveRecord(Path.Combine(root18,"Player02","wings"+i+".json"))||
                      MightHaveRecord(Path.Combine(root18,"Running05","field"+i+".json"));
        SelectRookie18(Stamp18(1)>Stamp18(0)?1:0);
    }
    void Protect18(){
        if(!RookieLook)return;
        guard18=true;store?.SessionOnly();
        // Never abandon an unsaved last play. Switching files is deliberately
        // disabled while unwrittenFinal has the only copy of the last decision.
        // Never modify either journal slot when protection is active.
        pendingSave=false;pendingRound=null;pausedMatch=null;confirmLoss=false;
    }
    void Boot18(){
        player=data18.look;
        guard18=store==null||book==null||pass18.Blocked||pass18.Conflict||store.Locked||store.Conflict||holdJournal||
            ((Fixtures18>0||HasResume)&&!data18.Assigned)||
            (data18.settled&&Fixtures18<data18.GamesInDeal)||(!data18.settled&&Fixtures18>data18.GamesInDeal)||
            (data18.Assigned&&!data18.settled&&(data18.arm?book.games>0:book.pitchGames>0));
        if(!guard18&&data18.Assigned){
            if(HasResume&&!data18.settled&&(pendingRound.duty!=(Match.Role)data18.duty||pendingRound.seat!=data18.slot))guard18=true;
            if(!guard18){
                if((HasResume||Fixtures18>0)&&data18.page!=Page18.Career&&!Change18(Page18.Career,false))guard18=true;
                if(!guard18){
                    CloseDeal18();
                    // A missing reserve after settlement must be repaired before writing any new games.
                    if(!VerifyReserve18())guard18=true;
                    if(!guard18)RestoreDuty18();
                }
            }
        }
        if(guard18)Protect18();
        Show18(data18.seq==0&&!guard18&&!legacy18?Page18.Rewind:Page18.Title);
        if(pass18.Recovered)Alert18("직전 신인 기록을 복구했어요.",5);
    }
    void Alert18(string s,float span=2.8f){warning18=s;warnTill18=clock+span;}
    bool Write18(Debut18 newer){
        if(BlockWrites18||!pass18.Commit(newer)){
            if(BlockWrites18)Protect18();
            Alert18(guard18?"기록 보호 중입니다. 게임을 다시 열어 주세요.":"저장하지 못했어요. 다시 시도해 주세요.",4);
            if(qa)Debug.LogWarning($"KB18 WRITE STOP {newer.page} {newer.seq} protected={guard18} stage={pass18?.LastIssue}");
            return false;
        }
        data18=newer;
        if(qa&&pass18.RetryCount>0)Debug.Log($"KB21 REGISTER retries={pass18.RetryCount} page={data18.page} seq={data18.seq}");
        if(qa)Debug.Log($"KB18 COMMIT page={data18.page} seq={data18.seq} count={data18.N} arm={data18.arm} club={data18.club} duty={data18.duty} slot={data18.slot} signed={data18.Signed} settled={data18.settled}");
        return true;
    }
    bool Change18(Page18 next,bool show=true,Action<Debut18> act=null){
        var d=data18.Copy();d.page=next;act?.Invoke(d);
        if(!Write18(d))return false;
        if(show)Show18(next);return true;
    }
    void Show18(Page18 next){
        bool fromFilm=page18==Page18.Rewind;
        if(fromFilm){StopFilm20();backGuard20=clock+.38f;}
        if(Editing18){releaseKeyboard=true;ClearNameCommit();ClearFitting();ForgetUnusedPlayers();}
        warning18="";drawer18=false;rotating18=drag18=false;pressed=aiming=false;finger=-1;
        if(next!=Page18.Ledger)statement18=false;
        page18=next;soundStep18=-1;
        oldClock18=seqClock18=clock;warnTill18=0;
        if(fromFilm&&next==Page18.Create)seqClock18+=.16f;
        if(next!=Page18.Signature)ink18.Clear();
        Go(Phase.Title);
        if(next==Page18.Rewind)StartFilm20();
        if(qa)Debug.Log($"KB18 SCENE {clock:F2} {next}");
        if(next==Page18.Create){
            tab18=0;turning20=false;fit18=data18.Copy();player=data18.look;EnterSigning(true);
        }else if(next==Page18.KickLesson||next==Page18.PitchLesson)PrepDrill18(next==Page18.PitchLesson,false,0);
        else if(next==Page18.Choose)choice18=-1;
        else if(next==Page18.Test)PrepDrill18(data18.arm,true,data18.N);
        else if(next==Page18.Meeting)spot18=data18.Preferred;
        else if(next==Page18.Welcome){ApplyWardrobe(true);FX(5,.54f);}
        else if(next==Page18.Report||next==Page18.Pass)FX(1,.8f);
        else if(next==Page18.Career){
            page18=Page18.Off;RestoreDuty18();lastMenuSpot=at;nextMenuPress=MenuNow+.32;guardedPage=phase;
        }
    }
    bool filmToSigning18,watched18;
    void EndOpening18(){
        if(page18!=Page18.Rewind)return;
        watched18=true;
        bool sign=filmToSigning18;filmToSigning18=false;
        if(!sign)Show18(Page18.Title);
        else if(!Change18(Page18.Create)){
            // A watched movie stays watched. Allow retry without replaying it.
            string why=warning18;
            Show18(Page18.Title);
            Alert18(string.IsNullOrEmpty(why)?"선수 등록을 시작하지 못했어요. 저장을 확인해 주세요.":why,4);
        }
    }
    void Enter18(){
        if(guard18){Alert18("신인 기록을 보호 중입니다. 손상된 파일은 덮어쓰지 않아요.");return;}
        if(data18.seq==0){
            // Returning KB17 players get a direct way back to their old roster.
            // If they start a new career, play the introduction before registration.
            if(legacy18&&!watched18){
                filmToSigning18=true;Show18(Page18.Rewind);return;
            }
            if(!Change18(Page18.Create))return;
        }
        else if(data18.page==Page18.Career&&Fixtures18==0&&!HasResume&&data18.Assigned)Show18(Page18.Lineup);
        else Show18(data18.page);
    }
    void Register18(Athlete a){
        Debut18 n=fit18.Copy();n.look=a;
        n.page=editingLater18?Page18.Career:Page18.Pass;
        if(!Write18(n)){lockerError=warning18;return;}
        player=a;temporaryLook=false;ApplyWardrobe(true);
        editingLater18=false;Show18(n.page);
    }
    void EditProfile18(){
        // The role page is independent of cosmetic changes and of the regional team.
        rwTraining=false;editingLater18=true;Show18(Page18.Create);
    }
    void AbandonEdit18(){
        if(inputFocus!=0||focusRequest>0||waitingForName||writingLook||CompositionEnding){SigningBack();return;}
        if(!RememberDraft18())return;
        var later=editingLater18;editingLater18=false;player=data18.look;
        Show18(later?Page18.Career:data18.page==Page18.Pass?Page18.Pass:Page18.Title);
    }
    bool RememberDraft18(){
        if(!Editing18||editingLater18||data18.page!=Page18.Create||guard18||fit18==null)return true;
        var n=fit18.Copy();n.seq=data18.seq;n.look=draft;
        if(Athlete.CleanName(draftName,out string name))n.look.name=name;
        if(Athlete.ReadNumber(draftNumber,out int num))n.look.number=num;
        if(!n.look.Valid||JsonUtility.ToJson(n)==JsonUtility.ToJson(data18))return true;
        if(!Write18(n))return false;
        fit18=n.Copy();return true;
    }
    void DrillLearned18(bool arm){
        var dest=arm?Page18.Choose:Page18.PitchLesson;
        if(!Change18(dest))drill18.sent=false;
    }
    int PriorScore18(int i)=>i>=0&&i<data18.N?data18.results[i].score:0;
    bool KeepMark18(){
        var a=drill18;
        if(page18!=Page18.Test)return true;
        if(a==null||!a.exam||a.arm!=data18.arm)return false;
        if(a.mark==null)return data18.N==a.index;
        if(data18.N==a.index+1)return data18.results[a.index]==a.mark;
        if(data18.N!=a.index||a.index<0||a.index>4)return false;
        var next=new DrillMark18[data18.N+1];
        Array.Copy(data18.results,next,data18.N);next[data18.N]=a.mark;
        return Change18(next.Length==5?Page18.Report:Page18.Test,false,d=>d.results=next);
    }
    void DrillScored18(DrillMark18 mark){
        var d=drill18;
        if(page18!=Page18.Test||d==null)return;
        if(mark==null||mark!=d.mark||!KeepMark18()){d.sent=false;return;}
        if(data18.N==5)Show18(Page18.Report);
        else {PrepDrill18(data18.arm,true,data18.N);seqClock18=clock;pressed=false;finger=-1;}
    }
    void Interrupt18(){
        if(!Story18)return;
        if(Drilling18){
            if(KeepMark18()){
                if(page18==Page18.Test&&data18.page==Page18.Report)Show18(Page18.Report);
                else CancelDrill18();
            }
            else Alert18("평가 저장 대기 중입니다. 결과 화면에서 다시 시도해 주세요.",5);
        }
        if(Editing18)RememberDraft18();
        drag18=rotating18=pressed=false;finger=-1;
    }
    void Leaving18(){if(Story18)Interrupt18();}
    void Update18(){
        float dt=Max(0,clock-oldClock18);oldClock18=clock;
        if(guard18){
            if(page18!=Page18.Title){
                editingLater18=false;player=data18.look;
                Show18(Page18.Title);
            }
            return;
        }
        if(drawer18)return;
        if(Editing18){StepSigning();return;}
        if(Drilling18){
            StepDrill18(dt);
            if(page18==Page18.Test&&drill18.mark!=null&&drill18.index==data18.N&&
                (string.IsNullOrEmpty(warning18)||clock>warnTill18))KeepMark18();
            return;
        }
        switch(page18){
            case Page18.Rewind:
                TickFilm20();break;
            case Page18.Draft:
                Cue18(.24f,0,14,.36f);
                for(int i=0;i<8;i++)Cue18(.64f+i*.18f,1+i,2,.26f);
                Cue18(2.26f,9,1,.72f);
                if(age>4.3f&&clock>warnTill18)Change18(Page18.Market);break;
            case Page18.Tunnel:
                Cue18(.31f,0,8,.41f);Cue18(1.48f,1,14,.61f);
                if(age>2.7f&&clock>warnTill18)Change18(Page18.Lineup);break;
            case Page18.Lineup:Cue18(.32f,0,14,.58f);break;
        }
    }
    void Cue18(float t,int step,int id,float vol){
        if(age<t||soundStep18>=step)return;
        soundStep18=step;
        // After a hitch or focus change, retire elapsed cues without stacking them.
        if(page18==Page18.Rewind&&age-t>.102f){lateCues20++;return;}
        FX(id,vol);
    }
    float Audience18(){
        if(page18==Page18.Rewind)return Stands20(age);
        if(page18==Page18.Draft||page18==Page18.Welcome)return .13f;
        if(page18==Page18.Tunnel)return .25f*SmoothStep(.1f,1,age/2.4f);
        if(page18==Page18.Lineup)return .23f;
        if(page18==Page18.Title)return .036f;
        return 0;
    }
    void RestoreDuty18(){
        if(!RookieLook||!data18.Assigned)return;
        if(data18.settled&&File.Exists(RosterFile)){ReadRole();return;}
        selectedDuty=(Match.Role)data18.duty;selectedSlot=data18.slot;
    }
    // Vary only new officials in the rookie deal. Match.Ticket stores the final seed.
    // This stride preserves the guided course modulo 10007, without fixing any winning side.
    int Draw18(int initial,bool warm){
        if(!FirstDeal18||warm||clutch||seriesGame||Fixtures18>=data18.GamesInDeal)return initial;
        return initial+10007*(1+data18.seed%100000);
    }
    bool StartAllowed18(){
        if(!RookieLook)return true;
        RetrySave();
        if(BlockWrites18||pendingSave||!data18.Assigned||HasResume||!VerifyReserve18()){
            Notice("저장 상태 또는 진행 중인 경기를 확인해 주세요.",3);return false;
        }
        CloseDeal18();
        if(FirstDeal18){
            if(Fixtures18>=data18.GamesInDeal){Notice("계약 정산을 저장한 뒤 새 경기를 시작할 수 있어요.");return false;}
            RestoreDuty18();
            if(data18.arm!=(selectedDuty!=Match.Role.Kicker)||selectedDuty!=(Match.Role)data18.duty||selectedSlot!=data18.slot)return false;
        }
        return true;
    }
    void Launch18(){
        if(page18!=Page18.Lineup||!data18.Assigned)return;
        if(!StartAllowed18()||!MayBegin(false)){
            if(BlockWrites18)Protect18();
            Alert18("경기를 시작할 수 없어요. 저장 상태를 확인해 주세요.",4);
            return;
        }
        if(data18.page!=Page18.Career&&!Change18(Page18.Career,false))return;
        Show18(Page18.Career);
        if(!HasResume)StartMatch();
        if(qa)Debug.Log($"KB18 START role={selectedDuty} slot={selectedSlot} pitch={pitchMode} phase={phase}");
    }
    bool VerifyReserve18(){
        if(!RookieLook||!data18.settled)return true;
        if(pass18.HasTwin(data18))return true;
        return !guard18&&Write18(data18.Copy())&&pass18.HasTwin(data18);
    }
    void CloseDeal18(){
        if(!FirstDeal18||BlockWrites18||Fixtures18!=data18.GamesInDeal||pendingSave||string.IsNullOrEmpty(book.sealedGame))return;
        // Verify the three fixtures actually reached the score file. Session-only
        // progress or a failed promotion cannot close the independent contract.
        var mirror=new BookStore(Path.Combine(profileRoot,"Player02"));
        var onDisk=mirror.Read();
        if(mirror.Locked||onDisk==null||onDisk.sealedGame!=book.sealedGame||onDisk.revision!=book.revision||
           onDisk.games!=book.games||onDisk.pitchGames!=book.pitchGames||onDisk.games+onDisk.pitchGames!=data18.GamesInDeal)return;
        var d=data18.Copy();
        d.settled=true;d.finalStats=JsonUtility.ToJson(onDisk);d.page=Page18.Career;
        if(Write18(d)){
            frozen18=onDisk.Draft();
            Notice(VerifyReserve18()?"데뷔 3경기 정산 완료   ·   홈의 구단명을 눌러 확인":"정산 복구본 저장 대기 중",4);
        }
        else Notice("계약 정산 저장 대기 중",4);
    }
    void NewSign18(){
        if(data18.Signed||page18!=Page18.Signature||data18.club<0)return;
        if(!EnoughInk18()){Alert18("서명란에 마우스로 서명해 주세요.");return;}
        var o=data18.Proposal(Club18);
        Change18(Page18.Welcome,true,d=>{
            d.ink=ink18.ToArray();d.signing=o.signing;d.salary=o.salary;d.bonus=o.bonus;
        });
    }
}
}
