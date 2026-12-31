using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // Full-bleed art with a type layer at native resolution. UVs exclude the seams of each page.
    static readonly Color Midnight18=new Color32(7,22,47,255),Azure18=new Color32(21,68,108,255),
        Jade18=new Color32(2,110,105,255),Ice18=new Color32(214,236,238,255),
        Citrus18=new Color32(255,206,80,255),Punch18=new Color32(230,67,42,255),
        Sky18=new Color32(78,238,220,255),Snow18=new Color32(250,250,246,255);
    readonly RenderTexture[] emblem18=new RenderTexture[8];
    Texture2D fade18;
    Texture Crest18(int id){
        if(id<0||id>=8)return null;
        if(emblem18[id]!=null&&emblem18[id].IsCreated())return emblem18[id];
        var atlas=Tex("Opening/crests");
        var tex=emblem18[id]??new RenderTexture(384,384,0,RenderTextureFormat.ARGB32){
            name="Club "+id,hideFlags=HideFlags.DontSave,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,useMipMap=true,autoGenerateMips=true
        };
        tex.Create();
        int[] lo={5,452,888,1334,1,451,871,1341},hi={451,885,1335,1773,452,872,1341,1774};
        float a=lo[id]/1774f,b=hi[id]/1774f;
        Rect uv=new Rect(a,id<4?.501f:.001f,b-a,id<4?.498f:.498f);
        var prev=RenderTexture.active;
        Graphics.Blit(atlas,tex,uv.size,uv.position);
        RenderTexture.active=prev;
        emblem18[id]=tex;return tex;
    }
    bool Badge18(Mark13 id,float x,float y,float side){
        if(HomeClub18<0||id!=Mark13.Wing&&id!=Mark13.Bolt)return false;
        Emblem18(id==Mark13.Wing?HomeClub18:AwayClub18,x,y,side*.94f);return true;
    }
    void Emblem18(int id,float x,float y,float side,float a=1){
        if(id<0||side<=0)return;
        GUI.color=A(Color.white,a);
        GUI.DrawTexture(Face(x,y,side,side),Crest18(id));
    }
    void ReleaseOpening18(){
        for(int i=0;i<8;i++)if(emblem18[i]!=null){
            emblem18[i].Release();Destroy(emblem18[i]);emblem18[i]=null;
        }
        if(fade18!=null)Destroy(fade18);
    }
    void Shade18(float y,float height,Color c,bool up=false){
        if(height<=0)return;
        if(fade18==null){
            fade18=new Texture2D(1,128,TextureFormat.RGBA32,false){
                name="Dusk",hideFlags=HideFlags.DontSave,wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<128;i++)fade18.SetPixel(0,i,A(Color.white,SmoothStep(1,0,i/127f)));
            fade18.Apply(false,true);
        }
        GUI.color=c;
        GUI.DrawTextureWithTexCoords(new Rect(0,y,540,height),fade18,new Rect(0,up?1:0,1,up?-1:1));
    }
    void Still18(string key,Rect area,Rect uv,float x=.5f,float y=.5f,float zoom=1,float alpha=1){
        var im=Tex("Opening/"+key);
        float ratio=im.width*uv.width*area.height/(im.height*uv.height*area.width);
        float w=uv.width/Max(1,ratio)/zoom,h=uv.height*Min(1,ratio)/zoom;
        var use=new Rect(uv.x+(uv.width-w)*x,uv.y+(uv.height-h)*(1-y),w,h);
        GUI.color=A(Color.white,alpha);GUI.DrawTextureWithTexCoords(area,im,use);
    }
    void Scene18(int id,float z=1,float x=.5f,float y=.5f,float a=1){
        var uv=id<0?new Rect(0,0,1,1):new Rect((id%2)*.5f+.003f,id<2?.503f:.003f,.494f,.494f);
        Still18(id<0?"night":"places",new Rect(0,-edge,540,H+edge*2),uv,x,y,z,a);
    }
    void Speaker18(int which,float x,float y,float width){
        float l=which==0?0:which==1?.3339f:.671f,r=which==0?.331f:which==1?.669f:1;
        float ht=width*.427f/(r-l);
        float t=Sin(clock*2.9f+which)*1.2f+16*Pow(1-Clamp01(age/.42f),2);
        GUI.color=Color.white;
        GUI.DrawTextureWithTexCoords(new Rect(x-width/2,y+t,width,ht),Tex("Opening/staff"),new Rect(l,0,r-l,1));
    }
    void Grain18(float t,int n,float opacity,bool gold=false){
        for(int i=0;i<n;i++){
            float h=Repeat(i*.3281f-t*(.045f+.007f*(i%5)),1);
            float x=Repeat(i*271.42f+Sin(i*1.31f+t*.7f)*31+t*7,564)-12;
            float w=2.2f+i%5;
            var old=GUI.matrix;
            Pivot(new Vector2(x,h*970),i*23+t*(34+i%14));
            Box(x-w/2,h*970,w,w*(1.18f+Sin(i+t)*.74f),A(gold?Citrus18:i%3==0?Ice18:Sail,opacity*Sin(h*PI)));
            GUI.matrix=old;
        }
    }
    void Sheet18(float y,bool dark=false){
        var color=dark?Midnight18:Snow18;
        Box(0,y,540,H+edge-y,color);var old=GUI.matrix;
        Pivot(new Vector2(270,y),-2);
        Box(-15,y-16,575,44,color);Box(-15,y-20,575,5,dark?Citrus18:Sky18);
        Box(23,y-20,84,5,dark?Punch18:Jade18);
        GUI.matrix=old;
    }
    void Back18(string name,bool bright=false,bool showBack=true){
        float y=topPad+48;
        if(!bright)Shade18(-edge,152+topPad+edge,A(Midnight18,.86f),true);
        if(showBack){
            var r=TopBack18;var clr=bright?Indigo:Snow18;
            Stamp(Mark13.Back,50+Lift(r),y,34,IsOver(r)?Citrus18:clr);
        }
        Lead(name,showBack?88:28,y,22,bright?Indigo:Snow18,-1,!bright);
    }
    void Small18(string text,Rect r,bool invert=false){
        float yy=r.center.y+Lift(r);Color c=invert?Indigo:Snow18;
        if(IsOver(r))c=invert?Jade18:Citrus18;
        RWText(text,r.center.x,yy,18,c,0,!invert);
    }
    void CTA18(string s,bool ready=true,Rect? alt=null){
        Rect r=alt??Next18;r.y+=Lift(r);
        Color main=ready?IsOver(r)?new Color32(255,225,125,255):Citrus18:Ice18;
        var m=GUI.matrix;Slant(r.center.x,r.center.y,-.116f);
        Box(r.x-2,r.y+5,r.width+4,r.height,A(Midnight18,.37f));
        Box(r.x,r.y,r.width,r.height,main);
        Box(r.x,r.y,r.width,2,A(Color.white,.7f));
        Box(r.x,r.yMax-4,r.width,4,ready?new Color32(236,151,46,255):PrintLine);
        Box(r.xMax-64,r.y,64,r.height-4,A(Snow18,.2f));
        Box(r.xMax-69,r.y,2,r.height-4,A(Indigo,.17f));
        GUI.matrix=m;
        Lead(s,r.center.x-20,r.center.y-1,s.Length>14?22:27,ready?Midnight18:DimType);
        Stamp(Mark13.Right,r.xMax-32+(IsOver(r)?3:0),r.center.y,32,ready?Indigo:DimType);
    }
    void Pill18(Rect r,string name,bool on,int size=19){
        Color tint=on?Jade18:IsOver(r)?(Color)new Color32(208,234,232,255):new Color32(231,238,237,255);
        Fill(Move(r,0,Lift(r)),tint,6);
        RWText(name,r.center.x,r.center.y+Lift(r),size,on?Color.white:Indigo);
    }
    string Position18()=>Position((Match.Role)data18.duty,data18.slot);
    static string Cash18(int n)=>n.ToString("N0",System.Globalization.CultureInfo.InvariantCulture);
    string Focus18(int j)=>data18.arm?(j==0?"구속":j==1?"제구":"변화"):(j==0?"파워":j==1?"방향":"타이밍");
    string Job18=>data18.arm?"투수":"타자";
    void Rule18(float y,bool dark=false){Box(30,y,480,1,dark?Line:PrintLine);}
    void Paint18(){
        Box(0,-edge,540,960+edge*2,Midnight18);
        switch(page18){
            case Page18.Rewind:Opening18();break;
            case Page18.Title:Cover18();break;
            case Page18.Create:Customize18();break;
            case Page18.Pass:Card18();break;
            case Page18.Brief:Introduction18();break;
            case Page18.KickLesson:case Page18.PitchLesson:case Page18.Test:PaintDrill18();break;
            case Page18.Choose:Registration18();break;
            case Page18.Report:Evaluation18();break;
            case Page18.Draft:Reveal18();break;
            case Page18.Market:Table18();break;
            case Page18.Offer:CompareView18();break;
            case Page18.Signature:SignView18();break;
            case Page18.Welcome:Welcome18();break;
            case Page18.Meeting:Talk18();break;
            case Page18.Locker:Room18();break;
            case Page18.Tunnel:Tunnel18();break;
            case Page18.Lineup:Announce18();break;
            case Page18.Ledger:Ledger18();break;
        }
        if(drawer18)Settings18();
        if(!string.IsNullOrEmpty(warning18)&&clock<warnTill18){
            Fill(Face(270,Bottom-171,492,57),Midnight18,7);RWText(warning18,270,Bottom-171,17,Citrus18);
        }
        if(age<.16f&&!Drilling18)Box(0,-edge,W,H+2*edge,A(Midnight18,.65f*(1-S(0,.16f,age))));
    }
}
}
