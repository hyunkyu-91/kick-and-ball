using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
public sealed partial class Game {
    // Match resolves the next half immediately. Present the play that just
    // finished until the board advances, including the third out and inning.
    float playClock;
    bool runnerScored;
    bool havePlay=>phase==Phase.Auto&&last.Length!=0;
    bool boardTop=>havePlay?m.LastTop:m.Top;
    int boardInning=>havePlay?m.LastInning:m.Inning;
    int AutoRuns=>havePlay?m.LastRuns:0;
    bool changeEnds=>havePlay&&m.LastOuts==2&&
        (autoResult==Result.Strikeout||autoResult==Result.GroundOut||autoResult==Result.FlyOut);
    int boardOuts=>changeEnds?3:m.Outs;
    bool scoredMe=>AutoRuns>0&&runnerScored;
    string swingLabel{
        get{
            if(AutoRuns==0)return "";
            if(m.Done&&!boardTop&&m.Home>m.Away)return "끝내기";
            int lead=boardTop?m.Away-m.Home:m.Home-m.Away;
            return lead==0?"동점":lead<0?"추격":lead<AutoRuns?"역전":lead==AutoRuns?"앞서갑니다":"추가 득점";
        }
    }
    string nextCall=>m.Done?"경기 종료":changeEnds?"공수 교대":m.Mine?PlayerName+(pitchMode?" 등판":" 타석"):
        m.PlayerBase!=0?PlayerName+"   "+(m.PlayerBase==1?1:m.PlayerBase==2?2:3)+"루 주자":
        boardTop!=pitchMode?"다음 타자   "+m.Order+"번":HomeShort18+" 수비 중";
    float BroadcastDuration(){
        if(AutoRuns>0){
            bool important=scoredMe||m.Done||Abs(m.Away-m.Home)<=AutoRuns;
            return important?(quick?.63f:1.18f):(quick?.33f:.86f);
        }
        // Let the play setting up a human appearance breathe for one beat.
        // At normal speed a runner reaching base gets more time than an out.
        // Skip-to-player still bypasses every intermediate hold.
        if(m.Done||m.Mine)return quick?.24f:.88f;
        if(changeEnds)return quick?.107f:.42f;
        bool reached=autoResult>=Result.Single&&autoResult<=Result.Walk;
        return quick?(reached?.10f:.066f):(reached?.31f:.21f);
    }
    // Artwork and content can be aligned independently. All actual numbers
    // and team marks are live; there is no score painted on the background.
    float panelLift=>Max(0,topPad)*.47f;
    const float BoardX=24,BoardY=175,BoardW=492,BoardH=408;
    void StadiumBoard(){
        float n=panelLift;
        const string key="Board";
        GUI.color=Color.white;
        const float sky=72, turf=814;
        float top=Min(edge,191);
        // Extend the full sky and the grass, and keep the display, flags,
        // stadium lights and spectators at their native proportions.
        GUI.DrawTextureWithTexCoords(new Rect(0,-top,W,top+sky+n),Tex(key),new Rect(0,1-sky/H,1,sky/H));
        GUI.DrawTextureWithTexCoords(new Rect(0,sky+n,W,turf-sky),Tex(key),new Rect(0,1-turf/H,1,(turf-sky)/H));
        GUI.DrawTextureWithTexCoords(new Rect(0,turf+n,W,H+edge-turf-n),Tex(key),new Rect(0,0,1,(H-turf)/H));
        Img("Fade",0,483+n,540,477+edge,Ink);
        Img("Fade",0,558+n,540,402+edge,Ink);
        var keep=GUI.matrix;
        GUI.matrix=keep*Matrix4x4.TRS(new Vector3(BoardX,BoardY+n,0),Quaternion.identity,
            new Vector3(BoardW/484f,BoardH/409f,1));
        ScoreDisplay();
        GUI.matrix=keep;
    }
    void ScoreDisplay(){
        var dark=new Color32(3,15,35,255);
        bool attack=boardTop;
        var theme=attack?awayInk:homeInk;
        Box(0,0,484,409,A(dark,.45f));
        // Keep the headline in player order between the field, board and
        // result. The inning-by-inning ledger below stays in batting order.
        bool ours=attack!=m.OnStaff;
        Color us=ScoreInk21(true),them=ScoreInk21(false);
        if(AutoRuns>0){
            float t=Clamp01((clock-playClock)/.38f);
            Box(ours?0:242,0,242,184,A(theme,.42f*(1-t)));
        }
        Box(0,0,242,5,us);Box(242,0,242,5,them);
        Box(240,50,4,71,Line);
        Center("Mint",63,83,84,76);Center("Bolt",420,83,78,76);
        Text(HomeName18,66,143,RookieLook?17:20,us);Text(AwayName18,419,143,RookieLook?17:20,them);
        Text(m.Ours.ToString(),168,85,m.Ours<100?78:53,AutoRuns>0&&ours?Gold:Wh);
        Text(m.Theirs.ToString(),315,85,m.Theirs<100?78:53,AutoRuns>0&&!ours?Gold:Wh);
        Box(0,179,484,60,Blue);
        Box(0,179,165,60,theme);
        Text(boardInning+"회"+(attack?"초":"말")+"  "+(ours?HomeShort18:AwayShort18)+" 공격",82,208,RookieLook?16:21,Ink);
        for(int i=0;i<3;i++){
            Center("Spot",253+i*23,210,20,20,Ink);
            Center("Spot",253+i*23,210,16,16,boardOuts>i?Red:Line);
        }
        Text("OUT",209,208,18,Pale);
        for(int i=0;i<3;i++){
            float x=407+(1-i)*25,y=i==1?197:219;
            bool here=(m.Bases&(1<<i))!=0;
            bool own=here&&m.PlayerBase==(1<<i);
            Center("Base",x,y,31,31,own?Wh:Pale);
            Center("Base",x,y,26,26,here?(own?Teal:Gold):Ink);
            if(own)Text(player.number.ToString(),x,y-1,player.number>9?13:15,Ink);
        }
        // Both the inning ribbon and the highlighted column describe the
        // same half. Don't light a zero in the next half before its turn.
        Text("회",45,264,19,Pale);
        Center(awayMark,45,315,45,39);Center(homeMark,45,369,42,40);
        for(int i=0;i<9;i++){
            float x=99+42.6f*i;
            bool current=i+1==boardInning;
            if(current){
                Box(x-19,243,38,157,Blue);
                Box(x-18,attack?338:392,36,4,theme);
            }
            Text((i+1).ToString(),x,264,19,current?Gold:Pale);
            int a=i>=boardInning?-1:m.AwayRuns[i];
            int b=i>=boardInning||current&&attack?-1:m.HomeRuns[i];
            Text(a<0?"–":a.ToString(),x,314,25,a>0?awayInk:a<0?Line:Wh);
            Text(b<0?m.Done&&i==8?"X":"–":b.ToString(),x,368,25,b>0?homeInk:b<0?Line:Wh);
        }
        Box(12,287,460,2,Line);Box(12,341,460,1,Line);
    }
    // One camera on the live infield, one ledger for this half only. Keep the
    // same plate, first, second and third locations as the ball-follow view.
    void RelayField21(Rect field){
        const float left=720,top=925,width=608,height=680;
        GUI.color=new Color(.84f,.92f,.88f);
        GUI.DrawTextureWithTexCoords(field,Tex("Field"),
            new Rect(left/2048f,1-(top+height)/2048f,width/2048f,height/2048f));
        bool ours=boardTop!=pitchMode;
        Vector2 Point(Vector2 p)=>new Vector2(field.x+(p.x-left)*field.width/width,
            field.y+(p.y-top)*field.height/height);
        void Tag(int order,bool mine,float x,float y){
            Fill(Face(x,y,38,19),mine?(Color)Teal:A(Carbon,.96f),9);
            RWText(mine?"#"+PlayerNumber:order+"번",x,y,15,mine?Indigo:Wh);
        }
        for(int bag=1;bag<=3;bag++){
            var foot=Point(path[bag]);
            int order=m.RunnerAt(bag);
            bool mine=order!=0&&m.PlayerBase==(1<<(bag-1));
            Center("Base",foot.x,foot.y,18,11,order==0?Milk:mine?Teal:Gold);
            if(order==0)continue;
            OffenseFigure21(order,ours,foot,bag==2?44:48,bag==3,false,clock);
            Tag(order,mine,foot.x,foot.y+13);
        }
        // A third out and the last play of the game have no waiting kicker.
        if(!changeEnds&&!m.Done&&AutoRuns==0){
            var plate=Point(Kick.Home);
            var foot=plate+new Vector2(-10,0);
            OffenseFigure21(m.Order,ours,foot,46,true,false,clock);
            Tag(m.Order,m.MyBat,plate.x+27,plate.y+1);
        }
    }
    void PlateLog21(Rect area){
        bool SameHalf(PlayMark21 mark)=>mark.Order!=0&&mark.Inning==boardInning&&mark.Top==boardTop;
        var theme=boardTop?awayInk:homeInk;
        if(!SameHalf(m.Recent21(0))){
            Center(AtRelief?homeMark:boardTop?awayMark:homeMark,area.center.x,area.center.y-29,50,48);
            RWText(AtRelief?RoleName(m.Assignment)+" 투수 등판":m.Done?"경기 종료":"선두 타자  "+m.Order+"번",
                area.center.x,area.center.y+25,23,Sail);
            return;
        }
        // Keep the result and order columns fixed when the feed rolls up.
        float h=area.height;
        for(int i=0;i<3;i++){
            var mark=m.Recent21(i);
            if(!SameHalf(mark))break;
            bool hot=i==0;
            float y=area.y+h*(hot?.20f:i==1?.55f:.84f);
            if(hot){
                Box(area.x,area.y,area.width,h*.39f,A(theme,.11f));
                Box(area.x,area.y,5,h*.39f,theme);
            }else if(i==2)Box(area.x+15,area.y+h*.69f,area.width-30,1,A(Ice,.22f));
            Lead(mark.Order+"번",area.x+37,y,hot?26:20,hot?theme:(Color)Ice);
            RWText(Name(mark.Result),area.x+75,y,hot?27:21,hot?Milk:Pale,-1);
            if(mark.Runs>0&&(!hot||AutoRuns==0))
                Lead("+"+mark.Runs+"점",area.xMax-14,y,hot?23:18,Gold,1);
        }
    }
    // The scoring order comes from the crossing list, not the kicker. Keep
    // every scorer in frame even when a four-run play is shown at 3x speed.
    void RunLine21(float y){
        int n=AutoRuns;
        bool ours=boardTop!=pitchMode;
        float t=Max(0,clock-playClock);
        float u=Clamp01(t/BroadcastDuration());
        string names="";
        for(int i=0;i<n;i++){
            int order=m.LastScorer(i);
            bool mine=scoredMe&&ours&&order==m.Personal21(0).Order;
            if(i>0)names+="·";
            names+=mine?(n<=2?PlayerName:"#"+PlayerNumber):order+"번";
            float x=140+(i-(n-1)*.5f)*51+7-14*Clamp01(u*1.27f-i*.08f);
            if(mine)Center("Spot",x,y,48,48,A(Teal,.32f));
            OffenseFigure21(order,ours,new Vector2(x,y+21),44,false,true,t+i*.091f);
        }
        Lead(swingLabel+"  +"+n+"점"+(m.Done?"   경기 종료":""),385,y-11,m.Done?19:23,Gold);
        RWText(names+" 홈인",385,y+12,n==4?16:18,scoredMe?Teal:Milk);
    }
    void NextLine21(float y){
        string main=nextCall,detail;
        if(AtRelief){
            main=PlayerName+"  등판 준비";
            detail=m.Ours==m.Theirs?"동점을 지켜라":m.Ours>m.Theirs?(m.Ours-m.Theirs)+"점 차 리드":"추가 실점을 막아라";
        }else if(m.Done)detail=m.HomeRuns[8]<0?"9회 말 생략":m.Ours==m.Theirs?"무승부":m.Ours>m.Theirs?"승리":"패배";
        else if(changeEnds)detail=m.Inning+"회 "+(m.Top?"초":"말")+"   "+(m.Top!=pitchMode?HomeShort18:AwayShort18)+" 공격";
        else if(m.PlayerBase>0||boardTop==pitchMode)detail="다음 타자  "+m.Order+"번";
        else {
            string state=m.Bases==7?"만루":m.Bases==0?"주자 없음":
                m.Bases==1?"1루":m.Bases==2?"2루":m.Bases==4?"3루":m.Bases==3?"1·2루":m.Bases==5?"1·3루":"2·3루";
            detail=(m.Outs==0?"무사":m.Outs+"사")+"  "+state;
        }
        string club=changeEnds&&!m.Done?(m.Top?awayMark:homeMark):pitchMode?homeMark:awayMark;
        Center(club,55,y,36,34);
        PlayerText(main,82,y,22,!m.Done&&!changeEnds&&(m.PlayerBase!=0||m.Mine)?Teal:Wh,-1);
        RWText(detail,499,y,19,changeEnds||m.Done?Gold:Ice,1);
    }
    void AutoView(){
        PauseIcon();
        // The scoreboard chrome extends below BoardH. Anchor the live strip
        // in the remaining safe space without shifting the controls.
        float start=BoardY+BoardH+panelLift+23;
        float room=AdvanceFace.yMin-start;
        float h=Clamp(room-73,139,182);
        float y=Round(start+(room-h-54)*.5f);
        Surface(new Rect(BoardX,y,BoardW,h+54),Stock.Dusk,9);
        RelayField21(new Rect(BoardX+2,y+2,228,h-4));
        PlateLog21(new Rect(BoardX+230,y,BoardW-230,h));
        Box(BoardX,y+h,BoardW,1.5f,A(Ice,.35f));
        if(AutoRuns>0)RunLine21(y+h+27);
        else NextLine21(y+h+27);
        if(AtRelief){
            DrawButton(ReliefFace,"바로 등판",2);return;
        }
        DrawButton(AdvanceFace,pitchMode?(FinishedSpell?"경기 결과":"내 등판까지"):"내 타석까지",1);
        DrawButton(SpeedFace,quick?"속도  3배":"속도  1배",0);
    }
}
}
