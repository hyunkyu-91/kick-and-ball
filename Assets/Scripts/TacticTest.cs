#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // What-if stress test. The pitcher samples a known rolling lane, every
    // strategy gets the same two error streams, no Focus or coach bonus.
    // Win rates here are not a prediction of real play.
    void ContrastTest(){
        string[] labels={"straight","gap","drive-gap","lane","mixed"};
        int[,] runs=new int[3,5];
        int[,] hitCount=new int[3,5];
        int[,] homeCount=new int[3,5];
        using(var file=new StreamWriter(Path.Combine(qaDir,"tactics.tsv"))){
            file.WriteLine("level\tpattern\twins\tties\tlosses\tgames\tat_bats\thits\thomers\trbi\tpoints");
            int[] levels={1,5,10};
            const int games=400;
            for(int l=0;l<levels.Length;l++)for(int policy=0;policy<labels.Length;policy++){
                int win=0,draw=0,ab=0,hits=0,home=0,rbi=0,score=0;
                for(int n=0;n<games;n++){
                    int salt=987331+7919*n;
                    var test=new Match(salt);
                    var dice=new System.Random(155141+n);
                    int prev=0;
                    for(int step=0;!test.Done&&step<280;step++){
                        if(!test.Mine){test.Auto();continue;}
                        int shade=prev!=0?prev:(test.PA+n)%2==0?-1:1;
                        float line=(.25f+.66f*(float)dice.NextDouble())*(dice.Next(2)==0?1:-1);
                        float eta=(float)(dice.NextDouble()+dice.NextDouble()-1)*.158f;
                        float error=(float)(dice.NextDouble()+dice.NextDouble()-1)*13;
                        float size=(float)(dice.NextDouble()+dice.NextDouble()-1)*29;
                        float sec=.2f+((float)dice.NextDouble()-.5f)*.129f;
                        bool avoid=policy==1||policy==4&&((test.Bases&4)!=0||test.Bases==0&&test.Outs<2&&test.Home-test.Away<=1);
                        float angle=policy==0?0:avoid||policy==2?-shade*34:line*30;
                        var v=Kick.Ray(angle+error)*((avoid?105:215)+size);
                        var k=Kick.Solve(eta,v,sec,line,levels[l],shade);
                        var r=test.Play(k.result);
                        if(r!=Result.Strike&&r!=Result.Ball&&r!=Result.Foul)prev=k.distance>0&&Abs(k.angle)>9?(int)Sign(k.angle):0;
                    }
                    Check03(test.Done&&test.Inning==9,"incomplete simulated game");
                    if(test.Away>test.Home)win++;
                    if(test.Away==test.Home)draw++;
                    ab+=test.AB;hits+=test.Hits;home+=test.HR;rbi+=test.RBI;score+=test.Away;
                }
                file.WriteLine($"{levels[l]}\t{labels[policy]}\t{win}\t{draw}\t{games-win-draw}\t{games}\t{ab}\t{hits}\t{home}\t{rbi}\t{score}");
                runs[l,policy]=rbi;hitCount[l,policy]=hits;homeCount[l,policy]=home;
            }
        }
        Check03(hitCount[0,1]>hitCount[0,2]&&homeCount[0,3]>homeCount[0,0]&&homeCount[2,3]>homeCount[0,3],"placement or growth not relevant");
        Check03(homeCount[2,3]>homeCount[2,0]*1.35f&&hitCount[2,1]>hitCount[2,2],"late-game direction has no value");
        Debug.Log($"KB03 STRATEGIES 6000 nine inning games. Rookie gap singles {hitCount[0,1]}, corner drive hits {hitCount[0,2]}, straight vs matched HR {homeCount[0,0]} vs {homeCount[0,3]}, senior matched HR {homeCount[2,3]}, mixed RBI {runs[0,4]}");
    }
}
}
#endif
