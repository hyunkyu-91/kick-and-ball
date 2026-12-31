#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    bool ArmBadgeQA(){
        if(clock<.49f)return true;
        if(clock>12){Check03(false,"badge timeout "+stage);Finish03();return true;}
        if(scenario=="armcheck"){
            Check03(book.armHonours==7&&book.armWorn==3&&book.pitchGames==1&&book.xp==136,"failed to persist pitcher titles");
            selectedDuty=Match.Role.Starter;
            Arm(true,false);
            float speed=Delivery.Ceiling(level,book.force);
            Check03(Abs(RollWithPerk(0,0,1500).speed-speed)<.0001f,"two strike bonus too early");
            SimMound(Result.Foul);SimMound(Result.Strike);
            Check03(Abs(RollWithPerk(0,0,1500).speed-speed-5)<.0001f,"two strikes bonus missing");
            Snap("twoStrike");Debug.Log("KB06 PITCH BADGE RELOAD first +0 / two strikes +5");
            Finish03();return true;
        }
        if(stage==0){
            Check03(!EquipArm(3)&&book.armWorn==0,"locked title allowed");
            selectedDuty=Match.Role.Starter;
            Arm(false,true);Check03(phase==Phase.Title,"practice role started as league");
            Arm(false,false);
            int guard=0;
            while(!m.Done&&guard++<240){
                if(m.MyPitch&&phase==Phase.Ready)SimMound(Result.Strike);
                else AutoStep();
            }
            Check03(m.Ks==6&&m.PeakStreak==6&&m.CleanFrames==2&&m.Done&&m.Conceded==0&&m.Retired==6,"complete pitcher ledger");
            Check03(book.pitchGames==1&&gain==136&&level==2&&book.xp==136&&book.armHonours==7&&armUnlocks==7&&book.armWorn==0,"honours not credited");
            AutoStep();Snap("perfect");stage=1;
        }else if(stage==1&&age>.58f){
            Tap(254,Bottom-182);
            Tap(254,Bottom-182);
            Check03(book.armWorn==0,"double click equipped an arm title");
            Check03(phase==Phase.Clubhouse&&showArmTitles,"new titles not shown");stage=2;Snap("titles");
        }else if(stage==2&&age>.52f){
            Tap(141,476);Check03(!showArmTitles,"record tab");Snap("record");stage=3;
        }else if(stage==3&&age>1){
            Tap(385,476);Tap(342,TitleLine(1));
            Check03(showArmTitles&&book.armWorn==1,"cannot wear");Snap("equipped");stage=4;
        }else if(stage==4&&age>1.5f){
            Arm(true,false);
            float baseSpeed=Delivery.Ceiling(level,book.force);
            Check03(Abs(RollWithPerk(-19,0,1350).speed-baseSpeed-3)<.0001f,"first perk missed");
            Snap("bonusOne");stage=5;
        }else if(stage==5&&age>.39f){
            SimMound(Result.Strike);
            Check03(Abs(RollWithPerk(-19,0,1350).speed-Delivery.Ceiling(level,book.force))<.0001f,"first perk stayed");
            var old=RollWithPerk(0,18,900);
            Check03(EquipArm(2),"spin equip");
            var next=RollWithPerk(0,18,900);
            Check03(Abs(next.Target-old.Target)<.00001f&&Abs(next.bend-old.bend*1.15f)<.00001f,"spin changes strike");
            Snap("bonusTwo");stage=6;
        }else if(stage==6&&age>.4f){
            Check03(EquipArm(3),"finish perk");
            SimMound(Result.Strike);Snap("bonusThree");stage=7;
        }else if(stage==7&&age>.4f){
            store.QABeforeSwap=()=>throw new IOException("optional failure");
            Check03(!EquipArm(2)&&book.armWorn==3&&!pendingSave&&book.pitchGames==1&&book.xp==136,"failed promotion not reverted");
            store.QABeforeSwap=null;
            Debug.Log($"KB06 BADGES owned={book.armHonours} chosen={book.armWorn} XP={book.xp} six_out_pay=24 K={book.strikeouts} spin=1.15 aim=same retry=rolled-back");
            Finish03();
        }
        return true;
    }
}
}
#endif
