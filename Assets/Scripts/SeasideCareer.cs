using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    static readonly Color Harbour=new Color32(24,40,71,255),Surf=new Color32(27,120,143,255),
        SkyMint=new Color32(147,247,227,255),Foil=new Color32(255,222,148,255),Sail=new Color32(255,249,231,255);
    bool rwTraining,rwTechnical;
    float rwShowUntil=-1,rwSpinAt=-9,rwTrainAt=-9;
    double rwDebounce;
    void RWText(string s,float x,float y,float sz,Color c,int align=0,bool shadow=false){
        Text(s,x,y,sz,c,align,shadow,playerFont);
    }
    void DiamondStar(float x,float y,float s,Color c){
        var mx=GUI.matrix;Pivot(new Vector2(x,y),45);Box(x-s/2,y-s/2,s,s,c);GUI.matrix=mx;
    }
    void CrestLine(float x,float y,float half,Color c){
        Box(x-half,y,half-9,1.2f,c);Box(x+9,y,half-9,1.2f,c);DiamondStar(x,y,7,c);
        DiamondStar(x-half,y,4,c);DiamondStar(x+half,y,4,c);
    }
    void Slab(Rect r,Color tint,Color trim,float chamfer=13){
        // Double key line and a small cut at all four corners.
        void Layer(Rect a,Color c,float k){
            Box(a.x+k,a.y,a.width-2*k,a.height,c);
            Box(a.x,a.y+k,k,a.height-2*k,c);Box(a.xMax-k,a.y+k,k,a.height-2*k,c);
            for(int j=0;j<4;j++){
                float x=j%2==0?a.x+k:a.xMax-k,y=j<2?a.y+k:a.yMax-k;
                DiamondStar(x,y,k*1.41421f,c);
            }
        }
        Layer(r,trim,chamfer);Layer(Grow(r,-2),tint,chamfer-1);
    }
    void MainAction(Rect r,string caption,string prefix="",bool quiet=false){
        SunButton(r,caption,!quiet);
    }
    void CoastalAction(Rect r,string text,bool primary=false){
        Rect body=Move(r,0,Held(r)?3:0);
        bool over=IsOver(r);
        Slab(body,primary?(over?Milk:Foil):over?Surf:Harbour,primary?Sail:over?SkyMint:Line);
        RWText(text,body.center.x,body.center.y,Min(26,(r.width-18)/Max(1,text.Length)),primary?Harbour:Sail);
    }
    Rect RWNav(int i){
        if(i==0)return new Rect(0,Bottom-419,331,98);
        if(i==1)return new Rect(348,Bottom-419,192,98);
        if(i==2)return new Rect(22,topPad+278,177,51);
        return new Rect(388,Bottom-289,131,143);
    }
    Rect TrainApply=>Face(270,Bottom-122,482,74);
    Rect RWStart=>rwTraining?TrainApply:new Rect(21,Bottom-289,367,143);
    Rect RWQuick(int id){
        float width=selectedDuty==Match.Role.Kicker?166:244;
        return Face(270+(id-(selectedDuty==Match.Role.Kicker?1:.5f))*width,Bottom-76,width-4,113);
    }
    Rect RWBadge=>new Rect(16,topPad+111,194,161);
    Rect RWGuide=>RWNav(0);
    Rect RWControl(bool technique)=>Face(270,Bottom-(technique?311:426),484,106);
    Rect TrainBack=>Face(67,topPad+50,120,74);
    Rect TrainClose=>Face(270,Bottom-38,384,58);
    void IdentityBanner(bool arm){
        float y=topPad;
        Stamp(Mark13.Wing,45,y+49,61);
        Lead(RookieLook?HomeName18:"킥앤볼",82,y+38,26,Indigo,-1);
        Lead(RookieLook?"KICK & BALL   /   PRO":"KICK & BALL",81,y+63,14,Lagoon,-1);
        var sound=LobbyFace(LobbyItem.Sound);
        float sy=sound.center.y+Lift(sound);
        Center("Spot",sound.center.x,sy+3,53,53,A(Indigo,.23f));
        Center("Spot",sound.center.x,sy,53,53,IsOver(sound)?Indigo:Parchment);
        Stamp(muted?Mark13.Muted:Mark13.Audio,sound.center.x,sy,29,IsOver(sound)?Sail:Indigo);
        float t=y+Lift(RWBadge);
        Lead(player.Shirt,18,t+150,104,A(Lagoon,.22f),-1);
        NameLabel(26,t+233,42,138,Indigo,-1);
        Stamp(Mark13.Pencil,179,t+232,28,IsOver(RWBadge)?Flare:Lagoon);
        Rect role=RWNav(2);
        Fill(Move(role,0,Lift(role)),IsOver(role)?Lagoon:Indigo,24);
        RWText(Position(selectedDuty,selectedSlot),49,role.center.y+Lift(role),20,Sail,-1);
        Arrow(176,role.center.y+Lift(role),8,Swirl);
        float mid=y+364;
        Lead("Lv. "+level,27,mid,23,Indigo,-1);
        RWText(level<10?points%100+" / 100":"MAX",152,mid+1,15,DimType,1);
        Meter(29,mid+20,124,8,level<10?points%100*.01f:1,Lagoon,A(Indigo,.17f));
        int worn=arm?book.armWorn:book.equipped;
        if(worn>0){
            float yy=y+423;
            if(arm)Center("ArmBadge"+worn,46,yy,43,43);else Badge(worn,46,yy,44,true);
            RWText(arm?ArmNames[worn]:Titles[worn],73,yy,17,Indigo,-1);
        }
    }
    void Fixture(){
        float y=RWStart.y+Lift(RWStart),h=142;
        Img("Wind/Voucher",21,y+4,498,h,A(Indigo,.24f));
        Img("Wind/Voucher",21,y,498,h);
        bool wait=FirstDeal18&&Fixtures18>=data18.GamesInDeal;
        Lead(wait?"정산 대기":FirstDeal18?"데뷔 "+(Fixtures18+1)+"차전":"정규 경기",50,y+62,35,Color.white,-1,true);
        if(RookieLook){
            string label=wait?"저장 다시 시도":"9이닝  /  "+RookieClubs.Region(RookieClubs.Opponent(Club18,Fixtures18))+"전";
            RWText(label,51,y+104,18,Color.white,-1);
        }else{
            RWText("9이닝",54,y+104,20,Color.white,-1);
            Stamp(Mark13.Right,162+(IsOver(RWStart)?6:0),y+104,29);
        }
        var q=RWNav(3);
        float dy=y+Lift(q);
        if(FirstDeal18){
            Stamp(Mark13.Pages,451,dy+35,44);
            RWText("계약서",451,dy+76,24,IsOver(q)?Foil:Color.white);
            RWText(Fixtures18+" / 3 경기",451,dy+107,16,Swirl);return;
        }
        Stamp(Mark13.Flag,451,dy+37,46);
        RWText(card.Exists&&card.Complete?"평가표":"3연전",451,dy+78,24,IsOver(q)?Foil:Color.white);
        RWText(card.Exists?card.Complete?"기록 보기":card.played+" / 3 경기":"도전하기",451,dy+108,16,Swirl);
    }
    void Shortcuts(bool arm){
        var count=arm?2:3;
        for(int i=0;i<count;i++){
            var tab=RWQuick(i);float x=tab.center.x,y=tab.center.y+Lift(tab);
            if(i>0)Box(tab.x-2,y-31,1,66,PrintLine);
            if(IsOver(tab))Center("Spot",x,y-9,86,86,A(Swirl,.17f));
            Stamp(i==0?Mark13.Bull:i==1?Mark13.Medal:Mark13.Shoe,x,y-15,63);
            string text=i==0?(arm?"불펜 연습":"자유 연습"):i==1?(arm?"1점 지키기":"승부처"):"홈런 5구";
            RWText(text,x,y+32,20,IsOver(tab)?Lagoon:Indigo);
        }
    }
    void SeasideHome(){
        Vista();
        bool arm=selectedDuty!=Match.Role.Kicker;
        float b=Bottom,y=topPad;
        if(HasResume){
            if(HasHero)StageActor(1,player,-1,SeasideActor.Pose.Lounge,clock,-18,270,b-328,Min(510,b-408-y),800);
            if(!confirmLoss)AthletePass();
            float sheet=b-350;
            Surface(new Rect(12,sheet,516,389+edge),Stock.Paper,20);
            ResumePanel(sheet+34);
            return;
        }
        float sun=SmoothStep(0,1,Clamp01(age/.32f));
        float rise=19*(1-sun);
        float span=Clamp(b-355-y,541,767);
        Img("Wind/Halo",0,-edge,540,209+edge,A(Color.white,.82f));
        Img("Wind/Mist",0,-edge,349,b-390+edge);
        float gap=Max(0,rwShowUntil-clock);
        float spin=gap>0?360*SmoothStep(0,1,Clamp01((clock-rwSpinAt)*1.22f)):0;
        float left=353+rise-span*.5f;
        Poster(1,player,new Rect(left,y+42,span,span),23+homeYaw+spin);
        IdentityBanner(arm);
        float seam=b-419;
        if(!swivelling&&age<6){
            float a=1-S(4.6f,5.9f,age);
            Fill(Face(443,seam-49,131,34),A(Indigo,.76f*a),17);
            Stamp(Mark13.Turn,403,seam-50,27,A(Sail,a));
            RWText("돌려보기",455,seam-49,16,A(Sail,a));
        }
        Paper13(b-352);
        Img("Wind/Slip",0,seam-13,540,114);
        float mid=RWNav(0).center.y+Lift(RWNav(0));
        Stamp(Mark13.Flash,44,mid,50,Foil);
        string desc=book.Bank>0?"다음 효과 비교하기":book.touch+book.force>=12?"모든 능력 훈련 완료":
            arm?"등판 완료로 기회 +1":"경기 완료로 기회 +1";
        RWText(book.Bank>0?"훈련 "+book.Bank+"회 가능":"개인 훈련",81,mid-12,25,Color.white,-1);
        RWText(desc,81,mid+19,17,Sail,-1);
        Arrow(286,mid,10,Foil);
        float iy=RWNav(1).center.y+Lift(RWNav(1));
        Stamp(Mark13.Stats,391,iy,34,Swirl);
        RWText("선수 기록",465,iy-12,19,Color.white);
        RWText("칭호 장착",465,iy+15,16,Swirl);
        Fixture();
        Shortcuts(arm);
    }
    void OpenTraining(bool? technique=null){
        sampleSelected=false;trialOpen=trialGrab=trialLive=false;
        rwTraining=true;rwTechnical=technique??(book.force==6&&book.touch<6);
        rwTrainAt=-9;rwWentUp=false;FX(0);
        rwDebounce=MenuNow+.26;
    }
    void CloseTraining(){
        rwTraining=false;rwWentUp=false;
        if(pageNotice)noticeUntil=0;
        rwDebounce=MenuNow+.25;nextMenuPress=MenuNow+.26;lastMenuSpot=at;guardedPage=phase;FX(0);
    }
    bool rwWentUp;
    bool WorkoutMax=>book.touch+book.force>=12;
    int CurrentDrill=>rwTechnical?book.touch:book.force;
    bool CanTrain=>book.Bank>0&&CurrentDrill<6;
    void TrainPrimary(){
        if(MenuNow<rwDebounce)return;
        if(book.Bank<=0){CloseTraining();return;}
        if(CurrentDrill>=6){
            if(!WorkoutMax){if(rwWentUp)sampleSelected=false;rwTechnical=!rwTechnical;rwWentUp=false;FX(0);}
            return;
        }
        if(sampleSelected&&(book.force!=sampleForce||book.touch!=sampleTouch||rwWentUp))sampleSelected=false;
        if(TrainOnce(!rwTechnical)){
            if(sampleSelected&&!trialArm){
                beforeStep=testKicks[0];receipt=SelectedComparison(true);
                showGain=testKicks[rwTechnical?2:1].Homer&&!beforeStep.Homer;
            }
            rwWentUp=true;rwTrainAt=clock;rwDebounce=MenuNow+1.38;
            noticeUntil=0;
        }
    }
    void CoastTap(Vector2 p){
        bool arm=selectedDuty!=Match.Role.Kicker;
        bool Hit(Rect r)=>Tapped(r,p);
        if(rwTraining&&(Hit(TrainBack)||Hit(TrainClose))){CloseTraining();return;}
        if(MenuNow<rwDebounce)return;
        if(rwTraining){
            if(Hit(TryoutButton)){TryoutEnter();return;}
            if(Hit(RWControl(false))||Hit(RWControl(true))){
                if(rwWentUp)sampleSelected=false;
                rwTechnical=Hit(RWControl(true));rwWentUp=false;rwTrainAt=-9;FX(0);return;
            }
            if(Hit(TrainApply))TrainPrimary();
            return;
        }
        if(Hit(RWBadge)){if(RookieLook)EditProfile18();else EnterSigning(false,true);return;}
        if(RookieLook&&(Hit(new Rect(0,topPad,303,90))||FirstDeal18&&(Hit(RWNav(2))||Hit(RWNav(3))))){
            Show18(Page18.Ledger);return;
        }
        if(Hit(LobbyFace(LobbyItem.Sound))){muted=!muted;SaveSwitches();FX(0);return;}
        if(Hit(RWStart)){
            if(FirstDeal18&&Fixtures18>=data18.GamesInDeal){
                RetrySave();CloseDeal18();
                if(FirstDeal18)Notice("기록을 저장하지 못했어요. 저장 상태를 확인해 주세요.",4);
                return;
            }
            StartMatch();return;
        }
        if(Hit(RWNav(0))){OpenTraining();return;}
        if(Hit(RWNav(1))){PlayerPage();return;}
        if(Hit(RWNav(2))){OpenStaff();return;}
        if(Hit(RWNav(3))){OpenSeries();return;}
        if(Hit(RWQuick(0))){if(arm)Arm(true,false);else Begin(true);return;}
        if(Hit(RWQuick(1))){if(arm)Arm(true,true);else{Go(Phase.Rallies);FX(0);}return;}
        if(!arm&&Hit(RWQuick(2))){OpenDrive();return;}
        if(Hit(new Rect(211,topPad+97,322,Bottom-topPad-531))){
            if(Abs(homeYaw)>.001f)homeYaw=0;
            else {rwSpinAt=clock;rwShowUntil=clock+1;}
            FX(0);
        }
    }
    string TrainValue(bool arm,bool tech,int step){
        if(arm)return tech?"+"+(step*5)+"%":Delivery.Ceiling(level,step).ToString("0.##")+" km/h";
        return tech?"+"+(step*4)+" ms":"+"+(step*1.25f).ToString("0.##")+" m";
    }
    string DrillName(bool arm,bool technique)=>arm?(technique?"회전":"구속"):(technique?"정확도":"장타");
    void DrillLine(bool arm,bool tech){
        bool sel=rwTechnical==tech;
        Rect r=RWControl(tech);
        float y=r.center.y+Lift(r);
        int step=tech?book.touch:book.force;
        bool up=sel&&rwWentUp;
        if(sel){
            Fill(Move(r,0,Lift(r)+3),A(Indigo,.14f),16);
            Fill(Move(r,0,Lift(r)),Indigo,16);
        }
        if(!sel&&IsOver(r))Fill(r,A(Swirl,.15f),16);
        Color name=sel?Sail:Indigo,high=sel?Swirl:Lagoon;
        Stamp(tech?Mark13.Target:Mark13.Power,66,y-4,49,high);
        RWText(DrillName(arm,tech),104,y-14,23,name,-1);
        RWText(step==6?"최고":step+"단계",104,y+18,16,sel?SkyMint:DimType,-1);
        float slot=192;
        string current=TrainValue(arm,tech,step-(up?1:0));
        string gain=TrainValue(arm,tech,Min(6,step+(up?0:1)));
        RWText(current,slot,y-13,17,sel?Pale:DimType,-1);
        if(step<6||up){
            Stamp(Mark13.Right,311,y-13,20,high);
            RWText(gain,337,y-13,18,high,-1);
        }
        for(int j=0;j<6;j++){
            float x=slot+j*42;
            Color c=j<step?high:j==step&&sel&&!up?Gold:sel?Line:PrintLine;
            if(j==step-1&&up)c=Gold;
            Fill(new Rect(x,y+14,36,9),c,3);
        }
        Center("Spot",472,y,29,29,sel?high:PrintLine);
        if(sel)Stamp(Mark13.Check,472,y,21,Indigo);
        else Center("Spot",472,y,22,22,Parchment);
    }
    string TrainOrigin=>phase==Phase.Series?"3연전":phase==Phase.Final?"경기 결산":phase==Phase.Clubhouse?"선수 기록":phase==Phase.RallyResult?"도전 결과":"홈";
    void SeasideTraining(){
        if(trialOpen){TrialView();return;}
        bool arm=selectedDuty!=Match.Role.Kicker;
        float y=topPad+50,b=Bottom,foot=b-554;
        StageFloor(foot);
        Img("Wind/Halo",0,-edge,540,248+edge);
        TabBack(TrainBack,"뒤로");
        Lead("개인 훈련",270,y,29,Indigo);
        Fill(Face(455,y,118,37),Indigo,18);
        RWText("기회 "+book.Bank+"회",455,y,18,Swirl);
        float elapsed=clock-rwTrainAt;
        bool reward=rwWentUp&&elapsed<1.23f;
        float sz=Min(388,foot-y-(reward?89:47));
        float cx=rwTechnical&&!reward?225:267;
        Center("Shadow",cx,foot,244,38,A(Indigo,.72f));
        if(HasHero){
            var action=reward?SeasideActor.Pose.Celebrate:arm&&rwTechnical?SeasideActor.Pose.Bowl:rwTechnical?SeasideActor.Pose.Control:SeasideActor.Pose.Power;
            float progress=Repeat(clock*.68f,1);
            float t=reward?Clamp01(elapsed):arm&&rwTechnical?progress:clock;
            StageActor(1,player,-1,action,t,reward?-19:rwTechnical?arm?-25:-58:-26,cx,foot,sz,608);
            if(rwTechnical&&!reward){
                if(arm){
                    var roll=new Vector2(cx,foot)+sz*hero.Palm(false,true);
                    float launch=S(.74f,1,progress);
                    Ball(Lerp(roll.x,588,launch),Lerp(roll.y,foot-23,launch),44,progress*525);
                }else{
                    Vector2 shoe=new Vector2(cx,foot)+sz*hero.JuggleContact;
                    float bounce=Repeat(clock*SeasideActor.JuggleRate,1);
                    Ball(shoe.x,shoe.y-31-4*bounce*(1-bounce)*sz*.58f,49,clock*175);
                }
            }
        }
        if(reward){
            float rise=foot-226-42*elapsed;
            Fill(Face(405,rise,166,49),Indigo,16);
            Lead(DrillName(arm,rwTechnical)+" +1",405,rise,25,Swirl);
            for(int j=0;j<10;j++){
                float a=j*PI/5,d=87f+elapsed*70;
                Stamp(Mark13.Star,cx+d*Cos(a),foot-.51f*sz+d*Sin(a),20,A(Gold,Clamp01(1.5f-elapsed)));
            }
        }
        if(!reward)TrialGate();
        Paper13(b-534);
        DrillLine(arm,false);DrillLine(arm,true);
        Dash(39,b-248,462,PrintLine);
        string cue=rwTechnical?"정타 여유 +4 ms   ·   커브 회전 +5%":"비거리 +1.25 m   ·   최고 구속 +1 km/h";
        string sample=rwWentUp&&!arm?receipt:"";
        if(rwWentUp&&arm)sample=rwTechnical?"회전 훈련 효과 +5%p   ·   도착 지점 유지":"최고 구속 +1 km/h";
        if(sampleSelected)sample=SelectedComparison(rwWentUp);
        RWText(rwWentUp?"훈련 완료":WorkoutMax?"훈련 완료":book.Bank==0?sampleSelected?"훈련 미리보기":"기회 얻기":sampleSelected?"선택한 훈련의 예상 결과":"두 보직에 적용",270,b-223,17,Lagoon);
        RWText(sample!=""?sample:WorkoutMax?"모든 항목이 최고 단계예요":book.Bank==0?
            (arm?"정규 경기 등판을 마치면 1회를 받아요":"정규 경기 완료 또는 승부처 첫 성공으로 1회"):cue,270,b-193,sample.Length>32?15:18,Indigo);
        string label=book.Bank<=0?TrainOrigin+"으로":CurrentDrill==6?"다른 훈련 보기":DrillName(arm,rwTechnical)+" 훈련  ·  1회 사용";
        SunButton(TrainApply,reward?"성장 +1":label,!reward);
        if(book.Bank>0)RWText(TrainOrigin+"으로",270,b-47,20,IsOver(TrainClose)?Lagoon:Indigo);
        else RWText("키커와 투수의 훈련 단계는 공유돼요",270,b-47,16,DimType);
    }
}
}
