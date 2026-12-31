#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // Probe adjacent upgrades, not just a rookie versus a maxed player.
    void TrainingSteps(){
        var dice=new System.Random(304139);
        float Between(float a,float b)=>Lerp(a,b,(float)dice.NextDouble());
        int tests=0,hits=0,promoted=0,powerLoss=0,touchLoss=0,lvLoss=0,hrLoss=0;
        using(var output=new StreamWriter(Path.Combine(qaDir,"steps.tsv"))){
            output.WriteLine("case\tcost\tlv\tpower\ttouch\tshift\tlane\tangle\tlength\tseconds\ttiming\told\tnew");
            for(int i=0;i<6200;i++){
                int shift=dice.Next(2)==0?-1:1;
                float l=Between(-.94f,.94f),angle=i%5==0?l*30:Between(-43,43);
                float speed=Between(.126f,.316f),size=Between(85,246),eta=Between(-.16f,.16f);
                Vector2 d=Kick.Ray(angle)*size;
                int power=dice.Next(6),touch=dice.Next(6),lv=dice.Next(1,10);
                Kick Sim(int f,int t,int n)=>Kick.Solve(eta,d,speed,l,n,shift,f*1.25f,t*.004f,f,t);
                var prior=Sim(power,touch,lv);
                void Step(Kick k,string name,ref int loss){
                    int ok=Kick.Value(prior.result),up=Kick.Value(k.result);
                    tests++;
                    if(ok>0)hits++;
                    if(up>ok)promoted++;
                    if(up>=ok)return;
                    loss++;
                    if(prior.Homer)hrLoss++;
                    output.WriteLine($"{i}\t{name}\t{lv}\t{power}\t{touch}\t{shift}\t{l:F4}\t{angle:F3}\t{size:F2}\t{speed:F4}\t{eta:F4}\t{prior.result}\t{k.result}");
                }
                Step(Sim(power+1,touch,lv),"power",ref powerLoss);
                Step(Sim(power,touch+1,lv),"touch",ref touchLoss);
                Step(Sim(power,touch,lv+1),"level",ref lvLoss);
            }
        }
        Debug.Log($"KB03 STEPS n={tests} hits={hits} promoted={promoted} lossPower={powerLoss} lossTouch={touchLoss} lossLevel={lvLoss} lossHR={hrLoss}");
        Check03(powerLoss+touchLoss+lvLoss==0&&promoted>0,"upgrading a fully trained shot reduced an earned base");
    }
}
}
#endif
