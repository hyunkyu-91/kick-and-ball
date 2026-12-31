using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // Measured in the 256 px source drawing from the upper left. For the
    // release cell the ball has passed the palm to the end of the fingers.
    // Patrol starts in the mint kit when the human pitcher is on defence.
    static readonly Vector2[] handCentres={
            new Vector2(126,224),new Vector2(134,150),new Vector2(77,40),new Vector2(128,24),new Vector2(233,89), // M0
            new Vector2(128,222),new Vector2(128,144),new Vector2(72,40),new Vector2(125,23),new Vector2(236,85), // M1
            new Vector2(128,224),new Vector2(129,144),new Vector2(78,41),new Vector2(132,24),new Vector2(237,83), // M2
            new Vector2(127,221),new Vector2(129,138),new Vector2(81,49),new Vector2(127,21),new Vector2(237,85), // M3
            new Vector2(128,228),new Vector2(127,146),new Vector2(78,47),new Vector2(128,23),new Vector2(243,93), // M4
            new Vector2(127,224),new Vector2(132,144),new Vector2(75,40),new Vector2(125,24),new Vector2(234,80), // D0
            new Vector2(126,225),new Vector2(131,147),new Vector2(71,37),new Vector2(127,24),new Vector2(241,93), // D1
            new Vector2(128,227),new Vector2(133,151),new Vector2(103,60),new Vector2(126,24),new Vector2(227,103), // D2
            new Vector2(128,224),new Vector2(132,150),new Vector2(67,47),new Vector2(124,24),new Vector2(238,93), // D3
            new Vector2(129,226),new Vector2(130,146),new Vector2(76,43),new Vector2(128,24),new Vector2(243,89), // D4
    };
    const float ReleaseAfter=.400f, FirstOut=.995f;
    static readonly string[] exchangeArt={"catch0","scoop","wind0","drive","throw0"};
    static int ExchangeStep(float dt)=>dt<.11f?0:dt<.21f?1:dt<.32f?2:dt<ReleaseAfter?3:4;
    Vector2 InHand(bool mint,int idx,int pose,bool left){
        Vector2 hand=OtherGrip(mint,idx)?PlayerPalm(pose):handCentres[(idx+(mint?0:5))*5+pose];
        Vector2 off=hand-new Vector2(128,248);
        if(left)off.x=-off.x;
        return off*(78f/256);
    }
    static readonly Vector2 receiver=Kick.First+new Vector2(22,-4);
    static bool CarryFirst(Kick shot)=>shot.Ground&&(shot.landing-receiver).sqrMagnitude<94*94;
    static float BagRun(float dt)=>S(.16f,.89f,dt);
    static Vector2 CarryPosition(Vector2 target,float dt)=>Vector2.Lerp(target,receiver,BagRun(dt));
    static int RunStep(float dt)=>(int)(dt*13)%4;
    static readonly Vector2[] sprintGrip={new Vector2(194,115),new Vector2(167,151),new Vector2(185,107),new Vector2(159,142)};
    Vector2 CarryGrip(bool mint,int index,float time,bool left){
        if(time<.21f)return InHand(mint,index,ExchangeStep(time),left);
        bool personal=OtherGrip(mint,index);
        if(time>=.83f&&!personal)return new Vector2(0,-36.5f);
        var hand=personal?PlayerPalm(time>=.83f?9:5+RunStep(time)):sprintGrip[RunStep(time)];
        var xy=hand-new Vector2(128,248);
        return new Vector2(left?-xy.x:xy.x,xy.y)*(78f/256);
    }
    static string CarryArt(float dt)=>dt<.21f?exchangeArt[ExchangeStep(dt)]:dt>=.83f?"catch1":"run"+RunStep(dt);
    // Keep the camera on the fielder through the hand exchange. The ball
    // moves to the fingertips, then starts an arc from there to first base.
    static Vector2 RelayPoint(Vector2 target,Vector2 fingers,float f){
        return Vector2.Lerp(target+fingers,receiver+new Vector2(0,-36.5f),f)-Vector2.up*(Sin(PI*f)*55);
    }
}
}
