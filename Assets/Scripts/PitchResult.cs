using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    int BoltIndex(int i){
        int id=ActingOrder21(i)-1;
        return Clamp(id,0,8);
    }
    string RedRunner(int i,int pose,bool idle){
        int id=BoltIndex(i);
        string k="D"+id+"_"+(idle?"idle":"run"+pose);
        return Fetch(k)?k:"D"+id+"_idle";
    }
    string RedSlide(int f){
        string k="D"+opponent+"_Slide"+f;
        return Fetch(k)?k:RedRunner(0,f%4,f>=3);
    }
    string PlateReason(){
        if(changeSides)return m.JustClean?"삼자범퇴":FinishedSpell?"등판 종료":"공수 교대";
        if(result==Result.Walk)return m.LastRuns>0?"밀어내기   ·   "+Crossers21():"볼 네 개   ·   1루 출루";
        if(result==Result.Foul)return m.Strikes==2?"2스트라이크":"파울";
        if(read.Live){
            if(m.LastRuns>0)return "+"+m.LastRuns+"점 허용";
            if(gotOut)return "아웃   "+m.Outs+" / 3";
            return "출루";
        }
        if(!read.swing)return delivery.Legal?"지켜본 공":"존 밖";
        if(!delivery.Legal)return "바깥 공에 헛발질";
        return Abs(delivery.bend)>.25f?"커브에 헛발질":read.lag>0?"한발 늦은 킥":"한발 빠른 킥";
    }
    void PitchCall(){
        int h=RoundToInt(Bottom-239);
        bool good=gotOut||result==Result.Strike;
        bool k=result==Result.Strikeout;
        var shade=good?Teal:result==Result.Foul?Gold:Peach;
        float show=EaseOut(0,.14f,age);
        string word=k?(read.swing?"헛발질 삼진":"지켜본 삼진"):result==Result.HomeRun?"홈런 허용":Name(result);
        float x=270-75*(1-show);
        Img("Fade",0,h-93,W,367+edge,Deep);
        Img("Fade",0,h-2,W,260+edge,Deep);
        if(k){StrikeoutCut(h,show);return;}
        if(HomeScene21){
            if(age<FinalHome21)return;
            Tape(270,h,321,54,Deep);
            Text(Shape(delivery)+"    "+RoundToInt(delivery.speed)+" km/h",270,h-1,23,Wh);
        }else if(read.Live&&Clean){
            Mark(Head(result),270,202-27*(1-show),365);
        }else {
            Tape(x,h,331,75,Deep);Tape(x+4,h-5,334,72,shade);
            Text(word,x+4,h-6,35,Ink);
        }
        if(!HomeScene21)Text(Shape(delivery)+"   "+RoundToInt(delivery.speed)+" km/h     "+PlateReason(),270,h+88,21,Wh,0,true);
        if(changeSides||m.Done){
            Box(90,h+120,360,2,A(Pale,.43f));
            Text(protect?"3 아웃":bullpen?"상대 타순을 처음부터 다시 시작합니다":m.Done?"경기 종료":FinishedSpell?"나머지는 팀에게 맡깁니다":"다음 수비는 2회 초",270,h+157,19,Teal);
        }else{
            int slot=m.Order;
            Text(changeBatter?"다음    "+slot+"번   "+batters[slot-1]:m.Balls+" 볼    "+m.Strikes+" 스트라이크",270,h+144,21,shade);
            if(age>.28f)Text("위로 밀어 다음 공",270,h+188,18,Wh);
        }
    }
    void PitchFinal(){
        if(!protect){ResultsBoard(true);return;}
        Surface(new Rect(0,-edge,W,H+2*edge),Stock.Dusk);
        bool ahead=m.Ours>m.Theirs;
        Text("1점 지키기    ·    연습",270,topPad+67,24,Teal);
        Text(ahead?"리드를 지켰습니다":m.Ours==m.Theirs?"동점 허용":"역전 허용",270,201,37,Wh);
        Center("Mint",96,323,80,70);Center("Bolt",444,323,71,69);
        Text(m.Ours.ToString(),195,323,72,Wh);
        Text("대",270,323,21,Gold);
        Text(m.Theirs.ToString(),345,323,72,Wh);
        PlayerText(PlayerNumber+"   "+PlayerName,55,423,PlayerName.Length>4?21:24,Wh,-1);
        Text(RoleName(m.Assignment)+"    "+Innings(m.Retired)+"이닝    "+m.Pitches+"구",485,423,20,Teal,1);
        Text(m.Ks+"삼진    "+m.Allowed+"피안타    "+m.Walked+"볼넷    "+m.Conceded+"실점",270,471,25,Wh);
        Text("오늘 최고 구속   "+maxPitch+" km/h",270,516,19,Pale);
        Box(50,544,440,2,Line);
        Text("정규전 기록은 그대로예요",270,627,20,Pale);
        Button(270,Bottom-177,417,75,"한 번 더");
        Button(270,Bottom-64,337,60,"첫 화면",false);
    }
}
}
