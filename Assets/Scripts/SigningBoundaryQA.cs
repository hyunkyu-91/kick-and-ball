#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;

namespace KickAndBall {
public sealed partial class Game {
    void NavigationQA(KeyCode key,char trailing='\0',bool shift=false){
        ExpectView(EventType.KeyUp,key);
        UnityEditor.EditorApplication.delayCall+=()=>{
            if(this==null||!qa||!Editing)return;
            // Unity maps Windows Home and arrow keys with the function flag.
            var modifiers=(key==KeyCode.Home||key==KeyCode.RightArrow)?EventModifiers.FunctionKey:EventModifiers.None;
            if(shift)modifiers|=EventModifiers.Shift;
            UnityEditor.EditorGUIUtility.QueueGameViewInputEvent(new Event{type=EventType.KeyDown,keyCode=key,modifiers=modifiers});
            if(trailing!='\0')UnityEditor.EditorGUIUtility.QueueGameViewInputEvent(
                new Event{type=EventType.KeyDown,keyCode=KeyCode.None,character=trailing});
            UnityEditor.EditorGUIUtility.QueueGameViewInputEvent(new Event{type=EventType.KeyUp,keyCode=key,modifiers=modifiers});
            UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
        };
    }
    string UniformSignature(){
        string folder=Path.Combine(profileRoot,"Uniform01");
        if(!Directory.Exists(folder))return "";
        var rows=Directory.GetFiles(folder);
        Array.Sort(rows,StringComparer.Ordinal);
        string signature="";
        foreach(var file in rows)signature+=Path.GetFileName(file)+File.GetLastWriteTimeUtc(file).Ticks+Hash128.Compute(File.ReadAllText(file));
        return Hash128.Compute(signature).ToString();
    }
    string beforeTemp;
    bool observedNativeComposition;
    // Only a new isolated QA directory and a dedicated Unity Editor
    // session opt into this real Game view mouse/keyboard pass.
    bool DeskSigningQA(){
        if(scenario!="lockerdesk")return false;
        if(stage==0){
            Check03(qa&&isolatedProfile&&Editing&&freshPlayer&&!hasCareer&&!uniforms.Found,"desktop isolation");
            Time.captureFramerate=0;stage++;
        }
        if(Editing&&CompositionLive&&!observedNativeComposition){
            observedNativeComposition=true;
            Debug.Log($"KB11 DESKTOP composition signal from Unity focus={inputFocus}");
        }
        Human();
        if(stage==1&&phase==Phase.Title){
            Check03(!temporaryLook&&uniforms.Sequence==1&&new AthleteStore(profileRoot).Read().Equals(player),"desktop submit");
            Debug.Log($"KB11 DESKTOP nameChars={PlayerName.Length} shirt={PlayerNumber} pose={player.style} colours={player.hair}/{player.eyes} revision={book.revision}");
            Snap("desktopTitle");stage++;
        }
        if(stage==2&&phase==Phase.Clubhouse){
            Check03(player.style>0&&PlayerName!=Athlete.Original.name&&PlayerNumber!="07"&&book.revision==0&&!HasResume,"expected hands-on change");
            Snap("desktopPass");nextPanel=clock+1;
            Debug.Log($"KB11 DESKTOP mouse + keyboard, title to booklet, generation={uniforms.Sequence} composition={observedNativeComposition}");
            stage++;
        }
        if(stage==3&&clock>=nextPanel)Finish03();
        return true;
    }
    // Simulate just the composition-string signal. Character commits
    // still enter through Unity's Game view and its real TextField.
    bool CompositionBoundaryQA(){
        if(scenario!="lockerime")return false;
        if(clock>20){Check03(false,"IME test timeout");Finish03();return true;}
        if(clock<.5f||clock<nextPanel)return true;
        nextPanel=clock+.38f;
        void Untouched(string why){
            Check03(Editing&&!writingLook&&uniforms.Sequence==0&&UniformSignature()=="","early IME write "+why);
        }
        switch(stage++){
            case 0:Check03(Editing&&freshPlayer,"IME start");PressFieldQA(NameField);break;
            case 1:Check03(inputFocus==1,"focus");SendCharacter('가');break;
            case 2:Check03(draftName=="가","first syllable");testComposition="온";break;
            case 3:
                PressOn(SignSave);Untouched("confirmed composing");
                Check03(waitingForName,"lost click");Snap("composing");break;
            case 4:
                Untouched("while composing");Keys(true,false,false,false,false);
                Check03(!waitingForName,"ESC did not cancel pending");testComposition="";break;
            case 5:Untouched("ESC");NavigationQA(KeyCode.Return,'\r');break;
            case 6:Untouched("enter alone");PressFieldQA(NameField);break;
            case 7:Check03(inputFocus==1,"reopen");testComposition="온";break;
            case 8:PressOn(SignSave);Untouched("second click");testComposition="";break;
            case 9:
                Untouched("IME cancelled");Check03(!waitingForName&&!string.IsNullOrEmpty(lockerError),"silent partial name");
                Snap("notSaved");testComposition="온";break;
            case 10:PressOn(SignSave);OnApplicationFocus(false);testComposition="";OnApplicationFocus(true);break;
            case 11:
                Untouched("focus cancelled");Check03(!waitingForName,"queued after focus lost");
                PressFieldQA(NameField);break;
            case 12:SendCharacter('가');break;
            case 13:Check03(inputFocus==1&&draftName=="가","wrong setup");testComposition="온";break;
            case 14:PressOn(SignSave);Check03(waitingForName,"last click");SendCharacter('온');break;
            case 15:Untouched("still composing with full name");Check03(draftName=="가온","committed character");testComposition="";break;
            case 16:
                Check03(!Editing&&phase==Phase.Title&&PlayerName=="가온"&&uniforms.Sequence==1&&
                    new AthleteStore(profileRoot).Read().name=="가온","complete name not committed once");
                Debug.Log("KB11 IME simulated composition. Partial submit=0, ESC=cancel, Enter alone=0, missing commit=0, focus=cancel, exact commit=가온 x1 via GameView");
                Snap("complete");break;
            default:testComposition=null;Finish03();break;
        }
        return true;
    }
    bool ReplaceNameQA(){
        if(scenario!="lockerreplace")return false;
        if(clock>21){Check03(false,"replace timeout");Finish03();return true;}
        if(clock<.45f||clock<nextPanel)return true;
        nextPanel=clock+.38f;
        if(stage<12)Check03(Editing&&UniformSignature()==""&&uniforms.Sequence==0,"early name save "+stage);
        switch(stage++){
            case 0:
                Check03(Editing&&freshPlayer,"new player");
                draftName="가온별하늘";PressFieldQA(NameField);break;
            case 1:
                Check03(inputFocus==1,"focus");
                // Inspect the pending key filter directly. Do not run a system
                // clipboard command or put QA text in the user's clipboard.
                foreach(var k in new[]{KeyCode.X,KeyCode.Z,KeyCode.Y,KeyCode.A,KeyCode.V,
                    KeyCode.Backspace,KeyCode.Delete,KeyCode.LeftArrow,KeyCode.Tab,KeyCode.Return,KeyCode.KeypadEnter}){
                    RequestSigning(false);Check03(writingLook,"submission guard "+k);
                    var e=new Event{type=EventType.KeyDown,keyCode=k,control=k>=KeyCode.A&&k<=KeyCode.Z};
                    CancelOnEdit(e);Check03(!writingLook,"shortcut submit "+k);
                    testComposition="한";ConfirmLook(false);Check03(waitingForName,"composition "+k);
                    CancelOnEdit(e);
                    Check03(waitingForName==(k==KeyCode.Return||k==KeyCode.KeypadEnter),"shortcut wait "+k);
                    ForgetCandidate();ignoreIMEUntil=-1;testComposition="";
                }
                RequestSigning(false);Check03(writingLook,"pre enter");
                lockerEvent=new Event{type=EventType.KeyDown,keyCode=KeyCode.Return};break;
            case 2:
                Check03(!writingLook&&inputFocus==0,"enter while submitting");
                NavigationQA(KeyCode.Return,'\n');break;
            case 3:Check03(Editing&&!writingLook,"enter with no field");PressFieldQA(NameField);break;
            case 4:Check03(inputFocus==1,"name refocus");testComposition="한";break;
            case 5:
                PressOn(SignSave);Check03(waitingForName,"first click");SendCharacter('Z');break;
            case 6:
                Check03(!waitingForName&&draftName.Contains("Z"),"unrelated typing kept click");
                testComposition="";OnDisable();break;
            case 7:
                Check03(inputFocus==0&&!waitingForName&&!writingLook,"disable input reset");
                draftName="가온별하늘";PressFieldQA(NameField);break;
            case 8:Check03(inputFocus==1,"refocus");NavigationQA(KeyCode.Home);break;
            case 9:NavigationQA(KeyCode.RightArrow,'\0',true);break;
            case 10:
                Check03(inputFocus==1&&selectedStart==0&&selectedEnd==1&&selectionText=="가온별하늘",
                    "select first character "+selectedStart+"-"+selectedEnd);
                testComposition="한".Normalize(System.Text.NormalizationForm.FormD);break;
            case 11:
                PressOn(SignSave);Check03(waitingForName,"replacement waiting");SendCharacter('한');break;
            case 12:
                Check03(Editing&&uniforms.Sequence==0&&draftName=="한온별하늘"&&waitingForName,"committed replacement before submit");
                testComposition="";break;
            case 13:
                Check03(phase==Phase.Title&&PlayerName=="한온별하늘"&&uniforms.Sequence==1&&
                    new AthleteStore(profileRoot).Read().Equals(player),"replacement not saved once");
                Debug.Log("KB11 REPLACE edits 11 shortcut pairs filtered. Enter waiting and unfocused no submit, new key cancelled, disable cleared, Home/Shift+Right selected 0..1 in 5 chars, NFD signal and NFC GameView commit x1.");
                Snap("replacement");break;
            default:testComposition=null;Finish03();break;
        }
        return true;
    }
    bool RetypeNameQA(){
        if(scenario!="lockerretype")return false;
        if(clock>24){Check03(false,"repeat timeout");Finish03();return true;}
        if(clock<.45f||clock<nextPanel)return true;
        nextPanel=clock+.36f;
        void Untouched(){
            Check03(Editing&&!writingLook&&!waitingForName&&imeExpected==null&&imeSyllable==null&&
                UniformSignature()==""&&uniforms.Sequence==0,"candidate retained "+stage);
        }
        switch(stage++){
            case 0:Untouched();PressFieldQA(NameField);break;
            case 1:SendCharacter('가');break;
            case 2:Check03(draftName=="가","opening syllable");testComposition="온";break;
            case 3:
                WatchComposition();SendCharacter('온');break;
            case 4:
                Check03(draftName=="가온","first composition");
                // The next candidate arrives before the updated caret.
                testComposition="다";selectionText="가";PressOn(SignSave);
                Untouched();Check03(!string.IsNullOrEmpty(lockerError),"lost stale rejection");
                testComposition="";break;
            case 5:Untouched();NavigationQA(KeyCode.Home);break;
            case 6:NavigationQA(KeyCode.RightArrow,'\0',true);break;
            case 7:
                Check03(selectedStart==0&&selectedEnd==1&&draftName=="가온","same syllable selection");
                testComposition="가";break;
            case 8:PressOn(SignSave);Check03(waitingForName,"candidate click");testComposition="";break;
            case 9:
                Untouched();Check03(!string.IsNullOrEmpty(lockerError),"cancel silently accepted");
                testComposition="가";break;
            case 10:
                PressOn(SignSave);Check03(waitingForName,"pending Escape");
                lockerEvent=new Event{type=EventType.KeyDown,keyCode=KeyCode.Escape};break;
            case 11:Untouched();testComposition="";break;
            case 12:NavigationQA(KeyCode.Home);break;
            case 13:NavigationQA(KeyCode.RightArrow,'\0',true);break;
            case 14:Check03(selectedStart==0&&selectedEnd==1,"repeat selection");testComposition="가";break;
            case 15:
                PressOn(SignSave);Check03(waitingForName,"pending repeat");SendCharacter('가');break;
            case 16:
                Check03(draftName=="가온"&&waitingForName&&sameNameCommit&&uniforms.Sequence==0,"repeat event missing");
                testComposition="";break;
            case 17:
                Check03(phase==Phase.Title&&PlayerName=="가온"&&uniforms.Sequence==1&&
                    new AthleteStore(profileRoot).Read().Equals(player)&&imeExpected==null,"same-name confirmation");
                Debug.Log("KB11 RETYPE stale candidate=0 cancel same=0 Escape consumed, identical selection confirmed via GameView saved x1");
                break;
            default:testComposition=null;Finish03();break;
        }
        return true;
    }
    bool ProtectionChoiceQA(){
        if(scenario!="lockerprotected")return false;
        if(clock>14){Check03(false,"protection timeout");Finish03();return true;}
        if(clock<.48f||clock<nextPanel)return true;
        if(stage==1&&!uniforms.Protected)return true;
        nextPanel=clock+.48f;
        string page=Path.Combine(profileRoot,"Uniform01","player0.json");
        const string future="{\"version\":55}";
        switch(stage++){
            case 0:
                Check03(Editing&&freshPlayer&&!uniforms.Found&&isolatedProfile,"fresh QA required");
                PressOn(StyleFace(1));PressOn(ShirtMore);
                uniforms.BeforeCommit=()=>File.WriteAllText(page,future);
                PressOn(SignSave);nextPanel=clock+.16f;break;
            case 1:
                uniforms.BeforeCommit=null;
                Check03(Editing&&uniforms.Protected&&!writingLook&&player.number==7&&
                    File.ReadAllText(page)==future&&Directory.GetFiles(Path.GetDirectoryName(page),"*.tmp").Length==0,"newer page not protected");
                beforeTemp=UniformSignature();
                Snap("protected");
                PressOn(SignSave);
                Debug.Log($"KB11 PROTECT second tap pending={writingLook} once={localOnly} protected={uniforms.Protected} at={clock:F3}");
                Check03(!writingLook,"a double-click agreed to temporary storage");break;
            case 2:
                Check03(Editing&&player.number==7&&!temporaryLook&&beforeTemp==UniformSignature(),"premature temporary change");
                PressOn(SignSave);
                Check03(writingLook&&localOnly,"explicit protected click unavailable");break;
            case 3:
                Check03(phase==Phase.Title&&player.style==1&&player.number==8&&temporaryLook&&
                    uniforms.Sequence==0&&beforeTemp==UniformSignature()&&File.ReadAllText(page)==future,"temporary choice changed future record");
                Snap("once");
                Debug.Log($"KB11 PROTECTED explicit only. generation={uniforms.Sequence} number={PlayerNumber} before={beforeTemp} after={UniformSignature()}");break;
            default:Finish03();break;
        }
        return true;
    }
    bool ConcurrentLookQA(){
        if(scenario!="lockerchanged")return false;
        if(clock>16){Check03(false,"reload timeout");Finish03();return true;}
        if(clock<.5f||clock<nextPanel)return true;
        nextPanel=clock+.60f;
        var other=new Athlete{name="별하",number=36,style=1,hair=5,eyes=3};
        var later=new Athlete{name="소라",number=72,style=2,hair=2,eyes=1};
        void SeparateSave(Athlete fresh){
            var slot=new AthleteStore(profileRoot);
            slot.Read();
            Check03(slot.Write(fresh)==AthleteStore.Outcome.Saved,"second writer failed");
            beforeTemp=UniformSignature();
        }
        switch(stage++){
            case 0:
                Check03(isolatedProfile&&!uniforms.Found&&player.Equals(Athlete.Original),"expected isolated profile");
                oldMatches=ProgressSignature();
                if(HasResume)PressOn(LobbyFace(LobbyItem.Player));
                break;
            case 1:
                Check03(Editing&&(freshPlayer||editingWhileAway),"editing");
                PressOn(ShirtMore);SeparateSave(other);PressOn(SignSave);break;
            case 2:
                Check03(Editing&&showRetryChoice&&!writingLook&&uniforms.Sequence==0&&draft.number==8&&
                    beforeTemp==UniformSignature()&&player.number==7,"stale writer touched active player");
                Snap("choice");break;
            case 3:
                using(var held=new FileStream(Path.Combine(profileRoot,"Uniform01","player0.json"),FileMode.Open,FileAccess.ReadWrite,FileShare.None))
                    PressOn(SignSave);
                break;
            case 4:
                Check03(Editing&&player.number==7&&draft.number==8&&!writingLook&&beforeTemp==UniformSignature(),"read error lost draft");
                Snap("busy");break;
            case 5:
                PressOn(SignSave);PressOn(SignSave);break;
            case 6:
                Debug.Log($"KB11 RELOAD-LOOK current={PlayerNumber} draft={draft.Shirt} head={uniforms.Sequence} editing={Editing} unchanged={beforeTemp==UniformSignature()}");
                Check03(Editing&&!freshPlayer&&editingWhileAway&&draft.Equals(other)&&player.Equals(other)&&draftName==other.name&&
                    draftNumber==other.Shirt&&uniforms.Sequence==1&&!writingLook&&!temporaryLook&&!showRetryChoice&&
                    beforeTemp==UniformSignature(),"loading latest from another writer did not refresh both copies");
                Snap("latest");break;
            case 7:PressOn(ShirtMore);PressOn(SignSave);break;
            case 8:
                Check03(phase==Phase.Title&&player.number==37&&uniforms.Sequence==2&&!temporaryLook&&
                    new AthleteStore(profileRoot).Read().Equals(player),"failed save after reading latest");
                PressOn(LobbyFace(LobbyItem.Player));break;
            case 9:if(!HasResume)PressOn(EditPlayer);break;
            case 10:
                Check03(Editing,"reenter");PressOn(ShirtMore);SeparateSave(later);PressOn(SignSave);break;
            case 11:
                Check03(Editing&&showRetryChoice&&player.number==37&&draft.number==38,"repeat conflict");
                PressOn(SignOnce);break;
            case 12:
                Check03(phase==(HasResume?Phase.Title:Phase.Clubhouse)&&temporaryLook&&player.number==38&&
                    beforeTemp==UniformSignature()&&new AthleteStore(profileRoot).Read().Equals(later)&&
                    oldMatches==ProgressSignature(),"temporary choice overwrote another player or match");
                Debug.Log($"KB11 CONCURRENT confirmed=37 display={PlayerNumber} disk=72 resume={HasResume} matchesUnchanged={oldMatches==ProgressSignature()}");
                Snap("session");break;
            default:Finish03();break;
        }
        return true;
    }
    bool LockerBoundaryQA(){
        if(ConcurrentLookQA())return true;
        if(ProtectionChoiceQA())return true;
        if(CompositionBoundaryQA()||ReplaceNameQA()||RetypeNameQA())return true;
        if(scenario=="lockerfence")return TestReadBoundary();
        if(scenario!="lockernav")return false;
        if(clock>24){Check03(false,"navigation timeout");Finish03();return true;}
        if(clock<.48f||clock<nextPanel)return true;
        nextPanel=clock+.4f;
        switch(stage++){
            case 0:
                Check03(Editing&&freshPlayer,"start");PressOn(SignSave);break;
            case 1:
                Check03(phase==Phase.Title&&uniforms.Sequence==1,"initial save");
                TapLobby(LobbyItem.Player);break;
            case 2:PressOn(EditPlayer);break;
            case 3:
                Check03(Editing&&!freshPlayer,"editing");
                beforeTemp=UniformSignature();PressFieldQA(NameField);break;
            case 4:
                Check03(inputFocus==1,"name has focus");NavigationQA(KeyCode.Tab,'\t');break;
            case 5:
                Debug.Log($"KB11 NAV tab focus={inputFocus} nameOK={draftName==player.name} noOK={draftNumber==player.Shirt}");
                Check03(inputFocus==2&&draftName==player.name&&draftNumber==player.Shirt,"tab polluted text");
                NavigationQA(KeyCode.Return,'\n');break;
            case 6:
                Check03(inputFocus==0&&draftNumber==player.Shirt&&Editing,"return polluted text");
                PressFieldQA(NameField);break;
            case 7:
                Check03(inputFocus==1,"name refocus");
                // Inject the GUI event before the polling path in the same GUI pass.
                lockerEvent=new Event{type=EventType.KeyDown,keyCode=KeyCode.Escape};break;
            case 8:
                Check03(Editing&&inputFocus==0,"GUI first escape went back twice");
                PressFieldQA(NumberField);break;
            case 9:
                Check03(inputFocus==2,"number refocus");
                Keys(true,false,false,false,false);NavigationQA(KeyCode.Escape);break;
            case 10:
                Check03(Editing&&inputFocus==0,"poll first escape went back twice");
                PressOn(SignSave);Check03(writingLook,"no pending save");
                BumpNumber(1);Check03(draft.Shirt==player.Shirt,"pending change");
                PressOn(NameField);
                PressFieldQA(NameField);break;
            case 11:
                Check03(Editing&&!writingLook&&inputFocus==1&&beforeTemp==UniformSignature(),"tapping field during submission");
                PressOn(SignSave);lockerEvent=new Event{type=EventType.KeyDown,character='Q',keyCode=KeyCode.None};break;
            case 12:
                Check03(Editing&&!writingLook&&beforeTemp==UniformSignature()&&draftName.Contains("Q"),"typing lost or submitted");
                PressOn(RestoreFace);PressOn(ShirtMore);PressOn(SignSave);OnApplicationFocus(false);OnApplicationFocus(true);break;
            case 13:
                Check03(Editing&&!writingLook&&uniforms.Sequence==1&&beforeTemp==UniformSignature(),"focus lost saved a change");
                Debug.Log("KB11 NAV Tab + trailing tab, Return + LF, GUI before poll ESC, poll before GUI ESC, re-click, new key during wait, and focus callback cancelled. Uniform "+beforeTemp);
                // A pending match must still get its retry, even though this draft will not be committed.
                pendingSave=true;OnApplicationPause(true);OnApplicationPause(false);break;
            case 14:
                Check03(Editing&&!pendingSave&&book.revision==1&&beforeTemp==UniformSignature(),"pending match not saved independently");
                oldMatches=ProgressSignature();PressOn(SignSave);break;
            case 15:
                Check03(phase==Phase.Clubhouse&&uniforms.Sequence==2&&player.number==8&&oldMatches==ProgressSignature(),"final number not saved once");
                Debug.Log($"KB11 NAV independent match retry career={book.revision} then one player change generation={uniforms.Sequence} number={PlayerNumber}");
                Snap("confirmed");break;
            default:Finish03();break;
        }
        return true;
    }
    bool TestReadBoundary(){
        if(clock<.4f||stage++!=0)return true;
        string original=profileRoot;
        try{
            Check03(!Editing&&HasResume&&book.revision==0,"clone expected");
            string originalProgress=ProgressSignature();
            string a=File.ReadAllText(SlotName(0)),b=File.ReadAllText(SlotName(1));
            void OpenFixture(string name){
                profileRoot=Path.Combine(qaDir,"Cases",name);
                if(Directory.Exists(profileRoot))throw new IOException("QA fixture reused");
                Directory.CreateDirectory(journalDir);Directory.CreateDirectory(Path.Combine(profileRoot,"Player02"));
                holdJournal=false;serialPage=0;lastSide=-1;
            }
            void Load(){
                ReadBook();FindRound();
                Check03(IsExistingCareer()&&!ReadAthlete(),"misidentified new career");
            }
            OpenFixture("torn");
            File.WriteAllText(SlotName(0),a);File.WriteAllText(SlotName(1),"{truncated");
            string before=ProgressSignature();Load();
            Check03(HasResume&&!holdJournal&&!store.Locked&&before==ProgressSignature(),"good journal fallback");
            OpenFixture("both");
            File.WriteAllText(SlotName(0),"{");File.WriteAllText(SlotName(1),"{}");
            before=ProgressSignature();Load();
            Check03(!HasResume&&holdJournal&&store.Locked&&!store.Write(book)&&before==ProgressSignature(),"two broken pages not protected");
            OpenFixture("busy");
            File.WriteAllText(SlotName(0),a);File.WriteAllText(SlotName(1),b);
            before=ProgressSignature();
            using(var gate=new FileStream(SlotName(1),FileMode.Open,FileAccess.Read,FileShare.None)){
                Load();Check03(!HasResume&&store.Locked&&holdJournal&&!store.Write(book),"locked journal treated as missing");
            }
            Check03(before==ProgressSignature(),"locked page changed");
            OpenFixture("career");
            var maker=new BookStore(Path.Combine(profileRoot,"Player02"));
            Check03(maker.Write(book)&&maker.Write(book),"prepare data");
            before=ProgressSignature();
            using(var gate=new FileStream(Path.Combine(profileRoot,"Player02","wings1.json"),FileMode.Open,FileAccess.Read,FileShare.None)){
                Load();Check03(!HasResume&&store.Locked&&!store.Write(book)&&hasCareer,"locked career page ignored");
            }
            Check03(before==ProgressSignature(),"career fallback changed");
            OpenFixture("denied");
            // A directory occupying a file path rejects ReadAllText on Windows. No ACLs are modified.
            Directory.CreateDirectory(SlotName(0));Directory.CreateDirectory(Path.Combine(profileRoot,"Player02","wings0.json"));
            Load();
            Check03(store.Locked&&holdJournal&&!HasResume,"unreadable paths");
            profileRoot=original;
            holdJournal=false;Load();
            Check03(HasResume&&ProgressSignature()==originalProgress&&!store.Locked,"good journal after relaunch");
            Debug.Log($"KB11 READ torn journal fallback, two broken journals, exclusive journal and career locks, unreadable paths and intact reopen. before={Hash128.Compute(originalProgress)} after={Hash128.Compute(ProgressSignature())}");
        }catch(Exception ex){Debug.LogException(ex);}
        finally{profileRoot=original;}
        Finish03();return true;
    }
}
}
#endif
