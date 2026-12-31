#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    int reaimSide,routeStep;
    bool TestReaim(){
        if(scenario!="reaim")return false;
        if(clock>23){Check03(false,"retry timeout "+phase);Finish03();return true;}
        if(phase==Phase.Title&&age>.45f){TapLobby(LobbyItem.Practice);return true;}
        int sign=reaimSide==0?-1:1;
        float y=readyY+93;
        if(phase==Phase.Ready&&age>.27f){
            // Begin the same motion from the right or left of the plate.
            Tap(200,y);routeStep=0;
        }else if(phase==Phase.Roll){
            Vector2 startAt=new Vector2(270+sign*70,y),apex=new Vector2(270-sign*60,y-150);
            if(routeStep==0&&age>=point-.85f){Touch(startAt,0);routeStep++;}
            else if(routeStep==1&&age>=point-.61f){Touch(apex,1);routeStep++;}
            else if(routeStep==2&&age>=point-.45f){
                Touch(apex+Vector2.up*60,1);routeStep++;
                Check03(!flick.Valid&&flick.Withdrawn,"stale vector on return");Snap("back"+reaimSide);
            }else if(routeStep==3&&age>=point-.22f){
                Touch(apex+new Vector2(sign*40,30),1);routeStep++;
                Snap("aim"+reaimSide);
            }else if(routeStep==4&&age>=point){
                Touch(apex+new Vector2(sign*80,0),2);routeStep++;
                Check03(phase==Phase.Impact&&kick.result==Result.Foul&&kick.angle*sign>45&&FoulSide==sign,"wrong foul");
                Debug.Log($"KB08 REAIM initial={start.x:F0} reset={flick.Anchor.x:F0} end={at.x:F0} angle={kick.angle:F2} dir={FoulSide}");
            }
        }else if(phase==Phase.Impact&&age>.089f&&routeStep==5){
            Snap("foul"+reaimSide);routeStep++;
        }else if(phase==Phase.Recap&&age>.49f){
            if(++reaimSide==2)Finish03();else Tap(267,Bottom-62);
        }
        return true;
    }
}
}
#endif
