using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    string EarnedNames(bool arm,int mask){
        var names=arm?ArmNames:Titles;
        string list="";
        for(int i=1;i<names.Length;++i)if((mask&(1<<(i-1)))!=0)
            list+=(list.Length>0?"  ·  ":"")+names[i];
        return list;
    }
    string LevelPerk(bool pitching){
        if(oldLevel>=level)return "";
        float gained=pitching?Delivery.Ceiling(level,book.force)-Delivery.Ceiling(oldLevel,book.force):
            Kick.RangeGain(level)-Kick.RangeGain(oldLevel);
        return (pitching?"최고 구속 +":"최대 비거리 +")+
            gained.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)+(pitching?" km/h":" m");
    }
    void ShowProgress(bool arm){
        Rect panel=ResultCredit;
        bool cap=level>=10,advanced=level>oldLevel;
        float t=breakdown?1:EaseOut(.08f,1.02f,ScoreAge);
        int raw=Clamp(points-gain+RoundToInt(gain*t),0,points);
        float p=raw>=900?1:raw%100*.01f;
        float y=panel.center.y;
        Fill(panel,IsOver(panel)?new Color32(220,241,233,255):new Color32(233,240,236,255),12);
        if(advanced){
            RWText("Lv. "+oldLevel,43,y-32,18,DimType,-1);
            Stamp(Mark13.Right,107,y-32,20,Lagoon);
            Lead("Lv. "+level,126,y-32,29,Flare,-1);
        }else Lead("Lv. "+level,43,y-32,28,Indigo,-1);
        string status=breakdown?"이닝별 득점":cap&&!advanced?"기여도 보기":"경험치  +"+gain;
        RWText(status,464,y-32,20,Lagoon,1);
        Arrow(482,y-31,7,Lagoon,breakdown);
        Meter(46,y-4,314,11,p,advanced?Flare:Lagoon,PrintLine,10);
        RWText(cap?"최고 레벨":(points%100)+" / 100",491,y+1,17,Indigo,1);
        string left=advanced?LevelPerk(arm):cap?NextPersonal(arm):"다음 레벨까지 "+(100-points%100)+" XP";
        string reward=WorkoutMax?"훈련 완료":earned>0?"훈련 +"+earned+"   남음 "+book.Bank+"회":"남은 훈련 "+book.Bank+"회";
        RWText(left,44,y+34,left.Length>16?16:17,advanced?Flare:DimType,-1);
        RWText(reward,491,y+34,17,Lagoon,1);
    }
    string ArmTakeaway(){
        if(StarterPay(m)>0)return "선발 임무 완수    6아웃 보너스 +24";
        if(m.Conceded==0)return m.Ks>0?"잡아낸 삼진    "+m.Ks+"개":"무실점으로 막았어요";
        if(m.Walked>0)return "다음엔 코너보다 안쪽을 노려요";
        return "초구와 다른 구종으로 타이밍을 뺏어 봐요";
    }
    string KickTakeaway(){
        if(planComplete)return PlanName+" 성공   경험치 +"+planReward;
        if(best>0)return (recordBest?"비거리 신기록   ":"최장   ")+Metres(best)+" m    "+topSpeed+" km/h";
        if(m.PA>m.AB)return (m.PA-m.AB)+"볼넷으로 출루";
        return "다음엔 짧은 킥으로 수비 틈을 노려요";
    }
}
}
