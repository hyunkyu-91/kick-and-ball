using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    void Clubhouse(){
        bool arm=selectedDuty!=Match.Role.Kicker;
        StageFloor(642);
        Img("Wind/Halo",0,-edge,540,264+edge);
        Img("Wind/Mist",0,-edge,340,325+edge);
        DrawPass(arm);
        Paper13(212);
        TabBack(new Rect(8,topPad+9,106,78),"뒤로");
        Lead("선수 기록",269,topPad+48,27,Indigo);
        var edit=EditPlayer;
        float y=edit.center.y+Lift(edit);
        Fill(Face(edit.center.x,y,119,42),IsOver(edit)?Lagoon:Indigo,22);
        Stamp(Mark13.Pencil,edit.x+30,y,22,Swirl);
        RWText("편집",edit.center.x+13,y,18,Color.white);
        TrainingTools();
        if(arm)PitchBook();
        else KickerHonours();
        CleanButton(BookFooter,BookBack,true);
    }
    Rect EditPlayer=>Face(449,topPad+47,133,54);
    Rect IdentityFace=>new Rect(21,topPad+83,498,156-topPad);
    Rect BookFooter=>Face(270,Bottom-52,355,56);
    void DrawPass(bool arm){
        float y=topPad+80,h=223-y;
        float dim=Min(286,Max(h*1.54f,214));
        if(HasHero)Poster(8,player,new Rect(391-dim*.5f,y-12,dim,Min(dim,h+26)),22,true);
        NameLabel(28,y+h*.141f,30,171,Indigo,-1);
        Lead("Lv. "+level,208,y+h*.141f,23,Lagoon,-1);
        RWText("No. "+player.Shirt+"   "+Position(selectedDuty,selectedSlot),28,y+h*.38f,18,DimType,-1);
        string line=arm?book.pitchGames+"경기   "+Innings(book.outsPitched)+"이닝   "+book.strikeouts+"삼진":
            book.hits+"안타   "+book.homers+"홈런   "+book.rbis+"타점";
        string detail=arm?"최고 구속   "+Delivery.Ceiling(level,book.force).ToString("0.##")+" km/h":
            book.games+"경기   최장 "+(book.longest*.1f).ToString("F1")+" m";
        RWText(line,28,y+h*.62f,line.Length>20?16:19,Indigo,-1);
        RWText(detail,28,y+h*.855f,17,Lagoon,-1);
    }
    float practiceFlash;
    bool lastPower;
    void TrainingTools(){
        bool full=WorkoutMax;
        Splash("훈련 단계",32,289,Indigo);
        RWText(full?"훈련 완료":book.Bank>0?"남은 훈련   "+book.Bank+"회":"훈련 효과 보기",506,290,17,Lagoon,1);
        GrowthChoice(true);GrowthChoice(false);
    }
    void GrowthChoice(bool power){
        int step=power?book.force:book.touch;
        var r=TrainingFace(power);
        var face=Grow(Move(r,0,Lift(r)),-4);
        bool arm=selectedDuty!=Match.Role.Kicker;
        float x=face.x+17,y=face.y;
        float fx=lastPower==power&&practiceFlash>0?Clamp01(1-(clock-practiceFlash)/.52f):0;
        bool hot=IsOver(r)||book.Bank>0&&step<6;
        Color fill=hot?Lagoon:Indigo;
        Fill(face,fill,13);
        RWText(DrillName(arm,!power),x,y+27,22,Milk,-1);
        RWText(TrainValue(arm,!power,step),x,y+59,20,hot?Sail:Swirl,-1);
        Stamp(step==6?Mark13.Check:Mark13.Right,face.xMax-31,y+32,28,hot?Foil:Milk);
        for(int j=0;j<6;j++){
            Rect seg=new Rect(x+j*32,y+87,27,8);
            Fill(seg,j<step?Gold:A(Sail,.21f),3);
            if(fx>0&&j==step-1)Fill(Grow(seg,5*fx),A(Milk,fx),5);
        }
    }
    float RowPitch=>78+Clamp(Bottom-960,-20,116)*.10f;
    float ClubRow(int i)=>538+Clamp(Bottom-960,-20,116)*.40f+(i-1)*RowPitch;
    void KickerHonours(){
        float y=ClubRow(1)-RowPitch*.5f;
        Splash("칭호",32,(446+y)*.5f,Indigo);
        RWText("장착 중인 칭호를 누르면 해제",508,(446+y)*.5f,16,DimType,1);
        for(int i=1;i<=4;i++)HonourLine(false,i,ClubRow(i),RowPitch);
        TrainingFact();
    }
    void HonourLine(bool arm,int i,float cy,float h){
        bool open=arm?book.KnowsPitch(i):book.Owns(i);
        bool active=(arm?book.armWorn:book.equipped)==i;
        bool fresh=open&&CurrentAward(arm,i)&&!active;
        Rect row=Face(270,cy,492,h-3);
        if(active||IsOver(row)||Held(row))Fill(row,active?Indigo:A(Swirl,Held(row)?.41f:.15f),10);
        if(i>1&&!active)Box(35,row.y-1,469,1,PrintLine);
        if(arm)Center("ArmBadge"+i,67,cy,68,68,A(Wh,open?1:.62f));
        else Center("Badge"+i,67,cy,65,65,A(Wh,open?1:.62f));
        RWText(arm?ArmNames[i]:Titles[i],113,cy-13,20,active?Foil:Indigo,-1);
        TitleGoalTag(arm,i,cy-13,active);
        string desc=open?PerkText(arm,i):arm?ArmGoals[i]:Conditions(i);
        RWText(desc,113,cy+14,desc.Length>18?15:17,active?SkyMint:open?Lagoon:DimType,-1);
        if(fresh)RWText("신규",464,cy-20,15,Flare);
        if(active)RWText("장착 중",460,cy,18,Foil);
        else if(open){
            var slot=Face(460,cy+(fresh?12:0),86,34);
            Fill(slot,Lagoon,17);RWText("장착",460,slot.center.y,17,Color.white);
        }else{
            RWText("효과",452,cy,17,DimType);Arrow(488,cy,7,Lagoon);
        }
    }
}
}
