#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // Reproduce leaving in the fraction of a second between the official call
    // and the end of the camera hold. All state goes to a dedicated QA ticket.
    void ResumeCallQA21(){
        if(!isolatedProfile||finishFrames!=0||clock<.4f)return;
        bool early=scenario=="skipKick21"||scenario=="skipArm21";
        bool parade=scenario=="crossKick21"||scenario=="crossArm21";
        bool arm=scenario.Contains("Arm");
        bool pauseHome=scenario=="pauseKick21"||scenario=="pauseArm21";
        bool before=scenario=="beforeKick21"||scenario=="beforeArm21";
        bool hr=scenario=="callHomer21"||scenario=="callArmHR21"||early||parade||pauseHome;
        bool ground=scenario=="callOut21"||scenario=="callArmOut21";
        bool fly=scenario=="callFly21"||scenario=="callArmFly21";
        bool outed=ground||fly;
        bool through=scenario=="callThrough21";
        selectedSlot=4;
        if(arm){
            selectedDuty=Match.Role.Starter;
            Arm(false,false);
            delivery=Delivery.Roll(-1,.4f,.77f);
            for(int i=0;i<3;++i){
                history.Add(delivery);++pitchNo;
                m.Play(outed&&i>0?Result.GroundOut:Result.Single);
            }
            Bookmark();
            OnMound();history.Add(delivery);++pitchNo;
        }else{
            Begin(false);
            seed=runnerSeeds21[outed?1:7];m=new Match(seed,4);
            StartJournal();
            while(!m.Mine)m.Auto();
            Bookmark();Ready();Pitch();
        }
        Check03(m.Mine&&m.Bases==(outed?1:7)&&!awarded,"KB21 initial call fixture");
        Result what=ground?Result.GroundOut:fly?Result.FlyOut:hr?Result.HomeRun:through?Result.Single:Result.Double;
        int awardedRuns=hr?4:outed?0:through?1:2;
        int bagsAfter=hr||outed?0:through?7:6;
        kick=new Kick{result=what,duration=1.36f,distance=hr?96:ground?20:63,
            landing=Kick.Home+new Vector2(90,-600),who=5,pickup=1.72f,power=.8f};
        read=new PlateRead{swing=true,contact=true,flight=kick};
        Go(Phase.Field);
        string original=m.Tape;
        int gen=serialPage;
        Check03(ThroughFirst==through,"KB21 first touch route");
        float instant=kick.duration+FieldDecision21(what,through);
        age=instant-.008f;FieldStep21();
        Check03(!Ruled21&&m.Tape==original&&serialPage==gen&&phase==Phase.Field,"KB21 early decision");
        Check03(!LastOut21&&(!arm||ShownPitches21==4),"KB21 speculative HUD");
        if(before){
            TogglePause();BackToTitle();
            Check03(HasResume&&pausedMatch.Tape==original,"KB21 before call");
            if(HasResume){
                OpenContinuation();
                Check03(m.Mine&&m.Tape==original&&m.Away==0&&m.Order==4&&m.Bases==7&&
                    phase==Phase.Ready&&(!arm||ShownPitches21==3&&m.Pitches==3),"KB21 speculative score");
                Debug.Log($"KB21 BEFORE arm={arm} tape={m.Tape.Length} outs={m.Outs} bases={m.Bases} phase={phase}");
            }
            Finish03();return;
        }
        age=instant+.008f;FieldStep21();
        Check03(Ruled21&&m.Tape.Length==original.Length+1&&serialPage==gen+1,"KB21 missing commit");
        string finalTape=m.Tape;
        for(int j=0;j<7;j++){age+=.014f;FieldStep21();}
        var line=LiveNumbers21();
        Check03(m.Tape==finalTape&&serialPage==gen+1&&phase==Phase.Field&&Occupied==(outed?1:7),"KB21 duplicate or changed IDs");
        Check03(outed?line.outs==3&&line.bags==0:hr?m.LastRuns==4&&line.ours==0&&line.theirs==0:
            (arm?line.theirs:line.ours)==awardedRuns&&line.bags==bagsAfter,"KB21 before pause");
        Check03(LastOut21==outed&&(!arm||ShownPitches21==4),"KB21 confirmed HUD");
        if(pauseHome||arm&&outed){
            age=kick.duration+FieldTail+.003f;FieldStep21();
            Check03(phase==Phase.Recap&&m.Tape==finalTape&&serialPage==gen+1&&(!arm||ShownPitches21==4),
                "KB21 camera hold did not end");
            if(pauseHome){
                age=HomeTime21(0)+.04f;var inPlay=LiveNumbers21();
                Check03((arm?inPlay.theirs:inPlay.ours)==1&&m.Away==4,"KB21 first crossing");
            }else Check03(LastOut21&&m.LastTop&&!m.Top&&LiveNumbers21().outs==3,"KB21 side switch");
        }
        if(early||parade){
            // The award is real even when the camera is still catching up.
            age=kick.duration+FieldTail+.004f;FieldStep21();
            Check03(phase==Phase.Recap&&HomeScene21&&m.AwayRuns[0]==4&&
                (arm?m.Conceded==4&&m.Pitches==4:m.RBI==4&&m.Runs==1&&m.PA==1),
                "KB21 score on entry");
            int steps=early?1:5;
            for(int n=0;n<steps;n++){
                age=n==0?.304f:HomeTime21(n-1)+.016f;
                var frame=LiveNumbers21();
                Check03((arm?frame.theirs:frame.ours)==n&&(arm?frame.ours:frame.theirs)==0&&
                    frame.bags==0&&m.Away==4&&m.Tape==finalTape&&serialPage==gen+1&&
                    (n==0||m.LastScorer(n-1)==n),"KB21 crossed "+n);
            }
            bool accepted=Keys(false,true,false,false,false);
            var displayed=LiveNumbers21();
            Check03(accepted&&phase==(arm?Phase.Ready:Phase.Auto)&&!HomeScene21&&
                (arm?displayed.theirs:displayed.ours)==4&&m.Tape==finalTape&&
                m.AwayRuns[0]==4&&serialPage==gen+1&&(!arm||m.Conceded==4),"KB21 after skip");
            Debug.Log($"KB21 CROSS arm={arm} early={early} steps={steps} next={phase} score={displayed.ours}-{displayed.theirs} tape={m.Tape.Length} saves={serialPage-gen}");
            Finish03();return;
        }
        TogglePause();
        Check03(paused&&serialPage==gen+1,"KB21 pause");
        BackToTitle();
        Check03(HasResume&&pausedMatch.Tape==finalTape,"KB21 checkpoint at call");
        if(HasResume){
            OpenContinuation();
            Check03(m.Tape==finalTape&&m.Bases==bagsAfter&&m.LastOrder==4&&
                m.LastRuns==awardedRuns&&m.Away==awardedRuns&&
                m.Top==!outed&&(!arm||m.MyPitch==!outed&&m.Pitches==4)&&
                (arm||m.PA==1)&&book.games==0&&book.pitchGames==0,"KB21 resumed scoreboard");
            if(through)Check03(m.RunnerAt(1)==4&&m.LastScorer(0)==1,"KB21 through first");
            if(!outed&&!hr&&!through)Check03(m.RunnerAt(3)==3&&m.RunnerAt(2)==4&&m.LastScorer(0)==1&&m.LastScorer(1)==2,"KB21 resumed IDs");
            Debug.Log($"KB21 RESUME {what} arm={arm} tape={m.Tape.Length} top={m.Top} runs={m.LastRuns} score={m.Away}-{m.Home} bags={m.Bases} phase={phase}");
        }
        Finish03();
    }
}
}
#endif
