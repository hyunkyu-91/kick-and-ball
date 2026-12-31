using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
// Grades are derived from the existing ledger. No new save field, no clock,
// no random roll and no reward for replaying or for the opposing team's score.
public sealed partial class RecordBook {
    public int Progress(bool arm,int id){
        if(arm)return id==1?strikeouts:id==2?pitchGames:outsPitched;
        return id==1?hits:id==2?games:id==3?rbis:homers;
    }
    public static int Target(bool arm,int id,int step){
        if(id==1)return step==2?12:30;
        if(id==2)return step==2?8:20;
        if(arm)return step==2?45:96;
        if(id==3)return step==2?20:40;
        return step==2?10:25;
    }
    public static int StageAt(bool arm,int id,int value)=>value>=Target(arm,id,3)?3:value>=Target(arm,id,2)?2:1;
    public int Grade(bool arm,int id)=>id<=0||!(arm?KnowsPitch(id):Owns(id))?0:StageAt(arm,id,Progress(arm,id));
    int Extra(bool arm,int id)=>Max(0,Grade(arm,id)-1);
    public int ExtraForce(bool scoring)=>equipped==4||equipped==3&&scoring?Extra(false,equipped):0;
    public int ExtraTouch(bool low)=>equipped==1||equipped==2&&low?Extra(false,equipped):0;
    public int PacePerk(int id)=>(id==1?3:5)+Extra(true,id);
    public float SpinPerk=>(15+Extra(true,2)*5)*.01f;
    public float ReachPerk(int id)=>(id==3?5:3)+1.25f*Extra(false,id);
    public int ContactPerk(int id)=>(id==1?8:24)+4*Extra(false,id);
    public float PitchBonus(int strikes,int balls)=>armWorn==1&&strikes+balls==0?PacePerk(1):
        armWorn==3&&strikes==2?PacePerk(3):0;
    public float PitchCurve=>armWorn==2?SpinPerk:0;
}
public sealed partial class Game {
    string PerkText(bool arm,int id){
        if(arm){
            if(id==2)return "커브 회전 +"+RoundToInt(book.SpinPerk*100)+"%";
            return (id==1?"초구":"2스트라이크")+" 최고 구속 +"+book.PacePerk(id)+" km/h";
        }
        if(id<=2)return (id==2?"짧은 킥 ":"")+"정타 여유 +"+book.ContactPerk(id)+" ms";
        return (id==3?"득점권 ":"")+"장타 +"+book.ReachPerk(id).ToString("0.##")+" m";
    }
    string TitleGoal(bool arm,int id,int grade){
        if(grade==0)return "";
        if(grade==3)return "최고 단계";
        int now=book.Progress(arm,id);
        int target=RecordBook.Target(arm,id,grade+1);
        string unit=arm?(id==1?"삼진":id==2?"등판":"아웃"):(id==1?"안타":id==2?"경기":id==3?"타점":"홈런");
        return unit+"  "+now+" / "+target;
    }
    static string Numeral(int n)=>n==3?"III":n==2?"II":"I";
    void TitleGoalTag(bool arm,int id,float y,bool active){
        int grade=book.Grade(arm,id);
        if(grade==0)return;
        float start=arm&&id==1||!arm&&id==2?238:221;
        Color ink=active?SkyMint:Lagoon;
        var slot=Face(start+13,y,31,22);
        Fill(slot,active?Swirl:Indigo,7);
        Lead(Numeral(grade),start+12,y,14,active?Indigo:Milk);
        RWText(TitleGoal(arm,id,grade),start+37,y,14,ink,-1);
    }
    int GainedGrade(bool arm){
        if(m==null||!m.Done||clutch||practice)return 0;
        int worn=arm?book.armWorn:book.equipped;
        int count=arm?3:4;
        int chosen=0;
        for(int id=1;id<=count;id++){
            if(book.Grade(arm,id)<2)continue;
            int delta=arm?(id==1?m.Ks:id==2?1:m.Retired):id==1?m.Hits:id==2?1:id==3?m.RBI:m.HR;
            int old=RecordBook.StageAt(arm,id,book.Progress(arm,id)-delta);
            if(old>=book.Grade(arm,id))continue;
            if(worn==id)return id;
            if(chosen==0)chosen=id;
        }
        return chosen;
    }
    void ShowPromotion(bool arm,int n,float y){
        if(arm)Center("ArmBadge"+n,50,y,47,47);else Badge(n,50,y,48,true);
        string name=arm?ArmNames[n]:Titles[n];
        RWText("칭호 강화",84,y-13,17,Flare,-1);
        RWText(name+"  "+Numeral(book.Grade(arm,n)),169,y-13,19,Indigo,-1);
        RWText(PerkText(arm,n),84,y+13,16,Lagoon,-1);
    }
}
}
