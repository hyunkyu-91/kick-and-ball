using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    void Strip18(int i,float y,float h,float x,float z=1,float opacity=1){
        var uv=i==0?new Rect(.005f,.690f,.99f,.306f):i==1?
            new Rect(.005f,.390f,.99f,.294f):new Rect(.005f,.003f,.99f,.380f);
        Still18("film",new Rect(0,y,540,h),uv,x,.5f,z,opacity);
    }
    void Wordmark18(float y){
        var save=GUI.matrix;
        float v=1-S(0,.49f,age);
        Pivot(new Vector2(270,y),-4,.99f+.13f*v,.99f+.13f*v);
        Slant(270,y,-.16f);
        void Name(string s,float x,float yy,int sz,Color c){
            RWText(s,x-4,yy+10,sz,Midnight18);
            RWText(s,x-3,yy+6,sz,Azure18);
            RWText(s,x-1,yy+3,sz,Jade18);
            RWText(s,x,yy,sz,c);
        }
        for(int i=0;i<3;i++){
            Box(45+i*10,y-15+i*15,63-i*12,6+i,Sky18);
            Box(417,y-24+i*15,62-i*11,7,Sky18);
        }
        Name("킥",150,y,124,Snow18);Name("앤",265,y+4,102,Citrus18);Name("볼",378,y,124,Snow18);
        GUI.matrix=save;
        Lead("K I C K    &    B A L L",270,y-93,18,Ice18,0,true);
        for(int i=0;i<2;i++){
            Stamp(Mark13.Back,136+i*17,y+106,34,Citrus18);
            Box(386,y+101+i*8,36-13*i,4,Sky18);
        }
        Lead("R E W I N D",270,y+105,33,Snow18,0,true);
    }
    string Chapter18(){
        var p=data18.page;
        if(p==Page18.Create)return "신인 등록";
        if(p<=Page18.Choose)return "공개 테스트 접수";
        if(p==Page18.Test)return Job18+" 테스트   "+data18.N+"/5";
        if(p==Page18.Report)return "스카우트 리포트";
        if(p<=Page18.Signature)return "드래프트";
        if(p<=Page18.Meeting)return "입단 첫날";
        if(p<Page18.Career||Fixtures18==0)return "데뷔전";
        return "프로 1년 차   ·   "+Fixtures18+"경기";
    }
    void Cover18(){
        Scene18(-1,1.016f+.016f*Sin(age*.6f),.32f,.5f);
        Shade18(-edge,368+edge,A(Midnight18,.72f),true);
        Shade18(619,348+edge,A(Midnight18,.98f));
        Grain18(clock,32,.69f,true);
        Wordmark18(204+(1-S(0,.4f,age))*38);
        var sound=TitleSound18;
        Fill(Face(476,sound.center.y,53,53),A(Midnight18,.73f),27);
        Stamp(muted?Mark13.Muted:Mark13.Audio,476,sound.center.y,30,IsOver(sound)?Citrus18:Snow18);
        if(!guard18)Small18("다시 보기",TitleReplay18);
        if(guard18){
            RWText("신인 기록 보호 중",270,Bottom-254,26,Citrus18,0,true);
            RWText("기록 충돌 또는 손상이 있어 저장을 중단했습니다.",270,Bottom-219,17,Snow18,0,true);
        }else if(data18.seq>0){
            float y=Bottom-249;
            Fill(Face(270,y,420,76),A(Midnight18,.89f),7);
            if(data18.Signed)Emblem18(Club18,98,y,57);else Lead(player.Shirt,101,y,32,Sky18);
            NameLabel(143,y-12,23,188,Snow18,-1);
            RWText(Chapter18(),142,y+15,16,Ice18,-1);
            if(HasResume)RWText("경기 중",456,y,18,Citrus18,1);
        }else RWText("그해, 나의 첫 시즌",270,Bottom-234,23,Snow18,0,true);
        CTA18(guard18?"저장 상태 확인":data18.seq==0?"신인으로 시작":"이어하기",!guard18,TitlePlay18);
        if(data18.seq>0||legacy18||guard18)Small18("선수 선택",TitleOld18);
        else if(!guard18){
            RWText("선수 커리어",270,Bottom-71,17,Pale);
            Box(205,Bottom-47,130,1,A(Snow18,.35f));
        }
    }
    void Settings18(){
        Box(0,-edge,W,H+2*edge,A(Midnight18,.8f));
        Fill(Face(270,475,472,406),Snow18,13);
        Lead("환경 설정",270,334,31,Indigo);
        Pill18(Face(270,420,406,81),"경기 소리      "+(muted?"끔":"켬"),!muted,22);
        Pill18(Face(270,507,406,81),"자동 진행      "+(quick?"빠르게":"보통"),quick,22);
        CTA18("닫기",true,Face(270,610,408,65));
    }
}
}
