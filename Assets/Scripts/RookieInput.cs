using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // The painter and pointer dispatcher share one logical portrait coordinate system.
    Rect Next18=>Face(270,Bottom-66,482,74);
    Rect TopBack18=>Face(53,topPad+48,87,70);
    Rect TopSkip18=>Face(463,topPad+47,128,58);
    Rect TitleSound18=>Face(476,topPad+55,70,68);
    Rect TitlePlay18=>Face(270,Bottom-158,414,78);
    Rect TitleOld18=>Face(270,Bottom-77,383,61);
    Rect TitleReplay18=>Face(69,topPad+54,103,61);
    Rect Tab18(int i)=>Face(107+i*163,570,157,55);
    Rect Pick18(int row,int i,int n)=>new Rect(128+390f*i/n,610+row*65,390f/n-6,53);
    Rect Spin18=>Face(465,346,116,56);
    Rect StylePose18(int i)=>Face(61,134+i*67,81,57);
    Rect Role18(int i)=>Face(270,520+i*146,484,129);
    Rect Rehearse18=>Face(270,790,390,60);
    Rect Row18(int i)=>new Rect(18,229+74*i,504,71);
    Rect Pin18(int i)=>new Rect(461,229+74*i,61,71);
    Rect Option18(int i)=>Face(108+162*i,396,154,55);
    Rect Compare18(int i)=>Face(270+(i==0?-204:204),174,75,113);
    Rect Endorse18=>new Rect(46,578,448,157);
    Rect Wipe18=>new Rect(388,495,116,66);
    Rect Meeting18(int i)=>data18.arm?Face(270,486+91*i,478,81):
        Face(109+161*(i%3),487+81*(i/3),150,70);
    Rect MeetingBack18=>Face(270,Bottom-135,411,48);
    bool EnoughInk18(){
        float sum=0;
        for(int i=1;i<ink18.Count;i++)if(ink18[i]>=0&&ink18[i-1]>=0)
            sum+=Vector2.Distance(InkPt18(ink18[i]),InkPt18(ink18[i-1]));
        return sum>33;
    }
    Vector2 InkPt18(int p)=>new Vector2(Endorse18.x+p/1000*.001f*Endorse18.width,Endorse18.y+(p%1000)*.001f*Endorse18.height);
    void WriteInk18(Vector2 pos,bool down){
        Rect r=Endorse18;
        if(ink18.Count>477)return;
        var x=Clamp(pos.x,r.x+5,r.xMax-5);var y=Clamp(pos.y,r.y+5,r.yMax-5);
        if(ink18.Count!=0){
            if(down)ink18.Add(-1);
            else if((InkPt18(ink18[ink18.Count-1])-new Vector2(x,y)).sqrMagnitude<3.2f)return;
        }
        ink18.Add(RoundToInt(999*(x-r.x)/r.width)*1000+RoundToInt(999*(y-r.y)/r.height));
    }
    void Touch18(Vector2 pos,int action){
        at=pos;
        if(action==3){Interrupt18();return;}
        if(action==0){
            pressed=false;
            if(clock-seqClock18<.19f||guard18&&page18!=Page18.Title)return;
            pressed=true;start=pos;menuExcursion=0;
            if(Drilling18){TouchDrill18(pos,0);return;}
            drag18=page18==Page18.Signature&&Endorse18.Contains(pos);
            if(drag18){WriteInk18(pos,true);return;}
            rotating18=Editing18&&new Rect(112,94,296,307).Contains(pos)&&CanEditAppearance;
            rotateStart18=fittingYaw;return;
        }
        if(!pressed)return;
        menuExcursion=Max(menuExcursion,(pos-start).sqrMagnitude);
        if(Drilling18){
            TouchDrill18(pos,action);if(action==2)pressed=false;
            return;
        }
        if(drag18){
            WriteInk18(pos,false);
            if(action==2){drag18=pressed=false;}
            return;
        }
        if(rotating18&&menuExcursion>=81)Turn20(rotateStart18+(pos.x-start.x)*.91f);
        if(action!=2)return;
        bool rotation=rotating18;rotating18=pressed=false;
        if(rotation||menuExcursion>36*36)return;
        Release18(pos);
    }
    bool Key18(bool back,bool next,bool one,bool two){
        if(back&&clock<backGuard20)return true;
        if(guard18){if(back&&drawer18)drawer18=false;return true;}
        if(Editing18){if(back)AbandonEdit18();return true;}
        if(Drilling18)return KeyDrill18(back,next);
        if(drawer18){if(back)drawer18=false;return true;}
        if(back){
            if(page18==Page18.Title){if(!qa)Application.Quit();return true;}
            Return18();return true;
        }
        if(page18==Page18.Choose&&(one||two)){choice18=one?0:1;FX(0);return true;}
        if(next&&clock-seqClock18>.32f&&page18!=Page18.Signature&&page18!=Page18.Meeting)Continue18();
        return true;
    }
    void Release18(Vector2 p){
        bool Hit(Rect r)=>Tapped(r,p);
        if(drawer18){
            if(Hit(Face(270,420,406,81))){muted=!muted;SaveSwitches();FX(1);}
            else if(Hit(Face(270,507,406,81))){quick=!quick;SaveSwitches();FX(0);}
            else {drawer18=false;FX(0);}
            return;
        }
        if(page18==Page18.Title){
            if(Hit(TitlePlay18))Enter18();
            else if((data18.seq>0||legacy18||guard18)&&Hit(TitleOld18))OpenFiles18();
            else if(Hit(TitleSound18)){drawer18=true;FX(0);}
            else if(!guard18&&Hit(TitleReplay18))Show18(Page18.Rewind);
            return;
        }
        if(page18==Page18.Rewind||page18==Page18.Draft||page18==Page18.Tunnel){
            if(Hit(TopSkip18)||page18==Page18.Draft&&age>2.2f&&Hit(Next18))Continue18();
            return;
        }
        if(Editing18){PickStyle18(p);return;}
        if(Hit(TopBack18)){Return18();return;}
        if(page18==Page18.Market){
            if(Hit(TopSkip18)){sort18=(sort18+1)%3;FX(0);return;}
            for(int i=0;i<8;i++){
                var id=Rank18(i);
                if(Hit(Pin18(i))){Change18(page18,false,d=>d.pin=data18.pin==id?-1:id);FX(0);return;}
                if(Hit(Row18(i))){Change18(Page18.Offer,true,d=>d.club=id);FX(1,.6f);return;}
            }
            return;
        }
        if(page18==Page18.Choose){
            for(int i=0;i<2;i++)if(Hit(Role18(i))){choice18=i;FX(0);return;}
            if(Hit(Rehearse18)){Change18(Page18.KickLesson);return;}
        }
        if(page18==Page18.Offer){
            if(Hit(TopSkip18)){Change18(page18,false,d=>d.pin=d.pin==d.club?-1:d.club);FX(0);return;}
            for(int i=0;i<3;i++)if(Hit(Option18(i))){Change18(page18,false,d=>d.peek=i);FX(0);return;}
            for(int i=0;i<2;i++)if(Hit(Compare18(i))){
                int j=0;while(j<8&&Rank18(j)!=Club18)j++;
                int target=Rank18((j+(i==0?7:1))%8);
                Change18(page18,false,d=>d.club=target);FX(0);return;
            }
        }
        if(page18==Page18.Signature&&Hit(Wipe18)){ink18.Clear();FX(0);return;}
        if(page18==Page18.Meeting){
            if(Hit(MeetingBack18)){drawer18=false;spot18=data18.Preferred;FX(0);return;}
            for(int i=0;i<(data18.arm?3:9);i++)if(Hit(Meeting18(i))){spot18=i+1;FX(0);return;}
        }
        if(Hit(Next18))Continue18();
    }
    void PickStyle18(Vector2 p){
        bool Hit(Rect r)=>Tapped(r,p);
        if(Hit(TopBack18)){AbandonEdit18();return;}
        if(Hit(NameField)||Hit(NumberField)){ForgetCandidate();writingLook=false;return;}
        if(Hit(Next18)){ConfirmLook(false);return;}
        ForgetCandidate();if(!CanEditAppearance)return;
        focusRequest=0;lockerError="";
        if(Hit(ShirtLess)||Hit(ShirtMore)){BumpNumber(Hit(ShirtLess)?-1:1);return;}
        if(Hit(TopSkip18)){turning20=false;previewPose=0;fittingYaw=0;ShuffleAppearance();fit18.face=closet.Next(3);fit18.skin=closet.Next(4);return;}
        if(Hit(Spin18)&&HasHero){
            if(previewPose==0&&!turning20){Turn20(0);FX(0);}
            else Pose20(0);
            return;
        }
        for(int i=0;i<4;i++)if(Hit(StylePose18(i))){Pose20(i);return;}
        for(int i=0;i<3;i++)if(Hit(Tab18(i))){tab18=i;if(i>0)Pose20(0);else FX(0);return;}
        int Pick(int row,int n){for(int i=0;i<n;i++)if(Hit(Pick18(row,i,n)))return i;return -1;}
        int n;
        if(tab18==0){
            if((n=Pick(0,2))>=0){fit18.female=n>0;Pose20(0);return;}
            else if((n=Pick(1,2))>=0){fit18.left=n==0;Pose20(1);return;}
            else if((n=Pick(2,2))>=0)fit18.region=(fit18.region+(n==0?7:1))%8;
            else return;
        }else if(tab18==1){
            if((n=Pick(0,3))>=0)fit18.face=n;
            else if((n=Pick(1,4))>=0)fit18.skin=n;
            else if((n=Pick(2,6))>=0)draft.eyes=n;
            else return;
            Pose20(0);return;
        }else{
            if((n=Pick(0,3))>=0)draft.style=n;
            else if((n=Pick(1,6))>=0)draft.hair=n;
            else if((n=Pick(2,2))>=0&&HasHero){Turn20(fittingYaw+(n==0?-45:45));FX(0,.6f);return;}
            else return;
            Pose20(0);return;
        }
        FX(0,.6f);
    }
    void Return18(){
        switch(page18){
            case Page18.Rewind:filmToSigning18=false;Show18(Page18.Title);break;
            case Page18.Create:AbandonEdit18();break;
            case Page18.Pass:Show18(Page18.Create);break;
            case Page18.Brief:Change18(Page18.Pass);break;
            case Page18.Choose:Change18(Page18.Brief);break;
            case Page18.Market:Change18(Page18.Report);break;
            case Page18.Offer:Change18(Page18.Market);break;
            case Page18.Signature:Change18(Page18.Offer);break;
            case Page18.Ledger:CloseStatement18();break;
            case Page18.Meeting:Change18(Page18.Welcome);break;
            case Page18.Lineup:case Page18.Tunnel:Change18(Page18.Locker);break;
            default:Show18(Page18.Title);break;
        }
        FX(0);
    }
    void Continue18(){
        FX(0);
        switch(page18){
            case Page18.Rewind:EndOpening18();break;
            case Page18.Title:Enter18();break;
            case Page18.Pass:Change18(Page18.Brief);break;
            case Page18.Brief:Change18(Page18.KickLesson);break;
            case Page18.Choose:
                if(choice18<0){Alert18("공개 테스트에 지원할 분야를 골라 주세요.");return;}
                Change18(Page18.Test,true,d=>d.arm=choice18==1);break;
            case Page18.Report:Change18(Page18.Draft);break;
            case Page18.Draft:Change18(Page18.Market);break;
            case Page18.Offer:Change18(Page18.Signature);break;
            case Page18.Signature:NewSign18();break;
            case Page18.Welcome:Change18(Page18.Meeting);break;
            case Page18.Meeting:
                if(Change18(Page18.Locker,true,d=>{d.duty=d.arm?spot18:0;d.slot=d.arm?4:spot18;}))RestoreDuty18();
                break;
            case Page18.Locker:Change18(Page18.Tunnel);break;
            case Page18.Tunnel:Change18(Page18.Lineup);break;
            case Page18.Lineup:Launch18();break;
            case Page18.Ledger:CloseStatement18();break;
        }
    }
    int Rank18(int rank){
        int Key(int i){
            var o=data18.Proposal(i);
            return (sort18==1?o.signing+o.salary:sort18==2?o.bonus:o.fit)*10+8-i;
        }
        for(int i=0;i<8;i++){
            int count=0,key=Key(i);for(int j=0;j<8;j++)if(Key(j)>key)count++;
            if(count==rank)return i;
        }
        return rank;
    }
}
}
