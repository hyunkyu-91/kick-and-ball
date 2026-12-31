using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // The second plate appearance belongs to the same Match. No extra out,
    // pitch, reward or innings are granted by the conversation.
    enum Call { None, Place, Drive }
    Call playCall;
    bool planComplete,justMet;
    bool offerCall=>phase==Phase.Ready&&!practice&&!clutch&&m.PA==1&&playCall==Call.None;
    bool planOn=>playCall!=Call.None&&!practice&&!clutch;
    int callXP=>playCall==Call.Place?20:30;
    int planReward=>planComplete?callXP:0;
    float quickTouch=>(revisiting?chance.call==Call.Place:planOn&&playCall==Call.Place)?.016f:0;
    float longKick=>(revisiting?chance.call==Call.Drive:planOn&&playCall==Call.Drive)?3:0;
    float callY=>608+(Bottom-960)*.35f;
    string PlanName=>playCall==Call.Place?"빈틈 공략":"담장 도전";
    Vector2 coachRelease;
    float coachGuardUntil;
    void Choose(Call target,Vector2? touch=null){
        if(!offerCall||target==Call.None)return;
        if(touch.HasValue){
            coachRelease=touch.Value;coachGuardUntil=clock+.34f;
        }
        playCall=target;Bookmark(true);
        FX(0);
        // Let the pitcher wait. A separate release is always needed to start.
        age=0;pressed=aiming=false;finger=-1;
        if(qa)Debug.Log($"KB03 CALL {target} PA={m.PA} grace={quickTouch:F3} drive={longKick}");
    }
    void CheckPlan(){
        justMet=planOn&&!planComplete&&(playCall==Call.Place?
            result==Result.Single&&kick.placed:result==Result.HomeRun);
        if(!justMet)return;
        planComplete=true;
        if(qa)Debug.Log($"KB03 GOAL {playCall} bonus={planReward} PA={m.PA}");
    }
    void TeamTalk(){
        Box(0,-edge,540,960+edge*2,Parchment);
        float top=Min(139,118+topPad*.82f);
        float h=Clamp(378-top,218,291);
        float show=EaseOut(0,.37f,age);
        float offset=24*(1-show);
        var art=Tex("Wind/Sideline");
        float vr=art.width/(float)art.height;
        float aspect=540/h;
        float cropX=Min(1,aspect/vr)*(.94f+show*.06f);
        float cropY=Min(1,vr/aspect)*(.94f+show*.06f);
        GUI.color=Wh;
        GUI.DrawTextureWithTexCoords(new Rect(0,top+offset,540,h),art,
            new Rect((1-cropX)*.5f,(1-cropY)*.5f,cropX,cropY));
        Box(0,top+h+offset,540,5,Swirl);
        Fill(new Rect(-15,top+h+offset-53,169,43),Indigo,12);
        RWText(HomeShort18+" 코치",75,top+h+offset-32,20,Swirl);
        Lead("작전 타임",24,topPad+53,30,Indigo,-1);
        RWText(m.Inning+"회 초    "+m.Away+"  :  "+m.Home,417,topPad+54,22,Indigo,1);
        PauseIcon();
        string line=(m.Hits>0?"좋은 킥이었어, ":m.AB==0?"잘 골라냈어, ":"지난 타석은 잊어, ")+PlayerName+(m.Hits>0?"!":".");
        RWText(line,33,417,19,DimType,-1);
        RWText("이번엔 어떻게 공략할까?",32,457,29,Indigo,-1);
        RWText("고른 효과는 이번 경기 끝까지 유지돼요",32,498,17,Lagoon,-1);
        ChoiceRow(0,callY,Teal,"빈틈 공략","짧은 킥의 정타 여유 +16 ms","짧은 킥으로 안타를 치면 경험치 +20");
        ChoiceRow(1,callY+157,Gold,"담장 도전","긴 킥의 최대 비거리 +3 m","홈런을 치면 경험치 +30");
        RWText("경기가 끝나면 성공 보너스를 한 번 받아요",270,Bottom-57,17,DimType);
    }
    void ChoiceRow(int index,float y,Color c,string title,string perk,string mission){
        float left=(1-EaseOut(.08f+.06f*index,.32f+.06f*index,age))*120;
        var r=Face(270,y,504,136);
        y+=Lift(r);
        Fill(Face(270+left,y,504,136),IsOver(r)?Harbour:Indigo,13);
        Fill(Face(80+left,y,100,114),c,10);
        // Original ball trails distinguish flat placement from a lofted drive.
        Vector2 origin=new Vector2(58+left,y+23);
        Vector2 dest=new Vector2(index==0?91:102,y-(index==0?0:31));
        dest.x+=left;
        Vector2 prev=origin;
        for(int j=1;j<=13;j++){
            float f=j/13f;
            Vector2 p=Vector2.Lerp(origin,dest,f);
            p.y-=Abs(Sin(f*PI*(index==0?2:1)))*(index==0?6:15);
            Bar(prev,p,4,Ink);prev=p;
        }
        Ball(dest.x,dest.y,36,clock*69);
        RWText(title,left+149,y-35,25,c,-1);
        RWText(perk,left+149,y+1,19,Wh,-1);
        RWText(mission,left+149,y+34,17,Pale,-1);
        Stamp(Mark13.Right,left+483,y-15,25,c);
    }
    void CallMarker(){
        if(!(phase==Phase.Ready||phase==Phase.Roll))return;
        float y=topPad+169;
        // A called placement remains available, but a charge can be used
        // for a completely different stroke. Show only the relevant perk.
        if(focused){
            string effect=TargetLow?(quickTouch>0?"짧게 +16 ms":"감속 중"):
                longKick>0?"최대 +7 m":"최대 +4 m";
            Tape(110,y,194,36,Gold);
            Text("집중 킥   "+effect,110,y-1,16,Ink);
            return;
        }
        if(!planOn||planComplete)return;
        Color accent=playCall==Call.Place?Teal:Gold;
        Tape(110,y,194,35,Ink);
        Text(PlanName+(planComplete?"    성공":playCall==Call.Place?"    +16 ms":"    +3 m"),110,y-1,17,accent);
    }
    void CallMet(){
        if(!justMet||practice||clutch)return;
        float y=TrackingField?topPad+109:Min(202,topPad+179);
        if(m.LastRuns>0)y+=47;
        if(HomeScene21){if(age<FinalHome21+.21f)return;y=topPad+103;}
        float x=146-312*(1-EaseOut(.12f,.33f,age));
        Tape(x,y,267,38,Teal);
        Text("작전 성공    경험치 +"+planReward,x,y-1,18,Ink);
    }
}
}
