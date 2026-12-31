using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
[System.Serializable] internal class DrillMark18 {
    public int score, power, control, tech, metres10, speed;
    public bool hit, homer, strike;
    public string call="";
}
public sealed partial class Game {
    // A trial owns its clock, pointer history, result and animation. No Match,
    // career bonuses, live-game input, RNG, or save state enter this simulation.
    enum Beat18 { Ready, Incoming, Outgoing, Impact, Review }
    sealed class Trial18 {
        public bool arm,exam,held,sent,sound;
        public int index,button;
        public float age,time,hintUntil;
        public readonly Flick pen=new Flick();
        public Beat18 beat;
        public Kick flight;
        public Delivery pitch;
        public Vector2 pull;
        public DrillMark18 mark;
        public bool Curve=>exam&&index==3;
        public bool Free=>exam&&index==4&&arm;
        public int Side=>index==1?-1:index==2?1:0;
        public float Lane=>Curve?-.47f:Side*.72f;
        public float Bend=>Curve?85:0;
        public float Roll=>!exam?1.40f:Curve?1.44f:index==4?.86f:index==0?1.24f:1.15f;
        public float Meet=>Wind18+Roll;
        public float Zone=>Side*.60f;
        public string Course=>!exam?(arm?"투구 연습":"킥 연습"):
            Curve?(arm?"변화구":"느린 커브"):index==4?(arm?"자유 투구":"빠른 공"):
            Side<0?"왼쪽":Side>0?"오른쪽":"정면";
        public void Start(Beat18 b){ beat=b;age=0;button=0; }
    }
    const float Wind18=.78f;
    Trial18 drill18;
    string DrillStatus18=>drill18==null?"":drill18.beat.ToString();
    bool DrillReady18=>drill18!=null&&drill18.beat==Beat18.Ready;
    float DrillUntil18=>drill18!=null&&drill18.beat==Beat18.Incoming?drill18.Meet-drill18.age:-1;
    void PrepDrill18(bool arm,bool exam,int done){
        drill18=new Trial18{arm=arm,exam=exam,index=exam?Clamp(done,0,4):0};
    }
    void CancelDrill18(){
        var d=drill18;
        if(d==null||d.sent)return;
        d.held=false;d.button=0;
        if(d.beat==Beat18.Incoming||d.beat==Beat18.Ready)PrepDrill18(d.arm,d.exam,d.index);
    }
    void StepDrill18(float dt){
        var d=drill18;
        if(d==null||d.sent||dt<=0)return;
        d.age+=dt;d.time+=dt;
        switch(d.beat){
            case Beat18.Incoming:
                if(d.age>d.Meet+.30f)GradeKick18(d,Kick.Strike(d.age-d.Meet));
                break;
            case Beat18.Outgoing:
                if(d.age>=d.pitch.Travel)GradePitch18(d);
                break;
            case Beat18.Impact:
                if(!d.sound&&d.age>=.065f){
                    d.sound=true;
                    if(d.arm)FX(d.pitch.Legal?2:8,.63f);
                    else FX(d.mark.homer?4:d.flight.distance>0?3:d.flight.result==Result.Foul?2:6,.78f);
                }
                if(d.age>=(d.arm?.35f:d.mark.homer?.70f:.53f))d.Start(Beat18.Review);
                break;
        }
    }
    static int Points18(float fraction)=>RoundToInt(100*Clamp01(fraction));
    static void GradeKick18(Trial18 d,Kick k){
        d.held=false;d.flight=k;
        var a=d.mark=new DrillMark18{call=k.result==Result.Strike?"헛스윙":Name(k.result),
            hit=Kick.Value(k.result)>0,homer=k.Homer};
        if(k.result==Result.Strike&&k.error>.30f)a.call="놓침";
        if(k.distance>0){
            a.power=Points18(k.power);
            a.control=Points18(1-InverseLerp(3,40,Abs(k.angle-d.Lane*30)));
            a.tech=Points18(1-InverseLerp(.044f,.21f,Abs(k.error)));
            a.metres10=RoundToInt(k.distance*10);
            a.speed=RoundToInt(31+91*k.power);
            a.score=RoundToInt(.30f*a.power+.27f*a.control+.28f*a.tech+
                (a.homer?15:a.hit?11:3));
        }else if(k.result==Result.Foul){
            a.tech=Points18(.5f*(1-InverseLerp(.044f,.263f,Abs(k.error))));
            a.score=8+RoundToInt(.24f*a.tech);
        }
        d.Start(Beat18.Impact);
    }
    static void GradePitch18(Trial18 d){
        var p=d.pitch;
        var a=d.mark=new DrillMark18{call=p.Legal?"스트라이크":"볼",
            strike=p.Legal,speed=RoundToInt(p.speed)};
        // The curve and free trials have no left/right mandate. The strike
        // corridor is identical to the game, even for edge strikes.
        float error=d.Free||d.Curve?Max(0,Abs(p.Target)-1):Abs(p.Target-d.Zone);
        a.power=Points18(InverseLerp(31,Delivery.Ceiling(1,0),p.speed));
        a.control=Points18(1-InverseLerp(.10f,.97f,error));
        float bend=Abs(p.bend);
        a.tech=Points18(InverseLerp(.07f,.78f,bend));
        float precision=d.Curve?a.tech:d.Free?Max(a.power,a.tech):a.control;
        a.score=p.Legal?RoundToInt(15+.29f*a.control+.22f*a.power+.34f*precision):
            RoundToInt(.13f*a.power+.07f*a.tech);
        d.Start(Beat18.Impact);
    }
    Rect Skip18=>Face(437,topPad+52,144,54);
    Rect Retry18=>Face(128,Bottom-61,206,66);
    Rect Advance18=>drill18.exam?Face(270,Bottom-61,476,67):Face(382,Bottom-61,266,66);
    void FinishDrill18(Trial18 d){
        if(d.sent||d.exam&&d.mark==null)return;
        d.sent=true;d.held=false;FX(1,.7f);
        if(d.exam)DrillScored18(d.mark);
        else DrillLearned18(d.arm);
    }
    bool KeyDrill18(bool back,bool next){
        var d=drill18;
        if(d==null||d.sent||!back&&!next)return false;
        if(back){ if(!d.exam)FinishDrill18(d);return true; }
        if(d.beat==Beat18.Review)FinishDrill18(d);
        else if(!d.arm&&d.beat==Beat18.Ready){d.Start(Beat18.Incoming);FX(0,.65f);}
        return true;
    }
    void TouchDrill18(Vector2 pos,int action){
        var d=drill18;
        if(d==null||d.sent)return;
        if(action==0){
            if(d.held)return;
            d.button=0;
            if(d.beat==Beat18.Review){
                d.button=Advance18.Contains(pos)?1:!d.exam&&Retry18.Contains(pos)?2:0;
                return;
            }
            if(d.beat!=Beat18.Ready&&d.beat!=Beat18.Incoming)return;
            if(!d.exam&&Skip18.Contains(pos)){d.button=3;return;}
            if(pos.y<525||pos.y>Bottom||pos.x<0||pos.x>W)return;
            if(!d.arm&&d.beat==Beat18.Ready){d.Start(Beat18.Incoming);FX(0,.65f);}
            d.held=true;d.pull=Vector2.zero;d.pen.Begin(pos,d.time);d.hintUntil=0;
            return;
        }
        if(d.button!=0){
            if(action!=2)return;
            int id=d.button;d.button=0;
            if(id==1&&Advance18.Contains(pos)||id==3&&Skip18.Contains(pos))FinishDrill18(d);
            else if(id==2&&Retry18.Contains(pos)){FX(0,.65f);PrepDrill18(d.arm,false,0);}
            return;
        }
        if(!d.held)return;
        d.pen.Move(pos,d.time,action==2);
        var delta=pos-d.pen.Anchor;
        if(d.arm)d.pull=new Vector2(Clamp(.41f*delta.x,-63,63),Clamp(.29f*delta.y,-64,31));
        if(action!=2)return;
        d.held=false;
        if(!d.pen.Valid||!d.arm&&d.age<Wind18){
            d.pull=Vector2.zero;d.hintUntil=d.time+.85f;
            return;
        }
        if(d.arm){
            d.pitch=Delivery.From(d.pen,1,0,0);
            d.Start(Beat18.Outgoing);FX(7,.5f);
        }else{
            GradeKick18(d,Kick.Solve(d.age-d.Meet,d.pen.Vector,d.pen.Seconds,d.Lane,1,bend:d.pen.Turn));
        }
    }

