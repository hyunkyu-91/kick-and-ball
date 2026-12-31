using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // Challenge and series screens share a home action and a consistent title line.
    void EventHeading(string title,float h,string hint){
        float mid=topPad+h*.5f;
        Box(0,-edge,540,topPad+h+edge,Parchment);
        TabBack(Face(64,mid,108,84),"뒤로");
        Lead(title,262,mid,28,Indigo);
        if(hint!="")RWText(hint,514,mid,17,Lagoon,1);
        Box(0,topPad+h-3,540,3,Lagoon);
    }
    static readonly Color Dusk=new Color32(13,31,67,255),Night=new Color32(9,25,55,255),
        Apricot=new Color32(254,174,61,255),Plum=new Color32(102,43,39,255);
    string DriveSide(int j)=>driveLine[j]<-.15f?"왼쪽":driveLine[j]>.15f?"오른쪽":"정면";
    void DriveCard(){
        bool end=drivePlayed;
        bool first=priorRounds==0;
        int[] row=end?driveShots:priorFive;
        int high=FiveBalls.Homers(row),total=FiveBalls.Total(row);
        bool enough=end&&driveWon&&high>0;
        float head=topPad+112,baseY=head+216;
        float room=Bottom-195-baseY;
        float chart=Clamp((room-330)*.54f,0,125);
        if(chart<42)chart=0;
        float lead=Max(5,(room-307-chart)*.41f);
        float middle=baseY+lead+116+chart;
        float perk=middle+158+Max(0,lead-20)*.40f;
        Box(0,-edge,W,H+edge*2,Night);
        // Continue below the portrait with the actual stadium lights. Keep the
        // horizon fixed and let the dirt recede into the control area.
        GUI.color=A(Wh,.72f);
        GUI.DrawTextureWithTexCoords(new Rect(0,baseY,W,707),Tex("NightPark"),new Rect(0,0,1,707f/960f));
        Img("Fade",0,baseY,540,Min(610,room+170),Night);
        Img("Fade",0,baseY+58,540,Min(535,room+110),Night);
        float shade=baseY+Min(610,room+170);
        if(shade<H+edge)Box(0,shade,W,H+edge-shade,Night);
        EventHeading("홈런 5구",112,"Lv. "+level);
        GUI.color=Wh;
        GUI.DrawTextureWithTexCoords(new Rect(0,head,540,216),Tex("NightPark"),new Rect(0,.62f,1,.38f));
        Box(0,head,540,216,A(Indigo,.42f));
        var saved=GUI.matrix;
        Pivot(new Vector2(0,head),90);
        Img("Fade",0,head-394,216,394,A(Night,.94f));
        GUI.matrix=saved;
        Img("Wind/Lines",312,head+51,148,148,A(enough?Gold:Swirl,.34f));
        Poster(49,player,new Rect(250+29*(1-EaseOut(.02f,.49f,age)),head+2,314,214),26,true);
        Fill(Face(118,head+30,193,31),Indigo,15);
        NameLabel(41,head+29,17,133,Sail,-1);
        RWText("#"+PlayerNumber,195,head+29,16,Swirl,1);
        string call=!end?(first?"다섯 번의 도전":"기록 도전"):high==5?"전부 넘겼다!":high==0?"한 번 더!":
            first?"첫 기록!":driveWon?"기록 경신!":FiveBalls.Score(row)==FiveBalls.Score(priorFive)?"최고와 동률!":"도전 완료";
        Lead(call,27,head+85,30,Sail,-1,true);
        Lead(!end&&first?"목표   90 m":(end?"이번":"최고")+"   "+high+"홈런",27,head+132,31,Gold,-1,true);
        Text(!end&&first?"긴 킥으로 담장 넘기기":"합계    "+MetreText(total)+" m",28,head+176,18,Wh,-1,true);
        Box(0,baseY,540,4,Apricot);
        SoftBox(16,middle-109-chart,508,231+chart,19,A(Night,.48f));
        SoftBox(16,middle-116-chart,508,231+chart,19,Paper);
        Text(end?"이번 도전":"다섯 공 미리보기",41,middle-84-chart,22,Ink,-1);
        Text(end?"비거리 (m)":"굴러오는 방향",495,middle-83-chart,17,MutedInk,1);
        for(int i=0;i<5;i++){
            float x=80+i*95;
            bool homer=end&&row[i]>=900;
            bool played=end&&row[i]>0;
            if(chart>0){
                float foot=middle-59;
                if(end){
                    float scale=chart/1280;
                    float run=Min(1,(age-.07f*i)*2.8f);
                    float v=row[i]*scale*SmoothStep(0,1,Clamp01(run));
                    Box(x-31,foot-chart,62,chart,A(Seam,.25f));
                    if(v>0)Box(x-28,foot-v,56,v,homer?Apricot:Sea);
                    for(int j=-2;j<3;j++)Box(x+17*j-5,foot-900*scale-1,10,2,MutedInk);
                    if(!first&&priorFive[i]>0)Box(x-28,foot-priorFive[i]*scale,56,3,Ink);
                }else{
                    // Miniature of the same bend and endpoint as the actual pitch.
                    float inset=foot-chart;
                    Vector2 PointAt(float q){
                        float u=.48f*q+.52f*q*q;
                        return new Vector2(x+.237f*(Lerp(-25,driveLine[i]*106,u)+driveBreak[i]*Sin(q*PI)),inset+u*(chart-5));
                    }
                    Vector2 start=PointAt(0);
                    for(int n=1;n<=10;n++){
                        Vector2 next=PointAt(n*.1f);Bar(start,next,4,Seam);start=next;
                    }
                    float t=Clamp01(Repeat(age,1.9f)/driveTime[i]);
                    Vector2 fly=PointAt(t);Ball(fly.x,fly.y,15+6*t,526*t);
                }
            }
            Color c=homer?Apricot:end&&!played?Seam:Ink;
            Center("Spot",x,middle-26,49,49,c);
            if(end)Text(homer?"홈런":played?(i+1)+"구":"–",x,middle-26,homer?16:18,homer||!played?Ink:Wh);
            else{
                var ray=Kick.Ray(driveLine[i]*37);
                var start=new Vector2(x,middle-26);
                var tip=start+ray*11;
                Bar(start-ray*10,tip,4,Wh);
                Bar(tip,tip-Kick.Ray(driveLine[i]*37+43)*11,4,Wh);
                Bar(tip,tip-Kick.Ray(driveLine[i]*37-43)*11,4,Wh);
            }
            Text(end?(played?MetreText(row[i]):"0.0"):driveNames[i],x,middle+20,end?20:17,Ink);
        }
        for(int j=0;j<35;j++)Box(44+13*j,middle+48,7,2,Seam);
        Center("Spot",16,middle+49,17,17,Night);Center("Spot",524,middle+49,17,17,Night);
        string comparison=first?"홈런 수가 같으면 총 비거리로 승부":
            "종전 최고     "+FiveBalls.Homers(priorFive)+"홈런     "+MetreText(FiveBalls.Total(priorFive))+" m";
        Text(comparison,270,middle+80,19,first?MutedInk:Pine);
        perk=Min(Bottom-221,perk);
        string top=driveUnlock&&end?"첫 타석 집중 킥 획득!":book.Opener?"첫 타석 집중 킥 보유":"다섯 공 중 3홈런을 노리세요";
        string sub=book.Opener?"9이닝 경기 첫 타석부터 집중 킥을 쓸 수 있어요":"달성하면 정규전 첫 타석부터 집중 킥";
        Text(top,270,perk-13,22,Gold,0,true);
        Text(sub,270,perk+18,17,Pale,0,true);
        SunButton(Face(270,Bottom-150,461,78),end?"같은 다섯 공에 재도전":"도전 시작");
        CleanButton(Face(270,Bottom-55,318,60),"선수 홈",false);
    }
    void DriveHUD(){
        float y=topPad+18;
        SoftBox(13,y,300,109,18,A(Night,.95f));
        Text("홈런 5구",36,y+28,21,Wh,-1);
        Text(trialHR+"홈런",288,y+28,22,Gold,1);
        for(int i=0;i<5;i++){
            float x=54+i*54;
            bool done=i<trial,home=done&&driveShots[i]>=900;
            bool next=trial==i&&!driveCredited;
            Center("Spot",x,y+73,38,38,home?Gold:next?Paper:Blue);
            if(driveCredited&&trial-1==i)Center("Ring",x,y+73,45,45,Wh);
            if(home)Ball(x,y+73,28,-24);else Text(done?"×":(i+1).ToString(),x,y+72,20,next?Ink:Pale);
        }
        if(priorRounds>0&&phase!=Phase.Recap){
            Tape(150,y+133,265,38,Blue);
            Text("최고 기록   "+(driveIndex+1)+"구    "+MetreText(priorFive[driveIndex])+" m",151,y+132,17,Wh);
        }
        PauseIcon();
    }
    void DriveFoot(){
        PlayerText(PlayerNumber+"   "+PlayerName,38,Bottom-46,20,Wh,-1);
        Text("Lv."+level,503,Bottom-46,21,Teal,1);
    }
    void DriveMeter(float metres){
        float y=Bottom-69;
        float mark=53+90*3.55f;
        float here=53+Clamp(metres,0,122)*3.55f;
        Box(48,y-39,446,44,A(Night,.63f));
        Box(53,y-20,433,7,Line);
        if(here>53)Box(53,y-20,here-53,7,here>=mark?Gold:Teal);
        if(priorRounds>0&&priorFive[driveIndex]>0){
            float old=53+priorFive[driveIndex]*.355f;
            Bar(new Vector2(old,y-34),new Vector2(old,y-3),3,Pale);
        }
        Box(mark-2,y-32,4,26,Gold);
        Center("Spot",here,y-17,15,15,Wh);
        Text(Metres(metres)+" m",270,y-72,34,metres>=90?Gold:Wh,0,true);
        Text("담장   90 m",mark,y+22,17,Gold,0,true);
        Text(Speed(kick)+" km/h",51,y+22,18,Wh,-1,true);
    }
    string MissHint(){
        if(kick.error>=8)return "공이 원에 올 때 위로 튕기세요";
        if(Abs(kick.angle)>45)return "끝을 조금 더 가운데로";
        if(kick.result==Result.Strike||kick.result==Result.Foul)return kick.error>0?"공이 지나기 전에 놓으세요":"공이 더 가까이 오면 놓으세요";
        if(kick.placed)return MouseHints?"마우스를 더 길게 끌어 올리세요":"손가락을 더 길게 밀어 올리세요";
        return advice;
    }
    string advice="";
    // Recalculate three counterfactuals once, at contact. Suggest the single
    // correction with the largest distance gain, not a random canned hint.
    void DriveAdvice(){
        string timing=kick.error>0?"손을 조금 일찍 떼세요":"공이 더 가까이 오면 놓으세요";
        string line=Abs(lane)<.10f?"정면으로 곧게 차세요":kick.angle<lane*30?"조금 더 오른쪽으로 차세요":"조금 더 왼쪽으로 차세요";
        string speed=atKick.magnitude>=202?"손을 뗄 때 더 빠르게 튕기세요":"더 길고 빠르게 튕기세요";
        float Test(float time,Vector2 stroke,float span)=>Kick.FlightAt(time,stroke,span,lane,Level,shift,extraPower,timingHelp(false),hook).distance;
        float dt=Test(0,atKick,swipeLength);
        float side=Test(kick.error,Kick.Ray(lane*30)*atKick.magnitude,swipeLength);
        float pace=Test(kick.error,Kick.Ray(kick.angle)*220,.18f);
        advice=dt>Max(side,pace)+.001f?timing:side>pace+.001f?line:speed;
    }
    string DriveBoard(){
        if(trial==4){
            if(!book.Opener&&trialHR==2)return "한 방이면 집중 킥";
            if(trialHR==4)return "전부 넘겨!";
            return "마지막 한 공";
        }
        return trialHR>=3?"담장 너머로!":"담장     90 m";
    }
    void DriveRecap(){
        bool homer=kick.Homer;
        if(homer)Mark("Homer",270,267,469);
        float y=Bottom-224;
        if(!homer){
            string hint=kick.distance>0?"담장까지 "+MetreText(Max(1,900-Decimetres(kick.distance)))+" m":Name(result);
            Tape(270,466,434,76,Dusk);
            Text(hint,270,465,30,Wh);
        }
        string prior="";
        if(priorRounds>0){
            int delta=driveShots[driveIndex]-priorFive[driveIndex];
            prior=delta==0?"같은 거리":(delta>0?"+":"−")+MetreText(Abs(delta))+" m";
        }
        if(!homer){
            Tape(270,y-73,427,47,A(Night,.87f));
            Text(MissHint(),270,y-74,20,Wh);
        }
        Tape(270,y,450,69,Dusk);
        Text(trial+"구    "+Metres(kick.distance)+" m",60,y-1,24,homer?Gold:Wh,-1);
        Text(prior!=""?prior:Speed(kick)+" km/h",475,y-1,21,Teal,1);
        if(driveFinish){Text("다섯 공 완료    ·    기록 보기",270,Bottom-92,23,Gold);return;}
        Text("다음   "+driveNames[trial]+"     "+DriveSide(trial),270,Bottom-157,19,Wh,0,true);
        if(homer)Text(DriveTip(),270,y-71,21,Wh,0,true);
        Button(270,Bottom-87,397,79,"누른 채 다음 공");
    }
}
}
