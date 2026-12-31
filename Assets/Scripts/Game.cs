using UnityEngine;
using System;
using System.IO;
using static UnityEngine.Mathf;

namespace KickAndBall {
public sealed partial class Game:MonoBehaviour {
    enum Phase { Title, Auto, Ready, Roll, Impact, Field, Recap, Final, Rallies, RallyResult, Clubhouse, DriveHub, Staff, Series, Signing }
    Phase phase;
    Match m;
    float age,clock,autoTimer,rollTime,curve,lane,wind;
    float point => wind+rollTime;
    bool outside => Abs(lane)>1f;
    bool practice,paused,muted,feedback=true,quick,pressed,aiming;
    int level=1,points,oldLevel,gain,gameNo,pitchNo,seed,practiceLevel=1,trial,trialHR;
    int Level=>practice?practiceLevel:level;
    int matchSeed => gameNo==0?9:unchecked(987331+7919*gameNo);
    Vector2 start,at,atKick;
    float menuExcursion;
    float swipeLength;int kickedAt;
    readonly Flick flick=new Flick();
    float hook;
    double strokeEpoch;
    float GestureNow=>qa?clock:(float)(Time.unscaledTimeAsDouble-strokeEpoch);
    Kick kick;
    Result result,autoResult;
    float best;int topSpeed;
    string last="",recent="",summary="";
    const float W=540,H=960;
    float scale=1,dx,dy,topPad,bottomPad;
    float edge=>Max(0,Max(dy,Screen.height-H*scale-dy)/scale);
    float Bottom=>H-bottomPad;
    int finger=-1;
    bool MouseHints=>(Application.isEditor||Application.platform==RuntimePlatform.WindowsPlayer)&&Input.touchCount==0;
    bool qa;
    string qaDir;
    string Key(string s)=>"kb1."+s;
    int Pref(string s,int d=0)=>isolatedProfile||RookieLook?d:PlayerPrefs.GetInt(Key(s),d);
    string Arg(string key){
        string[] a=Environment.GetCommandLineArgs();int n=Array.FindIndex(a,item=>string.Equals(item,key,StringComparison.OrdinalIgnoreCase));
        return n>=0&&n+1<a.Length?a[n+1]:null;
    }
    void Awake(){
        Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
        Input.simulateMouseWithTouches=false;
        Screen.sleepTimeout=SleepTimeout.NeverSleep;
        bool ready;
        try{ready=OpenProfile();}
        catch(Exception ex) when(ex is IOException||ex is UnauthorizedAccessException||ex is ArgumentException||ex is NotSupportedException){
            ready=false;
        }
        if(!ready){
            enabled=false;Debug.LogError("Unable to open the isolated profile. Check the -kbQA directory.");
            Application.Quit(7);return;
        }
        SelectSlot18();
        ReadBook();FindRound();
        bool first=ReadAthlete();
        InitView();InitSound();Measure();InitReaction();
        bool editorShortcut=false;
#if UNITY_EDITOR
        editorShortcut=UnityEditor.SessionState.GetBool(OpenLockerOnce,false);
        UnityEditor.SessionState.EraseBool(OpenLockerOnce);
#endif
        if(RookieLook){Boot18();return;}
        if(first)EnterSigning(true);
        else {
            Go(Phase.Title);
            if(editorShortcut)EnterSigning(false,true);
        }
    }
    void Measure(){
        // Portrait frame is preserved, including on taller phones. Bleed art above and below.
        var a=Screen.safeArea;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        if(qa&&testTop+testBottom>0)
            a=new Rect(0,testBottom,Screen.width,Screen.height-testTop-testBottom);
#endif
        if(a.width<=0||a.height<=0)a=new Rect(0,0,Screen.width,Screen.height);
        // Protect 920 units even on short phones. Keep the plate in the safe
        // centre instead of independently pushing both sets of controls inward.
        scale=Min(a.width/W,Min(Screen.height/H,a.height/920));
        dx=a.xMin+(a.width-W*scale)*.5f;
        dy=Screen.height-a.yMax+(a.height-H*scale)*.5f;
        // dy is measured from the top of the display. Screen.safeArea.yMin
        // is measured from the bottom. Centre both rails in the same rect.
        float safeMargin=(H-a.height/scale)*.5f;
        topPad=bottomPad=Clamp(safeMargin,-124,20);
    }
    void Go(Phase target){
        if(target!=phase&&pageNotice){pageNotice=false;message="";noticeUntil=0;}
        if((target==Phase.Title||target==Phase.Auto||target==Phase.Final||target==Phase.Ready)&&stands!=null)
            stands.Stop();
        if(phase!=target)breakdown=false;
        if(target==Phase.Final&&lastResultId!=gameTag){
            scoreOpened=clock;lastResultId=gameTag;
        }
        phase=target;age=0;aiming=pressed=false;finger=-1;
        if(target==Phase.Field)fieldRecorded21=slideSound=returnSound=false;
        if(qa)Debug.Log($"KB {clock:F2} {phase} {m?.Inning} {m?.Away}-{m?.Home} {m?.PA}PA {result}");
    }
    void Begin(bool warm,int scenario=0){
        if(!MayBegin(warm))return;
        pitchMode=protect=bullpen=false;
        gameTag=warm||scenario>0?"":Guid.NewGuid().ToString("N");
        derby=drivePlayed=driveUnlock=driveWon=false;
        revisiting=false;chance=default;example=candidate=default;receipt="";clearedBy="";practicePreset=0;
        practice=warm;ResetCourse();paused=false;challenge=scenario;seed=clutch?413+scenario:Draw18(matchSeed,warm);
        trial=trialHR=pitchNo=0;best=0;topSpeed=0;recent=last=summary="";
        m=clutch?Match.Rally(scenario):new Match(seed,selectedSlot);gain=0;oldLevel=level;
        shift=lastDirection=earned=newTitles=seasonBits=0;
        clutchPass=firstClear=awarded=recordBest=false;
        spirit=!warm&&!clutch&&book.Opener?3:1;focused=usedFocus=assistSpent=false;drill=0;
        playCall=Call.None;planComplete=justMet=false;
        history=default;maxPitch=streakK=0;
        CarryCoachPlan();StartJournal();FX(0);
        if(warm){practiceLevel=level;Ready();}
        else if(clutch)Ready();
        else{Go(Phase.Auto);autoTimer=.14f;}
    }
    void Ready(){
        driveCredited=false;
        last="";
        usedFocus=focused=assistSpent=false;
        if(revisiting)shift=chance.shade;
        else if(practice)shift=drill==0?0:drill==1?-1:1;
        else if(clutch)shift=challenge==1?-1:challenge==2?1:0;
        else if(lastDirection!=0)shift=lastDirection;
        else shift=(m.PA+gameNo)%2==0?-1:1;
        Go(Phase.Ready);
        FX(1,.46f);
        if(qa)Debug.Log($"KB03 READY PA={m.PA} shift={shift} trial={challenge} bases={m.Bases} need={m.Home-m.Away+1}");
    }
    int drill;
    float pitchTurn;
    string pitchName;
    void Pitch(){
        if(offerCall)return;
        candidate=default;
        ResetSwipeAdvice();
        int n=pitchNo++;
        float Noise(int salt)=>Mathf.Repeat(Mathf.Sin((seed%10007)*.17f+n*11.51f+salt)*381.42f,1);
        lane=0;curve=0;pitchTurn=1;wind=.78f;rollTime=1.21f;pitchName="직구";
        if(derby)DriveRoll();
        else if(revisiting)SamePitch();
        else if(practice){
            if(drill!=0){lane=drill==1?.84f:-.82f;curve=-lane*105;rollTime=drill==1?1.34f:1.02f;pitchName="커브";}
        }else if(clutch&&n==0){
            if(challenge==1){lane=.44f;rollTime=1.23f;}
            else if(challenge==2){lane=-.69f;curve=83;rollTime=1.32f;pitchName="커브";}
            else{lane=.13f;rollTime=.91f;pitchName="속구";}
        }else if(n>0||gameNo>0){
            bool wide=(!clutch&&gameNo==0&&n==2)||Noise(56)<(m.Balls==3?.12f:.21f);
            lane=(wide?1.34f:.25f+.66f*Noise(31))*(Noise(7)<.5f?-1:1);
            int kind=(int)(Noise(94)*4);
            if(n==1&&!clutch)kind=2;
            if(kind==0){rollTime=1.44f;pitchTurn=.72f;wind=.91f;pitchName="느린 공";}
            if(kind==1){rollTime=.88f;pitchTurn=1.18f;wind=.68f;pitchName="속구";}
            if(kind==2){rollTime=1.18f;curve=-Sign(lane)*Lerp(61,99,Noise(22));pitchName="커브";}
            if(kind==3){rollTime=1.06f;curve=Sign(lane)*27;}
        }
        kick=default;released=false;Go(Phase.Roll);
        if(qa)Debug.Log($"KB03 PITCH {pitchName} lane={lane:F2} speed={rollTime:F2} curve={curve:F1} contact={point:F2} wide={outside}");
    }
    void AutoStep(){
        if(m.Done){Finish();return;}
        if(m.Mine){Bookmark();if(pitchMode)OnMound();else Ready();return;}
        AdvanceBoard();
        // The result belongs to the match, not to the board renderer.
        // Commit it this frame, before the next input or screen.
        if(m.Done)Settle(clutch);
        else if(m.LastRuns>0)Bookmark();
    }
    void AdvanceBoard(){
        int prior=m.Runs;
        autoResult=m.Auto();
        last=$"{m.LastOrder}번   {Name(autoResult)}";
        runnerScored=m.Runs>prior;playClock=clock;
        // Ordinary plate appearances stay brisk. Hold a scoring play just
        // long enough to read who crossed home even when using fast mode.
        autoTimer=BroadcastDuration();
        if(m.LastRuns>0)FX(1,runnerScored?.65f:.46f); else if(!quick)FX(0,.11f);
    }
    void Finish(){
        if(!m.Done||practice||phase==Phase.Final||phase==Phase.RallyResult)return;
        if(!awarded)Settle(clutch);
        else RetrySave();
        Go(clutch?Phase.RallyResult:Phase.Final);
        FX(m.Ours>m.Theirs?5:1);
    }
    void CommitKick21(){
        result=practice?kick.result:m.Play(kick.result);
        bool ended=practice||!(result==Result.Strike||result==Result.Ball||result==Result.Foul);
        last=Name(result);
        pitchFocused=focused;
        BuildSpirit(ended);
        CheckPlan();
        if(derby)CreditDriveBall();
        else if(practice){EvaluateLane();trial++;if(result==Result.HomeRun)trialHR++;}
        else if(ended){
            KeepChance();recent=Name(result);
            if(m.PA<=6)summary+=(summary.Length>0?"   ":"")+Short(result);
            if(kick.placed&&result==Result.Single)seasonBits|=2;
            lastDirection=kick.distance>0&&Abs(kick.angle)>9?(int)Sign(kick.angle):0;
        }
        if(kick.distance>0){
            best=Max(best,kick.distance);topSpeed=Max(topSpeed,Speed(kick));
        }
        if(!practice&&!clutch)Bookmark();
        if(m.Done&&!practice)Settle(clutch); // A last-pitch pause cannot lose the reward.
    }
    void FinishPitch(){
        if(phase==Phase.Recap||pitchMode)return;
        if(!Ruled21){
            if(!practice&&!m.MyBat)return;
            CommitKick21();
        }
        Go(Phase.Recap);
        if(result==Result.HomeRun)FX(5,.63f);
        else FX(result>=Result.Single&&result<=Result.Walk?1:result==Result.Strikeout||result==Result.FlyOut||result==Result.GroundOut?6:0);
    }
    void Next(){
        if(derby){DriveNext();return;}
        if(practice){NextLane();Ready();return;}
        if(m.Done){Finish();return;}
        if(m.Mine){
            // When the meter fills between pitches, a continuous game and
            // an interrupted game must offer the same choice.
            if(m.MyBat&&Charged)Ready();else Pitch();
            return;
        }
        last="";Go(Phase.Auto);autoTimer=.15f;
    }
    // Never announce 89.97 m as 90.0 m if the fence has not been cleared.
    static int Decimetres(float distance)=>distance<90?Min(899,RoundToInt(distance*10)):RoundToInt(distance*10);
    static string Metres(float distance)=>(Decimetres(distance)*.1f).ToString("F1",System.Globalization.CultureInfo.InvariantCulture);

