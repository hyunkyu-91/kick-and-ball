#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    int ticketProof,pointsProof,bankProof,matchRow;
    bool CheckStatement(){
        if(scenario!="statement")return false;
        if(clock<.4f)return true;
        if(clock>21){Check03(false,"credit audit "+stage);Finish03();return true;}
        if(stage==0){
            int checks=0;
            for(int first=0;first<3;first++)
            for(int bases=0;bases<=7;bases++)
            for(int inn=1;inn<=9;inn++)
            for(int diff=-7;diff<=7;diff++){
                int old=(bases==0?0:bases==1||bases==2||bases==4?1:bases==7?3:2);
                bool full=first==0||bases==7||(inn>=7&&diff<=0&&-diff<=old+1);
                Check03(ShortReaction(false,first,false,bases,inn,diff)!=full,"timing branch");
                Check03(!ShortReaction(true,first,true,bases,inn,diff),"special shortened");
                checks++;
            }
            Debug.Log($"KB08 CUT selection {checks} game and {checks} special cases");
            stage=1;
        }
        if(stage==1){
            selectedDuty=matchRow==0?Match.Role.Kicker:matchRow==1?Match.Role.Starter:matchRow==2?Match.Role.Middle:Match.Role.Closer;
            selectedSlot=4;StartMatch();StageMatch();
            ticketProof=book.revision;pointsProof=points;bankProof=book.Bank;
            Check03(CanInspect&&!breakdown,"credit tap not available");
            int outsiders=Max(0,24-(m.Conceded*12+m.Allowed*3+m.Walked*6)/(m.Retired>3?2:1));
            int prior=m.OnStaff?34+m.Retired*5+Min(24,m.Ks*5)+outsiders+
                (m.Assignment==Match.Role.Starter&&m.Retired==6?24:0):
                45+13*m.Hits+17*m.HR+5*m.RBI+(m.Away>m.Home?20:0)+planReward;
            Check03(new MatchCredit(m,planReward).Total==prior&&gain==prior,"breakdown drift");
            stage=2;
        }else if(stage==2&&age>.79f){
            Snap("plain"+matchRow);stage++;
        }else if(stage==3&&age>.95f){
            Tap(356,571);Check03(breakdown,"show earnings");
            Snap("detail"+matchRow);stage++;
        }else if(stage==4&&age>1.28f){
            if(matchRow%2==0)Keys(true,false,false,false,false);else Tap(258,293);
            Check03(!breakdown&&phase==Phase.Final,"return to score");
            for(int q=0;q<6;q++)Tap(92,603);
            Check03(!breakdown&&ticketProof==book.revision&&pointsProof==points&&bankProof==book.Bank,"double credit");
            Tap(152,Bottom-184);Check03(phase==Phase.Clubhouse,"open training");stage++;
        }else if(stage==5&&age>.43f){
            Snap("book"+matchRow);stage++;
        }else if(stage==6&&age>.58f){
            Tap(255,Bottom-45);Check03(phase==Phase.Final&&!breakdown&&book.revision==ticketProof,"return changed award");
            stage++;
        }else if(stage==7&&age>.50f){
            Debug.Log($"KB08 PROOF {m.Assignment} xp={gain} lv={level} bank={book.Bank} stable={book.revision}");
            Tap(408,Bottom-68);Check03(phase==Phase.Title,"exit");
            matchRow++;stage=1;if(matchRow==4)Finish03();
        }
        return true;
    }
}
}
#endif
