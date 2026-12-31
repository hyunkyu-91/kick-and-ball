#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    void SwipeBackQA(Vector2 o){
        Touch(o,0);
        Touch(o+new Vector2(0,-157),1);
        Touch(o,1);Touch(o,2);
    }
    bool MenuTravelQA(){
        if(scenario!="rails")return false;
        if(clock<.58f)return true;
        if(clock>8){Check03(false,"rail timeout "+stage+" "+phase);Finish03();return true;}
        if(stage==0){
            float roof=dy+topPad*scale,baseLine=dy+Bottom*scale;
            Check03(roof>=testTop-.08f&&baseLine<=Screen.height-testBottom+.08f,"safe areas");
            Debug.Log($"KB09 SAFE {Screen.width}x{Screen.height} top={testTop} bottom={testBottom} rails={roof:F2},{baseLine:F2} oldBottom={dy+(H-Clamp((testBottom-dy)/scale,-124,20))*scale:F2}");
            SwipeBackQA(new Vector2(130,Bottom-205));
            Check03(phase==Phase.Title,"returning swipe started match");
            gameNo=2;points=103;book=RecordBook.Start(gameNo,points);
            Tap(123,topPad+51);
            Check03(phase==Phase.Clubhouse&&book.Bank==2,"setup");
            stage=1;return true;
        }
        if(stage==1&&age>.37f){
            SwipeBackQA(new Vector2(219,366));
            Check03(phase==Phase.Clubhouse&&book.Bank==2&&book.revision==0,"out and back trained");
            Snap("ledger");stage=2;return true;
        }
        if(stage==2&&age>.69f){
            Tap(268,Bottom-49);Check03(phase==Phase.Title,"back to title");
            Begin(false);
            int limit=110;
            while(!m.Mine&&limit-->0)m.Auto();
            m.Play(Result.Single);
            while(!m.Mine&&limit-->0)m.Auto();
            Ready();spirit=3;stage=3;return true;
        }
        if(stage==3&&age>.44f){
            Check03(offerCall&&Charged,"coach state");
            Snap("decision");stage=4;return true;
        }
        if(stage==4&&age>.84f){
            float y=Min(callY+58+157,readyY+75);
            Tap(360,y);Tap(360,y);
            Check03(!offerCall&&playCall==Call.Drive&&Charged&&phase==Phase.Ready&&pitchNo==0,"coach second tap consumed focus");
            Debug.Log($"KB09 MENU driveY={y:F1} launchY={readyY+93:F1} gap={Abs(y-readyY-93):F1} charged={Charged}");
            stage=5;return true;
        }
        if(stage==5&&age>.42f){
            Check03(Charged&&phase==Phase.Ready,"delayed choice");
            Snap("kept");stage=6;return true;
        }
        if(stage==6&&age>.70f){
            Tap(360,readyY+86);
            Check03(!Charged&&focused&&phase==Phase.Roll&&pitchNo==1,"deliberate charge");
            Finish03();
        }
        return true;
    }
}
}
#endif
