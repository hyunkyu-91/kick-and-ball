using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    GUIStyle nameStyle,shirtStyle,measureStyle;
    readonly GUIContent nameMeasure=new GUIContent();
    const string FirstNameControl="kb-player-name",ShirtControl="kb-shirt";
    bool releaseKeyboard;
    int inputFocus,focusRequest=-1;
    void NameLabel(float x,float y,int size,float room,Color ink,int alignment=0){
        if(measureStyle==null)measureStyle=new GUIStyle{font=playerFont,padding=new RectOffset(),wordWrap=false,richText=false};
        nameMeasure.text=PlayerName;
        measureStyle.fontSize=size;
        float width=measureStyle.CalcSize(nameMeasure).x;
        if(width>room)size=Max(13,FloorToInt((room-1)*size/width));
        PlayerText(PlayerName,x,y,size,ink,alignment);
    }
    GUIStyle RegistrationField(int size,TextAnchor anchor){
        var style=new GUIStyle{
            font=anchor==TextAnchor.MiddleLeft?playerFont:display,fontSize=size,alignment=anchor,
            wordWrap=false,richText=false,clipping=TextClipping.Clip,
            padding=new RectOffset(anchor==TextAnchor.MiddleLeft?13:5,5,0,0)
        };
        style.normal.textColor=style.focused.textColor=style.hover.textColor=style.active.textColor=Ocean;
        return style;
    }
    void DropSigningFocus(){
        string focused=GUI.GetNameOfFocusedControl();
        if(focused==FirstNameControl||focused==ShirtControl||inputFocus!=0)
            GUI.FocusControl(null);
        inputFocus=0;releaseKeyboard=false;
    }
    void SigningFields(){
        if(nameStyle==null){
            nameStyle=RegistrationField(27,TextAnchor.MiddleLeft);
            shirtStyle=RegistrationField(29,TextAnchor.MiddleCenter);
        }
        var evt=Event.current;
#if UNITY_EDITOR
        bool trace=qa&&(scenario=="lockercommit"||scenario=="lockernav"||scenario=="lockerkeys"||scenario=="lockerreplace")&&
            (evt.isKey||evt.isMouse||focusRequest>=0);
        if(trace)Debug.Log($"KB11 RAW {Time.frameCount} {evt.type} code={evt.keyCode} shift={evt.shift} char={(int)evt.character} control={GUIUtility.keyboardControl} focus={inputFocus} request={focusRequest} pending={writingLook}");
#endif
        var savedCursor=GUI.skin.settings.cursorColor;
        var savedSelection=GUI.skin.settings.selectionColor;
        var oldColor=GUI.color;
        bool composing=CompositionLive;
        if(composing)WatchComposition();
        CancelOnEdit(evt);
        if(evt.type==EventType.KeyDown&&evt.keyCode==KeyCode.Escape&&
            (waitingForName||Time.frameCount<=dismissedEsc+1)){
            SigningBack();evt.Use();
        }
        // Keep both controls in the same order for every event. An IME may
        // deliver a committed syllable after the physical key has gone up.
        if(evt.type==EventType.KeyDown&&!CompositionEnding){
            // IMGUI may send a KeyCode event and its character separately.
            bool invisible=evt.keyCode==KeyCode.None&&(evt.character=='\r'||evt.character=='\n'||evt.character=='\t');
            if(invisible){
                evt.Use();
            }else if(evt.keyCode==KeyCode.Escape&&(writingLook||inputFocus!=0||focusRequest>0)){
                SigningBack();evt.Use();
            }else if(evt.keyCode==KeyCode.Tab){
                writingLook=false;
                focusRequest=inputFocus==1||inputFocus==0&&evt.shift?2:1;
                evt.Use();
            }else if(inputFocus!=0&&(evt.keyCode==KeyCode.Return||evt.keyCode==KeyCode.KeypadEnter)){
                focusRequest=0;evt.Use();
            }
        }
        GUI.color=Color.white;
        GUI.skin.settings.cursorColor=Pine;
        GUI.skin.settings.selectionColor=A(Lagoon,.32f);
        bool down=evt.type==EventType.MouseDown&&evt.button==0;
        int hit=down?(NameField.Contains(evt.mousePosition)?1:NumberField.Contains(evt.mousePosition)?2:0):-1;
        if(hit>0){ForgetCandidate();writingLook=false;}
        if(hit>=0&&!CompositionEnding)focusRequest=hit;
        bool repeated=IsRepeatedSyllable(evt);
        GUI.SetNextControlName(FirstNameControl);
        string nextName=GUI.TextField(NameField,draftName,48,nameStyle);
        if(repeated&&evt.type==EventType.Used&&nextName==imeStart)sameNameCommit=true;
        GUI.SetNextControlName(ShirtControl);
        string nextShirt=GUI.TextField(NumberField,draftNumber,8,shirtStyle);
        GUI.skin.settings.cursorColor=savedCursor;
        GUI.skin.settings.selectionColor=savedSelection;
        GUI.color=oldColor;
        if(nextName!=draftName||nextShirt!=draftNumber){
            draftName=nextName;draftNumber=nextShirt;
            lockerError="";
            if(Athlete.ReadNumber(draftNumber,out int n))draft.number=n;
            if(writingLook){writingLook=false;focusRequest=-1;}
        }
        // A consumed key-down pass can have no registered field names.
        // Try again on the next pass and only drop the request on success.
        if(focusRequest!=-1&&!CompositionEnding){
            if(focusRequest==0){
                GUI.FocusControl(null);focusRequest=-1;
            }else if(evt.rawType!=EventType.KeyDown||evt.type!=EventType.Used){
                string target=focusRequest==1?FirstNameControl:ShirtControl;
                GUI.FocusControl(target);
                if(GUIUtility.keyboardControl!=0&&GUI.GetNameOfFocusedControl()==target){
                    if(inputFocus!=focusRequest){
                        var editor=(TextEditor)GUIUtility.GetStateObject(typeof(TextEditor),GUIUtility.keyboardControl);
                        editor.SelectAll();
                    }
                    focusRequest=-1;
                }
            }
        }
        string field=GUI.GetNameOfFocusedControl();
        inputFocus=field==FirstNameControl?1:field==ShirtControl?2:0;
        RememberSelection();
#if UNITY_EDITOR
        if(trace){
            var fieldState=inputFocus==0?null:GUIUtility.QueryStateObject(typeof(TextEditor),GUIUtility.keyboardControl) as TextEditor;
            Debug.Log($"KB11 AFTER {Time.frameCount} {evt.type} control={GUIUtility.keyboardControl} focus={inputFocus} request={focusRequest} len={draftName.Length}/{draftNumber.Length} select={fieldState?.selectIndex} cursor={fieldState?.cursorIndex}");
        }
#endif
    }
}
}
