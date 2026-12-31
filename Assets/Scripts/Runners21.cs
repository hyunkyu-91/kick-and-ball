using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
public sealed partial class Game {
    // IDs are batting positions, never bases. The active player's art is
    // slot zero. In a pitcher's match a different player bats in that slot.
    static int LineupSlot21(int order,bool ours,int myOrder){
        int first=ours&&myOrder>0?myOrder:1;
        return (Clamp(order,1,9)-first+9)%9;
    }
    int ActingOrder21(int from){
        if(m==null)return 0;
        if(from==0)return AfterDecision21?m.LastOrder:m.Order;
        return AfterDecision21?m.LastRunnerAt(from):m.RunnerAt(from);
    }
    int ActiveSlot21(int from){
        if(from==0&&!pitchMode)return 0;
        return LineupSlot21(ActingOrder21(from),!pitchMode,m?.PlayerOrder??0);
    }
    string OffensiveKit21(int slot,bool ours){
        if(!ours)return RedMale(slot)?"RedBoy":"Red";
        return (slot==0&&!pitchMode?player.style==1:slot%2==1)?"MintGirl":"Mint";
    }
    void OffenseFigure21(int order,bool ours,Vector2 foot,float height,bool faceRight,bool moving,float seconds){
        if(order<1||order>9)return;
        int slot=LineupSlot21(order,ours,m?.PlayerOrder??0);
        Center("Shadow",foot.x,foot.y,.80f*height,.154f*height,A(Color.white,.91f));
        if(!moving){
            Neutral19(slot,foot,height,!faceRight,1,seconds,0,ours);
            return;
        }
        PaintPose(FieldStrip(OffensiveKit21(slot,ours),true),RunBeat(slot,seconds),foot,height,faceRight,identity:200+slot);
    }
    // Grass, runner and shoe marks are behind the entire pitching animation.
    // First is on camera right. Put the second-base lead on the free-arm
    // side, clear of both the wind-up and the released ball at (172, 476).
    void PreKickRunners21(){
        if(m==null||practice||derby||pitchMode)return;
        // Only the foul-line officials sit inside this first-person lens.
        // Delay their observation stance until contact. No fielder or
        // anticipation gesture competes with the ball during the roll.
        bool contact=phase==Phase.Impact&&kick.distance>0&&ImpactAge>=Contact;
        for(int side=-1;side<=1;side+=2){
            var p=new Vector2(270+side*242,450+side*2-edge*.0625f);
            Official21(p,59,side<0,contact?Signal21.Watch:Signal21.Idle,contact?ImpactAge-Contact:0,.97f);
        }
        bool dead=phase==Phase.Recap;
        if(dead&&(gotOut&&m.LastOuts==2))return;
        bool moving=phase==Phase.Impact&&kick.distance>0&&ImpactAge>Contact;
        float step=moving?S(Contact+.015f,Contact+.27f,ImpactAge):0;
        for(int bag=1;bag<=3;bag++){
            int id=m.RunnerAt(bag);
            bool far=bag==2;
            if(id==0&&far)continue;
            float h=far?56:80;
            float x=far?391:bag==3?74:466;
            float y0=far?369:427;
            float y=y0+edge*(y0/480-1);
            float toward=bag==3?1:-1;
            // A runner takes a short lead on contact. No simulated steal.
            var sole=new Vector2(x+toward*(h*.12f+step*h*.23f),y+(bag==1?-1:1)*step*5);
            Center("Spot",x,y+h*.025f,h*.97f,h*.243f,new Color(.62f,.33f,.12f,.74f));
            Center("Spot",x,y,h*.92f,h*.216f,new Color(.99f,.70f,.38f,.77f));
            Center("Shadow",x,y+.5f,h*.77f,h*.18f,A(Deep,.50f));
            Center("Base",x,y,h*.51f,h*.244f,new Color(.69f,.60f,.42f));
            Center("Base",x,y-2,h*.50f,h*.208f,Milk);
            if(id==0)continue;
            if(step>.01f)OffenseFigure21(id,true,sole,h,bag==3,true,ImpactAge-Contact+.18f);
            else{
                // Stay planted while the pitcher delivers. A different lead
                // stance at each bag separates the runner from a waiting guard.
                int slot=LineupSlot21(id,true,m.PlayerOrder);
                Center("Shadow",sole.x,sole.y,h*.79f,h*.163f,A(Color.white,.91f));
                bool set=phase==Phase.Roll&&age>(.16f+bag*.074f)*wind||phase==Phase.Impact;
                int stance=bag==3||bag==1&&set?1:0;
                float breathe=phase==Phase.Ready?Sin(clock*3.8f+id*2.4f)*.79f:0;
                Neutral19(slot,sole,h+breathe,bag!=3,1,clock,stance,true);
            }
            if(phase==Phase.Ready||phase==Phase.Roll&&age<wind*.45f){
                // Short tag on the grass instead of a caption over a player's face.
                float label=y+14;
                Fill(Face(x,label,43,21),A(Indigo,.93f),8);
                RWText(id+"번",x,label,15,Milk);
            }
        }
    }
    void LastTurns21(){
        if(practice||derby||clutch||m==null||m.Personal21(0).Order==0)return;
        int count=0;
        for(;count<4&&m.Personal21(count).Order!=0;count++){ }
        // A fixed footprint keeps four long results clear of the charge bar.
        float xx=492;
        for(int i=0;i<count;i++){
            var mark=m.Personal21(i);
            var r=mark.Result;
            bool on=r>=Result.Single&&r<=Result.Walk;
            string s=r==Result.FlyOut?"뜬공":r==Result.GroundOut?"땅볼":Name(r);
            Color c=r==Result.HomeRun?Gold:on?Teal:Ice;
            RWText(s,xx,Bottom-28,16,c);
            if(i+1<count)Box(xx-24,Bottom-33,1,12,Line);
            xx-=48;
        }
    }
}
}
