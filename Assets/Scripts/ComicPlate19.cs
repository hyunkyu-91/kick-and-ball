using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // Keep the reaction illustrations distinct from the freely rotatable model.
    // In each row the pupil positions are in the artist's top-left coordinate system.
    static readonly Vector4[] pupils19={
        new Vector4(.580f,.332f,.769f,.382f),new Vector4(.600f,.358f,.801f,.417f),
        new Vector4(.559f,.307f,.749f,.368f),new Vector4(.552f,.348f,.753f,.435f),
        new Vector4(.704f,.335f,.858f,.416f),new Vector4(.531f,.357f,.752f,.438f),
        new Vector4(.285f,.435f,.508f,.358f)
    };
    Material brush19;
    readonly RenderTexture[] reaction19=new RenderTexture[2];
    readonly int[] plateId19={-1,-1};
    void ReleasePortraits19(){
        for(int j=0;j<2;j++){ReleasePrint(ref reaction19[j]);plateId19[j]=-1;}
        if(brush19)Destroy(brush19);
    }
    int ComicPlayer19(){
        bool female=RookieLook?Female18:player.style==1;
        return Clamp(player.style,0,2)+(female?3:0);
    }
    Texture ComicPlate19(bool rival){
        int cell=rival?6:ComicPlayer19(),slot=rival?0:1;
        int tone=RookieLook&&!rival?Skin18:0;
        int club=rival?AwayClub18:HomeClub18;
        int id=((((cell*4+tone)*6+player.hair)*6+player.eyes)*10+club+1);
        RenderTexture rt=reaction19[slot];
        if(plateId19[slot]==id&&rt&&rt.IsCreated())return rt;
        if(!brush19){
            var shader=Resources.Load<Shader>("Reaction/Ink19");
            if(!shader||!shader.isSupported){
                if(qa)Debug.LogError("KB19 missing comic inks");
                return null;
            }
            brush19=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        }
        var atlas=Tex(cell<3?"Reaction/LineDrive19":"Reaction/FastBreak19");
        if(!rt)rt=reaction19[slot]=new RenderTexture(640,640,0,RenderTextureFormat.ARGB32){
            filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,
            hideFlags=HideFlags.DontSave,name=rival?"Against the light":"Read the seam"
        };
        if(!rt.IsCreated())rt.Create();
        var eye=pupils19[cell];
        int tile=cell==6?0:cell<3?cell:cell-2;
        brush19.SetVector("_Cell",new Vector4(tile%2,1-tile/2,cell,tone));
        brush19.SetVector("_Pupils",eye);
        brush19.SetColor("_Hair",Swatch(player.hair,true,player.style));
        brush19.SetColor("_Iris",Swatch(player.eyes,false,player.style));
        brush19.SetColor("_Team",club>=0?RookieClubs.Main(club):(rival?Flare:Lagoon));
        brush19.SetColor("_Skin",SkinTones18[tone]);
        var prev=RenderTexture.active;
        try{Graphics.Blit(atlas,rt,brush19);plateId19[slot]=id;}
        finally{RenderTexture.active=prev;}
        return rt;
    }
}
}
