using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    Material trailInk;
    void Sweep(Vector2 head,Vector2 middle,Vector2 tail,float width,Color ink,bool rocket,float opacity){
        var axis=tail-head;
        float len=axis.magnitude;
        if(len<2||opacity<=0)return;
        if(trailInk==null){
            var shader=Resources.Load<Shader>("Wind/FlightTrail");
            if(shader==null||!shader.isSupported){Bar(tail,head,width*.19f,A(ink,opacity));return;}
            trailInk=new Material(shader){hideFlags=HideFlags.DontSave};
        }
        float bend=Vector2.Dot(middle-tail,new Vector2(axis.y,-axis.x)/len);
        float size=width*1.4f+2*Abs(bend);
        trailInk.SetVector("_Trail",new Vector4(size/width,bend/width,rocket?1:0,opacity));
        trailInk.SetColor("_Tint",ink);
        var prior=GUI.matrix;
        Pivot(tail,Atan2(-axis.y,-axis.x)*Rad2Deg);
        GUI.color=Color.white;
        Graphics.DrawTexture(new Rect(tail.x,tail.y-size*.5f,len,size),Texture2D.whiteTexture,trailInk);
        GUI.matrix=prior;
    }
    // Follow the projected arc. The infield receiver and the runner need
    // more room towards the end of a flight than the ball does at launch.
    static float ChaseLens(float u,float relay,bool ground,bool fly,bool homer){
        float z=Lerp(2.13f,homer?1.50f:1.32f,S(.17f,.95f,u));
        if(ground)z+=.53f*S(.19f,1,relay)-.20f*Sin(PI*relay);
        if(fly)z+=.34f*S(.70f,1,u);
        return z;
    }
    static float FlightSize(float u,float z,bool low,bool ground,bool fly,bool homer){
        float far=(ground?16:fly?17:22)*z;
        float close=low?62:69+20*Sin(PI*u);
        return Lerp(close,far,S(low?.21f:homer?.54f:.36f,1,u));
    }
    static readonly Vector2[] path={Kick.Home,Kick.First,new Vector2(1024,1160),new Vector2(844,1340),Kick.Home};
    // RouteFor owns the scored fielder and the catch window. The remaining
    // gloves read the direction of the kick before choosing a covering lane.
    static FieldRoute ReadFlight(Kick shot,int shift,int i){
        var r=RouteFor(shot,shift,i);
        var origin=Kick.Defender(i,shift);
        if(r.job==Duty.Ball||r.job==Duty.Bag||r.job==Duty.Chase){
            // Reach exactly the old target in the old window. The nearest
            // fielder starts first, a retreat to the wall needs a pivot.
            if(r.job==Duty.Ball){
                float turn=shot.landing.y<origin.y-49?.069f:.027f;
                r.wait=Min(r.arrive*.18f,turn);
            }
            return r;
        }
        bool right=shot.landing.x>=Kick.Home.x;
        if(shot.Ground&&i==0){
            // On an unassisted play, trail the first baseman without
            // crossing the runner's lane. No phantom throw is coming.
            bool solo=CarryFirst(shot);
            r.job=Duty.Shade;
            r.goal=solo?receiver+new Vector2(84,-28):receiver+new Vector2(59,57);
            r.wait=solo?.055f:.16f;
        }else if(i>=5&&!shot.Homer&&shot.distance<=48){
            // Short kicks: the near-side outfielder charges. The far side
            // holds its depth and shades the gap rather than joining the rush.
            bool off=right?i==5:i==7;
            r.job=off?Duty.Watch:Duty.Shade;
            float move=off?11:i==6?48:102;
            r.goal=origin+Vector2.ClampMagnitude((shot.landing-origin)*.44f,move);
            r.wait=off?.30f:i==6?.19f:.096f;
        }else if(r.job==Duty.Cut)r.wait=.058f;
        else if(r.job==Duty.Second)r.wait=.108f;
        else if(r.job==Duty.Watch)r.wait+=.09f;
        else if(r.job==Duty.Shade&&i<=4)r.wait+=.065f;
        if(r.job==Duty.Watch)r.goal=origin+Vector2.ClampMagnitude(r.goal-origin,17);
        // Test support positions after projection so the compressed outfield
        // cannot pull the backup into the catcher. A watcher may have to move.
        if(!shot.Homer&&(Grass(r.goal)-Grass(shot.landing)).sqrMagnitude<80*80){
            var away=shot.Ground&&i==0?new Vector2(1,CarryFirst(shot)?-.18f:.54f):origin-shot.landing;
            if(away.sqrMagnitude<1)away=Kick.Home-shot.landing;
            float clearance=(shot.landing-Kick.Home).sqrMagnitude>340*340?120:80;
            r.goal=Feet(shot.landing+away.normalized*clearance);
            if((Grass(r.goal)-Grass(shot.landing)).sqrMagnitude<79*79)
                r.goal=Feet(shot.landing+(Kick.Home-shot.landing).normalized*clearance);
            if(r.job==Duty.Watch&&(origin-r.goal).sqrMagnitude>17*17)r.job=Duty.Shade;
        }
        float pace=r.job==Duty.Second?161:r.job==Duty.Cut?170:
            r.job==Duty.Back?123:r.job==Duty.Watch?69:i==0?161:i==1?149:134;
        // Keep watching players on short, planted shuffles. Close support
        // has its own read delay and gait, independent of the charging player.
        float lead=(i*5+(right?1:0))%7;
        r.wait+=lead*.009f;
        pace*=.913f+.026f*lead;
        r.arrive=r.wait+Max(.26f,(r.goal-origin).magnitude/pace);
        if(r.job==Duty.Back&&shot.Homer)r.arrive=Min(shot.duration*.64f,r.arrive);
        return r;
    }
    static Vector2 OnTrack(FieldRoute r,Vector2 start,float p,int i){
        // The primary and bag paths keep their measured contact points.
        var spot=r.Position(start,p);
        if(r.job==Duty.Bag||r.job==Duty.Ball||r.job==Duty.Chase)return spot;
        // Approach the cutoff from the infield side and arc the supporting
        // players behind the landing. Clamp on the projected grass plane.
        Vector2 span=Grass(r.goal)-Grass(start);
        float bend=r.job==Duty.Back?31:r.job==Duty.Cut?23:r.job==Duty.Second?17:i==0?29:9;
        var normal=new Vector2(-span.y,span.x).normalized;
        if(r.job==Duty.Back?normal.y>0:normal.y<0)normal=-normal;
        spot+=normal*(4*p*(1-p)*Min(bend,span.magnitude*.19f));
        return Kick.Home+Vector2.ClampMagnitude(spot-Kick.Home,PlayerRadius);
    }
    // Off-ball actions use a non-catching strip. A runner's steps follow
    // distance covered (including the arc into first), not a shared clock.
    static int Approach19(int id,FieldRoute route,float travel,float progress,float time){
        if(progress<=0)return 0;
        bool urgent=route.job==Duty.Ball||route.job==Duty.Chase;
        bool baseRun=route.job==Duty.Bag;
        float brake=urgent?.985f:baseRun?.963f:route.job==Duty.Cut?.902f:.866f;
        if(progress>=brake)return urgent&&progress>=1?2:1;
        if(route.job==Duty.Watch||travel<(urgent?17:29))return 1;
        float stride=urgent?.089f:baseRun?.073f:route.job==Duty.Back?.096f:.080f;
        float phase=(id*3+(int)route.job*5)%8;
        float seconds=Max(.001f,route.arrive-route.wait),elapsed=Max(0,time-route.wait);
        float beats=Clamp(travel*stride,seconds*7.7f,seconds*18.9f);
        // Keep different movements even when two fielders start on the same frame.
        return 3+(FloorToInt(phase+beats*progress+.52f*elapsed)&7);
    }
    static bool ReceiverReady19(bool relay,float elapsed,float distanceToFirst){
        return relay&&elapsed>=FirstOut-.17f&&distanceToFirst<=68f;
    }
    void FieldSupport(int id,FieldRoute route,float t,float progress,Vector2 at,float height,
                      bool left,bool ballLeft,float opacity,bool high){
        var start=Kick.Defender(id,shift);
        float travel=(Grass(route.goal)-Grass(start)).magnitude;
        int mode=Approach19(id,route,travel,progress,t);
        if(mode>=3){
            PaintPose(FieldStrip(DefenderKit(id),true),mode-3,at,height,!left,opacity,identity:id);
            return;
        }
        bool ready=progress>=1;
        if(ready){
            bool deep=route.job==Duty.Chase||route.job==Duty.Back||route.job==Duty.Watch;
            // Set the foot immediately on the bag. The cut turns to the
            // outfield to read the flight while line support brakes side-on.
            if(route.job==Duty.Bag)mode=0;
            else if(route.job==Duty.Cut)mode=high?2:0;
            else if(t-route.arrive<.115f+.018f*(id%3))mode=1;
            else if(deep&&high)mode=2;
            else if(route.job==Duty.Second)mode=1;
            else mode=0;
        }else if(progress<=0&&high&&id>=5)mode=2;
        Neutral19(id,at,height,ready||progress<=0||route.job==Duty.Watch?ballLeft:left,opacity,t,mode);
    }
    int lastCover19=-100;
    void Field(){
        float t=phase==Phase.Recap?kick.duration+FieldTail:age;
        if(!derby&&Clean&&t>=kick.duration+BagCut){BaseCamera(t-kick.duration-BagCut);return;}
        float u=Clamp01(t/kick.duration),air=Sin(u*PI),extra=Max(0,t-kick.duration);
        bool oneMan=CarryFirst(kick);
        int baseGuard=oneMan?kick.who:FirstCover19(kick);
        bool leftFirst=receiver.x<kick.landing.x;
        System.Array.Clear(handFrames,0,handFrames.Length);
        // Derive release from the delivery pose even if the last render was
        // culled or the clock advanced through the release between two draws.
        if(kick.Ground&&!oneMan)
            releasePoint=FieldStrip(DefenderKit(kick.who),false).poses[6].Offset(78,leftFirst);
        float th=oneMan?S(.16f,FirstOut,extra):S(ReleaseAfter,FirstOut,extra);
        bool flying=kick.result==Result.FlyOut;
        bool outed=kick.Ground||flying;
        var target=kick.Homer?kick.landing:Grass(kick.landing);
        Vector2 ArcPoint(float progress){
            float k=progress*(1.2f-.2f*progress);
            if(kick.cutAt>0)return Kick.Home+Kick.PathPoint(kick.fullRoll,k*kick.cutAt,hook*kick.BendScale);
            float bend=hook*kick.BendScale;
            return Kick.Home+Kick.PathPoint(target-Kick.Home,k,bend);
        }
        var pos=ArcPoint(u);
        float alt=kick.Elevation(u);
        if(kick.Ground){
            pos=Vector2.Lerp(pos,receiver,th);
            if(u<1)alt+=-InHand(pitchMode,kick.who,0,leftFirst).y*S(.68f,1,u);
        }
        else if(flying)alt+=81*Pow(u,6);
        else if(!kick.Homer)alt+=Abs(Sin(extra*11))*19*Exp(-extra*2);
        float zoom=ChaseLens(u,th,kick.Ground,flying,kick.Homer);
        float pad=(H*.5f+edge)/zoom;
        float carry=1-S(.45f,.98f,u);
        float side=Sin(kick.angle*Deg2Rad);
        float lead=side*63*Sin(PI*u);
        float hookIn=(pitchMode?0:lane*106+side*118)*(1-S(0,.24f,u));
        float arcLift=Sin(PI*kick.AirTime(u))*kick.rise;
        float frameY=Lerp(490,554,S(.62f,1,u))-53*arcLift;
        // Don't pass the bounce or swing the camera up and down on each skip.
        float lift=arcLift*kick.height*(.77f+.23f*carry);
        float settleY=kick.Ground?117f*S(.06f,1,th):0;
        float cx=Clamp(pos.x+(lead-hookIn)/zoom,W*.5f/zoom,2048-W*.5f/zoom);
        float cy=Clamp(pos.y-lift-(frameY-480)/zoom+settleY,pad,2048-pad);
        // Keep first above the distance panel as the pitcher plants, then
        // ease back to the tracked ball. Never move a fly up behind the HUD.
        if(!derby&&!kick.Ground&&!kick.Homer&&baseGuard==0&&kick.distance>=40){
            float bagY=480+(Kick.First.y-cy)*zoom;
            float ballY=480+(pos.y-alt-cy)*zoom;
            float room=Max(0,Min(188,ballY-205));
            float pan=Clamp(bagY-(Bottom-200),0,room);
            float land=Min(.955f,kick.duration*.86f);
            cy=Min(2048-pad,cy+pan*S(.16f,.60f,t)*(1-S(land,Min(kick.duration,land+.48f),t))/zoom);
        }
        Vector2 ScreenP(Vector2 pt)=>new Vector2(270+(pt.x-cx)*zoom,480+(pt.y-cy)*zoom);
        if(qa&&phase==Phase.Field&&Event.current.type==EventType.Repaint&&
           !oneMan&&!kick.Homer&&Time.frameCount-lastCover19>12){
            var coverRoute=ReadFlight(kick,shift,baseGuard);
            if(t>=coverRoute.arrive&&t<coverRoute.arrive+.08f){
                var mark=ScreenP(coverRoute.goal);
                lastCover19=Time.frameCount;
                Debug.Log($"KB19 PLANT result={kick.result} range={kick.distance:F1} handler={kick.who} bag={baseGuard} t={t:F3} x={mark.x:F0} y={mark.y:F0} panel={Bottom-132:F0}");
            }
        }
        Vector2 tl=ScreenP(Vector2.zero);
        Img("Field",tl.x,tl.y,2048*zoom,2048*zoom,derby?new Color(.76f,.85f,1f):Color.white);
        FieldCrew21(t,zoom,ScreenP);
        Vector2 goal=ScreenP(target);
        if(u<1&&!kick.Homer){
            float z=68-31*u,opacity=1-S(.74f,.93f,u);
            Center("Ring",goal.x,goal.y,z,z*.62f,A(Wh,opacity));
            Center("Spot",goal.x,goal.y,z*.77f,z*.47f,A(Gold,.35f*opacity));
        }
        // Keep the ball and its receiver visible. Distant fielders enter
        // below the scorebug so a floating head never peeks over the top.
        bool band=!derby&&(!practice||pitchMode)&&!bullpen&&TrackingField;
        float gather=0;
        for(int j=0;j<Kick.Fielders;j++){
            // The ball handler remains visible when a backing glove crosses
            // the same sightline. Keep support players behind the play.
            int i=j==Kick.Fielders-1?kick.who:j>=kick.who?j+1:j;
            Vector2 from=Kick.Defender(i,shift);
            var route=ReadFlight(kick,shift,i);
            var dest=route.goal;
            bool cover=route.job==Duty.Bag;
            bool handler=route.job==Duty.Ball;
            float face=kick.landing.x>=from.x?1:-1;
            float timeTo=route.arrive,progress=route.Progress(t);
            var world=OnTrack(route,from,progress,i);
            // Offset for the outstretched hands after projection. Blend the
            // offset during the approach so the player does not pop sideways.
            if(oneMan&&handler&&u>=1)world=CarryPosition(target,extra);
            if(flying&&handler){
                world.x-=FieldStrip(DefenderKit(i),false).poses[10].Offset(78,face<0).x*progress;
                world=Kick.Home+Vector2.ClampMagnitude(world-Kick.Home,PlayerRadius);
            }
            Vector2 p=ScreenP(world);
            if(p.x<-85||p.x>625||p.y<-15-edge||p.y>1070+edge)continue;
            float opacity=band&&!handler?S(topPad+78+43*zoom,topPad+78+91*zoom,p.y):1f;
            if(opacity<=0)continue;
            bool left=world.x>target.x;
            // Only the ball owner and an imminent, actual throw recipient
            // publish hand coordinates. Nobody reaches for a home run or for
            // a ball headed elsewhere. A released thrower relaxes after follow-through.
            bool arriving=ReceiverReady19(cover&&kick.Ground&&!oneMan&&progress>=1,extra,
                                        Vector2.Distance(RelayPoint(target,releasePoint,th),receiver+new Vector2(0,-36.5f)));
            bool fielding=handler&&(flying?t>=kick.duration-.225f:kick.Ground?
                t>=kick.duration-.105f&&(oneMan||extra<.72f):Clean&&t>=timeTo-.14f);
            if(!fielding&&!arriving){
                bool facing=world.x>pos.x;
                if(kick.Ground&&!handler&&extra>0){
                    float ballX=oneMan?CarryPosition(target,extra).x:RelayPoint(target,releasePoint,th).x;
                    facing=world.x>ballX;
                }
                if(handler&&kick.Ground&&extra>=.72f)facing=leftFirst;
                Center("Shadow",p.x,p.y,62*zoom,15*zoom,A(Color.white,opacity));
                FieldSupport(i,route,t,progress,p,78*zoom,dest.x<from.x,facing,opacity,!kick.low);
                continue;
            }
            string id=arriving?"catch1":"scoop";
            if(handler)left=leftFirst;
            if(handler&&Clean&&t>=timeTo-.14f){
                // Short roller after a fair bounce: gather low before the
                // cut to the bag. No early catch or invisible last bounce.
                gather=S(timeTo-.08f,timeTo,t);
                int reach=t<timeTo-.075f?1:2;
                Center("Shadow",p.x,p.y,62*zoom,15*zoom);
                fieldHands[i]=PaintPose(FieldStrip(DefenderKit(i),false),reach,p,78*zoom,leftFirst,identity:i);
                handFrames[i]=Time.frameCount;
                continue;
            }
            if(handler&&kick.Ground&&t>=timeTo-.035f)
                id=oneMan?CarryArt(extra):exchangeArt[ExchangeStep(extra)];
            if(handler&&flying&&t>=kick.duration-.225f){
                float dt=t-kick.duration;
                id=dt<-.14f?"Jump0":dt<-.05f?"Jump1":dt<.055f?"Jump2":dt<.13f?"Gather":"Jump3";
                float stepUp=12*Sin(PI*InverseLerp(-.155f,.157f,dt))*zoom;
                Center("Shadow",p.x,p.y,56*zoom,13*zoom);
                p.y-=stepUp;
                Guard(i,id,p.x,p.y,78*zoom,face<0);
                if(dt>=0){
                    var held=palmOnField[i];
                    Ball(p.x+held.x,p.y+held.y,17*zoom,0);
                    if(dt<.19f)Center("Ring",p.x+held.x,p.y+held.y,42+260*dt,42+260*dt,A(Wh,1-dt/.19f));
                }
                continue;
            }
            Center("Shadow",p.x,p.y,62*zoom,15*zoom,A(Color.white,opacity));
            Guard(i,id,p.x,p.y,78*zoom,left,opacity);
        }
        if(!derby)RunToNext(t,u,zoom,ScreenP,outed);
        Vector2 bp=ScreenP(pos);float diameter=FlightSize(u,zoom,kick.low,kick.Ground,flying,kick.Homer);
        // Match the animated hands over the last metres, including the jump.
        if(u<1&&(flying||kick.Ground)&&kick.who>=0&&kick.who<8){
            var targetHand=fieldHands[kick.who];
            if(handFrames[kick.who]==Time.frameCount){
                float join=S(flying?.88f:.93f,1,u);
                bp.x=Lerp(bp.x,targetHand.x,join);
                alt=Lerp(alt,(bp.y-targetHand.y)/zoom,join);
            }
        }
        float fadeBall=kick.Homer?1-S(.1f,.36f,extra):1;
        if(kick.Ground){
            diameter=Lerp(diameter,16*zoom,S(.86f,1,u));
            if(u>=1){
                Vector2 held;
                if(oneMan||extra<ReleaseAfter){
                    var grip=handFrames[kick.who]==Time.frameCount?palmOnField[kick.who]/zoom:
                        FieldStrip(DefenderKit(kick.who),false).poses[HandBeat(extra)].Offset(78,leftFirst);
                    held=(oneMan?CarryPosition(target,extra):target)+grip;
                }else{
                    held=RelayPoint(target,releasePoint,th);
                    if(handFrames[baseGuard]==Time.frameCount)
                        held+=(palmOnField[baseGuard]/zoom+new Vector2(0,36.5f))*S(.72f,1,th);
                }
                alt=pos.y-held.y;
                bp.x=ScreenP(held).x;
            }
        }
        Center("Shadow",bp.x,bp.y,diameter,diameter*.46f,A(Color.white,fadeBall));
        bp.y-=alt*zoom;
        if(gather>0)bp=Vector2.Lerp(bp,fieldHands[kick.who],gather);
        if(kick.Homer&&fadeBall>0){
            // Keep the tail on the real arc, including the descending part of a long kick.
            Vector2 Arc(float a){
                var q=ScreenP(ArcPoint(a));
                q.y-=Sin(a*PI)*kick.height*zoom;
                return q;
            }
            float trail=Min(u,.132f);
            Sweep(bp,Arc(u-trail*.5f),Arc(u-trail),diameter,new Color(1,.47f,.04f),true,1-S(0,.17f,extra));
            for(int j=0;j<5&&extra<.14f;j++){
                float k=Repeat(t*5.6f+j*.361f,1);
                var p=Arc(u-trail*k);
                p.x+=(j%2==0?-1:1)*diameter*(.30f+.31f*k);
                Center("Spot",p.x,p.y,4.3f,6.4f,A(Wh,(1-k)*(1-S(0,.14f,extra))));
            }
            // Let a small spray of sparks disappear into the seats before the celebration.
            if(extra>0){
                float splash=S(0,.38f,extra);
                for(int i=0;i<16;i++){
                    float angle=2*PI*i/16+.2f;
                    Vector2 ray=new Vector2(Cos(angle),Sin(angle));
                    float radius=24+(40+(i*47)%94)*splash;
                    var p=bp+ray*radius;
                    Bar(p,p+ray*(16-10*splash),2+i%3,A(i%3==0?Wh:Gold,fadeBall));
                }
            }
        }else if(u<1){
            float behind=Max(0,u-.075f);
            Vector2 tail=ScreenP(ArcPoint(behind));
            tail.y-=kick.Elevation(behind)*zoom;
            if(kick.low&&air>.035f){
                for(int j=0;j<5;j++){
                    float f=Repeat((t*6+j*.255f),1);
                    Vector2 dust=Vector2.Lerp(bp,tail,f);
                    Center("Spot",dust.x+Sin(j*36)*9,dust.y+alt*zoom-7*f,5+10*f,3+7*f,A(Wh,.4f*(1-f)));
                }
            }
            Sweep(bp,(bp+tail)*.5f,tail,diameter,kick.quality>.86f?Gold:Teal,false,1-S(.87f,1,u));
        }
        if(kick.Ground&&u>=1&&th<1){
            bool thrown=!oneMan&&extra>=ReleaseAfter;
            if(thrown&&th>.02f&&th<.98f){
                Vector2 tail=ScreenP(RelayPoint(target,releasePoint,Max(0,th-.13f)));
                Bar(bp,tail,8*zoom,A(Teal,.61f));Bar(bp,tail,3*zoom,Wh);
            }
            Ball(bp.x,bp.y,diameter,thrown?th*520:0);
        }else if(kick.Ground&&th>=1){
            // Keep the ball in the covering fielder's hands. On the decision
            // frame the runner is still reaching and has not touched the bag.
            int gloved=baseGuard;
            var hands=handFrames[gloved]==Time.frameCount?fieldHands[gloved]:ScreenP(Kick.First+new Vector2(22,-40.5f));
            Ball(hands.x,hands.y,17*zoom,93);
            float ping=S(.99f,1.32f,extra);
            if(ping<1){
                float d=(25+32*ping)*zoom;
                Center("Ring",hands.x,hands.y,d,d,A(Gold,1-ping));
            }
        }else if(kick.Homer){
            if(fadeBall>0)Ball(bp.x,bp.y,diameter*fadeBall,t*750);
        }else if(u<1||!outed&&(!derby||t<Max(kick.pickup,kick.duration+.28f)))
            Ball(bp.x,bp.y,diameter,t*750);
        if(phase==Phase.Field){
            Img("Fade",0,784,540,176+edge,Ink);
            if(derby){DriveMeter(kick.distance*u);return;}
            CarryStrip(kick.distance*u,Speed(kick));
        }
    }
    void CarryStrip(float metres,int speed){
        // Live flight telemetry; the fence flag stays fixed at the actual 90 m boundary.
        float y=Bottom-90;
        SoftBox(57,y-42,426,101,21,A(Ink,.94f));
        Text("비거리",83,y-6,17,Pale,-1);
        Text(Metres(metres),221,y-9,32,metres>=90?Gold:Wh,1);
        Text("m",226,y-5,19,Teal,-1);
        Box(263,y-24,2,31,Line);
        Text(speed.ToString(),334,y-8,26,Wh,1);
        Text("km/h",345,y-5,17,Pale,-1);
        float end=82+334*Clamp01(metres/90);
        SoftBox(82,y+24,334,6,3,Line);
        if(end>82)SoftBox(82,y+24,end-82,6,3,metres>=90?Gold:Teal);
        for(int i=1;i<=2;i++)Box(81+334*i/3f,y+22,2,10,Pale);
        Center("Spot",end,y+27,12,12,Wh);
        Box(415,y+9,2,26,Gold);
        for(int j=0;j<5;j++)Box(417+j*3,y+9+j,3,11-2*j,Gold);
        Text("90m",442,y+28,15,Gold);
    }
}
}
