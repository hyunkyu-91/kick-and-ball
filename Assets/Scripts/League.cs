using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
public sealed partial class Game {
    static readonly string[] Titles={"","첫 안타","틈새 사냥꾼","해결사","홈런왕"};
    string Conditions(int i){
        if(i==3)return "정규 타점   "+book.rbis+" / "+RecordBook.RbiTarget;
        if(i==4)return "정규 홈런   "+book.homers+" / "+RecordBook.HomeRunTarget;
        return i==1?"첫 안타 기록":"짧은 킥으로 안타";
    }
    static readonly string[] Perks={"","정타 여유 +8 ms","짧은 킥 정타 여유 +24 ms","득점권 장타 +5 m","장타 +3 m"};
    string BadgeNeed(int i)=>Conditions(i)+"   ·   "+Perks[i];
    static readonly string[] Missions={"","한 점을 부탁해","역전의 틈","마지막 한 방"};
    static readonly string[] Orders={"","3루 주자를 홈으로","두 주자를 한 번에","만루 홈런을 노려라"};
    static readonly string[] Reports={"","안타 한 번이면 앞섭니다","2루타면 역전","홈런만이 역전"};
    static readonly Color Deep=new Color32(14,41,67,255),Navy=new Color32(22,59,91,255),Cyan=new Color32(45,205,249,255);
    void Arrow(float x,float y,float size,Color c,bool left=false){
        float d=left?-1:1;
        Bar(new Vector2(x-size*d,y-size),new Vector2(x,y),4,c);
        Bar(new Vector2(x-size*d,y+size),new Vector2(x,y),4,c);
    }
    void ReturnArrow(string name){
        float y=topPad+53;
        Center("Spot",55,y,61,61,Blue);
        Arrow(49,y,12,Teal,true);Box(49,y-2,21,4,Teal);
        Text(name,107,y-2,30,Wh,-1,true);
    }
    void Badge(int number,float x,float y,float size,bool on){
        var dim=A(Pale,.32f);
        Center("Badge"+number,x,y,size,size,on?Color.white:dim);
    }
    void Stripe(float y,float w,float h,Color ink){
        for(int i=0;i<4;i++){
            float x=495-i*w*.32f;
            Bar(new Vector2(x-h*.56f,y+h*.5f),new Vector2(x,y-h*.5f),w*.18f,ink);
        }
    }
    void CrownButton(float x,float y,float w,float h,string s)=>SummerButton(x,y,w,h,s,2);
    void VsPaper(float y,float h){
        float open=EaseOut(0,.29f,age);
        float slant=1-open;
        Box(0,y-4,540,h+8,Teal);
        GUI.color=Color.white;
        if(HasHero){
            var heroSide=hero.Draw(33,player,-1,SeasideActor.Pose.Resolve,.44f,-38,.295f,1.556f,512,true);
            var foeSide=hero.Draw(34,Rival(0),0,SeasideActor.Pose.Resolve,.29f,33,.295f,1.556f,512,true);
            Box(0,y,270,h,Lagoon);Box(270,y,270,h,Flare);
            float span=h/318;
            GUI.color=Color.white;
            GUI.DrawTextureWithTexCoords(new Rect(0,y,270,h),heroSide,new Rect(.06f-.04f*slant,.526f-span*.5f,.85f,span));
            GUI.DrawTextureWithTexCoords(new Rect(270,y,270,h),foeSide,new Rect(.09f+.04f*slant,.526f-span*.5f,.85f,span));
            Box(267,y,6,h,Indigo);
            Stamp(Mark13.Flash,270,y+.53f*h,59,Foil);
        }else Img("Duel",0,y,540,h);
        if(slant>0)Box(0,y,540,h,A(Wh,.25f*slant));
    }
    void Rallies(){
        Box(0,-edge,W,H+edge*2,A(Deep,.94f));
        EventHeading("9회 승부처",105,"2사  ·  한 타석");
        float bannerStart=Min(175,112+topPad*.74f);
        VsPaper(bannerStart,Max(144,319-bannerStart));
        Tape(270,319,384,48,Gold);
        Text(book.Bank+book.touch+book.force>=12?"한 타석으로 승부를 뒤집어라":"첫 성공마다 훈련 기회 +1",270,319,22,Ink);
        for(int i=1;i<=3;i++){
            int y=435+(i-1)*140;
            bool cleared=(book.cleared&(1<<(i-1)))!=0;
            bool focus=pressed&&Abs(y-at.y)<62;
            var accent=i==1?Teal:i==2?Cyan:Gold;
            float x=Round(22*(1-EaseOut(i*.045f,.28f+i*.045f,age)));
            Tape(270+x,y+6,510,120,Deep);
            Tape(270+x,y,510,120,focus?Blue:Navy);
            Tape(79+x,y,116,120,accent);
            Text("0"+i,78+x,y-13,38,Ink);
            Text(cleared?"성공":"도전",72+x,y+25,17,Ink);
            Text(Missions[i],145+x,y-28,26,Wh,-1);
            Text(Orders[i],145+x,y+10,20,Pale,-1);
            Text(i==1?"동점   2 : 2":i==2?"1점 차   1 : 2":"3점 차   2 : 5",145+x,y+37,17,accent,-1);
            Diamond(410+x,y-4,i==1?4:i==2?6:7,1.08f);
            Arrow(476+x,y,10,accent);
        }
        CleanButton(Face(270,Bottom-58,318,60),"선수 홈",false);
    }
    void Diamond(float x,float y,int mask,float size){
        for(int i=0;i<3;i++){
            float xx=x+(1-i)*22*size,yy=y+(i==1?-11:10)*size;
            Center("Base",xx,yy,29*size,29*size,(mask&(1<<i))!=0?Gold:Ice);
            Center("Base",xx,yy,21*size,21*size,(mask&(1<<i))!=0?Gold:Indigo);
        }
    }
    void RewardLine(float y){
        if(newTitles==0){
            Text(earned>0?"개인 훈련 기회 +1":clutch?"다른 승부처에도 도전해 보세요":"새 타석을 준비하세요",270,y,22,earned>0?Gold:Pale);
            return;
        }
        int n=0;
        for(int i=1;i<=4;i++)if((newTitles&(1<<(i-1)))!=0)n++;
        float width=earned>0?166:78;
        float from=270-(n*51+width)*.5f;
        Text(earned>0?"훈련 +1   새 칭호":"새 칭호",from,y,20,Gold,-1);
        for(int i=1;i<=4;i++)if((newTitles&(1<<(i-1)))!=0){
            Badge(i,from+width+23,y,52,true);from+=51;
        }
    }
    void RallyResult(){
        Box(0,-edge,W,H+edge*2,A(Deep,.89f));ReturnArrow("승부처   0"+challenge);
        Text(Missions[challenge],507,topPad+53,18,Gold,1);
        float top=119+topPad*.77f;
        VsPaper(top,Min(226,329-top));
        Tape(270,337,478,85,clutchPass?Gold:Blue);
        Text(clutchPass?(challenge==1?"한 점 앞섰다!":"역전 성공!"):m.Away==m.Home&&m.LastRuns>0?"동점! 한 점 더":"다시 한 번!",270,335,38,clutchPass?Ink:Wh);
        Center("Mint",110,434,72,64);Center("Bolt",430,434,69,63);
        Text(m.Away+"   :   "+m.Home,270,434,53,Wh);
        Text(Name(result)+"   ·   "+m.RBI+"타점"+(kick.distance>0?"   ·   "+Metres(kick.distance)+" m":""),270,512,25,Wh);
        if(clutchPass){
            Text(firstClear?"첫 성공":"도전 성공",270,569,20,Teal);
            RewardLine(619);
        }else{
            Text(m.Away==m.Home&&m.LastRuns>0?"역전까지 한 점이 부족해요":Orders[challenge],270,569,22,Gold);
            if(newTitles>0)RewardLine(619);
            else Text(challenge==1?"오른쪽으로 짧게 밀어 보세요":challenge==2?"왼쪽 빈 곳을 향해 길게 차세요":"금색 화살표 쪽으로 길고 빠르게",270,613,20,Pale);
        }
        Button(270,Bottom-218,409,71,"다시 도전");
        Button(151,Bottom-106,242,63,"다른 승부처",false);
        Button(400,Bottom-106,207,63,"선수 수첩",false);
    }
    void NoticeView(){
        float homeY=Bottom-(rwTraining?193:447);
        if(store.Locked&&phase==Phase.Title){
            Tape(270,homeY,450,39,Ink);Text("저장본 보호 중 · 진행 기록을 저장할 수 없습니다",270,homeY,17,Gold);
        }
        if(pendingSave&&clock>noticeUntil&&(phase==Phase.Title||phase==Phase.Final||phase==Phase.RallyResult)){
            float pendingY=phase==Phase.Title?homeY:Bottom-22;
            Tape(270,pendingY,430,31,Ink);
            Text(unwrittenFinal!=null?"결과 미저장   ·   게임을 닫지 마세요":"저장하지 못했어요   ·   다시 시도 중",270,pendingY-1,17,Gold);
        }
        if(message==""||clock>noticeUntil)return;
        float y=rwTraining?homeY:phase==Phase.Clubhouse?285:phase==Phase.Series?DeskImageEnd-38:phase==Phase.Title?homeY:Bottom-33;
        Tape(270,y,517,49,Ink);Text(message,270,y,message.Length>25?16:19,Gold);
    }
}
}
