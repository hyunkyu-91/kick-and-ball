using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    const float PlateGround=482, HalfZone=43;
    Vector2 rollOrigin;
    Vector2 Pull(){
        Vector2 d=at-flick.Anchor;
        return new Vector2(Clamp(d.x*.41f,-63,63),Clamp(d.y*.29f,-64,31));
    }
    float ReleaseLine=>Bottom-119;
    static readonly string[] batters={"서진","건우","해나","도윤","이안","채린","태오","하린","유나"};
    static string ReadOpponent(int order){
        if(PlateRead.Patient(order))return order==1?"신중한 선두":order==6?"선구안":"신중한 타자";
        if(PlateRead.Power(order))return order==4?"중심 타자":"강한 킥";
        return PlateRead.Preference(order)>0?"오른쪽 선호":"왼쪽 선호";
    }
    int opponent=>(phase==Phase.Recap?m.LastOrder:m.Order)-1;
    void PlateBackground(){
        DuelBackdrop(true);
    }
    static float BootLane(Delivery p,PlateRead a,float u){
        // The plant follows the early lane. A kicker can make a limited
        // adjustment but only a ball that is touched ends at the shoe.
        float move=a.guess*S(.14f,.69f,u);
        if(a.contact)return Lerp(move,p.Target,S(.64f,.98f,u));
        if(!a.swing)return 0;
        return move;
    }
    void DrawBatter(float u){
        float delta=StrikeTime;
        bool live=phase==Phase.Roll;
        float seconds=delta;
        if(live&&!read.contact)seconds-=Clamp(read.lag,-.17f,.17f);
        // At 15 Hz an ordinary frame could skip the entire painted contact.
        // Hold its onset until the player has seen the planted foot.
        if(live&&read.contact&&delta>=0&&delta<.057f)seconds=.01f;
        float laneShift=live&&read.swing?BootLane(delivery,read,u):0;
        // A take keeps the ball between the planted feet. A late break
        // can cross in front of the shoe, but never plays the impact pose.
        if(live&&!read.swing){
            laneShift=Clamp(delivery.straight,-.84f,.84f)*S(.22f,.83f,u);
        }
        StrikeAtPlate(opponent,live&&read.swing?seconds:-1,laneShift);
    }
    Vector2 RollPoint(Delivery p,float u,out float diameter){
        float lens=.35f+.65f*u;
        float v=u/lens;
        diameter=LerpUnclamped(118,41,v);
        float x=270+p.Lane(u)*HalfZone/lens;
        float y=LerpUnclamped(ReleaseLine,PlateGround,v);
        Vector2 offset=phase==Phase.Ready&&pressed?Pull():phase==Phase.Roll?rollOrigin:Vector2.zero;
        return new Vector2(x,y)+offset*(1-v);
    }
    void Corridor(){
        var shadow=A(Deep,.46f);
        for(int a=-1;a<=1;a+=2){
            Vector2 left=new Vector2(270+a*HalfZone,PlateGround);
            Vector2 bottom=left+new Vector2(20*a,34);
            Bar(left,bottom,8,shadow);Bar(left,bottom,4,Wh);
            Bar(left,left-Vector2.right*(14*a),5,Gold);
        }
        Bar(new Vector2(270-HalfZone,PlateGround+3),new Vector2(270+HalfZone,PlateGround+3),3,A(Gold,.78f));
    }
    void RollArt(){
        bool held=aiming&&pressed&&flick.Valid&&phase==Phase.Ready;
        bool travelling=phase==Phase.Roll;
        var p=held?ArmedRoll():delivery;
        float u=travelling?Clamp01(age/p.Travel):0;
        if(held){
            var tint=p.Legal?Wh:Gold;
            for(int k=0;k<18;k++){
                float a=(k+Repeat(clock*3.2f,1))/19;
                Vector2 l=RollPoint(p,a,out float d);
                Center("Spot",l.x,l.y,d*.139f,d*.076f,A(tint,.86f));
            }
            float hit=270+p.Target*HalfZone;
            Center("Ring",hit,PlateGround,45,20,tint);
            Tape(hit,PlateGround+55,88,35,Ink);
            Text(p.Legal?"존 안":"존 밖",hit,PlateGround+54,18,p.Legal?Teal:Gold);
            Tape(270,Bottom-343,196,43,Deep);
            Text(Shape(p)+"   "+RoundToInt(p.speed)+" km/h",270,Bottom-344,20,Wh);
        }
        if(travelling&&u<.64f){
            // Once the finger lifts, briefly hold the final course even if
            // the last part of the hook changed the preview.
            float endX=270+p.Target*HalfZone;
            float opacity=1-S(.32f,.64f,u);
            var tint=p.Legal?Teal:Gold;
            float pulse=S(0,.19f,u);
            Center("Ring",endX,PlateGround,53-17*pulse,24-7*pulse,A(Deep,.86f*opacity));
            Center("Ring",endX,PlateGround,49-17*pulse,20-7*pulse,A(tint,opacity));
        }
        if(travelling&&u==1){
            float t=Max(0,StrikeTime);
            float x=270+p.Target*HalfZone;
            if(read.contact){
                float d=Clamp01((t-.032f)/.15f);
                float dir=read.Outcome==Result.Foul?Sign(p.Target+.001f)*1.18f:-Sin(kick.angle*Deg2Rad);
                float ground=PlateGround+d*(read.Live?124:47);
                float bx=x+dir*d*(read.Live?140:262);
                Center("Shadow",bx,ground,38+24*d,12+5*d);
                float by=ground-18-d*(kick.low?12:129);
                Ball(bx,by,41+24*d,t*1550);
                if(t<.13f){
                    Center("Flash",x,PlateGround-15,69+480*t,61+474*t,A(Color.white,(1-t/.13f)*.49f));
                    Center("Ring",x,PlateGround-15,35+475*t,35+475*t,A(Wh,1-t/.13f));
                }
            }else{
                float z=Clamp01(t/.25f);
                if(z<1)Ball(x+6*z*p.straight,PlateGround-18-13*z,41-z*21,720+z*90);
            }
            return;
        }
        Vector2 pt=RollPoint(p,u,out var ballSize);
        if(travelling){
            for(int i=0;i<6;i++){
                float k=Repeat(i*.263f+age*4,1);
                float px=pt.x+Cos(i*15)*ballSize*(.21f+k*.1f);
                Center("Spot",px,pt.y+5+k*ballSize*.56f,ballSize*.068f,ballSize*.038f,A(Wh,.48f*(1-k)));
            }
        }else if(!pressed){
            for(int j=0;j<2;j++){
                float alpha=Repeat(clock*1.22f-j*.27f,1);
                float y=ReleaseLine-138-alpha*42;
                var c=A(Wh,.86f*Sin(PI*alpha));
                Bar(new Vector2(252,y+12),new Vector2(270,y-3),6,c);
                Bar(new Vector2(270,y-3),new Vector2(288,y+12),6,c);
            }
        }
        Center("Shadow",pt.x,pt.y,ballSize*1.11f,ballSize*.35f);
        Ball(pt.x,pt.y-ballSize*.45f,ballSize,(travelling?u*740:0)+p.bend*170*u+(held?Kick.Aim(flick.Vector)-at.y+flick.Anchor.y:travelling?-rollOrigin.y*3.33f:0));
    }
    string Shape(Delivery ball)=>ball.Curved?(ball.bend>0?"우커브":"좌커브"):ball.speed<40?"느린 공":ball.speed>52?"속구":"직구";
    void MoundHUD(){
        if(bullpen){
            Tape(123,topPad+55,219,62,Deep);
            Arrow(41,topPad+56,8,Teal,true);
            Text("불펜    "+trial+"구",137,topPad+54,22,Wh);
            Tape(113,topPad+114,201,40,Ink);
            Text("볼  "+m.Balls+"      스트라이크  "+m.Strikes,113,topPad+113,18,Wh);
            PauseIcon();
        }else {
            HUD();
            if(TrackingField)return;
            float y=topPad+169;
            // The counter is hidden during play and returns after the call.
            int count=ShownPitches21;
            if(protect){
                Tape(153,y,279,39,Deep);
                Text("1점 지키기    ·    연습",153,y-1,18,Teal);
            }else MyPitchLine(y,count);
        }
        if(phase==Phase.Ready||phase==Phase.Roll){
            float y=topPad+133;
            var card=Face(433,y,175,77);
            Fill(card,Indigo,9);
            Center("Bolt",376,y-14,31,28);
            RWText((opponent+1)+"번  "+batters[opponent],449,y-15,20,Wh);
            RWText(ReadOpponent(opponent+1),433,y+16,17,Gold);
        }
    }
    void MoundView(){
        if(phase==Phase.Final){PitchFinal();return;}
        if(HomeScene21){HomeBackground21();HomeCrossing21();HomeHeading21();}
        else if(phase==Phase.Field||phase==Phase.Recap&&read.Live)Field();
        else {
            float u=phase==Phase.Roll?Clamp01(age/delivery.Travel):0;
            var cam=GUI.matrix;
            PlateBackground();
            PlateCrew21();
            DrawBatter(u);
            Corridor();
            if(phase!=Phase.Recap){
                if(phase==Phase.Ready&&!pressed&&clock>=noticeUntil){
                    Img("Fade",0,Bottom-158,W,163+edge,Deep);
                    Tape(270,Bottom-51,438,47,A(Deep,.87f));
                    Text(history.repeat>0&&trial<=3?"같은 공을 읽었어요   ·   손끝을 꺾어 커브":
                        history.repeat>0?"같은 공을 읽었어요   ·   코스를 바꿔 봐요":
                    trial==0?(MouseHints?"공을 위로 드래그하고 놓으세요":"공을 위로 밀고 손을 떼세요"):trial==1?"흰 선 사이로 굴려 보세요":
                        trial==2?"손끝을 옆으로 꺾으면 커브":"천천히 밀면 느린 공   ·   빠르게 밀면 속구",270,Bottom-52,19,Wh);
                }
                RollArt();
                if(phase==Phase.Ready&&!pressed)NextPitchInfo();
            }
            GUI.matrix=cam;
        }
        MoundHUD();
        if(phase==Phase.Recap)PitchCall();
        else if(phase==Phase.Roll){
            if(PerkOn(delivery))ShowPlanAtPlate(true);
            Tape(270,Bottom-64,349,49,Ink);
            Text(Shape(delivery)+"    "+RoundToInt(delivery.speed)+" km/h",225,Bottom-65,22,Wh);
            Box(337,Bottom-77,2,26,Line);
            Text(delivery.Legal?"존 안":"존 밖",387,Bottom-65,20,delivery.Legal?Teal:Gold);
        }
    }
}
}
