using System;
using System.IO;
using System.Text;
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
internal enum Page18 {
    Off,Rewind,Title,Create,Pass,Brief,KickLesson,PitchLesson,Choose,Test,Report,
    Draft,Market,Offer,Signature,Welcome,Meeting,Locker,Tunnel,Lineup,Career,Ledger
}

// Stable data only. Camera/hover/ink in progress never commit a contract.
[Serializable] internal sealed class Debut18 {
    public int format=1,seq,seed;
    public Page18 page=Page18.Create;
    public Athlete look=Athlete.Original;
    public int skin,face,region;
    public bool female,left,arm;
    public DrillMark18[] results=Array.Empty<DrillMark18>();
    public int club=-1,duty,slot=4,pin=-1,peek=-1;
    public int[] ink=Array.Empty<int>();
    public int signing,salary,bonus;
    public bool settled;
    public string finalStats="";
    public int GamesInDeal=>3;
    public int N=>results==null?0:results.Length;
    public bool Signed=>page>=Page18.Welcome;
    public bool Assigned=>page>=Page18.Locker;
    public int Total(int axis){
        int sum=0;
        foreach(var g in results)sum+=axis==0?g.power:axis==1?g.control:axis==2?g.tech:g.score;
        return sum;
    }
    public int Avg(int axis)=>N==0?0:RoundToInt(Total(axis)/(float)N);
    public int Talent=>Total(1)>Total(0)?(Total(1)>=Total(2)?1:2):(Total(0)>=Total(2)?0:2);
    public int Score=>Avg(3);
    public string Grade=>Score>=90?"S":Score>=76?"A":Score>=60?"B":Score>=40?"C":"D";
    public RookieOffer Proposal(int id)=>RookieClubs.Offer(id,arm,Score,Talent,seed);
    public int Preferred=>arm?(Talent==1?1:Talent==0?3:2):(Talent==1?1:Talent==0?4:6);
    public int PreferredRole=>arm?Preferred-1:RookieClubs.Role(Match.Role.Kicker,Preferred);
    public int ChosenRole=>RookieClubs.Role((Match.Role)duty,slot);
    public Debut18 Copy()=> (Debut18)MemberwiseClone();
    public bool Valid(){
        if(format!=1||seq<1||seq>100000000||seed<1||page<Page18.Create||page>Page18.Career||
           !look.Valid||skin<0||skin>3||face<0||face>2||region<0||region>7||results==null||
           N>5||ink==null||ink.Length>480||slot<1||slot>9||duty<0||duty>3||club< -1||club>7)return false;
        if(page<Page18.Test&&N!=0||page==Page18.Test&&N>=5||page>Page18.Test&&N!=5)return false;
        foreach(var a in results){
            if(a==null||!Percent(a.score)||!Percent(a.power)||!Percent(a.control)||!Percent(a.tech)||
               a.metres10<0||a.metres10>2000||a.speed<0||a.speed>250||string.IsNullOrEmpty(a.call)||a.call.Length>14||
               arm&&(a.hit||a.homer||a.metres10!=0)||!arm&&a.strike)return false;
        }
        if(pin< -1||pin>7||peek< -1||peek>2||page>=Page18.Offer&&club<0)return false;
        if(!Signed)return ink.Length==0&&signing==0&&salary==0&&bonus==0&&!settled;
        if(ink.Length<2||ink[0]<0||ink[ink.Length-1]<0)return false;
        int travel=0,prev=-1;
        foreach(int p in ink){
            if(p< -1||p>999999)return false;
            if(prev>=0&&p>=0)travel+=Abs(p/1000-prev/1000)+Abs(p%1000-prev%1000);
            prev=p;
        }
        if(travel<50)return false;
        var o=Proposal(club);
        if(o.signing!=signing||o.salary!=salary||o.bonus!=bonus||Assigned&&(arm!=(duty>0)))return false;
        if(!settled)return string.IsNullOrEmpty(finalStats);
        if(page!=Page18.Career||string.IsNullOrEmpty(finalStats)||finalStats.Length>32000)return false;
        var b=JsonUtility.FromJson<RecordBook>(finalStats);
        return b!=null&&b.games+b.pitchGames==GamesInDeal&&(arm?b.games==0:b.pitchGames==0);
    }
    static bool Percent(int v)=>v>=0&&v<=100;
}

