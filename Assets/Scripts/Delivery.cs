using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
    // A lane is half the strike corridor, positive towards the pitcher's right.
    // The camera and the umpire use precisely the same lane at the plate.
    [System.Serializable] internal struct Delivery {
        public float straight, bend, speed;
        const float CurveEdge=.21f;
        public bool Curved=>Abs(bend)>CurveEdge;
        public float Target=>straight+bend;
        public bool Legal=>Abs(Target)<=1.000001f;
        // One 12 m rolling lane in both camera directions, converted to km/h.
        internal const float LaneKmh=43.2f;
        public float Travel=>LaneKmh/speed;
        public float Lane(float u)=>straight*Clamp01(u)+bend*SmoothStep(0,1,InverseLerp(.45f,1,u));
        public static float Ceiling(int level,int strength)=>58+strength+Clamp(level-1,0,9)*.48f;
        public static Delivery From(Flick swipe,int level,int strength,int technique)
            =>Roll(swipe.RollAxis,swipe.RollTurn,swipe.Pace,level,strength,technique);
        public static Delivery Roll(float angle,float combo,float velocity,int level=1,int strength=0,int technique=0,float bonus=0,float arc=0){
            float speed=Lerp(31,Ceiling(level,strength)+bonus,InverseLerp(230,1330,velocity));
            // A straight stroke always arrives at the chosen angle. The late
            // part of a curved stroke changes its path without a second input.
            float axis=Clamp(Sin(Clamp(angle,-90,90)*Deg2Rad)*2.40f,-1.82f,1.82f);
            float intent=Clamp(combo/18,-1,1);
            float diff=Clamp(intent*.89f,-1.86f-axis,1.86f-axis);
            // Increased spin bends the approach further. It cannot turn
            // yesterday's edge strike into a ball after a training upgrade.
            // Judge the underlying pitch after permanent training. A title
            // or coach can amplify a curve, never reclassify a straight toss.
            float more=diff*(.05f*Clamp(technique,0,6));
            if(Abs(diff+more)>CurveEdge)more+=diff*arc;
            return new Delivery{straight=axis-more,bend=diff+more,speed=speed};
        }
    }
    [System.Serializable] internal struct Battery {
        public int count;
        public Delivery previous;
        public int repeat;
        // A sequence of alternating hooks can also be learned. Retain the
        // previous pair, not a persistent opponent history.
        public Delivery before;
        public float expected;
        public void Add(Delivery p){
            bool same=count!=0&&Abs(previous.Target-p.Target)<.30f&&Abs(previous.speed-p.speed)<5&&Abs(previous.bend-p.bend)<.31f;
            repeat=same?Min(4,repeat+1):0;
            expected=Lerp(count==0?47:expected,p.speed,.52f);
            before=previous;previous=p;count++;
        }
    }
    // Decide whether to swing from what has travelled before the late turn.
    // RNG streams are local. Rendering, pausing, replaying and committing a
    // direct delivery cannot advance Match.Auto's stream.
    internal struct PlateRead {
        public bool swing,contact;
        public float guess,lag;
        public Kick flight;
        public Result Outcome=>flight.result;
        public bool Live=>contact&&Outcome!=Result.Foul;
        static float Noise(int seed,int n,int salt){
            unchecked {
                uint x=(uint)seed + (uint)(n+1)*0x9e3779b9u+(uint)salt*0x85ebca6bu;
                x=(x^(x>>16))*0x7feb352du;x=(x^(x>>15))*0x846ca68bu;
                return ((x^(x>>16))&65535u)/65536f;
            }
        }
        internal static bool Power(int order)=>order>=3&&order<=5;
        internal static bool Patient(int order)=>order==1||order==6||order==9;
        internal static float Preference(int order)=>order==2||order==4||order==7?-.48f:order==3||order==5||order==8?.48f:0;
        public static PlateRead Judge(Delivery p,Battery log,int salt,int order,int balls,int strikes){
            float R(int i)=>Noise(salt,log.count,i);
            bool slug=Power(order);
            bool patient=Patient(order);
            float aim=Preference(order);
            float predicted=p.Lane(.4f)/.4f;
            bool repeated=log.count>0&&Abs(predicted-log.previous.straight)<.27f&&Abs(p.speed-log.previous.speed)<4.5f;
            float learn=repeated?Clamp01(.35f+log.repeat*.29f):0;
            bool pair=!repeated&&log.count>=2&&Abs(predicted-log.before.straight)<.23f&&Abs(p.speed-log.before.speed)<5;
            if(pair)learn=.27f;
            // A change of pace can beat the timing, but does not erase a
            // recognisable approach. Only observations made before the turn
            // and the last two *completed* deliveries may inform this read.
            bool recent=log.count>0&&Abs(predicted-log.previous.straight)<.31f;
            bool alternate=log.count>=2&&Abs(predicted-log.before.straight)<.31f;
            var seen=recent?log.previous:log.before;
            bool known=(recent||alternate)&&Abs(seen.bend)>.36f&&Abs(seen.straight)>1.09f;
            float recall=0;
            if(known){
                bool steady=recent&&alternate&&Abs(log.previous.bend-log.before.bend)<.25f;
                bool mirror=!recent&&alternate&&Abs(log.previous.straight+predicted)<.31f&&Abs(log.previous.bend+seen.bend)<.25f;
                // The two-strike approach protects the corner earlier. Rare
                // hooks that stay outside can also tempt an educated guess.
                recall=(steady?.89f:mirror?.83f:.61f)+(strikes==2?.145f:0)+(R(9)-.5f)*.19f;
            }
            float weight=Max(learn,Clamp01(recall));
            float forecast=recall>learn?seen.bend:pair?log.before.bend:log.previous.bend;
            float cue=predicted+weight*forecast+(R(0)-.5f)*(.50f-weight*.12f);
            float side=Abs(cue),watch=side>1?(.55f+(side-1)*1.48f):(.08f+.28f*side);
            watch+=patient?.14f:slug?-.085f:0;
            if(strikes==2)watch-=.36f;
            if(balls==3)watch+=.12f;
            bool swing=side<1.57f&&R(1)>Clamp(watch,.015f,1);
            float expectation=log.count==0?47:log.expected;
            float early=(p.speed-expectation)*.0052f;
            // The plate is stationary. A taken outside roll is a ball, a
            // failed swing is a strike even if the late break ran outside.
            float lag=early*(1-.30f*learn)+(R(2)+R(3)-1)*(.242f-.018f*learn);
            var a=new PlateRead{swing=swing,guess=Clamp(cue,-1.21f,1.21f),lag=lag,
                flight=Kick.Strike(lag)};
            if(!swing){
                if(!p.Legal)a.flight.result=Result.Ball;
                return a;
            }
            float miss=Abs(p.Target-a.guess)*(1-(slug?.34f:.23f)*R(8));
            float reach=Max(0,Abs(p.Target)-.72f);
            // A kicker may stretch to meet a break while keeping the original
            // plant. The largest hooks cost timing but do not auto-win.
            float effort=Abs(lag)+miss*.101f+reach*.082f;
            if(miss>.97f||Abs(p.Target)>1.44f||effort>.187f)return a;
            a.contact=true;
            float angle=Clamp(-a.guess*26+lag*165+(R(4)-.5f)*(47-8*learn),-59,59);
            if(effort>.156f)angle=Sign(angle)*51;
            bool place=!slug&&R(5)<(patient?.30f:.16f)&&effort<.116f;
            float quality=Max(0,1-effort*4.1f);
            float len=place?Lerp(78,126,R(6)):Lerp(slug?182:151,215,(R(6)+quality)*.5f);
            float power=Lerp(535,1040,Clamp01(quality*.445f+.354f*R(7)+.031f*learn+(slug?.105f:0)));
            float error=effort*.79f+Abs(aim-p.Target)*.013f;
            a.flight=Kick.FlightAt(error,Kick.Ray(angle)*len,len/power,-p.Target,slug?5:2,0,0,0);
            if(a.flight.result==Result.Strike)a.contact=false;
            return a;
        }
    }
}
