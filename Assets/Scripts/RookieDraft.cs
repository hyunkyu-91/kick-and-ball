using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    void Evaluation18(){
        var d=data18;
        Scene18(0,1.12f,.26f);Shade18(0,365,A(Midnight18,.9f));
        if(!Photo20(player,374,42,347)&&HasHero)Poster(1,player,new Rect(177,43,380,314),-22,true);
        Back18("스카우트 리포트",false,false);
        Lead(d.Grade,38,183,110,Snow18,-1,true);
        Lead(d.Score+"점",157,202,28,Citrus18,-1,true);
        NameLabel(36,277,33,169,Snow18,-1);RWText(Job18+"  /  "+player.Shirt,39,317,18,Sky18,-1,true);
        Sheet18(384);
        int top=0,sum=0,good=0,home=0;
        for(int i=0;i<5;i++){
            var g=d.results[i];int value=d.arm?g.speed:g.metres10;
            sum+=value;top=Max(top,value);
            if(d.arm?g.strike:g.hit)good++;
            if(g.homer)home++;
            float x=75+i*97;
            Lead((i+1)+"구",x,397,17,DimType);
            RWText(g.call,x,434,g.call.Length>4?14:18,g.homer||g.strike?Jade18:Indigo);
            Lead(g.score.ToString(),x,476,28,g.score>79?Jade18:Indigo);
            if(i>0)Box(x-49,397,1,87,PrintLine);
        }
        Rule18(508);
        void Stat(float x,string lab,string v){
            RWText(lab,x,546,17,DimType);Lead(v,x,584,25,Indigo);
        }
        Stat(102,d.arm?"스트라이크":"안타 / 홈런",d.arm?good+" / 5":good+" / "+home);
        Stat(270,d.arm?"평균 구속":"평균 비거리",d.arm?(sum*.2f).ToString("F1")+" km/h":(sum*.02f).ToString("F1")+" m");
        Stat(440,d.arm?"최고 구속":"최장 비거리",d.arm?top+" km/h":(top*.1f).ToString("F1")+" m");
        Rule18(618);
        for(int i=0;i<3;i++){
            float y=656+44*i;
            RWText(Focus18(i),33,y,19,Indigo,-1);float p=d.Avg(i)*.01f;
            Fill(new Rect(129,y-5,300,10),PrintLine,5);
            float w=300*p*S(.21f,.79f,age);if(w>1)Fill(new Rect(129,y-5,w,10),d.Talent==i?Jade18:Azure18,5);
            Lead(d.Avg(i).ToString(),499,y,21,Indigo,1);
        }
        RWText(d.Score==0?"첫 도전은 끝났어요. 8개 구단이 성장 가능성을 봤어요.":
            Focus18(d.Talent)+"에 주목한 구단부터 제안을 살펴보세요.",270,810,18,Jade18);
        CTA18("신인 드래프트 입장");
    }
    void Reveal18(){
        Scene18(1,1.09f-.09f*S(0,3.6f,age));
        Shade18(540,420+edge,A(Midnight18,.83f));
        Back18("신인 드래프트",false,false);Small18("건너뛰기",TopSkip18);
        float u=S(.1f,.56f,age);
        Lead("KICK & BALL",270,343,18,A(Citrus18,u),0,true);
        NameLabel(270,406,51,380,A(Snow18,u));
        RWText("등번호 "+player.Shirt+"    /    "+Job18+" 부문",270,465,21,A(Sky18,u));
        int count=0;
        for(int i=0;i<8;i++){
            float t=.64f+.18f*i;
            if(age<t)continue;count++;
            float z=1-Pow(1-S(t,t+.26f,age),2);
            float x=100+113*(i%4),y=616+i/4*111;
            Emblem18(i,x,y+29*(1-z),98*z);
            if(z<.9f)Center("Flash",x,y,100,100,A(Color.white,1-z));
        }
        if(count==8){
            RWText(player.name+" 선수에게 8개 구단이 제안했습니다.",270,807,20,Snow18,0,true);
            CTA18("제안서 확인");
        }else Lead(count+"   /   8",270,831,30,Citrus18);
        Grain18(age,18,.52f,true);
    }
    void Table18(){
        Box(0,-edge,540,960+2*edge,Snow18);
        Box(0,-edge,540,177+edge,Midnight18);
        Back18("계약 제안   /   8개 구단");
        Small18(sort18==0?"관심도순":sort18==1?"보장액순":"성과급순",TopSkip18);
        Lead("최대 "+Cash18(data18.Proposal(0).total)+"만원",28,117,32,Citrus18,-1);
        RWText("모든 구단 동일",511,115,17,Ice18,1);
        RWText("첫 3경기    ·    "+(data18.arm?"선발 2이닝, 중계·마무리 1이닝":"타순은 계약 후 감독과 결정"),28,153,17,Pale,-1);
        RWText("구단  /  영입 이유",36,203,16,DimType,-1);
        RWText("보장액",331,203,16,DimType,1);
        RWText("최대 성과급",450,203,15,DimType,1);
        RWText("고정",489,203,16,DimType);
        for(int i=0;i<8;i++){
            int id=Rank18(i);var r=Row18(i);var o=data18.Proposal(id);
            bool pinned=data18.pin==id;float y=r.center.y;
            if(pinned||IsOver(r)||data18.club==id)Fill(r,pinned?Ice18:IsOver(r)?new Color32(227,240,241,255):new Color32(251,239,211,255),6);
            Box(r.x,y-23,4,46,RookieClubs.Main(id));
            Emblem18(id,60,y,57);
            RWText(RookieClubs.Name(id),99,y-13,19,Indigo,-1);
            RWText(o.need,99,y+13,16,DimType,-1);
            Lead(Cash18(o.salary+o.signing),330,y,22,Indigo,1);
            Lead("+"+Cash18(o.bonus),441,y,21,Jade18,1);
            if(pinned)Stamp(Mark13.Star,489,y,30,Citrus18);
            else{
                Fill(Face(490,y,29,29),IsOver(Pin18(i))?Jade18:PrintLine,15);
                Stamp(Mark13.Plus,490,y,16,Midnight18);
            }
            if(i<7)Box(32,r.yMax+1,477,1,PrintLine);
        }
        Box(0,826,540,134+edge,Midnight18);
        if(data18.pin>=0){
            Emblem18(data18.pin,67,878,64);
            RWText(RookieClubs.Name(data18.pin)+" 비교 고정",120,865,22,Citrus18,-1);
            RWText("비교할 다른 구단의 행을 눌러 주세요.",120,904,18,Snow18,-1);
        }else{
            RWText("구단을 누르면 보직별 성과급을 볼 수 있어요.",270,868,20,Snow18);
            RWText("오른쪽 + 로 비교할 팀 고정     /     단위 만원",270,909,17,Sky18);
        }
    }
    string Band18(int k)=>data18.arm?RoleName((Match.Role)(k+1)):k==0?"1~2번":k==1?"3~5번":"6~9번";
    string BandDetail18(int k)=>data18.arm?Assigned((Match.Role)(k+1))+" 직접 투구":
        k==0?"상위 타순  ·  첫 공격을 이끌어요":k==1?"중심 타순  ·  주자를 홈으로 불러요":"하위 타순  ·  다음 타순으로 이어요";
    void CompareView18(){
        int c=Club18,p=data18.pin,job=Preview18;
        bool two=p>=0&&p!=c;
        var o=data18.Proposal(c);
        Scene18(1);Box(0,-edge,540,380+edge,A(Midnight18,.66f));
        Back18("구단 제안서");Small18(c==p?"고정 해제":"비교 고정",TopSkip18);
        for(int i=0;i<2;i++)Stamp(i==0?Mark13.Back:Mark13.Right,Compare18(i).center.x,174,36,IsOver(Compare18(i))?Citrus18:Snow18);
        Emblem18(c,184,154,110);
        RWText(RookieClubs.Name(c),247,128,25,Snow18,-1,true);
        RWText(o.reason,247,170,18,Sky18,-1,true);
        RWText("관심도 "+o.fit,247,203,16,Citrus18,-1,true);
        void Money(float x,string title,int value){
            RWText(title,x,249,17,Ice18);Lead(Cash18(value),x,287,27,Snow18);
        }
        Money(89,"계약금",o.signing);Money(267,"연봉",o.salary);Money(445,"최대 성과급",o.bonus);
        Sheet18(337);
        RWText("보직별 미리보기",32,353,20,Indigo,-1);
        RWText("계약 후 감독과 결정",508,353,16,DimType,1);
        for(int i=0;i<3;i++)Pill18(Option18(i),Band18(i),job==i,20);
        RWText(BandDetail18(job),270,455,18,Jade18);
        Rule18(484);
        if(two){
            var other=data18.Proposal(p);
            for(int col=0;col<2;col++){
                var g=col==0?o:other;float x=col==0?27:285;
                Emblem18(g.club,x+24,523,47);
                RWText(RookieClubs.Name(g.club),x+54,524,18,col==0?Jade18:Indigo,-1);
                RWText("보장 "+Cash18(g.signing+g.salary),x+7,564,18,DimType,-1);
                for(int j=0;j<3;j++){
                    var goal=g.Goal(job,j);
                    RWText(goal.label,x+7,612+j*48,17,Indigo,-1);
                    Lead("+"+goal.pay,x+221,612+j*48,19,Jade18,1);
                }
            }
            Box(268,500,1,229,PrintLine);
        }else{
            RWText("첫 3경기 개인 성적",34,525,22,Indigo,-1);RWText("성과급  /  만원",507,525,17,DimType,1);
            for(int j=0;j<3;j++){
                var goal=o.Goal(job,j);float y=583+j*62;
                Lead("0"+(j+1),33,y,18,DimType,-1);RWText(goal.label,87,y,23,Indigo,-1);
                Lead("+"+goal.pay,505,y,26,Jade18,1);
            }
        }
        Rule18(742);
        RWText("보직이 달라도 최대액은 같고, 각 성과급은 합산돼요.",270,771,17,DimType);
        Lead("최대 "+Cash18(o.total)+"만원",270,816,26,Indigo);
        CTA18(RookieClubs.Region(c)+" 계약서 보기");
    }
    void DrawInk18(System.Collections.Generic.IList<int> points,Rect area,Color col,float weight){
        var from=Endorse18;var prior=Vector2.zero;
        for(int i=0;i<points.Count;i++){
            int p=points[i];if(p<0)continue;
            Vector2 v=InkPt18(p);
            v=new Vector2(area.x+(v.x-from.x)/from.width*area.width,area.y+(v.y-from.y)/from.height*area.height);
            if(i>0&&points[i-1]>=0)Bar(prior,v,weight,col);
            Center("Spot",v.x,v.y,weight+1,weight+1,col);
            prior=v;
        }
    }
    void SignView18(){
        int c=Club18;var o=data18.Proposal(c);
        Scene18(1);Shade18(0,960,Midnight18);
        Back18("신인 계약서");
        Fill(new Rect(22,104,496,724),Snow18,11);
        Box(23,116,494,5,RookieClubs.Main(c));
        Emblem18(c,101,194,99);
        RWText(RookieClubs.Name(c),167,175,30,Indigo,-1);
        RWText(player.name+"   /   "+Job18+"   /   "+player.Shirt,168,221,20,DimType,-1);
        Rule18(263);
        void Line(float y,string label,string value,bool bold=false){
            RWText(label,49,y,20,DimType,-1);
            Lead(value+"만원",490,y,bold?30:24,bold?Jade18:Indigo,1);
        }
        Line(309,"계약금",Cash18(o.signing));Line(359,"연봉",Cash18(o.salary));Line(411,"개인 성과급","최대 "+Cash18(o.bonus));
        Line(466,"보장액",Cash18(o.signing+o.salary),true);
        Rule18(504);
        RWText("선수 서명",49,544,19,Indigo,-1);Small18("지우기",Wipe18,true);
        Rect r=Endorse18;Fill(r,Ice18,6);
        Box(r.x+17,r.yMax-22,r.width-34,1,MutedInk);
        if(ink18.Count==0)RWText("이곳에 마우스로 서명해 주세요.",270,r.center.y,20,DimType);
        DrawInk18(ink18,r,Indigo,4);
        RWText("확정 후에는 소속 구단을 바꿀 수 없어요.",270,769,18,Indigo);
        RWText("첫 3경기 보직 고정   ·   금액은 계약 기록에 남아요.",270,800,16,DimType);
        CTA18("서명하고 입단 확정",EnoughInk18());
    }
}
}
