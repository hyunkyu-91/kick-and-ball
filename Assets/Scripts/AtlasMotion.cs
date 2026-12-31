using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // Entire drawings. Only the grounding and contact coordinates vary per cel.
    struct LandingCel {
        public Vector2 origin,marker;
        public float reference;
        public Vector2 Offset(float height,bool flip=false){
            return new Vector2(flip?-marker.x:marker.x,marker.y)*(height/reference);
        }
    }
    sealed class ActionStrip {
        public readonly LandingCel[] poses=new LandingCel[12];
        public readonly string path;
        public readonly Ink17[] ink;
        public readonly bool mint,red,actionGold,redStrike,run;
        public ActionStrip(string name){
            path="C15/"+name;
            mint=name.Contains("Mint");
            red=name.Contains("Red");
            actionGold=red&&!name.Contains("Boy");
            redStrike=name=="StrikeRedBoy";
            run=name.StartsWith("Move");
            if(RosterAnchors.byStrip.TryGetValue(path,out var points))ink=points;
        }
    }
    Dictionary<string,ActionStrip> strips;
    static Dictionary<string,ActionStrip> ReadStrips(){
        var data=Resources.Load<TextAsset>("C15/Contact");
        var table=new Dictionary<string,ActionStrip>();
        foreach(string line in data.text.Split('\n')){
            if(string.IsNullOrWhiteSpace(line))continue;
            var p=line.Split(',');
            if(!table.TryGetValue(p[0],out var strip))table.Add(p[0],strip=new ActionStrip(p[0]));
            strip.poses[int.Parse(p[2])]=new LandingCel{
                origin=new Vector2(int.Parse(p[9]),int.Parse(p[10])),
                marker=new Vector2(int.Parse(p[11]),int.Parse(p[12])),reference=int.Parse(p[13])};
        }
        foreach(var strip in table.Values)foreach(var pose in strip.poses)
            if(pose.reference<=0)throw new System.FormatException(strip.path);
        return table;
    }
    ActionStrip Strip(string key){
        if(strips==null)strips=ReadStrips();
        return strips[key];
    }
    Vector2 PaintPose(ActionStrip strip,int index,Vector2 ground,float height,bool flip=false,float alpha=1,bool cast=false,int identity=-1){
        var cel=strip.poses[index];
        float scale=height/cel.reference, span=416*scale;
        float x=ground.x-(flip?416-cel.origin.x:cel.origin.x)*scale;
        var box=new Rect(x,ground.y-cel.origin.y*scale,span,span);
        var uv=new Rect(((index%4)+(flip?1:0))*.25f,(2-index/4)/3f,flip?-.25f:.25f,1f/3f);
        Texture atlas=Tex(strip.path);
        var old=GUI.color;
        if(cast){
            var view=GUI.matrix;
            var shadow=Matrix4x4.identity;
            shadow.m01=-.41f;shadow.m03=.41f*ground.y;
            shadow.m11=.095f;shadow.m13=.905f*ground.y;
            GUI.matrix=view*shadow;
            GUI.color=new Color(.10f,.11f,.28f,.39f*alpha);
            GUI.DrawTextureWithTexCoords(box,atlas,uv,true);
            GUI.matrix=view;
        }
        GUI.color=A(Color.white,alpha);
        if(!DrawLook17(strip,index,box,atlas,flip,alpha,identity))
            GUI.DrawTextureWithTexCoords(box,atlas,uv,true);
        GUI.color=old;
        return ground+cel.Offset(height,flip);
    }
    static bool RedMale(int id)=>id==1||id==3||id==4||id==6;
    string DefenderKit(int id)=>pitchMode?((id==0?player.style==1:id%2==1)?"MintGirl":"Mint"):(RedMale(id)?"RedBoy":"Red");
    string RunnerKit(int id)=>OffensiveKit21(ActiveSlot21(id),!pitchMode);
}
}
