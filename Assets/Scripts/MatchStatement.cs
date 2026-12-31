using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // Both settlement and the visible statement read the same components.
    // Reading the statement has no effect on the save file or the simulation.
    readonly struct MatchCredit {
        public readonly int entry,first,second,third,fourth,fifth;
        public readonly bool arm;
        public int Total=>entry+first+second+third+fourth+fifth;
        public MatchCredit(Match a,int plan=0){
            arm=a.OnStaff;
            if(arm){
                int rate=a.Retired>3?2:1;
                entry=34;first=a.Retired*5;second=Min(24,a.Ks*5);
                third=Max(0,24-(a.Conceded*12+a.Allowed*3+a.Walked*6)/rate);
                fourth=StarterPay(a);fifth=0;
            }else{
                entry=45;first=a.Hits*13;second=a.HR*17;
                third=a.RBI*5;fourth=a.Away>a.Home?20:0;fifth=plan;
            }
        }
    }
    bool breakdown;
    bool CanInspect=>!practice&&!clutch&&phase==Phase.Final&&m!=null&&m.Done&&awarded;
    void ToggleBreakdown(){
        if(!CanInspect)return;
        breakdown=!breakdown;FX(0,.65f);
        if(qa){
            var earnedDetail=new MatchCredit(m,planReward);
            Debug.Log($"KB08 XP active={breakdown} gain={gain} detail={earnedDetail.Total} arm={m.OnStaff} bank={book.Bank} rev={book.revision}");
        }
    }
    void ScoreEarnings(float y){
        var credit=new MatchCredit(m,planReward);
        Surface(ScorePanel,Stock.Night,15);
        Box(270,y-53,2,106,Line);
        void Item(bool secondColumn,int row,string name,int amount){
            float x=secondColumn?298:42;
            float cy=y-40+row*40;
            Text(name,x,cy,19,amount>0?Wh:Pale,-1);
            Text(amount==0?"–":"+"+amount,x+196,cy,21,amount>0?Gold:Pale,1);
        }
        Item(false,0,credit.arm?"등판":"경기 출전",credit.entry);
        Item(false,1,credit.arm?"아웃 "+m.Retired+"개":"안타 "+m.Hits+"개",credit.first);
        Item(false,2,credit.arm?"삼진 "+m.Ks+"개":"홈런 추가",credit.second);
        Item(true,0,credit.arm?"실점 억제":"타점 "+m.RBI+"점",credit.third);
        Item(true,1,credit.arm?"선발 6아웃":"팀 승리",credit.fourth);
        if(credit.arm)Text("팀 승패와 무관",396,y+40,18,Teal);
        else Item(true,2,planOn?PlanName:"작전 성공",credit.fifth);
    }
    string Spotlight(bool arm){
        if(arm){
            string amount=Innings(m.Retired)+"이닝";
            if(m.Conceded==0)return amount+" 무실점";
            if(m.Ks>0)return amount+" "+m.Ks+"삼진";
            return "최고 "+maxPitch+" km/h";
        }
        if(m.HR>0)return m.HR+"홈런   "+m.RBI+"타점";
        if(m.Hits>1)return m.PA+"타석  "+m.Hits+"안타";
        if(m.RBI>0)return m.RBI+"타점";
        if(m.PA>m.AB)return (m.PA-m.AB)+"볼넷 출루";
        if(m.Hits>0)return m.Hits+"안타";
        return "다음 타석을 향해";
    }
    bool CurrentAward(bool arm,int id)=>returnPage==Phase.Final&&m!=null&&m.OnStaff==arm
        &&((arm?armUnlocks:newTitles)&(1<<(id-1)))!=0;
}
}
