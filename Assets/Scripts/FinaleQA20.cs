#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    int reelTest20,verifiedCards20,printed20;
    bool heldTest20;
    void ProofCard20(int variant){
        Check03(isolatedProfile&&qa&&Editing18,"unsafe portrait QA");
        if(!isolatedProfile||!qa||!Editing18)return;
        if(!PrepareCard20(draft)||!print20||!print20.IsCreated()){
            Check03(false,"portrait texture unavailable");return;
        }
        var prev=RenderTexture.active;
        var pixels=new Texture2D(512,512,TextureFormat.RGBA32,false);
        try{
            RenderTexture.active=print20;
            pixels.ReadPixels(new Rect(0,0,512,512),0,0,false);
            pixels.Apply(false,false);
            int solid=0,clear=0,light=0;
            foreach(var p in pixels.GetPixels32()){
                if(p.a>200){solid++;if(p.r+p.g+p.b>245)light++;}
                if(p.a<20)clear++;
            }
            bool ok=solid>43000&&clear>20000&&light>13000&&printKey20==CardId20(draft,Female18,Face18,Skin18,HomeClub18);
            Check03(ok,"invalid portrait readback "+variant);
            if(!ok)return;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(qaDir,"portrait-"+variant+".png"),pixels.EncodeToPNG());
            verifiedCards20|=1<<variant;
            Debug.Log($"KB20 READBACK cell={variant} opaque={solid} transparent={clear} lit={light}");
        }finally{RenderTexture.active=prev;Destroy(pixels);}
    }
    void StudioTest20(){
        if(page18==Page18.Rewind){
            if(age>.43f)Hit18(TopSkip18);
            return;
        }
        if(page18==Page18.Title){
            if(age>.54f)Hit18(TitlePlay18);
            return;
        }
        if(page18==Page18.Pass){
            if(age<.88f)return;
            var saved=new RookieStore18(profileRoot).Read();
            Check03(saved!=null&&saved.look.Equals(player)&&saved.female&&saved.face==2&&saved.skin==1&&
                saved.look.style==2&&saved.look.hair==5&&saved.look.eyes==0,"different portrait on disk");
            Check03(!photoDisabled20&&verifiedCards20==63,"six portrait readbacks required");
            if(record)Check03(printed20>6,"visible capture needs portrait draw calls");
            Debug.Log($"KB20 PAINT readbackMask={verifiedCards20} repaints={printed20}");
            Debug.Log("KB20 STUDIO 6 cuts, 3 faces, 4 skin tones, spin, kick, pitch, run, player file");
            Finish03();return;
        }
        if(page18!=Page18.Create)return;
        if(SceneTime18(0,.8f)){Hit18(Tab18(2));draftName="하늘";draftNumber="45";}
        for(int i=0;i<6;i++){
            if(SceneTime18(i+1,1.35f+1.15f*i)){
                Hit18(Tab18(0));Hit18(Pick18(0,i/3,2));
                Hit18(Tab18(1));Hit18(Pick18(0,i%3,3));Hit18(Pick18(1,i%4,4));Hit18(Pick18(2,5-i,6));
                Hit18(Tab18(2));Hit18(Pick18(0,i%3,3));Hit18(Pick18(1,i,6));
                ProofCard20(i);
                Check03(!turning20&&Female18==(i>2)&&draft.style==i%3&&draft.hair==i&&draft.eyes==5-i&&Skin18==i%4&&Face18==i%3,"wrong face "+i);
            }
        }
        if(SceneTime18(7,8.3f)){
            Touch(new Vector2(223,229),0);Touch(new Vector2(344,229),1);Touch(new Vector2(344,229),2);
            Check03(turning20&&Abs(fittingYaw)>15,"drag did not rotate");
        }
        if(SceneTime18(8,9.15f)){Hit18(Spin18);Check03(!turning20&&previewPose==0,"return to portrait");}
        for(int i=1;i<=3;i++)if(SceneTime18(8+i,9.9f+1.19f*(i-1))){Hit18(StylePose18(i));Check03(previewPose==i,"action tab "+i);}
        if(SceneTime18(12,13.5f))Hit18(StylePose18(0));
        if(SceneTime18(13,14.29f))Hit18(Next18);
    }
    void ReelTest20(){
        if(page18==Page18.Rewind){
            if(reelTest20==0&&age>.51f&&!heldTest20){
                heldTest20=true;
                HoldFilm20(1,true);HoldFilm20(2,true);HoldFilm20(1,false);
                Check03(filmHold20==2&&!reel20.isPlaying,"resumed while application paused");
                float beat=age;TickFilm20();HoldFilm20(2,false);
                Check03(filmHold20==0&&beat==age,"lost film position");
                Debug.Log("KB20 AUDIO nested pause/focus hold returned at "+beat);
            }
            if(reelTest20==0&&age>13.83f){
                Check03(soundStep18>=9&&lateCues20==0&&reel20.clip!=null&&Abs(reel20.clip.length-21)<.01f,"opening cue/track mismatch");
                Hit18(TopSkip18);reelTest20=1;
                Check03(page18==Page18.Title&&backGuard20>clock,"skip debounce");
                EndOpening18();Key18(true,false,false,false);
            }
            if(reelTest20==2&&age>.7f){
                age=14.85f;TickFilm20();
                Check03(lateCues20==11&&soundStep18==10,"late audio burst");
                Key18(true,false,false,false);reelTest20=3;
            }
            // Let the replay end naturally. The title also receives a late end event.
            return;
        }
        if(page18==Page18.Title&&age>.55f){
            Check03(!reel20.isPlaying&&!fx.isPlaying&&!stands.isPlaying&&data18.seq==0,"leak after film");
            if(reelTest20==1||reelTest20==3){Hit18(TitleReplay18);reelTest20++;Check03(page18==Page18.Rewind&&age==0,"no replay");}
            else if(reelTest20==4){EndOpening18();Hit18(TitlePlay18);reelTest20++;}
            return;
        }
        if(page18==Page18.Create&&age>.5f){
            Check03(reelTest20==5&&!turning20&&data18.seq==1&&watched18,"duplicate registration");
            Debug.Log("KB20 REPLAY skipped during kick, returned, replayed, double end ignored");Finish03();
        }
    }
}
}
#endif
