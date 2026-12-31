using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // The journal has its own two generations. It never spends a training
    // point and it never participates in choosing the newest career record.
    [Serializable] sealed class Ticket {
        public int generation,format,revision,staffGames,starts,seat,initial,rolls,marker;
        public Match.Role duty;
        public string tag,tape,brief;
        public bool abandoned,goal,fastBall,charged;
        public string ledger,seriesTag;
        public int round,perk;
        public PerkLog uses;
        public bool SeriesEntry=>round>0;
        bool SameCard(RecordBook b){
            var c=b.series;
            if(!c.Exists)return format==1&&string.IsNullOrEmpty(ledger)&&!SeriesEntry&&perk==0&&string.IsNullOrEmpty(seriesTag);
            if(format!=2||ledger!=c.edition||!SeriesLine.Key(ledger)||c.seriesId!=seriesTag)return false;
            if(round==0)return perk==0&&uses.Valid(0);
            if(round<1||round>3||c.Complete||c.played+1!=round||duty!=c.duty||seat!=c.slot||perk!=c.choice)return false;
            if(round==3&&(perk==0||duty==Match.Role.Kicker&&(int)decision!=perk))return false;
            return uses.Valid(perk);
        }
        public int focus,played,direction,formation,maximum,velocity,chain;
        public Call decision;
        public Battery battery;
        public int[] on;
        public float longest;
        public LastChance replay;
        public DriveSample shot;
        public bool ValidFor(RecordBook b){
            if(!SameCard(b)||generation<=0||generation>=int.MaxValue||marker!=56137||
                starts!=b.games||staffGames!=b.pitchGames||revision!=b.revision||
                string.IsNullOrEmpty(tag)||tag.Length!=32||tag==b.sealedGame||!Guid.TryParseExact(tag,"N",out _))return false;
            if(abandoned)return true;
            if(rolls<0||rolls>65536||on==null||on.Length!=3||focus<0||focus>3||
                direction< -1||direction>1||formation< -1||formation>1||(uint)decision>2||maximum<0||maximum>80||
                longest<0||longest>148||(float.IsNaN(longest)||float.IsInfinity(longest))||brief==null||brief.Length>400)return false;
            for(int i=0;i<3;i++)if((uint)on[i]>9)return false;
            return true;
        }
        public Match Recreate(RecordBook b){
            if(!ValidFor(b)||abandoned)return null;
            Match a=Match.Replay(initial,duty,seat,tape);
            if(a==null)return null;
            if(a.OnStaff){
                if(a.Pitches!=rolls||rolls!=battery.count||battery.repeat<0||battery.repeat>4||
                   (float.IsNaN(battery.expected)||float.IsInfinity(battery.expected))||battery.expected<0||battery.expected>80)return null;
                int mask=0;
                for(int j=0;j<3;j++)if(on[j]>0)mask|=1<<j;
                if(a.MyPitch&&mask!=a.Bases)return null;
            }else if(rolls<a.PA||rolls>tape.Length)return null;
            return a;
        }
    }
    [Serializable] sealed class LivePage{public int version;public string payload,seal;}
    Ticket pendingRound,unwrittenFinal;
    bool lostCheckpoint;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
    Action QAJournalSwap;
