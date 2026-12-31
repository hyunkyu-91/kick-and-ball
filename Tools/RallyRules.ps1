$ErrorActionPreference='Stop'
$src=Get-Content -LiteralPath (Join-Path $PSScriptRoot '../Assets/Scripts/Match.cs') -Raw -Encoding utf8
$type=@'
namespace KickAndBall {
 public static class RallyCoverage {
    static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
    static void Stop(Action a){
        try{a();}catch(InvalidOperationException){return;}
        throw new Exception("extra appearance");
    }
    public static string Run(){
        int cases=0,clears=0,games=0;
        for(int i=1;i<=3;i++){
            for(int count=0;count<=3;count++){
                for(int foul=0;foul<5;foul++){
                    for(int type=3;type<=10;type++){
                        Match m=Match.Rally(i);
                        int a=m.Away,b=m.Home;
                        Check(m.Inning==9&&m.Top&&m.Mine&&!m.Done&&m.Outs==2&&m.HomeRuns[8]==-1&&m.AwayRuns[8]==0,"not ready");
                        Stop(()=>m.Auto());
                        for(int f=0;f<foul;f++)Check(m.Play(Result.Foul)==Result.Foul&&!m.Done&&m.Strikes==Math.Min(f+1,2)&&m.Mine,"foul");
                        for(int j=0;j<count;j++)Check(m.Play(Result.Ball)==Result.Ball&&!m.Done&&m.Balls==j+1&&m.Mine,"ball");
                        Result r=(Result)type;
                        int scored=0;
                        if(r==Result.Walk){
                            for(int j=count;j<3;j++)m.Play(Result.Ball);
                            Check(m.Play(Result.Ball)==r,"walk");
                            scored=i==3?1:0;
                        }else if(r==Result.Strikeout){
                            while(m.Strikes<2)m.Play(Result.Strike);
                            Check(m.Play(Result.Strike)==r,"strikeout");
                        }else{
                            Check(m.Play(r)==r,"direct");
                            scored=r==Result.HomeRun?i+1:r>=Result.Single&&r<=Result.Triple?Math.Min(i,type-4):0;
                        }
                        Check(m.LastInning==9&&m.LastTop&&m.LastOuts==2&&m.Inning==9&&m.Top&&m.Done&&!m.Mine&&m.PA==1,"terminal");
                        Check(m.Away==a+scored&&m.AwayRuns[8]==scored&&m.Home==b&&m.HomeRuns[8]==-1&&m.RBI==scored&&m.LastRuns==scored,"score");
                        Check(m.HR==(r==Result.HomeRun?1:0)&&m.AB==(r==Result.Walk?0:1),"stats");
                        bool success=r>=Result.Single&&r<=Result.HomeRun&&(i==1||i==2&&r>=Result.Double||r==Result.HomeRun);
                        Check((m.Away>m.Home)==success,"target");
                        Stop(()=>m.Play(Result.HomeRun));Stop(()=>m.Auto());
                        if(success)clears++;
                        cases++;
                    }
                }
            }
        }
        for(int k=0;k<2000;k++){
            var m=new Match(k);
            while(!m.Done){
                if(!m.Mine)m.Auto();
                else {m.Play(Result.Foul);m.Play(Result.Foul);m.Play(Result.Foul);m.Play(Result.Strike);}
            }
            Check(m.PA>=3&&m.Hits==0&&m.Inning==9,"normal dropped");
            games++;
        }
        return "RALLY PASS "+cases+" terminal paths, "+clears+" target successes. No duplicate score. Regular first-out through ninth PASS "+games+" games.";
    }
 }
}
'@
Add-Type -TypeDefinition ($src+[Environment]::NewLine+$type)
[KickAndBall.RallyCoverage]::Run()
