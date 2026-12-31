using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    float scoreOpened;
    string lastResultId;
    float ScoreAge=>Max(0,clock-scoreOpened);
    Rect AwardRow=>ResultContract18?Face(270,ReceiptY(677),500,48):Face(270,ReceiptY(696),500,70);
    Rect ResultTrain=>Face(270,Bottom-173,488,72);
    string NextPersonal(bool arm){
        if(arm){
            int strike=book.strikeouts,goal=strike==0?1:10*(1+strike/10);
            return "통산 "+goal+"탈삼진까지 "+(goal-strike)+"개";
        }
        int hr=book.homers,target=hr==0?1:5*(1+hr/5);
        return "통산 "+target+"홈런까지 "+(target-hr)+"개";
    }
    void ResultsBoard(bool arm){
        // Lead with individual work. A losing team score cannot erase an earned award.
        float b=Bottom,t=topPad,low=ReceiptY(230);
        Box(0,-edge,W,H+edge*2,Parchment);
        Img("Wind/Gallery",0,-165+t,540,960);
        Img("Wind/Mist",0,-edge,384,low+edge);
        float sz=Min(370,1.46f*(low-t));
        Poster(9,player,new Rect(407-sz/2+(1-EaseOut(0,.41f,ScoreAge))*45,t+3,sz,sz),21,true);
        string label=ResultContract18?"데뷔 "+Fixtures18+"차전":IsSeriesResult?card.played+"차전  "+card.TeamRecord:"정규 경기";
        Stamp(Mark13.Wing,44,t+42,50);
        Lead(label,78,t+41,19,Indigo,-1);
        NameLabel(28,t+92,31,147,Indigo,-1);
        RWText(arm?RoleName(m.Assignment)+" 투수":selectedSlot+"번 키커",246,t+94,18,Lagoon,1);
        Lead(Spotlight(arm),26,t+139,Spotlight(arm).Length>10?25:33,Indigo,-1);
        bool win=m.Ours>m.Theirs;
        Fill(new Rect(23,t+172,237,39),Indigo,20);
        RWText(win?"승리":m.Ours<m.Theirs?"패배":"무승부",62,t+191,18,win?Foil:Milk);
        Stamp(Mark13.Wing,110,t+192,31);
        RWText(m.Ours+"  :  "+m.Theirs,167,t+191,21,Milk);
        Stamp(Mark13.Bolt,229,t+192,31);
        var old=GUI.matrix;Slant(270,low,0,-.039f);
        Box(0,low-1,540,305,Swirl);Box(0,low+5,540,306,Indigo);
        GUI.matrix=old;
        Box(0,low+30,W,H+edge-low,Parchment);
        Img("Wind/Weave",0,low+29,540,283,A(Color.white,.21f));
        BoxScore(arm);
        if(breakdown)ScoreEarnings(ScorePanel.center.y);
        else LineScore(ScorePanel.center.y);
        ShowProgress(arm);
        ResultActions(arm);
    }
    void BoxScore(bool arm){
        float y=ReceiptY(301);
        void Stat(int k,string label,int val,bool show){
            float x=81+k*126;
            if(k>0)Box(x-63,y-30,1,51,PrintLine);
            RWText(label,x,y-24,17,DimType);
            Lead(val.ToString(),x,y+6,val>=100?27:33,show?Lagoon:Indigo);
        }
        if(arm){
            Stat(0,"삼진",m.Ks,m.Ks>0);Stat(1,"피안타",m.Allowed,false);
            Stat(2,"볼넷",m.Walked,false);Stat(3,"실점",m.Conceded,m.Conceded==0);
        }else{
            Stat(0,"타수",m.AB,false);Stat(1,"안타",m.Hits,m.Hits>0);
            Stat(2,"홈런",m.HR,m.HR>0);Stat(3,"타점",m.RBI,m.RBI>0);
        }
        string sub=arm?Innings(m.Retired)+"이닝    "+m.Pitches+"구    최고 "+maxPitch+" km/h":m.PA+"타석     "+summary+(m.PA>6?"  …":"");
        RWText(sub,270,y+43,sub.Length>28?15:17,DimType);
    }
    void ResultActions(bool arm){
        int titles=arm?armUnlocks:newTitles;
        Rect r=AwardRow;
        float y=r.center.y+Lift(r);
        int earnedStage=GainedGrade(arm);
        if(titles!=0){
            string names=EarnedNames(arm,titles);
            int n=1;while(n<4&&(titles&(1<<(n-1)))==0)n++;
            if(arm)Center("ArmBadge"+n,50,y,47,47);else Badge(n,50,y,48,true);
            RWText("새 칭호",83,y,18,Flare,-1);
            RWText(names,154,y,names.Length>17?14:17,Indigo,-1);
        }else{
            if(earnedStage>0)ShowPromotion(arm,earnedStage,y);
            else{
            string line=arm?ArmTakeaway():KickTakeaway();
            Stamp(Mark13.Medal,50,y,46);
            RWText(line,83,y,line.Length>24?16:18,Indigo,-1);
            }
        }
        Stamp(Mark13.Right,491,y,25,IsOver(r)?Flare:Lagoon);
        if(ResultContract18)ResultMoney18();
        bool canReview=!arm&&chance.Valid;
        Rect launch=canReview?ResultBook:ResultTrain;
        if(book.Bank>0)SunButton(launch,"훈련하기  "+book.Bank+"회");
        else SunButton(launch,"기록 · 칭호");
        if(canReview)CleanButton(ResultReview,chance.inning+"회 복기",true);
        CleanButton(ResultNext,IsSeriesResult?NextFixture:"한 경기 더",IsSeriesResult);
        CleanButton(ResultHome,"선수 홈",false);
    }
    void CleanButton(Rect r,string text,bool dark){
        var body=Move(r,0,Lift(r));
        Color ink=dark?Indigo:DimType;
        var mx=GUI.matrix;Slant(r.center.x,r.center.y,-.105f);
        Fill(body,IsOver(r)?Lagoon:ink,8);
        if(!dark)Fill(Grow(body,-2),IsOver(r)?Sail:Parchment,7);
        GUI.matrix=mx;
        RWText(text,body.center.x,body.center.y,Min(22,(body.width-22)/Max(1,text.Length)),dark?Color.white:Indigo);
    }
}
}
