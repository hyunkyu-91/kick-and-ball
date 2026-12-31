using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    const float PitchFeet=520,PitchSize=364,OpponentSize=279;
    // Ball at the lowest palm of cel 7. The same point starts the live route.
    const float StartX=354-174*PitchSize/348f,StartY=PitchFeet-42*PitchSize/348f,ServeSize=66;
    void DuelBackdrop(bool mound){
        Img(mound?"C15/Plate":"C15/Harbour",0,-edge,W,H+2*edge);
        if(RookieLook)StadiumAds18(mound);
    }
    void RailBoards(){
        if(!derby)return;
        Tape(108,topPad+144,192,39,Ink);
        Text(DriveBoard(),108,topPad+143,trial==4&&trialHR==2?13:16,Gold);
    }
    // Entries 12+ are drawn transitions into the downswing and follow-through.
    static readonly float[] windStep={0,.10f,.231f,.354f,.458f,.551f,.614f,.676f,.773f,.91f};
    static readonly int[] windPose={0,1,2,3,4,12,14,5,6,7};
    static readonly float[] anchorStep={330,335,347,330,340,345,351,354,354,343,338,342};
    static int BowlBeat(float prep,float seconds,bool held){
        if(!held)return seconds<.034f?7:seconds<.085f?20:seconds<.137f?22:
            seconds<.205f?8:seconds<.29f?9:seconds<.40f?10:11;
        int i=0;while(i+1<windStep.Length&&windStep[i+1]<=prep)i++;
        return windPose[i];
    }
    void PitcherClose(float prep,float seconds,bool ballInHand){
        int n=BowlBeat(prep,seconds,ballInHand);
        float x=n<12?anchorStep[n]:n>=20?354:n==12?342:344;
        float shift=n<3||n==11?58:22;
        Center("Shadow",x-shift,PitchFeet,PitchSize*.55f,26,A(Color.white,.80f));
        Center("Shadow",x,PitchFeet,62,13);
        var atPalm=PaintPose(Strip(n<12?"Bowl":"Bridge"),n%12,new Vector2(x,PitchFeet),PitchSize,false,1,true);
        if(ballInHand)Ball(atPalm.x,atPalm.y,ServeSize,prep*130-130);
    }
    static readonly float[] kickStep={-.47f,-.39f,-.299f,-.209f,-.098f,0,.057f,.096f,.132f,.199f,.265f,.313f};
    static int StrikeBeat(float elapsed){
        int i=0;
        while(i<11&&kickStep[i+1]<=elapsed)i++;
        return i;
    }
    void StrikeAtPlate(int id,float elapsed,float shift){
        var strip=Strip(RedMale(id)?"StrikeRedBoy":"StrikeRed");
        int n=StrikeBeat(elapsed);
        float plant=-strip.poses[5].Offset(OpponentSize).x;
        float x=270+HalfZone*shift+Lerp(54,plant,S(-.40f,-.18f,elapsed)*(1-S(.23f,.35f,elapsed)));
        Center("Shadow",x-(n==0||n==11?53:16),PlateGround,166,22,A(Deep,.66f));
        Center("Shadow",x,PlateGround,58,12);
        PaintPose(strip,n,new Vector2(x,PlateGround),OpponentSize,false,1,true,identity:200+id);
    }
    // Replay only. Outcome, active plate input and home run audio are
    // committed before this view, including when fast replays are enabled.
    void VolleyReplay(){
        var strip=Strip(player.style==1?"StrikeMintGirl":"StrikeMint");
        const float height=323,baseY=657;
        float elapsed=(age-.53f)*.84f;
        int n=StrikeBeat(elapsed);
        // This replay is a side angle. Reverse the camera side, the pose
        // and the contact marker together. The live field is never mirrored.
        bool left=RookieLook&&Left18;
        float side=left?-1:1;
        var boot=strip.poses[5].Offset(height,left);
        float plantX=270-46*side-boot.x;
        float x=Lerp(270+52*side,plantX,S(-.39f,-.19f,elapsed)*(1-S(.23f,.34f,elapsed)));
        Center("Shadow",x-side*(n<3||n>9?51:10),baseY,180,25);
        PaintPose(strip,n,new Vector2(x,baseY),height,left,1,true,identity:100);
        if(elapsed>.255f)return;
        float approach=S(-.48f,0,elapsed);
        Vector2 target=new Vector2(plantX,baseY)+boot+new Vector2(-3*side,14);
        Vector2 pos=Vector2.Lerp(new Vector2(270-100*side,850),target,approach);
        float d=97-34*approach;
        if(elapsed>0){
            float f=Clamp01((elapsed-.038f)/.217f);
            pos+=new Vector2(-361*side*f,-265*f);
            d+=143*f;
            Bar(target,pos,24*(1-f),A(Gold,.8f));
            Bar(target,pos,12*(1-f),Wh);
            float a=S(0,.16f,elapsed);
            Center("Flash",target.x,target.y,130+175*a,121+110*a,A(Color.white,1-a));
        }
        Ball(pos.x,pos.y,d,side*(approach*380+Max(0,elapsed)*1110));
    }
    static float RollDiameter(float u)=>ServeSize+(77-ServeSize)*Pow(Max(0,u),1.7f);
    static Vector2 ServePoint(float u,float line,float bend){
        float a=.48f*u+.52f*u*u;
        return new Vector2(LerpUnclamped(StartX,270+line*106,a)+bend*Sin(PI*u),
            StartY+(628-StartY)*a-Abs(Sin(PI*2*u))*6);
    }
}
}
