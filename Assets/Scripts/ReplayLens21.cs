#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // A short camera reel using isolated game state, not a scored human game.
    // All rule changes and contact frames go through the normal scorekeeper.
    int shot21=-1;
    void LensQA21(){
        if(!qa||!isolatedProfile||finishFrames!=0)return;
        if(clock>42||cutErrors>0){Check03(false,"KB21 camera timeout or error");Finish03();return;}
        void Set(int id,int mask=7,bool arm=false){
            shot21=id;
            selectedSlot=4;phase=Phase.Title;
            player=new Athlete{name="지우",number=27,style=0,hair=1,eyes=2};
            page18=Page18.Off;
            data18=new Debut18{look=player,page=Page18.Career,club=5,seed=18031};
            gallery18=drawer18=practice=derby=protect=bullpen=aiming=pressed=paused=rwTraining=false;
            pitchMode=arm;history=default;playCall=Call.None;result=default;last="";
            fieldRecorded21=justMet=planComplete=catchFx=false;
            seed=runnerSeeds21[mask];gameTag="";result=default;shift=0;lane=0;curve=0;hook=0;wind=.78f;rollTime=1.21f;
            pitchTurn=1;pitchName="직구";summary=recent="";pitchNo=1;readyStart();
            void readyStart(){
                if(!arm)m=LoadedForTest21(mask);
                else{
                    m=Match.Pitching(41,Match.Role.Starter);m.StartJournal();selectedDuty=Match.Role.Starter;
                    delivery=Delivery.Roll(-2,.4f,800);
                    for(int i=0;i<3;i++){m.Play(Result.Single);history.Add(delivery);}
                    trial=pitchNo=3;
                }
                Go(Phase.Ready);
            }
            Debug.Log($"KB21 SHOT {id} at {clock:F2} bases={m.Bases} arm={arm}");
        }
        void Complete(Result verdict){
            kick=new Kick{result=verdict,error=verdict==Result.Foul?.16f:9f};result=verdict;
            if(pitchMode){
                read=new PlateRead{flight=kick};
                history.Add(delivery);++pitchNo;
                phase=Phase.Roll;ClosePitch();
            }else FinishPitch();
        }
        void FieldShot(Result verdict){
            float bestAngle=float.PositiveInfinity;
            Kick choice=default;
            for(int a=-39;a<=42;a+=3)for(int d=58;d<=247;d+=14)for(int j=0;j<4;j++){
                var s=Kick.Solve(j*.035f,Kick.Ray(a)*d,.194f,0,2);
                if(s.result!=verdict)continue;
                float angle=Abs(s.angle-(verdict==Result.GroundOut?37:verdict==Result.Triple?-30:11));
                if(angle>=bestAngle)continue;
                bestAngle=angle;choice=s;
            }
            Check03(choice.result==verdict,"KB21 could not find "+verdict);
            result=verdict;kick=choice;
            if(pitchMode){
                read=new PlateRead{swing=true,contact=true,flight=kick};
                history.Add(delivery);++pitchNo;
            }
            Debug.Log($"KB21 TRACK {verdict} duration={kick.duration:F3} who={kick.who} through={ThroughFirst}");
            Go(Phase.Field);
        }
        if(shot21<0){Set(0,0);BroadcastQA21();return;}
        if(shot21<7){if(age>.48f)Set(shot21+1,shot21+1);return;}
        if(shot21==7){
            if(age>.74f){Go(Phase.Roll);shot21=8;}
            return;
        }
        if(shot21==8){
            if(age>point+.23f){m.Play(Result.Strike);m.Play(Result.Strike);Complete(Result.Foul);shot21=9;}
            return;
        }
        if(shot21==9){
            if(age>.91f){
                Set(10);m.Play(Result.Ball);m.Play(Result.Ball);m.Play(Result.Ball);
                lane=1.32f;Complete(Result.Ball);
                Check03(result==Result.Walk&&m.LastRuns==1&&m.LastScorer(0)==1,"KB21 walk forced");
            }
            return;
        }
        if(shot21==10){if(age>1.16f)Set(11,7,true);return;}
        if(shot21==11){
            if(age>.95f){Go(Phase.Roll);shot21=12;}
            return;
        }
        if(shot21==12){
            if(age>delivery.Travel+.21f){Complete(Result.Strike);shot21=13;}
            return;
        }
        if(shot21==13){
            if(age>.75f){
                Set(14,7,true);
                m.Play(Result.Ball);m.Play(Result.Ball);m.Play(Result.Ball);
                delivery=Delivery.Roll(37,0,700);
                Complete(Result.Ball);
            }
            return;
        }
        if(shot21==14){
            if(age>1.16f){Set(15,1);FieldShot(Result.GroundOut);}
            return;
        }
        if(phase==Phase.Field){FieldStep21();return;}
        if(phase!=Phase.Recap||age<(result==Result.HomeRun?2.17f:.87f))return;
        Check03(Ruled21==false&&m.LastOrder>0,"KB21 no result");
        switch(shot21){
            case 15:
                Check03(!m.Top&&m.Outs==0&&m.Bases==0&&changeSides,"KB21 third out");
                Set(16,7,true);FieldShot(Result.Double);break;
            case 16:Set(17);FieldShot(Result.HomeRun);break;
            case 17:Set(18,7,true);FieldShot(Result.HomeRun);break;
            case 18:Set(19,7,false);FieldShot(Result.Triple);break;
            case 19:Finish03();break;
        }
    }
}
}
#endif
