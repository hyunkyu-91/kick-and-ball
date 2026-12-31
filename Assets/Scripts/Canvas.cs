using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
public sealed partial class Game {
    readonly Dictionary<string, Texture2D> images=new Dictionary<string, Texture2D>();
    GUIStyle lettering;
    Font display,playerFont;
    static Color32 Ink=new Color32(21,43,71,255),Teal=new Color32(120,241,206,255),Gold=new Color32(255,212,109,255),
        Wh=new Color32(255,253,245,255),Red=new Color32(255,103,99,255),Pale=new Color32(194,215,228,255),
        Line=new Color32(71,100,126,255),Blue=new Color32(46,81,115,255);
    static Color A(Color a,float alpha){a.a=alpha;return a;}
    void InitView(){
        display=Resources.Load<Font>("ScoreType");
        playerFont=Resources.Load<Font>("Pretendard-ExtraBold");
        if(playerFont==null)playerFont=display;
        LoadIndex();
    }
    Texture Tex(string k,bool reflected=false){
        if(!player.StandardArt&&IndividualPainting(k))return PlayerPainting(k);
        if((!player.StandardArt||reflected)&&PlayerMotionData.Frames.TryGetValue(k,out var choices))
            return PlayerMotion(k,reflected,choices);
        if(Fetch(k))return images[k];
        if(qa)Debug.LogError("Missing graphic "+k);
        return Texture2D.whiteTexture;
    }
    void Img(string k,float x,float y,float w,float h,Color? c=null,bool reflected=false){
        GUI.color=c??Color.white;
        GUI.DrawTexture(new Rect(x,y,w,h),Tex(k,reflected));
    }
    void Center(string k,float x,float y,float w,float h,Color? c=null){
        if(k=="Mint"||k=="Bolt"){
            Stamp(k=="Mint"?Mark13.Wing:Mark13.Bolt,x,y,Max(w,h)*1.1f,c);
            return;
        }
        Img(k,x-w/2,y-h/2,w,h,c);
    }
    void Box(float x,float y,float w,float h,Color c){
        GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
    }
    void Pivot(Vector2 point,float angle,float sx=1,float sy=1){
        Vector3 v=point;
        GUI.matrix=GUI.matrix*Matrix4x4.TRS(v,Quaternion.Euler(0,0,angle),new Vector3(sx,sy,1))*Matrix4x4.Translate(-v);
    }
    void Bar(Vector2 a,Vector2 b,float width,Color c){
        var save=GUI.matrix;
        Pivot(a,Atan2(b.y-a.y,b.x-a.x)*Rad2Deg);
        Box(a.x,a.y-width*.5f,(b-a).magnitude,width,c);
        GUI.matrix=save;
    }
    void PlayerText(string s,float x,float y,float size,Color? color=null,int align=0,bool shade=false)=>
        Text(s,x,y,size,color,align,shade,playerFont);
    void Text(string s,float x,float y,float size,Color? color=null,int align=0,bool shade=false,Font custom=null){
        if(string.IsNullOrEmpty(s))return;
        if(lettering==null)lettering=new GUIStyle{font=display,clipping=TextClipping.Overflow,wordWrap=false,richText=false};
        lettering.font=custom!=null?custom:display;
        lettering.normal.textColor=Color.white;
        lettering.fontSize=RoundToInt(size);
        lettering.alignment=align<0?TextAnchor.MiddleLeft:align>0?TextAnchor.MiddleRight:TextAnchor.MiddleCenter;
        var rect=new Rect(Round(x-(align==0?380:align>0?760:0)),Round(y-47),760,94);
        if(shade){
            GUI.color=A(Ink,.95f);
            GUI.Label(new Rect(rect.x+1,rect.y+2,760,94),s,lettering);
        }
        GUI.color=color??Wh;
        GUI.Label(rect,s,lettering);
    }
    void Mark(string k,float x,float y,float width,float a=1){
        float s=1+.22f*Pow(1-Clamp01(age/.2f),2);
        Center(k,x,y,width*s,width*.328f*s,A(Color.white,a));
    }
    void Actor(string id,float x,float feet,float sz,bool left=false,float alpha=1){
        var save=GUI.matrix;
        if(left)Pivot(new Vector2(x,feet),0,-1,1);
        Img(id,x-sz/2,feet-sz*.969f,sz,sz,A(Color.white,alpha),left);GUI.matrix=save;
    }
    Material matchBall;
    void Ball(float x,float y,float d,float rot){
        if(matchBall==null){
            var shader=Resources.Load<Shader>("Wind/MatchBall");
            if(shader!=null&&shader.isSupported)
                matchBall=new Material(shader){name="Wingball",hideFlags=HideFlags.DontSave};
        }
        if(matchBall==null){Center("Ball",x,y,d,d);return;}
        float spin=rot*Deg2Rad;
        matchBall.SetVector("_Turn",new Vector4(spin,.345f+.25f*Sin(.81f*spin),InverseLerp(17,61,d),0));
        GUI.color=Color.white;
        Graphics.DrawTexture(Face(x,y,d,d),Texture2D.whiteTexture,matchBall);
    }
    static readonly Color Paper=new Color32(255,252,236,255),MutedInk=new Color32(63,94,118,255),
        Seam=new Color32(194,210,204,255),Peach=new Color32(255,186,71,255),
        Pine=new Color32(11,83,83,255),Sea=new Color32(6,117,108,255);
    void SoftBox(float x,float y,float w,float h,float radius,Color color){
        GUI.color=Color.white;
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,Min(radius,Min(h/2,w/2)));
    }
    void Tape(float x,float y,float w,float h,Color color){
        SoftBox(x-w/2,y-h/2,w,h,Min(h*.21f,13),color);
    }
    void SummerButton(float x,float y,float w,float h,string label,int style){
        DrawButton(Face(x,y,w,h),label,style);
    }
    void DrawButton(Rect face,string label,int style){
        if(style>0)SunButton(face,label);
        else CleanButton(face,label,true);
    }
    void Button(float x,float y,float w,float h,string s,bool main=true)=>SummerButton(x,y,w,h,s,main?1:0);
    void PauseIcon(bool sound=false){
        float x=483,y=53+topPad;
        var icon=Face(x,y,61,61);
        Fill(Move(icon,0,3),A(Indigo,.32f),31);
        Fill(icon,IsOver(icon)?Lagoon:Indigo,31);
        if(!sound)Stamp(Mark13.Pause,x,y,33,Milk);
        else{
            Box(x-15,y-5,10,10,Wh);
            for(int i=0;i<8;i++)Box(x-11+i,y-5-i,2,10+2*i,Wh);
            if(muted){Bar(new Vector2(x+3,y-6),new Vector2(x+15,y+6),3,Red);Bar(new Vector2(x+3,y+6),new Vector2(x+15,y-6),3,Red);}
            else for(int i=0;i<3;i++)Box(x+1+6*i,y-4-i*4,3,8+8*i,Teal);
        }
    }
    void LiveBoard(float y){
        if(m==null)return;
        bool ends=LastOut21;
        int inning=ends?m.LastInning:m.Inning;
        bool top=ends?m.LastTop:m.Top;
        if(TrackingField){InPlayBoard(y,inning,top);return;}
        // A single live panel in broadcast order, plus a detached count strip.
        // Team, score and occupied bases stay fixed when possession changes.
        var liveScore=LiveNumbers21();
        var plate=new Rect(15,y,299,108);
        float x=plate.x;
        Fill(Move(plate,0,3),A(Indigo,.27f),9);
        Fill(plate,Indigo,9);
        Fill(new Rect(x,y,205,75),Milk,8);
        Box(x+196,y,9,75,Milk);
        Box(x,y+67,201,8,Milk);
        Box(x+35,y+37,157,1,PrintLine);
        void Team(bool own,float line){
            bool live=(top!=pitchMode)==own;
            var badge=own?Mark13.Wing:Mark13.Bolt;
            if(live)Fill(new Rect(x+4,line-12,4,24),HomeClub18>=0?RookieClubs.Main(own?HomeClub18:AwayClub18):own?Lagoon:Flare,2);
            Stamp(badge,x+30,line,37);
            RWText(own?HomeName18:AwayName18,x+53,line,RookieLook?16:18,live?Indigo:DimType,-1);
            int score=own?liveScore.ours:liveScore.theirs;
            Lead(score.ToString(),x+174,line,score<100?27:21,Indigo);
        }
        Team(true,y+18.7f);Team(false,y+56);
        RWText(inning+"회 "+(top?"초":"말"),x+252,y+16,19,Sail);
        if(pitchMode&&liveScore.bags!=0&&!ends&&phase==Phase.Ready){
            // First base is behind the pitcher on his left. Use the standard
            // scorebook orientation on the HUD rather than a fake on-field view.
            for(int i=1;i<=3;i++){
                float cx=x+252+(2-i)*26,cy=y+(i==2?39:60);
                int order=m.RunnerAt(i);
                if(order==0){
                    Center("Base",cx,cy,21,21,Ice);
                    Center("Base",cx,cy,15,15,Indigo);
                }else{
                    Center("Base",cx,cy,30,30,Gold);
                    Lead(order.ToString(),cx,cy,15,Indigo);
                }
            }
        }else Diamond(x+252,y+51,liveScore.bags,.83f);
        Box(x+216,y+75,70,1,Line);
        void Count(string key,int value,int slots,float left,Color tint){
            Lead(key,left,y+91,16,Sail);
            for(int i=0;i<slots;i++)
                Fill(Face(left+21+18*i,y+92,12,12),i<value?tint:Line,6);
        }
        Count("B",ends?0:m.Balls,3,x+25,Swirl);
        Count("S",ends?0:m.Strikes,2,x+130,Gold);
        Count("O",liveScore.outs,3,x+218,Red);
        if(clutch&&phase!=Phase.Recap){
            Fill(Face(164,y+134,298,36),Indigo,7);
            RWText("승부처  0"+challenge+"    "+(challenge==1?"리드 1점":challenge==2?"역전 2점":"역전 4점"),164,y+134,17,Gold);
        }
    }
    void PracticeBoard(float y){
        var r=new Rect(16,y,293,91);
        Fill(r,Indigo,10);
        Fill(new Rect(r.x,r.y,293,48),Parchment,9);Box(r.x,r.y+35,293,13,Parchment);
        RWText(PracticeName,33,y+24,20,Indigo,-1);
        Lead("Lv. "+Level,161,y+24,20,Lagoon);
        RWText("전환",252,y+24,17,Indigo);Stamp(Mark13.Right,286,y+24,20,Lagoon);
        RWText(course?"코스 도전":revisiting?"지난 타석":"자유 연습",34,y+69,17,SkyMint,-1);
        RWText("시도 "+trial+"    홈런 "+trialHR,288,y+69,17,Milk,1);
        if(course)LessonLabel(y+135);
        else if(phase==Phase.Ready&&revisiting){
            CleanButton(Face(151,y+135,270,55),"결산으로 돌아가기",true);
        }else if(phase==Phase.Ready){
            Fill(Face(151,y+135,270,55),Indigo,9);
            Text(drill==0?"직구":drill==1?"오른쪽 커브":"왼쪽 커브",102,y+135,19,Wh);
            Text("변경",224,y+134,18,Teal);Arrow(260,y+135,6,Teal);
        }
    }
    void HUD(){
        if(derby){DriveHUD();return;}
        if(practice&&!pitchMode)PracticeBoard(topPad+17);
        else LiveBoard(topPad+17);
        PauseIcon();
    }
    void LineScore(float y){
        // Scoreboard and earnings occupy a single interchangeable window.
        var r=ScorePanel;
        Fill(Move(r,0,4),A(Carbon,.66f),15);
        Surface(r,Stock.Dusk,15);
        Text("회",55,y-44,17,Ice);
        Center(awayMark,55,y-3,34,31);
        Center(homeMark,55,y+40,34,31);
        Box(441,y-57,2,114,Line);
        for(int i=0;i<9;i++){
            float x=99+38*i;
            Text((i+1).ToString(),x,y-44,17,Ice);
            int a=m.AwayRuns[i],b=m.HomeRuns[i];
            if(a>0)Fill(Face(x,y-2,32,32),A(awayInk,.15f),6);
            if(b>0)Fill(Face(x,y+40,32,32),A(homeInk,.15f),6);
            Text(a<0?"–":a.ToString(),x,y-3,a<10?22:18,a>0?awayInk:Ice);
            Text(b<0?m.Done&&i==8?"X":"–":b.ToString(),x,y+39,b<10?22:18,b>0?homeInk:Ice);
        }
        Box(34,y-25,472,1,Line);Box(34,y+18,472,1,A(Line,.67f));
        Text("R",481,y-44,18,Gold);
        Text(m.Away.ToString(),481,y-3,m.Away<100?29:22,m.Away>m.Home?Gold:Milk);
        Text(m.Home.ToString(),481,y+39,m.Home<100?29:22,m.Home>m.Away?Gold:Milk);
    }
    void OnGUI(){
        if(releaseKeyboard)DropSigningFocus();
        if(Event.current.type!=EventType.Repaint){
            if(Editing&&(!Story18||ShowName18)){
                var before=GUI.matrix;
                GUI.matrix=Matrix4x4.TRS(new Vector3(dx,dy,0),Quaternion.identity,Vector3.one*scale);
#if UNITY_EDITOR
                if(qa)FieldEventQA();else SigningFields();
#else
                SigningFields();
#endif
                GUI.matrix=before;
            }
            return;
        }
#if UNITY_EDITOR
        if(qa&&proofPage>=0){DrawProof();return;}
#endif
        GUI.depth=0;GUI.matrix=Matrix4x4.TRS(new Vector3(dx,dy,0),Quaternion.identity,Vector3.one*scale);
        if(Screen.width*16>Screen.height*9)Box(-dx/scale,0,W+2*dx/scale,H,Ink);
        if(edge>0)Box(0,-edge,W,H+2*edge,Ink);
        if(Story18)Paint18();
        else if(rwTraining)SeasideTraining();
        else if(phase==Phase.Title)SeasideHome();
        else if(Editing)DrawSigning();
        else if(phase==Phase.Series)SeasonDesk();
        else if(phase==Phase.Staff)StaffRoom();
        else if(pitchMode&&phase!=Phase.Auto&&phase!=Phase.Clubhouse)MoundView();
        else {
        if(phase==Phase.Auto)StadiumBoard();
        else if(phase==Phase.Field ||phase==Phase.Recap&&kick.distance>0&&!kick.Homer)Field();
        else Park();
        if(!IsHomer&&!offerCall&&phase>=Phase.Ready&&phase<Phase.Recap)HUD();
        switch(phase){
            case Phase.Auto:AutoView();break;
            case Phase.Ready:case Phase.Roll:if(offerCall)TeamTalk();else{BatView();CallMarker();}break;
            case Phase.Recap:Recap();HUD();RunStamp();CallMet();break;
            case Phase.Final:Final();break;
            case Phase.Rallies:Rallies();break;
            case Phase.RallyResult:RallyResult();break;
            case Phase.Clubhouse:Clubhouse();break;
            case Phase.DriveHub:DriveCard();break;
        }
        }
        if(AccessSlots18&&!Story18&&!rwTraining&&!HasResume&&phase==Phase.Title)DrawSwitcher18();
        if(gallery18)Files18();
        if(!IsHomer&&!Editing)NoticeView();
        var layout=GUI.matrix;
        GUI.matrix=Matrix4x4.identity;
        // A transformed kick sprite can cross the nominal IMGUI clip on tablet.
        // Close the playfield in physical pixels, then paint the page edge to edge.
        if(dx>.01f)Box(0,0,Ceil(dx),Screen.height,Ink);
        float right=Screen.width-W*scale-dx;
        if(right>.01f)Box(Screen.width-Ceil(right),0,Ceil(right),Screen.height,Ink);
        if(IsHomer)DrawComic();
        if(paused){GUI.matrix=layout;PauseView();}
        GUI.color=Color.white;GUI.matrix=Matrix4x4.identity;
    }
    void PauseView(){
        Box(-dx/scale,-edge,W+2*dx/scale,H+edge*2,A(Carbon,.81f));
        var sheet=new Rect(33,217,474,545);
        Fill(Move(sheet,0,7),A(Carbon,.8f),22);
        Surface(sheet,Stock.Paper,22);
        Surface(new Rect(33,217,474,100),Stock.Night,22);
        Box(33,289,474,28,Ocean);
        Box(33,314,474,5,Lagoon);
        Pictogram(Symbol.Plan,104,265,85);
        FastText("작전 타임",164,264,34,Milk,false,-1);
        if(MouseHints)KeyCap("ESC",439,264,68,Milk,Ocean);
        string state=PauseCheckpoint();
        Text(state,270,345,state.Length>=24?16:18,lostCheckpoint&&CanJournal?Plum:MutedInk);
        var audio=PauseAudio;
        Fill(audio,IsOver(audio)?Seam:A(Seam,.44f),13);
        Text("효과음",87,audio.center.y-1,22,Ocean,-1);
        Text(muted?"꺼짐":"켜짐",354,401,20,muted?MutedInk:Pine,1);
        SoftBox(373,382,86,40,20,muted?Line:Sea);
        Center("Spot",muted?394:438,402,31,31,Milk);
        if(MouseHints){
            Text(pitchMode?"투구":"킥",87,481,23,Ocean,-1);
            Text(pitchMode?"공을 위로 드래그하고 놓기":"공이 원에 닿을 때 놓기",451,482,19,Pine,1);
        }else{
            Text("휴대폰 진동",87,481,22,Ocean,-1);
#if UNITY_ANDROID && !UNITY_EDITOR
            Text(feedback?"켜짐":"꺼짐",451,481,19,Pine,1);
#else
            Text("안드로이드 전용",451,481,18,MutedInk,1);
#endif
        }
        for(int i=0;i<34;i++)Box(51+13*i,530,7,2,Seam);
        Center("Spot",33,531,19,19,Carbon);Center("Spot",507,531,19,19,Carbon);
        DrawButton(PauseResume,"계속하기",2);
        DrawButton(PauseBack,revisiting?"결산으로":"첫 화면",0);
    }
    void Final(){
        ResultsBoard(false);
    }
}
}
