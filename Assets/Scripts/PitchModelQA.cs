#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    void TestArms(){
        var closer=Match.Pitching(0,Match.Role.Closer,true);
        for(int i=0;i<4;i++)closer.Play(Result.Ball);
        for(int i=0;i<2;i++)closer.Play(Result.Foul);
        closer.Play(Result.Foul);closer.Play(Result.Strike);
        closer.Play(Result.Double);closer.Play(Result.HomeRun);closer.Play(Result.GroundOut);closer.Play(Result.FlyOut);
        Check03(closer.Done&&closer.Pitches==12&&closer.Retired==3&&closer.Faced==6&&closer.Walked==1&&closer.Ks==1&&closer.Allowed==2&&closer.Conceded==3&&closer.Ours==3&&closer.Theirs==5&&closer.PA==0&&closer.RBI==0,"one run exhibition");
        Check03(new Delivery{straight=-1}.Legal&&!new Delivery{straight=-1.0001f}.Legal&&new Delivery{straight=1}.Legal,"paint boundary");
        int losses=0,mid=0,closing=0,lateWin=0,skips=0,tied=0,noSwing=0;
        for(int i=0;i<1024;i++){
            for(int j=1;j<=3;j++){
                var a=Match.Pitching(i,(Match.Role)j);
                int loops=0,n=0;
                while(!a.Done&&loops++<512){
                    if(a.MyPitch){
                        Check03(a.Top&&a.Mine&&!a.MyBat&&(j==1?a.Inning<=2:j==2?a.Inning==6:a.Inning==9),"role leaked across half");
                        a.Play(Result.Strike);n++;
                    }else a.Auto();
                }
                int outs=j==1?6:3;
                Check03(a.Done&&a.Inning==9&&a.Retired==outs&&a.Faced==outs&&a.Ks==outs&&a.Pitches==n&&n==outs*3&&
                    a.Allowed==0&&a.Walked==0&&a.Conceded==0&&a.PA+a.AB+a.Hits+a.RBI+a.Runs+a.HR==0,"pitch record leak");
                if(j==1&&a.Ours<a.Theirs)losses++;
                if(j==2)mid++;
                if(j==3){closing++;if(a.HomeRuns[8]<0)skips++;if(a.Ours==a.Theirs)tied++;if(a.Ours>a.Theirs&&!a.LastTop&&a.LastRuns>0)lateWin++;}
            }
            var wide=Delivery.Roll(44,0,900);
            var watch=PlateRead.Judge(wide,default,i,1,0,0);
            if(!watch.swing&&watch.Outcome==Result.Ball)noSwing++;
        }
        Check03(losses>0&&lateWin>0&&tied>0&&skips>0&&noSwing==1024,"final branch missing");
        Debug.Log($"KB06 ROLE starter clean losses={losses} middle={mid} closer={closing} skips={skips} ties={tied} walkOff={lateWin} wide={noSwing}");
        using(var csv=new StreamWriter(Path.Combine(qaDir,"pitchmodel.csv"))){
            csv.WriteLine("style,games,rolls,allowed,conceded,walks,strikeouts,homers,watch,whiff,fouls,hitters,bad");
            for(int style=0;style<=6;style++){
                int allowed=0,runs=0,walk=0,ks=0,hr=0,n=0,watch=0,miss=0,foul=0,bf=0,bad=0;
                const int games=1000;
                for(int i=0;i<games;i++){
                    var a=Match.Pitching(i,Match.Role.Starter);
                    Battery log=default;
                    int loops=0;
                    while(!a.Done&&loops++<512){
                        if(!a.MyPitch){
                            if(a.Retired==6)break;
                            a.Auto();continue;
                        }
                        int turn=log.count;
                        float sign=(turn%2==0)?1:-1;
                        int mood=turn%4;
                        var p=style==0?Delivery.Roll(0,0,1350):
                              style==1?Delivery.Roll(19*sign,0,1350):
                              style==2?Delivery.Roll(-2,0,340):
                              style==3?Delivery.Roll(20*sign,0,mood<2?1280:370):
                              style==4?Delivery.Roll(sign*3,sign*14,mood%3==2?390:1090):
                              style==5?Delivery.Roll(20,0,1310):
                              Delivery.Roll(sign*(mood==0?21:1),mood==0?0:sign*(mood==3?18:12),mood%3==2?290:1240);
                        var hit=PlateRead.Judge(p,log,i,a.Order,a.Balls,a.Strikes);
                        log.Add(p);
                        if(!hit.swing)watch++;
                        if(hit.swing&&!hit.contact)miss++;
                        if(hit.Outcome==Result.Foul)foul++;
                        if(hit.Outcome==Result.HomeRun)hr++;
                        a.Play(hit.Outcome);
                    }
                    if(a.Retired!=6)bad++;
                    n+=a.Pitches;walk+=a.Walked;ks+=a.Ks;allowed+=a.Allowed;runs+=a.Conceded;bf+=a.Faced;
                    Check03(a.Faced==a.Retired+a.Allowed+a.Walked,"face count");
                }
                csv.WriteLine($"{style},{games},{n},{allowed},{runs},{walk},{ks},{hr},{watch},{miss},{foul},{bf},{bad}");
                Debug.Log($"KB06 STYLE {style} pitches={n*.001f:F1} hits={allowed*.001f:F2} runs={runs*.001f:F2} walk={walk} K={ks} HR={hr} whiff={miss} stalled={bad}");
                Check03(bad==0,"too many pitches");
            }
        }
    }
}
}
#endif
