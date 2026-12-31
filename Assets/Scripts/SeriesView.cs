using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // The photo and text grow into the extra height on tall screens. Buttons
    // and their hit areas stay together on the bottom safe edge.
    float DeskImageEnd=>topPad+362+Clamp((Bottom-topPad-920)*.30f,0,75);
    float DeskTop=>DeskImageEnd+99;
    float DeskDepth=>Bottom-130-DeskTop;
    float DeskAt(float fraction)=>DeskTop+DeskDepth*fraction;
    float PickCentre(int option)=>DeskAt(option==1?.34f:.70f);
    float PickDepth=>Min(139,DeskDepth*.327f);
    Rect DeskTrain=>Face(450,topPad+47,147,58);
    bool CanStudy=>card.Exists&&book.Bank>0&&!WorkoutMax;
    void SeriesTap(Vector2 pos,Vector2 first){
        bool Hit(float x,float y,float w,float h){
            var r=new Rect(x-w*.5f,y-h*.5f,w,h);
            return r.Contains(first)&&r.Contains(pos);
        }
        if(Hit(52,topPad+52,103,93)){BackToTitle();return;}
        if(age<.19f)return;
        if(CanStudy&&DeskTrain.Contains(pos)&&DeskTrain.Contains(first)){OpenTraining();return;}
        if(Hit(120,Bottom-73,207,96)){PlayerPage();return;}
        if(Hit(376,Bottom-73,290,96)){LaunchFixture();return;}
        if(card.played!=2)return;
        for(int i=1;i<=2;++i)
            if(Hit(270,PickCentre(i),493,PickDepth)){CoachPick(i);return;}
    }
    void ShowPlanAtPlate(bool inFlight){
        if(!EarlyHeat&&!LateBend)return;
        float y=topPad+217;
        bool heat=EarlyHeat;
        int cap=RoundToInt(Delivery.Ceiling(level,book.force)+VelocityBonus+(heat?2:0));
        Fill(Face(95,y+14,161,57),A(Deep,.96f),8);
        Text(heat?"초구 강화":"커브 강화",95,y+3,16,Gold);
        Text(heat?"최고 "+cap+" km/h":"회전 +5%",95,y+24,16,Wh);
    }
    void SeasonDesk(){
        Box(0,-edge,W,H+2*edge,Deep);
        bool done=card.Complete;
        bool finalPick=card.played==2;
        var key=done?"Wind/Gallery":"Wind/Sideline";
        float end=DeskImageEnd;
        float startY=topPad+96,h=end-startY;
        var photo=Tex(key);
        float ar=540f/h*photo.height/photo.width;
        float gain=.967f+.033f*EaseOut(0,.57f,age);
        float w=Min(1,ar)*gain,ht=Min(1,1/ar)*gain;
        GUI.color=Wh;
        GUI.DrawTextureWithTexCoords(new Rect(0,startY,W,h),photo,new Rect((1-w)*.5f,(1-ht)*.56f,w,ht));
        EventHeading(done?"스카우트 평가":finalPick?"작전 회의":HomeShort18+" 3연전",96,CanStudy?"":PositionOf(card));
        if(CanStudy){
            var r=Move(DeskTrain,0,Lift(DeskTrain));
            Fill(r,IsOver(DeskTrain)?Indigo:Lagoon,14);
            Stamp(Mark13.Flash,r.x+21,r.center.y,26,Gold);
            RWText("훈련 "+book.Bank+"회",r.center.x+8,r.center.y,19,Sail);
        }
        if(done)Poster(48,player,new Rect(202,startY,368,h),23,true);
        Img("Fade",0,end-132,W,132,Deep);
        Img("Fade",0,end-92,W,92,Deep);
        string line=done?"세 경기 내내 지켜봤어요.":finalPick?"마지막 경기, 뭘 더 살려 볼까?":
            card.played==0?PlayerName+", 네 장기를 보여 줘.":FirstReply();
        PlayerText(line,28,end-37,24,Wh,-1,true);
        SeasonStrip(end);
        if(done)WriteReport();
        else if(finalPick)PickPage();
        else OpeningNote();
        string btn=done?"다음 3연전 면담":(card.played+1)+"차전 출전";
        bool blocked=finalPick&&card.choice==0;
        string bookText="선수 기록";
        CleanButton(Face(121,Bottom-74,194,75),bookText,true);
        if(blocked){
            SoftBox(232,Bottom-112,285,76,15,Navy);
            Text("작전을 골라 주세요",374,Bottom-75,21,Pale);
        }else SunButton(Face(374,Bottom-74,283,75),btn);
    }
    string FirstReply(){
        if(!card.Pitching)
            return card.Homers>0?"그 홈런, 타이밍 좋았어!":card.Reached>0?"좋은 출루였어. 한 번 더 가자!":"이번엔 빈 곳을 먼저 찾아봐.";
        return card.Runs==0?"한 점도 안 내줬어. 잘했어!":card.Strikeouts>0?"삼진 잡은 코스, 기억하지?":"이번엔 공의 빠르기를 바꿔 봐.";
    }
    void SeasonStrip(float top){
        Box(0,top,W,92,Paper);
        Box(0,top+92,W,4,Navy);
        for(int i=0;i<3;i++){
            float x=90+i*180;
            bool past=i<card.played,next=i==card.played;
            SeriesLine line=card.Line(i);
            if(i>0)for(int j=0;j<7;j++)Box(x-90,top+7+12*j,2,6,Seam);
            if(next)Box(x-67,top+87,134,5,Sea);
            Text((i+1)+"차전",x,top+22,17,next?Pine:MutedInk);
            if(past){
                string verdict=line.Result>0?"승":line.Result<0?"패":"무";
                var color=line.Result>0?Pine:line.Result<0?new Color32(178,52,44,255):MutedInk;
                int large=line.ours>=100||line.theirs>=100?19:24;
                Text(verdict+"   "+line.ours+" : "+line.theirs,x,top+58,large,color);
            }else if(next){
                Ball(x-34,top+57,31,20+Sin(clock*4)*16);
                Text("준비",x+18,top+57,23,Pine);
            }else Text("예정",x,top+58,21,MutedInk);
        }
    }
    void OpeningNote(){
        bool opening=card.played==0;
        string line=card.ScoutGoal;
        if(opening){
            Text("세 경기 동안 맡을 역할",270,DeskAt(.10f),21,Pale);
            Text(PositionOf(card),270,DeskAt(.27f),36,Wh);
            Text(card.Pitching?Assigned(card.duty)+" 초 수비만 직접 투구":"내 타석에서만 직접 킥",270,DeskAt(.42f),20,Teal);
        }else{
            PlayerText(PlayerName+"의 첫 경기",270,DeskAt(.10f),21,Pale);
            Text(card.Report,270,DeskAt(.27f),29,Wh);
            string plus=CanStudy?"훈련 후에 2차전으로 바로 돌아와요":"다음 경기에도 획득한 능력은 유지돼요";
            Text(plus,270,DeskAt(.42f),19,Teal);
        }
        Box(39,DeskAt(.53f),462,2,Line);
        Text("스카우트 관심 조건",270,DeskAt(.64f),19,Gold);
        Text(line,270,DeskAt(.775f),24,Wh);
        Text(opening?"단판과 연습은 3연전에 포함되지 않아요":"2차전이 끝나면 마지막 작전을 골라요",270,DeskAt(.924f),18,Pale);
    }
    string PickName(bool arm,int n)=>arm?(n==1?"휘어지는 커브":"초구 승부"):(n==1?"빈틈 공략":"담장 도전");
    string PickValue(bool arm,int n)=>arm?(n==1?"커브 회전 +5%":"타자마다 초구 최고 구속 +2 km/h"):
        n==1?"짧은 킥 정타 여유 +16 ms":"긴 킥 최대 비거리 +3 m";
    void PickPage(){
        Text("3차전 한정",30,DeskAt(.071f),21,Gold,-1);
        Text(card.Pitching?"첫 타자부터 적용":"성공 보상은 경기당 한 번",510,DeskAt(.071f),18,Pale,1);
        for(int n=1;n<=2;n++){
            float y=PickCentre(n),h=PickDepth;
            bool on=card.choice==n;
            var face=on?Paper:Navy;
            Color accent=on?Pine:(Color)(n==1?Teal:Gold);
            SoftBox(24,y-h*.5f,492,h,13,face);
            var mid=new Vector2(80,y);
            Vector2 Pt(float amount){
                var p=mid+new Vector2(56*(amount-.5f),26-52*amount);
                p.x-=(n==1&&card.Pitching?-1:1)*Sin(amount*PI)*(card.Pitching?n==1?21:0:n==1?1:14);
                if(!card.Pitching&&n==1)p.y=y+6-Abs(Sin(amount*PI*2))*8;
                return p;
            }
            Vector2 a=Pt(0);
            for(int j=1;j<=12;j++){Vector2 b=Pt(j/12f);Bar(a,b,4,accent);a=b;}
            float u=on?SmoothStep(0,1,Clamp01(Repeat(age*.75f,1)*1.36f)):1;
            Vector2 ball=Pt(u);
            Ball(ball.x,ball.y,36,u*260);
            Text(PickName(card.Pitching,n),134,y-18,25,on?Ink:Wh,-1);
            if(!card.Pitching)Text(n==1?"짧은 킥 안타  +20 XP":"홈런  +30 XP",447,y-18,18,on?Pine:Gold,1);
            Text(PickValue(card.Pitching,n),134,y+19,18,on?Pine:Pale,-1);
            Center("Spot",479,y-15,34,34,on?Sea:Line);
            if(on){
                Bar(new Vector2(470,y-15),new Vector2(477,y-8),4,Wh);
                Bar(new Vector2(477,y-8),new Vector2(488,y-22),4,Wh);
            }else Center("Spot",479,y-15,28,28,face);
        }
        Text(card.Pitching?(card.choice==0?"3차전에서 쓸 작전을 골라 주세요":"출전 전까지 바꿀 수 있어요"):(card.choice==0?"첫 타석부터 경기 끝까지 적용돼요":"첫 타석부터 적용   ·   출전 전까지 변경 가능"),270,DeskAt(.949f),18,Pale);
    }
    string PickSummary(){
        var entry=card.finale;
        if(entry.changed>0){
            if(card.choice==1)return "빈틈 공략으로 안타 성공";
            return "담장 도전    "+Metres(entry.before*.1f)+" → "+Metres(entry.after*.1f)+" m";
        }
        string label=PickName(card.Pitching,card.choice);
        if(!card.Pitching)return label+(card.choice==1?"   짧은 킥 접촉 ":"   긴 킥 페어 ")+entry.uses+"회";
        if(entry.uses==0)return card.choice==1?"휘어지는 커브    커브를 던지지 않았어요":"초구 승부    구속 보너스 사용 없음";
        return label+"    "+entry.uses+"구 적용";
    }
    void WriteReport(){
        Text(HomeName18+"     "+card.TeamRecord,30,DeskAt(.072f),19,Pale,-1);
        Text(card.Interest?"스카우트 관심":"관찰 중",510,DeskAt(.072f),22,card.Interest?Gold:Teal,1);
        Text(card.Report,270,DeskAt(.24f),30,Wh);
        Text(PickSummary(),270,DeskAt(.385f),19,Teal);
        Box(38,DeskAt(.49f),464,2,Line);
        Text(card.ScoutLine,270,DeskAt(.60f),19,Gold);
        Text(card.ScoutReason,270,DeskAt(.74f),19,Wh);
        Text(card.Pitching?"다음 면담에서 보직을 직접 골라요":"다음 면담에서 타순을 직접 골라요",270,DeskAt(.91f),18,Pale);
    }
}
}
