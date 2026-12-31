using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
public sealed partial class Game {
    // Local time starts on the first contact frame. Never freeze Unity or advance the
    // simulation from OnGUI: pause, recapture and low frame rates cannot replay the kick.
    const float Contact=2f/30f, Stop=.19f, Second=.433f, Third=.68f;
    const float Split=1.485f, Back=1.653f, Depart=1.70f, Airborne=1.975f;
    float contactStamp=-1,stadiumStamp;
    // Match the pose clock to the impact clock until the comic cuts away.
    // Fielders keep their independent phase offsets instead of resetting.
    float StandsClock=>IsHomer&&contactStamp>=0?stadiumStamp+Max(0,Beat-Depart):clock;
    int cue;
    Material comic;
    bool IsHomer => phase==Phase.Impact && kick.Homer;
    // Neutralise floating point drift on exact frame boundaries (e.g. 1.7 at 30 Hz).
    // Keep the impact freeze and flight sequence identical. Shorten only
    // the reactions between them on routine multi-HR appearances.
    bool quickReaction;
    float ContactTime=>contactStamp<0?-1:age-contactStamp+.00001f;
    float Beat{
        get{
            float t=ContactTime;
            if(!quickReaction||t<=Stop)return t;
            if(t<.535f)return Lerp(Stop,Third,InverseLerp(Stop,.535f,t));
            if(t<.945f)return Lerp(Third,Split,InverseLerp(.535f,.945f,t));
            return Split+t-.945f;
        }
    }
    internal static bool ShortReaction(bool practicePlay,int count,bool special,int bases,int inning,int margin){
        if(count<=0||special)return false;
        if(practicePlay)return true;
        if(bases==7)return false;
        int runs=1+(bases&1)+((bases>>1)&1)+((bases>>2)&1);
        return !(inning>=7 && margin<=0 && margin+runs>=0);
    }
    // Last approach sample stays short of the ball even between 60 Hz ticks.
    float ImpactAge => !IsHomer?age:Beat<0?Min(age,.055f):Contact+Max(0,Beat-Depart);
    static float S(float a,float b,float v)=>SmoothStep(0,1,InverseLerp(a,b,v));
    static float EaseOut(float a,float b,float v){
        float x=1-InverseLerp(a,b,v);return 1-x*x*x;
    }

