#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    void Batch(params FingerSample[] rows){
        try{qaPointerBatch=rows;PointerFrame(rows.Length);}
        finally{qaPointerBatch=null;}
    }
    bool FingersAndFocus(){
        if(scenario=="energy"||scenario=="resumeenergy")return FocusCheckpoint();
        if(scenario!="handoff")return false;
        if(clock<.37f)return true;
        int cases=0;
        foreach(bool arm in new[]{false,true}){
            if(arm)Arm(true,false);else Begin(true);
            Vector2 grip=new Vector2(154,readyY+93);
            Vector2 next=grip+new Vector2(132,0);
            var press=new FingerSample(6,0,grip);
            var ignored=new FingerSample(8,1,next);
            var enter=new FingerSample(11,0,next);
            foreach(int op in new[]{2,3})foreach(bool reverse in new[]{false,true}){
                Batch(press,ignored);
                Check03(finger==6&&aiming&&pressed,"first pointer lost");
                var exit=new FingerSample(6,op,grip);
                if(reverse)Batch(enter,exit,ignored);else Batch(ignored,exit,enter);
                Check03(finger==11&&aiming&&pressed&&start==next,"fresh pointer did not take control");
                Batch(new FingerSample(11,3,next),ignored);
                Check03(finger==-1&&!aiming&&!pressed,"second finger leaked");
                cases++;
            }
            Batch(press);Batch(ignored);Check03(finger==-1&&!aiming,"missing press held");
            Batch(press);Batch(ignored,enter);Check03(finger==11&&aiming,"new pointer lost on missing old");
            Batch(new FingerSample(11,3,next));
            if(!arm)age=point;
            Batch(press);
            Batch(new FingerSample(6,1,grip+new Vector2(25,-106)));
            Batch(new FingerSample(6,2,grip+new Vector2(33,-214)),enter);
            Check03(finger==-1&&!aiming&&!pressed&&phase==(arm?Phase.Roll:Phase.Impact),"completed gesture leaked");
            Check03(pitchNo==1,"pitch paid twice");
            BackToTitle();
        }
        var old=new Vector2(399,Bottom-106);
        Batch(new FingerSample(22,0,old));Batch(new FingerSample(22,2,old),new FingerSample(23,0,new Vector2(140,readyY+93)));
        Check03(phase==Phase.Ready&&!aiming&&!pressed&&pitchNo==0,"duplicate launch through menu");
        Debug.Log($"KB08 POINTER {cases} orders, two missing, two complete and menu isolation, no passive transfer");
        Finish03();return true;
    }
    bool FocusCheckpoint(){
        if(clock<.53f)return true;
        if(clock>23){Check03(false,"focus timeout "+phase+" "+stage);Finish03();return true;}
        bool restart=scenario=="resumeenergy";
        if(stage==0){
            if(restart){
                Check03(HasResume,"checkpoint not found");
                Tap(270,Bottom-206);stage=3;
            }else{
                selectedSlot=4;StartMatch();
                for(int i=0;i<220&&phase==Phase.Auto;i++)AutoStep();
                Check03(m.MyBat&&phase==Phase.Ready&&m.PA==0,"initial at-bat");
                Pitch();kick=new Kick{result=Result.GroundOut,distance=26};FinishPitch();Next();
                for(int i=0;i<220&&phase==Phase.Auto;i++)AutoStep();
                Check03(offerCall&&spirit==2,"meter expected 2");
                Choose(Call.Place);Pitch();stage=1;
            }
        }else if(stage==1&&phase==Phase.Recap&&age>.40f){
            Check03(result==Result.Strike&&m.Strikes==1,"waiting not a strike");
            Next();stage++;
        }else if(stage==2&&phase==Phase.Recap&&age>.45f){
            Check03(result==Result.Ball&&Charged,"ball did not charge meter");
            Next();stage++;
        }else if(stage==3&&age>.64f){
            Check03(m.MyBat&&Charged&&!usedFocus&&m.Balls==1&&m.Strikes==1&&m.PA==1&&pitchNo==3&&
                phase==Phase.Ready&&playCall==Call.Place&&m.Inning>1,"charging and counting must agree");
            Check03(AimLow&&TargetLow,"coach placement missing");
            Snap(restart?"restart":"continuous");
            Debug.Log($"KB08 RECHARGE reload={restart} score={m.Away}-{m.Home} inn={m.Inning} tape={m.Tape.Length} count={m.Balls}/{m.Strikes} focus={spirit} shift={shift} seq={pitchNo}");
            stage++;
        }else if(stage==4&&age>.97f){
            Tap(391,readyY+93);
            Check03(phase==Phase.Roll&&focused&&usedFocus&&spirit==0&&pitchNo==4,"could not activate");
            Check03(!AimLow&&!TargetLow,"power hint obscured by low play");
            Debug.Log($"KB08 POWER reload={restart} lane={lane:F4} point={point:F3} shift={shift} score={m.Away}-{m.Home}");
            Snap(restart?"boostAfter":"boost");stage++;
        }else if(stage==5&&readDrive&&dropTime>.61f){
            Check03(Abs(SampleAngle-lane*30)<.001f&&!TargetLow,"wrong line while boosted");
            Snap(restart?"guideAfter":"guide");Finish03();
        }
        return true;
    }
}
}
#endif
