#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    Page18 visited18;
    int action18,rounds18,commit18;
    float changeClock18;
    bool finishing18,seenFirst18;
    string lockedTerms18;
    void Hit18(Rect r)=>Tap(r.center.x,r.center.y);
    void RowClick18(int club,bool pin=false){
        for(int k=0;k<8;k++)if(Rank18(k)==club){
            Hit18(pin?Pin18(k):Row18(k));return;
        }
        Check03(false,"ranking "+club);
    }
    bool SceneTime18(int k,float t){
        if(action18!=k||age<t)return false;
        action18++;return true;
    }
    bool Throws18=>scenario=="debutArm"||scenario=="debutMid"||scenario=="debutClose"||scenario=="debutPitch3"||scenario=="debutResumeArm"||scenario=="debutHoldArm";
    bool Failure18=>scenario=="debutRefuse3"||scenario=="debutRetry3";
    bool injected18,strokeBack18;
    int reviewed18,priorRevision18,priorXp18;
    void BreakPromotion18(){
        if(scenario=="debutRetry3")throw new IOException("QA transient refusal");
        throw new InvalidOperationException("QA permanent refusal");
    }
    void CheckPromotion18(){
        var mirror=new BookStore(Path.Combine(profileRoot,"Player02")).Read();
        Check03(mirror!=null&&mirror.games==2&&mirror.pitchGames==0&&book.games==3&&awarded,"missing refused third score");
        CloseDeal18();
        bool stopped=!StartAllowed18()&&!MayBegin(false)&&!data18.settled;
        Check03(stopped&&new RookieStore18(profileRoot).Read().settled==false,"paid unsaved game");
        store.QABeforeSwap=null;
        bool retry=scenario=="debutRetry3";
        if(retry){
            Check03(pendingSave&&store.Retryable&&!store.Locked,"retry not available");
            int xp=book.xp;RetrySave();CloseDeal18();
            Check03(!pendingSave&&data18.settled&&pass18.HasTwin(data18)&&DealStats18.games==3&&book.xp==xp,"retry doubled or lost game");
        }else{
            Check03(!pendingSave&&store.Locked&&!data18.settled,"persistent failure reached payout");
        }
        Debug.Log($"KB18 DISK retry={retry} savedBefore={mirror?.games} inMemory={Fixtures18} blocked={stopped} paid={data18.settled}");
        Finish03();
    }
    void ContestSlot18(){
        var other=new RookieStore18(profileRoot);var d=other.Read();
        Check03(d!=null&&other.Commit(d),"could not create second writer");
        var stale=data18.Copy();
        bool safe=!Write18(stale)&&guard18&&pass18.Conflict&&!MayBegin(false);
        Update18();
        var newest=new RookieStore18(profileRoot).Read();
        Check03(safe&&page18==Page18.Title&&newest!=null&&newest.seq==d.seq&&newest.N==d.N,"stale writer committed");
        Debug.Log($"KB18 DISK collision={pass18.Conflict} stored={newest?.seq} stale={data18.seq} page={page18}");
        Finish03();
    }
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
    void CheckRegister21(){
        if(!qa||!isolatedProfile||page18!=Page18.Meeting||!data18.Signed){
            Check03(false,"KB21 registration test needs an isolated signed player");Finish03();return;
        }
        var staleStore=new RookieStore18(profileRoot);
        var stale=staleStore.Read();
        int generation=data18.seq;
        string frozen=JsonUtility.ToJson(data18);
        var expected=data18.Copy();expected.page=Page18.Locker;expected.slot=spot18;
        // Hold an actual registration file while scanning both generations.
        // A blocked prior read cannot prove a conflict and cannot permit a write.
        string reg=Path.Combine(profileRoot,"Registration");
        int lockedRetries=0;
        using(var older=new FileStream(Path.Combine(reg,"pass0.json"),FileMode.Open,FileAccess.Read,FileShare.None))
        using(var newer=new FileStream(Path.Combine(reg,"pass1.json"),FileMode.Open,FileAccess.Read,FileShare.None)){
            bool refused=!pass18.Commit(expected);
            lockedRetries=pass18.RetryCount;
            Check03(refused&&!pass18.Conflict&&expected.seq==generation&&pass18.LastIssue.StartsWith("prior"),
                "KB21 temporary read lock made permanent "+pass18.LastIssue);
        }
        Check03(JsonUtility.ToJson(new RookieStore18(profileRoot).Read())==frozen,
            "KB21 changed registration during read lock");
        // Simulate an I/O report after a successful move. The destination is
        // exclusively held through the first read, then released by the retry.
        string probe=Path.Combine(qaDir,"confirmed21-probe.txt");
        File.WriteAllText(probe+".next","verified");
        int renames=0,reads=0;
        FileStream held=null;
        try{
            int retries=PromoteJournal(probe+".next",probe,"verified",n=>{
                ++renames;File.Move(probe+".next",probe);
                held=new FileStream(probe,FileMode.Open,FileAccess.Read,FileShare.None);
                throw new IOException("simulated provider reply after move");
            },()=>{++reads;held?.Dispose();});
            Check03(renames==1&&reads==1&&retries==1&&File.ReadAllText(probe)=="verified",
                "KB21 repeat move or unconfirmed result");
        }finally{held?.Dispose();}
        bool refusedWrong=false;
        try{PromoteJournal(probe+".next",probe,"different",n=>{throw new IOException("missing stage");});}
        catch(IOException){refusedWrong=true;}
        Check03(refusedWrong&&File.ReadAllText(probe)=="verified","KB21 accepted a mismatched publication");
        try{
            pass18.BeforeRegistrationSwap21=i=>{throw new UnauthorizedAccessException("synthetic refusal");};
            bool refused=!pass18.Commit(expected);
            Check03(refused&&!pass18.Conflict&&expected.seq==generation&&pass18.RetryCount==0&&
                JsonUtility.ToJson(new RookieStore18(profileRoot).Read())==frozen,"KB21 denial should be reported without retry");
        }finally{pass18.BeforeRegistrationSwap21=null;}
        Debug.Log($"KB21 REGISTER_LOCK retry={lockedRetries} heldRefused=True afterMove={renames} confirmRead={reads} wrongDenied={refusedWrong} permissionDenied=True");
        int fail=0,shortLock=0;
        try{
            pass18.BeforeRegistrationSwap21=i=>{++fail;throw new IOException("synthetic persistent contention");};
            bool refused=!pass18.Commit(expected);
            Check03(refused&&fail==4&&pass18.RetryCount==3&&expected.seq==generation&&!pass18.Conflict&&
                JsonUtility.ToJson(new RookieStore18(profileRoot).Read())==frozen&&
                !File.Exists(Path.Combine(profileRoot,"Registration","pass0.json.tmp"))&&
                !File.Exists(Path.Combine(profileRoot,"Registration","pass1.json.tmp")),"KB21 registration lost a good generation");
            pass18.BeforeRegistrationSwap21=i=>{if(i<2){++shortLock;throw new IOException("synthetic short contention");}};
            Hit18(Next18);
        }finally{pass18.BeforeRegistrationSwap21=null;}
        expected.seq=generation+1;
        string expectedText=JsonUtility.ToJson(expected);
        var readback=new RookieStore18(profileRoot).Read();
        Check03(shortLock==2&&pass18.RetryCount>=2&&data18.seq==generation+1&&page18==Page18.Locker&&
            JsonUtility.ToJson(readback)==expectedText&&JsonUtility.ToJson(data18)==expectedText,"KB21 retry not exactly once");
        Check03(stale!=null&&!staleStore.Commit(stale)&&staleStore.Conflict&&
            JsonUtility.ToJson(new RookieStore18(profileRoot).Read())==expectedText,"KB21 stale registration replaced newer record");
        Debug.Log($"KB21 REGISTRATION refusedAttempts={fail} transient={shortLock} prev={generation} next={data18.seq} stale={staleStore.Conflict} fullPayload={JsonUtility.ToJson(readback)==expectedText}");
    }
