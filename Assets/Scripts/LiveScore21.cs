using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
public sealed partial class Game {
    // Score once, at the physical call. Let the camera finish travelling
    // while the scorebook (including pause and save) already has this play.
    bool fieldRecorded21;
    bool Ruled21=>phase==Phase.Field&&fieldRecorded21;
    bool AfterDecision21=>Ruled21||phase==Phase.Recap;
    void FieldStep21(){
        PlaySounds();
        if(!fieldRecorded21&&InOfficialField21&&m.Mine&&
           age-kick.duration>=FieldDecision21(kick.result,ThroughFirst)){
            fieldRecorded21=true;
            if(pitchMode)CommitPitch21();else CommitKick21();
            if(qa)Debug.Log($"KB21 CALL {result} staff={pitchMode} {m.LastInning} outs={m.LastOuts}->{(changeSides?3:m.Outs)} bags={m.LastBases}->{m.Bases} runs={m.LastRuns} score={m.Away}-{m.Home} journal={m.Tape?.Length}");
        }
        if(age<=kick.duration+FieldTail)return;
        if(pitchMode)ClosePitch();else FinishPitch();
    }
    readonly struct Line21 {
        public readonly int ours,theirs,outs,bags;
        public Line21(int ours,int theirs,int outs,int bags){
            this.ours=ours;this.theirs=theirs;this.outs=outs;this.bags=bags;
        }
    }
    static float FieldDecision21(Result what,bool through){
        if(what==Result.GroundOut)return FirstOut;
        if(what==Result.FlyOut||what==Result.HomeRun)return 0;
        if(what>=Result.Single&&what<=Result.Triple)
            return BagCut+(through?RunningTouch:SlidingTouch);
        return float.PositiveInfinity;
    }
    #if UNITY_EDITOR || UNITY_STANDALONE_WIN
    // Independent QA oracle. Never used to draw a score or settle a match.
    static Line21 Predicted21(Match game,Result what,bool reached){
        int bags=game.Bases,runs=0,outs=game.Outs;
        if(reached&&game.Top&&game.Mine){
            if(what==Result.GroundOut||what==Result.FlyOut){
                if(++outs==3)bags=0;
            }else if(what>=Result.Single&&what<=Result.Triple){
                bags=0;
                for(int from=3;from>=0;from--){
                    int to=Match.RunnerDestination(from,game.Bases,what);
                    if(to==4)++runs;
                    else if(to>0)bags|=1<<(to-1);
                }
            }
        }
        return new Line21(game.Ours+(game.OnStaff?0:runs),game.Theirs+(game.OnStaff?runs:0),outs,bags);
    }
    #endif
    bool InOfficialField21=>!derby&&(!practice||pitchMode)&&m!=null;
    bool HomeScene21=>InOfficialField21&&phase==Phase.Recap&&result==Result.HomeRun&&m.LastRuns>0;
    // Author the four crossings on integer milliseconds, between 30 Hz ticks.
    static float HomeTime21(int index)=>(350+index*300)/1000f;
    static int Crossings21(float seconds,int total){
        int passed=0;
        for(int i=0;i<total;i++)if(seconds>=HomeTime21(i))++passed;
        return passed;
    }
    bool LastOut21=>AfterDecision21&&m!=null&&changeSides;
    int ShownPitches21=>m.Pitches+((phase==Phase.Roll||phase==Phase.Field&&!Ruled21)?1:0);
    Line21 LiveNumbers21(){
        if(m==null)return default;
        bool ends=LastOut21;
        if(phase==Phase.Field&&InOfficialField21)
            return new Line21(m.Ours-(Ruled21&&kick.Homer&&!pitchMode?m.LastRuns:0),
                m.Theirs-(Ruled21&&kick.Homer&&pitchMode?m.LastRuns:0),ends?3:m.Outs,ends?0:m.Bases);
        int unshown=HomeScene21?m.LastRuns-Crossings21(age,m.LastRuns):0;
        return new Line21(m.Ours-(pitchMode?0:unshown),m.Theirs-(pitchMode?unshown:0),
                          ends?3:m.Outs,ends?0:m.Bases);
    }
    // The three lights are the last confirmed bases. A moving dot describes
    // each lead during live play, without turning a probable hit into a call.
    void LiveBags21(float x,float y,float size,int mask){
        Diamond(x,y,mask,size);
        if(!InOfficialField21)return;
        Vector2 Corner(int i)=>new Vector2(x+(i==1?22:i==3?-22:0)*size,y+(i==2?-11:i==0||i==4?24:10)*size);
        void Dot(float leg,bool batter,bool homer){
            int a=Clamp(FloorToInt(leg),0,3);
            var p=Vector2.Lerp(Corner(a),Corner(a+1),leg-a);
            Center("Spot",p.x,p.y,homer?12:9,homer?12:9,Indigo);
            Center("Spot",p.x,p.y,homer?8:6,homer?8:6,batter?(pitchMode?Peach:Teal):homer?Gold:Milk);
        }
        if(kick.Homer){
            if(HomeScene21||Ruled21){
                // Static bags are empty once the home run is awarded. Follow
                // each runner from their last base right up to their own run.
                float crossingClock=HomeScene21?age:age-kick.duration-HomerHold21;
                int index=0;
                for(int from=3;from>=0;from--){
                    if(from>0&&m.LastRunnerAt(from)==0)continue;
                    float when=HomeTime21(index++);
                    if(crossingClock<when)
                        Dot(Lerp(from,4,(crossingClock+HomerHold21)/(when+HomerHold21)),from==0,true);
                }
            }
            return;
        }
        if(phase!=Phase.Field)return;
        float end=FieldDecision21(kick.result,ThroughFirst);
        float dt=age-kick.duration;
        if(dt>=end)return;
        float t=Clamp01(age/Max(.1f,kick.duration+end));
        bool outed=kick.Ground||kick.result==Result.FlyOut;
        for(int from=0;from<4;from++){
            if(from>0&&(mask&(1<<(from-1)))==0)continue;
            float lead=outed?(from==0?t:.40f*Sin(PI*t)):Legs*t;
            if(lead<=.035f||from+lead>=4)continue;
            Dot(from+lead,from==0,false);
        }
    }
}
}