#endif
    Match pausedMatch;
    bool confirmLoss,holdJournal;
    int serialPage,lastSide=-1;
    int lastWrittenTurn=-1;
    string journalDir=>Path.Combine(profileRoot,"Running05");
    string SlotName(int index)=>Path.Combine(journalDir,index==0?"field0.json":"field1.json");
    bool HasResume=>pendingRound!=null&&pausedMatch!=null;
    bool FreeRound=>!practice&&!protect&&!bullpen&&!clutch&&!derby&&!revisiting;
    bool CanJournal=>FreeRound&&!pendingSave&&m!=null&&!awarded&&!store.Locked&&!holdJournal&&!string.IsNullOrEmpty(gameTag)&&m.Tape!=null;
    static bool MediaError(Exception e)=>e is ArgumentException||Unavailable(e);
    static bool Unavailable(Exception e)=>e is IOException||e is UnauthorizedAccessException||
        e is NotSupportedException||e is System.Security.SecurityException||e is InvalidOperationException;
    Ticket ReadTicket(int side){
        string file=SlotName(side);
        string data=File.ReadAllText(file);
        if(data.Length>180000)return null;
        var env=JsonUtility.FromJson<LivePage>(data);
        if(env!=null&&env.version>2){holdJournal=true;return null;}
        if(env==null||env.version<1||string.IsNullOrEmpty(env.payload)||env.seal!=Hash128.Compute(env.payload).ToString())return null;
        var row=JsonUtility.FromJson<Ticket>(env.payload);
        if(row!=null&&row.format>2){holdJournal=true;return null;}
        if(row==null||row.format!=env.version||row.format==2&&
           (env.payload.IndexOf("\"uses\":"+JsonUtility.ToJson(row.uses),StringComparison.Ordinal)<0||!env.payload.Contains("\"round\":")||!env.payload.Contains("\"perk\":")))return null;
        return row;
    }
    void FindRound(){
        pendingRound=null;pausedMatch=null;confirmLoss=false;
        Ticket winner=null;
        bool unavailable=false,broken=false,readable=false;
        for(int i=0;i<2;i++){
            try{
                var trial=ReadTicket(i);
                if(trial==null){broken=true;continue;}
                readable=true;
                if(!trial.ValidFor(book))continue;
                var replay=trial.Recreate(book);
                if(replay==null&&!trial.abandoned)continue;
                if(winner!=null&&winner.generation>=trial.generation)continue;
                winner=trial;lastSide=i;pausedMatch=replay;
                serialPage=Max(serialPage,winner.generation);
            }catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
            catch(Exception e) when(e is ArgumentException||e is OverflowException||
                e is FormatException||e is InvalidDataException){broken=true;}
            catch(Exception e) when(Unavailable(e)){unavailable=true;}
        }
        if(unavailable||broken&&!readable){
            holdJournal=true;store.SessionOnly();
            Notice("이전 경기를 읽을 수 없어 원본을 보호했어요",6);
        }else if(holdJournal){store.SessionOnly();Notice("더 최근 버전의 경기 보호 중  ·  저장은 잠겼어요",6);}
        if(winner==null||winner.abandoned||holdJournal||store.Locked){pausedMatch=null;return;}
        pendingRound=winner;
        if(winner.SeriesEntry)HoldQuickDuty();
        selectedDuty=winner.duty;selectedSlot=winner.seat;
        if(qa)Debug.Log($"KB06 FOUND {winner.duty} gen={serialPage} inning={pausedMatch.Inning} count={pausedMatch.Pitches} done={pausedMatch.Done}");
    }
    // A scanner can briefly lock a verified .next file on Windows. Keep the
    // last good slot intact and retry only the atomic promotion. Never remove
    // the destination to force a write through a lock.
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    internal static int PromoteJournal(string staged,string dest,string payload,Action<int> fault=null,Action onRetry=null){
        for(int n=0;;n++){
            try{
                fault?.Invoke(n);
                if(File.Exists(dest))File.Replace(staged,dest,null);
                else File.Move(staged,dest);
                return n;
            }catch(IOException){
                if(!File.Exists(staged)){
                    // A provider may have completed the rename before reporting
                    // an error. Only read the destination from now on. Never
                    // re-apply a move, and share the original retry budget.
                    for(;;){
                        try{
                            if(File.ReadAllText(dest)==payload)return n;
                            break;
                        }catch(IOException e) when(n<3&&((e.HResult&65535)==32||(e.HResult&65535)==33)){
                            onRetry?.Invoke();
                            System.Threading.Thread.Sleep(3<<n++);
                        }
                    }
                    throw;
                }
                if(n>=3)throw;
                onRetry?.Invoke();
                System.Threading.Thread.Sleep(3<<n);
            }
        }
    }
