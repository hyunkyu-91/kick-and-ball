using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
public sealed partial class Game {
    enum Signal21 { Idle, Watch, Safe, Out, Homer }

    // Source coordinates are measured from each cell's upper left in UmpArt.
    // All frames share the STANDING height, so a crouch lowers the head.
    static readonly int[] umpireFeet21={184,175,165,163,180,173,173,173,184,180,180,179};
    static int BaseSignalCel21(Signal21 signal,float seconds){
        if(signal==Signal21.Idle)return 0;
        if(signal==Signal21.Watch)return seconds<.055f?0:seconds<.116f?1:seconds<.18f?2:3;
        // Before the play is decided both branches show the same observer.
        // Straighten through the half crouch before opening the arms or fist.
        if(seconds<0)return 3;
        if(seconds<.032f)return 2;
        int first=signal==Signal21.Safe?4:8;
        return first+(seconds<.071f?0:seconds<.11f?1:seconds<.15f?2:3);
    }

    // Indices 8..11 are the foreground sweep in HomerArc's lower row.
    // Start with the arm low once, then loop only the nine overhead drawings.
    static readonly int[] homerCircle21={7,3,4,5,8,9,10,11,6};
    static int HomerSignalCel21(float seconds){
        if(seconds<.045f)return 0;
        if(seconds<.095f)return 1;
        if(seconds<.145f)return 2;
        return homerCircle21[FloorToInt((seconds-.145f)*16f)%homerCircle21.Length];
    }

    // Presentation only. The caller owns the decision, time and world projection.
    // Prefer a right-facing umpire for Out and Homer to preserve the calling arm.
    void Official21(Vector2 foot,float height,bool faceRight,Signal21 signal,float seconds,float opacity=1f){
        if(height<=0||opacity<=0||Event.current!=null&&Event.current.type!=EventType.Repaint)return;
        bool homer=signal==Signal21.Homer;
        int frame=homer?HomerSignalCel21(seconds):BaseSignalCel21(signal,seconds);
        bool arc=homer&&frame>=8;
        int cel=arc?frame-4:frame;
        string key=!homer?"C15/UmpireRight":arc?"C15/HomerArc":"C15/HomerUmpire";
        if(!Fetch(key))return;
        // The 1774 x 887 home run sheets have half-pixel cell boundaries.
        // Keep UVs fractional and scale from the cap, never the fingertip.
        float side=homer?443.5f:362f;
        float unit=height/(homer?(arc?358f:356f):333f);
        float px=homer?225f:umpireFeet21[cel];
        float py=homer?(arc?433f:432f):(cel<4?355f:351f);
        float rows=homer?2f:3f;
        var box=new Rect(foot.x-(faceRight?px:side-px)*unit,foot.y-py*unit,side*unit,side*unit);
        var uv=new Rect((cel%4+(faceRight?0:1))*.25f,(rows-1-cel/4)/rows,faceRight?.25f:-.25f,1f/rows);
        var prior=GUI.color;
        float alpha=Clamp01(opacity);
        Center("Shadow",foot.x,foot.y,height*.79f,height*.148f,A(Color.white,.75f*alpha));
        GUI.color=A(Color.white,alpha);
        GUI.DrawTextureWithTexCoords(box,images[key],uv,true);
        GUI.color=prior;
    }
}
}