#endif
    void TestDebut18(){
        if(!qa||!isolatedProfile||finishFrames!=0)return;
        if(clock>370||clock-changeClock18>85||cutErrors>3){
            Check03(false,"KB18 timeout "+phase+" "+page18+" "+age+" "+action18+" "+warning18+" "+lockerError);Finish03();return;
        }
        if(visited18!=page18){visited18=page18;changeClock18=clock;action18=0;}
        if(scenario=="debutStudio"){StudioTest20();return;}
        if(scenario=="debutReplay"){ReelTest20();return;}
        if(phase==Phase.Final||phase==Phase.Auto)changeClock18=clock;
        bool runLong=scenario=="debutSettle"||scenario=="debutPitch3"||scenario=="debutMid"||scenario=="debutClose"||Failure18;
        if(gallery18){
            if(clock-seqClock18<.38f)return;
            if(scenario=="debutLegacy")Hit18(File18(2));
            else if(scenario=="debutProtectLive")Hit18(File18(1));
            else if(scenario=="debutPair")Hit18(File18(action18==0?1:0));
            return;
        }
        if(scenario=="debutPair"){
            if(page18==Page18.Title&&age>.4f&&current18==0){
                Check03(current18==0&&Fixtures18==1,"missing first slot");Hit18(TitleOld18);
            }else if(page18==Page18.Create&&age>.51f&&current18==1){
                Check03(Fixtures18==0&&data18.seq==1&&data18.N==0,"copied rookie data");
                draftName="유진";draftNumber="91";Hit18(TopBack18);
            }else if(!Story18&&phase==Phase.Title&&age>.47f){
                Check03(Fixtures18==1&&current18==0&&data18.ink.Length>0&&player.name=="지우","first slot changed");
                var b=new RookieStore18(Folder18(1)).Read();
                Check03(b!=null&&b.look.name=="유진"&&b.look.number==91,"second slot save");
                Finish03();
            }else if(page18==Page18.Title&&age>.41f&&current18==1){action18=1;Hit18(TitleOld18);}
            return;
        }
        if(!Story18){
            if(scenario=="debutLegacy"){
                Check03(!RookieLook&&profileRoot==root18&&phase==Phase.Title&&player.Valid&&book.games+book.pitchGames>0,"legacy slot selection");
                Debug.Log("KB18 LEGACY "+player.Shirt+" G="+Fixtures18);Finish03();return;
            }
            PlayDebut18(runLong);return;
        }
        if(guard18&&scenario!="debutProtect"&&scenario!="debutProtectLive"){
            Check03(false,"unexpected guard "+page18);Finish03();return;
        }
        switch(page18){
            case Page18.Rewind:
                if(!record&&age>.4f){
                    if(scenario=="debutOldNew"){
                        Check03(filmToSigning18,"legacy did not request signing");
                        age=IntroLength20;
                        Hit18(TopSkip18);EndOpening18();
                        int version=data18.seq;
                        Hit18(TopSkip18);Key18(true,false,false,false);
                        Check03(Editing18&&version==1&&data18.seq==version&&!filmToSigning18&&draft.SameArt(data18.look),"skip at last frame changed draft");
                    }else Hit18(TopSkip18);
                }
                break;
            case Page18.Title:
                if(age<(record?1.48f:.51f))break;
                if(scenario=="debutProtect"||scenario=="debutProtectLive"){
                    Check03(guard18&&store.Locked&&!HasResume,"did not protect");
                    Hit18(TitlePlay18);OpenContinuation();
                    Check03(page18==Page18.Title&&guard18&&!Save()&&!MayBegin(false)&&m==null,"damaged slot advanced");
                    if(scenario=="debutProtectLive")Hit18(TitleOld18);else Finish03();
                    break;
                }
                if(scenario=="debutLegacy"){Check03(legacy18,"legacy missing");Hit18(TitleOld18);break;}
                if(scenario=="debutOldNew")Check03(legacy18&&data18.seq==0&&!watched18,"legacy opening policy");
                if(scenario=="debutResume"||scenario=="debutResumeArm"){
                    rounds18=Fixtures18;
                    Check03(data18.seq>0,"expected saved rookie");
                    Debug.Log($"KB18 RESUME page={data18.page} tests={data18.N} club={data18.club} pin={data18.pin} signed={data18.Signed} settled={data18.settled} games={Fixtures18} resume={HasResume}");
                }
                if(scenario=="debutRecover"){
                    Check03(Fixtures18==4&&data18.settled&&pass18.HasTwin(data18)&&DealStats18.games+DealStats18.pitchGames==3,"lost settlement");
                    Finish03();break;
                }
                Hit18(TitlePlay18);break;
            case Page18.Create:
                if(scenario=="debutProtectLive"){
                    Check03(current18==1&&Fixtures18==0&&!HasResume&&!guard18&&!store.Locked&&serialPage==0&&!holdJournal&&data18.seq==1,"sibling inherited lock");
                    Finish03();break;
                }
                if(scenario=="debutOldNew"){
                    Check03(watched18&&data18.seq==1&&Fixtures18==0&&RookieLook,"missing intro or inherited score");
                    Finish03();break;
                }
                if(SceneTime18(0,.38f)){
                    draftName=Throws18?"서하":"지우";draftNumber=Throws18?"18":"27";
                    if(Throws18)Hit18(Pick18(0,1,2));else Hit18(Pick18(1,0,2));
                }
                if(SceneTime18(1,1.15f))Hit18(Pick18(2,1,2));
                if(SceneTime18(2,1.57f))Hit18(Tab18(1));
                if(SceneTime18(3,2.03f))Hit18(Pick18(0,Throws18?1:2,3));
                if(SceneTime18(4,2.43f))Hit18(Pick18(1,Throws18?1:2,4));
                if(SceneTime18(5,2.87f))Hit18(Pick18(2,4,6));
                if(SceneTime18(6,3.15f))Hit18(Tab18(2));
                if(SceneTime18(7,3.44f))Hit18(Pick18(1,Throws18?4:1,6));
                if(SceneTime18(8,4.08f))Hit18(StylePose18(Throws18?2:1));
                if(SceneTime18(9,5.52f))Hit18(Next18);
                if(age>9&&writingLook&&action18==10){
                    Debug.Log($"KB18 IME wait frame={Time.frameCount} earliest={writeAfter} real={(Time.unscaledTimeAsDouble-submitAfter)*1000:F2}ms focus={inputFocus}");action18++;
                }
                // Batch-mode game time advances faster than the native IME commit period.
                if(age>9&&(!writingLook||Time.unscaledTimeAsDouble-submitAfter>1.5)){
                    Check03(false,"registration failed "+lockerError+" "+warning18+" ime="+writingLook+" focus="+inputFocus);Finish03();
                }
                break;
            case Page18.Pass:
                if(age>.36f){
                    Check03(data18.look.Equals(player)&&data18.region==1&&data18.female==Throws18&&data18.left!=Throws18&&
                        player.name==(Throws18?"서하":"지우")&&player.number==(Throws18?18:27),"customization lost");
                    if(age>(record?1.43f:.52f))Hit18(Next18);
                }break;
            case Page18.Brief:if(age>(record?2.46f:.62f))Hit18(Next18);break;
            case Page18.KickLesson:case Page18.PitchLesson:case Page18.Test:
                if(page18==Page18.Test){
                    if(scenario=="debutFifth"&&data18.N==5){
                        Interrupt18();Check03(page18==Page18.Report&&data18.results.Length==5&&data18.page==Page18.Report,"fifth interruption");
                        break;
                    }
                    if(scenario=="debutClash"&&data18.N==2){ContestSlot18();break;}
                    if(scenario=="debutHold3"&&data18.N==3){Check03(data18.seq>3&&data18.page==Page18.Test,"third ball");Finish03();break;}
                    if(scenario=="debutLow"){
                        if(drill18.beat==Beat18.Ready&&drill18.age>.36f)KeyDrill18(false,true);
                        else if(drill18.beat==Beat18.Review&&drill18.age>.4f)KeyDrill18(false,true);
                        break;
                    }
                }
                if(!record&&!drill18.exam&&age>.42f){Hit18(Skip18);break;}
                DemoDrill18();break;
            case Page18.Choose:
                if(SceneTime18(0,.7f))Hit18(Role18(Throws18?1:0));
                if(SceneTime18(1,1.37f))Hit18(Next18);
                break;
            case Page18.Report:
                if(SceneTime18(0,.45f)){
                    for(int home=0;home<8;home++){
                        int mask=1<<home;
                        for(int day=0;day<7;day++){
                            int rival=RookieClubs.Opponent(home,day);
                            Check03((mask&(1<<rival))==0&&RookieClubs.Opponent(rival,day)==home,"bad fixture "+home+"/"+day);
                            mask|=1<<rival;
                        }
                        Check03(mask==255,"duplicate fixture "+home);
                    }
                    Check03(data18.N==5&&Fixtures18==0&&book.revision==0&&!HasResume&&!data18.Signed&&data18.arm==Throws18,"test changed official ledger");
                    if(scenario=="debutLow")Check03(data18.Score==0,"no-input test got points");
                    var recovered=new RookieStore18(profileRoot).Read();
                    Check03(recovered!=null&&recovered.Score==data18.Score&&recovered.N==5,"test checkpoint");
                    Debug.Log($"KB18 MARKS {data18.Score} {data18.Grade} peak={data18.Talent} tests={data18.N}");
                }
                if(age>(record?2.35f:.74f))Hit18(Next18);break;
            case Page18.Draft:if(age>(record?3.16f:.48f))Hit18(TopSkip18);break;
            case Page18.Market:
                if(SceneTime18(0,.52f))Hit18(TopSkip18);
                if(SceneTime18(1,1.05f))RowClick18(Throws18?4:2,true);
                if(SceneTime18(2,1.98f))RowClick18(Throws18?6:5);
                break;
            case Page18.Offer:
                if(SceneTime18(0,.67f)){
                    Check03(data18.pin>=0&&data18.club>=0&&data18.pin!=data18.club,"compare pair");
                    Hit18(Option18(2));
                }
                if(SceneTime18(1,1.43f))Hit18(Option18(Throws18?0:1));
                if(SceneTime18(2,2.36f))Hit18(Next18);break;
            case Page18.Signature:
                if(action18==0&&age>.42f){
                    action18=1;Hit18(Next18);Check03(page18==Page18.Signature&&!data18.Signed,"blank accepted");
                    warning18="";warnTill18=0;
                }
                if(age<.73f)break;
                if(scenario=="debutHoldSignature"&&age>1.12f){Check03(ink18.Count>0&&!data18.Signed,"partial signature");Finish03();break;}
                if(age<1.75f){
                    float t=Clamp01((age-.73f)/.93f);
                    var p=new Vector2(114+300*t+19*Sin(33*t),676-32*Sin(t*31)-19*t-23*Sin(10*t));
                    Touch(p,action18==1?0:1);action18=2;
                }else if(action18==2){Touch(new Vector2(423,636),2);action18=3;}
                if(scenario=="debutBack"&&action18==3&&age>2.06f&&!strokeBack18){
                    Check03(EnoughInk18(),"no signature");
                    Hit18(Wipe18);Hit18(Next18);Check03(!EnoughInk18()&&!data18.Signed,"wiped signature accepted");
                    strokeBack18=true;Hit18(TopBack18);
                    Check03(page18==Page18.Offer&&data18.club==5&&data18.pin==2&&!data18.Signed,"back lost comparison or signed");
                    break;
                }
                if(action18==3&&age>2.28f){Hit18(Next18);action18=4;}
                if(age>4){Check03(false,"sign failed "+warning18);Finish03();}
                break;
            case Page18.Welcome:
                if(SceneTime18(0,.33f)){
                    commit18=data18.seq;NewSign18();
                    Check03(data18.Signed&&data18.seq==commit18&&data18.ink.Length>1&&data18.bonus>0,"contract lost or signed twice");
                    if(scenario=="debutHoldWelcome"){Finish03();break;}
                }
                if(age>(record?1.98f:.72f))Hit18(Next18);break;
            case Page18.Meeting:
                if(SceneTime18(0,.82f))Hit18(Meeting18(!data18.arm?3:scenario=="debutClose"?2:scenario=="debutMid"?1:0));
                if(SceneTime18(1,1.96f)){
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
                    if(scenario=="debutStore21"){CheckRegister21();break;}
#endif
                    Hit18(Next18);
                }
                break;
            case Page18.Locker:
                if(SceneTime18(0,.44f))Check03(selectedDuty==(Match.Role)data18.duty&&selectedSlot==data18.slot&&FirstDeal18,"role not set");
                if(age>(record?2.2f:.71f))Hit18(Next18);break;
            case Page18.Tunnel:if(!record&&age>.5f)Hit18(TopSkip18);break;
            case Page18.Lineup:
                if(age>(record?2.03f:.52f)){
                    if(scenario=="debutPreflight"){
                        store.SessionOnly();Hit18(Next18);
                        Check03(guard18&&page18==Page18.Lineup&&data18.page==Page18.Lineup&&Fixtures18==0&&!HasResume&&m==null,"preflight advanced");
                        Finish03();break;
                    }
                    if(scenario=="debutNoKick"){
                        Check03(Change18(Page18.Career,false)&&!HasResume,"missing pregame checkpoint");Finish03();break;
                    }
                    Hit18(Next18);
                    bool starter=data18.arm&&data18.duty==(int)Match.Role.Starter;
                    bool expected=starter?phase==Phase.Ready&&m!=null&&m.MyPitch&&m.Inning==1&&m.Pitches==0:phase==Phase.Auto;
                    Check03(expected&&m!=null&&m.Assignment==selectedDuty&&pitchMode==data18.arm&&!practice&&!derby&&!clutch,"debut wrong phase or role");
                }break;
            case Page18.Ledger:
                if(statement18){
                    if(age<(record?2.04f:.53f))break;
                    Check03(DealStats18.games+DealStats18.pitchGames==reviewed18&&book.revision==priorRevision18,"contract panel advanced");
                    Hit18(reviewed18%2==0?TopBack18:Next18);
                    Check03(!Story18&&phase==Phase.Final&&awarded&&m.Done&&book.revision==priorRevision18&&book.xp==priorXp18,"result lost on back");
                    Debug.Log($"KB18 STATEMENT returned={reviewed18} revision={book.revision} xp={book.xp}");
                    break;
                }
                if(age>(record?2.23f:.84f)){
                    Check03(DealStats18.games+DealStats18.pitchGames==Min(3,Fixtures18),"paid for fourth game");
                    if(!runLong||Fixtures18>=4){
                        Debug.Log($"KB18 FINISH signature={data18.ink.Length} club={Club18} role={data18.duty} slot={data18.slot} games={Fixtures18} paid={data18.Proposal(Club18).Earned(data18.ChosenRole,DealStats18)}");
                        Finish03();
                    }else Hit18(Next18);
                }break;
        }
    }
    void PlayDebut18(bool runLong){
        if(paused){TogglePause();return;}
        if(Failure18&&!injected18&&Fixtures18==2&&phase==Phase.Ready){
            store.QABeforeSwap=BreakPromotion18;injected18=true;
        }
        if(phase==Phase.Title){
            if(age<(record?1.38f:.46f))return;
            if(HasResume){Tap(270,Bottom-206);return;}
            if(finishing18){finishing18=false;Tap(118,topPad+50);return;}
            if(runLong||Fixtures18<1){Hit18(RWStart);return;}
            Tap(118,topPad+50);return;
        }
        if(phase==Phase.Auto){if(age>(record?1.58f:.46f))Tap(174,Bottom-81);return;}
        if(phase==Phase.Ready&&offerCall){if(age>.79f)Tap(210,callY);return;}
        if(phase==Phase.Ready){
            if(!seenFirst18){
                Check03(AwayClub18==RookieClubs.Opponent(Club18,rounds18),"wrong opponent");
                seenFirst18=true;Check03(data18.arm==m.MyPitch&&data18.arm!=m.MyBat&&
                    (data18.arm?m.Inning==(data18.duty==1?1:data18.duty==2?6:9):m.Order==data18.slot),"first playable turn");
                Debug.Log($"KB18 FIRST inning={m.Inning} order={m.Order} role={m.Assignment}");
                if(scenario=="debutHoldRound"||scenario=="debutHoldArm"){RememberBoard();Finish03();return;}
            }
            if(!pitchMode){if(age>(record?.83f:.37f))Tap(142,readyY+91);return;}
            if(!beganToss&&age>(record?.58f:.29f)){beganToss=true;armStarted=clock;Touch(new Vector2(270,Bottom-145),0);}
            else if(beganToss){
                float v=Clamp01((clock-armStarted)/(.173f+.04f*(served%3)));
                float x=served%3==0?-50*v:served%3==1?51*v:95*v*v*v-80*v;
                Touch(new Vector2(270+x,Bottom-145-208*v),v<1?1:2);
                if(v>=1){beganToss=false;served++;}
            }
        }else if(phase==Phase.Roll&&!pitchMode&&!gesture&&age<=.106f&&!outside){
            int i=m.PA%4;
            Stroke(i==0?14:i==1?-64:i==2?75:0,i==0?228:i==1?108:187,i==0?-.012f:i==1?.025f:.049f);
        }else if(phase==Phase.Recap&&age>(record?1.21f:.43f))Tap(266,Bottom-87);
        else if(phase==Phase.Final&&age>(record?2.52f:.65f)){
            if(Failure18&&Fixtures18==3){Check03(injected18,"missing injection");CheckPromotion18();return;}
            if(ResultContract18&&reviewed18!=Fixtures18){
                Check03(!AwardRow.Overlaps(Earnings18)&&!ResultTrain.Overlaps(Earnings18),"result tap collision");
                reviewed18=Fixtures18;priorRevision18=book.revision;priorXp18=book.xp;
                Hit18(Earnings18);
                Check03(statement18&&page18==Page18.Ledger,"open result details");return;
            }
            int before=book.revision;int n=Fixtures18;Settle(false);
            Check03(m.Done&&m.Inning==9&&before==book.revision&&awarded&&!pendingSave&&m.Assignment==selectedDuty&&
                n==rounds18+1&&(pitchMode?m.Retired==(selectedDuty==Match.Role.Starter?6:3)&&book.games==0:m.PA>0&&book.pitchGames==0),"unfinished game "+n);
            Check03(AwayClub18==RookieClubs.Opponent(Club18,n-1),"final switched club");
            if(n==3){
                Check03(data18.settled&&pass18.HasTwin(data18),"missing twin");lockedTerms18=data18.finalStats;
            }
            if(n==4)Check03(data18.settled&&lockedTerms18==data18.finalStats,"settlement recomputed");
            Debug.Log($"KB18 GAME #{n} PA={m.PA} inning={m.Inning} retired={m.Retired} score={m.Ours}-{m.Theirs} revision={book.revision}");
            rounds18++;seenFirst18=false;finishing18=true;Hit18(ResultHome);
        }
    }
}
}
#endif
