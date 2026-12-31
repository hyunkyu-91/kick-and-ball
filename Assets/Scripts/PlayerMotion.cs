using UnityEngine;
namespace KickAndBall {
public sealed partial class Game {
    Texture PlayerMotion(string frame,bool reflected,PlayerCel[] choices){
        var cel=choices[player.style];
        string asset=cel.atlas??frame;
        if(reflected&&cel.map.shirt.w==0)reflected=false;
        string key=reflected?frame+"<":frame;
        if(kit.TryGetValue(key,out var ready)&&ready!=null&&ready.IsCreated())return ready;
        if(!Fetch(asset)){
            if(qa)Debug.LogError("KB11 no animation "+asset);
            return Fetch(frame)?images[frame]:Texture2D.whiteTexture;
        }
        var source=images[asset];
        int side=(int)cel.map.paper.x;
        var rt=Personalise(frame,source,cel.map,player,reflected,ready,side,side);
        if(rt==null)return Fetch(frame)?images[frame]:Texture2D.whiteTexture;
        kit[key]=rt;return rt;
    }

    // The hand is registered relative to the same foot as Actor(). The
    // ball may leave the fingertips on different pixels in each drawing.
    static readonly Vector2[] SwiftPalm={
        new Vector2(126,224),new Vector2(134,152),new Vector2(77,40),new Vector2(128,24),new Vector2(233,89),
        new Vector2(194,118),new Vector2(167,153),new Vector2(187,101),new Vector2(159,146),new Vector2(128,128),
        new Vector2(179,20),new Vector2(185,73),new Vector2(194,124)};
    static readonly Vector2[] CrestPalm={
        new Vector2(127,225),new Vector2(131,154),new Vector2(81,40),new Vector2(123,24),new Vector2(230,94),
        new Vector2(188,121),new Vector2(152,157),new Vector2(183,110),new Vector2(151,151),new Vector2(126,133),
        new Vector2(178,18),new Vector2(185,73),new Vector2(196,121)};
    Vector2 PlayerPalm(int mark)=>player.style==1?SwiftPalm[mark]:CrestPalm[mark];
    bool OtherGrip(bool mint,int id)=>mint&&id==0&&player.style!=0;
    Vector2 HighCatch(bool mint,int id,string cell){
        int pose=cell=="Jump2"?0:cell=="Gather"?1:2;
        if(OtherGrip(mint,id))return PlayerPalm(10+pose)-new Vector2(128,248);
        return pose==0?new Vector2(51,-228):pose==1?new Vector2(56,-176):new Vector2(66,-129);
    }
}
}
