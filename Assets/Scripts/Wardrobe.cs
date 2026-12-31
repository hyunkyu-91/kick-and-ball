using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    static readonly Color32[] HairInk={
        new Color32(134,74,42,255),new Color32(48,60,98,255),new Color32(223,151,57,255),
        new Color32(161,180,203,255),new Color32(119,74,180,255),new Color32(188,52,100,255)};
    static readonly Color32[] EyeInk={
        new Color32(173,101,43,255),new Color32(15,152,128,255),new Color32(42,123,218,255),
        new Color32(135,84,205,255),new Color32(63,73,99,255),new Color32(232,164,46,255)};
    static Color Swatch(int i,bool hair,int style){
        if(i==0&&!hair)return new Color32(33,146,204,255);
        if(hair&&i==0&&style==0)return new Color32(25,48,82,255);
        if(hair&&i==0&&style>0)return style==1?new Color32(173,59,39,255):new Color32(135,38,32,255);
        return hair?HairInk[i]:EyeInk[i];
    }
    static readonly string[] PoseKeys={"HoduPass","Hodu","HoduRoll"};
    readonly Dictionary<string,RenderTexture> kit=new Dictionary<string,RenderTexture>();
    Material uniformDye;
    RenderTexture fitting;
    int lastPose=-1;
    Athlete lastLook;
    readonly RenderTexture[] samples=new RenderTexture[Athlete.Styles];
    readonly int[] sampleColours=new int[Athlete.Styles];
    Texture StylePortrait(int i){
        var face=SourcePainting("HoduPass",i);
        if(draft.hair==0&&draft.eyes==0)return face;
        int dye=draft.hair*Athlete.Eyes+draft.eyes;
        if(sampleColours[i]!=dye||samples[i]==null||!samples[i].IsCreated()){
            var choice=draft;choice.style=i;
            var guide=Painting("HoduPass",i);guide.shirt=default;
            samples[i]=Personalise("HoduPass",face,guide,choice,false,samples[i],320,320);
            sampleColours[i]=dye;
        }
        return samples[i]!=null?(Texture)samples[i]:face;
    }
    void ClearFitting(){
        ReleasePrint(ref fitting);lastPose=-1;
        for(int i=0;i<samples.Length;i++)ReleasePrint(ref samples[i]);
    }
    Texture2D SourcePainting(string id,int style){
        string path=ArtworkPath(id,style);
        if(style==0&&id!="HoduPass"&&id!="HoduRoll"&&id!="Hodu"&&id!="HoduSpark"){Fetch(id);return images[id];}
        if(images.TryGetValue(path,out var old))return old;
        var source=Resources.Load<Texture2D>(path);
        if(source==null){
            if(qa)Debug.LogError("KB11 no original "+path);
            Fetch(id);source=images[id];
        }
        images[path]=source;
        return source;
    }
    Texture LookPreview(int pose){
        string id=PoseKeys[pose];
        var source=SourcePainting(id,draft.style);
        if(draft.StandardArt){Fetch(id);return images[id];}
        if(lastPose!=pose||!draft.SameArt(lastLook)||fitting==null||!fitting.IsCreated()){
            lastPose=pose;lastLook=draft;
            if(fitting!=null&&(fitting.width!=source.width||fitting.height!=source.height))ReleasePrint(ref fitting);
            fitting=Personalise(id,source,Painting(id,draft.style),draft,false,fitting);
        }
        return fitting!=null?(Texture)fitting:source;
    }
    Texture PlayerPainting(string id){
        var source=SourcePainting(id,player.style);
        if(player.hair==0&&player.eyes==0&&id!="Hodu"&&id!="HoduRoll"&&id!="HoduPass"&&id!="HoduSpark")return source;
        if(kit.TryGetValue(id,out var ready)&&ready!=null&&ready.IsCreated())return ready;
        var rt=Personalise(id,source,Painting(id,player.style),player,false,ready);
        if(rt==null)return source;
        kit[id]=rt;return rt;
    }
    RenderTexture Personalise(string id,Texture source,InkMap m,Athlete look,bool reflected,RenderTexture existing=null,int width=0,int height=0){
        if(source==null||SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return null;
        if(uniformDye==null){
            var shader=Resources.Load<Shader>("Players/CustomPlayer");
            if(shader==null||!shader.isSupported){if(qa)Debug.LogError("KB11 shirt shader unavailable");return null;}
            uniformDye=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        }
        var rt=existing;
        if(rt==null){
            rt=new RenderTexture(width>0?width:source.width,height>0?height:source.height,0,RenderTextureFormat.ARGB32){
                hideFlags=HideFlags.HideAndDontSave,name="Uniform "+id,wrapMode=TextureWrapMode.Clamp,
                useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear,mipMapBias=-.36f
            };
        }
        if(!rt.IsCreated()&&!rt.Create()){Destroy(rt);return null;}
        float angle=m.rotation*Deg2Rad;
        uniformDye.SetVector("_Head",m.head);uniformDye.SetVector("_Avoid",m.avoid);
        uniformDye.SetVector("_EyeA",m.a);uniformDye.SetVector("_EyeB",m.b);
        uniformDye.SetVector("_Look",V(look.style,look.hair>0?1:0,look.eyes>0?1:0,id=="HoduPass"||id=="Instinct"?1:0));
        uniformDye.SetColor("_Hair",Swatch(look.hair,true,look.style));
        uniformDye.SetColor("_Iris",Swatch(look.eyes,false,look.style));
        bool print=m.shirt.w>0&&(m.old.z==0||look.number!=7||reflected);
        uniformDye.SetFloat("_Portrait",id=="HoduPass"?1:id=="Hodu"?2:id=="HoduRoll"?3:0);
        uniformDye.SetVector("_Paper",V(m.paper.x,m.paper.y,print?look.number:0,reflected?1:0));
        uniformDye.SetVector("_Print",m.shirt);
        uniformDye.SetVector("_OldArea",m.old);
        uniformDye.SetVector("_Axis",V(Cos(angle),Sin(angle),m.lean,m.old.z>0?1:0));
        uniformDye.SetColor("_Fabric",m.fabric);
        uniformDye.SetVector("_Sheet",m.source);uniformDye.SetVector("_Fit",m.fit);
        var old=RenderTexture.active;
        try{Graphics.Blit(source,rt,uniformDye,0);}
        finally{RenderTexture.active=old;}
        return rt;
    }
    void ReleasePrint(ref RenderTexture target){
        if(target!=null){target.Release();Destroy(target);}
        target=null;
    }
    void ReleaseWardrobe(){
        foreach(var item in kit){var tex=item.Value;ReleasePrint(ref tex);}
        kit.Clear();
        ClearFitting();
    }
    void ForgetUnusedPlayers(){
        // Each style has its own resources. On leaving the locker, drop the
        // other players' large art sheets. Never unload shared match textures.
        string prefix=player.style==1?"Players/Swift/":player.style==2?"Players/Crest/":"Players/Classic/";
        var unused=new List<string>();
        foreach(string key in images.Keys){
            if(key.StartsWith(prefix,System.StringComparison.Ordinal))continue;
            if(key.StartsWith("Players/Swift/",System.StringComparison.Ordinal)||
               key.StartsWith("Players/Crest/",System.StringComparison.Ordinal)||
               key.StartsWith("Players/Classic/",System.StringComparison.Ordinal))
                unused.Add(key);
        }
        foreach(string key in unused){
            Texture2D texture=images[key];
            images.Remove(key);
            if(texture!=null)Resources.UnloadAsset(texture);
        }
    }
    void ApplyWardrobe(bool changed){
        if(!changed)return;
        ReleaseWardrobe();
    }
}
}
