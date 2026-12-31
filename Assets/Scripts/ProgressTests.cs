#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // Accelerated state/score exercise, not a real-time playtest.
    // Use public game transitions and the actual controller. Skip animations.
    void StorageFaults(){
        if(!qa||!isolatedProfile||profileRoot!=qaDir){Check03(false,"test must use isolated storage");return;}
        Check03(VerificationRequest(new[]{"game","-sweep","yes"})&&VerificationRequest(new[]{"game","-KB03","io"})&&
            VerificationRequest(new[]{"-kbQA"})&&!VerificationRequest(new[]{"game","-screen-height","844"}),"incomplete QA request guard");
        // This profile has never opened game data. Prepare two generations.
        gameNo=2;points=103;book=RecordBook.Start(gameNo,points);
        book.badges=3;book.equipped=1;
        Check03(Save()&&Save(),"setup");
        var working=store;
        string baseline=ReviewProfile();
        string obstacle=Path.Combine(qaDir,"not-a-directory");
        File.WriteAllText(obstacle,"QA fixture");
        store=new BookStore(obstacle);
        Go(Phase.Clubhouse);
        // Drive the real confirmation controls, including both debounce periods.
        void HitControl(Rect hit){
            clock+=.68f;age+=.68f;
            Tap(hit.center.x,hit.center.y);
        }
        void Submit(bool power){
            HitControl(TrainingFace(power));
            Check03(rwTraining&&rwTechnical!=power,"record did not open expected drill");
            HitControl(TrainApply);
            HitControl(TrainBack);
            Check03(!rwTraining&&phase==Phase.Clubhouse,"training return");
        }
        var title=Face(365,ClubRow(2),100,48);
        Submit(true);Submit(false);HitControl(title);
        Check03(book.Bank==2&&book.touch==0&&book.force==0&&book.equipped==1&&ReviewProfile()==baseline,"failed upgrade/badge changed profile");
        store=working;
        muted=true;quick=true;feedback=false;SaveSwitches();
        muted=quick=false;feedback=true;
        ReadSwitches();
        Check03(muted&&quick&&!feedback&&ReviewProfile()==baseline,"settings rotated the score history");
        Submit(true);HitControl(title);
        Check03(book.force==1&&book.Bank==1&&book.equipped==2&&book.revision==4,"retry stored failed action");
        ReadBook();
        Check03(book.Bank==1&&book.force==1&&book.touch==0&&book.equipped==2&&book.revision==4&&muted&&quick&&!feedback,"restore option/record failure");
        // Also make the staging-file write fail *after* revision++.
        string broken=Path.Combine(qaDir,"blockedStage");
        var another=new BookStore(broken);
        var sample=RecordBook.Start(2,103);
        Check03(another.Write(sample)&&another.Write(sample),"prepare healthy copies");
        Directory.CreateDirectory(Path.Combine(broken,"wings0.json.tmp"));
        Check03(!another.Write(sample)&&sample.revision==2,"staging error did not roll back revision");
        var healthy=new BookStore(broken).Read();
        Check03(healthy!=null&&healthy.revision==2&&healthy.Bank==2,"staging error lost healthy copy");
        Debug.Log("KB03 STORAGE forced IO failure x3 retained 2 tickets and worn badge, 0 score-file changes on toggles, successful retry and restart, revision rolled back after additional staging failure");
    }
    void ControlsTest(){
        Check03(qa&&phase==Phase.Title&&gameNo==0,"isolated input test");
        Touch(new Vector2(280,Bottom-201),0);finger=13;
        Check03(Keys(false,true,true,false,false)&&phase==Phase.Auto&&finger==-1&&!pressed,"key action resets pointer");
        Touch(new Vector2(280,Bottom-201),2);
        Check03(phase==Phase.Auto&&m.PA==0&&m.Order==1,"stale touch skipped");
        while(!m.Mine)m.Auto();Ready();
        Keys(true,true,true,false,false);
        Check03(paused&&phase==Phase.Ready&&pitchNo==0,"back must win");
        Keys(true,true,true,false,false);
        Check03(!paused&&phase==Phase.Ready,"resume only");
        Keys(false,true,false,false,false);
        Touch(new Vector2(221,813),0);Touch(new Vector2(173,708),3);
        Check03(!aiming&&!pressed&&phase==Phase.Roll,"canceled swipe");
        Touch(new Vector2(221,813),0);finger=47;CheckPointer(true);
        Check03(pressed&&finger==47&&aiming,"tracked touch dropped");
        CheckPointer(false);
        Touch(new Vector2(221,566),2);
        Check03(!aiming&&!pressed&&finger==-1&&phase==Phase.Roll,"stale finger after dropped contact");
        Touch(new Vector2(221,813),0);finger=52;OnApplicationFocus(false);
        Check03(finger==-1&&!aiming&&!pressed&&paused,"lost window focus");
        OnApplicationFocus(true);
        Check03(paused&&Keys(true,false,false,false,false)&&!paused,"manual return after focus change");
        age=wind+rollTime*.434f;
        float liveLane=lane;lane=1.34f;
        Touch(new Vector2(250,815),0);Touch(new Vector2(258,648),1);
        Check03(readBall&&!readDrive&&aiming,"outside pitch hinted drive");
        Touch(new Vector2(250,815),2);
        Check03(phase==Phase.Roll&&!aiming&&!pressed,"unwanted kick during pullback");
        lane=liveLane;
        kick=Kick.Strike(9);FinishPitch();
        Check03(!Keys(false,true,false,false,false)&&phase==Phase.Recap,"early continue");
        age=.42f;
        Keys(false,true,false,false,false);
        Check03(phase==Phase.Roll&&pitchNo==2,"next pitch");
        BackToTitle();Begin(false,3);Pitch();
        Commit(new Vector2(12,-240),.2f,0);
        Check03(IsHomer,"expected HR");
        Keys(false,true,false,false,false);
        Check03(IsHomer&&m.PA==0,"keyboard skipped comic");
        OnApplicationPause(true);Keys(true,true,false,false,false);
        Check03(!paused&&IsHomer,"resume in cut");
        FinishPitch();age=.45f;
        Keys(false,true,false,false,false);
        Check03(phase==Phase.RallyResult&&m.PA==1&&book.Bank==1,"rally recap");
        Keys(true,true,false,false,false);
        Check03(phase==Phase.RallyResult,"early exit");
        age=.32f;Keys(true,true,false,false,false);
        Check03(phase==Phase.Rallies&&book.revision==1,"double award");
        BackToTitle();Begin(false);
        while(!m.Mine)m.Auto();
        m.Play(Result.Single);
        while(!m.Mine)m.Auto();
        Ready();age=.4f;spirit=3;
        Keys(false,true,true,false,false);
        Check03(offerCall&&pitchNo==0,"bypassed coach");
        Keys(false,true,true,false,true);
        Check03(playCall==Call.Drive&&phase==Phase.Ready&&pitchNo==0,"one selection only");
        Tap(525,readyY+50);Tap(270,500);Tap(260,readyY+93);
        Check03(phase==Phase.Ready&&Charged&&!focused&&pitchNo==0,"off-button taps spent focus");
        int tested=0,baseCount=0,boostCount=0;bool overlap=false,spilled=false;
        for(int dy=-54;dy<=54;dy++)for(int x=0;x<=540;x++){
            var p=new Vector2(x,readyY+93+dy);
            bool hit=LaunchAt(p,out bool boost);
            overlap|=baseKickPad.Contains(p,readyY+93)&&focusKickPad.Contains(p,readyY+93);
            if(hit){
                if(boost)boostCount++;else baseCount++;
                spilled|=Abs(dy)>41||(boost?(x<267||x>513):(x<24||x>250));
            }else spilled|=boost;
            tested++;
        }
        Check03(!overlap&&!spilled&&baseCount>17200&&boostCount>19000,"buttons overlap or dead area");
        foreach(var xy in new[]{new Vector2(16,0),new Vector2(522,0),new Vector2(510,-39),
            new Vector2(270,-39),new Vector2(269,38),new Vector2(390,43),new Vector2(250,39),
            new Vector2(255,0),new Vector2(266,0),new Vector2(251,0)})Tap(xy.x,readyY+93+xy.y);
        Check03(phase==Phase.Ready&&Charged&&!focused&&pitchNo==0,"rounded border or gap started a kick");
        Debug.Log($"KB09 PAD area={tested} basic={baseCount} charged={boostCount} overlap={overlap} spill={spilled}");
        Keys(false,true,true,false,false);
        Check03(focused&&phase==Phase.Roll&&pitchNo==1,"charged and normal pitch overlap");
        Debug.Log("KB03 INPUT back + space, stale finger, lost focus, cancel, pullback, pitch, HR + suspend, result guard, coach + focus verified");
    }
    void ProgressTest(){
        int firstPower=0,firstClutch=0,firstMax=0;
        Check03(qa&&gameNo==0&&book.revision==0,"needs fresh sandbox");
        muted=true;
        string dir=Path.Combine(qaDir,"Player02");
        for(int g=0;g<15;g++){
            Begin(false);
            bool basic=(g%2)==0;
            bool fail=g==1;
            int oldPoints=points,issued=0,wins=0,op=0,maxPA=0;
            while(!m.Done&&op++<280){
                switch(phase){
                    case Phase.Auto:
                        AutoStep();break;
                    case Phase.Ready:
                        if(offerCall){
                            age=.48f;
                            int n=pitchNo;var current=m.PA;
                            Tap(266,callY+(basic?0:157));
                            Check03(m.PA==current&&pitchNo==n&&phase==Phase.Ready&&planOn,"coach moved inning");
                            Check03(playCall==(basic?Call.Place:Call.Drive),"wrong request");
                            issued++;
                        }
                        Tap(167,readyY+94);break;
                    case Phase.Roll:
                        if(outside){
                            kick=Kick.Strike(9);kick.result=Result.Ball;
                            FinishPitch();
                        }else{
                            int pa=m.PA;
                            bool low=(basic&&pa==1)||pa%4==3;
                            float angle=low?-shift*34:lane*30;
                            float[] samples={.107f,.019f,.046f,-.054f,.073f,.084f};
                            float err=fail?.301f:samples[pa%samples.Length];
                            var v=Kick.Ray(angle)*(low?106:228);
                            Commit(v,.206f,err);
                            FinishPitch();
                        }
                        Check03(m.PA>=maxPA&&m.PA<=maxPA+1,"multiple appearances");
                        maxPA=m.PA;
                        if(justMet)wins++;
                        break;
                    case Phase.Recap:
                        Next();break;
                    default:Check03(false,"invalid simulation phase "+phase);return;
                }
            }
            if(!m.Done){Check03(false,"nonterminating game");return;}
            if(phase==Phase.Recap)Next();else Finish();
            int bonus=wins==1?(basic?20:30):0;
            int expected=45+m.Hits*13+m.HR*17+m.RBI*5+(m.Away>m.Home?20:0)+bonus;
            Check03(issued==1&&wins<=1&&points==oldPoints+expected&&phase==Phase.Final&&gameNo==g+1,"event paid wrong");
            if(g==0)Check03(wins==1&&bonus==20,"placement goal");
            if(g==1)Check03(m.AB>=3&&m.Hits==0&&bonus==0&&m.Inning==9,"fail path");
            if(g==3)Check03(wins==1&&bonus==30,"power goal");
            int revision=book.revision;
            Settle(false);Finish();
            Check03(book.revision==revision&&points==oldPoints+expected,"duplicate award");
            if(book.Bank>0){
                bool ok=book.Train((g%2)==0);
                Check03(ok,"weekly training");
            }
            if(book.Owns(4)){book.SetBadge(4);if(firstPower==0)firstPower=g+1;}
            if(book.Owns(3)&&firstClutch==0)firstClutch=g+1;
            if(level==10&&firstMax==0)firstMax=g+1;
            Save();
            RecordBook recovered=new BookStore(dir).Read();
            Check03(recovered!=null&&recovered.revision==book.revision&&recovered.xp==points&&recovered.Bank==0&&recovered.equipped==book.equipped,"lost progress on load");
            Debug.Log($"KB03 SEASON n={g+1} score={m.Away}-{m.Home} ab={m.AB} hits={m.Hits} hr={m.HR} runs={m.RBI} plan={playCall} reward={planReward} gain={gain} lv={level} xp={points} bank={book.Bank} titles={book.badges}");
        }
        Check03(book.games==15&&book.badges==15&&book.Bank==0&&book.force==6&&book.touch==6&&level==10,"season cap");
        int rev=book.revision,cap=points;
        Begin(true);
        Check03(playCall==Call.None&&!offerCall&&extraPower==book.AddedMetres(false)&&timingHelp(false)==book.AddedTime(false)&&Level==level,"actual player missing from practice");
        Tap(121,topPad+54);
        Check03(extraPower==0&&timingHelp(false)==0&&timingHelp(true)==0&&Level==1,"bonuses in neutral practice");
        BackToTitle();
        Begin(false,1);Check03(!planOn&&!offerCall,"challenge commission");
        Check03(rev==book.revision&&cap==points,"free XP");
        Debug.Log($"KB03 PROGRESSION games={gameNo} rbiAwardGame={firstClutch} homerAwardGame={firstPower} lv10Game={firstMax} bank={book.Bank} training={book.force}+{book.touch}");
    }
}
}
#endif