    void InitReaction(){
        var shader=Resources.Load<Shader>("Reaction/TripleImpact");
        bool supported=shader!=null&&shader.isSupported;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        if(qa&&Arg("-printFallback")=="yes")supported=false;
#endif
        if(supported){
            comic=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            comic.SetTexture("_Fans",Tex("Believe"));
        }else Debug.LogWarning("Missing comic shader, using print fallback.");
        PrepareMotor();
    }
    void StartImpact(){
        contactStamp=-1;cue=0;
        quickReaction=kick.Homer&&ShortReaction(practice,practice?trialHR:m.HR,
            revisiting||clutch||derby&&(trial==4||trialHR==2),m.Bases,m.Inning,m.Away-m.Home);
        if(!kick.Homer){
            bool ok=kick.distance>0;
            bool clean=ok&&!outside&&Abs(kick.error)<PerfectWindow(kick.placed);
            FX(!ok?2:clean?4:3);
            if(clean)KickPulse(false);
        }
        Go(Phase.Impact);
    }
    void ImpactStep(){
        if(!kick.Homer){
            if(age>(kick.distance>0?.35f:.30f)){
                if(kick.distance>0){Go(Phase.Field);catchFx=false;}
                else FinishPitch();
            }
            return;
        }
        if(age+.00001f<Contact)return;
        if(contactStamp<0){
            contactStamp=age;stadiumStamp=clock;
            KickPulse(true);
            FX(8); // shoe on rubber, second low pulse
            if(qa)Debug.Log($"KB02 CONTACT elapsed={age:F3} t={clock:F3} paused={paused} vibration={feedback} muted={muted}");
        }
        if(Beat>=Stop && cue==0){cue=1;FX(9,.53f);NoteCut("PITCHER");}
        if(Beat>=Second && cue==1){cue=2;FX(10,.66f);NoteCut("KICKER");}
        if(Beat>=Third && cue==2){cue=3;FX(11,.58f);NoteCut("CROWD");}
        if(Beat>=Split && cue==3){cue=4;FX(12,.40f);NoteCut("OPEN");}
        if(Beat>=Depart && cue==4){cue=5;FX(13,.88f);FX(14);NoteCut("LAUNCH");}
        if(Beat>=Airborne){
            NoteCut("FLIGHT");
            Go(Phase.Field);catchFx=false;
        }
    }
    void NoteCut(string s){
        if(qa)Debug.Log($"KB02 {s} beat={Beat:F3} t={clock:F3} actual={ContactTime:F3} compact={quickReaction}");
    }
    // Each source has its own eye anchor. The reveal scales around the anchor, not
    // around screen centre. Changing the phone's aspect never stretches a face.
    static Vector4 PlateUV(float left,float top,float width,float height) =>
        new Vector4(left,top,1/width,1/height);
    void DrawComic(){
        float t=Beat;
        if(t<Stop || t>=Back)return;
        // Portrait tablets also get a full page. A wide desktop window keeps a
        // centred 4:5 print, so no expression needs to be stretched horizontally.
        float width=Min(Screen.width,Floor(Screen.height*.8f));
        float leftEdge=Floor((Screen.width-width)*.5f);
        float aspect=Screen.height/width;
        float slice=.49f;
        float a=EaseOut(Stop,Stop+.164f,t), b=EaseOut(Second,Second+.18f,t), c=EaseOut(Third,Third+.164f,t);
        float exit=S(Split,Back,t);
        float pull=S(Split-.07f,Back,t);
        float wide=InverseLerp(1.74f,1.25f,aspect);
        Texture pitcher=ComicPlate19(true),athlete=ComicPlate19(false);
        Vector4 rival,hodu;
        Vector2 spark=new Vector2(.4307f,.5077f);
        bool ink=athlete!=null&&pitcher!=null;
        if(ink){
            float rw=.843f*(1+.119f*(1-a)+.06f*S(Stop,Split,t)+.048f*pull);
            float hw=Max(1.27f,aspect*.712f)*(1+.08f*(1-b)+.068f*S(Second,Split,t)+.054f*pull);
            var eyes=pupils19[ComicPlayer19()];
            float topEye=Lerp(.124f,.151f,wide);
            rival=PlateUV(.692f-rw*.397f,topEye-rw*.392f/aspect,rw,rw/aspect);
            hodu=PlateUV(.336f-hw*eyes.x,.406f-hw*eyes.y/aspect,hw,hw/aspect);
            spark=new Vector2(eyes.x,1-eyes.y);
        }else{
            pitcher=Tex("Rival");athlete=Tex("Instinct");
            rival=PlateUV(-.133f,-.038f,1.133f,1.133f/aspect);
            hodu=PlateUV(-.226f,.01f,1.3f,1.014f);
        }
        float fsize=Max(1.238f-.232f*wide,aspect*.538f)*(1+.13f*(1-c)+.05f*S(Third,Split,t)+.035f*pull);
        var crowd=PlateUV(1-fsize,1-fsize/aspect,fsize,fsize/aspect);
        if(comic==null){
            FallbackCut(leftEdge,width,rival,hodu,crowd,a,b,c,exit,pitcher,athlete);
            return;
        }
        comic.SetTexture("_Batter",athlete);
        comic.SetTexture("_Pitcher",pitcher);
        comic.SetVector("_RivalRect",rival);
        comic.SetVector("_HoduRect",hodu);
        comic.SetVector("_FansRect",crowd);
        comic.SetVector("_Wipes",new Vector4(a,b,c,exit));
        comic.SetVector("_Print",new Vector4(aspect,slice,t,ink?1:0));
        comic.SetVector("_Spark19",new Vector4(spark.x,spark.y,0,0));
        GUI.color=Color.white;
        Graphics.DrawTexture(new Rect(leftEdge,0,width,Screen.height),Texture2D.whiteTexture,comic);
    }
    void FallbackCut(float left,float w,Vector4 rival,Vector4 hodu,Vector4 fans,float a,float b,float c,float exit,Texture red,Texture green){
        // With a physical-pixel grid both neighbours share the exact same edge.
        // Rounding independently scaled GUI rectangles left hairline gaps on 20:9.
        float h=Screen.height;
        int columns=Clamp(RoundToInt(w*.32f),64,192);
        GUI.color=A(Color.white,1-exit);
        void Strip(Texture tex,Vector4 box,float x0,float x1,float y0,float y1){
            if(y0>=y1||x0>=x1)return;
            if(tex==red||tex==green)Box(left+x0,y0,x1-x0,y1-y0,A(tex==green?Lagoon:Flare,1-exit));
            GUI.color=A(Color.white,1-exit);
            GUI.DrawTextureWithTexCoords(new Rect(left+x0,y0,x1-x0,y1-y0),tex,
                new Rect((x0/w-box.x)*box.z,1-(y1/h-box.y)*box.w,(x1-x0)/w*box.z,(y1-y0)/h*box.w));
        }
        Texture gold=Tex("Believe");
        for(int i=0;i<columns;i++){
            float x0=Round(w*i/columns),x1=Round(w*(i+1)/columns);
            float q=(x0+x1)*.5f/w;
            float y0=Round(.49f*q*h),y1=Round(h-.51f*q*h);
            Strip(red,rival,x0,x1,0,Round(y0*a));
            if(q<=b)Strip(green,hodu,x0,x1,y0,y1);
            Strip(gold,fans,x0,x1,Round(h-(h-y1)*c),h);
        }
        void Line(float v){
            Vector2 start=new Vector2(left,v),end=new Vector2(left+w,h*.49f);
            Bar(start,end,w*.026f,A(Ink,1-exit));Bar(start,end,w*.011f,A(Wh,1-exit));
        }
        if(a>.9f)Line(0);
        if(c>.9f)Line(h);
    }
    void DrawContact(float x,float y,float seconds){
        // A still ink-burst at the actual toe, released again after the three faces.
        if(Beat<0)return;
        float s=S(0,.18f,Max(0,seconds-Contact));
        float alpha=1-s;
        if(alpha<=0)return;
        Box(-42,-edge-50,624,H+2*edge+100,A(Ink,.155f*alpha));
        Vector2 centre=new Vector2(x,y+25);
        for(int i=0;i<42;i++){
            float angle=(i+.23f)*PI*2/42;
            Vector2 v=new Vector2(Cos(angle),Sin(angle));
            float n=70+(i*71)%125;
            Vector2 start=centre+v*(n+250*s);
            Vector2 end=centre+v*(n+54+(i*173)%230+280*s);
            Bar(start,end,1+i%3,A(i%3==0?Gold:Wh,(.44f+.12f*(i%4))*alpha));
            if(i%4==0)Center("Base",end.x,end.y,9,16,A(Gold,alpha));
        }
    }
}
}
