# Compile the unchanged route methods in memory. No Unity or user profile startup.
$ErrorActionPreference="Stop"
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$managed=Join-Path $root 'Build/Windows-KB19/KickAndBall_Data/Managed'
$core=Join-Path $managed 'UnityEngine.CoreModule.dll'
$game=Join-Path $managed 'Assembly-CSharp.dll'
[void][System.Reflection.Assembly]::LoadFrom($core)
[void][System.Reflection.Assembly]::LoadFrom($game)
function Read-Section([string]$path,[string]$from,[string]$to){
   $txt=[IO.File]::ReadAllText((Join-Path $PSScriptRoot $path))
   $i=$txt.IndexOf($from);$j=$txt.IndexOf($to,$i+1)
   if($i -lt 0 -or $j -lt 0){throw "Missing code $path $from"}
   $txt.Substring($i,$j-$i)
}
$program='using UnityEngine;using static UnityEngine.Mathf;using KickAndBall;public static class FieldRouteCheck19 {'
$program+=Read-Section '../Assets/Scripts/Perimeter.cs' 'const float WallRadius' 'void WatchBall('
$program+=Read-Section '../Assets/Scripts/Flight.cs' 'static readonly Vector2[] path' 'void FieldSupport('
$program+=Read-Section '../Assets/Scripts/RelayView.cs' 'static readonly Vector2 receiver=' 'static float BagRun'
$program+=Read-Section '../Assets/Scripts/RelayView.cs' 'const float ReleaseAfter=' 'static readonly string[] exchangeArt'
$program+=@'
    static void Check03(bool ok,string why){if(!ok)throw new System.Exception(why);}
    public static string Run(){
'@
$program+=Read-Section '../Assets/Scripts/TouchAudit.cs' 'foreach(var shot in new[]{' 'Debug.Log("KB19 COVER'
$program+=@'
        int shots=0,pitcher=0,ball=0,support=0,runner=0,relay=0,home=0;
        for(int sh=-1;sh<2;sh++)for(int a=-45;a<=45;a+=3)for(int d=10;d<=95;d+=5){
           var end=Kick.Home+Kick.Ray(a)*(10*d);
           int nearest=0;
           for(int j=1;j<8;j++)if((Kick.Defender(j,sh)-end).sqrMagnitude<(Kick.Defender(nearest,sh)-end).sqrMagnitude)nearest=j;
           foreach(var outcome in new[]{Result.Single,Result.Double,Result.FlyOut,Result.GroundOut,Result.HomeRun}){
             if((outcome==Result.HomeRun)!=(d>=90)||outcome==Result.GroundOut&&d>46)continue;
             var shot=new Kick{result=outcome,who=nearest,duration=.54f+.014f*d,distance=d,landing=end};
             int covers=0,handling=0,second=0;
             bool solo=CarryFirst(shot);
             if(shot.Homer)home++;
             for(int id=0;id<8;id++){
               var route=ReadFlight(shot,sh,id);
               var start=Kick.Defender(id,sh);
               if(route.job==Duty.Ball||route.job==Duty.Chase)handling++;
               if(route.job==Duty.Second)second++;
               if(route.job==Duty.Bag){
                 covers++; if(id==0)pitcher++;
                 if(shot.Ground)relay++;
                 float due=shot.duration+(shot.Ground?.5f:0);
                 Check03(id!=shot.who&&OnTrack(route,start,route.Progress(due),id)==route.goal,"cover missed");
                 Check03(!shot.Ground||id==(shot.who==1?0:1),"wrong relay");
               }
               float seen=-1;
               for(int frame=0;frame<=54;frame++){
                   float t=frame*(1f/30),p=route.Progress(t);
                   Check03(p>=seen&&p<=1,"backwards");seen=p;
                   var pos=OnTrack(route,start,p,id);
                   Check03((pos-Kick.Home).magnitude<=PlayerRadius+.01f,"outside");
                   int action=Approach19(id,route,Vector2.Distance(Grass(start),Grass(route.goal)),p,t);
                   Check03(action>=0&&action<11,"cel");
                   if(action>=3)runner++;
                   else if(route.job==Duty.Ball)ball++;
                   else support++;
                   if(route.job==Duty.Watch)Check03(action<3,"watch sprint");
               }
             }
             Check03(handling==1&&covers==((shot.Homer||solo)?0:1)&&second==1,"role count");
             shots++;
           }
        }
        int playable=0,fielding=0,backup=0,pop=0,pitcherRelay=0,air=0,deep=0,soloBack=0,fly=0;
        for(int sh=-1;sh<=1;sh++)for(int a=-45;a<=45;a+=3)
        foreach(int length in new[]{57,101,151,174,202})
        foreach(float miss in new[]{.013f,.053f,.089f,.103f,.112f,.119f,.135f,.178f})
        foreach(float curve in new[]{-21f,0,21f}){
            var shot=Kick.Solve(miss,Kick.Ray(a)*length,.18f,.21f,1,sh,bend:curve);
            if(shot.Homer||shot.result==Result.Strike||shot.result==Result.Foul)continue;
            playable++;
            bool solo=CarryFirst(shot);
            int bags=0,owner=0;
            for(int i=0;i<8;i++){
                var r=ReadFlight(shot,sh,i);
                if(r.job==Duty.Ball){
                    owner++;
                    Check03(i==shot.who&&r.goal==shot.landing,"owner");
                }
                if(i==0&&solo){
                    Check03(r.job==Duty.Shade&&r.goal.x>receiver.x,"solo backup turned away");
                    soloBack++;
                }
                if(i==0&&shot.who==2&&!shot.Ground&&shot.distance<=48){
                    Check03(r.job==Duty.Shade&&r.goal.x>Kick.Home.x,"shallow backup");
                }
                if(i==1&&shot.who!=0&&shot.who!=1&&!shot.Ground&&
                    (shot.who==7||(shot.distance>48&&shot.landing.x>=Kick.Home.x+106))){
                    Check03(r.job==Duty.Shade&&FirstCover19(shot)==0,"right support");
                    if(shot.who!=7)deep++;
                }
                if(r.job!=Duty.Bag)continue;
                bags++;
                if(shot.who==1){
                    Check03(i==0,"first cannot receive its own throw");
                    fielding++;
                    if(shot.Ground)pitcherRelay++;
                }
                if(shot.who==7&&!shot.Ground){
                    Check03(i==0,"no pitcher on right field cover");
                    backup++;
                }
                if(shot.who==2&&shot.distance<=48){
                    Check03(i==1,"first chasing a shallow pop to second");
                    pop++;
                    if(!shot.Ground)air++;
                    if(shot.result==Result.FlyOut)fly++;
                }
                if(!shot.Ground)Check03((r.goal-shot.landing).magnitude>75,"overlap");
                var due=shot.Ground?shot.duration+FirstOut-.17f:shot.duration;
                Check03(r.arrive<=due&&OnTrack(r,Kick.Defender(i,sh),r.Progress(due),i)==r.goal,"arrival");
                if(shot.Ground||(shot.landing-receiver).sqrMagnitude>=76*76)Check03(r.goal==receiver,"wrong base");
                else Check03((r.goal-receiver).magnitude<=76.01f,"cover too far");
                if(i==0){
                    var start=Kick.Defender(i,sh);
                    float last=start.x;
                    for(int n=1;n<=45;n++){
                        float t=r.arrive*n/45;
                        var foot=OnTrack(r,start,r.Progress(t),i);
                        Check03(foot.x>=last-.001f,"pitcher wrong way");
                        last=foot.x;
                    }
                }
            }
            Check03(owner==1&&bags==(solo?0:1),"role duplication");
        }
        Check03(pitcherRelay>0&&backup>0&&pop>0&&air>0&&fly>0&&soloBack>0,$"not exercised pop={pop} air={air} fly={fly} solo={soloBack}");
        return $"PASS Kick.Solve playable={playable} firstFields={fielding} pitcherRelay={pitcherRelay} rightBackup={backup} shallowSecond={pop} nonGround={air} flyout={fly} soloBackup={soloBack} deepOther={deep}\nPASS synthetic shots={shots} home={home} pitcherCover={pitcher} relay={relay} approachStates={runner+ball+support} trackRun={runner} support={support}";
    }
}
'@
Add-Type -TypeDefinition $program -ReferencedAssemblies $core,$game,(Join-Path $PSHOME "ref/netstandard.dll")
[FieldRouteCheck19]::Run()
