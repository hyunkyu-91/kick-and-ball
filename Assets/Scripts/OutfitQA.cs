#if UNITY_EDITOR
using System.IO;
using UnityEngine;
namespace KickAndBall {
public sealed partial class Game {
    void TestNoFitting(){
        Check03(fitting==null&&lastPose==-1,"fitting texture still live");
        foreach(var item in samples)Check03(item==null,"thumbnail still live");
        foreach(var pair in kit)Check03(pair.Value!=null&&pair.Value.IsCreated(),"released atlas retained");
    }
    bool OutfitQA(){
        if(scenario!="lockerlaunch"&&scenario!="lockerloop"&&scenario!="lockercommit")return false;
        if(clock>39||frame>3000){Check03(false,"profile QA stopped "+phase+" stage "+stage);Finish03();return true;}
        if(clock<.46f||clock<nextPanel)return true;
        nextPanel=clock+.37f;
        if(scenario=="lockerlaunch"){
            if(stage==0){
                Check03(Editing&&!freshPlayer&&editingWhileAway&&
                    !UnityEditor.SessionState.GetBool(OpenLockerOnce,false),"direct link did not open once");
                oldMatches=ProgressSignature();lastTestPlayer=player;
                Snap("shortcut");
                Debug.Log($"KB11 DIRECT player={PlayerNumber} revision={book.revision} xp={book.xp} resume={HasResume}");
            }else if(stage==1){PressOn(ShirtLess);PressOn(StyleFace(2));}
            else if(stage==2)PressOn(SignCancel);
            else if(stage==3){
                Check03(phase==Phase.Title&&player.Equals(lastTestPlayer)&&oldMatches==ProgressSignature(),"shortcut touched records");
                TestNoFitting();Snap("kept");
            }else Finish03();
            stage++;return true;
        }
        if(scenario=="lockercommit"){
            switch(stage++){
                case 0:Check03(Editing&&freshPlayer,"first signup");PressFieldQA(NameField);break;
                case 1:Check03(inputFocus==1,"no name focus");SendCharacter('하');break;
                case 2:SendCharacter('늘');break;
                case 3:
                    Check03(draftName=="하늘"&&inputFocus==1,"incomplete entry");
                    PressOn(SignSave);Check03(writingLook,"text field prevents confirmation");
                    Keys(true,false,false,false,false);
                    Check03(Editing&&!writingLook&&uniforms.Sequence==0,"escape did not cancel");break;
                case 4:PressOn(SignSave);OnApplicationPause(true);OnApplicationPause(false);break;
                case 5:
                    Check03(Editing&&!writingLook&&uniforms.Sequence==0,"pause committed");
                    PressFieldQA(NameField);break;
                case 6:
                    Check03(inputFocus==1,"second focus");SendCharacter('별');break;
                case 7:
                    Debug.Log($"KB11 REFRESH focus={inputFocus} newName={draftName} frames={frame}");
                    Check03(inputFocus==1&&draftName=="별","edit existing field");
                    PressOn(SignSave);PressOn(SignSave);
                    Check03(writingLook&&inputFocus==1&&uniforms.Sequence==0,"submitted before blur");
                    break;
                case 8:
                    Check03(phase==Phase.Title&&uniforms.Sequence==1&&PlayerName=="별","direct confirm after field");
                    TestNoFitting();Snap("ok");
                    Debug.Log($"KB11 DIRECT CLICK focus={inputFocus} version={uniforms.Sequence} fps={Time.captureFramerate} ESC and pause cancelled, submitted once");break;
                default:Finish03();break;
            }
            return true;
        }
        if(stage==0){
            Check03(Editing&&freshPlayer,"empty profile");
            PressOn(SignSave);stage++;return true;
        }
        if(stage==1){
            Check03(phase==Phase.Title&&uniforms.Sequence==1,"stock");
            TapLobby(LobbyItem.Player);oldMatches=ProgressSignature();stage++;return true;
        }
        int n=(stage-2)/5,task=(stage-2)%5;
        if(n==10){
            TestNoFitting();
            bool same=new AthleteStore(profileRoot).Read().Equals(player);
            Check03(same&&oldMatches==ProgressSignature(),"permanent player record mismatch");
            Debug.Log($"KB11 LOOP preview=10 cancelled=3 temporary=1 committed={uniforms.Sequence} last={PlayerNumber} cache={kit.Count} live={LiveUniformCount()}");
            Finish03();return true;
        }
        nextPanel=clock+.24f;
        switch(task){
            case 0:
                Check03(phase==Phase.Clubhouse&&ProgressSignature()==oldMatches,"record touched during editing");
                lastTestPlayer=player;PressOn(EditPlayer);break;
            case 1:
                Check03(Editing,"edit "+n+" "+phase);
                PressOn(PoseFace(3));PressOn(StyleFace((n+1)%3));
                PressOn(DyeFace(n%5+1,true));PressOn(DyeFace((n+2)%5+1,false));
                draft.number=n+30;draftNumber=draft.Shirt;break;
            case 2:
                Check03(Editing&&player.Equals(lastTestPlayer)&&fitting!=null,"draft leaked");
                for(int j=0;j<samples.Length;j++)Check03(samples[j]!=null&&samples[j].IsCreated()&&sampleColours[j]==draft.hair*6+draft.eyes,"stale colour "+n);
                if(n==4){beforeTemp=UniformSignature();uniforms.BeforeCommit=()=>throw new IOException("player record unavailable");}
                PressOn(n%3==2?SignCancel:SignSave);
                if(n==4){
                    Touch(SignCancel.center,0);
                    Check03(pressed,"could not start hold before failed save");
                    nextPanel=clock+.62f;
                }
                break;
            case 3:
                if(n==4){
                    Check03(Editing&&showRetryChoice&&player.Equals(lastTestPlayer),"unexpected write");
                    Touch(SignOnce.center,2);
                    Check03(!writingLook&&!localOnly,"holding Cancel agreed to temporary storage");
                    Debug.Log("KB11 INJECT blocked write preserved active profile. Old press rejected. Tapping explicit once button.");
                    uniforms.BeforeCommit=null;PressOn(SignOnce);
                }
                break;
            case 4:
                Check03(phase==Phase.Clubhouse&&(n%3==2?player.Equals(lastTestPlayer):player.number==30+n),"return "+n);
                TestNoFitting();
                if(n==4){
                    string after=UniformSignature();
                    Check03(temporaryLook&&beforeTemp==after&&new AthleteStore(profileRoot).Read().Equals(lastTestPlayer),"temporary edit overwrote disk");
                    Debug.Log($"KB11 TEMP before={beforeTemp} after={after} temporary={temporaryLook} saved={lastTestPlayer.Shirt} inMemory={PlayerNumber}");
                }
                if(n==6){
                    Check03(!temporaryLook&&new AthleteStore(profileRoot).Read().Equals(player),"temp flag retained");
                    Debug.Log($"KB11 PERMANENT temporary={temporaryLook} saved={PlayerNumber}");
                }
                Check03(LiveUniformCount()<=kit.Count+1,"unreleased previews "+LiveUniformCount());
                if(n==9)Snap("last");
                break;
        }
        stage++;return true;
    }
    int LiveUniformCount(){
        int n=0;
        foreach(var rt in Resources.FindObjectsOfTypeAll<RenderTexture>())if(rt!=null&&rt.name.StartsWith("Uniform ")&&rt.IsCreated())n++;
        return n;
    }
    Athlete lastTestPlayer;
}
}
#endif
