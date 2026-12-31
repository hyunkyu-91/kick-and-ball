using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
    // Field coordinates are 10 units per metre. A negative shift covers left field.
    public struct Kick {
        public float quality,power,angle,distance,height,duration,pickup,error;
        public bool low,placed,controlled;
        // Before a ground ball gets cut off. Keep the real stop in distance.
        public float carry,rise,firstBounce;
        // The camera and infield use the same blend of a skipping ball and a
        // rising drive. Invert the camera's 1.2u - .2u² to find passage time.
        public float AirTime(float u)=>firstBounce>0?Clamp01(u/firstBounce):u;
        public float Elevation(float u){
            if(firstBounce>0&&u>=firstBounce){
                float roll=InverseLerp(firstBounce,1,u);
                float span=duration*(1-firstBounce);
                return Min(13,54*span*span)*4*roll*(1-roll);
            }
            u=AirTime(u);
            return Lerp(Abs(Sin(PI*u*3))*(1-.68f*u)*Min(height,15),Sin(PI*u)*height,rise);
        }
        static float AtFraction(float fraction)=>3-Sqrt(9-5*Clamp01(fraction));
        public float BendScale=>1-.37f*rise;
        public bool TimingFoul=>result==Result.Foul&&Abs(angle)<=45;
        public int who;
        public Result result;
        public Vector2 landing,fullRoll;
        public float cutAt;
        public bool threaded;
        // The same quadratic is sampled for the gloves and the camera.
        // Heading is the destination, bend is the change of direction near release.
        public static Vector2 PathPoint(Vector2 span,float progress,float bend){
            float t=Clamp01(progress);
            return span*t-new Vector2(-span.y,span.x)*(bend*Deg2Rad*t*(1-t));
        }
        static float CurveReach(Vector2 end,Vector2 glove,float bend,out float fraction){
            float closest=float.MaxValue;
            fraction=0;
            Vector2 before=Vector2.zero;
            for(int j=1;j<=16;j++){
                Vector2 p=PathPoint(end,j*(1f/16),bend),seg=p-before;
                float s=Clamp01(Vector2.Dot(glove-before,seg)/Max(.001f,seg.sqrMagnitude));
                float sqr=(glove-(before+seg*s)).sqrMagnitude;
                if(sqr<closest){closest=sqr;fraction=(j-1+s)*(1f/16);}
                before=p;
            }
            return Sqrt(closest);
        }
        public bool Ground => result==Result.GroundOut;
        public bool Homer => result==Result.HomeRun;
        public static readonly Vector2 Home=new Vector2(1024,1520);
        public static readonly Vector2 First=new Vector2(1204,1340);
        public const int Fielders=8;
        public const float CutLimit=136;
        public const float FullDrive=168;
        // Placement is a tactical choice. Loft is continuous even when the
        // player has just cleared the placement range.
        public static float Loft(float len)=>Slope(CutLimit,FullDrive,len);
        internal static float RangeGain(int level)=>19*Clamp01((level-1f)/9);
        public static Vector2 Ray(float angle)=>new Vector2(Sin(angle*Deg2Rad),-Cos(angle*Deg2Rad));

        public static Vector2 Defender(int i,int shade){
            float side=shade<0?-1:1;
            if(i==0)return new Vector2(1024,1340);
            if(i<=4){
                // The corners squeeze over. The opposite baseline becomes the gap.
                float a=i==1?37:i==2?17:i==3?-37:-17;
                if(shade!=0){
                    bool near=a*side>0;
                    a=side*(Abs(a)>22?(near?38:-19):(near?22:-8));
                }
                return Home+Ray(a)*(i==1||i==3?277:341);
            }
            float dir=(i-6)*32;
            // The weak-side outfielder guards the line *behind* the open
            // infield. A low roller still gets through the same gap. A loft
            // down that line must carry beyond the outfielder's reach.
            bool offSide=shade!=0&&i!=6&&dir*side<0;
            if(shade!=0)dir= i==6?side*12:offSide?-side*33.5f:side*37;
            return Home+Ray(dir)*(i==6?750:offSide?657:706);
        }
        public static Kick Strike(float error) => new Kick { error=error, result=Result.Strike };
        // The release direction is the only aim input. The same angle is used on
        // the glove map, the first-person view and the live overhead tracking shot.
        public static float Aim(Vector2 v)=>Atan2(v.x,-v.y)*Rad2Deg;
        public static Kick Solve(float timing,Vector2 swipe,float seconds,float lane,int level,
                                 int shift=0,float metres=0,float grace=0,int forceSteps=0,int touchSteps=0,float bend=0){
            var full=FlightAt(timing,swipe,seconds,lane,level,shift,metres,grace,bend);
            if(full.Homer||level==1&&metres==0&&grace==0)return full;
            if(swipe.magnitude<CutLimit){
                // More reach changes a curved roller's tangent relative to the glove.
                // Keep previously learned contact windows, using the actual curve at
                // each window. Velocity, release, lane and defensive shift stay fixed.
                if(full.Ground&&Abs(bend)>=.01f&&grace>0){
                    int millis=RoundToInt(grace*1000);
                    for(int i=1;i<=touchSteps+1;i++){
                        float help=i>touchSteps?0:.001f*Max(0,millis-4*i);
                        var previous=FlightAt(timing,swipe,seconds,lane,level,shift,metres,help,bend);
                        if(previous.result==Result.Single){previous.controlled=true;return previous;}
                        if(help==0)break;
                    }
                }
                return full;
            }
            // Power is a ceiling. On a drive, a trained kicker retains the
            // lower-power contact windows already mastered. Same lane, flick,
            // defence and release time. No random retry or invented base.
            // Prefer full carry, and only ease off when a glove would convert
            // an existing hit to an out or cost an earned base.
            var selected=full;
            int bases=Value(full.result);
            if(bases==3)return full;
            void Consider(Kick other){
                int grade=Value(other.result);
                if(grade<=bases)return;
                bases=grade;
                selected=other;selected.controlled=true;
            }
            bool trained=metres>0||grace>0;
            for(int n=level;n>=1&&bases<3;n--){
                if(n<level)Consider(FlightAt(timing,swipe,seconds,lane,n,shift,metres,grace,bend));
                if(trained)Consider(FlightAt(timing,swipe,seconds,lane,n,shift,0,0,bend));
            }
            // A player keeps every intermediate technique as training is bought.
            // Hold the pitch, bonuses, defence, time and gesture constant. Only
            // lower the learned aids. The selected ball still has to beat the
            // same defenders. Evaluate on release, never on every drag frame.
            if(bases<3&&(forceSteps>0||touchSteps>0)){
                int millis=RoundToInt(grace*1000);
                for(int f=0;f<=forceSteps&&bases<3;f++)
                for(int p=0;p<=touchSteps&&bases<3;p++){
                    if(f==0&&p==0)continue;
                    float carry=Max(0,metres-1.25f*f),window=.001f*Max(0,millis-4*p);
                    if(carry==0&&window==0)continue; // already checked at each level
                    for(int n=level;n>=1&&bases<3;n--)
                        Consider(FlightAt(timing,swipe,seconds,lane,n,shift,carry,window,bend));
                }
            }
            // A controlled drive can land in the gap learned at a lower level
            // and skip on. Keep its earned bases and time to first contact.
            // A glove cutoff and a home run are never extended by a bounce.
            if(selected.controlled&&!full.Ground&&!selected.Homer&&selected.distance>0&&full.distance>selected.distance+.01f){
                selected.firstBounce=AtFraction(selected.distance/full.distance);
                selected.duration/=selected.firstBounce;
                selected.distance=selected.carry=full.distance;
                selected.landing=full.landing;
                selected.who=full.who;
                selected.pickup=full.pickup;
            }
            return selected;
        }
        public static int Value(Result r)=>r>=Result.Single&&r<=Result.HomeRun?1+(int)r-(int)Result.Single:0;
        internal static Kick FlightAt(float timing,Vector2 swipe,float seconds,float lane,int level,int shift,float metres,float grace,float bend=0){
            float len=swipe.magnitude;
            bool soft=len<CutLimit;
            float loft=Loft(len);
            float miss=Max(0,Abs(timing)-grace-.014f*(1-loft));
            if(swipe.y>-25||miss>.263f)return Strike(timing);
            Kick k=new Kick{error=timing,placed=soft};
            // A timing error changes carry and contact. The line shown under the
            // finger remains the actual direction. Exact foul lines are fair.
            k.angle=Aim(swipe);
            if(Abs(Abs(k.angle)-45f)<.0001f)k.angle=Sign(k.angle)*45f;
            if(Abs(k.angle)>45||miss>.21f){k.result=Result.Foul;return k;}
            float velocity=len/Max(.065f,seconds);
            bool reach=Abs(lane)>1;
            float growth=Clamp01((level-1f)/9);
            // A square full-speed drive carries the fence throughout the
            // displayed 44 ms gold interval. Placement keeps its softer curve.
            float punch=1-Slope(.013f,.218f,miss);
            float strike=1-Slope(.026f,.178f,miss);
            k.quality=Lerp(punch,strike,loft);
            Vector2 dir=Ray(k.angle);
            if(loft<1){
                float touch=InverseLerp(32,103,len);
                k.power=(.30f+.18f*touch+.062f*InverseLerp(70,560,velocity))*(.38f+.62f*punch);
                k.distance=(13+33*touch)*(.25f+.75f*punch)*(reach?.54f:1);
            }
            if(loft>0){
                float drive=.55f*InverseLerp(118,202,len)+.45f*InverseLerp(290,940,velocity);
                float power=(.54f+.46f*drive)*(.17f+.83f*strike)*(reach?.38f:1);
                // Hitting along the incoming lane gives clean leverage. A glancing
                // blow across the plate trades distance for an undefended gap.
                float deviation=Abs(k.angle-Clamp(lane,-1,1)*30);
                float square=1-Slope(2,34,deviation);
                // Apply the full training gain on a square strike. A diagonal
                // deflection across the lane transfers less of the extra pace.
                float transfer=1-.9f*Slope(5,24,deviation);
                k.power=Lerp(k.power,power,loft);
                k.distance=Lerp(k.distance,(79+14*square+(RangeGain(level)+metres)*transfer)*power,loft);
            }
            k.carry=k.distance;
            k.rise=Slope(.03f,.64f,loft)*Slope(29,39,k.distance);
            k.low=k.rise<.5f;
            k.landing=Home+dir*(k.distance*10);
            float lift=loft*Slope(29,39,k.distance);
            k.height=Lerp(15,Max(22,k.power*k.power*137),lift);
            k.duration=Lerp(.65f+k.distance*.011f,.54f+k.distance*.014f,lift);
            float nearest=float.MaxValue;
            for(int i=0;i<Fielders;i++){
                float d=Vector2.Distance(k.landing,Defender(i,shift));
                if(d<nearest){nearest=d;k.who=i;}
            }
            k.pickup=nearest/154f;
            // A weak, fully extended flick can still come in below a glove.
            // Rising all the way to a single arc is not immunity to a cutoff.
            if(k.height<52&&k.distance<90){
                // Use distance to the *path*, not just the landing point.
                // Short rollers can be cut off before the grass, especially up the middle.
                float first=float.MaxValue;int glove=0;
                float curve=bend*k.BendScale;
                bool arc=Abs(curve)>=.01f;
                bool wouldBlock=false;
                for(int i=0;i<5;i++){
                    Vector2 g=Defender(i,shift)-Home;
                    // Judge the path of a low punch, including a fielder stepping
                    // forward. A better touch cannot put a new glove in its way.
                    float reachAt=Clamp(Vector2.Dot(g,dir),0,Lerp(460,k.distance*10,loft));
                    float lateral=(g-dir*reachAt).magnitude;
                    float radius=(i==0?32:49)-(1-loft)*growth*4;
                    float room=radius+Max(0,30-k.distance)*2.4f;
                    if(arc){
                        if(lateral<=room)wouldBlock=true;
                        // At less than 46 m the ball may still roll to a nearby
                        // fielder. Continue a tangent after the landing point.
                        lateral=CurveReach(k.landing-Home,g,curve,out float fraction);
                        reachAt=fraction*k.distance*10;
                        if(fraction>=.999f){
                            Vector2 rest=g-(k.landing-Home);
                            Vector2 tangent=Ray(k.angle+curve);
                            float beyond=Clamp(Vector2.Dot(rest,tangent),0,Max(0,460-k.distance*10));
                            lateral=Min(lateral,(rest-tangent*beyond).magnitude);
                            reachAt+=beyond;
                        }
                    }
                    float above=k.Elevation(AtFraction(reachAt/Max(1,k.distance*10)));
                    // A high pass needs an upright reach. A late glove can no
                    // longer take the same wide step as for a rolling kick.
                    float overhead=i==0?23:26;
                    if(above>=overhead)continue;
                    // A player beyond the stopping point must get there in
                    // time. Only a short grounder can roll on to a distant foot.
                    if(reachAt>k.distance*10){
                        float overrun=reachAt-k.distance*10;
                        if(overrun>Lerp(460,room,k.rise))continue;
                    }
                    room*=Sqrt(1-Slope(15,overhead,above))*(1-Slope(38,52,k.height));
                    if(lateral<=room&&reachAt<first){
                        first=reachAt;glove=i;
                    }
                }
                if(k.distance<18.5f||first<float.MaxValue){
                    k.result=Result.GroundOut;
                    k.who=glove;
                    if(first<k.distance*10){
                        if(arc){
                            k.fullRoll=k.landing-Home;
                            k.cutAt=first/(k.distance*10);
                            k.landing=Home+PathPoint(k.fullRoll,k.cutAt,curve);
                        }else k.landing=Home+dir*first;
                    }
                    // Keep the quoted travel distance consistent with a cutoff.
                    k.distance=Vector2.Distance(k.landing,Home)*.1f;
                    k.duration=.56f+.012f*k.distance;
                    k.low=true;
                    return k;
                }
                k.threaded=arc&&wouldBlock&&k.low;
            }
            // Continuous time to get under the ball, independent of the low
            // label. A skimming roller offers no opportunity for a fly catch.
            float catchRadius=(45+k.duration*78)*k.rise*Slope(16,39,k.height);
            if(k.distance>=90)k.result=Result.HomeRun;
            else if(nearest<catchRadius)k.result=Result.FlyOut;
            // Never award a second base just because a 39 m punch reached
            // open grass. A deep drive into an empty lane can still stretch.
            else if(k.distance<55||k.height<58)k.result=Result.Single;
            else if(k.distance>=79&&nearest>235)k.result=Result.Triple;
            else if(k.distance>=61||nearest>202)k.result=Result.Double;
            else k.result=Result.Single;
            if(k.result!=Result.Single)k.threaded=false;
            return k;
        }
        static float Slope(float lo,float hi,float x)=>SmoothStep(0,1,InverseLerp(lo,hi,x));
    }
}
