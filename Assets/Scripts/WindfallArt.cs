using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    static readonly Color Indigo=new Color32(16,35,63,255),
        Flare=new Color32(240,70,51,255),Parchment=new Color32(249,250,244,255),Swirl=new Color32(64,228,210,255),
        DimType=new Color32(64,86,106,255),PrintLine=new Color32(200,215,219,255);
    enum Mark13 { Wing,Bolt,Shoe,Bull,Medal,Flag,Book,Stats,List,Pencil,Audio,Muted,Pages,Right,Star,Flash,Boot,Dice,Reset,Check,Spin,Back,Random,Curve,Power,Target,Turn,Jersey,Pause,Play,Time,Grade,Ruler,Go,Plus,Minus }
    void Stamp(Mark13 id,float x,float y,float side,Color? tint=null){
        if(Badge18(id,x,y,side))return;
        int glyph=(int)id;
        GUI.color=tint??Color.white;
        GUI.DrawTextureWithTexCoords(Face(x,y,side,side),Tex("Wind/Signals"),
            new Rect((glyph%6*112+1)/672f,(5-glyph/6)*112/672f,110/672f,111/672f));
    }
    void Lead(string s,float x,float y,int size,Color ink,int align=0,bool print=false){
        var old=GUI.matrix;
        Slant(x,y,-.135f);
        if(print)RWText(s,x,y+3,size,A(Indigo,.26f),align);
        RWText(s,x,y,size,ink,align);
        GUI.matrix=old;
    }
    void Paper13(float y){
        Box(0,y+42,W,H+edge-y,Parchment);
        Img("Wind/Deck",0,y,W,344);
    }
    void Splash(string title,float x,float y,Color color){
        Img("Wind/Lines",x-14,y-20,39,39,color);
        Lead(title,x+23,y,16,color,-1);
    }
    void TabBack(Rect r,string text,bool dark=false){
        Color c=dark?Sail:Indigo;
        float x=r.x+27,y=r.center.y;
        Stamp(Mark13.Back,x+(Held(r)?-3:0),y,28,IsOver(r)?Flare:c);
        RWText(text,x+21,y,19,c,-1);
    }
    float Lift(Rect r)=>Held(r)?3:IsOver(r)?-2:0;
    void Dash(float x,float y,float extent,Color color){
        for(float q=x;q<x+extent;q+=10)Box(q,y,Min(x+extent-q,5),1.5f,color);
    }
    void Meter(float x,float y,float width,float h,float t,Color fore,Color back,int sections=0){
        var mx=GUI.matrix;Slant(x,y,-.28f);
        Box(x,y,width,h,back);
        float fill=Clamp01(t)*width;
        if(fill>0)Box(x,y,fill,h,fore);
        for(int j=1;j<sections;j++)Box(x+width*j/sections-1,y,2,h,Parchment);
        GUI.matrix=mx;
    }
    void SunButton(Rect r,string caption,bool enabled=true){
        var a=Move(r,0,Lift(r));
        float x=a.center.x,y=a.center.y;
        Img("Wind/Gust",a.x,a.y+4,a.width,a.height,A(Indigo,.29f));
        Img("Wind/Gust",a.x,a.y,a.width,a.height,enabled?IsOver(r)?new Color(1.12f,1.14f,1.12f):Color.white:new Color(.54f,.59f,.68f));
        Lead(caption,x-a.width*.074f,y-1,Min(RoundToInt(a.height*.42f),FloorToInt((a.width*.735f)/Max(1,caption.Length))),Color.white,0,true);
    }
    float fittingYaw,homeYaw,turnOrigin;
    bool rubbing,swivelling;
    bool Orbit(Vector2 p,int action){
        bool eligible=!paused&&!rwTraining&&(Editing&&previewPose==0&&CanEditAppearance||phase==Phase.Title&&!HasResume);
        if(!eligible){swivelling=rubbing=false;return false;}
        if(action==0){
            rubbing=false;
            swivelling=(Editing?new Rect(105,SignHeader+36,337,Rack-SignHeader-104):new Rect(217,topPad+100,315,Bottom-topPad-540)).Contains(p);
            turnOrigin=Editing?fittingYaw:homeYaw;
            return false;
        }
        if(!swivelling||!pressed)return false;
        float travel=p.x-start.x;
        if(Abs(travel)>9)rubbing=true;
        if(rubbing){
            float yaw=action==3?turnOrigin:DeltaAngle(0,turnOrigin+travel*1.14f);
            if(Editing)fittingYaw=yaw;else homeYaw=yaw;
        }
        if(action>=2){
            bool result=rubbing;
            swivelling=rubbing=false;
            if(result){pressed=aiming=false;return true;}
        }
        return rubbing;
    }
    void Poster(int slot,Athlete who,Rect r,float yaw,bool forEdit=false,bool quiet=false,float time=-1){
        if(!HasHero)return;
        float span=forEdit?.664f:1.03f;
        float clockAt=time<0?clock:time;
        var rt=hero.Draw(slot,who,-1,forEdit?SeasideActor.Pose.Face:SeasideActor.Pose.Lounge,quiet?.67f:clockAt,yaw,span,1.835f-span*.5f,quiet?224:896,quiet);
        GUI.color=Color.white;
        float yf=r.height/r.width;
        GUI.DrawTextureWithTexCoords(r,rt,new Rect(0,1-yf,1,yf));
    }
    void StageFloor(float ground){
        float height=Max(960,(ground+edge+64)*1.39f);
        float width=height/1.7787f;
        Img("Wind/Gallery",(540-width)*.5f,ground-height*.735f,width,height);
    }
    void Vista(float lift=0){
        float m=Max(1,(960+edge*2+lift*.74f)/960);
        float w=558*m;
        Img("Wind/Gallery",270-w*.5f+5*Sin(clock*.246f),-12-edge-lift*.64f,w,w*1.7787f);
        for(int i=0;i<14;i++){
            float t=Repeat(clock*(.032f+.004f*(i%5))+i*.221f,1);
            float y=626-548*t;
            float x=Repeat(i*137+Sin(t*6+i)*22+clock*4.2f,552)-6;
            float a=Sin(PI*t)*(.64f+.27f*Sin(clock*2+i*2));
            Stamp(Mark13.Star,x,y,5+2*(i%4),A(i%3==1?Foil:Color.white,a));
        }
    }
}
}
