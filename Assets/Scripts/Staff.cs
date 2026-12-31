using UnityEngine;
using System.IO;
using System;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    string RosterFile=>Path.Combine(profileRoot,"single-role.txt");
    void ReadRole(){
        try {
            if(!File.Exists(RosterFile))return;
            string v=File.ReadAllText(RosterFile);
            if(v.Length==5&&v.StartsWith("KB2")&&v[3]>='0'&&v[3]<='3'&&v[4]>='1'&&v[4]<='9'){
                selectedDuty=(Match.Role)(v[3]-'0');selectedSlot=v[4]-'0';
            }
        }catch(Exception ex) when(ex is IOException||ex is UnauthorizedAccessException){Notice("이전 보직을 불러오지 못했어요");}
    }
    void ConfirmRole(){
        if(seriesCoach){NewSeries();return;}
        selectedDuty=trialDuty;selectedSlot=trialSlot;
        try {
            Directory.CreateDirectory(profileRoot);
            File.WriteAllText(RosterFile,"KB2"+(int)selectedDuty+selectedSlot);
        }catch(Exception ex) when(ex is IOException||ex is UnauthorizedAccessException){Notice("보직이 이번 실행에만 적용됩니다");}
        Go(Phase.Title);FX(1,.66f);
        if(qa)Debug.Log($"KB06 DUTY {selectedDuty} order={selectedSlot}");
    }
    string Position(Match.Role role,int slot)=>role==Match.Role.Kicker?slot+"번 키커":RoleName(role)+" 투수";
    void OpenStaff(){
        seriesCoach=false;trialDuty=selectedDuty;trialSlot=selectedSlot;
        Go(Phase.Staff);FX(0);
    }
    float StaffTop=>403+(Bottom-960)*.32f;
    void StaffChoice(Vector2 pos,Vector2 first){
        bool At(float x,float y,float w,float h){
            var r=new Rect(x-w*.5f,y-h*.5f,w,h);
            return r.Contains(first)&&r.Contains(pos);
        }
        if(At(54,topPad+53,107,95)){if(seriesCoach&&card.Complete)OpenSeries();else BackToTitle();return;}
        float y=StaffTop;
        if(At(145,y,242,84)){trialDuty=Match.Role.Kicker;FX(0);}
        else if(At(393,y,242,84)){
            if(trialDuty==Match.Role.Kicker)trialDuty=selectedDuty==Match.Role.Kicker?Match.Role.Starter:selectedDuty;
            FX(0);
        }else if(At(270,Bottom-74,487,101))ConfirmRole();
        else if(trialDuty==Match.Role.Kicker){
            for(int i=0;i<9;i++){
                if(At(110+160*(i%3),y+91+82*(i/3),150,77)){trialSlot=i+1;FX(0);return;}
            }
        }else for(int i=0;i<3;i++){
            if(At(270,y+91+82*i,470,77)){trialDuty=(Match.Role)(i+1);FX(0);return;}
        }
    }
    string CoachChoice(){
        if(trialDuty==Match.Role.Starter)return "1~2회는 네가 막아 줘. 6아웃이면 보너스야.";
        if(trialDuty==Match.Role.Middle)return "6회에 한 이닝, 흐름을 끊어 보자.";
        if(trialDuty==Match.Role.Closer)return "마지막 이닝을 맡길게. 3아웃이 목표야.";
        if(trialSlot==1)return "네가 첫 타자야. 일단 출루하자.";
        if(trialSlot<=3)return "앞 타자가 나가면 빈틈부터 찾아봐.";
        if(trialSlot<=5)return "주자가 있으면 한 방을 노려 봐.";
        return "하위 타순에서도 기회를 만들 수 있어.";
    }
    void StaffRoom(){
        bool bat=trialDuty==Match.Role.Kicker;
        float y=StaffTop;
        float top=topPad+83,foot=y-50;
        Box(0,-edge,W,H+edge*2,Parchment);
        var photo=Tex("Wind/Sideline");
        float h=foot-top,scale=Max(W/photo.width,h/photo.height);
        float wid=scale*photo.width,ht=scale*photo.height;
        Img("Wind/Sideline",.62f*(W-wid),top-(ht-h)*.4f,wid,ht);
        Box(0,-edge,540,top+edge,Parchment);
        TabBack(new Rect(7,topPad+7,102,74),"뒤로");
        Lead(seriesCoach?"3연전 보직":"보직 면담",272,topPad+43,29,Indigo);
        Img("Wind/Veil",0,y-198,W,155);
        RWText(CoachChoice(),25,y-92,21,Milk,-1,true);
        Box(0,y-43,540,113,Indigo);
        Box(0,y+41,540,382,Parchment);
        for(int i=0;i<2;i++){
            bool on=bat==(i==0);float left=25+248*i;
            var hit=Face(left+120,y,242,80);
            if(on)Fill(Move(hit,0,Lift(hit)),Parchment,8);
            Lead(i==0?"키커":"투수",left+120,y+Lift(hit),26,on?Indigo:IsOver(hit)?Swirl:Pale);
            if(on)Box(left+12,y-39,216,6,Flare);
        }
        if(bat){
            for(int i=0;i<9;i++){
                int col=i%3,idx=i/3;
                float x=110+col*160,cy=y+91+82*idx;
                Rect hit=Face(x,cy,147,70);
                bool active=trialSlot==i+1;
                if(active||IsOver(hit))Fill(Move(hit,0,Lift(hit)),active?Lagoon:A(Swirl,.24f),11);
                if(!active&&col!=0&&trialSlot!=i)Box(x-81,cy-18,1,36,PrintLine);
                if(active)Stamp(Mark13.Check,x-49,cy+Lift(hit),21,Color.white);
                Lead((i+1)+"번",x,cy-1+Lift(hit),27,active?Color.white:Indigo);
            }
        }else{
            for(int i=0;i<3;i++){
                float cy=y+91+82*i;
                Match.Role duty=(Match.Role)(i+1);
                bool active=trialDuty==duty;
                var field=Face(270,cy,480,70);
                if(active||IsOver(field))Fill(field,active?Lagoon:A(Swirl,.23f),11);
                if(i>0)Box(50,cy-41,440,1,PrintLine);
                if(active)Stamp(Mark13.Check,67,cy,27,Color.white);
                else Center("Ring",67,cy,20,20,DimType);
                RWText(RoleName(duty),99,cy-1,25,active?Milk:Indigo,-1);
                RWText(Assigned(duty)+" 초",278,cy-1,21,active?Milk:DimType);
                RWText(i==0?"6아웃":"3아웃",478,cy-1,20,active?Milk:DimType,1);
            }
        }
        Dash(32,y+297,476,PrintLine);
        float line=(y+296+Bottom-135)*.5f;
        RWText(bat?"내 타석에서만 직접 킥":"내가 맡은 이닝만 직접 투구",270,line-13,22,Lagoon);
        RWText(seriesCoach?"3경기 동안 고정   ·   3차전 후 스카우트 평가":"나머지는 자동 진행   ·   단판 9이닝",270,line+18,17,DimType);
        SunButton(Face(270,Bottom-74,463,80),Position(trialDuty,trialSlot)+(seriesCoach?"로 3연전 준비":" 선택"));
    }
    void PitchBook(){
        ArmTabs();if(showArmTitles){ArmTitleList();return;}
        Box(27,506,486,2,Line);
        var labels=Totals;
        for(int k=0;k<6;k++){
            int x=111+k%3*159,row=548+k/3*117;
            RWText(labels[k],x,row,19,DimType);
            string total=k==0?Innings(book.outsPitched):k==1?book.strikeouts.ToString():k==2?book.careerPitches.ToString():k==3?book.hitsAllowed.ToString():k==4?book.walksIssued.ToString():book.runsAllowed.ToString();
            Lead(total,x,row+42,total.Length>=7?20:30,k==1?Lagoon:Indigo);
            if(k%3!=0)Box(x-80,row-13,1,83,Line);
        }
        Box(27,757,486,2,Line);
        RWText("구속은 장타와, 회전은 정확도와 함께 올라요",270,803,17,Lagoon);
    }
}
}
