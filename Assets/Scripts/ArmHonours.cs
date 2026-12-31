using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    int armUnlocks;
    bool showArmTitles;
    static readonly string[] Totals={"이닝","삼진","투구 수","피안타","볼넷","실점"};
    static readonly string[] ArmNames={"","첫 탈삼진","연속 삼진","삼자범퇴"};
    static readonly string[] ArmGoals={"","정규전에서 첫 삼진 잡기","두 타자 연속 삼진 잡기","한 이닝 세 타자로 끝내기"};
    static readonly string[] ArmBonuses={"","초구 최고 구속 +3 km/h","커브 회전 +15% 추가","2스트라이크 최고 구속 +5 km/h"};
    static readonly int[] PumpTimings={50,90,140,190,250,290,360,420,530};
    static int StarterPay(Match a)=>a.Assignment==Match.Role.Starter&&a.Retired==6?24:0;
    float VelocityBonus=>book.PitchBonus(m.Strikes,m.Balls);
    Delivery ArmedRoll()=>RollWithPerk(flick.RollAxis,flick.RollTurn,flick.Pace);
    Delivery RollWithPerk(float angle,float curve,float pace)=>Delivery.Roll(angle,curve,pace,level,book.force,book.touch,VelocityBonus+(EarlyHeat?2:0),book.PitchCurve+(LateBend?.05f:0));
    void NextPitchInfo(){
        if(clock<noticeUntil)return;
        if(ThirdFixture&&(EarlyHeat||LateBend)){ShowPlanAtPlate(false);return;}
        int speed=RoundToInt(Delivery.Ceiling(level,book.force)+VelocityBonus);
        int perk=book.armWorn;
        bool active=VelocityBonus>0||perk==2;
        if(!active&&trial!=0)return;
        if(!active&&book.force+book.touch==0&&level==1)return;
        string hint=active?ArmNames[perk]+"   "+(perk==2?"커브 강화":"최고 "+speed+" km/h"):
            "최고 "+speed+" km/h"+(book.touch>0?"   회전 +"+(book.touch*5)+"%":"");
        float y=topPad+(bullpen?164:218);
        var info=hint.Replace("   ","\n");
        Fill(Face(99,y+12,169,58),A(Deep,.94f),8);
        if(active)Center("ArmBadge"+perk,37,y+11,36,36);
        Text(info,active?119:99,y+11,16,active?Gold:Teal);
    }
    void ArmTabs(){
        for(int i=0;i<2;i++){
            float x=149+242*i;
            bool on=i==(showArmTitles?1:0);
            RWText(i==0?"통산 기록":"투수 칭호",x,476,22,on?Lagoon:DimType);
            if(on)Box(x-93,503,186,5,Lagoon);
            if(i==1&&book.armWorn>0)Center("ArmBadge"+book.armWorn,x+78,475,39,39);
        }
    }
    float TitleGap=>Min(106,(Bottom-605)/3);
    float TitleLine(int id)=>510+TitleGap*(id-.5f);
    void ArmTitleList(){
        for(int id=1;id<=3;id++)HonourLine(true,id,TitleLine(id),TitleGap);
    }
    void ArmBookTap(Vector2 pos,Vector2 first){
        bool Inside(float x,float y,float w,float h){
            var bounds=new Rect(x,y,w,h);
            return bounds.Contains(first)&&bounds.Contains(pos);
        }
        for(int tab=0;tab<2;tab++){
            if(Inside(27+243*tab,448,243,61)){showArmTitles=tab==1;FX(0);return;}
        }
        if(!showArmTitles)return;
        for(int i=1;i<=3;i++){
            if(!Inside(24,TitleLine(i)-TitleGap*.5f,492,TitleGap))continue;
            if(!book.KnowsPitch(i)){Notice(ArmGoals[i]+"   ·   "+ArmBonuses[i]);FX(0);return;}
            EquipArm(book.armWorn==i?0:i);return;
        }
    }
    bool EquipArm(int id){
        if(!book.KnowsPitch(id)||pendingSave)return false;
        int old=book.armWorn;
        book.armWorn=id;
        if(!Save()){
            book.armWorn=old;
            Notice("저장 실패   ·   이전 칭호를 유지합니다",4);return false;
        }
        FX(1);return true;
    }
    void StrikeoutCut(float h,float show){
        int frame=0;
        while(frame<8&&age*1000>=PumpTimings[frame])frame++;
        float baseY=H+edge+14;
        float size=Min(328,baseY-h+58);
        float hold=1-S(1.43f,1.73f,age);
        float ax=422+91*(1-show);
        if(HasHero){
            float pump=Clamp01(age*1.31f);
            float span=Min(663,2*size);
            StageActor(16,player,-1,SeasideActor.Pose.Celebrate,pump,21,ax-9,baseY+span*.56f,span,672,false,hold);
        }else Img("Fist"+frame,ax-size*.5f,baseY-size+15*(1-show),size,size,A(Wh,hold));
        float x=152-72*(1-show);
        Mark("K",x,h+7,202+19*(1-S(.09f,.29f,age)),hold);
        Text(read.swing?"헛발질 삼진":"지켜본 삼진",151,h+74,24,Wh,0,true);
        Text(Shape(delivery)+"    "+RoundToInt(delivery.speed)+" km/h",151,h+110,19,Pale,0,true);
        string after=changeSides?(m.Done&&!protect?"경기 종료":PlateReason()):streakK>1?streakK+"타자 연속 삼진":m.Outs+" 아웃";
        Text(after,151,h+157,22,Gold,0,true);
        if(!changeSides&&age>.45f)Text("다음   "+m.Order+"번 "+batters[m.Order-1],151,h+197,17,Teal,0,true);
    }
}
}
