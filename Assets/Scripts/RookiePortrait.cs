using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // One card per player, invalidated by visible traits. Never use the
    // registered record as the preview of a not-yet-confirmed edit.
    RenderTexture print20;
    Material photoInk20;
    int printKey20=-1;
    bool turning20,photoDisabled20;
    static readonly Vector4[] eyes20={
        new Vector4(247,205,336,211),new Vector4(267,206,355,211),new Vector4(246,206,332,211),
        new Vector4(252,218,341,217),new Vector4(273,218,362,217),new Vector4(253,220,343,217)
    };
    static int CardId20(Athlete a,bool female,int face,int skin,int club){
        int cell=a.style+(female?3:0);
        return (((((cell*3+face)*4+skin)*6+a.hair)*6+a.eyes)*9+club+1);
    }
    void ReleasePhoto20(){
        ReleasePrint(ref print20);
        if(photoInk20)Destroy(photoInk20);
        photoInk20=null;printKey20=-1;
    }
    // Portrait generation has no dependence on a visible IMGUI window.
    // A hidden Windows QA player can read back this very same texture.
    bool PrepareCard20(Athlete a){
        if(photoDisabled20)return false;
        if(!photoInk20){
            var painter=Resources.Load<Shader>("Opening/ProfileInk20");
            if(!painter||!painter.isSupported||!Fetch("Opening/Rookies20")){
                photoDisabled20=true;
                if(qa)Debug.LogError("KB20 missing creator art");
                return false;
            }
            photoInk20=new Material(painter){hideFlags=HideFlags.HideAndDontSave};
        }
        int index=CardId20(a,Female18,Face18,Skin18,HomeClub18);
        int cell=a.style+(Female18?3:0);
        if(!print20)print20=new RenderTexture(512,512,0,RenderTextureFormat.ARGB32){
            name="Rookie ID",hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp,
            filterMode=FilterMode.Trilinear,useMipMap=true,autoGenerateMips=true
        };
        if(printKey20!=index||!print20.IsCreated()){
            if(!print20.IsCreated()&&!print20.Create())return false;
            var m=photoInk20;
            m.SetVector("_Cell",new Vector4(cell%3,cell/3,Face18,HomeClub18>=0?1:0));
            m.SetVector("_Eyes",eyes20[cell]);
            m.SetColor("_Hair",Swatch(a.hair,true,a.style));
            m.SetColor("_Eye",Swatch(a.eyes,false,a.style));
            m.SetColor("_Skin",SkinTones18[Skin18]);
            m.SetColor("_Kit",HomeClub18>=0?RookieClubs.Main(HomeClub18):Jade18);
            var prior=RenderTexture.active;
            try{Graphics.Blit(Tex("Opening/Rookies20"),print20,m);}
            finally{RenderTexture.active=prior;}
            printKey20=index;
            if(qa)Debug.Log($"KB20 PHOTO cell={cell} face={Face18} skin={Skin18} hair={a.hair} eyes={a.eyes} club={HomeClub18} key={index}");
        }
        return true;
    }
    bool Photo20(Athlete a,float centerX,float topY,float height,float fraction=.833f){
        if(Event.current!=null&&Event.current.type!=EventType.Repaint)return true;
        if(!PrepareCard20(a))return false;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        if(qa)printed20++;
#endif
        // Keep the crown and both eyes level on each of the four crops.
        float w=height/fraction,x=centerX-w*(a.style==1?.543f:.51f);
        GUI.color=Color.white;
        GUI.DrawTextureWithTexCoords(new Rect(x,topY,w,height),print20,new Rect(0,1-fraction,1,fraction));
        return true;
    }
    void Pose20(int pose){
        fittingYaw=0;turning20=false;PreviewChange(pose);
    }
    void Turn20(float yaw){
        turning20=true;fittingYaw=DeltaAngle(0,yaw);
    }
    void SpinButton20(){
        if(!HasHero)return;
        bool portrait=previewPose==0&&!turning20;
        Rect r=Move(Spin18,0,Lift(Spin18));
        string label=portrait?"3D 회전":previewPose==0?"초상화":"정면";
        Fill(r,A(Midnight18,.82f),8);
        Stamp(portrait||previewPose>0?Mark13.Spin:Mark13.Jersey,r.x+23,r.center.y,23,Sky18);
        RWText(label,r.center.x+13,r.center.y,17,Snow18);
    }
}
}
