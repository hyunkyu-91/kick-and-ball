using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // The ribbon is painted in the same space as the art so it also tracks contact zoom.
    void StadiumAds18(bool mound,bool recap=false){
        var matrix=GUI.matrix;
        GUI.matrix=matrix*Matrix4x4.TRS(new Vector3(recap?-160:0,recap?-114-edge:-edge,0),
            Quaternion.identity,new Vector3(recap?860/540f:1,((recap?1529:960)+edge*2)/960f,1));
        bool tournament=HomeClub18>=0;
        int host=pitchMode?HomeClub18:AwayClub18;
        Color kit=tournament?RookieClubs.Main(host):Azure18;
        Color lining=tournament?RookieClubs.Accent(host):Sky18;
        float y=mound?392:292,h=mound?27:20;
        Box(0,y-h/2-1,540,h+2,Midnight18);
        Box(0,y-h/2,540,1,lining);
        Box(0,y+h/2,540,1,A(Wh,.48f));
        for(int i=0;i<7;i++){
            float x=40+i*77;
            if(i%2==1){
                var old=GUI.matrix;Slant(x,y,-.148f);
                Box(x-37,y-h/2+1,74,h-1,i==3?Jade18:Punch18);
                GUI.matrix=old;
                Lead("KICK & BALL",x,y+1,mound?12:11,Snow18);
            }else{
                if(tournament)Emblem18(host,x-25,y,h-2);
                RWText(tournament?RookieClubs.Short(host):"PRO   TEST",x+(tournament?8:0),y+1,mound?13:11,Snow18);
            }
        }
        void Cloth(float x,float yy,float d){
            Fill(Face(x,yy,d,d),kit,2);
            if(tournament)Emblem18(host,x,yy,d*.99f);
            else Stamp(Mark13.Star,x,yy,d*.78f,Citrus18);
            Box(x-d/2,yy-d/2,d,1,lining);
        }
        if(mound){Cloth(270,273,32);Cloth(95,288,20);Cloth(443,288,20);}
        else Cloth(44,206,27);
        GUI.matrix=matrix;
    }
    int previousBonus18;
    bool statement18;
    Rect Earnings18=>Face(270,ReceiptY(725),491,44);
    bool Waiting18=>pendingSave||BlockWrites18||FirstDeal18&&Fixtures18>=data18.GamesInDeal;
    void OpenStatement18(){
        if(!ResultContract18||phase!=Phase.Final)return;
        if(Waiting18){
            RetrySave();CloseDeal18();
            if(Waiting18){
                Notice(BlockWrites18?"저장본 보호 중   ·   다시 실행해 주세요.":"경기 저장이 끝나면 계약 기록을 볼 수 있어요.",4);
                return;
            }
        }
        statement18=true;Show18(Page18.Ledger);FX(0);
    }
    void CloseStatement18(){
        if(!statement18){Show18(Page18.Career);return;}
        // Stay on the same paid game. Do not replay Finish, Settle, or the award ceremony.
        statement18=false;page18=Page18.Off;
        Go(Phase.Final);
        lastMenuSpot=at;nextMenuPress=MenuNow+.28;guardedPage=phase;
    }
    bool ResultContract18=>RookieLook&&data18.Assigned&&!practice&&!IsSeriesResult&&Fixtures18>=1&&Fixtures18<=3;
    void OpeningMoney18(){
        // Preserve the opponent on the final scoreboard, through retries and on resume.
        slate18=RookieLook?Max(0,Fixtures18-(seriesGame?book.series.played:0)):0;
        previousBonus18=FirstDeal18?data18.Proposal(Club18).Earned(data18.ChosenRole,book):0;
    }
    void ResultMoney18(){
        var d=data18;var o=d.Proposal(Club18);
        int amount=o.Earned(d.ChosenRole,DealStats18);
        int add=Max(0,amount-previousBonus18);
        Rect r=Earnings18;
        float y=r.center.y+Lift(r);
        Fill(Face(270,y,489,38),IsOver(r)?new Color32(194,233,228,255):Ice18,5);
        if(Waiting18){
            RWText(BlockWrites18?"계약 기록 보호 중  ·  다시 실행해 주세요":"경기 저장 대기 중  ·  다시 시도",270,y,18,Indigo);return;
        }
        string label=add>0?"이번 성과급 +"+add:
            o.Count(d.ChosenRole,DealStats18)==3?"전부 달성":d.settled?"최종 정산":"성과급 목표 보기";
        RWText("보장 "+Cash18(o.signing+o.salary),40,y,16,Indigo,-1);
        RWText(label,241,y,17,Jade18);
        RWText("누계 "+Cash18(o.salary+o.signing+amount)+"만원",464,y,16,Indigo,1);
        Stamp(Mark13.Right,491,y,22,Jade18);
    }
}
}
