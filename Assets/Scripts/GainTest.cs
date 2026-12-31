#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    float firstRange,firstDelay,firstTempo;
    Vector2 firstDelta;
    void GainReel(){
        if(clock>38){Check03(false,"gain flow "+phase+" step "+stage);Finish03();return;}
        if(phase==Phase.Title&&age>.74f){TapLobby(LobbyItem.Clutch);return;}
        if(phase==Phase.Rallies&&age>.91f){Tap(176,571);return;}
        if(phase==Phase.Ready&&age>.94f){
            Tap(245,readyY+92);Stroke(-121,188,-.011f);
            attempts++;return;
        }
        if(phase==Phase.Recap)FreezeQA("result"+attempts,.91f);
        if(phase==Phase.Clubhouse){
            FreezeQA("before",.72f);
            if(stage==1&&age>1.20f){
                firstRange=example.old;firstDelay=example.timing;firstTempo=example.seconds;firstDelta=example.delta;
                Tap(TrainingFace(true).center.x,TrainingFace(true).center.y);
                Check03(rwTraining&&!rwTechnical&&book.Bank==1&&book.force==0,"strength preview");
                stage=10;
            }
            if(stage==10&&age>1.80f){
                Tap(TrainApply.center.x,TrainApply.center.y);stage=11;
                var after=Now(example);
                Check03(book.Bank==0&&book.force==1&&after.Homer&&example.old<90,"training did not cross fence");
                Debug.Log($"KB03 PREVIEW old={firstRange:F3} new={after.distance:F3} timing={firstDelay:F4} dt={firstTempo:F4}");
            }
            FreezeQA("improved",2.99f);
            if(stage==11&&age>3.31f){
                Tap(TrainBack.center.x,TrainBack.center.y);stage=2;
                Check03(!rwTraining&&book.Bank==0&&book.force==1,"strength receipt");
            }
            if(stage==2&&age>4.04f){Tap(BookFooter.center.x,BookFooter.center.y);stage++;}
        }
        if(phase==Phase.RallyResult){
            if(stage==0&&age>1.35f){
                Check03(firstClear&&m.Away==3&&m.Home==2&&result==Result.Triple&&book.Bank==1,"original triple");
                Tap(397,Bottom-111);stage++;return;
            }
            if(stage==3&&age>.72f){Tap(220,Bottom-217);stage++;return;}
            if(stage==4&&age>1.67f){
                var oldShot=Kick.Solve(firstDelay,firstDelta,firstTempo,lane,1,shift,book.AddedMetres(true));
                Check03(Abs(firstDelay-kick.error)<.0005f&&Abs(firstTempo-swipeLength)<.0005f&&firstDelta==atKick,"input mismatch");
                Check03(kick.Homer&&clearedBy!=""&&Abs(kick.distance-oldShot.distance)<.02f&&m.Away==4&&m.Home==2&&m.RBI==3,"wrong range or score");
                Check03(!firstClear&&earned==0&&book.Bank==0&&book.games==0&&book.xp==0,"repeat bonus");
                Debug.Log($"KB03 GAIN {firstRange:F3} -> {kick.distance:F3} timing={kick.error:F4} dt={swipeLength:F4} repeats={earned}");
                Finish03();
            }
        }
    }
}
}
#endif