#endif
    bool StoreTicket(Ticket entry){
        if(holdJournal||store.Locked||serialPage>=int.MaxValue-2)return false;
        int side=lastSide==0?1:0;
        entry.generation=serialPage+1;
        try{
            Directory.CreateDirectory(journalDir);
            string payload=JsonUtility.ToJson(entry);
            var env=new LivePage{version=entry.format,payload=payload,seal=Hash128.Compute(payload).ToString()};
            var data=JsonUtility.ToJson(env);
            string file=SlotName(side);
            string next=file+".next";
            byte[] buffer=System.Text.Encoding.UTF8.GetBytes(data);
            using(var w=new FileStream(next,FileMode.Create,FileAccess.Write,FileShare.None)){
                w.Write(buffer,0,buffer.Length);
#if UNITY_WEBGL && !UNITY_EDITOR
                w.Flush();
#else
                w.Flush(true);
#endif
            }
            if(File.ReadAllText(next)!=data)throw new IOException("journal verification");
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
            QAJournalSwap?.Invoke();
#endif
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            int retries=PromoteJournal(next,file,data);
            if(qa&&retries>0)Debug.Log("KB12 journal promotion recovered after "+retries);
#else
            // The inactive page can be replaced on filesystems without
            // File.Replace. Always leave the previously active one intact.
            if(File.Exists(file))File.Delete(file);
            File.Move(next,file);
#endif
            serialPage=entry.generation;lastSide=side;return true;
        }catch(Exception e) when(MediaError(e)){
            Notice(entry.abandoned?"경기 포기를 기록하지 못했어요":CheckpointWarning,3.1f);
            if(qa)Debug.Log("KB06 journal I/O "+e.GetType().Name+" code="+e.HResult+" "+e.Message);
            return false;
        }
    }
    const string CheckpointWarning="최근 판정이 아직 저장되지 않았어요";
    void StartJournal(){
        OpeningMoney18();
        pendingRound=null;pausedMatch=null;confirmLoss=false;
        lastWrittenTurn=-1;
        if(FreeRound&&!string.IsNullOrEmpty(gameTag)){
            m.StartJournal();lostCheckpoint=false;unwrittenFinal=null;
            if(holdJournal||store.Locked)Notice("저장 보호 중   ·   이어하기를 사용할 수 없어요",4.3f);
            else Bookmark();
        }
    }
    // Only auto play can advance a settled result between two normal
    // checkpoints. Do not snapshot a ball in flight: its release, stamina and
    // provisional maximum are not final until an umpire decision is made.
    void RememberBoard(){
        if(phase==Phase.Auto&&m!=null&&!m.Done)Bookmark();
    }
    void Bookmark(bool force=false){
        if(!CanJournal)return;
        var tape=m.Tape;
        if(!force&&lastWrittenTurn==tape.Length)return;
        Ticket row=new Ticket{
            format=book.series.Exists?2:1,ledger=book.series.edition,seriesTag=book.series.seriesId,
            round=seriesGame?book.series.played+1:0,perk=seriesGame?book.series.choice:0,uses=seriesGame?seriesLog:default,
            revision=book.revision,staffGames=book.pitchGames,starts=book.games,seat=selectedSlot,
            initial=seed,tag=gameTag,duty=m.Assignment,tape=tape,brief=summary,rolls=pitchNo,marker=56137,
            focus=spirit,played=seasonBits,direction=lastDirection,formation=shift,maximum=maxPitch,
            velocity=topSpeed,chain=streakK,decision=playCall,goal=planComplete,fastBall=focused,
            charged=usedFocus,battery=history,on=TicketRunners21(),longest=best,replay=chance,shot=example
        };
        if(StoreTicket(row)){
            lastWrittenTurn=tape.Length;lostCheckpoint=false;
            if(m.Done)unwrittenFinal=null;
        }else{
            lostCheckpoint=true;
            // The frozen ticket must refer to the pre-payment book. Never
            // recreate a failed final write using the already awarded book.
            if(m.Done)unwrittenFinal=row;
        }
    }
    void RetryFinalCheckpoint(){
        if(unwrittenFinal==null||store.Locked||holdJournal)return;
        if(StoreTicket(unwrittenFinal)){lostCheckpoint=false;unwrittenFinal=null;}
    }
    string PauseCheckpoint(){
        if(derby)return !driveFinish?"다섯 공을 마쳐야 기록이 남아요":
            pendingSave?"도전 기록 저장 대기 중":store.Locked?"이번 실행에서만 기록이 남아요":"다섯 공 기록을 저장했어요";
        if(revisiting)return "복기에서는 점수와 보상이 바뀌지 않아요";
        if(practice)return "연습은 경기 기록에 반영되지 않아요";
        if(!CanJournal)return "첫 화면으로 가면 진행 중인 경기는 끝납니다";
        if(lostCheckpoint)return lastWrittenTurn<0?"저장 실패   ·   지금 나가면 이어할 수 없어요":"저장 실패   ·   마지막 저장 지점부터 이어집니다";
        return "마지막 판정까지 저장했어요";
    }
    void OpenContinuation(){
        if(BlockWrites18||!HasResume||!pendingRound.ValidFor(book))return;
        var r=pendingRound;
        seriesGame=r.SeriesEntry;seriesLog=r.uses;OpeningMoney18();
        gameTag=r.tag;seed=r.initial;selectedSlot=r.seat;selectedDuty=r.duty;
        m=pausedMatch;pitchMode=m.OnStaff;
        pausedMatch=null;pendingRound=null;confirmLoss=false;
        practice=derby=drivePlayed=driveWon=revisiting=protect=bullpen=paused=false;
        awarded=recordBest=firstClear=clutchPass=justMet=assistSpent=false;
        challenge=gain=earned=newTitles=0;oldLevel=level;last=recent="";
        summary=r.brief;pitchNo=r.rolls;spirit=r.focus;seasonBits=r.played;
        lastDirection=r.direction;shift=r.formation;topSpeed=r.velocity;maxPitch=r.maximum;
        streakK=r.chain;history=r.battery;trial=pitchMode?history.count:0;
        playCall=r.decision;planComplete=r.goal;
        best=r.longest;chance=r.replay;example=r.shot;candidate=default;shownRevision=-1;
        lastWrittenTurn=r.tape.Length;lostCheckpoint=false;unwrittenFinal=null;kick=default;runnerScored=false;hook=0;
        Go(Phase.Auto);autoTimer=.15f;
        if(m.Done)Finish();
        else if(m.MyPitch)OnMound();
        else if(m.MyBat){
            Ready();
            if(m.Balls>0||m.Strikes>0){
                shift=r.formation;focused=r.fastBall;usedFocus=r.charged;
            }
        }
        if(qa)Debug.Log($"KB06 RESUMED {selectedDuty} gen={serialPage} inning={m.Inning} count={m.Pitches} done={m.Done}");
        FX(0);
    }
    void AbandonRound(){
        if(!HasResume)return;
        var r=pendingRound;
        r.abandoned=true;
        if(!StoreTicket(r)){r.abandoned=false;confirmLoss=false;return;}
        // Duplicate the tombstone. If the second slot fails, rotate only the
        // ledger revision. This also invalidates the stale, playable sibling.
        if(!StoreTicket(r)){
            if(Save())Notice("경기를 포기했어요   ·   선수 기록은 유지돼요",3);
            else Notice("포기 기록은 한 곳에만 남았어요   ·   저장 공간 확인",5);
        }
        pendingRound=null;pausedMatch=null;confirmLoss=false;gameTag="";ReleaseFixture();FX(0);
    }
    float dropReadyAt;
    bool canDropPress;
    void ContinueTap(Vector2 p,Vector2 down){
        // A second tap at the same position must never erase a game. Both
        // points must be inside the face of the same button, not its row.
        bool Inside(float x,float y,float w,float h){
            bool Hit(Vector2 spot){
                float u=Max(0,Abs(spot.x-x)-w*.5f+20);
                float v=Max(0,Abs(spot.y-y)-h*.5f+20);
                return u*u+v*v<=400;
            }
            return Hit(p)&&Hit(down);
        }
        if(confirmLoss){
            if(Inside(146,Bottom-206,207,84)){confirmLoss=false;FX(0);}
            else if(!pausedMatch.Done&&canDropPress&&Inside(391,Bottom-206,207,84))AbandonRound();
            return;
        }
        if(Tapped(LobbyFace(LobbyItem.Player),p)){if(RookieLook)EditProfile18();else EnterSigning(false);return;}
        if(Inside(270,Bottom-206,449,86))OpenContinuation();
        else if(!pausedMatch.Done&&Inside(270,Bottom-91,362,82)){
            confirmLoss=true;dropReadyAt=clock+.34f;canDropPress=false;FX(0);
        }
    }
    void ResumePanel(float row){
        var a=pausedMatch;
        if(confirmLoss){
            Text("이번 경기를 포기할까요?",270,row+1,25,Ink);
            Text(pendingRound.SeriesEntry?"3연전은 이번 경기 시작 전으로 돌아가요":"이 경기에서 쌓은 기록은 사라져요",270,row+41,19,MutedInk);
            SummerButton(146,Bottom-206,207,84,"계속 보관",1);
            SummerButton(391,Bottom-206,207,84,"포기 확정",0);
            if(clock<dropReadyAt)Tape(391,Bottom-206,211,87,A(Ink,.28f));
            Text("이전 경기와 선수 수첩은 유지돼요",270,Bottom-91,20,MutedInk);
            return;
        }
        Center("Mint",59,row+9,44,40);
        Text(Position(pendingRound.duty,pendingRound.seat),106,row+8,23,Pine,-1);
        Text(a.Done?"경기 종료":a.Inning+"회"+(a.Top?"초":"말"),300,row+8,21,MutedInk);
        Text(a.Ours+"  대  "+a.Theirs,479,row+7,24,Ink,1);
        SummerButton(270,Bottom-206,449,86,a.Done?"경기 결과 확인":pendingRound.SeriesEntry?pendingRound.round+"차전 이어하기":"경기 이어하기",1);
        if(!a.Done)SummerButton(270,Bottom-91,362,82,"경기 포기",0);
    }
}
}
