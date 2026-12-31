using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
public sealed partial class Game {
    Material rosterDye;
    bool noRosterDye;
    void ReleaseLook17(){
        if(rosterDye!=null)Destroy(rosterDye);
        rosterDye=null;
    }
    static class Dye17 {
        public static readonly int cel=Shader.PropertyToID("_AtlasCel"),
            head=Shader.PropertyToID("_FaceMarks"), chest=Shader.PropertyToID("_Chest"),
            cut=Shader.PropertyToID("_Cut"), hair=Shader.PropertyToID("_HairTint"),
            iris=Shader.PropertyToID("_IrisTint"), detail=Shader.PropertyToID("_Detail"),
            look=Shader.PropertyToID("_Look18"), club=Shader.PropertyToID("_Club18"),
            trim=Shader.PropertyToID("_Trim18"), shade=Shader.PropertyToID("_Skin18"),
            cap=Shader.PropertyToID("_Cap18"), badge=Shader.PropertyToID("_Patch18"),
            crest=Shader.PropertyToID("_Crest18"), badged=Shader.PropertyToID("_Badged18");
        // The same opponent appears at the plate, on the bases and in the field.
        // Slot zero keeps the motion art of the starting pitcher.
        public static readonly Color32[] redHair={
            new Color32(242,164,58,255),new Color32(52,62,113,255),new Color32(147,55,36,255),
            new Color32(152,94,48,255),new Color32(170,184,208,255),new Color32(117,73,163,255),
            new Color32(40,99,110,255),new Color32(51,59,105,255),new Color32(170,53,97,255)};
        public static readonly Color32[] mintHair={
            new Color32(47,65,98,255),new Color32(109,57,36,255),new Color32(182,150,82,255),
            new Color32(92,60,146,255),new Color32(25,74,93,255),new Color32(166,48,70,255),
            new Color32(145,166,201,255),new Color32(85,56,37,255),new Color32(133,57,42,255)};
        public static readonly int[] mintNumbers={19,21,35,44,52,61,78,83,16};
    }
    bool ReadyInk18(){
        if(noRosterDye)return false;
        if(Event.current!=null&&Event.current.type!=EventType.Repaint)return false;
        if(rosterDye==null){
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return false;
            var shader=Resources.Load<Shader>("C15/RosterInk");
            if(shader==null||!shader.isSupported){
                noRosterDye=true;
                if(qa)Debug.LogError("KB17 roster shader unavailable");
                return false;
            }
            rosterDye=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        }
        return true;
    }
    void DrawBoot18(Vector2 tip){
        // Same 210 x 480 paper shoe and toe offset as the base illustration.
        // Only the lower sock stretches on tall displays.
        Texture tex=Tex("Boot");
        var kit=new Kit18(this,false,true,player.style);
        var m=rosterDye;
        m.SetVector(Dye17.detail,new Vector4(0,0,-1,0));
        m.SetVector(Dye17.look,kit.look);
        m.SetColor(Dye17.club,kit.primary);
        m.SetColor(Dye17.trim,kit.trim);
        GUI.color=Color.white;
        if(edge>.5f){
            m.SetVector(Dye17.cel,new Vector4(0,194f/480f,1,1));
            Graphics.DrawTexture(new Rect(tip.x-100,tip.y+284,210,194+edge*1.24f),tex,m);
            m.SetVector(Dye17.cel,new Vector4(.4f,.6f,1,1));
            Graphics.DrawTexture(new Rect(tip.x-100,tip.y-2,210,288),tex,m);
        }else{
            m.SetVector(Dye17.cel,new Vector4(0,1,1,1));
            Graphics.DrawTexture(new Rect(tip.x-100,tip.y-2,210,480),tex,m);
        }
    }
    bool DrawLook17(ActionStrip strip,int cel,Rect area,Texture atlas,bool reflected,float opacity,int identity){
        bool active=RookieLook;
        bool wind=active&&(strip.path=="C15/Bowl"||strip.path=="C15/Bridge");
        if((!wind&&(identity<0||strip.ink==null))||opacity<=0||!ReadyInk18())return false;
        bool away=strip.red||wind;
        bool runner=identity>=100&&identity<200;
        int slot=runner?ActiveSlot21(identity-100):identity>=200?identity-200:identity;
        slot=Clamp(slot,0,8);
        bool user=strip.mint&&slot==0&&!(identity>=200&&pitchMode);
        // Keep the blonde first opponent's original paint, like the pitch close-up.
        bool keepHair=away&&slot==0;
        if(keepHair&&!active)return false;
        Color hair=user?Swatch(player.hair,true,player.style):away?(Color)Dye17.redHair[slot]:Dye17.mintHair[slot];
        Color iris=user?Swatch(player.eyes,false,player.style):(Color)EyeInk[(slot*5+2)%EyeInk.Length];
        int number=user?player.number:away?0:Dye17.mintNumbers[slot];
        if(!user&&strip.mint&&number==player.number)number=98;
        var art=wind?default:strip.ink[cel];
        var m=rosterDye;
        m.SetVector(Dye17.cel,new Vector4(cel%4,cel/4,reflected?-1:1,opacity));
        m.SetVector(Dye17.head,art.eyes);
        m.SetVector(Dye17.chest,art.print);
        m.SetVector(Dye17.cut,new Vector4(art.weave.x,art.weave.y,number,keepHair?3:strip.actionGold?1:strip.redStrike?2:0));
        m.SetColor(Dye17.hair,hair);
        m.SetColor(Dye17.iris,iris);
        m.SetVector(Dye17.detail,new Vector4(strip.run?1:0,away?1:0,user?1:0,area.width/416f));
        if(active&&Stitch18.panels.TryGetValue(strip.path,out var frames)){
            var mark=frames[cel];
            var kit=new Kit18(this,away,user,player.style);
            m.SetVector(Dye17.look,kit.look);
            m.SetColor(Dye17.club,kit.primary);
            m.SetColor(Dye17.trim,kit.trim);
            m.SetColor(Dye17.shade,kit.skin);
            m.SetTexture(Dye17.crest,kit.crest);
            m.SetFloat(Dye17.badged,kit.crest?1:0);
            m.SetVector(Dye17.cap,mark.cap);
            m.SetVector(Dye17.badge,mark.chest);
        }else m.SetVector(Dye17.look,Vector4.zero);
        Graphics.DrawTexture(area,atlas,m);
        return true;
    }
}
}
