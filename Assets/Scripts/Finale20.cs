using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // One timeline for both the live game and frame-stepped video capture.
    const float Safe20=5.10f, Loaded20=6.52f, Walk20=8.38f, Silence20=10.50f;
    const float Pitch20=11.92f, Release20=12.86f, Strike20=13.70f, Follow20=14.22f;
    const float Back20=16.24f, Spring20=17.84f, IntroLength20=21f;
    AudioSource reel20;
    float backGuard20;
    int lateCues20,filmHold20;
    void StartFilm20(){
        // Load the contiguous shots before starting the music clock, even on replay.
        Tex("Opening/Lights20");Tex("Opening/Promise20");Tex("Opening/film");
        Tex("Opening/places");Tex("Opening/night");Tex(Strip("Bowl").path);Tex(Strip("Bridge").path);
        lateCues20=filmHold20=0;
        backGuard20=clock+.23f;
        if(!reel20){if(qa)Debug.LogError("KB20 missing audio source");return;}
        if(!effects[15])reel20.clip=effects[15]=Resources.Load<AudioClip>("Opening/Promise20Score");
        if(qa){
            var clip=effects[15];
            if(!clip||clip.frequency!=24000||clip.channels!=1||Abs(clip.length-IntroLength20)>.01f)
                Debug.LogError("KB20 score missing or wrong format");
            else Debug.Log($"KB20 SCORE samples={clip.samples} length={clip.length:F3} muted={muted}");
        }
        FX(15,.88f);
    }
    // A focus loss and a platform pause can overlap. Each one owns a bit.
    // Never restart the music on resume and never unpause it after a skip.
    void HoldFilm20(int cause,bool hold){
        if(!Story18||page18!=Page18.Rewind)return;
        int before=filmHold20;
        filmHold20=hold?before|cause:before&~cause;
        if((before!=0)==(filmHold20!=0))return;
        void HoldAudio(AudioSource a){
            if(!a)return;
            if(hold)a.Pause();else a.UnPause();
        }
        HoldAudio(reel20);HoldAudio(stands);HoldAudio(fx);HoldAudio(parkBed);
    }
    void StopFilm20(){
        filmHold20=0;
        if(reel20)reel20.Stop();
        if(fx)fx.Stop();
        if(stands)stands.Stop();
        if(parkBed){parkBed.Stop();parkBed.volume=0;}
        bedVolume=0;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        if(qa&&record)System.IO.File.AppendAllText(System.IO.Path.Combine(qaDir,"film-end.tsv"),frame+"\n");
#endif
        if(qa)Debug.Log($"KB20 FILM elapsed={age:F3} step={soundStep18} stopped={reel20!=null&&!reel20.isPlaying} skippedCues={lateCues20} signing={filmToSigning18}");
    }
    float Stands20(float t){
        if(t<Silence20)return (.042f+.096f*S(4.85f,5.34f,t))*(1-S(9.8f,Silence20,t));
        return .23f*S(Strike20,Follow20,t)*(1-S(15.81f,Back20,t));
    }
    void TickFilm20(){
        if(filmHold20!=0)return;
        // Use the audio clock to recover from a slow frame. Muted, focus loss
        // and deterministic QA all keep the ordinary unscaled game clock.
        if(!qa&&!muted&&reel20&&reel20.isPlaying&&reel20.timeSamples>0){
            float seconds=reel20.timeSamples/(float)reel20.clip.frequency;
            if(seconds>age+.06f)age=seconds;
        }
        Cue18(2.58f,0,9,.18f);
        Cue18(4.94f,1,10,.48f);
        Cue18(Safe20,2,3,.53f);
        Cue18(5.45f,3,14,.29f);
        Cue18(Walk20+.27f,4,16,.58f);
        Cue18(Walk20+.95f,5,17,.76f);
        Cue18(10.76f,6,8,.67f);Cue18(11.53f,7,8,.49f);
        Cue18(Release20,8,7,.49f);
        Cue18(Strike20,9,4,.89f);
        Cue18(Follow20,10,13,.28f);
        Cue18(Back20,11,11,.58f);Cue18(Back20+.36f,12,10,.51f);
        Cue18(Back20+.78f,13,9,.31f);
        if(age+.0001f>=IntroLength20)EndOpening18();
    }
    void Veil20(Color ink,float opacity){
        if(opacity>0)Box(0,-edge,W,H+edge*2,A(ink,Clamp01(opacity)));
    }
    void Words20(string words,float y,float pt,float u,Color ink){
        float h=y+9*(1-u);
        RWText(words,270,h+2,pt,A(Midnight18,.83f*u));
        RWText(words,270,h,pt,A(ink,u));
    }
    void LowLight20(float depth=385){
        Shade18(H-depth,depth+edge,A(Midnight18,.98f));
    }
    void Promise20(int frameId,float x,float y,float zoom,float opacity=1){
        var uv=new Rect(frameId%2*.5f+.003f,frameId<2?.503f:.003f,.494f,.494f);
        Still18("Promise20",new Rect(0,-edge,W,H+2*edge),uv,x,y,zoom,opacity);
    }
    void Bases20(float y,float fill){
        for(int i=0;i<3;i++){
            bool last=i==0;
            float x=270+(i-1)*27,h=y+(i==1?-14:0);
            DiamondStar(x,h,16,Midnight18);
            DiamondStar(x,h,13,last?Color.Lerp(Snow18,Citrus18,fill):Citrus18);
            if(last){
                DiamondStar(x,h,10,A(Midnight18,1-fill));
                if(fill>0&&fill<1)DiamondStar(x,h,13+26*fill,A(Citrus18,(1-fill)*.72f));
            }
        }
    }
    void FinalScore20(float t){
        float u=S(0,2.83f,t),q=S(.13f,.62f,t);
        // Use a wide view of the stands, with real sky above the light banks.
        Still18("Lights20",new Rect(0,-edge,W,H+2*edge),new Rect(0,0,1,1),.5f,.82f,1+.074f*u);
        Shade18(-edge,292+edge,A(Midnight18,.82f),true);
        LowLight20(482);
        Lead("CHAMPIONS   /   FINAL",270,158-10*q,16,Citrus18);
        CrestLine(270,173-9*q,112*q,Citrus18);
        Words20("챔피언스리그 결승",202,33,q,Snow18);
        float y=663+16*(1-q);
        Lead("3",190,y,77,Snow18);Lead("5",350,y,77,Snow18);
        DiamondStar(270,y-9,7,Citrus18);DiamondStar(270,y+11,7,Citrus18);
        RWText("9회 말",176,y+78,24,Snow18);RWText("2아웃",364,y+78,24,Snow18);
        Bases20(y+84,0);
        Words20("두 점 차. 아웃 하나면 끝이었다.",831,25,S(.47f,.85f,t),Snow18);
        Veil20(Midnight18,1-S(0,.46f,t));
    }
    void PromiseBeats20(float t){
        if(t<Safe20){
            float u=S(2.52f,Safe20+.33f,t);
            if(t<2.83f)FinalScore20(t);
            Promise20(0,.35f+.1f*u,.19f,1+.074f*u,S(2.53f,2.82f,t));
            LowLight20(334);
            Words20("“네 타석까지 꼭 이어 줄게.”",812,32,S(2.77f,3.12f,t),Snow18);
        }else if(t<Loaded20){
            float f=t-Safe20,u=S(0,.33f,f);
            Promise20(1,.53f,.76f,1.18f-.16f*u);
            Veil20(Citrus18,.34f*(1-S(0,.14f,f)));
            Grain18(t,26,.84f,true);
            LowLight20(254);
            float v=S(.22f,.39f,f),y=830+(1-v)*34;
            Words20("세이프!",y,50+12*(1-v),v,Citrus18);
        }else if(t<Walk20){
            float u=S(Loaded20,Walk20+.16f,t);
            Promise20(2,.48f,.1f,1.08f-.078f*u);
            LowLight20(379);Grain18(t,22,.51f,true);
            Bases20(736,S(Loaded20+.1f,Loaded20+.63f,t));
            Words20("9회 말   2아웃   만루",795,31,S(Loaded20,Loaded20+.25f,t),Snow18);
        }else{
            float u=S(Walk20,Silence20+.35f,t);
            Promise20(3,.46f,.67f,1.01f+.073f*u);
            Grain18(t,16,.46f,true);LowLight20(332);
            Words20("이제 내 차례다.",808,34,S(Walk20+.15f,Walk20+.51f,t),Snow18);
        }
    }
    void SilenceBeat20(float t){
        float u=S(Silence20,Pitch20,t);
        const float cut=452;
        Strip18(1,-edge,cut+edge,.48f+.036f*u,1.01f+.16f*u);
        Strip18(2,cut,H+edge-cut,.59f-.07f*u,1.08f-.074f*u);
        Box(0,cut-4,540,8,Midnight18);Box(0,cut-2,540,3,Citrus18);
        LowLight20(360);
        Words20("모두가 숨을 죽였다.",812,31,S(Silence20,Silence20+.17f,t),Snow18);
        Veil20(Midnight18,.35f*S(11.7f,Pitch20,t));
    }
    // The mound is at 76.7% of the stadium image. Keep its feet anchored
    // while following the kick up into the pole lights and then the night sky.
    void UnderLights20(float scale,float center,float mound){
        Img("Opening/Lights20",center-431*scale,mound-1398*scale,862*scale,1824*scale);
    }
    void Delivery20(float t){
        const float feet=574, size=210, xAtRelease=320;
        float phase20=Clamp01((t-Pitch20)/(Release20-Pitch20));
        float flight=t-Release20;
        bool held=flight<0;
        UnderLights20(Max(1.02f,(H+edge+2-feet)/426),270,feet);
        int n=BowlBeat(phase20,Max(0,flight),held);
        float x=n<12?anchorStep[n]:n>=20?354:n==12?342:344;
        var pos=new Vector2(xAtRelease+(x-354)*size/348,feet);
        Center("Shadow",pos.x-25,feet,110,15,A(Color.white,.66f));
        var hand=PaintPose(Strip(n<12?"Bowl":"Bridge"),n%12,pos,size,false,1,true);
        const float diameter=42;
        if(held){Ball(hand.x,hand.y,diameter,phase20*114-114);return;}
        var palm=new Vector2(xAtRelease,feet)+Strip("Bowl").poses[7].Offset(size);
        float f=Clamp01(flight/(Strike20-Release20)),u=f/(3.88f-2.88f*f);
        float d=Lerp(diameter,237,u);
        float cx=Lerp(palm.x,242,u)+11*Sin(PI*f);
        float cy=Lerp(palm.y,848,u)-9*Abs(Sin(PI*f*2))*(1-u);
        Center("Shadow",cx,cy+d*.47f,d*1.22f,d*.32f);
        Ball(cx,cy,d,422*f+151*u);
        Shade18(-edge,238+edge,A(Midnight18,.31f),true);
    }
    void Contact20(float f){
        float u=S(0,.098f,f),v=S(.27f,.63f,f);
        Scene18(-1,1.02f+.173f*u-.096f*v,.48f,.69f);
        Grain18(Strike20+f*.53f,35,.92f,true);
        Veil20(Snow18,.84f*(1-S(0,.125f,f)));
    }
    Vector2 FlightPoint20(float a){
        float u=1-Pow(1-a,3);
        return new Vector2(235+93*u+44*Sin(PI*a),652-376*u+138*a*a);
    }
    void SkyBall20(float f){
        float u=1-Pow(1-f,3),k=Lerp(1.09f,.704f,u);
        float mid=270-25*u,mound=Lerp(574,1398*k-edge-24,u);
        UnderLights20(k,mid,mound);
        // The pitcher follows the kick until the camera tilts above her head.
        float actorScale=k/Max(1.02f,(H+edge+2-574)/426);
        if(mound-235*actorScale<Bottom){
            var spot=new Vector2(mid+43*actorScale,mound);
            Center("Shadow",spot.x-25*actorScale,mound,110*actorScale,15*actorScale,A(Color.white,.66f));
            PaintPose(Strip("Bowl"),11,spot,210*actorScale,false,1,true);
        }
        var ball=FlightPoint20(f);
        float r=1/(1+9*f),d=224*r;
        for(int i=1;i<=13;i++){
            var from=FlightPoint20(Max(0,f-i*.012f));
            var to=FlightPoint20(Max(0,f-(i-1)*.012f));
            float s=(14-i)/14f;
            if((from-to).sqrMagnitude>.03f)Bar(from,to,Max(1,d*.52f*s),A(Citrus18,.69f*s));
        }
        Ball(ball.x,ball.y,d,1140*f-28);
        float spark=S(.42f,.89f,f);
        if(spark>0){
            DiamondStar(ball.x-d*.18f,ball.y-d*.25f,14*spark,A(Snow18,.96f*spark));
            DiamondStar(ball.x+19,ball.y-24,6*spark,A(Citrus18,.77f*spark));
        }
    }
    void Rewind20(float t){
        float s=(t-Back20)/(Spring20-Back20);
        // The last airborne frame comes back first. Revisit the promise on
        // the way back, so the transition belongs to this particular play.
        if(s<.28f)SkyBall20(1-S(0,.28f,s));
        else if(s<.36f)Contact20(.23f);
        else if(s<.45f)Delivery20(Lerp(Strike20-.02f,Pitch20,InverseLerp(.36f,.45f,s)));
        else if(s<.55f)SilenceBeat20(11.1f);
        else if(s<.64f)Promise20(3,.44f,.8f,1.02f);
        else if(s<.73f)Promise20(1,.55f,.9f,1.08f);
        else Promise20(0,.42f,.19f,1.07f);
        float v=S(0,.16f,s);
        Veil20(Midnight18,.57f*v);
        for(int i=0;i<26;i++){
            float y=Repeat(901*i+330*s,990)-10,w=65+17*(i%6);
            float x=Repeat(131*i-1750*s*(1+i%6*.1f),765)-136;
            Box(x,y,w,1+i%3,A(i%4==0?Sky18:Ice18,v*.27f*(.65f+.34f*Sin(i*3.4f))));
        }
        for(int i=0;i<3;i++)Stamp(Mark13.Back,270+(i-1)*51,454,78,A(Snow18,v*(.56f+.43f*Sin(18*s+1.4f*i))));
        Lead("R E W I N D",270,525,19,A(Snow18,v));
        Veil20(Snow18,S(.73f,1,s));
    }
    void Opening18(){
        float t=Min(age,IntroLength20);
        if(t<2.53f)FinalScore20(t);
        else if(t<Silence20)PromiseBeats20(t);
        else if(t<Pitch20)SilenceBeat20(t);
        else if(t<Strike20)Delivery20(t);
        else if(t<Follow20)Contact20(t-Strike20);
        else if(t<Back20)SkyBall20(InverseLerp(Follow20,Back20,t));
        else if(t<Spring20)Rewind20(t);
        else{
            float u=S(Spring20,IntroLength20,t);
            Scene18(0,1.12f-.099f*u,.66f,.65f);
            Grain18(t,22,.55f,true);LowLight20(369);
            Words20("처음, 내 이름을 적던 날.",801,31,S(18.24f,18.67f,t),Snow18);
            Veil20(Snow18,1-S(Spring20,Spring20+.46f,t));
            Veil20(Midnight18,S(20.48f,IntroLength20,t));
        }
        Small18("건너뛰기",TopSkip18);
        Box(0,Bottom-4,540*Clamp01(t/IntroLength20),4,Citrus18);
    }
}
}
