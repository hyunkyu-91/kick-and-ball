using UnityEngine;

namespace KickAndBall {
public sealed partial class Game {
    // A click during Hangul input can precede the final text event. Keep
    // that click only while the exact same conversion is still pending.
#if UNITY_EDITOR
    string testComposition;
#endif
    string PendingSyllable {
        get {
#if UNITY_EDITOR
            if(qa&&testComposition!=null)return testComposition;
#endif
            return Input.compositionString;
        }
    }
    string imeSyllable,imeStart,imeExpected,selectionText;
    int selectedStart,selectedEnd;
    bool waitingForName,sameNameCommit;
    int imeFrom,imeTo;
    double nameWaitEnd;
    void ForgetCandidate(){
        waitingForName=sameNameCommit=false;
        imeSyllable=imeStart=imeExpected=null;
    }
    void ClearNameCommit(){
        ForgetCandidate();
        selectionText=null;
    }
    void RememberSelection(){
        selectionText=null;
        if(inputFocus!=1||GUIUtility.keyboardControl==0)return;
        var field=GUIUtility.QueryStateObject(typeof(TextEditor),GUIUtility.keyboardControl) as TextEditor;
        if(field==null||field.text!=draftName)return;
        int first=Mathf.Min(field.cursorIndex,field.selectIndex);
        int last=Mathf.Max(field.cursorIndex,field.selectIndex);
        if(first<0||last>draftName.Length)return;
        selectionText=draftName;selectedStart=first;selectedEnd=last;
    }
    void WatchComposition(){
        string pending=PendingSyllable;
        if(string.IsNullOrEmpty(pending))return;
        ignoreIMEUntil=Time.frameCount+1;
        if(waitingForName&&(inputFocus!=1||imeSyllable!=pending))ForgetCandidate();
    }
    void ConfirmLook(bool once){
        if(waitingForName||writingLook)return;
        ForgetCandidate();
        if(!CompositionEnding){
            RequestSigning(once);return;
        }
        // Capture the current candidate, its selection and the field's current
        // value in one click. Never borrow text from an earlier conversion.
        string pending=PendingSyllable;
        if(inputFocus!=1||string.IsNullOrEmpty(pending)||selectionText!=draftName||
           selectedStart<0||selectedEnd<selectedStart||selectedEnd>draftName.Length){
            lockerError="이름을 확인하고 아래 버튼을 다시 눌러 주세요";
            return;
        }
        imeFrom=selectedStart;imeTo=selectedEnd;
        imeStart=draftName;imeSyllable=pending;
        imeExpected=draftName.Remove(imeFrom,imeTo-imeFrom).Insert(imeFrom,pending);
        waitingForName=true;localOnly=once;
        nameWaitEnd=Time.unscaledTimeAsDouble+3;
        lockerError="";
    }
    bool IsRepeatedSyllable(Event evt){
        // A selection replaced by itself is indistinguishable from cancellation
        // in the resulting string. Only accept a real, consumed text event.
        if(!waitingForName||inputFocus!=1||evt.type!=EventType.KeyDown||evt.character<' '||
            imeTo!=imeFrom+1||imeStart[imeFrom]!=evt.character||selectionText!=draftName||
            selectedStart!=imeFrom||!MatchesPendingKey(evt.character))return false;
        return (selectedEnd==imeTo&&draftName==imeStart)||
            (selectedEnd==imeFrom&&draftName==imeStart.Remove(imeFrom,1));
    }
    bool ReceivedSyllable(){
        if(imeExpected==null||draftName==imeStart&&!sameNameCommit)return false;
        return Athlete.CleanName(imeExpected,out var expected)&&
            Athlete.CleanName(draftName,out var actual)&&expected==actual;
    }
    void CancelOnEdit(Event evt){
        if(!waitingForName&&!writingLook)return;
        bool command=evt.type==EventType.ExecuteCommand;
        if(!command&&evt.type!=EventType.KeyDown)return;
        var k=evt.keyCode;
        bool enter=k==KeyCode.Return||k==KeyCode.KeypadEnter||evt.character=='\r'||evt.character=='\n';
        bool change=command||k==KeyCode.Tab||evt.character=='\t'||k==KeyCode.Backspace||
            k==KeyCode.Delete||k==KeyCode.Insert||k==KeyCode.Home||k==KeyCode.End||
            k==KeyCode.LeftArrow||k==KeyCode.RightArrow||k==KeyCode.UpArrow||k==KeyCode.DownArrow||
            (evt.control||evt.command)&&(k==KeyCode.X||k==KeyCode.Z||k==KeyCode.Y||k==KeyCode.V||k==KeyCode.A);
        if(writingLook&&(change||enter||evt.character>=' ')){
            writingLook=false;
            if(inputFocus!=0)focusRequest=-1;
        }
        if(!waitingForName)return;
        // Enter may be the IME accepting the candidate. Any other edit
        // invalidates the click, except the exact final text event itself.
        if(change||evt.character>=' '&&!enter&&!MatchesPendingKey(evt.character)){
            ForgetCandidate();
            lockerError="";
        }
    }
    bool MatchesPendingKey(char ch){
        if(string.IsNullOrEmpty(imeSyllable))return false;
        if(imeSyllable.IndexOf(ch)>=0)return true;
        return Athlete.CleanName(imeSyllable,out var normalized)&&normalized.IndexOf(ch)>=0;
    }
    void FinishName(){
        if(!waitingForName)return;
        if(Time.unscaledTimeAsDouble>nameWaitEnd){
            ForgetCandidate();
            lockerError="입력을 마치고 아래 버튼을 다시 눌러 주세요";
            return;
        }
        if(CompositionEnding)return;
        bool confirmed=ReceivedSyllable();
        ForgetCandidate();
        if(confirmed)RequestSigning(localOnly);
        else lockerError="이름을 확인하고 아래 버튼을 다시 눌러 주세요";
    }
}
}
