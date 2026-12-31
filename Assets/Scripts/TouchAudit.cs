#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    void PartialFrameAudit(){
        int n=0,oldLoss=0,afterLoss=0,stale=0,drift=0,softError=0;
        float worst=0;
        foreach(float step in new[]{1f/15, .055f,1f/20,1f/30,1f/45,1f/60,1f/90,1f/120,1f/144})
        foreach(float row in driveLine)
        for(int offset=0;offset<24;offset++){
            const float stroke=.190f;
            Vector2 dir=Kick.Ray(row*30);
            foreach(int pattern in new[]{0,1,2}){
                var old=new Flick();var now=new Flick();
                var p=new Vector2(269,835);
                old.Begin(p,0);now.Begin(p,0);
                float len=pattern==2?112:225;
                float stop=pattern==1?.20f:0;
                float shift=step*offset/24;
                int frames=CeilToInt((stroke+stop)/step)+2;
                for(int i=1;i<=frames;i++){
                    float t=step*i;
                    float u=Clamp01((t-step*frames+shift+stop+stroke)/stroke);
                    var at=p+dir*(len*u);
                    old.Move(at,t);now.Move(at,t,i==frames);
                }
                if(pattern==1){if(now.Pace>260)stale++;continue;}
                if(pattern==2){if(!now.Valid||now.Vector.magnitude>=Kick.CutLimit)softError++;continue;}
                float error=Abs(Kick.Aim(now.Vector)-row*30);
                if(error>.01f)drift++;
                if(!Kick.Solve(0,old.Vector,old.Seconds,row,1).Homer)oldLoss++;
                if(!Kick.Solve(0,now.Vector,now.Seconds,row,1).Homer)afterLoss++;
                worst=Max(worst,Abs(now.Pace-len/stroke));
                n++;
            }
        }
        Debug.Log($"KB05 LIFT cases={n} oldDrop={oldLoss} newDrop={afterLoss} held={stale} short={softError} drift={drift} maxDelta={worst:F1}");
        Check03(afterLoss==0&&stale==0&&softError==0&&drift==0,"partial frame release");
    }
    void StrokeAudit(){
        int samples=0;
        var g=new Flick();
        foreach(int hz in new[]{15,20,30,45,60,90,120,144}){
            foreach(float wait in new[]{0,.24f,1.5f}){
                foreach(float angle in new[]{-34,-19,0,19,34}){
                    foreach(int len in new[]{106,112,120,218}){
                        Vector2 o=new Vector2(278,829),d=Kick.Ray(angle)*len;
                        g.Begin(o,0);
                        for(int j=1;j<=RoundToInt(hz*wait);j++)g.Move(o,wait*j/RoundToInt(hz*wait));
                        int steps=Max(3,RoundToInt(hz*.2f));
                        for(int j=1;j<=steps;j++)g.Move(o+d*((float)j/steps),wait+j*.2f/steps);
                        g.Move(o+d,wait+.2f+1f/hz);
                        Check03(g.Valid&&Abs(Kick.Aim(g.Vector)-angle)<.1f,"straight angle "+hz);
                        Check03(Abs(g.Pace-len/.2f)<6 && (g.Vector.magnitude<Kick.CutLimit)==(len<136),"speed drift "+hz+" "+len+" "+g.Pace);
                        samples++;
                    }
                }
            }
            foreach(int side in new[]{-1,1}){
                foreach(float speed in new[]{.075f,.1f,.2f,.27f}){
                    g.Begin(Vector2.zero,0);
                    var goal=Kick.Ray(side*34)*112;
                    int steps=Max(2,RoundToInt(speed*hz));
                    for(int j=1;j<=steps;j++)g.Move(goal*j/steps,speed*j/steps);
                    g.Move(goal,speed+1f/hz);
                    var drillHit=Kick.Solve(0,g.Vector,g.Seconds,.84f*side,1,-side,bend:g.Turn);
                    Check03(drillHit.placed&&drillHit.result==Result.Single,"drill guide consistency "+hz+" "+speed);
                }
                int n=Max(3,RoundToInt(hz*.24f));
                g.Begin(Vector2.zero,0);
                for(int j=1;j<=n;j++){
                    float u=(float)j/n;
                    g.Move(new Vector2(72*side*u*u*u,-190*u),.24f*u);
                }
                Check03(g.Turn*side>3&&Kick.Aim(g.Vector)*side>24,"hook "+hz);
                g.Move(Vector2.zero,.30f);Check03(!g.Valid,"return");
                g.Move(new Vector2(5,-165),.46f);
                g.Move(new Vector2(6,-82),.59f);
                Check03(!g.Valid,"downward flick");
            }
        }
        PartialFrameAudit();
        Debug.Log("KB04 FLICK straight="+samples+" target=64 hook=16 return=16 downward=16 rates=15..144");
        int fieldCount=0,legacy=0,flies=0,chases=0;
        int[] routes=new int[3];
        float closest=1000;
        for(int i=0;i<3;i++)for(int a=-45;a<=45;a++)for(int d=320;d<=950;d+=5){
            int shade=i-1;
            var shot=new Kick{landing=Kick.Home+Kick.Ray(a)*d, distance=d*.1f,result=d>=900?Result.HomeRun:Result.FlyOut};
            float near=999;
            for(int id=0;id<8;id++){
                float dist=Vector2.Distance(shot.landing,Kick.Defender(id,shade));
                if(dist<near){shot.who=id;near=dist;}
            }
            if(!shot.Homer&&near>45+(.54f+shot.distance*.014f)*78)shot.result=Result.Double;
            if(shot.result==Result.FlyOut){flies++;if(d>=WallRadius)legacy++;}
            shot.duration=.54f+shot.distance*.014f;
            int main=0,back=0;
            for(int id=0;id<8;id++){
                var route=ReadFlight(shot,shade,id);
                if(route.job==Duty.Chase||route.job==Duty.Ball)main++;
                if(route.job==Duty.Back)back++;
                if(shot.Homer&&id==shot.who){
                    Check03(id>=5&&route.job==Duty.Chase&&route.arrive<shot.duration,"chase assignment");
                    routes[id-5]++;chases++;
                }
                if(shot.Homer)Check03(route.job!=Duty.Ball&&route.job!=Duty.Bag,"home run fielded");
                if(!shot.Homer&&shot.who==2&&shot.distance<=48&&id==1)
                    Check03(route.job==Duty.Bag,"first left on a shallow pop to second");
                if(route.job==Duty.Bag&&shot.result==Result.FlyOut)
                    Check03((route.goal-shot.landing).magnitude>75,"cover crowding catch");
                if(route.job==Duty.Ball&&shot.result==Result.FlyOut)
                    Check03(route.arrive<=shot.duration&&id==shot.who,"fly timing");
                var startAt=Kick.Defender(id,shade);
                bool leap=shot.result==Result.FlyOut&&id==shot.who;
                int ticks=shot.Homer?CeilToInt(shot.duration*60):4;
                for(int j=0;j<=ticks;j++){
                    var p=OnTrack(route,startAt,route.Progress(shot.duration*j/ticks),id);
                    float corner=leap?15.55f+12+87:87;
                    float gap=WallRadius-(p-Kick.Home).magnitude-corner;
                    if(!(gap>=0))throw new System.InvalidOperationException("invalid defender path "+id+" "+gap);
                    closest=Min(closest,gap);
                    fieldCount++;
                }
            }
            Check03(main==1&&(!shot.Homer||back==1),"field coverage");
        }
        int held=0,throws=0;
        for(int shade=-1;shade<=1;shade++)for(int a=-44;a<=44;a+=2){
            var shot=Kick.Solve(.11f,Kick.Ray(a)*101,.17f,0,1,shade);
            if(!shot.Ground)continue;
            int bag=0,second=0;
            for(int i=0;i<8;i++){
                var route=ReadFlight(shot,shade,i);
                if(route.job==Duty.Bag){
                    bag++;
                    var from=Kick.Defender(i,shade);
                    var pos=OnTrack(route,from,route.Progress(shot.duration+.75f),i);
                    Check03(pos==receiver&&i==(shot.who==1?0:1),"late bag");
                }
                if(route.job==Duty.Second)second++;
                if(i==shot.who)Check03(route.job==Duty.Ball&&route.goal==shot.landing&&route.arrive<=shot.duration,"scoop changed");
            }
            Check03(second==1,"duplicate or missing second cover");
            if(CarryFirst(shot)){held++;Check03(bag==0,"extra first base");}
            else{throws++;Check03(bag==1,"missing first base");}
        }
        Check03(held>0&&throws>0,"ground case coverage");
        // Right-field fly, right single, first baseman's relay and a pitcher
        // handling his own grounder. Validate on-screen positions, not scores.
        foreach(var shot in new[]{
            new Kick{result=Result.FlyOut,who=7,duration=1.44f,distance=64,landing=Kick.Home+Kick.Ray(24)*640},
            new Kick{result=Result.Single,who=7,duration=1.02f,distance=47,landing=Kick.Home+Kick.Ray(35)*470},
            new Kick{result=Result.FlyOut,who=1,duration=.89f,distance=33,landing=Kick.Home+Kick.Ray(33)*330},
            new Kick{result=Result.GroundOut,who=1,duration=.88f,distance=29,landing=Kick.Defender(1,0)+new Vector2(-99,-42)},
            new Kick{result=Result.GroundOut,who=0,duration=.90f,distance=18,landing=Kick.Defender(0,0)}
        })for(int shade=-1;shade<=1;shade++){
            int guard=shot.who==0?1:0;
            int count=0;
            for(int i=0;i<Kick.Fielders;i++){
                var route=ReadFlight(shot,shade,i);
                if(route.job!=Duty.Bag)continue;
                count++;
                float due=shot.duration+(shot.Ground?.50f:0);
                var feet=OnTrack(route,Kick.Defender(i,shade),route.Progress(due),i);
                Check03(i==guard&&feet==receiver&&i!=shot.who,"KB19 missed cover");
            }
            Check03(count==1,"KB19 duplicate cover");
        }
        Check03(!ReceiverReady19(false,1,0)&&!ReceiverReady19(true,.72f,42)
            &&!ReceiverReady19(true,.86f,134)&&!ReceiverReady19(true,FirstOut-.01f,112)&&ReceiverReady19(true,FirstOut,0),"KB19 premature reach");
        Debug.Log("KB19 COVER 15 scenarios and relay gate");
        foreach(string name in new[]{"RedChase","MintChase","D6_idle","M6_idle","Ball","roll0"})
            Check03(Fetch(name)&&Tex(name).mipmapCount>1,"missing filtered drawing "+name);
        Check03(routes[0]>0&&routes[1]>0&&routes[2]>0,"missing chase side");
        Debug.Log($"KB09 COVER chases={chases} sides={routes[0]}/{routes[1]}/{routes[2]} bag={throws} solo={held} second={held+throws} totalBeyond=0");
        Check03(legacy>0&&closest>=0,"boundary "+closest);
        Debug.Log($"KB04 FENCE points={fieldCount} catches={flies} oldBeyond={legacy} newBeyond=0 minCornerClearance={closest:F2}");
        for(int i=1;i<=7;i++)foreach(var action in new []{"idle","run0","run1","run2","run3","catch0","catch1","wind0","throw0","Jump0","Jump1","Jump2","Jump3","Gather"})
            Check03(Fetch(squad[i]+action),"missing "+squad[i]+action);
        Check03(Grass(Kick.Home)==Kick.Home&&Grass(Kick.First)==Kick.First,"base distortion");
    }
    int filmStep;
    void TrackStroke(){
        // Three directed inputs through the same Touch handler as on the phone.
        if(phase==Phase.Title&&age>.65f){TapLobby(LobbyItem.Practice);return;}
        if(phase==Phase.Ready&&age>.54f){
            finger=31;Touch(new Vector2(270,readyY+93),0);
            Check03(phase==Phase.Roll&&finger==31&&aiming&&pressed,"hold to pitch");
            // No OS touch exists during deterministic mouse replay. Do not
            // leave a synthetic finger for the OS missing-touch guard.
            finger=-1;
            return;
        }
        if(phase==Phase.Roll){
            float u=Clamp01((age-point+.20f)/.20f);
            float duration=filmStep==0?100:222;
            if(u>.64f&&u<.64f+Time.deltaTime/.20f)Snap("guide"+filmStep);
            if(dropTime>.67f&&dropTime<.67f+Time.deltaTime/rollTime)Snap("wait"+filmStep);
            Vector2 d=filmStep==0?new Vector2(56*u*u,-87*u):filmStep==1?new Vector2(-69*u*u*u,-202*u):new Vector2(0,-duration*u);
            Touch(start+d,u>=1?2:1);
            if(u>=1){
                Debug.Log($"KB04 HOLD sample={filmStep} bend={hook:F2} angle={kick.angle:F2} low={kick.placed} result={result}");
                Check03(phase==Phase.Impact&&!pressed&&(filmStep!=2||kick.Homer),"uncommitted held flick");
            }
            return;
        }
        if(phase==Phase.Recap){
            if(age>.63f){
                if(++filmStep==3){Finish03();return;}
                Tap(273,Bottom-57);
            }
        }
    }
    int fenceStep;
    void FenceReel(){
        if(phase==Phase.Title&&age>.43f){Begin(true);return;}
        if(phase==Phase.Ready){
            if(age<.35f)return;
            int dir=fenceStep-1;
            shift=0;lane=dir*.83f;
            var choice=default(Kick);
            for(int j=0;j<=520;j++){
                float bearing=dir*32;
                Kick c=Kick.Solve(0,Kick.Ray(bearing)*222,.209f+j*.00029f,lane,1,0);
                if(c.result==Result.FlyOut&&c.distance>choice.distance&&c.who==dir+6)choice=c;
            }
            Check03(choice.distance>86,"no long playable fly "+choice.distance);
            kick=choice;result=kick.result;kickedAt=1;atKick=Kick.Ray(kick.angle)*222;swipeLength=222/(290+(choice.power-.54f-.46f*.55f)/(.46f*.45f)*650);
            Debug.Log($"KB04 ACTUAL who={choice.who} result={kick.result} distance={kick.distance:F2} landing={kick.landing} projected={Grass(kick.landing)}");
            StartImpact();return;
        }
        if(phase==Phase.Field){
            FreezeQA("run"+fenceStep,kick.duration-.39f);
            FreezeQA("flight-"+fenceStep,kick.duration-.105f);
            FreezeQA("contact"+fenceStep,kick.duration);
            FreezeQA("land"+fenceStep,kick.duration+.20f);
        }
        if(phase==Phase.Recap&&age>.50f){
            if(++fenceStep==3){Finish03();return;}
            Tap(273,Bottom-57);
        }
    }
}
}
#endif
