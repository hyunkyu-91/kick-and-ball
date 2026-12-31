using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    float ShiftProgress(int i){
        if(phase!=Phase.Ready)return 1;
        float delay=.014f+((i*5)%8)*.021f;
        return EaseOut(delay,delay+(i>=5?.395f:.32f),age);
    }
    void LineUp(bool coverArt){
        int focus=coverArt?0:shift;
        for(int j=0;j<7;j++){
            int i=j<3?j+5:j-2;
            float slide=ShiftProgress(i);
            Vector2 p=Vector2.Lerp(Kick.Defender(i,0),Kick.Defender(i,focus),slide);
            float angle=Kick.Aim(p-Kick.Home);
            bool far=i>=5,mid=i==2||i==4;
            float x=270+angle*(far?4.8f:5.83f);
            float foot=(far?327:mid?358:385)+Abs(angle)*.08f;
            float size=far?27:mid?38:49;
            bool moving=focus!=0&&slide<.989f&&Abs(angle-Kick.Aim(Kick.Defender(i,focus)-Kick.Home))>.16f;
            Center("Shadow",x,foot,size*.92f,size*.16f,A(Deep,.66f));
            float settle=Sin(StandsClock*(2.5f+i*.17f)+i*1.81f);
            if(HasHero){
                    int alt=(int)((clock*.65f+i*.31f)%2);
                    var foe=Rival(i);
                    if(moving)StageActor(80+i,foe,i,SeasideActor.Pose.Run,age*1.62f+i*.41f,focus<0?56:-56,x,foot,size,96);
                    else StageActor(50+i*2+alt,foe,i,SeasideActor.Pose.Defend,i*.7f+alt*1.1f,
                      (x-270)*.175f,x,foot,size*(1+.035f*settle),96,true);
                    continue;
                }
                Guard(i,moving?"run"+((int)(age*(10+i*.51f)+i)%4):"idle",x,foot,size+(moving?0:settle*.83f),moving?focus<0:x>270);
        }
    }
    float dropTime=>phase==Phase.Roll?(age-wind)/rollTime:-1;
    const float ReadLaneAt=.40f;
    bool readBall=>outside&&dropTime>=ReadLaneAt;
    bool readDrive=>!outside&&dropTime>=ReadLaneAt;
    bool needDrive=>clutch&&challenge>1;
    string Hole=>shift<0?"오른쪽 빈틈":shift>0?"왼쪽 빈틈":"균형 수비";
    // The very first regulation pitch is a known centre roller. On
    // later pitches the long direction stays hidden until it can be read.
    bool OpeningRoutes=>phase==Phase.Ready&&!derby&&!course&&!practice&&!revisiting&&!clutch&&!pitchMode&&
        gameNo==0&&m!=null&&m.PA==0&&pitchNo==0&&shift!=0&&!Charged&&!focused;
    float GapHeading=>-shift*34;
    void OpeningKey(float y){
        void PathKey(float x,float angle,float length,string title,Color paint){
            var n=Kick.Ray(angle);var p=new Vector2(x,y-12);var start=p-n*length;
            Center("Spot",start.x,start.y,7,7,paint);
            Bar(start,p,3,paint);
            for(int i=-1;i<=1;i+=2)Bar(p,p-n*8+new Vector2(n.y,-n.x)*5*i,3,paint);
            Text(title,x+19,y-1,19,paint,-1);
        }
        PathKey(95,GapHeading,15,shift<0?"오른쪽으로 짧게":"왼쪽으로 짧게",Teal);
        Box(270,y-11,1,22,Line);
        PathKey(305,0,23,"정면으로 길고 빠르게",Gold);
    }
    string SwipePrompt(){
        if(derby)return trial==0?"길게 밀고   ·   공이 원에 닿을 때 놓기":DriveTip();
        if(course)return gate==3?"누른 채 기다렸다가 길고 빠르게":"누른 채 기다렸다가 점선만큼 짧게";
        if(revisiting)return ReviewAdvice();
        if(clutch)return challenge==1?"오른쪽으로 짧게 밀어 보세요":challenge==2?"왼쪽으로 길게 차세요":"정면으로 길고 빠르게 차세요";
        if(practice&&drill==0)return "짧게 밀면 낮은 킥   ·   길고 빠르면 장타";
        if(!practice&&m.PA==0&&gameNo==0)return "낮은 킥은 빈틈으로   ·   장타는 공이 오는 쪽으로";
        return "낮게는 내야 빈틈   ·   장타는 공이 오는 쪽";
    }
    string GamePrompt(){
        if(derby)return (trial+1)+"구   "+driveNames[trial]+"    ·    "+DriveSide(trial);
        if(course)return gate+" / 3    "+instruction;
        if(revisiting)return PreviousPlay;
        if(clutch)return Reports[challenge];
        if(practice||m.PA==0&&gameNo==0)return MouseHints?"공이 원에 닿을 때 버튼 놓기":"공이 원에 닿을 때 손 떼기";
        int diff=m.Home-m.Away;
        int Score(int n){
            int c=n==4?1:0;
            for(int i=0;i<3;i++)if((m.Bases&1<<i)!=0&&i+1+n>=4)c++;
            return c;
        }
        string Label(int i)=>i==1?"안타":i==2?"2루타":i==3?"3루타":"홈런";
        if(diff>=0&&diff<=4){
            int draw=0;
            for(int i=1;i<=4;i++){
                int value=Score(i);
                if(diff>0&&value==diff&&draw==0)draw=i;
                if(value<=diff)continue;
                if(draw!=0)return Label(draw)+"로 동점   ·   "+Label(i)+(i==4?"으로":"로")+" 역전";
                if(i==4&&diff==0&&m.Bases==0)break;
                return Label(i)+(i==4?"이면 ":"면 ")+(diff>0?"역전":"앞서갑니다");
            }
            if(draw!=0)return Label(draw)+(draw==4?"이면 동점":"면 동점");
        }
        if(scoring)return (m.Bases&4)>0?"안타로 3루 주자를 홈에":"2루타로 2루 주자를 홈에";
        if(m.Inning==9&&diff>0)return "마지막 기회   ·   출루가 필요해요";
        if(lastDirection!=0)return "수비가 직전 킥을 따라 움직였어요";
        return m.Outs==2?"투 아웃   ·   출루를 노리세요":(m.PA==0?"첫":m.PA==1?"두 번째":m.PA==2?"세 번째":m.PA==3?"네 번째":m.PA==4?"다섯 번째":(m.PA+1)+"번째")+" 타석   ·   "+Hole;
    }
    void Scout(){
        // Plot projected positions from the same world vectors used in Solve().
        var o=new Vector2(437,174+(topPad>0?topPad:topPad*.72f));
        bool hasStroke=aiming&&flick.Valid&&!readBall;
        bool separate=hasStroke&&flick.Anchor.y>=706&&!course;
        var back=new Rect(o.x-87,o.y-83,174,separate?94:hasStroke?138:125);
        Fill(back,A(Indigo,.96f),10);
        ScoutTurf(o);
        void DefenderDot(int j){
            Vector2 p=Vector2.Lerp(Kick.Defender(j,0),Kick.Defender(j,shift),ShiftProgress(j))-Kick.Home;
            Vector2 s=o+p.normalized*(j==0?15:j>=5?67:j==1||j==3?38:43);
            Center("Spot",s.x,s.y,12,12,Carbon);
            Center("Spot",s.x,s.y,9.7f,9.7f,Milk);
            Center("Spot",s.x,s.y,7.4f,7.4f,j==0?Gold:Red);
        }
        // Keep a compact scouting view before the pitch. Once rolling, clear
        // the dots so that only the intended direction and the gap remain.
        if(phase==Phase.Ready)for(int j=0;j<8;j++)DefenderDot(j);
        Center("Base",o.x,o.y,10,10,Wh);
        Vector2 v=flick.Vector;
        bool drag=hasStroke;
        void Pointer(float heading,float size,Color color){
            var n=Kick.Ray(Clamp(heading,-49,49));
            var p=o+n*size;
            Bar(o,p,5,Carbon);Bar(o,p,3,color);
            for(int i=-1;i<=1;i+=2)Bar(p,p-n*9+new Vector2(n.y,-n.x)*5*i,3,color);
        }
        float angle=drag?Kick.Aim(v):0;
        bool foul=Abs(angle)>45,low=drag&&v.magnitude<Kick.CutLimit;
        bool longHint=!readBall&&!AimLow&&(derby||revisiting&&example.set&&!example.low||readDrive)&&(!course||gate==3)&&(!clutch||challenge!=1);
        float line=derby?driveLine[driveIndex]:revisiting?chance.lane:lane;
        Color c=drag?foul?Red:Color.Lerp(Teal,Gold,Kick.Loft(v.magnitude)):readBall?Pale:longHint||needDrive?Gold:Teal;
        if(revisiting&&example.set&&!drag&&phase==Phase.Ready){
            float len=example.low?43:74;
            var ray=Kick.Ray(Kick.Aim(example.delta));
            for(int j=1;j<9;j++){
                var spot=o+ray*(len*j/9f);
                Center("Spot",spot.x,spot.y,3,3,A(Wh,.72f));
            }
            var tip=o+ray*len;
            Center("Ring",tip.x,tip.y,12,12,Wh);
        }
        if(OpeningRoutes&&!drag){
            Pointer(GapHeading,46,Teal);
            Pointer(0,72,Gold);
            DefenderDot(0);
            Center("Base",o.x,o.y,10,10,Wh);
            Box(o.x-70,o.y+10,140,1,Line);
            Text("낮은 킥",o.x-36,o.y+26,17,Teal);
            Box(o.x+3,o.y+19,1,14,Line);
            Text("장타",o.x+38,o.y+26,17,Gold);
            return;
        }
        if(drag)Pointer(angle,Lerp(24,82,Clamp01(v.magnitude/200)),c);
        else if(!readBall){
            if(shift!=0&&AimLow&&(!revisiting||example.low||!example.set))Pointer(SampleAngle,52,Teal);
            if(longHint)Pointer(line*30,83,Gold);
        }
        // With a low starting point the meter is already next to the hand.
        // In that case keep only the projected line on the field map.
        if(separate)return;
        string guide=drag?(foul?"파울 방향":StrokeName())
            :readBall?"볼":longHint?(line<-.2f?"장타   왼쪽":line>.2f?"장타   오른쪽":"장타   정면")
            :needDrive?(challenge==3?"홈런 필요":"장타 필요"):!AimLow?Hole:shift==0?"균형 수비":shift<0?"낮게   오른쪽":"낮게   왼쪽";
        Box(o.x-70,o.y+10,140,1,Line);
        Text(guide,o.x,o.y+26,17,c);
        if(drag){
            Box(o.x-70,o.y+44,140,5,Line);Box(o.x-70,o.y+44,Min(140,v.magnitude*.69f),5,c);
            Box(o.x-70+Kick.CutLimit*.69f,o.y+40,2,13,Wh);
        }
    }
    // The arrival ring, contact stamp, sound, haptics and recap share a window.
    bool TargetLow=>aiming&&flick.Valid?flick.Vector.magnitude<Kick.CutLimit:AimLow;
    float PerfectWindow(bool low)=>.044f+timingHelp(low);
    void Cue(){
        bool sliding=aiming&&flick.Valid;
        float y=Bottom-195;
        if(readBall){
            Tape(270,y,sliding?344:293,46,Ink);
            Text(sliding?"볼   ·   손을 시작점으로 되돌리세요":focused?"볼   ·   지켜보면 집중 유지":"볼   ·   지켜보세요",270,y-1,21,Gold);
            return;
        }
        if(SecondGo())return;
        if(course){
            ThumbCourse(sliding);
            return;
        }
        if(sliding||focused&&age<.67f)return;
        if(derby){
            Vector2 spot=aiming?flick.Anchor:new Vector2(270,Bottom-115);
            if(!aiming)Center("Ring",spot.x,spot.y,65,65,A(Wh,.8f));
            var ray=Kick.Ray(lane*30)*DriveReach;
            bool fits=spot.x+ray.x>=18&&spot.x+ray.x<=522;
            if(fits)GhostStroke(spot,ray,Gold,1-.88f*S(.64f,.84f,dropTime),true);
            string words=!fits?"손을 떼고 중앙에서 다시 준비":age<wind?(aiming?"누른 채 기다리세요":MouseHints?"왼쪽 버튼을 눌러 준비":"손가락을 대고 준비"):"금색으로 길게   ·   원에 닿을 때 놓기";
            Text(words,270,Bottom-37,19,Wh,0,true);
            return;
        }
        if(clutch&&challenge==1&&pitchNo==1){
            Vector2 from=aiming?flick.Anchor:new Vector2(270,Bottom-129);
            if(!aiming)Center("Ring",from.x,from.y,65,65,A(Wh,.75f));
            if(from.x<452)GhostStroke(from,Kick.Ray(34)*LaneReach,Teal,1,true);
            Text(age<wind?"짧게 밀 준비":"오른쪽으로 짧게   ·   원에 닿을 때 놓기",270,Bottom-54,20,Wh,0,true);
            return;
        }
        FollowPitch();
    }
    string outTip;
    // Evaluate the smallest useful adjustment once, before focus is spent
    // and the next shift is chosen. These samples never enter Match or the journal.
    string TryBetterLine(Vector2 d,float seconds,float error){
        bool low=d.magnitude<Kick.CutLimit;
        float power=extraPower+contactPower,window=timingHelp(low);
        int force=ownTraining?book.force+book.ExtraForce(scoring):0,touch=ownTraining?book.touch+book.ExtraTouch(low):0;
        Kick Sample(Vector2 aim,float when)=>Kick.Solve(when,aim,seconds,lane,kickedAt,shift,power,window,force,touch,hook);
        string time=error>0?"조금 일찍 놓기":"조금 늦게 놓기";
        bool adjust=Abs(error)>.026f;
        if(adjust&&Kick.Value(Sample(d,0).result)>0)return "방향은 좋아요   ·   "+time;
        float angle=low?(shift!=0?-shift*34:(d.x<0?-34:34)):Clamp(lane,-1,1)*30;
        if(Abs(angle-kick.angle)<3)return null;
        var aim=Kick.Ray(angle)*d.magnitude;
        string dir=angle<-6?"왼쪽":angle>6?"오른쪽":"정면";
        string line=dir+(low?" 틈으로":" 코스로");
        if(Kick.Value(Sample(aim,error).result)>0)return line+"   ·   타이밍 유지";
        if(adjust&&Kick.Value(Sample(aim,0).result)>0)return line+"   ·   "+time;
        return null;
    }
    string Feedback(){
        if(kick.error>=8)return result==Result.Ball||result==Result.Walk?"바깥 공을 잘 골랐어요":"스트라이크 존을 통과했어요";
        if(Abs(kick.angle)>45)return "조금 더 가운데로";
        if(outside)return Kick.Value(kick.result)>0?"바깥 공을 받아쳐 출루했어요":"바깥 공은 흘려보내세요";
        if(result==Result.GroundOut||result==Result.FlyOut){
            if(!string.IsNullOrEmpty(outTip))return outTip;
            if(kick.quality<.7f)return kick.error<0?"조금 더 늦게 놓으세요":"조금 더 일찍 놓으세요";
            if(!kick.low&&Abs(kick.angle-lane*30)>12)return lane<-.20f?"장타는 왼쪽 코스를 따라":lane>.20f?"장타는 오른쪽 코스를 따라":"정면으로 길게 밀어보세요";
            if(kick.low&&shift!=0&&kick.angle*(-shift)<23)return shift<0?"오른쪽으로 짧게":"왼쪽으로 짧게";
            return kick.low?"수비 정면   ·   더 길게 밀어보세요":"외야수 정면   ·   짧은 킥도 노려보세요";
        }
        if(kick.Homer&&clearedBy!="")return clearedBy;
        if(kick.threaded)return "휘어차기로 수비 돌파!";
        if(kick.controlled)return "힘 조절   ·   빈 곳에 떨어뜨렸어요";
        if(Abs(kick.error)<PerfectWindow(kick.placed))return kick.placed?"정교한 낮은 킥":kick.Homer?"정타   ·   담장 돌파":"정확한 타이밍";
        return kick.error<0?"조금 빠름":"조금 늦음";
    }
    void TimingMeter(float y){
        if(kick.error>=8)return;
        bool soft=kick.placed;
        float span=226,mid=270;
        float green=span*((soft?.091f:.077f)+timingHelp(soft))/.52f;
        Box(mid-span/2,y-3,span,6,Line);
        Box(mid-green,y-4,2*green,8,Teal);
        float perfect=span*PerfectWindow(soft)/.52f;
        Box(mid-perfect,y-4,perfect*2,8,Gold);
        Center("Base",mid+span*Clamp(kick.error/.52f,-.5f,.5f),y,18,19,Wh);
        Text("빠름",128,y-1,16,Pale);Text("늦음",412,y-1,16,Pale);
    }
}
}
