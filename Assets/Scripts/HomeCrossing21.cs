using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
public sealed partial class Game {
    float FinalHome21=>HomeTime21(m.LastRuns-1);
    void HomeBackground21(){
        Img("C15/Plate",-160,-114-edge,860,1529+edge*2);
        if(RookieLook)StadiumAds18(true,true);
    }
    void HomeCrossing21(){
        float t=age;
        // The home plate in the existing reverse-angle painting. Third is to
        // camera right. Plant the fifth run cel on the top of the white plate.
        float ground=627-edge*.032f;
        Official21(new Vector2(94,ground-81),160,true,Signal21.Homer,t);
        int count=m.LastRuns;
        for(int i=count-1;i>=0;--i){
            int id=m.LastScorer(i);
            bool last=i==count-1;
            float dt=t-HomeTime21(i);
            if(dt<-.51f||!last&&dt>.52f)continue;
            float d=657*dt;
            if(last&&dt>=0){
                float r=Clamp01(dt/.358f);
                d=117.60f*r*(2-r);
            }
            float x=281-d;
            float h=last?189:159;
            float y=ground+Clamp(d*.22f,-20,31);
            var foot=new Vector2(x,y);
            int slot=LineupSlot21(id,!pitchMode,m.PlayerOrder);
            var run=FieldStrip(OffensiveKit21(slot,!pitchMode),true);
            Center("Shadow",x-4,y+2,.79f*h,.14f*h,A(Color.white,.85f));
            if(last&&dt>=.354f){
                float bounce=Sin(Clamp01((dt-.354f)/.22f)*PI);
                foot.y+=4*bounce;
                Neutral19(slot,foot,h-4*bounce,false,1,t,dt<.515f?1:2,!pitchMode);
            }else{
                int step=FloorToInt(5.44f+d/38f)&7;
                PaintPose(run,step,foot,h,false,1,false,identity:200+slot);
            }
            // A small burst on each foot strike. Score progression is read
            // from the same clock without callbacks, timers or score writes.
            if(dt>=0&&dt<.275f){
                float a=dt/.275f;
                Center("Ring",270,ground+2,61+113*a,15+37*a,A(Gold,.86f*(1-a)));
                for(int j=0;j<8;j++){
                    float side=(j%2==1?-1:1)*(37+j*10);
                    float z=3+6*(1-a);
                    Center("Spot",270+side*a,ground-(18+j*5)*Sin(a*PI),z,z,A(Milk,1-a));
                }
            }
        }
        for(int i=0;i<50;i++){
            float y=Repeat(31*i*i+42.3f*i+t*(134+(i%11)*21),862)-161;
            float x=Repeat(77*i+19*Sin(t*3+i),562)-11;
            if(y>360&&y<640&&x>47&&x<485)continue;
            Bar(new Vector2(x,y),new Vector2(x+6*Sin(i+clock*5),y+9),3+i%3,
                i%3==1?Teal:i%3==2?Gold:Milk);
        }
    }
    string Crossers21(){
        string names="";
        for(int i=0;i<m.LastRuns;++i){
            int order=m.LastScorer(i);
            if(i>0)names+="  ·  ";
            names+=!pitchMode&&order==m.PlayerOrder?"#"+PlayerNumber:order+"번";
        }
        return names+"  홈인";
    }
    void HomeHeading21(){
        Mark(Head(Result.HomeRun),270,topPad+173,403);
        if(age>=FinalHome21){
            float f=EaseOut(FinalHome21,FinalHome21+.17f,age);
            float y=topPad+266+(1-f)*14;
            float w=252+m.LastRuns*50;
            int before=m.Away-m.LastRuns;
            string called=m.LastRuns==4?"만루":m.Away==m.Home?"동점":before<m.Home&&m.Away>m.Home?"역전":
                before==0&&m.Home==0?"선취":m.Away<m.Home?"추격":"득점";
            Fill(Face(270,y,w,46),A(Indigo,.96f*f),9);
            var chip=Face(270+w*.5f-60,y,120,46);
            Fill(chip,A(Gold,f),9);
            RWText(Crossers21(),210,y,19,A(Wh,f));
            RWText(pitchMode?m.LastRuns+"점 허용":called+"  +"+m.LastRuns,chip.center.x,y,21,A(Indigo,f));
        }
    }
}
}
