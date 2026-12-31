using UnityEngine;
using System.Collections.Generic;
namespace KickAndBall {
public sealed partial class Game {
    // Avoid decoding every frame in every mode on opening the title.
    // Lighting and colour are already baked into the original paintings.
    static readonly HashSet<string> leagueKeys=new HashSet<string>{
        "Badge1","Badge2","Badge3","Badge4","Board","Coach","DriveBest","DriveStart",
        "HoduSpark","HoduFocus","Duel","SecondTalk","ScoutNote","Empty","NightPark","PlatePark","HoduRoll"
    };
    static readonly HashSet<string> reactionKeys=new HashSet<string>{"Rival","Believe","Instinct"};
    int hotActor=-1;
    static string TexturePath(string s){
        if(s=="RedChase"||s=="MintChase")return "League/"+s;
        if(s.Length>2&&s[2]=='_'&&(s[0]=='D'||s[0]=='M'))return "Squad/"+s;
        if(s.StartsWith("Red",System.StringComparison.Ordinal))return "Batters/"+s;
        if(s.StartsWith("ArmBadge",System.StringComparison.Ordinal)||s.StartsWith("Fist",System.StringComparison.Ordinal))return "League/"+s;
        if(leagueKeys.Contains(s)||s.StartsWith("Team",System.StringComparison.Ordinal))return "League/"+s;
        if(reactionKeys.Contains(s))return "Reaction/"+s;
        if(s=="Gather"||s.StartsWith("roll")||s.StartsWith("hero")||s.StartsWith("run")||s.StartsWith("Jump")||
            s.StartsWith("Slide")||s.StartsWith("throw")||s.StartsWith("wind")||s.StartsWith("catch"))return "Roll/"+s;
        return s;
    }
    bool Fetch(string key){
        if(images.TryGetValue(key,out Texture2D old))return old!=null;
        var tex=Resources.Load<Texture2D>(TexturePath(key));
        if(tex!=null&&tex.mipmapCount>1)tex.mipMapBias=-.32f;
        images[key]=tex;
        return tex!=null;
    }
    void LoadIndex(){
        // Opening the game never needs a slide, a relay, or a running strip.
        foreach(string key in new[]{"Wind/Signals","Spot","Shadow","Flash","Fade"})Fetch(key);
        ViewBudget("lobby");
    }
    void PreloadPlayer(int id){
        if(HasHero||hotActor==id)return;
        DropPlayer();
        hotActor=id;
        for(int n=0;n<14;n++)Fetch("Red"+id+"_"+n);
        ViewBudget("slot"+id);
    }
    void DropPlayer(){
        if(hotActor<0)return;
        for(int n=0;n<14;n++){
            string key="Red"+hotActor+"_"+n;
            if(!images.TryGetValue(key,out var asset))continue;
            images.Remove(key);
            if(asset!=null)Resources.UnloadAsset(asset);
        }
        hotActor=-1;
    }
    void ViewBudget(string label){
        if(!qa)return;
        long pixels=0, resident=0;
        foreach(var tex in images.Values)if(tex!=null){
            pixels+=(long)tex.width*tex.height;
            resident+=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(tex);
        }
        Debug.Log($"KB07 CACHE {label} textures={images.Count} rawRGBA={pixels/262144f:F1}MiB profilerBytes={resident}");
    }
}
}
