#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    void PitchControlAudit(){
        HookCases();
        int straight=0,turns=0,straightMiss=0,hooks=0,regress=0,stopped=0,seen=0;
        float maxTarget=0,maxDraw=0,maxCurveDrift=0,topError=0;
        int[] rates={15,20,30,45,60,90,120,144};
        using(var output=new StreamWriter(Path.Combine(qaDir,"release.csv"))){
            output.WriteLine("rate,input,hold,turn,speed,aim,bend,legal");
            foreach(int hz in rates)foreach(float d in new[]{.155f,.225f,.304f,.415f})
            foreach(int side in new[]{-1,1})foreach(bool hold in new[]{false,true})
            foreach(float angle in new[]{0f,2f,6f,11f,17f,21f,24f,26f,28f,32f,45f})
            foreach(bool arc in new[]{false,true}){
                var launch=new Vector2(270,Bottom-111);
                var pace=new Flick();
                Vector2 Make(float u){
                    if(!arc)return launch+Kick.Ray(angle*side)*(u*190);
                    return launch+new Vector2(side*(115*u*u*u-100*u),-215*u);
                }
                float lead=hold?.68f:0;
                pace.Begin(launch,0);
                for(int i=1;i<hz*lead;i++)pace.Move(launch,i/(float)hz);
                for(int i=1;i<d*hz;i++)pace.Move(Make(i/(d*hz)),lead+i/(float)hz);
                pace.Move(Make(1),lead+d);
                pace.Move(Make(1),lead+d+1f/hz,true);
                Check03(pace.Valid,"valid stroke refused");
                var delivery=Delivery.From(pace,1,0,0);
                var upgraded=Delivery.From(pace,10,6,6);
                var dest=RollPoint(delivery,1,out var diam);
                maxDraw=Max(maxDraw,Abs(dest.x-270-delivery.Target*HalfZone),Abs(dest.y-PlateGround));
                maxTarget=Max(maxTarget,Abs(upgraded.Target-delivery.Target));
                if(upgraded.Legal!=delivery.Legal||upgraded.speed+.001f<delivery.speed||Abs(upgraded.bend)<Abs(delivery.bend))regress++;
                if(arc){
                    if(angle!=0)continue;
                    turns++;
                    if(side*delivery.bend>.08f&&side*delivery.Target>.13f)hooks++;
                    float last=delivery.Lane(.40f)/.40f;
                    maxCurveDrift=Max(maxCurveDrift,Abs(last-delivery.straight));
                }else{
                    straight++;float refAim=Clamp(2.4f*Sin(side*angle*Deg2Rad),-1.82f,1.82f);
                    topError=Max(topError,Abs(delivery.Target-refAim));
                    if(Abs(delivery.Target-refAim)>.001f||delivery.Legal!=(angle<=24f))straightMiss++;
                }
                output.WriteLine($"{hz},{angle*side},{hold},{arc},{delivery.speed:F3},{delivery.Target:F5},{delivery.bend:F5},{delivery.Legal}");
                pace.Begin(launch,0);pace.Move(Make(1),d);pace.Move(launch,d+.03f,true);if(!pace.Valid)stopped++;
                seen++;
            }
        }
        int whiff=0,takes=0,inside=0,late=0;
        for(int n=0;n<400;n++){
            var p=new Delivery{straight=.23f,bend=.85f,speed=54};
            var q=new Delivery{straight=.23f,bend=-.45f,speed=54};
            var a=PlateRead.Judge(p,default,n,3,0,0);
            var b=PlateRead.Judge(q,default,n,3,0,0);
            // Both balls are identical during the read. A swing choice must
            // never use the final location before the hook becomes visible.
            Check03(a.swing==b.swing&&a.guess==b.guess&&a.lag==b.lag,"early read sees future");
            if(a.swing&&!a.contact&&a.Outcome==Result.Strike)whiff++;
            if(!a.swing&&a.Outcome==Result.Ball)takes++;
            if(!b.swing&&b.Outcome==Result.Strike)inside++;
            if(a.Outcome!=b.Outcome)late++;
        }
        Debug.Log($"KB06 INPUT straight={straight} bad={straightMiss} maxAim={topError:F6} hooks={hooks}/{turns} return={stopped}/{seen} movedAfterUpgrade={regress}");
        Debug.Log($"KB06 ARC upgradeEnd={maxTarget:F6} draw={maxDraw:F5} lead={maxCurveDrift:F6} early=400 different={late} whiff={whiff} take={takes} watchedStrike={inside}");
        Check03(straightMiss==0&&turns==hooks&&regress==0&&stopped==seen&&maxDraw<.001f&&maxTarget<.00001f&&maxCurveDrift<.001f&&whiff>0&&takes>0&&inside==takes&&late>100,"pitch mechanics");
    }
    void IntervalAudit(){
        const int total=1000;
        using(var f=new StreamWriter(Path.Combine(qaDir,"role-times.csv"))){
            f.WriteLine("role,seed,opportunities,direct_throws,wait_first,prior_first,legacy_auto1,auto3,direct_seconds,projected3,team_runs,opponent_runs,mine_allowed,ks,walks");
            for(int test=0;test<7;test++){
                int seat=test==0?1:test==1?4:9;
                var job=test<3?Match.Role.Kicker:test==3||test==6?Match.Role.Starter:test==4?Match.Role.Middle:Match.Role.Closer;
                string label=test<3?"Kicker"+seat:test==6?"Straight":job.ToString();
                var rolls=new List<int>();var times=new List<float>();var waits=new List<float>();var thirds=new List<float>();
                int missed=0,overflow=0,wins=0,allowed=0,runs=0,fly=0;
                for(int i=0;i<total;i++){
                    var rng=new System.Random(i*7+71);
                    float Next()=> (float)rng.NextDouble();
                    m=test<3?new Match(i,seat):Match.Pitching(i,job);
                    phase=Phase.Auto;last="";pitchMode=m.OnStaff;
                    var prior=default(Battery);
                    int steps=0,turns=0,throws=0;
                    float normal=.14f,shorter=.14f,first=-1,direct=0;
                    while(!m.Done&&steps++<500){
                        if(!m.Mine){
                            int scored=m.Runs;autoResult=m.Auto();last="play";runnerScored=m.Runs!=scored;
                            quick=false;normal+=BroadcastDuration();
                            quick=true;shorter+=BroadcastDuration();
                            continue;
                        }
                        if(first<0)first=shorter;
                        if(m.MyBat){
                            // Same out at every user appearance to isolate the
                            // batting order. This is not a claim about hit rate.
                            m.Play(Result.GroundOut);turns++;throws++;
                            direct+=.80f+1.99f+.12f+1.22f+1.36f+.48f;
                            continue;
                        }
                        int index=prior.count;
                        float side=index%2==0?1:-1;
                        int style=index%5;
                        float angle=(style==1||style==4?0:17+Next()*8)*side;
                        float spin=(style==1||style==4?12+Next()*8:0)*side;
                        var delivery=test==6?Delivery.Roll(0,0,1370):
                            Delivery.Roll(angle,spin,style==1||style==3?360+Next()*230:940+Next()*450);
                        var reading=PlateRead.Judge(delivery,prior,343+i,m.Order,m.Balls,m.Strikes);
                        prior.Add(delivery);throws++;
                        kick=reading.flight;
                        var value=m.Play(reading.Outcome);
                        bool end=value!=Result.Ball&&value!=Result.Foul&&value!=Result.Strike;
                        if(end)turns++;
                        if(value==Result.HomeRun)fly++;
                        // Fixed response budget, actual animation lengths.
                        direct+=(index==0?.85f:.48f)+delivery.Travel+(reading.Live?.15f+kick.duration+FieldTail:.34f)+(end?.68f:.38f);
                    }
                    if(!m.Done)overflow++;
                    if(turns==0)missed++;
                    if(m.Ours>m.Theirs)wins++;
                    allowed+=m.Conceded;runs+=m.Theirs;
                    float oldFirst=first;
                    if(job==Match.Role.Middle||job==Match.Role.Closer){
                        shorter+=ReliefIntro-first;first=ReliefIntro;
                    }
                    rolls.Add(throws);waits.Add(first);thirds.Add(shorter);times.Add(direct+shorter);
                    f.WriteLine($"{label},{i},{turns},{throws},{first:F2},{oldFirst:F2},{normal:F2},{shorter:F2},{direct:F2},{direct+shorter:F2},{m.Ours},{m.Theirs},{m.Conceded},{m.Ks},{m.Walked}");
                }
                rolls.Sort();times.Sort();waits.Sort();thirds.Sort();
                Debug.Log($"KB06 PACE {label} sample={total} absent={missed} turns50/90={rolls[499]}/{rolls[899]} first={waits[499]:F1} auto3={thirds[499]:F1} sec50/90={times[499]:F1}/{times[899]:F1} wins={wins} allow={allowed} HR={fly} bad={overflow}");
                Check03(missed+overflow==0,"lost direct role");
            }
        }
    }
}
}
#endif
