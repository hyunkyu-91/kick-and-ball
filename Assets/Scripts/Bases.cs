using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
public sealed partial class Game {
    int Legs=>kick.Homer?4:kick.result==Result.Triple?3:kick.result==Result.Double?2:1;
    bool Clean=>kick.result>=Result.Single&&kick.result<=Result.Triple;
    int Occupied=>practice&&!pitchMode?0:AfterDecision21?m.LastBases:m.Bases;
    const float HomerHold21=.44f;
    float FieldTail=>derby?(kick.Homer?.39f:.31f):kick.Ground?1.36f:kick.Homer?HomerHold21:kick.result==Result.FlyOut?.53f:1.334f;
    bool slideSound,returnSound;

    // Visual timing only. Both players on the base camera belong to the
    // recorded play. Do not show the ball handler receiving their own throw.
    const float BagCut=.30f, RunningTouch=.46f, SlidingTouch=.53f;
    static int HitCover(Kick shot){
        if(shot.result==Result.Single)return FirstCover19(shot);
        if(shot.result==Result.Triple)return shot.who==3?4:3;
        int weakSide=shot.landing.x>=Kick.Home.x?4:2;
        return shot.who==weakSide?6-weakSide:weakSide;
    }
    // The distance to the glove and the length of the relay determine how
    // close the return looks. Match.Play alone awards the bases.
    float ReturnGap=>kick.pickup+Vector2.Distance(kick.landing,path[Legs])/565f-.32f*(Legs-1);
    bool ThroughFirst=>kick.result==Result.Single&&ReturnGap>1.47f;
    float ThrowArrives=>ThroughFirst?.844f:SlidingTouch+.085f+.195f*S(.32f,2.36f,ReturnGap);
    void SafeCall(float time,bool through){
        if(phase!=Phase.Field)return;
        Img("Fade",0,753,540,207+edge,Ink);
        Text(through?"1루 통과":Legs+"루 승부",270,Bottom-111,24,Wh,0,true);
        float touch=through?RunningTouch:SlidingTouch;
        if(time<=touch)return;
        float f=EaseOut(touch,touch+.13f,time);
        Tape(270,Bottom-66,204*f,48,Teal);
        if(f>.7f)Text("세이프!",270,Bottom-66,26,Ink);
    }
    // Both close cameras use the identical lens and ground plane. Clay was
    // painted at 941 x 1672. Its white top is centred at (268,586) in stage
    // units. Register that point, never the bottom of its cast shadow.
    const float CloseRunner19=238, CloseCover19=228, TopY19=589;
    Material closeClay19;
    bool noClay19;
    void ReleaseCloseClay19(){
        if(closeClay19!=null)Destroy(closeClay19);
        closeClay19=null;
    }
    void CloseBackground19(float x){
        if(Event.current!=null&&Event.current.type!=EventType.Repaint)return;
        float zoom=Max(1.30f,Max((H+edge-TopY19)/374f,(TopY19+edge)/586f));
        Rect area=new Rect(x-268*zoom,TopY19-586*zoom,W*zoom,H*zoom);
        Texture art=Tex("C15/Clay");
        GUI.color=Color.white;
        if(closeClay19==null&&!noClay19){
            var shader=Resources.Load<Shader>("C15/CloseClay");
            if(shader&&shader.isSupported)
                closeClay19=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            else{
                noClay19=true;
                if(qa)Debug.LogError("KB19 close base shader missing");
            }
        }
        if(closeClay19==null){GUI.DrawTexture(area,art);return;}
        // 130 units wide in the painting. Keep a roughly 77-unit diagonal
        // even when additional bleed is needed on a very tall display.
        closeClay19.SetFloat("_SourceScale",zoom/.59f);
        Graphics.DrawTexture(area,art,closeClay19);
    }
    // Clear single. The player crosses in front of a second, slightly deeper
    // line of action, overruns the bag and slows on the far side.
    void ThroughCamera(float time){
        float x=Lerp(198,332,S(.01f,.93f,time));
        CloseBackground19(x);
        SafeCrew21(x,time,true);
        int cover=HitCover(kick);
        var gloveStrip=FieldStrip(DefenderKit(cover),false);
        float arrival=ThrowArrives;
        // Plant behind the runner before reaching out. No hand snap to
        // another pose after the catch, including during the result hold.
        float gather=S(arrival-.17f,arrival+.07f,time);
        var guard=new Vector2(x+91+9*gather,TopY19-76+5*gather);
        int pose=time<arrival-.185f?0:time<arrival-.049f?8:11;
        Center("Shadow",guard.x,guard.y,158,31,A(Wh,.83f));
        var palm=PaintPose(gloveStrip,pose,guard,CloseCover19,true,1,true,identity:cover);

        float dt=time-RunningTouch;
        float coast=Clamp01(dt/.574f);
        float distance=dt<0?580*dt:332.92f*coast*(1-.405f*coast);
        int step=FloorToInt(5.5f+distance/53f)&7;
        var run=FieldStrip(RunnerKit(0),true);
        // Cel 5's supporting sole is left of the sprite root by 20 stage
        // units on boy strips and 12 on girl strips at this magnification.
        float shoe=run.path=="C15/MoveRed"||run.path=="C15/MoveMintGirl"?12:20;
        float lift=11*(1-S(-.112f,0,dt))*S(-.215f,-.112f,dt);
        var feet=new Vector2(x+shoe-distance,TopY19+1+23*(1-S(-.4f,-.055f,dt))+21*S(.04f,.36f,dt)-lift);
        Center("Shadow",feet.x-9,feet.y+lift,157,31,A(Wh,.69f));
        PaintPose(run,step,feet,CloseRunner19,false,1,false,identity:100);
        if(dt>=0&&dt<.27f){
            float u=dt/.27f;
            for(int j=0;j<11;j++){
                float f=Clamp01((u-j*.033f)*1.5f);
                float d=Sin(f*PI)*(5+2*(j%4));
                Center("Spot",x+f*(30+j*5),TopY19+5-Sin(f*PI)*(8+j*2),d,d*.65f,A(Wh,.43f*(1-f)));
            }
        }
        float pass=InverseLerp(.51f,arrival,time);
        if(pass>0&&pass<1){
            var start=new Vector2(-38,107);
            var target=guard+gloveStrip.poses[11].Offset(CloseCover19,true);
            var bp=Vector2.Lerp(start,target,pass);
            bp.y-=Sin(PI*pass)*61;
            Bar(bp,bp+(start-target).normalized*55,5,A(Gold,.74f));
            Ball(bp.x,bp.y,Lerp(26,36,pass),time*760);
        }else if(pass>=1)Ball(palm.x,palm.y,36,88);
        SafeCall(time,true);
    }
    // The trailer reaches across from camera left. Stage scale and shoe
    // contact stay constant at first, second and third. Match.Play owns runs.
    void BaseCamera(float time){
        if(ThroughFirst){ThroughCamera(time);return;}
        int end=Legs,cover=HitCover(kick);
        const float skid=.184f;
        float slip=time-(SlidingTouch-skid);
        float push=1-S(0,.45f,time);
        float bagX=267+(end-2)*15*push;
        CloseBackground19(bagX);
        SafeCrew21(bagX,time,false);
        var strip=FieldStrip(DefenderKit(cover),false);
        int pose=time<.24f?0:time<.38f?1:time<.485f?2:3;
        float reach=Abs(strip.poses[3].Offset(CloseCover19).x);
        var guard=new Vector2(bagX-(reach+16+25*push),TopY19-19-21*push);
        Center("Shadow",guard.x+14,guard.y,174,32,A(Wh,.8f));
        var palm=PaintPose(strip,pose,guard,CloseCover19,false,1,true,identity:cover);
        var glove=guard+strip.poses[3].Offset(CloseCover19);
        float arrival=ThrowArrives;
        float ballTime=(time-.15f)/(arrival-.15f);
        // Enter the open lane just inside the runner, not across their face.
        var from=new Vector2(bagX+(end==3?191:136),end==3?-230:end==2?-490:-390);
        var ball=Vector2.Lerp(from,glove,ballTime);
        ball.y-=Sin(PI*Clamp01(ballTime))*48;
        if(slip<0){
            var run=new Vector2(bagX+238-slip*780,TopY19+24+slip*50);
            Center("Shadow",run.x,run.y,157,31,A(Wh,.69f));
            OffensiveRunner(0,run.x,run.y,CloseRunner19,true,time);
        }else{
            var dash=FieldStrip(RunnerKit(0),true);
            int f=SlideBeat(slip);
            // Move the hips continuously through changes in leg extension.
            // Align the final *painted* toe with the near edge of the bag.
            var toe=dash.poses[f].Offset(CloseRunner19);
            var planted=new Vector2(bagX+12,TopY19+1)-dash.poses[11].Offset(CloseRunner19);
            float t=Clamp01(slip/skid);
            float brake=t*(1.32f-.32f*t);
            var hip=Vector2.Lerp(new Vector2(bagX+238,TopY19+24),planted,brake);
            var foot=hip+toe;
            Center("Shadow",hip.x-17,hip.y+4,192,32,A(Wh,.78f));
            PaintPose(dash,f,hip,CloseRunner19,false,1,false,identity:100);
            ClaySpray(foot,-1,slip);
        }
        if(ballTime>=0&&ballTime<1){
            var q=(from-glove).normalized;
            Bar(ball,ball+q*79,9,A(Gold,.57f));Bar(ball,ball+q*54,4,Wh);
            Ball(ball.x,ball.y,Lerp(29,36,S(.45f,1,ballTime)),time*810);
        }else if(ballTime>=1)Ball(palm.x,palm.y,36,95);
        SafeCall(time,false);
    }
    void ClaySpray(Vector2 atFoot,float dir,float time){
        if(time>.70f)return;
        for(int n=0;n<37;n++){
            float u=Clamp01((time-.021f*(n%10))/.49f);
            float k=Sin(PI*u);
            if(k<=0)continue;
            float x=atFoot.x-dir*(10+14*(n%9)+169*u+16*Cos(n*90));
            float y=atFoot.y+16-k*(17+9*(n%8));
            float d=(n%3==0?27+55*u:3+5*u);
            Center("Spot",x,y,d,d*.72f,A(n%3==0?new Color(1,.81f,.54f):Wh,k*(n%3==0?.28f:.87f)));
        }
    }
    static int SlideFrame(float t)=>t<.07f?0:t<.15f?1:t<.26f?2:t<.35f?3:t<.44f?4:5;
    static float SlideGap(float t,int f)=>t<.15f?Lerp(.65f,.40f,EaseOut(0,.177f,t)):f==2?.40f:f==3?.36f:f==4?.28f:.26f;
    void SlideRunner(float baseX,float baseY,float size,float direction,float t){
        var strip=FieldStrip(RunnerKit(0),true);
        int step=SlideBeat(t);
        var toe=strip.poses[step].Offset(size,direction>0);
        float gap=.29f*size*(1-S(0,.205f,t));
        float x=baseX-direction*gap-toe.x,y=baseY+size*.07f-toe.y;
        Center("Shadow",x,y,size*.87f,size*.19f);
        PaintPose(strip,step,new Vector2(x,y),size,direction>0,identity:100);
        if(t>=0&&t<.51f){
            for(int j=0;j<15;j++){
                float u=Clamp01((t-.021f*(j%7))/.36f);
                float xx=x-direction*(.27f+.61f*u+.19f*Sin(j*73))*size;
                float dy=Sin(u*PI)*(.16f+.13f*Cos(j*11));
                float z=size*(.032f+u*.10f);
                Center("Spot",xx,y-dy*size,z,z*.74f,A(j%2==0?Wh:Gold,.58f*Sin(PI*u)));
            }
            float hit=S(.145f,.4f,t);
            if(hit>0)Center("Ring",baseX,baseY,size*(.27f+hit),size*(.15f+.44f*hit),A(Teal,1-hit));
        }
    }
    // Meet the first slide cel without moving the centre backwards.
    // The approach stays on the baseline and dips in as the feet extend.
    const float SlideAt=.925f, RunnerHeight=74f, BagMargin=17f, EntryBack=BagMargin+.65f*RunnerHeight;
    static Vector2 GroundRun(float t,float hitTime){
        float u=Clamp01(t/(hitTime+SlideAt));
        return Vector2.Lerp(Kick.Home,Kick.First+new Vector2(-EntryBack,49),u)+Vector2.up*16*u*(1-u);
    }
    void RunToNext(float t,float u,float zoom,System.Func<Vector2,Vector2> project,bool outed){
        int on=Occupied;
        for(int i=0;i<4;i++){
            if(i>0&&(on>>(i-1)&1)==0)continue;
            int end=outed?Min(4,i+1):Match.RunnerDestination(i,on,kick.result);
            float advance=t/(kick.Homer?.86f:1.17f);
            bool checkBack=i>0&&outed;
            if(Clean){
                // Cut to the close-up before this runner arrives. Never show
                // them standing on a bag and then approaching it a second time.
                float leftToRun=ThroughFirst?.43f:.51f;
                float read=i==0?.035f:.016f*(i-1);
                advance=(Legs-leftToRun)*InverseLerp(read,kick.duration+BagCut,t);
            }
            float turn=kick.Ground?kick.duration+.05f:(kick.duration+.42f)*.5f;
            if(checkBack){
                // The rules hold existing runners on either kind of out.
                // Their short lead must therefore resolve back to the bag.
                float home=kick.duration+(kick.Ground?1.16f:.42f);
                advance=(kick.Ground?.45f:.31f)*S(i*.027f,turn,t)*(1-S(turn,home,t));
            }
            if(i==0&&kick.Ground)advance=Clamp01(t/(kick.duration+1.23f));
            if(i==0&&kick.result==Result.FlyOut)advance=Min(advance,.8f);
            float dist=Min(3.999f,Min(end,i+advance));
            int seg=FloorToInt(dist);
            var p=project(Vector2.Lerp(path[seg],path[seg+1],dist-seg));
            bool left=seg==1||seg==2;
            if(checkBack&&t>turn)left=!left;
            if(i==0&&kick.Ground){
                float slide=t-kick.duration-SlideAt;
                if(slide>=0){
                    var bag=project(Kick.First);
                    float drop=(49-RunnerHeight*.15f)*(1-S(0,.205f,slide));
                    float reach=BagMargin*(1-.8f*S(.08f,.205f,slide));
                    SlideRunner(bag.x-reach*zoom,bag.y+drop*zoom,RunnerHeight*zoom,1,Min(.205f,slide));continue;
                }
                p=project(GroundRun(t,kick.duration));
            }
            if(p.y>H+edge+90||p.x<-92||p.x>622)continue;
            bool stop=checkBack&&(advance<=.018f||Abs(t-turn)<.057f)||advance>=end-i||kick.result==Result.FlyOut&&i==0&&u==1;
            // The simplified rules hold a lead runner at first even when
            // the kick is retired there. Clear that secondary figure during
            // the push-in, before it can obscure the ball or the late toe.
            float visible=checkBack&&kick.Ground&&i==1?1-S(.38f,.735f,t-kick.duration):1f;
            if(visible<=0)continue;
            Center("Shadow",p.x,p.y,61*zoom,14*zoom,A(Color.white,visible));
            if(visible<1){
                if(stop)Neutral19(ActiveSlot21(i),p,74*zoom,left,visible,t,0,!pitchMode);
                else PaintPose(FieldStrip(RunnerKit(i),true),RunBeat(ActiveSlot21(i),t),p,74*zoom,!left,visible,identity:100+i);
            }else OffensiveRunner(i,p.x,p.y,74*zoom,left,t,stop);
            if(i==0&&!pitchMode)Center("Base",p.x,p.y-81*zoom,16,16,Teal);
        }
    }
    void PlaySounds(){
        if(!catchFx&&age>kick.duration){
            catchFx=true;
            FX(kick.Homer?1:2,kick.low?.34f:.60f);
        }
        float extra=age-kick.duration;
        if(!slideSound&&(Clean&&extra>BagCut+(ThroughFirst?RunningTouch:SlidingTouch-.17f)||kick.Ground&&extra>SlideAt)){
            slideSound=true;
            if(ThroughFirst)FX(2,.37f);else FX(11,.44f);
        }
        if(!returnSound&&(Clean&&extra>BagCut+ThrowArrives||kick.Ground&&extra>FirstOut)){
            returnSound=true;FX(2,.6f);
        }
    }
}
}
