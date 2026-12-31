using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
    // Screen units are 1/540 of the portrait canvas width. Only the most
    // recent forward stroke launches a kick. Waiting and lining up do not
    // water down its speed. No per-frame allocations.
    internal sealed class Flick {
        const int N=32;
        const float Window=.094f;
        readonly Vector2[] xy=new Vector2[N];
        readonly float[] stamp=new float[N];
        int count;
        Vector2 origin;
        float highest;
        public Vector2 Anchor=>origin;
        public bool Withdrawn {get;private set;}
        public Vector2 Vector {get;private set;}
        public float Seconds {get;private set;}
        public bool Valid=>Vector.y < -25;
        public float Pace {get;private set;}
        public float Turn {get;private set;}
        // Velocity is a short time sample. Shape is a separate sequence of
        // forward positions. Keeping the finger still changes only velocity.
        const int Nodes=66;
        readonly Vector2[] shape=new Vector2[Nodes+1];
        int samples;
        float geometryTime,forwardPace;
        public float KickPace {get;private set;}
        Vector2 previousTip;
        public float RollAxis=>Kick.Aim(xy[count-1]-origin);
        public float RollTurn=>Turn;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
        internal float TimeBasedTurn {get;private set;}
#endif
        // Infer the path across the last 40% of forward travel. On a slow
        // device a single interval can span more than a third of a swipe.
        // The neighbouring slopes reduce that bias on smooth curves only.
        float ProjectTurn(Vector2 end){
            var full=end-origin;
            if(full.y>=-25||samples<2)return 0;
            float depth=Clamp(-full.y*.4f,19,128);
            float goal=end.y+depth;
            int i=samples-1;
            while(i>0&&shape[i].y<goal)i--;
            shape[samples]=end;
            Vector2 a=shape[i],b=shape[i+1];
            float h=a.y-b.y,where=a.y-goal;
            if(h<.01f)return 0;
            float slope=(b.x-a.x)/h;
            float x=a.x+where*slope;
            if(h>8&&Abs(slope)<2.5f){
                float minStep=Clamp(-full.y*.065f,6,15),sum=0;
                int used=0;
                for(int n=-1;n<=2;n+=3){
                    int adjacent=i+n;
                    if(adjacent<0||adjacent>samples)continue;
                    Vector2 other=shape[adjacent];
                    float rise=a.y-other.y;
                    if(Abs(rise)<minStep||Abs(rise-h)<minStep)continue;
                    float second=(other.x-a.x)/rise;
                    float correction=where*(where-h)*(slope-second)/(h-rise);
                    if(Abs(correction)>h*.24f)continue;
                    sum+=correction;used++;
                }
                if(used>0)x+=Clamp(.85f*sum/used,-12,12);
            }
            var late=end-new Vector2(x,goal);
            float offset=Clamp(DeltaAngle(Kick.Aim(full),Kick.Aim(late)),-36,36);
            return InverseLerp(4,22,Abs(offset))*InverseLerp(14,45,late.magnitude)*offset*.65f;
        }
        void AppendNode(Vector2 p){
            // Always retain at least 128 screen units, even at 144 Hz.
            if(shape[samples-1].y-p.y<2.25f)return;
            if(samples==Nodes){
                System.Array.Copy(shape,1,shape,0,Nodes-1);
                --samples;
            }
            shape[samples++]=p;
        }
        public Vector2 Trail(int back)=>xy[Max(0,count-1-back)];
        public int Count=>count;
        public void Begin(Vector2 p,float time){
            highest=p.y;Withdrawn=false;
            geometryTime=time;previousTip=shape[0]=p;samples=1;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            TimeBasedTurn=0;
#endif
            origin=xy[0]=p;stamp[0]=time;count=1;
            Vector=Vector2.zero;Pace=Turn=Seconds=forwardPace=KickPace=0;
        }
        public void Move(Vector2 p,float time,bool released=false){
            // Some displays continuously report sub-pixel contact changes.
            // Keep a spatial deadband centred on the last accepted point, not
            // the last raw sample. Slow motion accumulates. The true endpoint
            // of a live flick can still be a fraction of a frame away.
            if(Valid){
                float change=(p-previousTip).sqrMagnitude;
                bool resting=time-geometryTime>=.095f;
                if(resting?change<12.25f:!released&&change<4.41f)p=previousTip;
            }
            bool newPoint=(p-previousTip).sqrMagnitude>.0001f;
            var delta=p-origin;
            // An explicit return to the start cancels a launch. A backswing
            // can reset the launch point, but a downward release never fires.
            // A deliberate retreat cancels the previous line even when
            // the finger rests for several frames before lifting. Short
            // touch-up jitter must not erase an otherwise clean stroke.
            float reached=origin.y-highest;
            if(reached>25 && p.y-highest>14){
                Begin(p,time);Withdrawn=true;return;
            }
            if(delta.sqrMagnitude<64 || p.y>origin.y+6){
                bool cancelled=Withdrawn;
                Begin(p.y>origin.y+6?p:origin,time);Withdrawn=cancelled;return;
            }
            highest=Min(highest,p.y);
            if(delta.y < -25)Withdrawn=false;
            if(newPoint){
                Turn=ProjectTurn(p);
                AppendNode(p);
                previousTip=p;geometryTime=time;
            }
            if(count==N){
                System.Array.Copy(xy,1,xy,0,N-1);
                System.Array.Copy(stamp,1,stamp,0,N-1);
                count--;
            }
            xy[count]=p;stamp[count++]=time;
            int j=count-1;
            // Discard the final touch-up duplicate. Android can deliver it
            // one video frame after the last change of finger position.
            float releaseWindow=count>1?Clamp(stamp[count-1]-stamp[count-2]+.002f,.048f,.075f):.048f;
            while(j>0 && (p-xy[j-1]).sqrMagnitude<4 && time-stamp[j-1]<=releaseWindow)j--;
            float last=stamp[j],cut=last-Window;
            int i=j;
            while(i>0 && stamp[i]>cut)i--;
            float a=stamp[i];
            Vector2 prev=xy[i];
            if(a<cut&&i<j){
                prev=Vector2.Lerp(prev,xy[i+1],InverseLerp(a,stamp[i+1],cut));
                a=cut;
            }
            var exit=p-prev;
            if(delta.y>=-25||exit.y>14){Vector=Vector2.zero;Turn=Pace=Seconds=KickPace=forwardPace=0;return;}
            float velocity=exit.magnitude/Max(.038f,last-a);
            // A lift between polls leaves a fraction of a final sample.
            // Recover that fraction only while the thumb is still moving.
            if(j>=2 && (xy[j]-xy[j-1]).sqrMagnitude>4 && stamp[j]>stamp[j-1]){
                int from=j-1;
                while(from>0&&stamp[from]>stamp[j-1]-.085f)from--;
                var prior=xy[j-1]-xy[from];
                if(Vector2.Dot(prior.normalized,exit.normalized)>.95f){
                    float momentum=prior.magnitude/Max(.038f,stamp[j-1]-stamp[from]);
                    velocity=Max(velocity,Min(momentum*.94f,velocity*1.22f));
                    // A finger can reach its endpoint near the beginning of a
                    // video frame, then lift before the next input poll. Recover
                    // only an aligned, partial last sample of a steady stroke.
                    float dt=stamp[j]-stamp[j-1];
                    if(released&&j>=3&&dt>.015f&&dt<=.075f){
                        Vector2 p0=xy[j-2]-xy[j-3],p1=xy[j-1]-xy[j-2],tail=xy[j]-xy[j-1];
                        float v0=p0.magnitude/Max(.001f,stamp[j-2]-stamp[j-3]);
                        float v1=p1.magnitude/Max(.001f,stamp[j-1]-stamp[j-2]);
                        if(v1>=290&&v0>v1*.63f&&v0<v1*1.32f&&tail.magnitude<.92f*v1*dt&&
                           Vector2.Dot(p0.normalized,p1.normalized)>.983f&&Vector2.Dot(p1.normalized,tail.normalized)>.966f)
                            velocity=Max(velocity,Min(v1,momentum));
                    }
                }
            }
            float travel=delta.magnitude;
            // Preserve a deliberate straight line. For a hook, blend in the
            // release tangent, suppressing small corrections on touch-up.
            float baseAngle=Kick.Aim(delta);
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            float bend=exit.y<-9?Clamp(DeltaAngle(baseAngle,Kick.Aim(exit)),-36,36):0;
            TimeBasedTurn=InverseLerp(4,22,Abs(bend))*InverseLerp(14,50,exit.magnitude)*bend*.65f;
#endif
            float heading=Clamp(baseAngle+Turn,-90,90);
            // Fast short flicks work on small phones. A placement kick still
            // fits below the length threshold and does not become a lob.
            // Keep the final moving sample for one short release hesitation,
            // then decay smoothly. The pitcher's roll still uses raw Pace.
            if(newPoint)forwardPace=velocity;
            float retain=1-SmoothStep(0,1,InverseLerp(.055f,.16f,time-geometryTime));
            KickPace=Max(velocity,forwardPace*retain);
            float snap=InverseLerp(930,1650,KickPace)*Kick.Loft(travel);
            float power=travel<202?Min(202,travel+snap*48):Min(268,travel);
            Vector=Turn==0&&power==travel?delta:Kick.Ray(heading)*power;
            Pace=velocity;
            Seconds=power/Max(80,KickPace);
        }
    }
}
