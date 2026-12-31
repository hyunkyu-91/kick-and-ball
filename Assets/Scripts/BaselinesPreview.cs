using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    static readonly string[] TryoutCells={
        "heroRun0","heroRun1","heroRun2","heroRun3",
        "Slide0","Slide1","Slide2","Slide3","Slide4","Slide5",
        "hero0","hero1","hero2","hero3"
    };
    const float DashLap=4.38f;
    Texture DraftCel(int index){
        // Only one fitting surface is needed even when the player keeps
        // trying different colours. Never change the live match wardrobe.
        string id=TryoutCells[index];
        var cel=PlayerMotionData.Frames[id][draft.style];
        string path=cel.atlas??id;
        if(!Fetch(path)){Fetch(id);return images[id];}
        if(draft.StandardArt)return images[id];
        int side=(int)cel.map.paper.x;
        if(lastPose!=10+index||!draft.SameArt(lastLook)||fitting==null||!fitting.IsCreated()){
            lastPose=10+index;lastLook=draft;
            if(fitting!=null&&(fitting.width!=side||fitting.height!=side))ReleasePrint(ref fitting);
            fitting=Personalise(id,images[path],cel.map,draft,false,fitting,side,side);
        }
        return fitting!=null?(Texture)fitting:images[id];
    }
    static void DashPose(float t,out float x,out float lift,out int pic,out float bag,float size){
        // Screen position follows the runner. The white bag comes towards
        // the camera at full speed and stops as the front heel touches it.
        const float arrival=1.52f;
        float approach=t-arrival;
        float slip=approach*.73f;
        bag=212+.65f*size+Max(0,-approach)*702-100*S(0,.91f,approach);
        if(approach<0||approach>2.39f){
            bool leaving=approach>0;
            float elapsed=leaving?approach-2.39f:t;
            if(leaving)bag-=S(.06f,.5f,elapsed)*84;
            pic=FloorToInt(elapsed*12)%4;
            x=leaving?bag-.19f*size+elapsed*985:212+32*approach-356*(1-EaseOut(0,.5f,t));
            lift=Sin(Repeat(elapsed*6,1)*PI)*size*.029f;
        }else if(slip<.54f){
            int f=SlideFrame(slip);
            pic=f+4;x=bag-SlideGap(slip,f)*size;
            lift=size*(f<3?-.017f:f==3?-.007f:.006f);
        }else{
            float jump=approach-.74f;
            x=bag-Lerp(.26f,.188f,S(0,.48f,jump))*size;
            pic=jump<.04f?10:jump<.21f?11:jump<.61f?12:jump<.685f?11:jump<1.54f?13:11;
            lift=size*.105f*Sin(PI*InverseLerp(.21f,.61f,jump));
        }
    }
    void RunPreview(float top,float ht){
        float t=Repeat(clock-approachAt+.37f,DashLap);
        float ah=Max(ht,364),width=3*ah;
        float ground=top+ht-ah*.086f;
        float sz=Min(324,(ground-top)*.92f);
        float slide=t-1.52f;
        float pan=Min(.8f,t*.5f)+.14f*EaseOut(1.6f,2.21f,t)+.06f*S(3.92f,DashLap,t);
        GUI.color=Color.white;
        GUI.DrawTextureWithTexCoords(new Rect(0,top,W,ht+1),Tex("Players/Sideline"),
            new Rect(.018f+pan*.444f,0,W/width,ht/ah));
        Box(0,ground+3,W,4,A(Wh,.73f));
        DashPose(t,out float x,out float lift,out int pic,out float bag,sz);
        // The front edge of the base and the player's shadow sit on
        // the same chalk line. Each frame is a complete hand-drawn pose.
        float compress=1-Clamp01(lift/(sz*.135f))*.36f;
        Center("Shadow",x,ground,sz*(pic<4?.9f:.84f)*compress,sz*.115f,A(Wh,.85f*compress));
        Center("Shadow",bag,ground+4,sz*.42f,sz*.087f);
        Center("Base",bag,ground+2,sz*.33f,sz*.099f,new Color32(165,106,78,255));
        Center("Base",bag,ground-4,sz*.33f,sz*.09f,Wh);
        float y=ground-lift-sz*(248f/256);
        GUI.color=Color.white;
        GUI.DrawTexture(new Rect(x-sz*.5f,y,sz,sz),DraftCel(pic));
        if(slide>=0&&slide<.75f){
            for(int j=0;j<19;j++){
                float u=Clamp01((slide-j%6*.042f)/.516f);
                float xx=x-sz*(.22f+.53f*u+.156f*Sin(13*j));
                float yy=ground-sz*Sin(u*PI)*(.16f+.095f*Cos(51*j));
                float w=sz*(.032f+.098f*u);
                float dust=Sin(u*PI);
                Center("Shadow",xx,yy,w*1.82f,w*1.25f,A(new Color32(238,159,91,255),dust*.16f));
                Center("Spot",xx,yy,w*.67f,w*.47f,A(j%3==0?Wh:Peach,.25f*dust));
                Bar(new Vector2(xx,yy),new Vector2(xx+w*.44f,yy+Sin(j*7)*3),2.5f,A(Wh,.73f*dust));
            }
            float hit=S(.19f,.58f,slide);
            if(hit>0)Center("Ring",bag,ground-3,sz*(.22f+hit),sz*(.12f+hit*.47f),A(Wh,1-hit));
        }
    }
}
}
