using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
    // Two complete generations in their own namespace. No path to PlayerPrefs in QA.
    [Serializable] public sealed partial class RecordBook {
        public int version,revision,xp,games,hits,homers,rbis,longest,cleared,badges,equipped,force,touch;
        // Optional extension. An untouched v1 profile has zero rounds.
        public int driveRounds;
        // Batting, pitching, and practice have separate counters. The final
        // game id is committed in the same generation as the earned credit.
        public int pitchGames,outsPitched,strikeouts,walksIssued,hitsAllowed,runsAllowed,careerPitches;
        public string sealedGame;
        public int armHonours,armWorn;
        public bool KnowsPitch(int id)=>id==0||id>=1&&id<=3&&(armHonours&(1<<(id-1)))!=0;
        public void AwardArm(Match a){
            if(a.Ks>0)armHonours|=1;
            if(a.PeakStreak>=2)armHonours|=2;
            if(a.CleanFrames>0)armHonours|=4;
        }
        internal int Format=>series.Exists?4:pitchGames>0||!string.IsNullOrEmpty(sealedGame)?3:driveRounds>0?2:1;
        internal bool PitchValid(){
            if(armHonours<0||armHonours>7||!KnowsPitch(armWorn)||pitchGames==0&&armHonours!=0)return false;
            if((armHonours&1)!=(strikeouts>0?1:0)||(armHonours&2)!=0&&strikeouts<2)return false;
            if(pitchGames<0||pitchGames>1000000||strikeouts<0||strikeouts>outsPitched||walksIssued<0||
               hitsAllowed<0||runsAllowed<0||runsAllowed>(long)hitsAllowed+walksIssued||careerPitches<0)return false;
            if(pitchGames<1)return outsPitched==0&&walksIssued==0&&hitsAllowed==0&&careerPitches==0;
            return outsPitched%3==0&&outsPitched>=3*pitchGames&&outsPitched<=6*pitchGames&&
                careerPitches>=(long)outsPitched+hitsAllowed+4L*walksIssued+2L*strikeouts;
        }
        public int[] driveBest;
        public SeriesCard series;
        internal RecordBook Draft(){
            var row=(RecordBook)MemberwiseClone();
            if(driveBest!=null)row.driveBest=(int[])driveBest.Clone();
            return row;
        }
        public bool Opener=>FiveBalls.Homers(driveBest)>=FiveBalls.Medal;
        public bool quiet,noHaptics,fast;
        public int Bank=>Min(12,pitchGames+games+(cleared&1)+((cleared>>1)&1)+((cleared>>2)&1))-force-touch;
        public int Level=>Min(10,1+xp/100);
        public bool Owns(int id)=>id==0||id>=1&&id<=4&&(badges&(1<<(id-1)))!=0;
        public float AddedMetres(bool scoring)=>force*1.25f+(equipped==4||equipped==3&&scoring?ReachPerk(equipped):0);
        public float AddedTime(bool shortKick)=>.001f*(touch*4+(equipped==1||equipped==2&&shortKick?ContactPerk(equipped):0));
        public static RecordBook Start(int league=0,int total=0)=>new RecordBook{version=1,games=Clamp(league,0,1000000),xp=Clamp(total,0,100000000)};
        public bool Valid() => version==1&&series.Valid(games,pitchGames)&&PitchValid()&&FiveBalls.Valid(driveRounds,driveBest)&&revision>=0&&revision<1000000000&&games>=0&&games<=1000000&&xp>=0&&xp<=300000000
            &&hits>=0&&hits<=games*200&&homers>=0&&homers<=hits&&rbis>=0&&rbis<=games*800
            &&longest>=0&&longest<=1400&&cleared>=0&&cleared<=7&&badges>=0&&badges<16&&Owns(equipped)
            &&force>=0&&force<=6&&touch>=0&&touch<=6&&Bank>=0;
        public bool Train(bool power){
            if(Bank<=0||(power?force:touch)>=6)return false;
            if(power)force++;else touch++;
            return true;
        }
        public const int RbiTarget=8, HomeRunTarget=5;
        public void CreditTitles(bool gotHit,bool placed){
            if(gotHit)badges|=1;
            if(placed)badges|=2;
            // Advanced awards read only the nine-inning career totals.
            if(rbis>=RbiTarget)badges|=4;
            if(homers>=HomeRunTarget)badges|=8;
        }
        public bool SetBadge(int id){
            if(!Owns(id))return false;
            equipped=id;return true;
        }
    }

    public sealed class BookStore {
        [Serializable] sealed class Envelope { public int format; public string data,check; }
        readonly string root;
        int newest=-1;
        // Keep both physical generations as observed, including a corrupt
        // fallback. That allows genuine recovery without trusting a stale
        // copy when an older build (or a second reader) saved in between.
        readonly string[] observed=new string[2];
        bool NoExternalWrite(){
            for(int n=0;n<2;n++){
                string actual=null;
                try{actual=File.ReadAllText(Page(n));}catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
                if(actual!=observed[n]){
                    Locked=true;Conflict=true;
                    Debug.LogWarning("Career changed in another session. Save retained.");
                    return false;
                }
            }
            return true;
        }
        public bool Conflict{get;private set;}
        // An older 0.3 reader treats an unknown envelope as read-only.
        // Raise format only when new records would be lost on downgrade.
        internal const int Current=4;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        internal Action QABeforeSwap;
#endif
        public bool Retryable{get;private set;}
        public bool Locked{get;private set;}
        public bool Recovered{get;private set;}
        internal void SessionOnly(){Locked=true;Retryable=false;}
        public BookStore(string dir){root=dir;}
        string Page(int i)=>Path.Combine(root,i==0?"wings0.json":"wings1.json");
        public RecordBook Read(){
            RecordBook best=null;
            newest=-1;
            observed[0]=observed[1]=null;
            bool bad=false;
            for(int i=0;i<2;i++){
                try{
                    string f=Page(i);
                    observed[i]=File.ReadAllText(f);
                    var shell=JsonUtility.FromJson<Envelope>(observed[i]);
                    // A future writer may use different integrity fields. Never replace it.
                    if(shell!=null&&shell.format>Current){Locked=true;continue;}
                    if(shell==null||shell.format<1||string.IsNullOrEmpty(shell.data)||Hash128.Compute(shell.data).ToString()!=shell.check){bad=true;continue;}
                    var row=JsonUtility.FromJson<RecordBook>(shell.data);
                    if(row!=null&&row.version>1){Locked=true;continue;}
                    if(row==null||!row.Valid()||shell.format!=row.Format||shell.format>=3&&!HasFullLedger(shell.data)||
                       shell.format==4&&!MatchesSeries(shell.data,row.series)){bad=true;continue;}
                    if(best==null||row.revision>best.revision){best=row;newest=i;}
                }catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
                catch(Exception ex) when(ex is ArgumentException||ex is FormatException||
                    ex is InvalidDataException||ex is OverflowException){bad=true;}
                catch(Exception ex) when(ex is IOException||ex is UnauthorizedAccessException||ex is NotSupportedException||
                    ex is System.Security.SecurityException||ex is InvalidOperationException){
                    // The unreadable page may be newer than a readable fallback.
                    // Keep both pages intact until they can be opened again.
                    Locked=true;
                }
            }
            if(best==null&&bad)Locked=true;
            Recovered=bad&&best!=null;
            return best;
        }
        static readonly string[] Required={"version","cleared","longest","equipped","driveBest","pitchGames","strikeouts","outsPitched","walksIssued","hitsAllowed","runsAllowed","careerPitches","armHonours","armWorn","sealedGame","revision","games","xp","force","touch","badges","driveRounds","homers","hits","rbis"};
        // Older formats are intentionally readable. A v4 card, including
        // blank future fixtures, must contain the complete serialized value.
        // Do not silently turn a truncated result into a scoreless draw.
        static bool MatchesSeries(string data,SeriesCard series){
            return data.IndexOf("\"series\":"+JsonUtility.ToJson(series),StringComparison.Ordinal)>=0;
        }
        static bool HasFullLedger(string data){
            foreach(string key in Required)
                if(data.IndexOf("\""+key+"\":",StringComparison.Ordinal)<0)return false;
            return true;
        }
        public bool Write(RecordBook book){
            Retryable=false;
            if(Locked||book==null||!book.Valid()||book.revision>=999999999)return false;
            int slot=newest==0?1:0;
            var draft=book.Draft();
            try{
                Directory.CreateDirectory(root);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                // Serialise writers before either opens the shared staging file.
                using var writeLease=new FileStream(Path.Combine(root,"wings.write"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
#endif
                if(!NoExternalWrite())return false;
                draft.revision++;
                if(draft.series.Exists)draft.series.edition=Guid.NewGuid().ToString("N");
                string data=JsonUtility.ToJson(draft);
                var wrap=new Envelope{format=draft.Format,data=data,check=Hash128.Compute(data).ToString()};
                string file=Page(slot),tmp=file+".tmp";
                string encoded=JsonUtility.ToJson(wrap);
                byte[] bytes=System.Text.Encoding.UTF8.GetBytes(encoded);
                using(var stream=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None)){
                    stream.Write(bytes,0,bytes.Length);
#if UNITY_WEBGL && !UNITY_EDITOR
                    stream.Flush();
#else
                    stream.Flush(true);
#endif
                }
                if(File.ReadAllText(tmp)!=encoded)throw new IOException("Record check failed");
                // Never touch the newest complete generation when promoting its successor.
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
                QABeforeSwap?.Invoke();
#endif
                if(!NoExternalWrite())return false;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                if(File.Exists(file))File.Replace(tmp,file,null);
                else File.Move(tmp,file);
#else
                // Mobile and IndexedDB filesystems need not implement Replace.
                if(File.Exists(file))File.Delete(file);
                File.Move(tmp,file);
#endif
                observed[slot]=encoded;
                newest=slot;
                book.revision=draft.revision;book.series=draft.series;
                return true;
            }catch(Exception ex) when(ex is IOException||ex is ArgumentException||ex is UnauthorizedAccessException||ex is NotSupportedException||ex is System.Security.SecurityException||ex is InvalidOperationException){
                Retryable=ex is UnauthorizedAccessException||ex is IOException&&!(ex is PathTooLongException||ex is DriveNotFoundException);
                Debug.LogWarning("Could not write local game progress: "+ex.GetType().Name);
                return false;
            }
        }
    }

    public sealed partial class Game {
        RecordBook book;
        BookStore store;
        int challenge,shift,lastDirection,previousBadgeMask,earned,newTitles,seasonBits;
        bool clutch=>challenge>0;
        bool clutchPass,firstClear,awarded,recordBest;
        int seenBest;
        bool scoring=>revisiting?chance.Scoring:!practice&&m!=null&&(m.Bases&6)!=0;
        float timingHelp(bool shortShot)=>!ownTraining?0:book.AddedTime(shortShot)+(shortShot?quickTouch:0);
        float extraPower=>!ownTraining?0:book.AddedMetres(scoring)+longKick;
        string message="";
        float noticeUntil;
        Phase returnPage;
        void ReadBook(){
            string dir=Path.Combine(profileRoot,"Player02");
            store=new BookStore(dir);
            book=store.Read();hasCareer=book!=null;
            if(book==null){
                book=RecordBook.Start(Pref("games"),Pref("xp"));
                book.quiet=Pref("mute")>0;book.noHaptics=Pref("vibrate",1)==0;
            }
            if(store.Locked)Notice("저장본 보호 중 · 이번 진행은 저장되지 않아요",9);
            else if(store.Recovered)Notice("직전 저장본에서 경기를 복구했습니다",5);
            level=book.Level;points=book.xp;gameNo=book.games;
            ReadSwitches();
        }
        // Re-save the finished record without granting its award again.
        bool pendingSave;
        float nextRetry;
        void RetrySave(){
            if(!pendingSave||store==null||store.Locked)return;
            RetryFinalCheckpoint();
            if(Save())Notice("경기 기록을 저장했어요",2);
        }
        // A failed promotion still owns its two journal slots. A second
        // official match can't rotate those files until the first is paid.
        bool MayBegin(bool exhibition){
            RetrySave();
            if(!exhibition&&FirstDeal18&&Fixtures18==data18.GamesInDeal)CloseDeal18();
            if(!exhibition&&RookieLook&&(BlockWrites18||!VerifyReserve18()||FirstDeal18&&Fixtures18>=data18.GamesInDeal)){
                Notice("신인 기록을 먼저 복구해야 해요.",3);return false;
            }
            if(!exhibition&&pendingSave){
                Notice("이전 경기 저장 대기 중   ·   연습은 가능해요",3);
                return false;
            }
            return true;
        }
        bool Save(){
            if(BlockWrites18){
                Protect18();Notice("저장본을 보호하고 있어요. 게임을 다시 열어 주세요.",5);
                return false;
            }
            book.xp=points;book.games=gameNo;
            if(store.Write(book)){
                // Once this actual game has been paid and sealed on disk, the
                // previously failed final play is superseded by the career save.
                if(unwrittenFinal!=null&&message==CheckpointWarning&&
                   !string.IsNullOrEmpty(gameTag)&&book.sealedGame==gameTag)message="";
                pendingSave=false;unwrittenFinal=null;lostCheckpoint=false;
                if(RookieLook)CloseDeal18();
                return true;
            }
            // A permanent refusal means this game can continue in memory only.
            // A later train/equip action must not accidentally commit that state.
            if(!store.Retryable)store.SessionOnly();
            pendingSave&=store.Retryable;
            nextRetry=clock+6;
            Notice(store.Conflict?"다른 창의 기록을 보호했어요   ·   게임을 다시 여세요":store.Locked?"이번 실행에서만 플레이합니다   ·   저장 불가":
                unwrittenFinal!=null?"결과 미저장   ·   종료하면 이전 판정부터 이어져요":"저장 대기 중   ·   잠시 후 다시 시도합니다",5);
            return false;
        }
        bool pageNotice;
        void Notice(string text,float duration=1.5f,bool local=false){message=text;noticeUntil=clock+duration;pageNotice=local;}
        void Settle(bool special){
            if(awarded||practice||protect||bullpen||revisiting||derby||!m.Done)return;
            if(m.OnStaff){
                if(special||clutch)return;
                if(book.pitchGames>=1000000){awarded=true;Notice("등판 기록 한도에 도달했어요",5);return;}
            }
            if(!special&&!string.IsNullOrEmpty(gameTag)&&book.sealedGame==gameTag){awarded=true;return;}
            if(!special){
                Bookmark();
                if(!RegisterFixture())return;
            }
            if(!special&&!string.IsNullOrEmpty(gameTag))book.sealedGame=gameTag;
            if(m.OnStaff){SettleStaff();return;}
            awarded=true;previousBadgeMask=book.badges;
            int before=book.Bank;
            if(special){
                clutchPass=m.Away>m.Home;
                firstClear=clutchPass&&(book.cleared&(1<<(challenge-1)))==0;
                if(clutchPass)book.cleared|=1<<(challenge-1);
            }else{
                gain=new MatchCredit(m,planReward).Total;
                points=Min(300000000,points+gain);gameNo=Min(1000000,gameNo+1);level=Min(10,1+points/100);
                book.hits=Min(200*gameNo,book.hits+m.Hits);
                book.homers=Min(book.hits,book.homers+m.HR);
                book.rbis=Min(800*gameNo,book.rbis+m.RBI);
                book.games=gameNo;book.xp=points;
                seenBest=book.longest;
                int travel=Clamp(Decimetres(best),0,1400);
                recordBest=travel>book.longest;
                if(recordBest)book.longest=travel;
            }
            // A personal achievement counts on a losing team too.
            book.CreditTitles(m.Hits>0,(seasonBits&2)!=0);
            newTitles=book.badges&~previousBadgeMask;
            earned=book.Bank-before;
            pendingSave=!Save()&&store.Retryable;
            if(qa)Debug.Log($"KB03 SETTLED trial={challenge} clear={clutchPass} first={firstClear} pa={m.PA} xp={points} games={gameNo} bank={book.Bank} new={newTitles} badges={book.badges} revision={book.revision}");
        }
        void PlayerPage(){RetrySave();showArmTitles=selectedDuty!=Match.Role.Kicker&&phase==Phase.Final&&(armUnlocks>0||GainedGrade(true)>0);receipt="";returnPage=phase;Go(Phase.Clubhouse);FX(0);}
        void BackToTitle(){RememberBoard();RetrySave();
            if(phase>=Phase.Auto&&phase<=Phase.Recap&&FreeRound&&!awarded&&m!=null&&!m.Done)FindRound();
            ReleaseFixture();
            DropPlayer();pitchMode=protect=bullpen=false;derby=false;drivePlayed=false;paused=false;practice=false;challenge=0;Go(Phase.Title);FX(0);}
    }
}
