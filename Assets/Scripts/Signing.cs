using UnityEngine;
using System;
using System.IO;
using static UnityEngine.Mathf;

namespace KickAndBall {
public sealed partial class Game {
#if UNITY_EDITOR
    public const string OpenLockerOnce="KickAndBall.Editor.OpenLockerOnce";
#endif
    AthleteStore uniforms;
    Athlete player=Athlete.Original,draft;
    bool freshPlayer,hasCareer,temporaryLook,localOnly,writingLook,editingWhileAway;
    string draftName,draftNumber,lockerError;
    string PlayerName=>player.name;
    string PlayerNumber=>player.Shirt;
    int previewPose,writeAfter,ignoreIMEUntil,dismissedEsc=-2;
    double submitAfter;
    float approachAt;
    System.Random closet;
    bool Editing=>phase==Phase.Signing;
    bool CompositionLive=>!string.IsNullOrEmpty(PendingSyllable);
    bool CompositionEnding=>CompositionLive||Time.frameCount<=ignoreIMEUntil;
    static bool MightHaveRecord(string path){
        // File.Exists returns false on access errors as well as missing files.
        try{File.GetAttributes(path);return true;}
        catch(FileNotFoundException){return false;}
        catch(DirectoryNotFoundException){return false;}
        catch(Exception e) when(MediaError(e)){return true;}
    }
    bool IsExistingCareer(){
        if(hasCareer||book.revision>0||book.games>0||book.pitchGames>0||book.xp>0||
            book.series.Exists||book.driveRounds>0||book.cleared!=0||book.badges!=0||
            store.Locked||holdJournal||HasResume||MightHaveRecord(RosterFile))return true;
        for(int i=0;i<2;i++)if(MightHaveRecord(SlotName(i))||MightHaveRecord(Path.Combine(profileRoot,"Player02","wings"+i+".json")))return true;
        return false;
    }
    bool ReadAthlete(){
        uniforms=new AthleteStore(profileRoot);
        player=uniforms.Read();
#if UNITY_EDITOR
        // Isolated Editor footage only. Never persist a staged appearance.
        if(qa&&isolatedProfile&&Arg("-kb03")=="game"&&Arg("-kbLook")=="guest17"){
            player=new Athlete{name="하늘",number=42,style=1,hair=3,eyes=2};
            Debug.Log("KB17 APPEARANCE "+player.name+" "+player.Shirt);
        }
#endif
        if(!store.Locked&&!holdJournal){
            if(uniforms.Protected)Notice("선수 정보 보호 중  ·  경기 기록은 그대로예요",5);
            else if(uniforms.Recovered)Notice("이전 선수 정보로 복구했어요",4);
        }
        if(qa)Debug.Log($"KB11 LOAD profile={uniforms.Found} generation={uniforms.Sequence} existing={IsExistingCareer()} protected={uniforms.Protected} recovered={uniforms.Recovered} continue={HasResume}");
        // Existing automated games start at their normal title screen.
        if(qa&&!RookieLook&&!((Arg("-kb03")??"").StartsWith("locker",StringComparison.Ordinal)))return false;
        return !uniforms.Found&&!IsExistingCareer();
    }
    void EnterSigning(bool first,bool direct=false){
        editingWhileAway=!first&&phase==Phase.Title&&(direct||HasResume)&&!confirmLoss;
        if(!first&&!editingWhileAway&&phase!=Phase.Clubhouse)return;
        freshPlayer=first;
        StartFitting();
        if(closet==null)closet=new System.Random();
        Go(Phase.Signing);approachAt=clock;
        if(!first)FX(0);
    }
    void StartFitting(){
        draft=player;previewPose=0;fittingYaw=0;
        draftName=draft.name;draftNumber=draft.Shirt;
        writingLook=localOnly=false;
        failedSubmission=null;changedChoiceUntil=0;
        ClearNameCommit();
        inputFocus=focusRequest=0;ignoreIMEUntil=-1;dismissedEsc=-2;
        lockerError="";
    }
    void ExitSigning(bool changed){
        writingLook=false;focusRequest=0;
        ClearNameCommit();
        ClearFitting();
        ForgetUnusedPlayers();
        releaseKeyboard=true;
        Go(freshPlayer||editingWhileAway?Phase.Title:Phase.Clubhouse);
        nextMenuPress=MenuNow+.32;
        lastMenuSpot=at;guardedPage=phase;
        if(changed){
            if(temporaryLook)Notice("선수 정보는 이번 실행에만 적용돼요",3);
            else if(!freshPlayer&&!editingWhileAway)Notice("선수 정보를 변경했어요",1.3f,true);
            FX(1);
        }else FX(0);
    }
    void PreviewChange(int next){
        previewPose=next;approachAt=clock;FX(0);
    }
    void ShuffleAppearance(){
        var previous=draft;
        do{
            draft.style=closet.Next(Athlete.Styles);
            draft.hair=closet.Next(Athlete.Hairs);
            draft.eyes=closet.Next(Athlete.Eyes);
        }while(previous.SameArt(draft));
        PreviewChange(previewPose);
    }
    void BumpNumber(int delta){
        if(!CanEditAppearance)return;
        if(Athlete.ReadNumber(draftNumber,out int current))draft.number=current;
        draft.number=(draft.number-1+delta+99)%99+1;
        draftNumber=draft.Shirt;FX(0);
    }
    bool CanEditAppearance=>!writingLook&&!waitingForName&&!CompositionEnding;
    void OnDisable(){
        if(!Editing)return;
        SuspendSigning();
        releaseKeyboard=true;
        dismissedEsc=-2;ignoreIMEUntil=-1;
    }
    void SuspendSigning(){
        writingLook=false;focusRequest=0;
        ClearNameCommit();
        finger=-1;pressed=aiming=false;
    }
    void WaitForField(){
        // Focus and IME are checked independently. Wait for both a complete
        // GUI pass and a short quiet interval after the last committed edit.
        writeAfter=Time.frameCount+2;
        submitAfter=Time.unscaledTimeAsDouble+.064d;
    }
    void RequestSigning(bool transient){
        if(!CanEditAppearance)return;
        writingLook=true;localOnly=transient;focusRequest=0;
        WaitForField();
    }
    void StepSigning(){
        WatchComposition();
        FinishName();
        if(CompositionLive){
            if(writingLook)writingLook=false;
            return;
        }
        if(!writingLook||CompositionEnding)return;
        if(inputFocus!=0){
            // A new edit wins over a pending registration. A click on
            // the save button itself may still be waiting for the first GUI pass.
            if(focusRequest==0)WaitForField();else writingLook=false;
            return;
        }
        if(Time.frameCount<writeAfter||Time.unscaledTimeAsDouble<submitAfter)return;
        writingLook=false;
        if(!Athlete.CleanName(draftName,out var name)){
            lockerError="이름은 한글·영문·숫자로 1~5자까지 가능해요";
            focusRequest=1;return;
        }
        if(!Athlete.ReadNumber(draftNumber,out int number)){
            lockerError="등번호는 1부터 99까지 쓸 수 있어요";
            focusRequest=2;return;
        }
        var active=draft;active.name=name;active.number=number;
        if(!active.Valid){lockerError="선수 정보를 한 번 더 확인해 주세요";return;}
        if(Editing18){Register18(active);return;}
        if(!localOnly){
            var code=uniforms.Write(active);
            if(qa)Debug.Log($"KB11 STORE outcome={code} generation={uniforms.Sequence} pick={active.style}/{active.hair}/{active.eyes} shirt={active.Shirt} career={book.revision}");
            if(code!=AthleteStore.Outcome.Saved){
                failedSubmission=code;
                lockerError="";
                GuardSigningActions();
                return;
            }
        }
        bool newLook=!player.SameArt(active);
        player=active;temporaryLook=localOnly;
        ApplyWardrobe(newLook);
        ExitSigning(true);
    }
    AthleteStore.Outcome? failedSubmission;
    bool offerReload=>failedSubmission==AthleteStore.Outcome.Changed;
    bool showRetryChoice=>failedSubmission.HasValue&&!uniforms.Protected;
    double changedChoiceUntil;
    bool InSigningActions(Vector2 p)=>SignSave.Contains(p)||DivideSave&&SignCancel.Contains(p);
    void GuardSigningActions(){
        // The same button can change from save to temporary or from cancel
        // to temporary. Never treat a held press or a double-click as consent.
        changedChoiceUntil=MenuNow+.34;
        if(pressed&&InSigningActions(start)){pressed=false;finger=-1;}
    }
    void LoadLatestAppearance(){
        if(!CanEditAppearance)return;
        var latest=new AthleteStore(profileRoot);
        var saved=latest.Read();
        if(latest.Protected||!latest.Found||latest.Sequence<1){
            lockerError="지금은 읽을 수 없어요  ·  편집 내용은 유지돼요";
            return;
        }
        // Only the explicit reload button can discard a conflicting draft.
        bool changed=!player.SameArt(saved);
        uniforms=latest;player=saved;temporaryLook=false;
        if(freshPlayer){editingWhileAway=true;freshPlayer=false;}
        StartFitting();
        ApplyWardrobe(changed);
        GuardSigningActions();
        PreviewChange(0);
    }
    bool SigningBack(){
        // Escape arrives via IMGUI as well as the polling input path.
        // Only one of those paths may dismiss the active field or submission.
        if(waitingForName){ForgetCandidate();dismissedEsc=Time.frameCount;return true;}
        if(CompositionEnding||Time.frameCount<=dismissedEsc+1)return true;
        if(writingLook||inputFocus!=0||focusRequest>0){
            dismissedEsc=Time.frameCount;
            SuspendSigning();
        }else if(!freshPlayer)ExitSigning(false);
        return true;
    }
    void ChooseLook(Vector2 p){
        if(Tapped(NameField,p)||Tapped(NumberField,p)){
            ForgetCandidate();writingLook=false;
            return;
        }
        if(Tapped(SignSave,p)){
            if(offerReload)LoadLatestAppearance();
            else ConfirmLook(uniforms.Protected);
            return;
        }
        if(showRetryChoice&&Tapped(SignOnce,p)){ConfirmLook(true);return;}
        ForgetCandidate();
        if(!CanEditAppearance)return;
        focusRequest=0;
        if(Tapped(ShuffleFace,p)){ShuffleAppearance();return;}
        if(Tapped(RestoreFace,p)){
            draft=player;draftName=draft.name;draftNumber=draft.Shirt;
            lockerError="";PreviewChange(0);return;
        }
        if(!freshPlayer&&(!showRetryChoice&&Tapped(SignCancel,p)||Tapped(SignBack,p))){ExitSigning(false);return;}
        if(Tapped(ShirtLess,p)||Tapped(ShirtMore,p)){
            BumpNumber(p.x<NumberField.center.x?-1:1);
            lockerError="";return;
        }
        for(int i=0;i<PoseTitles.Length;i++)
            if(Tapped(PoseFace(i),p)){PreviewChange(i);return;}
        for(int i=0;i<Athlete.Styles;i++)
            if(Tapped(StyleFace(i),p)){
                draft.style=i;
                if(previewPose==3)FX(0);else PreviewChange(previewPose);
                return;
            }
        for(int i=0;i<Athlete.Hairs;i++){
            if(Tapped(DyeFace(i,true),p)){draft.hair=i;FX(0);return;}
            if(Tapped(DyeFace(i,false),p)){draft.eyes=i;FX(0);return;}
        }
    }
}
}