    void PaintDrill18(){
        var d=drill18;
        if(d==null)return;
        var matrix=GUI.matrix;var tint=GUI.color;
        GUI.color=Color.white;
        DuelBackdrop(d.arm);
        if(d.arm)PaintPitch18(d);else PaintKick18(d);
        if(d.beat==Beat18.Review)Review18(d);
        else if(d.beat!=Beat18.Impact)Cue18(d);
        Strip18(d);
        GUI.matrix=matrix;GUI.color=tint;
    }
    void Strip18(Trial18 d){
        float y=topPad+13;
        Fill(new Rect(17,y,506,d.exam?107:76),A(Indigo,.96f),14);
        float mid=y+(d.exam?30:38);
        Stamp(d.arm?Mark13.Target:Mark13.Boot,54,mid,37);
        if(d.exam){
            RWText((d.arm?"투수":"타자")+" 테스트",83,mid,20,SkyMint,-1);
            Lead(d.Course,299,mid,24,Sail);
            RWText((d.index+1)+"  /  5",492,mid,21,Foil,1);
            for(int i=0;i<5;i++){
                float x=79+i*95.5f,cy=y+76;
                bool current=i==d.index,reveal=current&&d.beat==Beat18.Review;
                bool complete=i<d.index||reveal;
                Color accent=complete?SkyMint:current?Foil:A(Sail,.42f);
                if(current)Fill(Face(x,cy,89,39),accent,7);
                else if(i<4&&i+1!=d.index)Box(x+47,cy-12,1,24,A(Sail,.26f));
                string n=complete?(reveal?d.mark.score:PriorScore18(i))+"점":(i+1)+"구";
                RWText(n,x,cy,19,current?Indigo:accent);
            }
        }else{
            RWText(d.arm?"기본기  2 / 2":"기본기  1 / 2",82,mid,19,SkyMint,-1);
            Lead(d.Course,271,mid,23,Sail);
            if(d.beat==Beat18.Ready||d.beat==Beat18.Incoming){
                Fill(Skip18,A(Sail,d.button==3?.26f:.11f),9);
                RWText("건너뛰기",Skip18.center.x,mid,19,Sail);
            }else RWText("무료 연습",438,mid,18,Foil);
        }
    }
    static string Task18(Trial18 d){
        if(!d.arm){
            if(!d.exam)return "위로 밀다가 공이 원에 닿으면 놓아 봐.";
            if(d.Curve)return "끝에서 왼쪽으로 휘어. 한 박자 기다려.";
            if(d.index==4)return "이번엔 빠른 공이야. 살짝 일찍 출발해.";
            if(d.Side!=0)return (d.Side<0?"왼쪽":"오른쪽")+" 위로 밀어. 공이 오는 쪽으로!";
            return "정면으로 길게 밀고 원에서 놓아 봐.";
        }
        if(d.Free)return "자신 있는 공을 흰 선 안으로 굴려 봐.";
        if(d.Curve)return "끝에서 손을 살짝 꺾어 커브를 넣어 봐.";
        if(d.Side!=0)return (d.Side<0?"왼쪽":"오른쪽")+" 표식을 노려. 조금만 기울여 봐.";
        return "흰 선 한가운데로 공을 굴려 봐.";
    }
    void Cue18(Trial18 d){
        bool ready=d.beat==Beat18.Ready;
        bool preview=d.held&&d.pen.Valid;
        float b=Bottom;
        if(!d.arm){
            Img("Fade",0,672,540,H+edge-672,Indigo);
            Vector2 anchor=d.held?d.pen.Anchor:new Vector2(270,b-102);
            if(!preview){
                var dir=Kick.Ray(d.Lane*30);
                Center("Ring",anchor.x,anchor.y,76,76,d.held?Foil:Swirl);
                for(int j=0;j<2;j++){
                    float a=Repeat(d.time*1.35f-j*.32f,1);
                    var p=anchor+dir*(10+47*a);
                    var c=A(Sail,Sin(a*PI));
                    var tail=p-dir*12;
                    var wing=new Vector2(-dir.y,dir.x)*17;
                    Bar(tail+wing,p,5,c);Bar(tail-wing,p,5,c);
                }
            }else{
                for(int i=1;i<Min(14,d.pen.Count);i++){
                    var p=d.pen.Trail(i);var q=d.pen.Trail(i-1);
                    if(Min(p.y,q.y)>=677)Bar(p,q,10-i*.48f,A(Swirl,1-i/14f));
                }
            }
            if(ready){
                Tape(270,b-188,459,50,A(Indigo,.91f));
                RWText(Task18(d),270,b-188,20,Sail);
            }
            string txt=ready?(MouseHints?"아래를 마우스로 누르면 투구 시작":"아래를 누르면 투구 시작"):
                d.age>=d.Meet-.09f?"지금 놓기!":d.time<d.hintUntil?"다시 누르고 위로 밀기":
                d.age>=d.Meet-.36f?"위로 밀어!":preview?"공이 원에 닿으면 놓기":
                d.held?"누른 채로 공을 기다려":"다시 눌러 위로 밀고 놓기";
            RWText(txt,270,b-33,21,d.age>=d.Meet-.36f&&!ready?Foil:Sail,0,true);
        }else{
            bool moving=d.beat==Beat18.Outgoing;
            var p=moving?d.pitch:preview?Delivery.From(d.pen,1,0,0):default;
            string guide=moving||preview?Shape(p)+"    "+RoundToInt(p.speed)+" km/h    ·    "+(p.Legal?"존 안":"존 밖"):
                d.time<d.hintUntil?"위로 더 길게 밀고 놓아 봐.":d.held?"위로 밀어 방향을 잡고 놓기":Task18(d);
            Img("Fade",0,b-124,540,H+edge-b+124,Indigo);
            Tape(270,b-45,467,52,A(Indigo,.91f));
            RWText(guide,270,b-45,20,(preview||moving)&&!p.Legal?Foil:Sail);
            if(!d.held&&!moving){
                Tape(270,594,313,45,A(Indigo,.91f));
                RWText(MouseHints?"공을 위로 드래그하고 놓기":"공을 위로 밀고 놓기",270,594,20,SkyMint);
            }
        }
    }
    void PaintKick18(Trial18 d){
        bool ready=d.beat==Beat18.Ready,live=d.beat==Beat18.Incoming;
        float now=live?d.age-Wind18:ready?-Wind18:d.beat==Beat18.Impact?d.Roll+d.flight.error+d.age:1;
        PitcherClose(Clamp01(1+now/Wind18),now,now<0);
        if(!live&&!ready){
            if(d.beat==Beat18.Impact)Contact18(d);
            return;
        }
        float u=now/d.Roll;
        float off=Abs(d.Meet-d.age);
        Vector2 aim=new Vector2(270+106*d.Lane*S(.10f,.68f,u),628);
        for(int i=-1;i<=1;i+=2){
            float x=270+113*i;
            Bar(new Vector2(x,669),new Vector2(x+16*i,669),4,Sail);
            Bar(new Vector2(x,669),new Vector2(x-7*i,649),4,Sail);
        }
        float diameter=live?78+Clamp(off*205,0,116):95;
        Color glow=off<.044f?Foil:off<.125f?SkyMint:Sail;
        Center("Ring",aim.x,aim.y,diameter,diameter,glow);
        Center("Spot",aim.x,aim.y,76,76,A(glow,.12f));
        if(u<0)return;
        var point=ServePoint(u,d.Lane,d.Bend);
        float size=RollDiameter(u);
        if(d.held&&d.pen.Valid){
            var vector=d.pen.Vector;
            Color penColor=Abs(Kick.Aim(vector))>45?Flare:SkyMint;
            var path=vector.normalized*Clamp(vector.magnitude,64,207);
            for(int j=1;j<=13;j++){
                var q=aim+Kick.PathPoint(path,j/13f,d.pen.Turn);
                if((q-aim).sqrMagnitude<42*42||(q-point).sqrMagnitude<50*50)continue;
                Center("Spot",q.x,q.y,11,11,A(Indigo,.65f));
                Center("Spot",q.x,q.y,8,8,penColor);
            }
        }
        Center("Shadow",point.x,point.y+size*.43f,size*1.22f,size*.42f);
        Ball(point.x,point.y,size,390*u);
        if(off<.08f)Center("Ring",aim.x,aim.y,95,95,Foil);
    }
    void Contact18(Trial18 d){
        var k=d.flight;
        float u=Max(0,1+k.error/d.Roll),t=d.age;
        if(k.result==Result.Strike){
            u+=t/d.Roll;
            var miss=ServePoint(u,d.Lane,d.Bend);
            if(miss.y<Bottom+70)Ball(miss.x,miss.y,RollDiameter(u),390*u);
            return;
        }
        Vector2 meet=ServePoint(u,d.Lane,d.Bend);
        float size=RollDiameter(u);
        float sweep=S(0,.065f,t),follow=S(.08f,.37f,t);
        float foot=RookieLook&&Left18?-1f:1f;
        Vector2 toe=meet+new Vector2(foot*(132*(1-sweep)-98*follow),size*.22f+350*(1-sweep)-20*follow+445*S(.33f,.51f,t));
        var old=GUI.matrix;
        Pivot(toe,foot*(-23+13*follow),foot);
        if(RookieLook&&ReadyInk18())DrawBoot18(toe);else Img("Boot",toe.x-100,toe.y-2,210,480);
        GUI.matrix=old;
        float travel=Clamp01((t-.075f)/.445f);
        float x=meet.x+Sin(k.angle*Deg2Rad)*travel*(k.result==Result.Foul?620:259);
        float y=meet.y+(k.TimingFoul?332:k.low?-143:-224)*travel-
            (k.low?19:k.Homer?191:76)*Sin(PI*travel);
        float shot=Lerp(size,k.TimingFoul?99:27,travel);
        float flash=S(.035f,.065f,t)*(1-S(.065f,.27f,t));
        if(flash>0){
            float w=k.Homer?409:284;
            Center("Flash",meet.x,meet.y+9,w,w,A(Color.white,flash));
        }
        Ball(x,y,shot,390*u+travel*640);
        if(t>.095f&&k.Homer){
            float w=184+20*(1-S(.095f,.25f,t));
            Center("Perfect",419,184,w,w*.328f);
        }
    }
    Vector2 PitchPoint18(Trial18 d,Delivery p,float u,out float diameter){
        float lens=.35f+.65f*u,v=u/lens;
        diameter=Lerp(118,41,v);
        return new Vector2(270+p.Lane(u)*HalfZone/lens,Lerp(ReleaseLine,PlateGround,v))+d.pull*(1-v);
    }
    void PaintPitch18(Trial18 d){
        bool ready=d.beat==Beat18.Ready,rolling=d.beat==Beat18.Outgoing;
        bool preview=ready&&d.held&&d.pen.Valid;
        var p=preview?Delivery.From(d.pen,1,0,0):d.pitch;
        float u=ready?0:rolling?Clamp01(d.age/p.Travel):1;
        // Zone test. The receiver watches the ball through, without a swing.
        StrikeAtPlate(0,-1,Clamp(p.straight,-.84f,.84f)*S(.22f,.83f,u));
        Corridor();
        if(ready&&!d.Free&&!d.Curve){
            float x=270+d.Zone*HalfZone;
            Center("Spot",x,PlateGround,27,13,A(Foil,.65f));
            Center("Ring",x,PlateGround,31,16,Foil);
        }
        if(preview){
            for(int j=0;j<17;j++){
                float a=(j+Repeat(d.time*3.2f,1))/18;
                var guide=PitchPoint18(d,p,a,out float size);
                Center("Spot",guide.x,guide.y,size*.127f,size*.073f,p.Legal?Sail:Foil);
            }
        }else if(ready&&!d.held){
            for(int j=0;j<2;j++){
                float a=Repeat(d.time*1.3f-j*.3f,1);
                float y=ReleaseLine-133-a*39;
                var c=A(Sail,.94f*Sin(PI*a));
                Center("Rise",270,y,42,15,c);
            }
        }
        if(preview||!ready){
            float x=270+p.Target*HalfZone;
            float pulse=d.beat==Beat18.Impact?Sin(PI*Clamp01(d.age/.33f)):0;
            Center("Ring",x,PlateGround,53+19*pulse,24+10*pulse,A(Indigo,.8f));
            Center("Ring",x,PlateGround,48+19*pulse,20+10*pulse,p.Legal?SkyMint:Foil);
        }
        var pt=PitchPoint18(d,p,u,out float diameter);
        Center("Shadow",pt.x,pt.y,diameter*1.11f,diameter*.35f);
        Ball(pt.x,pt.y-.45f*diameter,diameter,u*(740+p.bend*170)-d.pull.y*3.33f);
    }

