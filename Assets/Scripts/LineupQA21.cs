#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using UnityEngine;

namespace KickAndBall {
public sealed partial class Game {
    // Model only. The caller owns QA exit and no live Game fields are changed.
    internal void LineupQA21(){
        // Decimal digits read first, second, third. 043 means #4 on second and #3 on third.
        int Bags(Match g)=>100*g.RunnerAt(1)+10*g.RunnerAt(2)+g.RunnerAt(3);
        int Before(Match g)=>100*g.LastRunnerAt(1)+10*g.LastRunnerAt(2)+g.LastRunnerAt(3);
        int Crossed(Match g){
            int list=0;
            for(int i=0;i<g.LastRuns;i++)list=10*list+g.LastScorer(i);
            return list;
        }
        bool Restored(Match g,int seed,int seat){
            var b=Match.Replay(seed,g.Assignment,seat,g.Tape);
            return b!=null&&g.Tape==b.Tape&&b.Top==g.Top&&b.Inning==g.Inning&&b.Order==g.Order&&
                b.Done==g.Done&&b.Outs==g.Outs&&b.Strikes==g.Strikes&&b.Balls==g.Balls&&
                b.Away==g.Away&&b.Home==g.Home&&b.Bases==g.Bases&&b.PlayerBase==g.PlayerBase&&
                b.Runs==g.Runs&&b.LastBases==g.LastBases&&b.LastRuns==g.LastRuns&&b.LastOrder==g.LastOrder&&
                b.LastTop==g.LastTop&&b.LastInning==g.LastInning&&b.LastOuts==g.LastOuts&&
                Bags(b)==Bags(g)&&Before(b)==Before(g)&&Crossed(b)==Crossed(g);
        }
        Match Fourth(int seed){
            var g=new Match(seed,4);
            g.StartJournal();
            g.Auto();g.Auto();g.Auto();
            return g;
        }
        int[] seeds={0,3,18,9,188,12,1,21}, initial={0,200,10,310,2,302,31,321};
        for(int mask=1;mask<=7;mask++){
            var g=Fourth(seeds[mask]);
            Check03(g.MyBat&&g.Bases==mask&&Bags(g)==initial[mask]&&Restored(g,seeds[mask],4),"KB21 starting mask "+mask);
        }
        void Plate(int mask,Result expected,int bags,int runs){
            var g=Fourth(seeds[mask]);
            if(expected==Result.Walk)for(int i=0;i<3;i++)
                Check03(g.Play(Result.Ball)==Result.Ball&&Before(g)==initial[mask]&&Bags(g)==initial[mask]&&
                    g.LastScorer(0)==0&&g.LastRuns==0,"KB21 premature walk "+i);
            var actual=g.Play(expected==Result.Walk?Result.Ball:expected);
            Check03(actual==expected&&g.LastBases==mask&&Before(g)==initial[mask]&&Bags(g)==bags&&
                Crossed(g)==runs&&Restored(g,seeds[mask],4),"KB21 plate "+mask+" "+expected);
            if(expected==Result.GroundOut)
                Check03(!g.Top&&g.Outs==0&&g.LastOuts==2&&g.LastTop&&g.Bases==0,"KB21 third out snapshot");
        }
        Plate(1,Result.GroundOut,0,0);
        Plate(5,Result.Walk,432,0);Plate(6,Result.Walk,431,0);Plate(7,Result.Walk,432,1);
        Plate(7,Result.Single,432,1);Plate(7,Result.Double,43,12);
        Plate(7,Result.Triple,4,123);Plate(7,Result.HomeRun,0,1234);
        var three=Fourth(seeds[1]);
        for(int i=0;i<2;i++)Check03(three.Play(Result.Strike)==Result.Strike&&Bags(three)==200,"KB21 strike count");
        Check03(three.Play(Result.Strike)==Result.Strikeout&&three.LastTop&&!three.Top&&
            three.LastOuts==2&&Before(three)==200&&Bags(three)==0&&Restored(three,seeds[1],4),"KB21 called third out");
        Debug.Log("KB21 DEAD four-ball forced=1 hold-third=2 third-strike=1 replay=ok");
        for(int trial=1;trial<=3;trial++){
            var g=Match.Rally(trial);
            int start=trial==1?3:trial==2?32:321;
            Check03(Bags(g)==start,"KB21 rally setup "+trial);
            g.Play(Result.HomeRun);
            Check03(g.Done&&Before(g)==start&&Bags(g)==0&&g.LastRuns==trial+1&&
                Crossed(g)==(trial==1?34:trial==2?234:1234),"KB21 rally crossing "+trial);
        }
        // Legacy scorebook fixtures. Last journal letter is the original auto
        // result, even if the final runner shortened a double or triple.
        void WalkOff(int seed,char raw,Result award,int away,int start,int bags,int runs){
            var g=new Match(seed,4);
            g.StartJournal();
            Result lastPlay=default;
            for(int i=0;!g.Done&&i<256;i++)lastPlay=g.Mine?g.Play(Result.Single):g.Auto();
            Check03(g.Done&&!g.LastTop&&g.LastInning==9&&g.Away==away&&g.Home==away+1&&
                g.Tape[g.Tape.Length-1]==raw&&lastPlay==award&&Before(g)==start&&Bags(g)==bags&&
                Crossed(g)==runs&&Restored(g,seed,4),"KB21 walk-off "+seed);
        }
        WalkOff(240,'G',Result.Single,7,643,764,3);
        WalkOff(3682,'H',Result.Double,6,310,43,1);
        WalkOff(3,'I',Result.HomeRun,6,21,0,123);

        // Shift a queue a bag at a time. Never derive expected IDs or scores
        // from Match.RunnerDestination, RunnerAt or the engine occupancy mask.
        Result[] script={Result.Ball,Result.Ball,Result.Ball,Result.Ball,Result.GroundOut,Result.Single,
            Result.Strike,Result.Strike,Result.Foul,Result.Strike,Result.Double,Result.FlyOut,
            Result.Triple,Result.GroundOut,Result.HomeRun,Result.FlyOut};
        int turns=0,replays=0,skips=0,walkOffs=0,personal=0;
        for(int role=0;role<4;role++)for(int rep=0;rep<128;rep++){
            int seed=57+811*rep,seat=1+rep%9,turn=0,cursor=rep,playerRuns=0;
            var g=role==0?new Match(seed,seat):Match.Pitching(seed,(Match.Role)role);
            g.StartJournal();
            int[] live=new int[3],prior=new int[3],home=new int[4],order={1,1},score={0,0};
            int Mask()=> (live[0]>0?1:0)|(live[1]>0?2:0)|(live[2]>0?4:0);
            while(!g.Done&&turn++<320){
                int side=g.Top?0:1,slot=order[side],inning=g.Inning,outs=g.Outs,mask=Mask(),count=0;
                Array.Copy(live,prior,3);
                bool direct=side==0&&(role==0?slot==seat:role==1?inning<=2:role==2?inning==6:inning==9);
                bool ok=g.Mine==direct;
                var play=g.Mine?g.Play(script[cursor++%script.Length]):g.Auto();
                ok&=g.LastOrder==slot&&g.LastInning==inning&&g.LastTop==(side==0)&&g.LastOuts==outs&&g.LastBases==mask;
                if(play==Result.Walk){
                    int carry=slot;
                    for(int j=0;j<3&&carry!=0;j++){int next=live[j];live[j]=carry;carry=next;}
                    if(carry!=0)home[count++]=carry;
                }else{
                    int steps=play==Result.Single?1:play==Result.Double?2:play==Result.Triple?3:play==Result.HomeRun?4:0;
                    for(int leg=0;leg<steps;leg++){
                        if(live[2]!=0)home[count++]=live[2];
                        live[2]=live[1];live[1]=live[0];live[0]=leg==0?slot:0;
                    }
                }
                for(int j=0;j<4;j++){
                    int id=j==0?slot:prior[j-1];
                    int dest=id==0?0:Array.IndexOf(home,id,0,count)>=0?4:Array.IndexOf(live,id)+1;
                    ok&=Match.RunnerDestination(j,mask,play)==dest&&g.LastScorer(j)==(j<count?home[j]:0);
                    if(j>0)ok&=g.LastRunnerAt(j)==id;
                }
                if(role==0&&side==0&&Array.IndexOf(home,seat,0,count)>=0)playerRuns++;
                score[side]+=count;
                if(play!=Result.Ball&&play!=Result.Strike&&play!=Result.Foul)order[side]=slot%9+1;
                if(play==Result.GroundOut||play==Result.FlyOut||play==Result.Strikeout)outs++;
                if(outs==3)Array.Clear(live,0,3);
                bool end=inning==9&&(side==0?outs==3&&score[1]>score[0]:outs==3||score[1]>score[0]);
                bool change=outs==3&&!end;
                ok&=g.Done==end&&g.Outs==(change?0:outs)&&g.Top==(change?side==1:side==0)&&
                    g.Inning==inning+(change&&side==1?1:0);
                int mine=role==0&&side==0?Array.IndexOf(live,seat):-1;
                ok&=g.Bases==Mask()&&g.LastRuns==count&&g.LastRbi==count&&g.Away==score[0]&&g.Home==score[1]&&
                    g.PlayerBase==(mine<0?0:1<<mine)&&g.Runs==playerRuns&&g.Order==order[g.Top?0:1]&&
                    g.RunnerAt(0)==0&&g.LastRunnerAt(4)==0&&g.LastScorer(-1)==0&&g.LastScorer(count)==0;
                for(int j=0;j<3;j++)ok&=g.RunnerAt(j+1)==live[j];
                if(g.Done||count>0||outs==3||turn%13==0){ok&=Restored(g,seed,seat);replays++;}
                if(!ok){Check03(false,$"KB21 lineup role={role} seed={seed} turn={turn} play={play}");return;}
                turns++;
            }
            Check03(g.Done&&g.Inning==9&&((g.HomeRuns[8]==-1)==g.Top),"KB21 final half "+seed);
            if(g.Top)skips++;
            else if(g.Outs<3)walkOffs++;
            personal+=playerRuns;
        }
        Check03(turns==44107&&skips==176&&walkOffs==22&&personal==130,"KB21 seeded scorebook drift");
        Debug.Log($"KB21 LINEUP games=512 turns={turns} replay={replays} skipped={skips} walkOff={walkOffs} playerRuns={personal}");
    }
}
}
#endif
