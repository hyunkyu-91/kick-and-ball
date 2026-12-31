#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using System;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    bool SeriesModel(){
        if(scenario!="seriesmodel")return false;
        if(clock<.47f)return true;
        try{SeriesRateQA();TwistCurveQA();SameGestureQA();}
        catch(Exception e){Debug.LogException(e);Check03(false,"series model error");}
        Finish03();
        return true;
    }
    void SeriesRateQA(){
        // Each PA in Match is either an at-bat or a walk. No sacrifices/HBP.
        var a=SeriesCard.Start(1,Match.Role.Kicker,4);
        SeriesLine Line(int scored,int lost,int appearances,int hits,int walks,int blasts){
            return new SeriesLine{matchId=Guid.NewGuid().ToString("N"),ours=scored,theirs=lost,turns=appearances,atBats=appearances-walks,hits=hits,homers=blasts,driven=blasts};
        }
        Check03(a.Add(Line(2,4,4,1,1,1))&&a.Add(Line(2,4,3,1,0,0)),"rate first two");
        a.choice=1;
        Check03(a.Add(Line(0,4,3,0,1,0))&&a.Valid(3,0)&&a.TeamRecord=="0승 3패"&&a.Turns==10&&a.Reached==4&&a.Interest,"OBP with 2 hits and 2 walks");
        var b=a;b.finale.atBats++;
        Check03(!b.Interest&&b.Reached==3&&a.Interest,"30 percent");
        b.second.homers=1;b.second.driven=1;
        Check03(b.Interest&&b.Homers==2&&b.Valid(3,0),"two HR qualify");
        b.finale.matchId=b.second.matchId;
        Check03(!b.Valid(3,0),"duplicate game");
        b=a;b.finale.atBats++;
        b.opener.theirs=b.second.theirs=b.finale.theirs=0;b.finale.ours=1;
        Check03(b.TeamRecord=="3승 0패"&&!b.Interest,"team success used in personal grade");
        b=a;b.second.turns=0;
        Check03(!b.Valid(3,0)&&a.Valid(3,0),"bad line changed good copy");
        for(int job=1;job<=3;job++){
            var c=SeriesCard.Start(1,(Match.Role)job,5);
            for(int j=0;j<3;j++){
                if(j==2)c.choice=2;
                var p=Line(0,9,0,0,0,0);p.pitches=12;p.outs=job==1?6:3;
                p.conceded=(job==1||j==0)?1:0;p.allowed=p.conceded;
                Check03(c.Add(p),"arm line");
            }
            Check03(c.Valid(0,3)&&c.Runs==c.RunLimit&&c.Interest&&c.TeamRecord=="0승 3패","allowed limit "+job);
            c.finale.conceded++;c.finale.allowed++;
            Check03(!c.Interest,"too many runs "+job);
        }
        Debug.Log("KB07 SCOUT 2 hits + 2 walks / 10 PA pass despite 3 defeats, 3/10 fail despite 3 wins, 2 HR pass, personal run cap 3/1/1");
    }
    void TwistCurveQA(){
        int all=0,affected=0;
        float peak=0;
        for(int force=0;force<=6;force+=3)
        for(int skill=0;skill<=6;skill++)
        for(int r=-24;r<=24;r+=2)
        for(int c=-60;c<=60;c++){
            float combo=c*.35f;
            Delivery P(float perk)=>Delivery.Roll(r,combo,1298,6,force,skill,0,perk);
            var raw=Delivery.Roll(r,combo,1298);
            var usual=P(0);var boost=P(.05f);var dual=P(.20f);
            float x=Abs(dual.Target-usual.Target);
            peak=Max(peak,x);
            if(x>.000004f||dual.Legal!=usual.Legal||boost.Legal!=usual.Legal||dual.Curved!=usual.Curved||boost.Curved!=usual.Curved||
                Abs(boost.bend-usual.bend-(usual.Curved?.05f*raw.bend:0))>.000001f||
                Abs(dual.bend-usual.bend-(usual.Curved?.20f*raw.bend:0))>.000001f)
                throw new Exception($"curve moved target or broke classification force={force} T={skill} angle={r} turn={combo} x={x}");
            if(usual.Curved)affected++;
            all++;
        }
        Debug.Log($"KB07 ARC classification and strike stable samples={all} curves={affected} straight={all-affected} maxDrift={peak} title+gift=20%");
    }
    void SameGestureQA(){
        DeskTwo(Match.Role.Kicker,1);
        CoachPick(1);LaunchFixture();AtTurn();
        Pitch();lane=0;aiming=false;
        Vector2 low=Vector2.down*100;
        Commit(low,.16f,-.285f);
        var plain=Kick.Solve(-.285f,low,.16f,0,Level);
        Check03(plain.result==Result.Strike&&kick.result==Result.Foul&&seriesLog.applied==1,"foul prevented a miss");
        Debug.Log("KB07 GRACE -285ms 100u Strike -> Foul, contacts 1");
        FinishPitch();Next();
        Check03(m.Strikes==1&&phase==Phase.Roll,"next ball");
        // Hold the same gesture and raw ability constant. Probe the boundary
        // for one short hit and one extra HR, independently of an input script.
        bool shortFound=false,longFound=false;
        int contacts=0,won=0,blast=0;
        float near=0,over=0,errorAt=0;
        for(int deg=-42;deg<=42;deg+=2){
            for(int ms=0;ms<=284;ms+=2){
                float t=ms*.001f;
                var shortD=Kick.Ray(deg)*101;
                var baseS=Kick.Solve(t,shortD,.18f,0,Level,0);
                var plusS=Kick.Solve(t,shortD,.18f,0,Level,0,0,.016f);
                if(plusS.result==Result.Single&&baseS.result!=Result.Single){
                    if(!shortFound){errorAt=t;shortFound=true;lane=0;shift=0;Commit(shortD,.18f,t);}
                    won++;
                }
                var hard=Kick.Ray(deg)*216;
                var baseH=Kick.Solve(t,hard,.201f,0,Level,0);
                var plusH=Kick.Solve(t,hard,.201f,0,Level,0,3);
                if(!baseH.Homer&&plusH.Homer){
                    if(!longFound){longFound=true;near=baseH.distance;over=plusH.distance;}
                    blast++;
                }
                contacts++;
            }
        }
        Check03(shortFound&&longFound&&seriesLog.changed&&seriesLog.applied==2&&kick.result==Result.Single,"plan did not map to same action");
        var activated=seriesLog;
        FinishPitch();Next();
        Check03(planComplete&&planReward==20&&activated.prev==seriesLog.prev&&activated.next==seriesLog.next,"short bonus");
        Debug.Log($"KB07 SAME_INPUT samples={contacts} extraSingles={won} example={errorAt*1000:F0}ms extraHR={blast} near={near:F2} over={over:F2}");
    }
}
}
#endif
