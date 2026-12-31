using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // A pitch and an attempt are separate. Taking your thumb off a ready
    // control, waiting on a ball and missing a swipe have distinct outcomes.
    enum Attempt { None, Early, Tiny, Sideways, Returned }
    Attempt lastAttempt;
    float thumbRise,thumbTravel,secondGoUntil;
    bool ExplainMiss=>!pitchMode&&kick.error>=8&&result!=Result.Ball&&result!=Result.Walk
        &&lastAttempt!=Attempt.None&&lastAttempt!=Attempt.Returned;
    string AttemptAdvice=>lastAttempt==Attempt.Early?"공이 굴러온 뒤에 밀어 보세요":
        lastAttempt==Attempt.Tiny?"조금 더 길게 밀어 보세요":"위쪽으로 밀고 손을 떼세요";
    string WatchLabel(){
        if(result==Result.Ball||result==Result.Walk)return "잘 골랐어요";
        switch(lastAttempt){
            case Attempt.Early:return "투구 전에 놓았어요";
            case Attempt.Tiny:return "너무 짧았어요";
            case Attempt.Sideways:return "옆으로 밀었어요";
            case Attempt.Returned:return "킥을 취소했어요";
            default:return "공을 지켜봤어요";
        }
    }
    void ResetSwipeAdvice(){lastAttempt=Attempt.None;secondGoUntil=0;thumbTravel=thumbRise=0;}
    void TakeStroke(Vector2 p){
        if(thumbTravel<10*10)return; // tap to start, then flick with either hand
        bool tookBack=flick.Withdrawn||thumbRise>25&&start.y-p.y<9&&p.y>flick.Anchor.y-25;
        if(!tookBack&&age>=wind&&flick.Valid){
            lastAttempt=Attempt.None;secondGoUntil=0;
            Commit(flick.Vector,flick.Seconds,age-point);return;
        }
        lastAttempt=tookBack?Attempt.Returned:thumbRise<=25?
            (Abs(p.x-start.x)>Max(31,thumbRise*1.6f)?Attempt.Sideways:Attempt.Tiny):
            age>=wind?Attempt.Sideways:Attempt.Early;
        secondGoUntil=Min(point-.24f,age+.73f);
        if(qa)Debug.Log($"KB08 TRY {lastAttempt} age={age:F3} wind={wind:F3} pitch={pitchNo} remain={point-age:F3}");
    }
    bool SecondGo(){
        if(aiming||age>=secondGoUntil||lastAttempt==Attempt.None||readBall)return false;
        string note=lastAttempt==Attempt.Early?"너무 일찍 놓았어요":lastAttempt==Attempt.Tiny?"조금 더 길게 밀어요":
            lastAttempt==Attempt.Sideways?"위쪽으로 밀어요":"킥 취소";
        float y=Bottom-184;
        Tape(270,y,421,52,Ink);
        Text(note,246,y-1,20,Wh,1);Text("다시 준비",286,y-1,20,Teal,-1);
        Center("Rise",266,y,19,9,Teal);
        Center("Ring",270,Bottom-93,73,73,Teal);
        return true;
    }

    // The meter spends on touch-down so the same thumb can continue into a
    // stroke. Share the exact face and rounded corners with the renderer.
    readonly struct KickPad {
        public readonly float x,width;
        public const float Height=82f;
        public KickPad(float center,float w){x=center;width=w;}
        public bool Contains(Vector2 p,float centerY){
            float dx=Abs(p.x-x)-width*.5f,dy=Abs(p.y-centerY)-Height*.5f;
            if(dx>0||dy>0)return false;
            const float radius=20;
            float a=Max(0,dx+radius),b=Max(0,dy+radius);
            return a*a+b*b<=radius*radius;
        }
    }
    static readonly KickPad baseKickPad=new KickPad(137,227),focusKickPad=new KickPad(390,246);
    Rect ReadyStrip=>Face(practicePage?173:270,readyY+93,practicePage?303:480,82);
    Rect CourseToggle=>Face(430,readyY+93,171,75);
    bool LaunchAt(Vector2 pos,out bool boost){
        float y=readyY+93;
        boost=false;
        if(Charged){
            boost=focusKickPad.Contains(pos,y);
            return boost||baseKickPad.Contains(pos,y);
        }
        return ReadyStrip.Contains(pos);
    }
    // Draw the pad as part of the field, with a live contact point rather
    // than a tap-only prompt. Both sides accept a natural one-handed start.
    void StartButtons(float y){
        if(Charged){
            // The two actual input regions stay in the same places as the labels.
            void Pad(KickPad pad,bool special){
                var r=Face(pad.x,y,pad.width,KickPad.Height);
                Fill(Move(r,0,4),A(Indigo,.51f),20);
                Fill(r,special?Gold:Indigo,20);
                if(IsOver(r))Fill(r,A(Sail,.13f),20);
                Stamp(special?Mark13.Flash:Mark13.Boot,pad.x-64,y,42,special?Indigo:Swirl);
                Lead(special?"집중 킥":"기본 킥",pad.x+20,y,26,special?Indigo:Sail);
            }
            Pad(baseKickPad,false);Pad(focusKickPad,true);return;
        }
        bool small=practicePage;
        Color key=derby?Gold:Swirl;
        Rect r=ReadyStrip;
        float wave=Repeat(clock*.78f,1);
        float cx=small?77:270;
        Fill(Move(r,0,4),A(Indigo,.51f),42);
        Fill(r,IsOver(r)?Harbour:Indigo,41);
        float pulse=67+wave*20;
        Center("Ring",cx,y,pulse,pulse,A(key,(1-wave)*.69f));
        Fill(Face(cx,y,61,61),key,31);
        for(int j=0;j<2;j++){
            float cy=y-3+9*j-5*Sin(wave*PI);
            Bar(new Vector2(cx-12,cy+6),new Vector2(cx,cy-4),4,Indigo);
            Bar(new Vector2(cx,cy-4),new Vector2(cx+12,cy+6),4,Indigo);
        }
        if(small){
            RWText("누른 채 준비",205,y-1,24,Sail);
            DrawButton(CourseToggle,course?"자유 연습":"코스 도전",course?0:2);
        }else{
            RWText(MouseHints?"왼쪽 버튼 누르고":"꾹 누르고",r.x+101,y,22,Sail);
            RWText("공에 맞춰 밀기",r.xMax-102,y,22,key);
        }
    }

    bool AimLow=>!derby&&!needDrive&&(course?gate!=3:revisiting&&example.set?example.low:
        clutch&&challenge==1||!focused&&planOn&&playCall==Call.Place||
        (!focused&&!planOn&&shift!=0&&!practice&&m.PA>0&&m.Bases!=7&&m.Home-m.Away<=1));
    float SampleAngle=>AimLow?(shift==0?0:-shift*34):
        derby?driveLine[driveIndex]*30:revisiting?chance.lane*30:readDrive?lane*30:0;
    void FollowPitch(){
        Vector2 basePoint=aiming?flick.Anchor:new Vector2(270,Bottom-122);
        bool low=AimLow;
        Color ink=low?Teal:Gold;
        float remaining=point-age;
        bool setting=age<wind;
        var motion=Kick.Ray(SampleAngle)*(low?LaneReach:DriveReach);
        var goal=basePoint+motion;
        bool fits=goal.x>20&&goal.x<520&&goal.y>220;
        bool underPlate=basePoint.y>713;
        float opacity=setting?.28f:1-S(point-.42f,point-.18f,age);
        if(fits&&underPlate&&opacity>.005f){
            GhostStroke(basePoint,motion,ink,opacity,true);
            if(!low){
                Vector2 mark=basePoint+motion.normalized*Kick.CutLimit;
                Vector2 cross=new Vector2(-motion.y,motion.x).normalized;
                for(int n=-1;n<=1;n+=2)Bar(mark+cross*(n*9),mark+cross*(n*20),3,A(ink,opacity));
            }
        }
        if(underPlate){
            float circle=aiming?72:78;
            Center("Spot",basePoint.x,basePoint.y,circle-2,circle-2,A(Blue,.59f));
            Center("Ring",basePoint.x,basePoint.y,circle,circle,aiming?ink:Wh);
            if(!aiming)Center("Rise",basePoint.x,basePoint.y-1,35,13,Wh);
        }
        string cue=!fits?"손을 떼고 가운데를 짚어요":setting?(aiming?"누른 채 기다려요":MouseHints?"마우스 왼쪽 버튼으로 준비":"엄지를 대고 준비"):
            remaining>.39f?pitchName+(low?"   ·   짧게 밀 준비":"   ·   길게 밀 준비"):remaining>-.12f?"원에 닿을 때 놓기":"";
        if(cue=="")return;
        // Text moves away from the hand, never in front of the incoming ball.
        float y=Bottom-40;
        if(aiming&&Abs(y-basePoint.y)<67)y=Max(710,basePoint.y-100);
        Text(cue,270,y,21,setting?Wh:ink,0,true);
    }
    string StrokeName(){
        float length=flick.Vector.magnitude;
        if(length<Kick.CutLimit)return Abs(flick.Turn)>4?"휘어차기":"낮은 킥";
        if(length<Kick.FullDrive)return Kick.Loft(length)<.34f?"낮게 밀기":"띄워 차기";
        return flick.KickPace>=930?"강한 킥":"긴 킥";
    }
    void StrokeMark(Color ink,float heading){
        if(readBall||flick.Anchor.y<706||course)return;
        float x=flick.Anchor.x>267?93:447;
        float y=Min(Bottom-108,Max(741,flick.Anchor.y-54));
        bool isFoul=Abs(heading)>45;
        string label=isFoul?"파울 쪽":StrokeName();
        Tape(x,y,141,57,A(Deep,.88f));Text(label,x,y-10,18,isFoul?Wh:ink);
        float len=Clamp(flick.Vector.magnitude,0,DriveReach);
        Box(x-54,y+9,108,5,Line);
        Box(x-54,y+9,108*len/DriveReach,5,ink);
        float band=x-54+108*Kick.CutLimit/DriveReach;
        Box(band,y+6,108*(Kick.FullDrive-Kick.CutLimit)/DriveReach,11,A(Wh,.28f));
        Box(band,y+6,2,11,Wh);
    }
}
}
