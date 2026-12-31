#if UNITY_EDITOR
using UnityEngine;
using System;
using System.IO;
namespace KickAndBall {
public sealed partial class Game {
    void PressOn(Rect r)=>Tap(r.center.x,r.center.y);
    bool LockerQA(){
        if(scenario!="locker")return false;
        if(clock>26||frame>1800){Check03(false,"locker timeout "+stage+" "+phase);Finish03();return true;}
        if(clock<.48f||clock<nextPanel)return true;
        nextPanel=clock+.45f;
        void See(string file){
            Snap(file);
            Debug.Log($"KB11 LOOK {file} step={stage} phase={phase} focus={inputFocus} selection={draft.style}/{draft.hair}/{draft.eyes} number={draftNumber} active={player.style}/{player.Shirt} generation={uniforms.Sequence}");
        }
        switch(stage++){
        case 0:
            Check03(freshPlayer&&Editing&&!uniforms.Found&&book.revision==0,"first player expected");
            See("begin");break;
        case 1:
            draftName="가나다라힣";draftNumber="99";draft.number=99;
            PressOn(DyeFace(3,true));PressOn(DyeFace(1,false));break;
        case 2:See("silver");break;
        case 3:PressOn(PoseFace(1));break;
        case 4:See("kick99");break;
        case 5:PressOn(PoseFace(2));break;
        case 6:See("pitch99");break;
        case 7:
            PressOn(StyleFace(2));PressOn(DyeFace(2,true));PressOn(DyeFace(2,false));
            PressOn(ShirtMore);Check03(draft.number==1,"roll over");PressOn(ShirtLess);
            Check03(draft.number==99,"roll under");break;
        case 8:See("crestPitch");break;
        case 9:PressOn(PoseFace(0));break;
        case 10:See("crest");break;
        case 11:
            PressOn(ShuffleFace);Check03(draftNumber=="99"&&draftName=="가나다라힣","shuffle touched number or name");
            PressOn(RestoreFace);Check03(draft.Equals(Athlete.Original)&&draftName==player.name,"reset");
            PressOn(StyleFace(1));PressOn(DyeFace(1,true));PressOn(DyeFace(3,false));
            draftName="한별";draftNumber="23";draft.number=23;
            break;
        case 12:See("swift");break;
        case 13:
            PressOn(PoseFace(1));break;
        case 14:See("preview");break;
        case 15:
            Check03(Editing&&uniforms.Sequence==0&&player.Equals(Athlete.Original),"preview changed saved identity");
            PressOn(SignSave);PressOn(SignSave);break;
        case 16:
            Check03(phase==Phase.Title&&PlayerName=="한별"&&PlayerNumber=="23"&&player.style==1&&player.hair==1&&player.eyes==3&&
                uniforms.Sequence==1&&book.revision==0,"signup failed");
            See("title");break;
        case 17:TapLobby(LobbyItem.Player);break;
        case 18:See("player");break;
        case 19:PressOn(EditPlayer);break;
        case 20:
            Check03(Editing&&!freshPlayer,"edit path");
            PressOn(StyleFace(2));PressOn(ShirtMore);draftName="테스트";
            Keys(false,true,true,true,true);Check03(Editing,"game hotkeys in editor");See("edit");break;
        case 21:PressOn(SignCancel);break;
        case 22:
            Check03(phase==Phase.Clubhouse&&player.style==1&&PlayerName=="한별"&&PlayerNumber=="23"&&uniforms.Sequence==1,"cancel");
            See("cancel");break;
        case 23:Keys(true,false,false,false,false);TapLobby(LobbyItem.Staff);break;
        case 24:See("staff");break;
        case 25:Tap(393,StaffTop);Tap(268,Bottom-74);break;
        case 26:See("pitcher");break;
        case 27:TapLobby(LobbyItem.Player);break;
        case 28:PressOn(IdentityFace);break;
        case 29:Check03(Editing,"pitcher book edit");PressOn(PoseFace(2));break;
        case 30:See("pitchEdit");break;
        case 31:PressOn(SignCancel);break;
        case 32:
            Check03(phase==Phase.Clubhouse&&selectedDuty==Match.Role.Starter,"role after cancel");
            See("pitchBook");break;
        default:Finish03();break;
        }
        return true;
    }
}
}
#endif
