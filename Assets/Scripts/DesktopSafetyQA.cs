#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using UnityEngine;
using System.IO;
namespace KickAndBall {
public sealed partial class Game {
    int desktopBeat,focusFrame;
    string watchedTape,stampDesk;
    int watchedPitch;
    float watchedAge;
    void VerifyDesk(){
        if(!qa||!isolatedProfile){Check03(false,"isolated only");Finish03();return;}
        bool baseline=scenario=="deskBefore";
        if(clock<.59f)return;
        switch(desktopBeat){
        case 0:
            var copy=Path.Combine(qaDir,"two-open-books");
            var startBook=new BookStore(copy);
            Check03(startBook.Write(RecordBook.Start(1,3)),"prepare prior");
            var a=new BookStore(copy);var b=new BookStore(copy);
            var first=a.Read();var second=b.Read();
            Check03(first.Bank==1&&second.Bank==1&&first.Train(true)&&second.Train(false),"same generation");
            Check03(a.Write(first),"current generation write");
            bool stale=b.Write(second);
            var latest=new BookStore(copy).Read();
            Debug.Log($"KB13 STALE accepted={stale} retained={latest.force==1&&latest.touch==0} rev={latest.revision}");
            if(!baseline)Check03(!stale&&!b.Retryable&&latest.revision==2&&latest.force==1&&latest.touch==0,"stale writer");
            TapLobby(LobbyItem.Match);
            desktopBeat++;return;
        case 1:
            if(phase!=Phase.Auto){Check03(false,"auto");Finish03();return;}
            Tap(AdvanceFace.center.x,AdvanceFace.center.y);
            desktopBeat++;return;
        case 2:
            if(phase!=Phase.Ready||age<.6f)return;
            Touch(new Vector2(222,readyY+92),0);
            desktopBeat++;return;
        case 3:
            if(age<.88f)return;
            OnApplicationFocus(false);
            watchedTape=m.Tape;watchedPitch=pitchNo;watchedAge=age;
            stampDesk=JsonUtility.ToJson(book);focusFrame=frame;
            desktopBeat++;return;
        case 4:
            if(frame-focusFrame<Time.captureFramerate*5)return;
            bool retained=paused&&phase==Phase.Roll&&!pressed&&!aiming&&watchedAge==age&&watchedTape==m.Tape&&
                watchedPitch==pitchNo&&stampDesk==JsonUtility.ToJson(book);
            Debug.Log($"KB13 BLUR fiveSeconds paused={paused} kept={retained} phase={phase} pitches={watchedPitch}->{pitchNo} strikes={m.Strikes}");
            if(!baseline)Check03(retained,"unfocused game advanced");
            OnApplicationFocus(true);
            if(!baseline){
                Check03(paused,"automatic resume");
                Snap("blur");
            }
            desktopBeat++;return;
        default:
            if(!baseline){
                Keys(true,false,false,false,false);
                Check03(!paused&&phase==Phase.Roll&&age==watchedAge,"explicit resume");
            }
            Finish03();return;
        }
    }
}
}
#endif
