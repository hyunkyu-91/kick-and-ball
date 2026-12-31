#if UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // Exercise the same ink pass, caches and mirrored player rendering as
    // a real match. This QA view never writes a roster or game result.
    static readonly string[][] proofs={
        new[]{"hero0","hero1","hero2","hero3","heroRun0","heroRun1","heroRun2","heroRun3","heroRun0","heroRun1","heroRun2","heroRun3"},
        new[]{"Slide0","Slide1","Slide2","Slide3","Slide4","Slide5","Slide0","Slide1","Slide2","Slide3","Slide4","Slide5"},
        new[]{"Fist0","Fist1","Fist2","Fist3","Fist4","Fist5","Fist6","Fist7","Fist8"},
        new[]{"M0_idle","M0_catch0","M0_scoop","M0_wind0","M0_drive","M0_throw0","M0_catch1","M0_Gather","M0_run0","M0_run1","M0_run2","M0_run3"},
        new[]{"M0_Jump0","M0_Jump1","M0_Jump2","M0_Jump3","M0_Jump0","M0_Jump1","M0_Jump2","M0_Jump3","M0_run0","M0_run1","M0_run2","M0_run3"},
        new[]{"HoduPass","Hodu","HoduRoll","Instinct"},
        new[]{"Coach","SecondTalk","Duel","ScoutNote","DriveStart","DriveBest","HoduFocus","HoduSpark"}
    };
    int proofPage=-1,proofStyle;
    bool ProofQA(){
        if(scenario!="lockerart")return false;
        if(clock<.3f||clock<nextPanel)return true;
        nextPanel=clock+.18f;
        if(stage==0){
            Go(Phase.Title);
            var all=new System.Collections.Generic.HashSet<string>();
            foreach(var list in proofs)foreach(string id in list)all.Add(id);
            foreach(var kv in PlayerMotionData.Frames)Check03(kv.Value.Length==3&&all.Contains(kv.Key),"missing motion "+kv.Key);
            Check03(all.Count==51&&PlayerMotionData.Frames.Count==39,"missing registered art");
        }
        if(stage==proofs.Length*3){
            Check03(uniforms.Sequence==0&&book.revision==0&&kit.Count>=51,"unexpected changes or missing artwork "+kit.Count);
            Debug.Log($"KB11 ART styles=3 motions=39 paintings=12 pages={stage} sheet={Screen.width}x{Screen.height} cached={kit.Count}");
            Finish03();return true;
        }
        proofStyle=stage/proofs.Length;proofPage=stage%proofs.Length;
        if(proofPage==0){
            player=Athlete.Original;player.style=proofStyle;
            player.hair=proofStyle==0?3:proofStyle==1?1:4;player.eyes=proofStyle==2?1:3;
            player.number=proofStyle==0?97:proofStyle==1?23:68;
            if(Arg("-dye")=="light"){
                player.hair=proofStyle==0?4:3;player.eyes=2;player.number=41;
            }
            ApplyWardrobe(true);
        }
        Snap("look"+proofStyle+"-"+proofPage);stage++;
        return true;
    }
    void DrawProof(){
        var old=GUI.matrix;var color=GUI.color;
        GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(Screen.width/968f,Screen.height/960f,1));
        GUI.depth=0;
        Box(0,0,968,960,Ink);
        bool paintings=proofPage>=5;
        int cols=paintings?2:proofPage==1||proofPage==2?3:4;
        string[] shots=proofs[proofPage];
        float w=968f/cols,h=960f/(shots.Length/cols);
        for(int i=0;i<shots.Length;i++){
            string key=shots[i];
            float cx=(i%cols+.5f)*w,cy=(i/cols+.5f)*h;
            bool left=proofPage==0&&i>=8||proofPage==1&&i>=6||proofPage==4&&i>=4;
            Box(cx-w/2+1,cy-h/2+1,w-2,h-2,(i%cols+i/cols)%2==1?Pale:Paper);
            if(paintings){
                var tex=Tex(key);
                Check03(tex is RenderTexture rt&&rt.IsCreated(),"missing painted texture "+key);
                GUI.color=Color.white;
                GUI.DrawTexture(new Rect(cx-w/2+2,cy-h/2+2,w-4,h-4),tex,ScaleMode.ScaleToFit);
            }else{
                float size=Min(w,h-24),feet=cy+.469f*size-8;
                Check03(Tex(key,left) is RenderTexture,"missing dynamic cel "+key);
                bool jump=key=="M0_Jump2"||key=="M0_Jump3"||key=="M0_Gather";
                if(jump){
                    var grip=HighCatch(true,0,key.Substring(3))*size/256;
                    Ball(cx+(left?-1:1)*grip.x,feet+grip.y,size*17/78,0);
                }
                Actor(key,cx,feet,size,left);
                if(key.StartsWith("M0_")&&!jump){
                    int index=System.Array.IndexOf(exchangeArt,key.Substring(3));
                    bool running=key.StartsWith("M0_run");
                    if(index>=0||running||key=="M0_catch1"){
                        var grip=index>=0?InHand(true,0,index,left):CarryGrip(true,0,running?(4.5f+key[key.Length-1]-'0')/13f:1,left);
                        Ball(cx+grip.x*size/78,feet+grip.y*size/78,16*size/78,0);
                    }
                }
                Text(key+(left?"  <":""),cx,cy+h/2-17,17,Ink);
            }
        }
        GUI.matrix=old;GUI.color=color;
    }
}
}
#endif
