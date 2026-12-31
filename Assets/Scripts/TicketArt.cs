using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // A small set of painted ramps serves the cut paper, uniform and ticket
    // surfaces. Draw the type at native resolution on top, never in an atlas.
    static readonly Color32 Ocean=new Color32(10,41,69,255),Carbon=new Color32(8,29,52,255),
        Wave=new Color32(1,87,104,255),Lagoon=new Color32(0,126,133,255),
        Milk=new Color32(255,253,242,255),Sun=new Color32(255,190,55,255),
        Tangerine=new Color32(207,95,26,255),Ice=new Color32(186,218,231,255);
    enum Stock { Yellow, Mint, Night, Paper, Dusk, Light, Ice }
    readonly Texture2D[] ramps=new Texture2D[7];
    Texture2D Ramp(Stock stock){
        int id=(int)stock;
        if(ramps[id]!=null)return ramps[id];
        var tex=new Texture2D(2,64,TextureFormat.RGBA32,false){
            name="Ticket "+stock,hideFlags=HideFlags.HideAndDontSave,
            wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
        };
        Color upper,lower;
        switch(stock){
            case Stock.Yellow:upper=new Color32(255,224,97,255);lower=new Color32(255,160,32,255);break;
            case Stock.Mint:upper=new Color32(81,242,207,255);lower=new Color32(11,194,170,255);break;
            case Stock.Paper:upper=new Color32(255,255,251,255);lower=new Color32(244,241,221,255);break;
            case Stock.Night:upper=new Color32(33,78,112,255);lower=new Color32(14,42,70,255);break;
            case Stock.Dusk:upper=Ocean;lower=Carbon;break;
            case Stock.Light:upper=new Color32(13,147,134,255);lower=new Color32(7,99,106,255);break;
            default:upper=new Color32(243,251,248,255);lower=new Color32(213,234,231,255);break;
        }
        for(int y=0;y<64;y++){
            Color c=Color.Lerp(lower,upper,y/63f);
            tex.SetPixel(0,y,c);tex.SetPixel(1,y,c);
        }
        tex.Apply(false,true);ramps[id]=tex;
        return tex;
    }
    void Surface(Rect r,Stock stock,float radius=0,float alpha=1){
        GUI.color=Color.white;
        GUI.DrawTexture(r,Ramp(stock),ScaleMode.StretchToFill,true,0,A(Color.white,alpha),0,radius);
    }
    void Fill(Rect r,Color c,float radius=0)=>SoftBox(r.x,r.y,r.width,r.height,radius,c);
    static Rect Grow(Rect r,float n)=>new Rect(r.x-n,r.y-n,r.width+n*2,r.height+n*2);
    static Rect Move(Rect r,float x,float y)=>new Rect(r.x+x,r.y+y,r.width,r.height);
    enum Symbol { LongBall, Bases, Cone, Notes, Plan, Cup }
    void Pictogram(Symbol symbol,float x,float y,float size,float alpha=1){
        int i=(int)symbol;
        float correction=i==4?.044f:i==5?.035f:0;
        GUI.color=A(Color.white,alpha);
        GUI.DrawTextureWithTexCoords(Face(x+size*correction,y,size,size),Tex("MatchIcons"),
            new Rect(i%3/3f,i<3?.5f:0,1f/3,.5f));
    }
    void Slant(float x,float y,float dx,float dy=0){
        var m=Matrix4x4.identity;m.m01=dx;m.m10=dy;
        m.m03=-dx*y;m.m13=-dy*x;
        GUI.matrix=GUI.matrix*m;
    }
    void FastText(string value,float x,float y,float size,Color ink,bool bevel=true,int align=0){
        var saved=GUI.matrix;
        Slant(x,y,-.115f);
        if(bevel)Text(value,x,y+2,size,A(Milk,.54f),align);
        Text(value,x,y,size,ink,align);
        GUI.matrix=saved;
    }
    void ChevronPair(float x,float y,float h,float space,float width,Color ink){
        for(int i=0;i<2;i++){
            float l=x-space*(1-i),r=l+h*.68f;
            var mid=new Vector2(r,y);
            Color f=i==0?A(ink,.48f):ink;
            Bar(new Vector2(l,y-h),mid,width,f);
            Bar(mid,new Vector2(l,y+h),width,f);
        }
    }
    void KeyCap(string key,float x,float y,float width,Color bg,Color fg){
        SoftBox(x-width/2,y-13,width,29,6,A(Carbon,.60f));
        SoftBox(x-width/2,y-14,width,26,6,bg);
        Text(key,x,y-1,15,fg);
    }
}
}
