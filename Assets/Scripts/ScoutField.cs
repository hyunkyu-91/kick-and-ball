using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // A static scorebook diagram, drawn once in the same coordinates as the
    // live projection. The dots, shift and aim stay in the gameplay code.
    Texture2D scoutGround;
    Texture2D ScoutingDiamond(){
        if(scoutGround!=null)return scoutGround;
        const int d=3,w=168*d,h=90*d;
        var sheet=new Color32[w*h];
        Color grass=new Color32(17,82,80,255),mowed=new Color32(17,93,90,255);
        Color chalk=new Color32(196,234,217,255),path=new Color32(101,89,84,255);
        Color track=new Color32(149,119,82,255),turf=new Color32(16,75,78,255);
        for(int y=0;y<h;y++){
            float depth=(y+.5f)/d-5f;
            for(int x=0;x<w;x++){
                float across=Abs((x+.5f)/d-84);
                float radius=Sqrt(depth*depth+across*across);
                float edge=Min(80-radius,(depth-across)*.70710678f);
                if(edge<-.8f)continue;
                float square=Abs(depth-22)+across;
                Color ink=radius>75?track:radius<46?path:((int)((depth+across*.32f)/11)&1)==0?grass:mowed;
                if(square<18)ink=turf;
                if(Abs(square-22)<.95f)ink=Color.Lerp(ink,chalk,.64f);
                if(edge<1.04f)ink=chalk;
                ink.a=Clamp01(edge+.8f);
                sheet[w*y+x]=ink;
            }
        }
        scoutGround=new Texture2D(w,h,TextureFormat.RGBA32,true){
            name="Infield diagram",hideFlags=HideFlags.HideAndDontSave,
            filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp
        };
        scoutGround.SetPixels32(sheet);scoutGround.Apply(true,true);
        return scoutGround;
    }
    void ScoutTurf(Vector2 plate){
        GUI.color=Color.white;
        GUI.DrawTexture(new Rect(plate.x-84,plate.y-85,168,90),ScoutingDiamond());
        for(int i=0;i<3;i++)
            Center("Base",plate.x+(1-i)*22,plate.y-(i==1?44:22),6.5f,6.5f,Paper);
    }
}
}
