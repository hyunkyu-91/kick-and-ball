using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
public sealed partial class Game {
    // One in-memory pitch from the previous regular game. No input coordinates
    // or player identifiers are serialized. The completed Match stays closed.
    [System.Serializable] struct LastChance {
        public int inning,shade,priority,bases;
        public float lane,curve,rotation,delay,duration,distance;
        public bool withFocus;
        public Call call;
        public Result outcome;
        public string name;
        public bool Valid=>inning>0;
        public bool Scoring=>(bases&6)!=0;
    }
    LastChance chance;
    bool revisiting;
    int practicePreset;
    bool ownTraining=>!practice||practicePreset==0;
    float seasonBest;
    int seasonVelocity;
    Result officialResult;
    string officialLast;
    string PracticeName=>practicePreset==0?"내 선수":practicePreset==1?"신인":"최고 레벨";
    void PickPreset(){
        if(!practice)return;
        if(practicePreset==0)practicePreset=level==10?1:2;
        else if(practicePreset==2)practicePreset=1;
        else practicePreset=0;
        practiceLevel=practicePreset==0?level:practicePreset==1?1:10;
        FX(1);
    }
    void KeepChance(){
        if(!HasMeter||outside||result==Result.Walk)return;
        // First choice: a genuine missed chance with runners in scoring position.
        // Otherwise repeat a missed long ball or the strongest successful drive.
        bool missed=result==Result.Strikeout||result==Result.GroundOut||result==Result.FlyOut;
        int score=(missed?520:0)+((m.LastBases&6)!=0?180:0)+RoundToInt(kick.distance)+m.LastInning;
        if(score<chance.priority)return;
        chance=new LastChance{inning=m.LastInning,shade=shift,priority=score,bases=m.LastBases,
            lane=lane,curve=curve,rotation=pitchTurn,delay=wind,duration=rollTime,
            distance=kick.distance,outcome=result,name=pitchName,withFocus=pitchFocused,call=playCall};
        // Do not substitute a showier drive from a different plate appearance.
        example=candidate;
        shownRevision=-1;
    }
    void ReviewPitch(){
        if(phase!=Phase.Final||!chance.Valid||!m.Done||!awarded||practice)return;
        revisiting=practice=true;paused=false;
        practicePreset=0;practiceLevel=level;trial=trialHR=0;
        officialResult=result;officialLast=last;
        seasonBest=best;seasonVelocity=topSpeed;best=0;topSpeed=0;
        Ready();FX(0);
        if(qa)Debug.Log($"KB03 REVIEW open inning={chance.inning} result={chance.outcome} lane={chance.lane:F3} delay={chance.delay:F2} speed={chance.duration:F2} shade={chance.shade} personal={level} revision={book.revision}");
    }
    void LeaveReview(){
        if(!revisiting)return;
        practice=revisiting=paused=false;
        result=officialResult;last=officialLast;
        best=seasonBest;topSpeed=seasonVelocity;
        Go(Phase.Final);FX(0);
        if(qa)Debug.Log($"KB03 REVIEW return games={gameNo} total={points} rewardRevision={book.revision} score={m.Away}-{m.Home}");
    }
    void SamePitch(){
        lane=chance.lane;curve=chance.curve;pitchTurn=chance.rotation;
        wind=chance.delay;rollTime=chance.duration;pitchName=chance.name;
        shift=chance.shade;
        focused=chance.withFocus;
    }
    string PreviousPlay=>chance.inning+"회   "+chance.name+"   ·   "+Name(chance.outcome)
        +(chance.distance>.01f?"    "+Metres(chance.distance)+" m":"");
    string ReviewAdvice(){
        if(!example.set)return "공이 앞 원에 겹칠 때 손을 떼 보세요";
        float before=Kick.Aim(example.delta);
        if(example.low&&example.shade!=0&&before*(-example.shade)<24)
            return example.shade<0?"이번엔 오른쪽 빈틈으로 짧게":"이번엔 왼쪽 빈틈으로 짧게";
        if(!example.low&&Abs(before-example.line*30)>10)
            return example.line>.22f?"이번엔 오른쪽으로 길게":example.line<-.22f?"이번엔 왼쪽으로 길게":"이번엔 정면으로 길게";
        if(Abs(example.timing)>.055f)return example.timing>0?"지난번보다 살짝 일찍 놓으세요":"조금 더 기다렸다 놓으세요";
        if(!example.low&&example.old<90)return "마지막에 손끝을 더 빠르게 튕겨보세요";
        return "같은 공으로 다시 한 번!";
    }
    void ReviewButtons(float y){
        Button(165,y,267,57,"다시 차기");
        Button(408,y,194,57,"결산으로",false);
    }
    [System.Serializable] struct DriveSample {
        public bool set,scoring;
        public float timing,seconds,line,temporary,old,bend,quick;
        public int inning;
        public bool low;
        public Vector2 delta;
        public int shade;
    }
    DriveSample example,candidate;
    bool pitchFocused;
    bool showGain;
    string receipt="";
    int receiptStep;
    Kick beforeStep;
    string OriginalLane=>example.set?example.inning+"회":"정면";
    string clearedBy="";
    // A saved total cannot tell us which workout was last. Remember only a
    // successful kicker purchase on this ledger, until either stat changes.
    RecordBook workoutLedger;
    int workoutForce,workoutTouch;
    bool workoutPower;
    bool? RecentKickerStep=>workoutLedger==book&&book.force==workoutForce&&book.touch==workoutTouch
        ?workoutPower:(bool?)null;
    void SaveDrive(Vector2 delta,float seconds,float error){
        clearedBy="";
        if(practice)return;
        MeasurePlan(delta,seconds,error);
        if(kick.distance<=0)return;
        candidate=new DriveSample{set=true,delta=delta,seconds=seconds,timing=error,
            line=lane,shade=shift,scoring=scoring,temporary=contactPower+longKick,old=kick.distance,
            inning=m.Inning,bend=hook,quick=quickTouch,low=kick.placed};
        if(clutch){example=candidate;shownRevision=-1;}
        if(!kick.Homer)return;
        clearedBy=HomeRunCause(candidate,kickedAt,book,RecentKickerStep,longKick,contactPower);
        if(qa&&clearedBy!="")Debug.Log($"KB16 HOMER {clearedBy}");
    }
    static Kick ReplayDrive(DriveSample e,int atLevel,RecordBook stats,float temporary)=>
        Kick.Solve(e.timing,e.delta,e.seconds,e.line,atLevel,e.shade,
            stats.AddedMetres(e.scoring)+temporary,stats.AddedTime(e.low)+(e.low?e.quick:0),
            stats.force+stats.ExtraForce(e.scoring),stats.touch+stats.ExtraTouch(e.low),e.bend);
    // Run once on contact, before the result can advance the level or title.
    // Each comparison removes just one benefit from the actual kick. Multiple
    // decisive benefits don't share a single counterfactual distance.
    static string HomeRunCause(DriveSample e,int atLevel,RecordBook stats,bool? lastStep,float tactic,float focus){
        string labels="";
        Kick before=default;
        int count=0;
        void Check(string label,Kick test){
            if(test.Homer)return;
            before=test;
            labels=count++==0?label:labels+" + "+label;
        }
        if(lastStep.HasValue&&(lastStep.Value?stats.force:stats.touch)>0){
            var prior=stats.Draft();
            if(lastStep.Value)prior.force--;else prior.touch--;
            Check(lastStep.Value?"장타 훈련":"정확도 훈련",ReplayDrive(e,atLevel,prior,e.temporary));
        }
        if(stats.equipped>0){
            var bare=stats.Draft();
            bare.equipped=0;
            Check(Titles[stats.equipped]+" 칭호",ReplayDrive(e,atLevel,bare,e.temporary));
        }
        bool personal=count>0;
        if(tactic>0)Check("담장 도전",ReplayDrive(e,atLevel,stats,focus));
        if(focus>0)Check("집중 킥",ReplayDrive(e,atLevel,stats,tactic));
        if(count>1)return labels;
        if(personal)return labels+"  ·  "+Name(before.result)+" → 홈런";
        if(count==0){
            before=Kick.Solve(e.timing,e.delta,e.seconds,e.line,1,e.shade,e.temporary,0,0,0,e.bend);
            if(before.Homer||before.distance<=0)return "";
            labels="성장 효과";
        }
        return labels+"    "+Metres(before.distance)+" → "+Metres(e.old)+" m";
    }
    Kick Now(DriveSample e)=>ReplayDrive(e,level,book,e.temporary);
    int shownRevision=-1;
    int shownBoost;
    Kick shownDrive;
    Kick CurrentPreview(){
        int bonus=level*1000+book.equipped*100+book.force*10+book.touch;
        if(shownRevision!=book.revision||shownBoost!=bonus){
            shownBoost=bonus;
            shownRevision=book.revision;
            shownDrive=Now(example);
        }
        return shownDrive;
    }
    bool reportKick=>example.set&&(phase==Phase.Final||phase==Phase.RallyResult||phase==Phase.Clubhouse&&(returnPage==Phase.Final||returnPage==Phase.RallyResult));
    Kick ControlShot()=>reportKick?CurrentPreview():Kick.Solve(0,Vector2.down*230,.195f,0,book.Level,0,book.AddedMetres(false));
    void StartReceipt(){
        beforeStep=ControlShot();
    }
    void RecordReceipt(bool power){
        workoutLedger=book;workoutPower=power;workoutForce=book.force;workoutTouch=book.touch;
        var after=ControlShot();string who=reportKick?OriginalLane:"정면";
        bool same=Decimetres(beforeStep.distance)==Decimetres(after.distance)&&beforeStep.result==after.result;
        receiptStep=book.revision;
        showGain=after.Homer&&!beforeStep.Homer;
        if(!power&&same)receipt=who+"  정타 여유 +4 ms    ·    같은 킥 "+Metres(after.distance)+" m";
        else if(power&&same)receipt=reportKick&&example.low?"낮은 킥 유지    ·    장타 최대 +1.25 m":who+"  비거리 유지    ·    장타 최대 +1.25 m";
        else receipt=who+"  "+(power?"장타":"정확도")+"    "+Metres(beforeStep.distance)+" → "+Metres(after.distance)+" m"+(showGain?"   홈런!":"");
        if(qa)Debug.Log($"KB05 TRAIN target={who} old={example.old:F3} step={beforeStep.distance:F3} next={after.distance:F3} pwr={power} text={receipt}");
    }
    void TrainingFact(){
        float y=(ClubRow(4)+RowPitch*.5f+BookFooter.y)*.5f;
        bool same=reportKick;
        bool trained=receipt!=""&&receiptStep==book.revision;
        var sample=ControlShot();
        float prior=same?example.old:93;
        bool fence=trained?showGain:same&&prior<90&&sample.Homer;
        Tape(270,y,492,43,fence?Gold:Navy);
        if(trained){Text(receipt,270,y-1,18,fence?Ink:Wh);return;}
        if(!same&&returnPage==Phase.Final&&chance.Valid){
            Text(chance.inning+"회  "+Name(chance.outcome)+"    ·    결산에서 다시 찰 수 있어요",270,y,17,Teal);
            return;
        }
        Text(same?OriginalLane+(example.temporary>0?" 보너스 포함":" 같은 킥"):"정면 정타",42,y-1,17,fence?Deep:Pale,-1);
        Text((same?"경기  ":"신인  ")+Metres(prior)+" m",178,y-1,17,fence?Ink:Wh,-1);
        Arrow(302,y,6,fence?Ink:Gold);
        Text((fence?"홈런  ":"현재  ")+Metres(sample.distance)+" m",490,y-1,18,fence?Deep:Teal,1);
    }
}
}
