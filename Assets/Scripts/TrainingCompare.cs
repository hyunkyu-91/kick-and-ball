using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
public sealed partial class Game {
    // A rehearsal overlays the training desk. Nothing here starts a Match,
    // advances its RNG, spends a token, or writes stats. Use a separate
    // physical stroke so a release cannot escape into a purchase or a game.
    bool sampleSelected;
    int sampleForce,sampleTouch;
    bool trialOpen,trialLive,trialGrab,trialManual,trialPast,trialBad;
    readonly Flick previewStroke=new Flick();
    readonly Kick[] testKicks=new Kick[3];
    readonly Delivery[] testThrows=new Delivery[3];
    float trialAt,trialLanded,trialBend,trialAxis,trialPace;
    float trialDistance;
    DriveSample trialShot;
    bool trialArm=>selectedDuty!=Match.Role.Kicker;
    Rect TryoutButton=>Face(447,Bottom-642,145,62);
    Rect TrialPlay=>Face(168,Bottom-79,284,76);
    Rect TrialClose=>Face(420,Bottom-79,177,70);
    Rect TrialSlot(int n)=>Face(270,Bottom-366+85*n,488,77);
    Rect TrialOrigin=>Face(424,topPad+134,171,48);
    const float TryWind=.48f, TryRoll=1.12f;
    float trialAge=>clock-trialAt;
    float trialU=>(trialAge-TryWind)/TryRoll;
    bool trialCanReplay=>!trialArm&&reportKick;
    string SelectedComparison(bool after){
        if(!sampleSelected)return "";
        int n=rwTechnical?2:1;
        string prefix=trialManual?trialArm?"내 투구":"내 킥":trialPast?OriginalLane+" 킥":"예시";
        if(!after&&CurrentDrill>=6)return "최고 단계에 도달했어요";
        if(trialArm){
            var old=testThrows[0];var next=testThrows[n];
            string spin(Delivery a)=>(Abs(a.bend)*100).ToString("F1");
            if(rwTechnical)return prefix+"   "+(old.Curved?"휘는 정도  ":"")+spin(old)+" → "+spin(next)+"%";
            return prefix+"   "+old.speed.ToString("F1")+" → "+next.speed.ToString("F1")+" km/h";
        }
        var a=testKicks[0];var b=testKicks[n];
        return prefix+"   "+Metres(a.distance)+" → "+Metres(b.distance)+" m   "+Name(b.result);
    }
    void TrialGate(){
        var gate=TryoutButton;
        var body=Move(gate,0,Lift(gate));
        Fill(Move(body,0,3),A(Indigo,.22f),13);
        Fill(body,IsOver(gate)?Lagoon:Indigo,13);
        Stamp(Mark13.Play,body.x+21,body.center.y,25,Swirl);
        RWText(trialArm?"시험 투구":"시험 킥",body.center.x+10,body.center.y-11,19,Sail);
        RWText("무료 비교",body.center.x+10,body.center.y+13,15,Swirl);
    }
    void TrialPreset(bool replay){
        trialManual=trialLive=trialGrab=trialBad=false;
        trialPast=replay&&trialCanReplay;
        trialShot=trialPast?example:new DriveSample{set=true,timing=.048f,delta=Vector2.down*230,seconds=.195f,line=0};
        trialBend=18;trialAxis=-13;trialPace=1330;
        MeasureTryout();
    }
    void TryoutEnter(){
        sampleSelected=false;trialOpen=true;pressed=false;
        TrialPreset(trialCanReplay);
        FX(0);
    }
    void TryoutExit(){
        trialOpen=trialGrab=trialLive=pressed=aiming=false;
        rwDebounce=MenuNow+.3;FX(0);
    }
    void MeasureTryout(){
        trialLanded=clock;
        trialDistance=90;
        for(int j=0;j<3;j++){
            int strength=Min(6,book.force+(j==1?1:0));
            int accuracy=Min(6,book.touch+(j==2?1:0));
            if(trialArm){
                testThrows[j]=Delivery.Roll(trialAxis,trialBend,trialPace,book.Level,strength,accuracy,
                    book.PitchBonus(0,0),book.PitchCurve);
            }else{
                var e=trialShot;
                float carry=e.temporary+book.AddedMetres(e.scoring)+1.25f*(strength-book.force);
                float grace=book.AddedTime(e.low)+(e.low?e.quick:0)+.004f*(accuracy-book.touch);
                testKicks[j]=Kick.Solve(e.timing,e.delta,e.seconds,e.line,book.Level,e.shade,carry,grace,strength+book.ExtraForce(e.scoring),accuracy+book.ExtraTouch(e.low),e.bend);
                trialDistance=Max(trialDistance,testKicks[j].distance);
            }
        }
        if(qa)Debug.Log($"KB13 COMPARE {(trialManual?"gesture":trialPast?"replay":"sample")} arm={trialArm} delay={trialShot.timing:F3} m={testKicks[0].distance:F3}/{testKicks[1].distance:F3}/{testKicks[2].distance:F3} kph={testThrows[0].speed:F2}/{testThrows[1].speed:F2}/{testThrows[2].speed:F2} rev={book.revision}");
    }
    void BeginTrialShot(){
        trialLive=true;trialAt=clock;trialBad=false;FX(0);
    }
    void TrialInput(Vector2 p,int action){
        if(action==0){
            start=p;pressed=true;menuExcursion=0;
            if(!trialLive&&TrialPlay.Contains(p))BeginTrialShot();
            trialGrab=trialLive&&p.y>426&&p.y<Bottom+10&&p.x>=0&&p.x<=540;
            if(trialGrab){
                strokeEpoch=Time.unscaledTimeAsDouble;
                previewStroke.Begin(p,GestureNow);
            }
            return;
        }
        if(!pressed)return;
        if(!trialGrab)menuExcursion=Max(menuExcursion,(p-start).sqrMagnitude);
        if(trialGrab&&action!=3)previewStroke.Move(p,GestureNow,action==2);
        if(action<2)return;
        pressed=false;
        if(action==3){trialGrab=trialLive=false;return;}
        if(trialGrab){
            trialGrab=false;
            if(!previewStroke.Valid||previewStroke.Withdrawn){return;}
            if(trialArm){
                trialAxis=previewStroke.RollAxis;trialBend=previewStroke.RollTurn;trialPace=previewStroke.Pace;
            }else{
                var d=previewStroke.Vector;
                trialShot=new DriveSample{set=true,delta=d,seconds=previewStroke.Seconds,bend=previewStroke.Turn,
                    timing=trialAge-TryRoll-TryWind,line=0,low=d.magnitude<Kick.CutLimit};
            }
            trialManual=true;trialLive=trialPast=trialBad=false;
            MeasureTryout();
            FX(!trialArm&&testKicks[0].Homer?1:!trialArm&&testKicks[0].distance<=0?0:7);
            return;
        }
        if(menuExcursion>42*42)return;
        if(Tapped(TrainBack,p)){TryoutExit();return;}
        if(trialLive)return;
        if(Tapped(TrialClose,p)){TryoutExit();return;}
        if(Tapped(TrialOrigin,p)){TrialPreset(trialCanReplay&&!trialPast);return;}
        for(int j=1;j<=2;j++){
            if(!Tapped(TrialSlot(j),p))continue;
            sampleSelected=!trialBad;
            sampleForce=book.force;sampleTouch=book.touch;
            rwTechnical=j==2;rwWentUp=false;rwTrainAt=-9;
            TryoutExit();return;
        }
    }
    void TrialTick(){
        if(!trialLive||trialArm||trialU<=1.29f)return;
        trialBad=true;trialLive=trialGrab=pressed=false;
    }
    void TrialHeader(){
        Fill(new Rect(0,-edge,540,83+edge+topPad),Parchment,0);
        TabBack(TrainBack,"훈련");
        Lead("훈련 비교",270,topPad+42,26,Indigo);
        RWText("무료",481,topPad+43,18,Lagoon);
    }
    void TrialView(){
        if(trialLive){LiveComparison();TrialHeader();return;}
        float b=Bottom,y=topPad,baseY=b-531;
        StageFloor(baseY);
        Img("Wind/Halo",0,-edge,540,303+edge);
        float t=clock-trialLanded;
        float actorSize=Min(baseY-y-189,348);
        float phaseAt=Clamp01(t*1.07f);
        float px=221;
        Center("Shadow",px,baseY,226,31,A(Indigo,.69f));
        if(HasHero){
            StageActor(40,player,-1,trialArm?SeasideActor.Pose.Bowl:SeasideActor.Pose.Kick,phaseAt,-66,px,baseY,actorSize,624);
            float fly=S(trialArm?.74f:.55f,1,phaseAt);
            var pivot=new Vector2(px,baseY)+(trialArm?hero.Palm(false,true):hero.Instep())*actorSize;
            float x=trialArm?pivot.x:Lerp(px+72,pivot.x,S(.28f,.55f,phaseAt));
            float yy=trialArm?pivot.y:Lerp(baseY-23,pivot.y-17,S(.27f,.55f,phaseAt));
            bool missed=!trialArm&&testKicks[0].result==Result.Strike;
            if(fly<1)Ball(Lerp(x,missed?-47:567,fly),Lerp(yy,baseY-(trialArm?18:missed?25:129),fly)
                -(trialArm||missed?0:55*Sin(fly*PI)),44-15*fly,t*495);
        }
        TrialHeader();
        var mode=TrialOrigin;
        if(trialManual||trialCanReplay){
            Fill(Move(mode,0,Lift(mode)),Indigo,24);
            Stamp(Mark13.Reset,mode.x+29,mode.center.y+Lift(mode),23,Swirl);
            RWText(trialCanReplay&&!trialPast?"경기 킥 보기":"예시 보기",mode.center.x+13,mode.center.y+Lift(mode),18,Milk);
        }
        string kind=trialArm?trialManual?"내 투구":"커브 예시":trialManual?"내 킥":trialPast?OriginalLane+" 경기 킥":"정면 킥 예시";
        Lead(kind,30,y+134,26,Indigo,-1);
        string note=trialArm?"초구 기준  ·  "+Shape(testThrows[0]):trialBad?"공이 지나갔어요. 다시 도전!":
           Abs(trialShot.timing)<.0005f?"정타  ·  0 ms":RoundToInt(Abs(trialShot.timing)*1000)+" ms "+(trialShot.timing>0?"늦게":"일찍");
        Fill(Face(140,y+174,243,37),Indigo,19);RWText(note,140,y+174,17,trialBad?Gold:Swirl);
        if(trialPast){
            Fill(Face(419,baseY-126,191,38),Indigo,16);
            RWText("당시  "+Metres(trialShot.old)+" m",419,baseY-126,17,Swirl);
        }
        if(t>.89f){
            bool hr=!trialArm&&(testKicks[1].Homer||testKicks[2].Homer);
            float yy=baseY-74;
            string metric=trialArm?testThrows[0].Legal?"존 안":"존 밖":hr?testKicks[0].Homer?"홈런!":"홈런 가능":Name(testKicks[0].result);
            Fill(Face(419,yy,176,49),hr?Gold:Indigo,9);
            Lead(metric,419,yy,21,hr?Indigo:Milk);
        }
        Paper13(b-512);
        Splash("같은 입력으로 비교",34,b-430,Indigo);
        RWText(trialArm?"구속  ·  휘는 정도":"비거리  ·  판정",506,b-430,16,DimType,1);
        for(int j=0;j<3;j++){
            Rect r=TrialSlot(j);
            bool hot=j>0&&IsOver(r);
            float cy=r.center.y+(j>0?Lift(r):0);
            Color paint=j==0?Indigo:hot?Sail:new Color32(231,239,234,255);
            Color ink=j==0?Sail:Indigo;
            bool cap=j==1?book.force==6:j==2&&book.touch==6;
            Fill(Move(r,0,cy-r.center.y),paint,10);
            string name=j==0?"현재":DrillName(trialArm,j==2)+(cap?"  최고":" +1");
            RWText(name,49,cy-7,20,ink,-1);
            float ratio;
            string primary,secondary;
            if(trialArm){
                var roll=testThrows[j];
                primary=roll.speed.ToString("0.0")+" km/h";
                secondary=(Abs(roll.bend)*100).ToString("F1")+"%";
                ratio=roll.speed/74;
            }else{
                var ball=testKicks[j];
                primary=Metres(ball.distance)+" m";
                secondary=Name(ball.result);
                ratio=ball.distance/(trialDistance+2);
            }
            Lead(primary,244,cy-8,22,j==0?SkyMint:Lagoon);
            RWText(secondary,404,cy-7,19,j>0&&!trialArm&&testKicks[j].Homer?Flare:ink);
            if(j>0)Stamp(Mark13.Right,484,cy-5,23,Lagoon);
            float w=410,prog=EaseOut(.05f*j,.61f+.05f*j,t);
            Meter(50,cy+16,w,6,ratio*prog,j==0?Swirl:Lagoon,j==0?Line:PrintLine);
            if(!trialArm)Box(50+w*90/(trialDistance+2)-1,cy+10,3,17,j==0?Gold:Flare);
        }
        string msg=trialArm?"휘는 정도는 존 너비 절반을 100%로 봐요":"세로선은 90 m 담장  ·  항목을 눌러 훈련 선택";
        RWText(msg,270,b-137,16,DimType);
        SunButton(TrialPlay,trialArm?"직접 던지기":"직접 차기");
        CleanButton(TrialClose,"훈련으로",true);
    }
    void LiveComparison(){
        var begin=previewStroke.Anchor;
        bool held=trialGrab&&pressed;
        bool draw=held&&previewStroke.Valid;
        string tip;
        if(trialArm){
            PlateBackground();
            StrikeAtPlate(1,-1,0);
            Corridor();
            var roll=draw?Delivery.Roll(previewStroke.RollAxis,previewStroke.RollTurn,previewStroke.Pace,
                book.Level,book.force,book.touch,book.PitchBonus(0,0),book.PitchCurve):default;
            if(draw){
                for(int i=0;i<23;i++){
                    float u=(i+1)/23f,lens=.35f+.65f*u;
                    float x=270+roll.Lane(u)*HalfZone/lens;
                    float y=Lerp(ReleaseLine,PlateGround,u/lens);
                    Center("Spot",x,y,11-6*u,11-6*u,roll.Legal?Milk:Gold);
                }
                Center("Ring",270+roll.Target*HalfZone,PlateGround,47,19,roll.Legal?Swirl:Gold);
            }
            tip=draw?(roll.Legal?"존 안":"존 밖")+"   ·   "+Shape(roll):"공을 밀고 끝에서 옆으로 꺾어 보세요";
            Ball(270+(held?Clamp((at.x-begin.x)*.38f,-78,78):0),ReleaseLine-39+(held?Clamp((at.y-begin.y)*.32f,-64,12):0),115,clock*54);
        }else{
            DuelBackdrop(false);
            float u=trialU;
            float prep=Clamp01(trialAge/TryWind);
            PitcherClose(prep,u*TryRoll,u<0);
            float error=Abs(1-u)*TryRoll;
            float diameter=78+Clamp(error*205,0,122);
            Center("Ring",270,628,diameter,diameter,error<=.044f+book.AddedTime(draw&&previewStroke.Vector.magnitude<Kick.CutLimit)?Gold:Milk);
            if(u>=0){var pt=ServePoint(u,0,0);Ball(pt.x,pt.y,RollDiameter(u),u*390);}
            tip=draw?"원에 닿을 때 놓기":held?"공이 가까워지면 위로 밀고 놓기":"아래를 누른 채로 위로 밀고 놓기";
        }
        Fill(Face(270,topPad+138,436,56),Indigo,12);
        RWText(tip,270,topPad+138,21,Sail);
        Img("Fade",0,Bottom-170,W,170+edge,Indigo);
        if(!trialArm){
            var center=held?begin:new Vector2(270,Bottom-102);
            Center("Ring",center.x,center.y,75,75,Swirl);
            if(!draw)Center("Rise",center.x,center.y-8,34,12,Milk);
        }
        if(draw){
            for(int j=1;j<Min(13,previewStroke.Count);j++){
                var a=previewStroke.Trail(j);var b=previewStroke.Trail(j-1);
                if(!trialArm&&Min(a.y,b.y)>682)Bar(a,b,8,A(Swirl,1-j/14f));
            }
        }
        RWText("시험 중   ·   훈련 기회와 경기 기록은 그대로",270,Bottom-30,17,Sail,0,true);
    }
}
}