// Interleaved, complete generations. A stale process may not publish to the other slot.
internal sealed class RookieStore18 {
    [Serializable] sealed class Envelope {public int version;public string payload,checksum;}
    readonly string dir;
    int side=-1;
    string token="";
    public bool Blocked{get;private set;}
    public bool Recovered{get;private set;}
    public bool Conflict{get;private set;}
    internal RookieStore18(string path){dir=Path.Combine(path,"Registration");}
    string FileOf(int n)=>Path.Combine(dir,"pass"+n+".json");
    static bool Medium(Exception e)=>e is IOException||e is UnauthorizedAccessException||e is ArgumentException||
        e is InvalidOperationException||e is NotSupportedException||e is System.Security.SecurityException;
    public Debut18 Read()=>Read(false);
    Debut18 Read(bool verifying){
        side=-1;token="";Blocked=Recovered=Conflict=false;
        Debut18 best=null;bool broken=false;
        for(int i=0;i<2;i++){
            try{
                var file=FileOf(i);
                if(new FileInfo(file).Length>155000){broken=true;continue;}
                var raw=verifying?File.ReadAllText(file):WithFileLock21(()=>File.ReadAllText(file));
                var f=JsonUtility.FromJson<Envelope>(raw);
                if(f!=null&&f.version>1){Blocked=true;continue;}
                if(f==null||f.version!=1||string.IsNullOrEmpty(f.payload)||Hash128.Compute(f.payload).ToString()!=f.checksum){broken=true;continue;}
                var g=JsonUtility.FromJson<Debut18>(f.payload);
                if(g!=null&&g.format>1){Blocked=true;continue;}
                if(g==null||!g.Valid()||JsonUtility.ToJson(g)!=f.payload){broken=true;continue;}
                if(best!=null&&best.seq==g.seq&&token!=f.checksum){Blocked=true;continue;}
                if(best==null||g.seq>best.seq){best=g;token=f.checksum;side=i;}
            }catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
            catch(ArgumentException){broken=true;}
            catch(Exception e) when(Medium(e)){
                // During a commit, an unreadable generation proves neither a
                // stale writer nor a sound older copy. Refuse this attempt
                // before staging, but allow the caller to retry the full scan.
                if(verifying&&(e is IOException||e is UnauthorizedAccessException))throw;
                Blocked=true;
            }
        }
        if(best==null&&broken)Blocked=true;
        Recovered=!Blocked&&best!=null&&broken;
        return best;
    }
    // Both copies must contain the frozen third-game ledger before later games may be played.
    public bool HasTwin(Debut18 d){
        try{
            if(side<0||!d.settled)return false;
            var f=JsonUtility.FromJson<Envelope>(WithFileLock21(()=>File.ReadAllText(FileOf(1-side))));
            if(f==null||f.version!=1||string.IsNullOrEmpty(f.payload)||Hash128.Compute(f.payload).ToString()!=f.checksum)return false;
            var a=JsonUtility.FromJson<Debut18>(f.payload);
            return a!=null&&a.Valid()&&a.settled&&a.finalStats==d.finalStats&&a.seed==d.seed&&a.club==d.club&&
                a.duty==d.duty&&a.slot==d.slot&&a.seq<d.seq;
        }catch(Exception e)when(Medium(e)){return false;}
    }
    // Transient locks can appear between creating a file, checking its
    // bytes and replacing the older copy. Never retry stale writer conflicts
    // or an invalid player, and never delete a file another writer is using.
    internal string LastIssue {get; private set;}="";
    internal int RetryCount {get; private set;}
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    internal Action<int> BeforeRegistrationSwap21;
#endif
    T WithFileLock21<T>(Func<T> action){
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        for(int i=0;;i++){
            try{return action();}
            catch(IOException e) when(i<3&&((e.HResult&65535)==32||(e.HResult&65535)==33)){
                RetryCount++;
                System.Threading.Thread.Sleep(3<<i);
            }
        }
#else
        return action();
#endif
    }
    public bool Commit(Debut18 next){
        RetryCount=0;
        if(Blocked||Conflict){LastIssue="protected";return false;}
        LastIssue="folder";
        try{
            Directory.CreateDirectory(dir);
            LastIssue="lock";
            using(var l=WithFileLock21(()=>new FileStream(Path.Combine(dir,"commit.lock"),FileMode.OpenOrCreate,FileAccess.Write,FileShare.None))){
                LastIssue="prior";
                var check=new RookieStore18(Path.GetDirectoryName(dir));
                var found=WithFileLock21(()=>check.Read(true));
                if(check.Blocked||check.token!=token||check.side!=side||(found?.seq??0)!=next.seq){
                    Conflict=true;return false;
                }
                LastIssue="validation";
                var g=next.Copy();g.seq++;
                if(!g.Valid())return false;
                var t=JsonUtility.ToJson(g);
                string sum=Hash128.Compute(t).ToString();
                string json=JsonUtility.ToJson(new Envelope{version=1,payload=t,checksum=sum});
                int target=side==0?1:0;
                string path=FileOf(target);
                string temp=path+".tmp";
                bool staged=false;
                try{
                    var bytes=new UTF8Encoding(false).GetBytes(json);
                    LastIssue="stage";
                    using(var f=WithFileLock21(()=>new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None))){
                        staged=true;
                        f.Write(bytes,0,bytes.Length);f.Flush(true);
                    }
                    LastIssue="readback";
                    if(WithFileLock21(()=>File.ReadAllText(temp))!=json)return false;
                    LastIssue="promotion";
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                    Game.PromoteJournal(temp,path,json,BeforeRegistrationSwap21,()=>RetryCount++);
#else
                    if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
#endif
                    staged=false;side=target;token=sum;next.seq=g.seq;LastIssue="";
                    return true;
                }finally{
                    // Clean only staging created by this call while still
                    // holding commit.lock. Previously cleanup ran after unlock.
                    if(staged)try{WithFileLock21(()=>{File.Delete(temp);return true;});}
                    catch(Exception e) when(Medium(e)){LastIssue+=" cleanup "+e.HResult;}
                }
            }
        }catch(Exception e) when(Medium(e)){
            LastIssue+=" "+e.GetType().Name+" "+e.HResult;
            return false;
        }
    }
}
}
