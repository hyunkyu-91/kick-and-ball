using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    string DisplayedOrder=>(clutch?4:selectedSlot)+"번 키커";
    void Park(){
        var keep=GUI.matrix;
        bool contact=phase==Phase.Impact&&kick.distance>0;
        if(contact){
            float hit=ImpactAge,t=Clamp01(hit/.35f);
            float scaleHit=1+(kick.Homer?.137f:.065f)*Sin(PI*t);
            Pivot(new Vector2(270+lane*106,596),0,scaleHit,scaleHit);
            GUI.matrix=GUI.matrix*Matrix4x4.Translate(new Vector3(6*Sin(hit*129)*(1-t),3*Sin(hit*88)*(1-t),0));
        }
        GUI.color=Color.white;
        // Keep the lights, horizon, runners and plate locked to their game
        // coordinates. Spread extra portrait height over clouds and infield
        // dirt. The centre overlaps one unit to hide fractional-pixel seams.
        string stadium=derby||phase==Phase.DriveHub?"NightPark":"Empty";
        bool close=phase==Phase.Ready||phase==Phase.Roll||phase==Phase.Impact||phase==Phase.Recap&&!kick.Homer;
        if(close)DuelBackdrop(false);
        else if(phase==Phase.Recap&&kick.Homer)HomeBackground21();
        else if(edge>.01f){
            const float clouds=111, dirt=687;
            var park=Tex(stadium);
            GUI.DrawTextureWithTexCoords(new Rect(0,-edge,W,clouds+edge),park,
                new Rect(0,1-clouds/H,1,clouds/H));
            GUI.DrawTextureWithTexCoords(new Rect(0,dirt,W,H-dirt+edge),park,
                new Rect(0,0,1,1-dirt/H));
            GUI.DrawTextureWithTexCoords(new Rect(0,clouds-1,W,dirt-clouds+2),park,
                new Rect(0,1-(dirt+1)/H,1,(dirt-clouds+2)/H));
        }else Img(stadium,0,0,540,960);
        if(phase==Phase.Title){LineUp(true);return;}
        if(phase>=Phase.Final||phase==Phase.Recap&&kick.Homer)return;
        RailBoards();
        PreKickRunners21();
        bool pitch=phase==Phase.Roll;
        float t0=pitch?age-wind:0;
        if(pitch&&t0<0)t0*=.84f/wind;
        float prep=pitch?Clamp01(1+t0/.84f):phase==Phase.Ready?0:1;
        PitcherClose(prep,pitch?t0:phase==Phase.Ready?0:1,phase==Phase.Ready||pitch&&t0<0);
        if(phase==Phase.Ready||phase==Phase.Roll)Target(t0);
        if(phase==Phase.Impact)Impact();
        GUI.matrix=keep;
    }
    Vector2 Route(float u)=>ServePoint(u,lane,curve);
    void Target(float t0){
        bool active=phase==Phase.Roll;
        float u=active?t0/rollTime:-1;
        float off=active?Abs(age-point):5;
        Color col=readBall?Pale:off<PerfectWindow(TargetLow)?Gold:off<.125f?Teal:Wh;
        // Two end marks show the legal plate width, while the shrinking ring follows the lane.
        for(int i=-1;i<=1;i+=2){
            float x=270+113*i;
            Bar(new Vector2(x,669),new Vector2(x+16*i,669),4,Wh);
            Bar(new Vector2(x,669),new Vector2(x-7*i,649),4,Wh);
        }
        float lockX=270+(active?lane*106*SmoothStep(0,1,InverseLerp(.1f,.68f,u)):0);
        if(active&&u>-.3f){
            float rad=78+Clamp(off*205,0,119);
            if(readBall){
                Center("Ring",lockX,628,93,93,A(Pale,.33f));
                for(int sgn=-1;sgn<=1;sgn+=2)Box(270+sgn*113-2,570,4,94,A(Wh,.73f));
            }else{
                Center("Ring",lockX,628,rad,rad,A(col,.94f));
                Center("Spot",lockX,628,76,76,A(col,.11f));
                if(off<PerfectWindow(TargetLow))Center("Ring",lockX,628,95,95,A(Gold,.75f));
            }
        }
        // The thumb, plate and field map share the same advice. A placement
        // toward a gap may be on the opposite side to the rolling ball.
        CourseGuide();
        if(active&&!derby&&!course&&readDrive&&(!clutch||challenge!=1)&&(!aiming||!flick.Valid)&&u<.94f){
            float opacity=SmoothStep(0,1,InverseLerp(ReadLaneAt,.54f,u))*(1-S(.80f,.94f,u));
            Vector2 d=Kick.Ray(SampleAngle);
            for(int j=0;j<2;j++){
                var p=new Vector2(lockX,628)-d*(58+17*j-Repeat(clock*77,12));
                for(int a=-1;a<=1;a+=2){
                    var end=p-d*10+new Vector2(-d.y,d.x)*(a*16);
                    Bar(p,end,8,A(Ink,opacity*.57f));Bar(p,end,4,A(AimLow?Teal:Gold,opacity*(j==0?1:.6f)));
                }
            }
        }
        if(active&&t0>=0){
            Vector2 v=Route(u);
            float d=RollDiameter(u);
            Center("Shadow",v.x,v.y+d*.43f,d*1.22f,d*.42f);
            for(int i=0;i<6;i++){
                float back=u-.015f*(i+1);if(back<0)continue;
                Vector2 p=Route(back);float f=1-i/6f;
                Center("Shadow",p.x+Sin(i*12.2f+u*24)*d*.27f,p.y+.39f*d,d*.66f,d*.25f,A(Wh,.13f*f));
            }
            Ball(v.x,v.y,d,390*u*pitchTurn);
        }
    }
    bool OverBall(Vector2 p,float margin){
        if(phase!=Phase.Roll||dropTime<0)return false;
        float radius=.5f*RollDiameter(dropTime)+margin;
        return (p-Route(dropTime)).sqrMagnitude<radius*radius;
    }
    void TouchLine(){
        // Read the lane in front of the incoming ball. No fixed joystick or
        // charge bar over the thumb. Use the same filtered vector as release.
        if(!aiming)return;
        var vec=flick.Vector;
        float dir=Kick.Aim(vec);
        float loft=Kick.Loft(vec.magnitude);
        Color tint=Abs(dir)>45?Red:Color.Lerp(Teal,Gold,loft);
        if(!flick.Valid){
            if(course||derby||readBall||clutch&&challenge==1&&pitchNo==1)Center("Ring",at.x,at.y-24,55,55,A(Wh,.75f));
            return;
        }
        StrokeMark(tint,dir);
        Vector2 orig=new Vector2(270+lane*106*S(.1f,.68f,dropTime),628);
        float reach=Clamp(vec.magnitude,59,226);
        // Let a hooked flick visibly bend its path toward the release tangent.
        for(int i=0;i<11;i++){
            float u=(i+1)*.09f;
            var v=orig+Kick.PathPoint(vec.normalized*reach,u,flick.Turn*(1-.37f*loft));
            v.y-=loft*Sin(PI*u)*20;
            if(u*reach<46||OverBall(v,9))continue;
            float d=6+3*u;
            Center("Spot",v.x,v.y,d+3,d+3,A(Ink,.50f));
            Center("Spot",v.x,v.y,d,d,A(tint,.93f));
        }
        var end=orig+vec.normalized*reach;
        if(!OverBall(end,17))Center("Ring",end.x,end.y,22+7*loft,18+11*loft,tint);
        for(int i=1;i<Min(11,flick.Count);i++){
            var p=flick.Trail(i);var q=flick.Trail(i-1);
            float a=1-i/11f;
            if(Max(p.y,q.y)<695||OverBall(p,9)||OverBall(q,9))continue;
            Bar(p,q,3+10*a,A(tint,.52f*a));
        }
    }
    void BatView(){
        bool ready=phase==Phase.Ready;
        Img("Fade",0,660,540,300+edge,Ink);
        Img("Fade",0,739,540,221+edge,A(Ink,.83f));
        if(ready||practice||derby||course||clutch&&challenge==1)Scout();
        if(ready){
            float y=readyY;
            // Fade is clamped at the dark end. Carry that end through
            // the controls, including any extra height on a tall display.
            float shadeTop=Min(652,y-111),height=H+edge-shadeTop;
            float span=height/(y+53-shadeTop);
            GUI.color=A(Ink,OpeningRoutes?.96f:.71f);
            GUI.DrawTextureWithTexCoords(new Rect(0,shadeTop,W,height),Tex("Fade"),new Rect(0,1-span,1,span));
            float bob=Sin(clock*5)*5;
            if(!course&&!clutch&&!derby&&!revisiting){
                Center("Rise",270,569+bob,62,21,Teal);Center("Rise",270,586+bob,62,21,A(Teal,.55f));
            }
            Center("Ring",270,628,64,64,Wh);Center("Spot",270,628,52,52,A(Wh,.26f));
            if(OpeningRoutes)OpeningKey(y+9);
            else{
                Text(GamePrompt(),270,y-14,25,clutch?Gold:Wh,0,true);
                Text(ChargeHint,270,y+22,18,Wh,0,true);
            }
            StartButtons(y+93);
        }else{Cue();TouchLine();Concentrate();}
        if(!ready)return;
        if(derby){DriveFoot();return;}
        float bar=Bottom-44;
        AtPlateID(bar);
        Energy(bar);
        if(!practice&&!clutch&&m.PA>0){
            RWText(m.AB+"타수 "+m.Hits+"안타",436,bar-13,16,Milk,1);
            RWText("Lv."+Level,506,bar-13,20,Gold,1);
            LastTurns21();
        }else{
            Text("Lv."+Level,506,bar-12,24,Gold,1);
            string note=practice?"최장 "+Metres(best)+" m":m.AB+"타수  "+m.Hits+"안타  "+m.HR+"홈런";
            Text(note,506,bar+14,17,Wh,1);
        }
    }
    float FoulSide=>kick.angle<0?-1:1;
    static string FoulAdvice(Kick k)=>!k.TimingFoul?"조금 더 가운데로":k.error<0?"조금 더 늦게 놓으세요":"조금 더 일찍 놓으세요";
    void Impact(){
        // The plate is the timing target. The shoe must meet the ball
        // where it actually was at release, especially on a late flick.
        bool ok=kick.distance>0;
        float u=Clamp(1+kick.error/Max(.01f,rollTime),.71f,1.26f);
        var meet=Route(u);
        float x=meet.x,y=meet.y;
        float atContact=RollDiameter(u);
        float t=Clamp01(ImpactAge/.35f);
        float p=SmoothStep(0,1,InverseLerp(0,.19f,t));
        float s=SmoothStep(0,1,InverseLerp(.27f,1,t));
        float bx=Lerp(x,270+106*lane+Sin(kick.angle*Deg2Rad)*118,s);
        float by=Lerp(y,kick.low?490:448,s);
        if(kick.Homer)DrawContact(x,y,ImpactAge);
        if(ok){
            Bar(meet,new Vector2(bx,by),15,A(Gold,.66f));
            Bar(meet,new Vector2(bx,by),5,Wh);
        }else if(kick.result==Result.Foul){
            // A mis-timed central contact glances behind the plate.
            if(kick.TimingFoul)Ball(x+Sin(kick.angle*Deg2Rad)*226*t,y+287*t-70*Sin(PI*t),atContact*(1+.25f*t),630*t);
            else Ball(x+FoulSide*420*t,y-111*t,atContact,640*t);
        }
        else Ball(x,y+340*t,atContact+25*t,390+210*t);
        var state=GUI.matrix;
        // Mirror around the actual contact point, even on an off-centre roll.
        // The lane, flick angle, HUD, and ball remain in field coordinates.
        float foot=RookieLook&&Left18?-1f:1f;
        Vector2 tip=new Vector2(x+foot*(132*(1-p)-98*s),y+atContact*.22f+350*(1-p)-20*s);
        Pivot(tip,foot*(-23+13*s),foot);
        // Extra height belongs to the sock. Keep the same shoe and leading toe
        // on a tall phone, where stretching the full boot would move the impact.
        if(RookieLook&&ReadyInk18()){
            DrawBoot18(tip);
        }else if(edge>.5f){
            GUI.color=Color.white;
            GUI.DrawTextureWithTexCoords(new Rect(tip.x-100,tip.y+284,210,194+edge*1.24f),Tex("Boot"),new Rect(0,0,1,194f/480f));
            GUI.DrawTextureWithTexCoords(new Rect(tip.x-100,tip.y-2,210,288),Tex("Boot"),new Rect(0,.4f,1,.6f));
        }else Img("Boot",tip.x-100,tip.y-2,210,480);
        GUI.matrix=state;
        if(ok){
            float f=S(Contact-.032f,Contact,ImpactAge)*(1-S(Contact,.31f,ImpactAge));
            if(kick.Homer)f=Beat<0?0:1-S(Contact,Contact+.17f,ImpactAge);
            float flashSize=kick.Homer?395+60*t:319+80*t;
            Center("Flash",x,y+9,flashSize,flashSize,A(Color.white,f));
            Ball(bx,by,Lerp(atContact,kick.low?62:69,s),390*u*pitchTurn+540*t);
            if(kick.Homer)return;
            if(ImpactAge<Contact)return;
            if(!outside&&Abs(kick.error)<PerfectWindow(kick.placed))Mark("Perfect",414,182,194);
            else if(!outside&&kick.quality>.53f)Mark("Good",414,182,164);
        }
    }
    string Head(Result r){
        switch(r){
            case Result.FlyOut:case Result.GroundOut:return "Out";
            case Result.Foul:return "Foul";case Result.Ball:return "Pass";case Result.Walk:return "Walk";
            case Result.Single:return "Hit";case Result.Strikeout:return "K";case Result.HomeRun:return "Homer";
            default:return r.ToString();
        }
    }
    void Recap(){
        bool hr=result==Result.HomeRun, hit=kick.distance>0;
        float b=Bottom;
        if(HomeScene21)HomeCrossing21();
        else if(hr){
            Box(0,-edge,540,960+edge*2,A(Ink,.17f));
            VolleyReplay();
            for(int n=0;n<80;n++){
                float y=Repeat(n*277.37f+n*n*11.89f+age*(175+n%9*24),1060+edge*2)-70-edge;
                float x=Repeat(n*49+34*Sin(age*3+n),560)-10;
                if(Abs(x-270)<104&&y>306&&y<509)continue;
                Bar(new Vector2(x,y),new Vector2(x+6*Sin(n+clock*7),y+10),3+3*Abs(Sin(n+clock*7)),n%3==1?Teal:n%3==2?Gold:Wh);
            }
        }
        Img("Fade",0,557,540,403+edge,Ink);Img("Fade",0,679,540,281+edge,Ink);
        float anim=SmoothStep(0,1,Clamp01(age/.14f));
        if(derby){DriveRecap();return;}
        LastLane21();
        bool fieldOut=kick.Ground||kick.result==Result.FlyOut;
        float markY=hr?274:fieldOut?topPad+143:Clean?(justMet&&m.LastRuns>0?259:justMet||m.LastRuns>0?222:201):hit?329:529;
        if(HomeScene21)HomeHeading21();
        else Mark(Head(result),270,markY-(fieldOut?6:32)*(1-anim),hr?483:fieldOut?236:391);
        string metric=hit?Metres(kick.distance)+" m     "+Speed(kick)+" km/h":kick.error>=8?WatchLabel():result==Result.Foul?FoulAdvice(kick):kick.error<0?"조금 빨랐어요":"조금 늦었어요";
        bool reviewOut=!practice&&hit&&(result==Result.GroundOut||result==Result.FlyOut);
        if(reviewOut){
            SoftBox(46,b-302,448,128,20,A(Ink,.96f));
            Box(80,b-226,380,1,Line);
        }
        bool showPitch=!practice&&!hit&&rollTime>0&&!string.IsNullOrEmpty(pitchName);
        if(!reviewOut)Tape(270,b-202,showPitch?444:357,53,Ink);
        if(showPitch){
            // One line after the roll. Do not mix delivery speed with exit
            // velocity or invent a CPU pitch count for simulated at-bats.
            int speed=RoundToInt(Delivery.LaneKmh/rollTime);
            Text(pitchName+"  "+speed+" km/h",141,b-203,20,Teal);
            Box(233,b-216,1.5f,27,Line);
            Text(metric,361,b-203,21,Wh);
        }else Text(metric,270,b-203,24,hit?Gold:Wh);
        if(!practice){
            if(hit){
                string feedbackLine=Feedback();
                Text(feedbackLine,270,b-276,feedbackLine.Length>27?15:feedbackLine.Length>22?17:20,Wh,0,true);
            }
            else if(ExplainMiss)Text(AttemptAdvice,270,b-264,20,Wh,0,true);
            TimingMeter(b-247);
        }
        string note="";
        if(hit){
            note=(kick.angle<-15?"왼쪽":kick.angle>15?"오른쪽":"중앙")+(kick.placed||kick.low?"   낮은 킥":Abs(hook)>4?"   휘어차기":"   긴 킥");
            if(!practice&&m.LastRuns>0&&!hr)note=Crossers21();
        }else if(!practice&&result==Result.Walk&&m.LastRuns>0)note="밀어내기   ·   "+Crossers21();
        else if(!practice&&m.Mine)note=m.Balls+"볼    "+m.Strikes+"스트라이크";
        if(course)note=lessonName;
        if(note.Length>0)Text(note,270,b-138,24,course&&gateCleared?Gold:Wh,0,true);
        if(practice){
            if(revisiting){
                string old=chance.inning+"회 "+Name(chance.outcome)+(chance.distance>0?" "+Metres(chance.distance)+"m":"");
                string now=Name(result)+(hit?" "+Metres(kick.distance)+"m":"");
                Tape(270,b-283,489,43,Blue);
                Text(old,243,b-284,18,Wh,1);
                Arrow(267,b-283,6,Gold);
                Text("이번 "+now,292,b-284,18,Teal,-1);
            }else if(course){
                Tape(270,b-289,482,44,Ink);
                Text(CourseTip(),270,b-289,19,gateCleared?Teal:Wh);
            }else if(ExplainMiss)Text(AttemptAdvice,270,b-264,20,Wh,0,true);
            else if(hit){
                var cmp=Kick.Solve(kick.error,atKick,swipeLength,lane,kickedAt==1?10:1,shift,bend:hook);
                Tape(270,b-283,388,43,Blue);
                Text("같은 킥   Lv."+(kickedAt==1?10:1)+"     "+Metres(cmp.distance)+" m",270,b-284,20,Teal);
            }
            TimingMeter(b-243);
            if(revisiting)ReviewButtons(b-64);else Button(270,b-64,309,57,course&&gateCleared?(gate==3?"기록 재도전":"다음 코스"):"다시 연습",course&&gateCleared);
        }
        else {
            string proceed=MouseHints?"클릭해서 ":"터치해서 ";
            Text(m.Done?proceed+(clutch?"도전 결과 보기":"경기 결과 보기"):
                m.Mine?(Charged?"집중 완성    ·    다음 공에서 선택":"다음 공"):proceed+"계속",270,b-68,18,Pale);
        }
    }
}
}
