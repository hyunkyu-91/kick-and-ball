using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    static readonly Color[] SkinTones18={new Color32(255,220,201,255),new Color32(255,235,222,255),new Color32(222,157,117,255),new Color32(147,84,62,255)};
    static readonly string[] tabs18={"선수 정보","얼굴","헤어"};
    static readonly string[] faces18={"기본형","날카로운 눈","둥근 눈"};
    void Customize18(){
        Scene18(0,1.06f,.6f,.55f);
        Shade18(-edge,423+edge,A(Midnight18,.32f),true);
        if(previewPose==0){
            // Full portrait for choosing a look. A deliberate spin or drag
            // reveals the turntable used by the action previews.
            if(turning20&&HasHero){
                Center("Shadow",265,407,181,23,A(Midnight18,.66f));
                StageActor(0,draft,-1,SeasideActor.Pose.Lounge,clock,-16+fittingYaw,265,407,321,768);
            }else if(!Photo20(draft,273,72,365,tab18==1?.793f:.834f)){
                if(HasHero)Poster(0,draft,new Rect(55,78,478,354),-19+fittingYaw,true);
                else StaticPreview(74,423,349,false);
            }
        }else if(HasHero){
            float t=clock-approachAt;
            var action=previewPose==1?SeasideActor.Pose.Foot:previewPose==2?SeasideActor.Pose.Bowl:SeasideActor.Pose.Run;
            float u=Clamp01(Repeat(t,1.92f)/1.35f);
            float ang=previewPose==1?-47:previewPose==2?-11:-55;
            float x=265,feet=407,sz=313;
            Center("Shadow",x,feet,217,28,A(Midnight18,.62f));
            StageActor(0,draft,-1,action,previewPose==3?t:u,ang+fittingYaw,x,feet,sz,640);
            if(previewPose==1){
                float h=Clamp01((u-.55f)*4.8f);
                float dir=Left18?-1:1;
                float shift=Lerp(dir*.273f,hero.Instep().x+dir*.076f,S(.36f,.55f,u)*(1-S(.55f,.73f,u)));
                Ball(x+sz*(shift+dir*1.06f*h),feet-25-h*sz*.77f,51,h*400);
            }else if(previewPose==2){
                Vector2 hand=new Vector2(x,feet)+sz*hero.Palm(false,true);
                float z=S(.71f,.96f,u);
                Ball(Lerp(hand.x,420,z),Lerp(hand.y,feet-19,z),42+5*z,u*270);
            }
        }
        Sheet18(433);
        Back18(editingLater18?"선수 정보 수정":"신인 선수 등록");
        Small18("무작위",TopSkip18);
        for(int i=0;i<4;i++){
            Rect r=StylePose18(i);var c=i==previewPose;
            Fill(Move(r,0,Lift(r)),c?Citrus18:A(Midnight18,.78f),8);
            RWText(PoseTitles[i],r.center.x,r.center.y+Lift(r),18,c?Indigo:Snow18);
        }
        SpinButton20();
        RegistrationInputs();
        for(int i=0;i<3;i++){
            Rect r=Tab18(i);var on=i==tab18;
            RWText(tabs18[i],r.center.x,566,22,on?Jade18:IsOver(r)?Indigo:DimType);
            Box(r.x,590,r.width,on?4:1,on?Jade18:PrintLine);
        }
        void Row(int row,string label)=>RWText(label,27,636+row*65,19,Indigo,-1);
        void ButtonRow(int r,int i,int n,string text,bool on,int size=18)=>Pill18(Pick18(r,i,n),text,on,size);
        void Samples(int row,int n,int pick,bool hair){
            for(int i=0;i<n;i++){
                var r=Pick18(row,i,n);var c=n==4?SkinTones18[i]:Swatch(i,hair,draft.style);
                float x=r.center.x,y=r.center.y+Lift(r);
                Center("Spot",x,y,51,51,pick==i?Jade18:IsOver(r)?DimType:PrintLine);
                Center("Spot",x,y,45,45,Color.white);
                Center("Spot",x,y,39,39,c);
                if(pick==i)Stamp(Mark13.Check,x,y,24,c.grayscale<.62f?Snow18:Indigo);
            }
        }
        string note;
        if(tab18==0){
            Row(0,"성별");Row(1,"주발");Row(2,"출신 지역");
            ButtonRow(0,0,2,"남성",!fit18.female);ButtonRow(0,1,2,"여성",fit18.female);
            ButtonRow(1,0,2,"왼발",fit18.left);ButtonRow(1,1,2,"오른발",!fit18.left);
            Fill(new Rect(128,740,384,53),Ice18,6);
            Stamp(Mark13.Back,158,767,26,Jade18);Stamp(Mark13.Right,480,767,26,Jade18);
            Emblem18(fit18.region,270,766,47);
            RWText(RookieClubs.Region(fit18.region),305,766,22,Indigo,-1);
            note="출신 지역에 관계없이 8개 구단에 지원할 수 있어요.";
        }else if(tab18==1){
            for(int i=0;i<3;i++)ButtonRow(0,i,3,faces18[i],i==fit18.face,17);
            Row(0,"인상");Row(1,"피부색");Row(2,"눈동자");
            Samples(1,4,fit18.skin,false);Samples(2,6,draft.eyes,false);
            note=turning20?"초상화를 누르면 정면 그림으로 돌아갑니다.":"선수를 좌우로 드래그하면 3D로 돌려 볼 수 있어요.";
        }else{
            Row(0,"스타일");Row(1,"머리색");Row(2,"회전");
            for(int i=0;i<3;i++)ButtonRow(0,i,3,LookNames[i],i==draft.style,17);
            Samples(1,6,draft.hair,true);ButtonRow(2,0,2,"왼쪽으로",false);ButtonRow(2,1,2,"오른쪽으로",false);
            note=LookNames[draft.style]+"    /    "+ChosenTone(true);
        }
        bool bad=!string.IsNullOrEmpty(lockerError);
        if(bad)note=lockerError;
        else if(waitingForName||CompositionLive)note="한글 입력을 마치면 Enter를 눌러 주세요.";
        else if(!Athlete.CleanName(draftName,out _)){note="이름은 한글, 영문, 숫자로 1~5자까지 입력하세요.";bad=true;}
        else if(!Athlete.ReadNumber(draftNumber,out _)){note="1~99 사이의 등번호를 입력하세요.";bad=true;}
        RWText(note,270,824,17,bad?Punch18:DimType);
        CTA18(writingLook?"등록 중":editingLater18?"변경 완료":"선수 등록",!bad&&!writingLook);
        SigningFields();
    }
    void Card18(){
        Scene18(0,1.1f,.63f);Shade18(310,650+edge,A(Midnight18,.98f));
        Back18("선수 등록증");
        float u=1-S(0,.54f,age);
        var m=GUI.matrix;Pivot(new Vector2(270,420),-2.4f-6*u,1-.12f*u,1-.12f*u);
        float y=134+128*u;
        Fill(new Rect(56,y+12,438,610),A(Midnight18,.48f),20);
        Fill(new Rect(51,y,438,610),Snow18,18);
        Fill(new Rect(51,y,438,80),Midnight18,18);Box(51,y+48,438,32,Midnight18);
        Lead("K&B",81,y+40,30,Citrus18,-1);
        Lead("ROOKIE    /    "+player.Shirt,459,y+40,17,Sky18,1);
        Still18("places",new Rect(61,y+89,418,288),new Rect(.004f,.504f,.49f,.49f),.53f,.26f);
        if(!Photo20(player,273,y+92,285,.85f)&&HasHero)Poster(1,player,new Rect(68,y+89,404,288),-11,true);
        Box(61,y+374,418,5,Jade18);
        NameLabel(81,y+428,40,244,Indigo,-1);
        Lead(player.Shirt,455,y+430,72,Jade18,1);
        RWText(RookieClubs.Region(data18.region)+"    /    "+(Left18?"왼발":"오른발")+"    /    "+(Female18?"여성":"남성"),83,y+482,21,DimType,-1);
        Box(78,y+518,386,1,PrintLine);
        for(int i=0;i<55;i++)Box(80+i*3,y+543,(i*17%11)>6?2:1,34,Indigo);
        Lead("등록 완료",452,y+559,24,Jade18,1);
        GUI.matrix=m;
        RWText("첫 번째 일정    ·    신인 공개 테스트",270,806,20,Snow18,0,true);
        CTA18("테스트장으로");
    }
    void Introduction18(){
        Scene18(0,1.04f,.5f);Grain18(age,26,.45f);
        Speaker18(0,276,129,464);
        Sheet18(625,true);Back18("공개 테스트장");
        Lead("윤서 코치",36,642,26,Citrus18,-1);RWText("신인 담당",173,643,17,Pale,-1);
        RWText(player.name+" 선수, 긴장 풀어요.",35,708,28,Snow18,-1);
        RWText("차는 법과 던지는 법, 둘 다 해 볼 거예요.",35,762,21,Ice18,-1);
        RWText("평가는 자신 있는 쪽으로 딱 다섯 번이에요.",35,799,21,Ice18,-1);
        CTA18("연습 시작");
    }
    void Registration18(){
        Scene18(0,1.07f,.68f);
        if(!Photo20(player,276,58,313)&&HasHero)Poster(0,player,new Rect(95,67,431,329),-13,true);
        Back18("공개 테스트 지원");Sheet18(360);
        Lead("어느 쪽으로 뛸까요?",28,384,32,Indigo,-1);
        RWText("지원 분야에 맞춰 계약 조건이 달라져요.",29,428,19,DimType,-1);
        for(int i=0;i<2;i++){
            var r=Role18(i);var on=choice18==i;
            var col=on?Indigo:IsOver(r)?Ice18:Color.white;
            Fill(Move(r,0,3),PrintLine,9);Fill(r,col,9);
            Box(r.x,r.y+12,6,104,on?Citrus18:Jade18);
            Stamp(i==0?Mark13.Boot:Mark13.Curve,92,r.center.y,74,on?Citrus18:Jade18);
            Lead(i==0?"타자":"투수",151,r.center.y-24,28,on?Citrus18:Indigo,-1);
            RWText(i==0?"타이밍과 방향으로 안타를 노려요.":"구속과 제구로 타자를 상대해요.",152,r.center.y+22,18,on?Ice18:DimType,-1);
            if(on)Stamp(Mark13.Check,473,r.center.y-21,32,Sky18);
        }
        Small18("두 동작 다시 연습하기",Rehearse18,true);
        CTA18(choice18<0?"지원 분야 선택":(choice18==0?"타자":"투수")+" 5구 테스트 시작",choice18>=0);
    }
}
}
