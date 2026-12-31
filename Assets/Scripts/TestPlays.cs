#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    bool rallyTests,series,showcase,verifyStore,pitchAudit;
    int stage,attempts;
    int lastState=-1;
    float entered;
    bool smoked,dragSnap;
    int finishFrames;
    string scenario;
    void EnableSeries(){
        scenario=Arg("-kb03");
        if(string.IsNullOrEmpty(scenario))return;
        rallyTests=scenario=="rallies"||scenario=="film";
        showcase=scenario=="film";
        series=scenario=="game";
        verifyStore=scenario=="reload";
        pitchAudit=scenario=="measure";
        Time.captureFramerate=Arg("-fps")=="60"?60:Arg("-fps")=="20"?20:Arg("-fps")=="15"?15:30;
        Application.logMessageReceived+=TrackErrors;
    }
    void Check03(bool valid,string msg){if(!valid){Debug.LogError("KB03 ASSERT "+msg);}}
    void Finish03(){
        if(finishFrames++!=0)return;
        if(cutErrors==0)Debug.Log("KB03 PASS "+scenario+" clock="+clock+" frames="+frame);
        else Debug.LogError($"KB03 FAIL {scenario} errors={cutErrors}");
        Application.logMessageReceived-=TrackErrors;
        Application.Quit(cutErrors>0?4:0);
    }
    void Stroke(float x,float y,float when=0){
        timing=when;targetX=x;targetY=y;gesture=true;
    }
    void FreezeQA(string id,float start){
        if(age>=start&&age<start+Time.deltaTime)Snap(id);
    }
    void CampaignQA(){
        if(string.IsNullOrEmpty(scenario)||finishFrames!=0)return;
        if(scenario.StartsWith("debut",StringComparison.Ordinal)){TestDebut18();return;}
        if(scenario=="deskBefore"||scenario=="deskAfter"){VerifyDesk();return;}
        if(scenario=="gradeLoad"||scenario=="kb12Load"){if(clock>.42f){CareerLoadQA();Finish03();}return;}
        if(scenario=="grades"){GradeQA();return;}
        if(scenario=="compare"){CompareQA();return;}
        if(scenario=="lockerCoast"){CheckCoast();return;}
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        if(scenario=="coastIo"){if(clock>.45f)CheckCoastIO();return;}
#endif
#if UNITY_EDITOR
        if(DeskSigningQA()||ViewPending()||ProofQA()||LockerReelQA()||OutfitQA()||VerifyUniformRecords()||LockerBoundaryQA()||LockerInputQA()||LockerCarryQA()||LockerQA()||CheckMenuFlow())return;
#endif
        if(MenuTravelQA()||SettledTest()||MovingTest()||FingersAndFocus()||PathProbe()||TestReaim()||CheckStatement()||TestThumb()||RewardLayoutQA()||CheckpointQA()||SeriesModel()||CardRecovery()||AllSeats()||ActualSeries()||TourWalk()||JournalQA()||MoundQA())return;
        if(scenario=="control"){PitchControlAudit();Finish03();return;}
        if(scenario=="tempo"){IntervalAudit();Finish03();return;}
        if(scenario=="pitchmodel"){TestArms();Finish03();return;}
        if(scenario=="game"&&!record&&!logicOnly&&Arg("-kbVisual")!=null){
            if(phase==Phase.Ready&&!offerCall)FreezeQA("approach"+attempts,.09f);
            if(phase==Phase.Roll&&attempts==1){
                FreezeQA("ready14",.04f);
                FreezeQA("load14",wind*.62f);
                FreezeQA("release14",wind-.01f);
            }
            if(phase==Phase.Field){
                FreezeQA("leave"+attempts,.039f);
                if(Clean)FreezeQA("tag"+attempts,kick.duration+1.23f);
                if(kick.result==Result.FlyOut)FreezeQA("recover14",kick.duration+.37f);
            }
        }
        if(phase==Phase.Roll&&!record&&aiming&&!dragSnap&&(at-start).magnitude>59){
            dragSnap=true;Snap("drag");
        }
        if(phase==Phase.Roll&&readBall){
            FreezeQA("outside",wind+rollTime*.72f);
            if(!record&&dropTime>=.43f&&dropTime<.43f+Time.deltaTime/rollTime*.63f){
                Snap("read"+pitchNo);Check03(!readDrive,"wrong outside drive hint");
                Debug.Log($"KB03 BALL t={dropTime:F3} pitch={pitchNo} drive={readDrive} outside={readBall}");
            }
        }
        if(phase==Phase.Ready&&clutch&&!record)FreezeQA("hint"+challenge,.62f);
        if(phase==Phase.Impact&&kick.Homer&&Beat>.95f&&Beat<.95f+Time.deltaTime)Snap("comic");
        if(phase==Phase.Field&&!record){
            FreezeQA("flight"+attempts,.47f);
            if(kick.Homer&&Arg("-kbVisual")!=null){
                FreezeQA("chase",kick.duration*.56f);
                FreezeQA("look",kick.duration*.92f);
            }
            if(Clean||kick.Ground){
                float touch=kick.duration+(kick.Ground?.995f:.646f);
                if(kick.Ground)FreezeQA("catch"+attempts,touch+.018f);
                FreezeQA("foot"+attempts,touch+.165f);
                FreezeQA("rise"+attempts,touch+.398f);
            }
            if(kick.result==Result.FlyOut){
                FreezeQA("jump",kick.duration-.014f);
                FreezeQA("gather",kick.duration+.071f);
            }
        }
        if((int)phase!=lastState){entered=clock;lastState=(int)phase;}
        if(phase==Phase.Title&&age>.35f&&!smoked){smoked=true;Snap("title");}
        if(clock>132){Check03(false,"timeout "+phase+" stage="+stage+" attempts="+attempts);Finish03();return;}
        if(scenario=="legacy"&&clock>.5f){LegacyTest();Finish03();return;}
        if(verifyStore&&clock>.65f){
            Check03(book.cleared==7&&book.badges==3&&book.force>=1&&book.equipped==2&&book.games==0&&book.xp==0,"real restart data");
            Tap(110,topPad+51);Snap("reload");
            Debug.Log($"KB03 RELOAD revision={book.revision} bank={book.Bank} badges={book.badges} equipped={book.equipped}");
            Finish03();return;
        }
        if(scenario=="five"||scenario=="fiveland"||scenario=="fiveagain"||scenario=="fiveload"||scenario=="fivemiss"||scenario=="fivequit"){DriveTrial();return;}
        if(scenario=="settle"&&clock>.4f){LastOutTest();AimCheck();Finish03();return;}
        if(scenario=="retry"&&clock>.4f){AwardRetryTest();Finish03();return;}
        if(scenario=="stroke"&&clock>.42f){StrokeAudit();Finish03();return;}
        if(scenario=="touch"){ TrackStroke();return;}
        if(scenario=="route"&&clock>.35f){RouteTest();Finish03();return;}
        if(scenario=="course"){CourseTest();return;}
        if(scenario=="fence"){FenceReel();return;}
        if(scenario=="contrast"&&clock>.42f){ContrastTest();Finish03();return;}
        if(scenario=="board"&&clock>.4f){BoardTest();return;}
        if(scenario=="io"&&clock>.4f){StorageFaults();Finish03();return;}
        if(scenario=="levels"&&clock>.4f){TrainingSteps();Finish03();return;}
        if(scenario=="gain"){GainReel();return;}
        if(scenario=="keys"&&clock>.42f){ControlsTest();Finish03();return;}
        if(scenario=="season"&&clock>.46f){ProgressTest();Finish03();return;}
        if(pitchAudit&&clock>.42f){MeasureContact();Finish03();return;}
        if(rallyTests)TestRally();
        if(series)TestGame();
    }
    void TestRally(){
        if(stage==0&&phase==Phase.Title&&age>.86f){
            Check03(gameNo==0&&level==1&&book.Bank==0,"new sandbox");TapLobby(LobbyItem.Clutch);stage++;return;
        }
        if(stage==1&&phase==Phase.Rallies){
            FreezeQA("rallies",.56f);
            if(age>.98f){Tap(276,436);stage++;}return;
        }
        if(phase==Phase.Ready){
            FreezeQA("line"+attempts,.74f);
            if(age<1.04f)return;
            Tap(250,readyY+93);
            Check03(phase==Phase.Roll,"manual pitch");
            if(challenge==1)Stroke(62,94,.018f);
            else if(challenge==2)Stroke(-125,184,.028f);
            else if(attempts==3&&!showcase)Stroke(10,102,.129f);
            else Stroke(8,232,-.014f);
            attempts++;
            return;
        }
        if(phase==Phase.Recap){
            FreezeQA("recap"+attempts,.75f);
            if(age>.99f&&!showcase)Tap(210,Bottom-73);
        }
        if(phase==Phase.Auto||phase==Phase.Final){Check03(false,"regular state from rally");Finish03();return;}
        if(phase==Phase.RallyResult){
            FreezeQA("settle"+attempts,.69f);
            if(age<(showcase?1.36f:.84f))return;
            Check03(m.Inning==9&&m.Top&&m.PA==1&&m.Done&&m.HomeRuns[8]==-1,"one at bat");
            Check03(book.games==0&&book.xp==0&&book.hits==0&&book.rbis==0,"cross mode stats");
            if(stage==2){
                Check03(clutchPass&&m.Hits==1&&m.RBI==1&&m.Away==3&&m.Home==2&&book.Bank==1&&book.badges==3,"single");
                if(attempts==1&&!showcase){Tap(270,Bottom-217);return;}
                if(!showcase)Check03(!firstClear&&newTitles==0&&earned==0,"double reward");
                Tap(145,Bottom-109);stage=3;return;
            }
            if(stage==4){
                Check03(clutchPass&&m.RBI==2&&m.Away==3&&m.Home==2&&book.cleared==3&&book.Bank==2,"double or triple");
                Tap(154,Bottom-109);stage=5;return;
            }
            if(stage==6){
                if(attempts==4&&!showcase){
                    Check03(!clutchPass&&book.Bank==2&&book.cleared==3,"loss credit");Tap(270,Bottom-220);return;
                }
                Check03(clutchPass&&m.HR==1&&m.RBI==4&&m.Away==6&&m.Home==5&&book.cleared==7&&book.badges==3,"grand slam");
                Tap(399,Bottom-109);stage=7;return;
            }
            if(stage==11){Check03(book.Bank==1,"back awarded duplicate");Finish03();}
        }
        if(phase==Phase.Rallies&&stage>=3&&age>.75f){
            Tap(200,stage==3?567:699);stage++;return;
        }
        if(phase==Phase.Clubhouse){
            FreezeQA("collection",.71f);
            if(stage==7&&age>.90f){Tap(TrainingFace(true).center.x,TrainingFace(true).center.y);stage=8;}
            if(stage==8&&age>1.57f){
                Check03(rwTraining&&book.Bank==3&&book.force==0,"first preview");
                Tap(TrainApply.center.x,TrainApply.center.y);stage=9;
            }
            if(stage==9&&age>3.16f){
                Check03(book.Bank==2&&book.force==1,"first applied");
                Tap(TrainApply.center.x,TrainApply.center.y);stage=12;
            }
            if(stage==12&&age>4.83f){Tap(TrainBack.center.x,TrainBack.center.y);stage=13;}
            if(stage==13&&age>5.46f){Tap(399,ClubRow(2));stage=10;}
            FreezeQA("worn",6.1f);
            if(stage==10&&age>6.52f){
                Check03(book.equipped==2&&book.Bank==1&&book.force==2,"training state");
                var recheck=new BookStore(Path.Combine(qaDir,"Player02")).Read();
                Check03(recheck!=null&&recheck.equipped==2&&recheck.force==2,"save and load");
                Tap(47,topPad+55);stage=11;
            }
        }
    }
    bool pitchQueued,sawFocus,sawTake;
    int gamesAtStart;
    int beforeReview,scoreA,scoreH,officialHits;
    float officialDistance;
    string reviewBook,reviewMatch;
    // QA in a clean directory. Check the entire serialized player, both
    // generations on disk, and all publicly observable scoring state.
    string ReviewProfile(){
        string file(int n)=>File.ReadAllText(Path.Combine(qaDir,"Player02","wings"+n+".json"));
        return JsonUtility.ToJson(book)+"\n"+file(0)+"\n"+file(1);
    }
    string ReviewScore()=>string.Join(",",new[]{m.Inning,m.Top?1:0,m.Done?1:0,m.Outs,m.Strikes,m.Balls,m.Bases,
        m.Away,m.Home,m.Order,m.PA,m.AB,m.Hits,m.HR,m.RBI,m.Runs,m.LastInning,m.LastOrder,m.LastRuns,m.LastRbi,
        m.LastOuts,m.LastBases,m.LastTop?1:0,points,gain,spirit,planReward,gameNo,(int)playCall})
        +"/"+string.Join(",",m.AwayRuns)+"/"+string.Join(",",m.HomeRuns)+"/"+summary;
    void ReviewSample(string atStep){
        string current=ReviewProfile(),score=ReviewScore();
        if(atStep=="before"){reviewBook=current;reviewMatch=score;}
        bool profile=current==reviewBook,match=score==reviewMatch;
        Check03(profile&&match,"review state drift "+atStep);
        if(atStep=="after")Check03(result==officialResult&&last==officialLast,"preview spilled into final");
        Debug.Log($"KB03 AUDIT {atStep} revision={book.revision} touch={book.touch} xp={points} game={gameNo} bank={book.Bank} score={m.Away}-{m.Home} profileAndFilesSame={profile} scoreboardSame={match}");
    }
    void TestGame(){
        if(revisiting){
            if(phase==Phase.Ready){
                FreezeQA("redo",.65f);
                if(age>=1.42f){
                    Check03(practicePreset==0&&Level==level&&timingHelp(false)>.003f,"training absent in replay");
                    Tap(220,readyY+94);
                    Check03(phase==Phase.Roll&&shift==chance.shade&&lane==chance.lane&&curve==chance.curve&&rollTime==chance.duration&&wind==chance.delay,"changed pitch");
                    Stroke(232*Sin(lane*30*Deg2Rad),232*Cos(lane*30*Deg2Rad),-.012f);
                }
            }
            if(phase==Phase.Recap){
                FreezeQA("redoResult",.71f);
                if(age>=1.64f){
                    Check03(trial==1&&trialHR==1&&m.Done&&m.Away==scoreA&&m.Home==scoreH&&m.Hits==officialHits&&book.revision==beforeReview,"review changed score");
                    ReviewSample("replayed");
                    Tap(404,Bottom-66);stage=6;
                }
            }
            return;
        }
        if(stage==0&&phase==Phase.Title&&age>1.05f){gamesAtStart=gameNo;TapLobby(LobbyItem.Match);stage=1;}
        if(phase==Phase.Auto&&age>.91f&&!quick)Tap(421,Bottom-89);
        if(offerCall){
            FreezeQA("dugout",.61f);
            if(age>1.85f){Tap(238,callY);Check03(playCall==Call.Place&&quickTouch>0,"offer not applied");}
            return;
        }
        if(phase==Phase.Ready){
            if(Charged)FreezeQA("charge"+m.PA,.73f);
            if(age<1.06f)return;
            attempts=m.PA+1;
            if(m.PA>=2&&Charged&&!sawFocus){Tap(396,readyY+90);sawFocus=focused;}
            else Tap(145,readyY+91);
        }
        if(phase!=Phase.Roll)pitchQueued=false;
        if(phase==Phase.Roll){
            if(focused){FreezeQA("focus",.32f);FreezeQA("focusball",wind+rollTime*.64f);}
            if(!pitchQueued&&age<.15f){
                pitchQueued=true;
                if(outside){sawTake=true;return;}
                if(m.PA==0)Stroke(18,77,.112f);
                else if(m.PA==1)Stroke(-66,94,.021f);
                else if(focused)Stroke(235*Sin(lane*30*Deg2Rad),235*Cos(lane*30*Deg2Rad),-.012f);
                else if(m.PA==3)Stroke(-38,198,.043f);
                else if(m.PA==4)Stroke(-shift*132,186,.055f);
                else Stroke(0,166,.046f);
            }
        }
        if(phase==Phase.Recap){
            FreezeQA(result==Result.Ball?"take"+m.PA:"inning"+m.PA,.79f);
            if(focused&&result==Result.Ball)Check03(!assistSpent,"wasted charge");
        }
        if(phase==Phase.Final){
            if(stage==1)FreezeQA("final",1.11f);
            if(stage==1&&age>2.22f){
                Check03(sawFocus&&sawTake&&m.Inning==9&&m.Done&&m.HR>=1&&m.PA>=3,"no focus or 9th");
                int expected=45+m.Hits*13+m.HR*17+m.RBI*5+(m.Away>m.Home?20:0)+20;
                Check03(planComplete&&gain==expected&&gameNo==gamesAtStart+1&&book.xp==gain&&book.Bank==1,"wrong settlement or goal");
                Debug.Log($"KB03 GAME {m.Away}-{m.Home} PA={m.PA} AB={m.AB} H={m.Hits} HR={m.HR} RBI={m.RBI} focus={sawFocus}");
                Tap(224,Bottom-180);stage=2;
            }else if(stage==4&&age>.82f){
                Check03(book.Bank==0&&book.touch==1&&gameNo==gamesAtStart+1&&chance.Valid,"repeat payout");
                scoreA=m.Away;scoreH=m.Home;beforeReview=book.revision;officialHits=m.Hits;officialDistance=best;
                ReviewSample("before");
                Tap(405,Bottom-180);stage=5;
            }else if(stage==6&&age>1.5f){
                Check03(!practice&&!revisiting&&best==officialDistance&&m.Away==scoreA&&m.Home==scoreH&&book.Bank==0&&book.revision==beforeReview&&gameNo==gamesAtStart+1,"exit from review");
                ReviewSample("after");
#if UNITY_EDITOR
                if(scenario=="lockerjourney"){
                    Check03(player.name=="한별"&&player.number==23&&player.style==1&&player.hair==1&&player.eyes==3&&
                        new AthleteStore(profileRoot).Read().Equals(player)&&uniforms.Sequence==1&&book.revision==2,"postgame profile changed");
                    Debug.Log($"KB11 JOURNEY final f={frame} t={clock:F3} role={m.Assignment} number={PlayerNumber} level={level} xp={points} touch={book.touch} career={book.revision}");
                }
#endif
                Finish03();
            }
        }
        if(phase==Phase.Final&&stage==2&&age>2.7f){
            Check03(rwTraining&&book.Bank==1&&chance.Valid&&example.set&&example.inning==chance.inning&&Abs(example.old-chance.distance)<.001f,"mismatched review");
            var select=RWControl(true).center;
            Tap(select.x,select.y);
            Check03(rwTechnical&&book.Bank==1&&book.touch==0,"preview consumed a point");
            Snap("beforeTraining");stage=21;
        }else if(phase==Phase.Final&&stage==21&&age>3.22f){
            Tap(TryoutButton.center.x,TryoutButton.center.y);
            Check03(trialOpen&&trialPast&&!trialManual&&book.Bank==1,"missing game comparison");
            stage=23;
        }else if(phase==Phase.Final&&stage==23&&age>4.24f){
            Snap("tryGame");
            var check=CurrentPreview();
            Check03(trialPast&&trialShot.inning==chance.inning&&Abs(testKicks[0].distance-check.distance)<.0001f
                &&testKicks[0].result==check.result&&book.Bank==1,"comparison does not replay selected kick");
            stage=24;
        }else if(phase==Phase.Final&&stage==24&&age>4.85f){
            Tap(TrialSlot(2).center.x,TrialSlot(2).center.y);
            Check03(!trialOpen&&sampleSelected&&rwTechnical&&book.Bank==1,"free trial spent a point");
            stage=25;
        }else if(phase==Phase.Final&&stage==25&&age>5.46f){
            var basis=CurrentPreview();
            Tap(TrainApply.center.x,TrainApply.center.y);stage=3;
            Check03(receiptStep==book.revision&&Abs(beforeStep.distance-basis.distance)<.0001f&&receipt.StartsWith(chance.inning+"회"),"unattributed training");
        }else if(phase==Phase.Final&&stage==3&&age>6.31f){
            Snap("trained");stage=22;
        }else if(phase==Phase.Final&&stage==22&&age>7.22f){
            Tap(TrainClose.center.x,TrainClose.center.y);
            Check03(!rwTraining&&phase==Phase.Final,"direct result training return");
            stage=4;
        }
    }
}
}
#endif
