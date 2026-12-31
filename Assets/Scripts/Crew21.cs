using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // Fixed foul-side stations. Move with the FIELD, never the edge of the
    // frame. Unrelated officials are quiet and never reach for a ball.
    static readonly Vector2[] stations21={
        new Vector2(972,1600),new Vector2(1295,1386),
        new Vector2(967,1086),new Vector2(752,1386)
    };
    void FieldCrew21(float time,float zoom,System.Func<Vector2,Vector2> project){
        if(derby)return;
        int calling=kick.Ground?1:-1;
        if(kick.result==Result.FlyOut){
            float nearest=235*235;
            for(int i=1;i<=3;++i){
                float d=(stations21[i]-kick.landing).sqrMagnitude;
                if(d<nearest){nearest=d;calling=i;}
            }
        }
        float callTime=time-kick.duration-FieldDecision21(kick.result,ThroughFirst);
        for(int i=0;i<stations21.Length;i++){
            var at=project(stations21[i]);
            float h=(i==0?69:i==2?63:67)*zoom;
            if(at.x<-.49f*h||at.x>W+.49f*h||at.y<topPad+63||at.y>H+edge+h)continue;
            float a=S(topPad+72,topPad+72+.82f*h,at.y);
            bool owns=i==calling;
            bool watch=owns||i==0||i==Legs&&Clean;
            Signal21 act=owns&&callTime>=0?Signal21.Out:watch?Signal21.Watch:Signal21.Idle;
            bool right=i!=1;
            Official21(at,h,right,act,act==Signal21.Out?callTime:time,a);
        }
    }
    void SafeCrew21(float x,float time,bool through){
        // Opposite the fielder, safely behind the sliding runner's feet.
        float dt=time-(through?RunningTouch:SlidingTouch);
        float pos=through?Clamp(82+(x-257)*.36f,73,117):411+(x-267)*.52f;
        var at=new Vector2(pos,through?390:385);
        Official21(at,through?131:133,through,dt<0?Signal21.Watch:Signal21.Safe,dt<0?time+.09f:dt);
    }
    void PlateCrew21(){
        if(derby)return;
        bool ruling=phase==Phase.Recap&&(result==Result.Strikeout||result==Result.Strike);
        bool moving=phase==Phase.Roll;
        // The umpire stands in the slot behind the far shoulder. Keep the
        // entire rolling corridor and the kicker's planting foot uncovered.
        Official21(new Vector2(97,446),144,true,ruling?Signal21.Out:
            moving||phase==Phase.Recap?Signal21.Watch:Signal21.Idle,ruling?age:moving?age:1);
    }
    void LastLane21(){
        if(derby||practice||kick.distance>0||phase!=Phase.Recap||m==null)return;
        if(result!=Result.Foul&&result!=Result.Ball&&result!=Result.Walk&&
           result!=Result.Strike&&result!=Result.Strikeout)return;
        // Legal if and only if |lane| <= 1. Show the actual last crossing,
        // including an outside swing which still counts as a strike.
        const float y=627;
        float p=ServePoint(1,lane,curve).x;
        bool foul=result==Result.Foul,ball=result==Result.Ball||result==Result.Walk;
        Color c=ball?Teal:foul?Gold:Peach;
        float alpha=EaseOut(0,.115f,age);
        Fill(Face(270,y,346,20),A(Deep,alpha*.85f),9);
        Fill(Face(270,y,212,5),A(Milk,alpha*.7f),2);
        for(int j=-1;j<=1;j+=2)Box(270+106*j-1.5f,y-11,3,22,A(Wh,alpha));
        Center("Spot",p,y,23,23,A(Deep,alpha));
        Center("Spot",p,y,17,17,A(c,alpha));
        Center("Ring",p,y,29,29,A(c,alpha));
    }
}
}
