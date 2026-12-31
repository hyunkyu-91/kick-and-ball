#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    static readonly int[] runnerSeeds21={0,3,18,9,188,12,1,21};
    static Match LoadedForTest21(int mask){
        var model=new Match(runnerSeeds21[mask],mask==0?1:4);
        model.StartJournal();
        while(!model.Mine)model.Auto();
        return model;
    }
    void BroadcastQA21(){
        int checks=0;
        foreach(int speed in new[]{30,36,41,49}){
            var ball=new Delivery{speed=speed};
            Check03(RoundToInt(Delivery.LaneKmh/ball.Travel)==speed,"KB21 delivery speed");
        }
        Check03(RoundToInt(Delivery.LaneKmh/.88f)==49&&RoundToInt(Delivery.LaneKmh/1.44f)==30,"KB21 roll readout");
        for(int mine=1;mine<=9;mine++){
            int seen=0;
            for(int order=1;order<=9;order++){
                int slot=LineupSlot21(order,true,mine);
                seen|=1<<slot;
                Check03((slot==0)==(mine==order)&&LineupSlot21(order,false,mine)==order-1,"KB21 appearance");
            }
            Check03(seen==511,"KB21 repeated appearance");
        }
        foreach(var hit in new[]{Result.Single,Result.Double,Result.Triple,Result.GroundOut,Result.FlyOut}){
            for(int mask=0;mask<8;mask++)for(int role=0;role<2;role++)for(int ver=0;ver<(hit==Result.Single?2:1);++ver){
                var g=LoadedForTest21(mask);
                if(role==1){
                    g=Match.Pitching(42,Match.Role.Starter);g.StartJournal();
                    for(int bag=3;bag>0;--bag)if((mask&(1<<(bag-1)))!=0){
                        int previous=bag;
                        for(int j=bag-1;j>0;j--)if((mask&(1<<(j-1)))!=0){previous=bag-j;break;}
                        g.Play((Result)((int)Result.Single+previous-1));
                    }
                }
                Check03(g.Bases==mask&&g.Mine,"KB21 fixture "+mask+"/"+hit);
                float threshold=FieldDecision21(hit,ver==1);
                Check03(threshold==(hit==Result.Single&&ver==1?.30f+.46f:hit==Result.FlyOut?0:
                    hit==Result.GroundOut?.995f:.30f+.53f),"KB21 clock "+hit);
                string before=g.Tape;
                Line21 early=Predicted21(g,hit,false),at=Predicted21(g,hit,true);
                Check03(early.ours==g.Ours&&early.theirs==g.Theirs&&early.bags==mask&&early.outs==g.Outs&&
                    before==g.Tape,"KB21 speculative mutation");
                g.Play(hit);
                int outs=!g.Top?3:g.Outs;
                Check03(g.Tape.Length==before.Length+1&&at.ours==g.Ours&&at.theirs==g.Theirs&&at.outs==outs&&
                    at.bags==g.Bases,"KB21 call mismatch "+mask+" "+hit+" role="+role);
                checks++;
            }
        }
        for(int mask=0;mask<8;++mask){
            var g=LoadedForTest21(mask);
            int[] prior={g.Order,g.RunnerAt(1),g.RunnerAt(2),g.RunnerAt(3)};
            g.Play(Result.Strike);g.Play(Result.Strike);
            for(int i=0;i<3;i++){
                g.Play(Result.Foul);
                Check03(g.Strikes==2&&g.Bases==mask&&g.LastRuns==0,"KB21 dead ball");
                for(int j=1;j<4;++j)Check03(prior[j]==g.RunnerAt(j),"KB21 return");
            }
            g.Play(Result.HomeRun);
            int n=0;
            for(int j=3;j>=0;j--)if(prior[j]>0){
                float when=HomeTime21(n);
                Check03(Crossings21(when-.0001f,g.LastRuns)==n&&Crossings21(when,g.LastRuns)==n+1&&
                    g.LastScorer(n)==prior[j],$"KB21 crossing mask={mask} from={j} n={n} order={prior[j]} scorer={g.LastScorer(n)} before={Crossings21(when-.0001f,g.LastRuns)} now={Crossings21(when,g.LastRuns)}");
                ++n;
            }
            Check03(Crossings21(2,g.LastRuns)==n&&n==g.LastRuns&&g.Bases==0,"KB21 end of home run");
        }
        Debug.Log("KB21 SCORE calls="+checks+" first/slide/ground/fly masks=8 offense+defense foul=24 HR=8 orders=9");
    }
}
}
#endif
