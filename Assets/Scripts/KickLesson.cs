using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // A training run is local to this visit. It cannot grant items or write stats.
    int gate,attemptCount,personalFewest,savedDrill;
    bool gateCleared;
    bool practicePage=>practice&&!revisiting&&!derby;
    bool course=>practicePage&&gate>0;
    int targetSide=>gate==1?1:gate==2?-1:0;
    float targetLine=>targetSide*34;
    string instruction=>gate==1?"오른쪽 빈틈에 낮게":gate==2?"왼쪽 빈틈에 낮게":"중앙 담장 넘기기";
    string lessonName=>gateCleared?(gate==3?"3개 코스 완료":"코스 통과"):instruction;
    void ResetCourse(){
        gate=attemptCount=personalFewest=savedDrill=0;
        gateCleared=false;
    }
    void TrainingMode(){
        if(!practicePage||phase!=Phase.Ready)return;
        if(course){gate=0;drill=savedDrill;}
        else {savedDrill=drill;gate=1;drill=1;}
        attemptCount=0;gateCleared=false;
        Ready();
    }
    void EvaluateLane(){
        if(!course)return;
        attemptCount++;
        gateCleared=gate==3?kick.Homer&&Abs(kick.angle)<13:
            kick.placed&&kick.result==Result.Single&&Abs(kick.angle-targetLine)<=10;
        if(gate==3&&gateCleared&&(personalFewest==0||attemptCount<personalFewest))personalFewest=attemptCount;
        if(qa)Debug.Log($"KB04 COURSE gate={gate} shots={attemptCount} ok={gateCleared} best={personalFewest} outcome={kick.result}");
    }
    void NextLane(){
        if(!course||!gateCleared)return;
        if(++gate==4){gate=1;attemptCount=0;}
        gateCleared=false;
        drill=gate%3;
    }
    string CourseTip(){
        if(gateCleared)return gate<3?"다음 코스는 "+(gate==1?"왼쪽":"중앙 홈런"):attemptCount+"번 만에 완주    ·    최고 "+personalFewest+"번";
        if(kick.error>=8)return "버튼을 누른 채 위로 밀어 보세요";
        if(kick.quality<.6f&&Abs(kick.error)>.06f)return kick.error<0?"공이 조금 더 오면 놓으세요":"조금 더 일찍 놓으세요";
        if(gate==3)return Abs(kick.angle)>12?"가운데로 곧게 밀어 보세요":"길고 빠르게 위로 튕기세요";
        if(!kick.placed)return MouseHints?"조금 더 짧게 드래그하세요":"손가락을 더 짧게 움직여 보세요";
        if(kick.angle*targetSide<24)return targetSide>0?"오른쪽으로 더 기울이세요":"왼쪽으로 더 기울이세요";
        if(kick.distance<24)return MouseHints?"조금 더 길게 드래그하세요":"손가락을 조금 더 멀리 밀어 보세요";
        return "흰색 점을 따라 부드럽게 밀어 보세요";
    }
    const float LaneReach=112,DriveReach=219;
    Vector2 LessonMotion=>Kick.Ray(targetLine)*(gate==3?DriveReach:LaneReach);
    void GhostStroke(Vector2 from,Vector2 move,Color color,float shade,bool dot){
        Vector2 tip=from+move;
        Vector2 tangent=move.normalized,perp=new Vector2(-tangent.y,tangent.x);
        float time=Repeat(clock*1.35f,1);
        if(dot){
            int n=move.magnitude>150?11:6;
            for(int i=0;i<n;i++){
                float f=i/(n-1f),r=6+5*Max(0,1-Abs(f-time)*4.5f);
                Vector2 p=from+tangent*Lerp(32,move.magnitude-26,f);
                Center("Spot",p.x,p.y,r+3,r+3,A(Deep,.75f*shade));
                Center("Spot",p.x,p.y,r,r,A(i==n-1?color:Wh,shade));
            }
        }
        float size=34+Sin(time*PI)*4;
        Center("Spot",tip.x,tip.y,size+2,size+2,A(Deep,.72f*shade));
        Center("Ring",tip.x,tip.y,size,size,A(color,shade));
        Vector2 head=tip+tangent*5,foot=tip-tangent*3;
        Bar(foot+perp*6,head,3,A(color,shade));Bar(head,foot-perp*6,3,A(color,shade));
    }
    void CourseGuide(){
        if(!course||phase!=Phase.Ready)return;
        GhostStroke(new Vector2(270,628),LessonMotion,gate==3?Gold:Teal,1,true);
    }
    // The single target transfers from the plate to the thumb on touch down.
    // No second target at a different angle or different distance.
    void ThumbCourse(bool moving){
        Vector2 origin=aiming?flick.Anchor:new Vector2(270,Bottom-129);
        var tip=origin+LessonMotion;
        bool edgeCase=tip.x<17||tip.x>523||tip.y<0;
        Color accent=gate==3?Gold:Teal;
        if(!edgeCase){
            if(!aiming){
                Center("Spot",origin.x,origin.y,65,65,A(Wh,.15f));
                Center("Ring",origin.x,origin.y,67,67,Wh);
            }
            // Avoid painting over an arriving ball if the thumb started high.
            float blend=tip.y<690?1-.92f*S(.61f,.80f,dropTime):1;
            GhostStroke(origin,LessonMotion,accent,(moving?.64f:1)*blend,!moving);
        }
        if(moving)return;
        string hint=edgeCase?"손을 떼고 가운데를 짚으세요":
            !aiming?"아래 원을 누른 채 준비":
            age<wind?"누른 채 기다리세요":
            gate==3?"길고 빠르게   ·   원에 닿을 때 놓기":gate==1?"오른쪽으로 짧게   ·   원에 닿을 때 놓기":"왼쪽으로 짧게   ·   원에 닿을 때 놓기";
        float y=Abs(origin.y-(Bottom-49))<63?Bottom-231:Bottom-48;
        Text(hint,270,y,20,edgeCase?Gold:Wh,0,true);
    }
    void LessonLabel(float y){
        float x=42;
        Tape(159,y,292,52,Blue);
        for(int i=1;i<=3;i++){
            Center("Spot",x,y,24,24,i<gate?Teal:i==gate?Gold:Line);
            Text(i.ToString(),x,y-1,15,i>gate?Wh:Ink);
            x+=30;
        }
        Text("시도 "+attemptCount,138,y-1,17,Wh,-1);
        if(personalFewest>0)Text("최고 "+personalFewest,287,y-1,17,Gold,1);
    }
}
}