    static string Advice18(Trial18 d){
        var a=d.mark;
        if(d.arm){
            var p=d.pitch;
            if(!p.Legal)return p.Target<0?"왼쪽으로 빠졌어. 오른쪽으로 조금만.":"오른쪽으로 빠졌어. 왼쪽으로 조금만.";
            if(d.Curve&&!p.Curved)return "존은 통과했어. 끝에서 더 꺾어 봐.";
            if(a.control<72)return p.Target<d.Zone?"표식보다 왼쪽이야. 살짝 오른쪽으로.":"표식보다 오른쪽이야. 살짝 왼쪽으로.";
            if(a.power<40)return "방향은 좋아. 손을 좀 더 빠르게 밀어 봐.";
            return p.Curved?"끝에서 휘면서 존에 들어왔어!":"좋아, 방향도 속도도 잡았어!";
        }
        if(d.flight.result==Result.Strike&&d.flight.error>.30f)return "공이 원에 닿으면 위로 밀던 손을 떼 봐.";
        if(d.flight.result==Result.Foul&&!d.flight.TimingFoul)return "옆으로 빠졌어. 조금 더 위로 밀어 봐.";
        if(a.homer)return "제대로 맞았어. 이 타이밍을 기억해!";
        if(Abs(d.flight.error)>.075f)return d.flight.error<0?"조금 빨랐어. 공을 더 기다려 봐.":"조금 늦었어. 한 박자 일찍 놓아 봐.";
        if(a.control<65)return "공이 오는 쪽으로 밀면 더 멀리 가.";
        if(a.power<81)return "잘 맞았어. 더 길고 빠르게 밀어 봐.";
        return "힘도 타이밍도 좋아. 그대로 가자!";
    }
    void Review18(Trial18 d){
        float b=Bottom,y=b-256;
        var a=d.mark;
        Img("Fade",0,y-106,W,H+edge-y+106,Indigo);
        Fill(new Rect(25,y,490,145),A(Indigo,.97f),14);
        Lead(a.call,52,y+36,32,Sail,-1);
        string grade=d.exam?a.score+"점":"무료 연습";
        RWText(grade,488,y+37,d.exam?27:20,d.exam?Foil:SkyMint,1);
        string detail=d.arm?Shape(d.pitch)+"    "+a.speed+" km/h    ·    "+(a.strike?"존 안":"존 밖"):
            a.metres10>0?(a.metres10*.1f).ToString("0.0")+" m    ·    "+a.speed+" km/h":
            d.flight.error>.30f?"킥 입력 없음":d.flight.result==Result.Foul&&!d.flight.TimingFoul?"라인 밖":
            "타이밍    "+RoundToInt(Abs(d.flight.error)*1000)+" ms "+(d.flight.error<0?"빠름":"늦음");
        RWText(detail,52,y+75,19,SkyMint,-1);
        Box(52,y+94,437,1,A(Sail,.19f));
        RWText(Advice18(d),52,y+118,20,Sail,-1);
        if(!d.exam)CoastalAction(Retry18,"다시 연습");
        string next=d.exam?(d.index==4?"평가 결과 보기":"다음 공"):(d.arm?"연습 마치기":"투구 연습");
        SunButton(Advance18,next);
    }
    // Called only by the isolated QA driver. No timing, roll or result is
    // injected into the judge. Low frame rates can genuinely miss the window.
    void DemoDrill18(){
        var d=drill18;
        if(d==null||d.sent)return;
        var anchor=new Vector2(270,Bottom-112);
        if(d.beat==Beat18.Ready){
            if(d.age<.70f)return;
            if(!d.held){TouchDrill18(anchor,0);return;}
            if(!d.arm)return;
            float u=Clamp01((d.age-.80f)/.235f);
            float dx=d.Curve?78*u*u*u-82*u:d.Free?-31*u:d.Side*55*u;
            TouchDrill18(anchor+new Vector2(dx,-210*u),u>=1?2:1);
        }else if(d.beat==Beat18.Incoming){
            float offset=d.index==3?.086f:d.index==1?-.052f:.012f;
            float u=Clamp01(1+(d.age-d.Meet-offset)/.215f);
            if(!d.held){TouchDrill18(anchor,0);return;}
            TouchDrill18(anchor+Kick.Ray(d.Lane*30)*(u*(d.index==2?128:215)),u>=1?2:1);
        }else if(d.beat==Beat18.Review&&d.age>.86f){
            var p=Advance18.center;
            TouchDrill18(p,0);TouchDrill18(p,2);
        }
    }
}
}
