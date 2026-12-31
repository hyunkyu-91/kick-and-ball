using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // Logic measures metres from home. The field plate's warning track
    // starts at radius 835, the front face of the wall at 860. A player is
    // up to 78 units high, with 12 units of lift and a glove offset.
    // Keep the infield 1:1. Project the outfield as a foreshortened plane,
    // including shadows, runners' relays and catch targets. An over-fence
    // ball is the only object allowed to travel into the seats.
    const float WallRadius=860, PlayerRadius=744;
    static Vector2 Grass(Vector2 point){
        var v=point-Kick.Home;
        float r=v.magnitude;
        if(r<=420)return point;
        return Kick.Home+v*(Lerp(420,PlayerRadius,InverseLerp(420,900,r))/r);
    }
    static Vector2 Feet(Vector2 at)=>Kick.Home+Vector2.ClampMagnitude(at-Kick.Home,900);
    // Presentation only. The catch, runner and score always belong to Kick.Solve.
    enum Duty { Ball, Bag, Chase, Back, Cut, Second, Shade, Watch }
    struct FieldRoute {
        public Duty job;
        public Vector2 goal;
        public float wait,arrive;
        public float Progress(float time){
            float t=InverseLerp(wait,arrive,time);
            // Never retime a contact frame. Off the ball, brake before setting the feet.
            return job==Duty.Ball||job==Duty.Bag?t:t*(1.45f-.45f*t);
        }
        public Vector2 Position(Vector2 from,float progress){
            var pos=Vector2.Lerp(Grass(from),Grass(goal),progress);
            // Approach first from the grass side instead of running through a runner going to second.
            if(job==Duty.Bag){
                float room=Min(1,(goal-from).magnitude/120);
                pos+=(from.x==Kick.Home.x?new Vector2(6,-23):new Vector2(24,-38))*(4*progress*(1-progress)*room);
            }
            return pos;
        }
    }
    // The first baseman (1) may charge the line or back up a ball in right.
    // In either case the pitcher (0), never the second baseman (2), takes first.
    // A short unassisted putout still belongs to the person carrying the ball.
    static int FirstCover19(Kick shot){
        if(shot.who==1)return 0;
        bool toRight=shot.who!=0&&!shot.Ground&&!shot.Homer&&
            (shot.who==7||shot.distance>48&&shot.landing.x>=Kick.Home.x+106);
        // Hold first on a shallow pop taken by second. The pitcher is then
        // available behind the play and never races the first baseman.
        return toRight?0:1;
    }
    static FieldRoute RouteFor(Kick shot,int shade,int i){
        var from=Kick.Defender(i,shade);
        var delta=shot.landing-from;
        bool right=shot.landing.x>=Kick.Home.x;
        bool primary=shot.who==i,solo=CarryFirst(shot);
        bool deep=shot.distance>48&&!shot.Ground;
        int helper=shot.who==6?(right?7:5):6;
        Vector2 goal=from;
        Duty job;
        float wait=.06f+(i*7%5)*.023f,pace=136+(i*11%7)*3;
        if(primary){
            if(shot.Homer){
                job=Duty.Chase;goal=Kick.Home+Vector2.ClampMagnitude(shot.landing-Kick.Home,886);
                wait=.04f;
            }else{job=Duty.Ball;goal=shot.landing;wait=0;}
        }else if(!shot.Homer&&(!shot.Ground||!solo)&&i==FirstCover19(shot)){
            job=Duty.Bag;goal=receiver;wait=i==0?.032f:.057f;
            pace=i==0?222:166;
            // A ball fielded beside the bag needs backup, not two bodies
            // on one spot. Stay on the grass side until the catch is made.
            if(!shot.Ground&&(goal-shot.landing).sqrMagnitude<76*76){
                var away=goal-shot.landing;
                if(away.sqrMagnitude<1)away=from-goal;
                goal=shot.landing+away.normalized*76;
            }
        }else if(!shot.Homer&&!shot.Ground&&i==1&&FirstCover19(shot)==0){
            // Give the cutoff a lane. Trail the play on the line side, stopping
            // before the actual receiver instead of waving for another throw.
            job=Duty.Shade;wait=.086f;
            var lane=Vector2.Lerp(Kick.First,shot.landing,.36f)+new Vector2(29,-11);
            goal=from+Vector2.ClampMagnitude(lane-from,135);
        }else if(i>=5){
            if(deep&&i==helper){
                // Get behind the play on the adjacent side, never pile up on the catcher.
                job=Duty.Back;
                Vector2 outside=(from-Kick.Home).normalized;
                goal=from+Vector2.ClampMagnitude(delta.normalized*135+outside*62,Min(167,delta.magnitude*.56f));
                pace=114;wait+=.10f;
            }else if(deep){
                job=Duty.Watch;goal=from+Vector2.ClampMagnitude(delta,28);wait+=.19f;
            }else{
                job=Duty.Shade;
                goal=from+Vector2.ClampMagnitude(delta,delta.magnitude<480?74:23);
                wait+=.14f;
            }
        }else if(i==2||i==4){
            int nearSide=right?2:4;
            int farSide=right?4:2;
            if(i!=nearSide||shot.who==farSide){
                job=Duty.Second;
                goal=path[2]+new Vector2(i==2?32:-32,-23);
            }else if(deep){
                job=Duty.Cut;goal=Vector2.Lerp(path[2],shot.landing,.36f);
                if((goal-shot.landing).sqrMagnitude<90*90)goal=Vector2.Lerp(path[2],shot.landing,.18f);
            }else{
                // On a short roller only the weak side covers second.
                job=Duty.Shade;
                goal=from+Vector2.ClampMagnitude(delta*.31f,73);
                wait+=.11f;
            }
        }else if(i==1||i==3){
            job=Duty.Shade;
            goal=i==1?receiver+new Vector2(solo?85:20,solo?-55:-14):path[3]+new Vector2(-24,-15);
        }else{
            job=Duty.Shade;
            bool shallowRight=!shot.Homer&&!shot.Ground&&shot.who==2&&shot.distance<=48;
            goal=shallowRight?from+new Vector2(56,31):from+new Vector2(right?-36:36,deep?75:38);
            wait+=.07f;
        }
        goal=Feet(goal);
        if(!primary&&job!=Duty.Bag&&!shot.Homer){
            var gap=goal-shot.landing;
            if(gap.sqrMagnitude<78*78){
                var away=(from-shot.landing).normalized;
                goal=Feet(shot.landing+away*78);
            }
        }
        float arrive=wait+Max(.27f,(goal-from).magnitude/pace);
        if(job==Duty.Ball)arrive=shot.Ground||shot.result==Result.FlyOut
            ?Min(shot.duration,Max(.38f,shot.duration-.085f)):Max(shot.duration+.25f,shot.pickup);
        if(job==Duty.Bag){
            // During a fly the runner is still approaching. The covering foot
            // must be planted by the time the fly is caught, even with a shift.
            float deadline=shot.Ground?shot.duration+.47f:shot.duration;
            arrive=Min(Max(wait+.23f,deadline),arrive);
        }
        if(job==Duty.Chase)arrive=Clamp(arrive,shot.duration*.72f,shot.duration*.84f);
        if(job==Duty.Back&&shot.Homer)arrive=Min(shot.duration*.64f,arrive);
        return new FieldRoute{job=job,goal=goal,wait=wait,arrive=arrive};
    }
    void WatchBall(int i,Vector2 p,float size,bool left,bool running,float opacity=1){
        FieldPlayer(i,running?"run0":"track",p.x,p.y,size,left,opacity);
    }
    string GuardId(int id,string action){
        if(id==0&&!Fetch("D0_idle"))return action;
        if(pitchMode&&phase!=Phase.Clubhouse){
            string mint="M"+id+"_"+(action=="roll7"?"idle":action);
            if(Fetch(mint))return mint;
        }
        string key=squad[id]+(action=="roll7"?"idle":action);
        if(Fetch(key))return key;
        return squad[id]+(action.StartsWith("run")?"idle":"catch0");
    }
    static readonly string[] squad={"D0_","D1_","D2_","D3_","D4_","D5_","D6_","D7_"};
    void Guard(int id,string action,float x,float y,float size,bool left,float opacity=1){
        FieldPlayer(id,action,x,y,size,left,opacity);
    }
}
}
