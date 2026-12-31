#if UNITY_EDITOR
using UnityEngine;
namespace KickAndBall {
public sealed partial class Game {
    bool LockerReelQA(){
        bool playThrough=scenario=="lockerjourney";
        if(series||!playThrough&&scenario!="lockerreel")return false;
        if(clock>37f){Check03(false,"reel timeout "+stage);Finish03();return true;}
        if(clock<.6f||clock<nextPanel)return true;
        nextPanel=clock+.49f;
        void WaitFor(float seconds){nextPanel=clock+seconds;}
        void Capture(string key){if(!record)Snap(key);}
        Debug.Log($"KB11 REEL step={stage} f={frame} t={clock:F3} focus={inputFocus} screen={phase} pose={previewPose} cache={kit.Count} width={Screen.width}");
        switch(stage++){
        case 0:Check03(Editing&&freshPlayer,"first time");Capture("welcome");break;
        case 1:PressOn(StyleFace(2));break;
        case 2:PressOn(DyeFace(3,true));break;
        case 3:PressOn(DyeFace(1,false));Capture("crest");break;
        case 4:PressOn(PoseFace(3));WaitFor(.44f);break;
        case 5:Check03(Editing&&previewPose==3,"run");Capture("run");WaitFor(.95f);break;
        case 6:Capture("slide");WaitFor(1.03f);break;
        case 7:Capture("cheer");WaitFor(1.42f);break;
        case 8:PressOn(PoseFace(0));PressOn(StyleFace(1));break;
        case 9:PressOn(DyeFace(1,true));break;
        case 10:PressOn(DyeFace(3,false));break;
        case 11:PressFieldQA(NameField);WaitFor(.30f);break;
        case 12:Check03(inputFocus==1,"name input");SendCharacter('한');WaitFor(.24f);break;
        case 13:SendCharacter('별');WaitFor(.36f);break;
        case 14:Check03(draftName=="한별","name change");PressFieldQA(NumberField);WaitFor(.28f);break;
        case 15:Check03(inputFocus==2,"number field");SendCharacter('2');WaitFor(.18f);break;
        case 16:SendCharacter('3');WaitFor(.26f);break;
        case 17:Check03(draftNumber=="23"&&draft.number==23,"number change");PressOn(PoseFace(1));WaitFor(.67f);break;
        case 18:Capture("kick");WaitFor(.4f);break;
        case 19:PressOn(PoseFace(2));WaitFor(.64f);break;
        case 20:Capture("pitch");break;
        case 21:PressOn(PoseFace(3));WaitFor(.376f);break;
        case 22:Capture("run23");WaitFor(1.03f);break;
        case 23:Capture("slide23");WaitFor(1.06f);break;
        case 24:Capture("jump23");WaitFor(.32f);break;
        case 25:Capture("safe23");WaitFor(.58f);break;
        case 26:
            Check03(Editing&&draft.style==1&&draft.hair==1&&draft.eyes==3&&draft.number==23&&
                player.Equals(Athlete.Original)&&uniforms.Sequence==0&&kit.Count==0,"motion contaminated user data");
            PressOn(SignSave);WaitFor(.8f);break;
        case 27:Check03(phase==Phase.Title&&PlayerName=="한별"&&PlayerNumber=="23"&&uniforms.Sequence==1&&
                !temporaryLook&&fitting==null,"profile");
            Capture("signed");WaitFor(.66f);break;
        case 28:TapLobby(LobbyItem.Player);WaitFor(.5f);break;
        case 29:Check03(phase==Phase.Clubhouse,"book");Capture("pass");WaitFor(1.07f);break;
        default:
            if(!playThrough){Finish03();break;}
            Keys(true,false,false,false,false);
            Check03(phase==Phase.Title&&player.name=="한별"&&player.Shirt=="23"&&book.revision==0&&book.games==0&&
                uniforms.Sequence==1&&new AthleteStore(profileRoot).Read().Equals(player),"end-to-end start");
            Debug.Log($"KB11 JOURNEY title f={frame} t={clock:F3} number={PlayerNumber} name={PlayerName} level={level}");
            series=true;stage=0;
            break;
        }
        return true;
    }
}
}
#endif
