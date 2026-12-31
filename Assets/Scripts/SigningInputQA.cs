#if UNITY_EDITOR
using UnityEngine;
namespace KickAndBall {
public sealed partial class Game {
    Event lockerEvent;
    bool awaitingView;
    float viewDeadline;
    EventType receiptType;
    KeyCode receiptCode;
    char receiptChar;
    void ExpectView(EventType type,KeyCode code=KeyCode.None,char value='\0'){
        receiptType=type;receiptCode=code;receiptChar=value;viewDeadline=clock+2;awaitingView=true;
    }
    bool ViewPending(){
        if(!awaitingView)return false;
        if(clock<viewDeadline)return true;
        awaitingView=false;
        Check03(false,"Game View missed "+receiptType+" key="+receiptCode+" char="+(int)receiptChar);return false;
    }
    void FieldEventQA(){
        Event incoming=Event.current;
        if(awaitingView&&incoming.type==receiptType&&
            (receiptType==EventType.MouseUp||incoming.keyCode==receiptCode&&incoming.character==receiptChar)){
            awaitingView=false;
            Debug.Log($"KB11 RECEIVED frame={frame} event={incoming.type} code={incoming.keyCode} char={(int)incoming.character}");
        }
        if(qa&&lockerEvent!=null&&Event.current.type==EventType.Layout){
            var old=new Event(Event.current);
            try{
                Event.current=lockerEvent;lockerEvent=null;
                bool escape=Event.current.keyCode==KeyCode.Escape;
                SigningFields();
                if(escape&&scenario=="lockernav")Keys(true,false,false,false,false);
                if(escape&&scenario=="lockerretype")Check03(Event.current.type==EventType.Used&&!waitingForName&&imeExpected==null,"Escape leaked");
            }finally{Event.current=old;}
        }else SigningFields();
    }
    bool SendCharacter(char c){
        if(scenario=="lockerfields"){
            lockerEvent=new Event{type=EventType.KeyDown,character=c,keyCode=KeyCode.None};
            return true;
        }
        ExpectView(EventType.KeyDown,KeyCode.None,c);
        UnityEditor.EditorApplication.delayCall+=()=>{
            if(this==null||!qa||!Editing)return;
            UnityEditor.EditorGUIUtility.QueueGameViewInputEvent(new Event{type=EventType.KeyDown,character=c,keyCode=KeyCode.None});
            UnityEditor.EditorGUIUtility.QueueGameViewInputEvent(new Event{type=EventType.KeyUp,keyCode=KeyCode.None});
            UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
        };
        return true;
    }
    void PressFieldQA(Rect field){
        ExpectView(EventType.MouseUp);
        var center=field.center;
        var screen=new Vector2(dx+scale*center.x,dy+scale*center.y);
        UnityEditor.EditorApplication.delayCall+=()=>{
            if(this==null||!qa||!Editing)return;
            UnityEditor.EditorGUIUtility.QueueGameViewInputEvent(new Event{type=EventType.MouseDown,mousePosition=screen,clickCount=1,button=0});
            UnityEditor.EditorGUIUtility.QueueGameViewInputEvent(new Event{type=EventType.MouseUp,mousePosition=screen,clickCount=1,button=0});
            UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
        };
    }
    bool LockerInputQA(){
        if(scenario!="lockerkeys"&&scenario!="lockerfields")return false;
        if(clock>20||frame>1300){Check03(false,"text timeout");Finish03();return true;}
        if(clock<.5f||clock<nextPanel)return true;
        nextPanel=clock+.34f;
        switch(stage++){
            case 0:
                Check03(Editing,"text entry");
                if(scenario=="lockerkeys")PressFieldQA(NameField);else focusRequest=1;
                break;
            case 1:
                Debug.Log($"KB11 IMGUI initial focus={inputFocus}");
                Check03(inputFocus==1,"name lost focus");Snap("field");break;
            case 2:Check03(SendCharacter('나'),"Game View missing");break;
            case 3:SendCharacter('래');break;
            case 4:SendCharacter('F');break;
            case 5:SendCharacter('1');break;
            case 6:SendCharacter('2');break;
            case 7:
                Debug.Log($"KB11 IMGUI after name {draftName} focus={inputFocus}");
                Check03(draftName=="나래F12"&&Editing&&uniforms.Sequence==0,"composed syllable / uppercase / hotkeys");
                Snap("name");if(scenario=="lockerkeys")PressFieldQA(NumberField);else focusRequest=2;break;
            case 8:Check03(inputFocus==2,"number focus");break;
            case 9:SendCharacter('8');break;
            case 10:SendCharacter('1');break;
            case 11:
                Debug.Log($"KB11 IMGUI after digits {draftNumber} focus={inputFocus}");
                Check03(draftNumber=="81"&&draft.number==81,"numeric typing");
                Snap("digits");break;
            case 12:Keys(true,false,false,false,false);break;
            case 13:Check03(inputFocus==0&&Editing,"ESC blur");
                ignoreIMEUntil=Time.frameCount+1;PressOn(SignSave);Check03(!writingLook,"composition accepted");break;
            case 14:
                PressOn(SignSave);Check03(writingLook,"no delayed submission");
                OnApplicationFocus(false);Check03(!writingLook&&Editing&&uniforms.Sequence==0,"focus loss committed");OnApplicationFocus(true);
                Debug.Log("KB11 FOCUS callback lost, submit cancelled, field focus cleared, no sidecar committed");break;
            case 15:PressOn(SignSave);break;
            case 16:
                Debug.Log($"KB11 IMGUI submitted name={PlayerName} no={PlayerNumber} phase={phase}");
                Check03(phase==Phase.Title&&PlayerName=="나래F12"&&PlayerNumber=="81"&&uniforms.Sequence==1,"submit");
                Snap("registered");break;
            default:Finish03();break;
        }
        return true;
    }
}
}
#endif