    int Speed(Kick k) => RoundToInt(31+k.power*91+(k.placed?0:(kickedAt-1)*1.5f));
    void Commit(Vector2 d,float length,float error){
        hook=aiming?flick.Turn:0;
        atKick=d;swipeLength=length;kickedAt=Level;
        // The five-ball challenge rewards distance, not safe bases. Never
        // shorten a practiced drive to avoid an out here.
        kick=derby?Kick.FlightAt(error,d,length,lane,Level,shift,extraPower,timingHelp(d.magnitude<Kick.CutLimit),hook):
            Kick.Solve(error,d,length,lane,Level,shift,extraPower+contactPower,timingHelp(d.magnitude<Kick.CutLimit),
            ownTraining?book.force+book.ExtraForce(scoring):0,ownTraining?book.touch+book.ExtraTouch(d.magnitude<Kick.CutLimit):0,hook);
        result=kick.result;
        outTip=!practice&&!derby&&!outside&&(result==Result.GroundOut||result==Result.FlyOut)
            ?TryBetterLine(d,length,error):null;
        if(qa&&outTip!=null)Debug.Log($"KB09 TIP {Metres(kick.distance)} m {outTip}");
        SaveDrive(d,length,error);
        if(qa)Debug.Log($"SHOT time {error:F3} swipe {d} secs {length:F3} angle {kick.angle:F1} power {kick.power:F2} dist {kick.distance:F1} shade {shift} short={kick.placed} {result}");
        StartImpact();
    }
    void Touch(Vector2 pos,int action){
        at=pos;
        if(gallery18){PressFile18(pos,action);return;}
        if(Story18){Touch18(pos,action);return;}
        if(action==0){
            if(BlockSecondPress(pos)){pressed=aiming=false;return;}
            pressedRelief=!paused&&phase==Phase.Auto&&AtRelief;
        }
        if(rwTraining&&trialOpen){TrialInput(pos,action);return;}
        if(Orbit(pos,action))return;
        if(!paused&&!rwTraining&&pitchMode&&MoundGesture(pos,action))return;
        if(action==0){
            menuExcursion=0;
            if(!paused&&phase==Phase.Ready&&!pitchMode&&clock<coachGuardUntil&&(pos-coachRelease).sqrMagnitude<60*60){
                pressed=aiming=false;return;
            }
            canDropPress=phase==Phase.Title&&confirmLoss&&clock>=dropReadyAt;
            // Holding the launch control starts a pitch, with the very
            // same finger still live for a bowling-style flick. A tap also works.
            if(!paused&&!pitchMode&&phase==Phase.Recap&&derby&&!driveFinish&&
               Abs(pos.x-270)<202&&Abs(pos.y-(Bottom-87))<45){
                int keepFinger=finger;Ready();Pitch();finger=keepFinger;
            }else if(!paused&&!pitchMode&&phase==Phase.Ready&&!offerCall&&LaunchAt(pos,out bool boost)){
                int held=finger;
                if(boost)SpendFocus();else Pitch();
                finger=held;
            }
            start=pos;pressed=true;
            aiming=!paused&&!pitchMode&&phase==Phase.Roll&&pos.y>215;
            if(aiming){
                strokeEpoch=Time.unscaledTimeAsDouble;flick.Begin(pos,GestureNow);
                thumbTravel=thumbRise=0;
            }
            return;
        }
        // A swipe that returns to its starting icon is not a tap.
        if(!aiming&&pressed)menuExcursion=Max(menuExcursion,(pos-start).sqrMagnitude);
        if(aiming&&pressed&&action!=3){
            flick.Move(pos,GestureNow,action==2);
            thumbTravel=Max(thumbTravel,(start-pos).sqrMagnitude);
            thumbRise=Max(thumbRise,start.y-pos.y);
        }
        if(action<2||!pressed)return;
        pressed=false;
        if(action==3){aiming=false;return;}
        if(aiming){
            if(phase==Phase.Roll)TakeStroke(pos);
            aiming=false;
            return;
        }
        if(menuExcursion>42*42)return;
        Phase previous=phase;
        int available=book.Bank;
        bool previousPause=paused;
        MenuRelease(pos);
        GuardTransition(previous,previousPause,available,pos);
    }
    void MenuRelease(Vector2 pos){
        bool On(float x,float y,float w,float h)=>new Rect(x,y,w,h).Contains(pos)&&new Rect(x,y,w,h).Contains(start);
        if(paused){
            if(Tapped(PauseAudio,pos)){muted=!muted;SaveSwitches();FX(0);}
            else if(On(52,446,436,76)){
#if UNITY_ANDROID && !UNITY_EDITOR
                feedback=!feedback;if(!feedback)StopMotor();else PrepareMotor();SaveSwitches();FX(0);
#endif
            }
            else if(Tapped(PauseResume,pos)){TogglePause();}
            else if(Tapped(PauseBack,pos)){if(revisiting)LeaveReview();else BackToTitle();}
            return;
        }
        if(rwTraining){CoastTap(pos);return;}
        if(phase==Phase.Title){
            if(AccessSlots18&&!HasResume&&Tapped(Switcher18,pos)){OpenFiles18();return;}
            if(HasResume){ContinueTap(pos,start);return;}
            CoastTap(pos);
            return;
        }
        if(Editing){ChooseLook(pos);return;}
        if(phase==Phase.Staff){StaffChoice(pos,start);return;}
        if(phase==Phase.Series){SeriesTap(pos,start);return;}
        if(phase==Phase.DriveHub){HandleDriveMenu(pos,start);return;}
        if(phase==Phase.Clubhouse){
            if(On(11,topPad+4,106,92)||Tapped(BookFooter,pos)){Go(returnPage);FX(0);}
            else if(Tapped(EditPlayer,pos)||Tapped(IdentityFace,pos)){if(RookieLook)EditProfile18();else EnterSigning(false);}
            else if(Tapped(TrainingFace(true),pos)||Tapped(TrainingFace(false),pos)){
                OpenTraining(pos.x>=270);
            }else{
                if(selectedDuty!=Match.Role.Kicker){ArmBookTap(pos,start);return;}
                for(int i=1;i<=4;i++)if(On(24,ClubRow(i)-RowPitch*.5f,492,RowPitch)){
                    if(!book.Owns(i)){Notice(BadgeNeed(i));FX(0);return;}
                    Wear(book.equipped==i?0:i);return;
                }
            }
            return;
        }
        if(phase==Phase.Rallies){
            if(On(6,topPad,115,101)||On(40,Bottom-101,460,86)){BackToTitle();return;}
            for(int i=1;i<=3;i++)if(On(19,368+(i-1)*140,502,134)){Begin(false,i);return;}
            return;
        }
        if(phase==Phase.RallyResult){
            if(age<.28f)return;
            if(On(28,Bottom-265,484,97))Begin(false,challenge);
            else if(On(18,Bottom-154,266,95)){Go(Phase.Rallies);FX(0);}
            else if(On(291,Bottom-154,238,95))PlayerPage();
            else if(On(12,topPad,115,107))BackToTitle();
            return;
        }
        if(phase==Phase.Final){
            if(pitchMode&&practice){
                if(age>.28f){
                    if(On(21,Bottom-225,494,97))Arm(true,protect);
                    else if(On(18,Bottom-121,499,111))BackToTitle();
                }
                return;
            }
            if(age<.28f)return;
            if(CanInspect&&(Tapped(ResultCredit,pos)||breakdown&&Tapped(ScorePanel,pos))){ToggleBreakdown();return;}
            if(ResultContract18&&Tapped(Earnings18,pos)){OpenStatement18();return;}
            if(!pitchMode&&chance.Valid&&Tapped(ResultReview,pos))ReviewPitch();
            else if(Tapped(AwardRow,pos))PlayerPage();
            else if(Tapped(ResultBook,pos)){
                if(book.Bank>0)OpenTraining();else PlayerPage();
            }
            else if(Tapped(ResultNext,pos)){if(IsSeriesResult)OpenSeries();else StartMatch();}
            else if(Tapped(ResultHome,pos))BackToTitle();
            return;
        }
        if(IsHomer)return; // a stray second touch cannot pause, skip scoring or start a new pitch
        if(On(442,topPad,98,111)){TogglePause();return;}
        if(pitchMode&&phase!=Phase.Auto){
            if(phase==Phase.Recap&&age>.29f)MoundNext();
            else if(bullpen&&phase==Phase.Ready&&On(0,topPad,250,107))BackToTitle();
            return;
        }
        if(practice&&!derby&&(phase==Phase.Ready||phase==Phase.Recap)&&On(16,topPad+14,310,100)){
            PickPreset();return;
        }
        switch(phase){
            case Phase.Ready:
                if(derby)return;
                if(offerCall){
                    if(age<.29f)return;
                    if(On(15,callY-71,510,142))Choose(Call.Place,pos);
                    else if(On(15,callY+86,510,142))Choose(Call.Drive,pos);
                    return;
                }
                if(revisiting&&On(17,topPad+111,263,79)){LeaveReview();return;}
                if(practicePage&&Tapped(CourseToggle,pos)){TrainingMode();return;}
                if(course&&On(24,topPad+121,273,75))return;
                if(practice&&On(24,topPad+121,273,75)){drill=(drill+1)%3;Ready();}
                // All kick controls start on touch-down. A release elsewhere is inert.
                break;
            case Phase.Auto:
                if(pressedRelief!=AtRelief)break;
                if(AtRelief){if(Tapped(ReliefFace,pos))AutoStep();}
                else if(Tapped(SpeedFace,pos)){quick=!quick;SaveSwitches();FX(0);}
                else if(Tapped(AdvanceFace,pos)){for(int i=0;i<160&&!m.Done&&!m.Mine;i++)m.Auto();AutoStep();}
                break;
            case Phase.Recap:
                if(derby&&!driveFinish)return;
                if(age>.28f){
                    if(revisiting&&On(303,Bottom-107,219,88))LeaveReview();
                    else Next();
                }
                break;
        }
    }
    void TogglePause(){
        pressed=aiming=false;finger=-1;paused=!paused;
        if(paused){StopMotor();PauseSound();RememberBoard();}
        else if(muted)stands.Stop();
        else stands.UnPause();
        FX(0);
    }
    void OnApplicationQuit(){Leaving18();RememberBoard();RetrySave();}
    void OnApplicationPause(bool p){
        if(!qa)HoldFilm20(2,p);
        if(p)Interrupt18();
        if(Editing&&p)SuspendSigning();
        RetrySave();
        if(p){
            StopMotor();RememberBoard();
            if(!paused&&phase<=Phase.Recap&&phase!=Phase.Title){paused=true;PauseSound();}
        }
        pressed=aiming=false;finger=-1;
    }
    // Consume one navigation command per frame. Even on a touch-screen PC,
    // a key cannot advance a second panel with a stale pointer-up.
    bool Keys(bool back,bool next,bool boost,bool one,bool two){
        if(!back&&!next&&!boost&&!one&&!two)return false;
        if(!KeyAction(back,next,boost,one,two))return false;
        // Cancel an older mouse-down even for commands that don't call Go,
        // such as dismissing a confirmation or unlocking the last fixture.
        pressed=aiming=false;finger=-1;
        return true;
    }
    bool KeyAction(bool back,bool next,bool boost,bool one,bool two){
        if(gallery18){if(back)gallery18=false;return true;}
        if(Story18)return Key18(back,next,one,two);
        if(Editing)return back&&SigningBack();
        if(rwTraining){
            if(trialOpen){if(back)TryoutExit();return true;}
            if(back){CloseTraining();return true;}
            if(MenuNow<rwDebounce)return next||boost||one||two;
            if(one||two){if(rwWentUp)sampleSelected=false;rwTechnical=two;rwWentUp=false;FX(0);return true;}
            if(next)TrainPrimary();
            return next||boost;
        }
        if(back){
            if(breakdown&&CanInspect){ToggleBreakdown();return true;}
            if(paused){TogglePause();return true;}
            if(IsHomer)return true;
            if(revisiting){LeaveReview();return true;}
            if(phase==Phase.Title){
                if(confirmLoss){confirmLoss=false;return true;}
#if !UNITY_WEBGL
                Application.Quit();
#endif
            }else if(phase==Phase.Staff&&seriesCoach&&card.Complete)OpenSeries();
            else if(phase==Phase.DriveHub||phase==Phase.Staff||phase==Phase.Series){BackToTitle();}
            else if(phase==Phase.Clubhouse){Go(returnPage);FX(0);}
            else if((phase==Phase.Final||phase==Phase.RallyResult)&&age<.28f)return true;
            else if(phase==Phase.RallyResult)Go(Phase.Rallies);
            else if(phase==Phase.Final||phase==Phase.Rallies)BackToTitle();
            else TogglePause();
            return true;
        }
        if(paused||IsHomer)return false;
        if(phase==Phase.Series){
            if(age<.18f)return false;
            if((one||two)&&card.played==2){CoachPick(one?1:2);return true;}
            if(next){LaunchFixture();return true;}
            return false;
        }
        if(pitchMode){
            if(next&&phase==Phase.Recap&&age>.28f){MoundNext();return true;}
            return false;
        }
        if(offerCall){
            if(age>.29f&&(one||two)){Choose(one?Call.Place:Call.Drive);return true;}
            return false;
        }
        if(boost&&phase==Phase.Ready&&Charged){SpendFocus();return true;}
        if(!next)return false;
        if(phase==Phase.Title&&HasResume){if(confirmLoss)confirmLoss=false;else OpenContinuation();}
        else if(phase==Phase.Title)StartMatch();
        else if(phase==Phase.DriveHub&&age>.25f)StartDrive();
        else if(derby&&phase==Phase.Recap&&!driveFinish&&age>.32f){Ready();Pitch();}
        else if(phase==Phase.Ready)Pitch();
        else if(phase==Phase.Recap&&age>.28f)Next();
        else return false;
        return true;
    }
    // An OS interruption can swallow Ended/Canceled. Drop only the old
    // pointer. A remaining second finger cannot release the original kick.
    void CheckPointer(bool found){
        if(finger<0||found)return;
        finger=-1;pressed=aiming=false;
    }
    // On Android the haptic handler also pauses play and clears the gesture.
#if !UNITY_ANDROID || UNITY_EDITOR
    void OnApplicationFocus(bool focusedWindow){
        if(!qa)HoldFilm20(1,!focusedWindow);
        if(!focusedWindow){
            Interrupt18();
            finger=-1;pressed=aiming=false;trialGrab=trialLive=false;
            if(Editing)SuspendSigning();
            if(!paused&&phase>=Phase.Auto&&phase<=Phase.Recap){
                // The computer may be left on another window indefinitely.
                // Pause at the current simulation tick, even inside a cut-in.
                paused=true;StopMotor();PauseSound();
            }
            RememberBoard();RetrySave();
        }
    }
#endif
    Vector2 PointOnPitch(Vector2 screen)=>new Vector2((screen.x-dx)/scale,(Screen.height-screen.y-dy)/scale);
    // Update submits a single snapshot. Keys, touch and mouse have a fixed
    // priority even if their physical events arrived in a different order.
    [Flags] enum MouseFrame { None=0,Down=1,Up=2,Held=4 }
    void DispatchInput(bool back,bool next,bool boost,bool one,bool two,int contacts,MouseFrame mouse,Vector2 screen){
        if(Keys(back,next,boost,one,two))return;
        if(contacts>0){PointerFrame(contacts);return;}
        CheckPointer(false);
        if(mouse==MouseFrame.None&&!pressed)return;
        Vector2 p=PointOnPitch(screen);
        bool down=(mouse&MouseFrame.Down)!=0;
        if(down)Touch(p,0);
        if((mouse&MouseFrame.Up)!=0)Touch(p,2);
        else if(!down&&pressed)Touch(p,(mouse&MouseFrame.Held)!=0?1:3);
    }
    void Human(){
        MouseFrame mouse=MouseFrame.None;
        if(Input.GetMouseButtonDown(0))mouse|=MouseFrame.Down;
        if(Input.GetMouseButtonUp(0))mouse|=MouseFrame.Up;
        if(Input.GetMouseButton(0))mouse|=MouseFrame.Held;
        DispatchInput(Input.GetKeyDown(KeyCode.Escape),Input.GetKeyDown(KeyCode.Space),
            Input.GetKeyDown(KeyCode.F),Input.GetKeyDown(KeyCode.Alpha1),Input.GetKeyDown(KeyCode.Alpha2),
            Input.touchCount,mouse,Input.mousePosition);
    }
    bool released,catchFx;
    void Update(){
        Measure();
        if(filmHold20!=0)return;
        if(!paused){
            float raw=qa&&Time.captureFramerate>0?Time.deltaTime:Time.unscaledDeltaTime;
            float dt=Min(IsHomer?.1f:.055f,raw);
            clock+=dt;age+=dt*(1-.47f*slowed);autoTimer-=dt;
        }
        if(pendingSave&&clock>=nextRetry&&(phase==Phase.Title||phase==Phase.Final||phase==Phase.RallyResult||phase==Phase.DriveHub||phase==Phase.Clubhouse||phase==Phase.Series))RetrySave();
        if(!paused&&derby&&phase==Phase.Field&&age>=kick.duration)CreditDriveBall();
        if(qa&&QAControl())return;
        if(!qa)Human();
        if(Story18){Update18();return;}
        if(paused)return;
        if(rwTraining){if(trialOpen)TrialTick();return;}
        if(Editing){StepSigning();return;}
        if(pitchMode&&phase!=Phase.Auto){StepMound();return;}
        switch(phase){
            case Phase.Auto: if(autoTimer<=0)AutoStep();break;
            case Phase.Roll:
                if(age>=wind&&!released){released=true;FX(7,.6f);}
                if(age>point+.326f){kick=Kick.Strike(9);if(outside)kick.result=Result.Ball;FinishPitch();}
                break;
            case Phase.Impact:ImpactStep();break;
            case Phase.Field:
                FieldStep21();
                break;
            case Phase.Recap:
                if(driveFinish&&age>1.56f){DriveNext();break;}
                if(!practice&&age>(result==Result.HomeRun?(quickReaction?1.82f:2.84f):kick.distance>0?2.28f:1.42f))Next();
                break;
        }
    }
    static string Name(Result v){
        switch(v){
            case Result.Foul:return "파울";case Result.Ball:return "볼";case Result.Strike:return "스트라이크";
            case Result.Walk:return "볼넷";case Result.Strikeout:return "삼진";
            case Result.Single:return "안타";case Result.Double:return "2루타";case Result.Triple:return "3루타";
            case Result.HomeRun:return "홈런";case Result.FlyOut:return "뜬공 아웃";default:return "땅볼 아웃";
        }
    }
    static string Short(Result r)=>r==Result.FlyOut?"뜬공":r==Result.GroundOut?"땅볼":Name(r);
}
}
