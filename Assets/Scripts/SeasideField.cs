using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    readonly Vector2[] palmOnField=new Vector2[8],fieldHands=new Vector2[8];
    readonly int[] handFrames=new int[8];
    Vector2 releasePoint;
    float FieldSeconds=>phase==Phase.Recap?kick.duration+FieldTail:age;
    static int RunBeat(int i,float t)=>FloorToInt(t*(13.4f+.41f*((3*i)%5))+1.71f*i)&7;
    static int SlideBeat(float t)=>t<.047f?8:t<.105f?9:t<.177f?10:11;
    static int HandBeat(float dt)=>dt<-.098f?0:dt<-.038f?1:dt<.091f?2:dt<.155f?1:dt<.24f?4:dt<ReleaseAfter?5:dt<.488f?6:dt<.72f?7:0;
    static int LeapBeat(float dt)=>dt<-.149f?8:dt<-.060f?9:dt<.061f?10:dt<.198f?11:4;
    static readonly string[] moveNames={"MoveMint","MoveMintGirl","MoveRed","MoveRedBoy"};
    static readonly string[] saveNames={"SaveMint","SaveMintGirl","SaveRed","SaveRedBoy"};
    ActionStrip FieldStrip(string kit,bool moving){
        int index=kit=="Mint"?0:kit=="MintGirl"?1:kit=="Red"?2:3;
        return Strip((moving?moveNames:saveNames)[index]);
    }
    void FieldPlayer(int i,string action,float x,float y,float height,bool left,float opacity){
        float t=FieldSeconds,dt=t-kick.duration;
        bool handler=i==kick.who,carry=handler&&CarryFirst(kick);
        bool running=action.StartsWith("run");
        bool flip=left;
        int n=0;
        if(running){
            n=RunBeat(i,t);flip=!left;
        }else if(action.StartsWith("Jump")||action=="Gather")n=LeapBeat(dt);
        else if(handler&&kick.Ground)n=carry&&dt>=.18f?4:HandBeat(dt);
        else if(action=="catch1"||action=="catch2"){
            n=kick.Ground&&dt>=FirstOut-.058f?(dt<FirstOut+.10f?11:4):0;
        }else if(action=="catch0"||action=="wind0")n=dt<.06f?1:dt<.2f?2:4;
        else if(action=="track")n=8;
        var p=new Vector2(x,y);
        var strip=FieldStrip(DefenderKit(i),running);
        var hand=PaintPose(strip,n,p,height,flip,opacity,identity:i);
        palmOnField[i]=hand-p;
        fieldHands[i]=hand;
        handFrames[i]=Time.frameCount;
    }
    void OffensiveRunner(int id,float x,float y,float size,bool left,float time,bool stopped=false,float slip=-1){
        if(stopped){
            Neutral19(ActiveSlot21(id),new Vector2(x,y),size,left,1,time,0,!pitchMode);
            return;
        }
        var strip=FieldStrip(RunnerKit(id),true);
        int n=slip>=0?SlideBeat(slip):RunBeat(ActiveSlot21(id),time);
        PaintPose(strip,n,new Vector2(x,y),size,!left,identity:100+id);
    }
}
}
