using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    void Welcome18(){
        int id=Club18;var d=data18;
        Scene18(1,1.04f);Shade18(-edge,265+edge,A(Midnight18,.78f),true);
        Emblem18(id,270,276,295,.43f);
        float lift=42*(1-S(0,.62f,age));
        if(HasHero)StageActor(0,player,-1,SeasideActor.Pose.Lounge,clock,-12+10*Sin(.84f*age),272,629+lift,495,896);
        Grain18(age,52,.76f,true);
        float flash=1-S(.02f,.38f,age)+.45f*(1-S(0,.14f,Abs(age-1.08f)));
        Box(0,-edge,540,H+edge*2,A(Color.white,Clamp01(flash)));
        Back18("입단식",false,false);
        Lead("WELCOME",270,114,44,Citrus18,0,true);
        Sheet18(665);
        Emblem18(id,91,719,105);
        RWText(HomeName18,161,686,21,Jade18,-1);
        NameLabel(158,735,39,237,Indigo,-1);Lead(player.Shirt,502,714,61,Indigo,1);
        Rule18(780);
        Lead("K&B NEWS",33,815,17,Punch18,-1);
        RWText(RookieClubs.Region(id)+", 신인 "+Job18+" "+player.name+" 영입",149,815,19,Indigo,-1);
        CTA18("감독실로");
    }
    string ChoiceName18()=>data18.arm?RoleName((Match.Role)spot18)+" 투수":spot18+"번 타자";
    int RoleChoice18=>data18.arm?spot18-1:RookieClubs.Role(Match.Role.Kicker,spot18);
    void Talk18(){
        int id=Club18;
        Scene18(2,1.18f,.5f,.35f);Shade18(0,380,A(Midnight18,.56f));
        Speaker18(1,320,68,378);
        Back18("감독 면담");
        Fill(new Rect(23,232,135,52),Midnight18,4);Emblem18(id,51,258,45);
        RWText("감독",86,259,20,Snow18,-1);
        Sheet18(338);
        string rec=data18.arm?RoleName((Match.Role)data18.Preferred):data18.Preferred+"번";
        string subject=rec=="마무리"||rec=="중계"?rec+"는":rec+"은";
        RWText(player.name+" 선수, "+subject+" 어때?",31,351,27,Indigo,-1);
        RWText("네 장점은 "+Focus18(data18.Talent)+". 결정은 네게 맡기지.",31,398,19,DimType,-1);
        for(int i=0;i<(data18.arm?3:9);i++){
            Rect r=Meeting18(i);bool selected=i+1==spot18;
            Fill(Move(r,0,Lift(r)),selected?Indigo:IsOver(r)?Ice18:new Color32(232,238,238,255),7);
            Color c=selected?Snow18:Indigo;
            float y=r.center.y+Lift(r);
            if(data18.arm){
                Lead(RoleName((Match.Role)(i+1)),r.x+28,y,25,c,-1);
                RWText(Assigned((Match.Role)(i+1))+"   ·   "+(i==0?"두 이닝":"한 이닝"),246,y,20,c);
            }else Lead((i+1)+"번",r.center.x-8,y,24,c);
            if(i+1==data18.Preferred)Stamp(Mark13.Star,r.xMax-23,y-8,24,Citrus18);
            else if(selected)Stamp(Mark13.Check,r.xMax-24,y,22,Sky18);
        }
        var goal=data18.Proposal(id).Goal(RoleChoice18,0);
        int p=RoleChoice18;
        RWText((data18.arm?Assigned((Match.Role)spot18):Band18(p))+"   /   "+goal.label+" 달성 시 +"+goal.pay+"만원",270,749,19,Jade18);
        RWText("첫 3경기 고정    ·    추천 자리로 돌아가기",270,Bottom-135,17,DimType);
        CTA18(ChoiceName18()+"로 결정");
    }
    void Room18(){
        Scene18(2,1.012f,.51f);
        Back18("나의 첫 라커");
        float y=268;
        Fill(Face(270,y,277,75),RookieClubs.Main(Club18),8);
        Emblem18(Club18,171,y,57);
        NameLabel(211,y,23,129,Snow18,-1);Lead(player.Shirt,392,y,29,Snow18,1);
        Speaker18(2,157,327,318);
        var o=data18.Proposal(Club18);
        Fill(new Rect(285,375,232,202),Snow18,9);
        Box(285,390,5,174,Jade18);
        RWText("데뷔 목표",310,411,19,Jade18,-1);
        var goal=o.Goal(data18.ChosenRole,0);
        RWText(goal.label,310,466,26,Indigo,-1);
        RWText("3경기 합산",310,518,16,DimType,-1);Lead("+"+goal.pay,500,518,21,Jade18,1);
        Sheet18(637,true);
        Lead("팀 동료  ·  민준",33,658,22,Citrus18,-1);
        RWText(player.name+", 여기야. 네 자리!",33,712,27,Snow18,-1);
        RWText("첫 경기부터 "+Position18()+"라니, 기대할게.",33,759,21,Ice18,-1);
        Emblem18(AwayClub18,54,811,39);
        RWText("오늘 상대    "+AwayName18,86,811,18,Sky18,-1);
        CTA18("그라운드로");
    }
    void Tunnel18(){
        float p=S(.12f,2.7f,age);
        Scene18(3,1+.64f*p,.5f,.5f);
        Shade18(490,470+edge,A(Midnight18,.84f));
        Grain18(age,15,.68f,true);
        Lead("D E B U T",270,723,24,Citrus18,0,true);
        RWText("지금, 내 이름이 불렸다.",270,781,30,Snow18,0,true);
        Small18("건너뛰기",TopSkip18);
        Box(0,-edge,540,960+2*edge,A(Color.white,S(2.27f,2.7f,age)));
    }
    void Announce18(){
        Scene18(3,1.91f,.5f,.5f);
        Shade18(0,960,A(Midnight18,.89f));
        Back18("프로 데뷔전");
        // LED ribbon, player introduction and the first live match all use the chosen club.
        Fill(new Rect(19,112,502,227),Indigo,11);Fill(new Rect(25,118,490,215),Midnight18,7);
        for(int i=0;i<40;i++)Box(26,122+i*5,488,1,A(Blue,.38f));
        Lead("OPENING   GAME",270,148,18,Citrus18);
        Emblem18(Club18,135,224,105);Emblem18(AwayClub18,405,224,105);
        Lead("VS",270,221,32,Snow18);
        RWText(HomeName18,135,299,21,Snow18);RWText(AwayName18,405,299,21,Snow18);
        Bar(new Vector2(0,377),new Vector2(540,350),8,Citrus18);
        float q=1-S(.14f,.55f,age);
        float z=9*Sin(age*.44f);
        if(HasHero)Poster(1,player,new Rect(42+z+q*156,344,498,429),-12);
        Shade18(560,378,Midnight18);
        Lead(player.Shirt,35,703,92,Citrus18,-1,true);
        NameLabel(180,705,43,315,Snow18,-1);
        RWText(Position18()+"   /   "+(Left18?"왼발":"오른발")+"   /   "+RookieClubs.Region(data18.region)+" 출신",38,771,21,Sky18,-1);
        RWText(data18.arm?Assigned((Match.Role)data18.duty)+"만 직접 던져요. 나머지는 자동으로 진행돼요.":
            "내 타석만 직접 차요. 나머지는 자동으로 진행돼요.",38,817,18,Snow18,-1);
        CTA18("9이닝 경기 시작");
    }
    void Ledger18(){
        Box(0,-edge,540,H+edge*2,Snow18);
        Box(0,-edge,540,299+edge,Midnight18);
        Back18("신인 계약 기록");
        var o=data18.Proposal(Club18);int key=data18.ChosenRole;var stats=DealStats18;
        int paid=o.Earned(key,stats);
        Emblem18(Club18,84,161,112);NameLabel(160,140,34,212,Snow18,-1);
        RWText(HomeName18+"   /   "+Position18(),162,189,18,Ice18,-1);
        DrawInk18(data18.ink,new Rect(378,101,125,69),Citrus18,2);
        int bank=o.salary+o.signing;
        Lead("확정 "+Cash18(bank+paid)+"만원",34,257,31,Citrus18,-1);
        RWText("최대 "+Cash18(o.total)+"만원",505,260,19,Snow18,1);
        RWText("계약금 "+Cash18(o.signing)+"    +    연봉 "+Cash18(o.salary)+"    +    성과급 "+paid,270,343,18,DimType);
        Rule18(384);
        Lead("개인 성과급",28,424,27,Indigo,-1);
        RWText(data18.settled?"정산 완료":Fixtures18+" / 3 경기",506,424,19,Jade18,1);
        for(int i=0;i<3;i++){
            var goal=o.Goal(key,i);bool ok=goal.Met(stats);
            float y=500+i*84;
            Fill(Face(270,y,484,72),ok?Ice18:Color.white,7);
            Stamp(ok?Mark13.Check:Mark13.Target,59,y,28,ok?Jade18:DimType);
            RWText(goal.label,89,y,20,Indigo,-1);
            RWText(goal.Progress(stats),324,y,17,DimType);
            Lead("+"+goal.pay,496,y,21,ok?Jade18:MutedInk,1);
        }
        RWText(data18.settled?"첫 세 경기 성적으로 정산을 마쳤어요.":"경기 승패와 관계없이 개인 성적으로 정산해요.",270,740,18,Jade18);
        RWText("계약 금액은 기록용이에요. 훈련 기회는 경기로 얻어요.",270,775,17,DimType);
        RWText(data18.settled?"홈에서 보직 변경과 3연전을 이용할 수 있어요.":"첫 3경기를 마치면 보직 변경과 3연전이 열려요.",270,811,17,DimType);
        CTA18(statement18?"경기 결산으로":"홈으로");
    }
}
}
