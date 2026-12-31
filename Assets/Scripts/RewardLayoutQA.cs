#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using System;
namespace KickAndBall {
public sealed partial class Game {
    // Layout stress test only. The masks and level transition are deliberate
    // worst cases; this runner is never used as a live gameplay example.
    bool RewardLayoutQA(){
        if(scenario!="prizes")return false;
        if(clock<.45f)return true;
        if(clock>9){Check03(false,"reward UI timeout");Finish03();return true;}
        if(stage==0){
            selectedSlot=3;selectedDuty=Match.Role.Kicker;StartMatch();StageMatch();
            PlayerPage();Check03(TrainOnce(true)&&pageNotice,"train notice absent");
            Snap("trained");stage++;
        }else if(stage==1&&age>.36f){
            Tap(275,Bottom-54);
            Check03(phase==Phase.Final&&!pageNotice&&string.IsNullOrEmpty(message),"training popup leaked");
            Snap("returned");stage++;
        }else if(stage==2&&age>.40f){
            level=6;oldLevel=3;points=534;gain=276;newTitles=15;
            Check03(EarnedNames(false,newTitles)=="첫 안타  ·  틈새 사냥꾼  ·  해결사  ·  홈런왕","title list");
            Snap("hitter4");stage++;
        }else if(stage==3&&age>.70f){
            newTitles=12;
            Snap("hitter2");stage++;
        }else if(stage==4&&age>.96f){
            newTitles=0;oldLevel=9;level=10;
            Snap("hitterMax");stage++;
        }else if(stage==5&&age>1.19f){
            level=book.Level;points=book.xp;
            BackToTitle();selectedDuty=Match.Role.Starter;StartMatch();StageMatch();
            oldLevel=8;level=10;armUnlocks=7;
            Check03(EarnedNames(true,7)=="첫 탈삼진  ·  연속 삼진  ·  삼자범퇴","arm titles");
            Check03(book.equipped==0&&book.armWorn==0&&book.games==1&&book.pitchGames==1,"title auto-equipped");
            Snap("arm3");stage++;
        }else if(stage==6&&age>.41f){armUnlocks=5;Snap("arm2");stage++;}
        else if(stage==7&&age>.76f){armUnlocks=0;Snap("arm0");stage++;}
        else if(stage==8&&age>1.03f){
            Debug.Log("KB07 LAYOUT staged prizes, 4/2/0 hitter and 3/2/0 pitching, rapid return cleared, no auto equip");
            Finish03();
        }
        return true;
    }
}
}
#endif
