using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    int spirit;
    bool focused, usedFocus;
    bool HasMeter=>!pitchMode&&!practice&&!clutch;
    bool Charged=>HasMeter&&spirit>=3;
    float slowed=>focused&&phase==Phase.Roll?S(.41f,.73f,dropTime):0;
    int contactPower=>focused?4:0;
    bool assistSpent;
    float readyY=>Max(694,Bottom-217);
    void SpendFocus(){
        if(offerCall||!Charged||phase!=Phase.Ready)return;
        focused=usedFocus=true;spirit=0;
        FX(10,.76f);
        if(qa)Debug.Log("KB03 FOCUS active");
        Pitch();
    }
    void BuildSpirit(bool ended){
        if(!HasMeter)return;
        int before=spirit;
        assistSpent=focused&&result!=Result.Ball;
        if(assistSpent)focused=false;
        if(!usedFocus){
            if(ended||result==Result.Ball)spirit++;
            if(result==Result.Single&&kick.placed)spirit++;
            spirit=Min(3,spirit);
        }
        if(!usedFocus&&spirit==3&&before<3)FX(1,.54f);
        if(qa)Debug.Log($"KB03 METER {before}->{spirit} hold={focused} used={usedFocus} spent={assistSpent}");
        if(ended)focused=false;
    }
    void Energy(float y){
        if(!HasMeter)return;
        bool on=focused||Charged;
        Text(focused?"유지 중":"집중",270,y-16,16,on?Gold:Pale);
        for(int j=0;j<3;j++){
            float x=243+j*27;
            Tape(x,y+7,27,11,focused||j<spirit?Gold:Line);
            if(on&&j<spirit)Tape(x,y+4,24,3,A(Wh,.64f+.32f*Sin(clock*8+j)));
        }
    }
    void Concentrate(){
        if(!focused)return;
        float t=age;
        float enter=EaseOut(0,.12f,t),leave=S(.48f,.7f,t);
        // Brief eye cut-in stays below the pitcher and leaves before the ball rolls.
        if(t<.7f){
            float cx=270+567*(1-enter)-560*leave;
            var pivot=GUI.matrix;
            Pivot(new Vector2(cx,571),-5);
            Box(cx-280,497,560,151,Deep);
            Box(cx-277,502,554,141,Gold);
            GUI.color=Color.white;
            if(HasHero){
                var look=hero.Draw(37,player,-1,SeasideActor.Pose.Resolve,.68f,18,.213f,1.55f,768,true);
                GUI.DrawTextureWithTexCoords(new Rect(cx-270,505,540,135),look,new Rect(.163f+.058f*t,.422f,.675f,.169f));
            }else GUI.DrawTextureWithTexCoords(new Rect(cx-270,505,540,135),Tex("Duel"),new Rect(.055f+.031f*t,.314f,.412f,.2424f));
            Tape(cx+126,639,217,48,Gold);Text("집중 킥",cx+126,636,28,Ink);
            GUI.matrix=pivot;
        }
        float k=slowed;
        if(k<=0)return;
        Img("Fade",0,655,540,305+edge,A(Blue,.4f*k));
        for(int i=0;i<26;i++){
            float a=PI*2*(i*.03846f+.346f);
            Vector2 d=new Vector2(Cos(a),Sin(a));
            Vector2 o=new Vector2(270+lane*106,622);
            float u=Repeat(clock*1.4f+i*.7245f,1);
            Vector2 p=o+(300-u*133)*d;
            Bar(p,p+(25+65*u)*d,1+(i%2),A(i%2==0?Wh:Gold,k*.41f*Sin(u*PI)));
        }
    }
    string ChargeHint=>focused?"볼을 지켜봐서 집중이 유지됐어요":Charged&&m.PA==0?"홈런 5구 보상   ·   첫 타석 집중 킥":Charged?"집중 킥   ·   공이 느려지고 최대 비거리 +4 m":SwipePrompt();
    void RunStamp(){
        if(practice||m.LastRuns==0||HomeScene21)return;
        int old=m.Away-m.LastRuns;
        bool tied=m.Away==m.Home,lead=m.Away>m.Home&&old<=m.Home;
        string call=tied?"동점":lead?(old<m.Home?"역전":old==0?"선취":"리드"):m.Away<m.Home?"추격":"추가 득점";
        float y=TrackingField?topPad+109:Min(167,topPad+153);
        float x=134-(1-EaseOut(0,.19f,age))*273;
        float stretch=1+.035f*Sin(S(0,.31f,age)*PI);
        Tape(x,y,241*stretch,42,Ink);Tape(x-2,y-2,240*stretch,39,Gold);
        Text(call+"   +"+m.LastRuns+"점",x,y-4,21,Ink);
    }
}
}
