# Extract only the file wrappers. The number-only payload is synthetic,
# with a local codec so this is a .NET file-lock probe, never a game save.
[CmdletBinding()]
param([Parameter(Mandatory)][ValidatePattern('^StoreProbe[0-9]{2}$')][string]$Run)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$base=Join-Path $root ('QA/KB21/'+$Run)
if(Test-Path -LiteralPath $base){throw 'Existing probe'}
[void][IO.Directory]::CreateDirectory($base)
$a=Get-Content -LiteralPath ($root+'/Assets/Scripts/RookieRecord.cs') -Raw
$b=Get-Content -LiteralPath ($root+'/Assets/Scripts/MatchResume.cs') -Raw
$s=$a.Substring($a.IndexOf('internal sealed class RookieStore18'))
$t=$b.Substring($b.IndexOf('    internal static int PromoteJournal('))
$t=$t.Substring(0,$t.IndexOf('#endif'))
$source=@'
#define UNITY_STANDALONE_WIN
#pragma warning disable CS0649,CS0169
using System;
using System.IO;
using System.Text;
using System.Reflection;
namespace LockProbe21{
static class Hash128{public static string Compute(string text)=>"probe/"+text;}
sealed class Debut18{
    public int format=1,seq; public bool settled;public string finalStats;public int seed,club,duty,slot;
    public bool Valid()=>seq>0;
    public Debut18 Copy()=>new Debut18(){seq=seq};
}
static class JsonUtility{
    public static T FromJson<T>(string s){
        if(typeof(T)==typeof(Debut18))return (T)(object)new Debut18(){seq=int.Parse(s)};
        var f=Activator.CreateInstance<T>();
        typeof(T).GetField("version").SetValue(f,1);
        typeof(T).GetField("payload").SetValue(f,s);
        typeof(T).GetField("checksum").SetValue(f,Hash128.Compute(s));
        return f;
    }
    public static string ToJson(object o)=>o is Debut18 g?g.seq.ToString():(string)o.GetType().GetField("payload").GetValue(o);
}
public static class Proof{
    public static string Run(string folder){
        var slot=Path.Combine(folder,"Registration");
        Directory.CreateDirectory(slot);
        string active=Path.Combine(slot,"pass0.json"),other=Path.Combine(slot,"pass1.json");
        File.WriteAllText(active,"21"); File.WriteAllText(other,"20");
        var store=new RookieStore18(folder);
        var data=store.Read();
        var stale=new RookieStore18(folder);
        var old=stale.Read();
        if(data.seq!=21||old.seq!=21||store.Blocked)throw new InvalidOperationException("probe initial state");
        bool refused; int lockedErr=0;
        using(var l=new FileStream(active,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
            try{File.ReadAllText(active);}catch(IOException e){lockedErr=(e.HResult&65535);}
            refused=!store.Commit(data);
        }
        bool safe=File.ReadAllText(active)=="21"&&File.ReadAllText(other)=="20";
        bool hard=store.Conflict;
        string stage=store.LastIssue;
        bool retry=store.Commit(data);
        bool staleBlocked=false;
        if(retry)staleBlocked=!stale.Commit(old)&&stale.Conflict&&File.ReadAllText(other)=="22";
        if(lockedErr==0||!safe||!refused)throw new InvalidOperationException("no lock or wrote despite lock");
        string dest=Path.Combine(folder,"result.txt"),temp=dest+".tmp";
        File.WriteAllText(temp,"valid");
        int calls=0,confirmCount=0;
        FileStream hold=null;
        try{
            Game.PromoteJournal(temp,dest,"valid",n=>{
                ++calls;
                File.Move(temp,dest);
                hold=new FileStream(dest,FileMode.Open,FileAccess.Read,FileShare.None);
                throw new IOException("synthetic failure after successful move");
            }__release__);
            confirmCount=1;
        }catch(IOException){}finally{hold?.Dispose();}
        if(calls!=1||File.ReadAllText(dest)!="valid")throw new InvalidOperationException("repeat rename or wrong file");
        return $"Windows .NET storage-only probe. Synthetic integer codec.\nReadError={lockedErr} priorKept={safe} refused={refused} hardConflict={hard} stage={stage}\nAfterRelease={retry} seq={data.seq} staleDenied={staleBlocked}\nPostMoveCalls={calls} confirmed={confirmCount} destination=valid";
    }
}
internal static class Game{
'@
$release=if($t -match 'Action onRetry'){',()=>{hold?.Dispose();}'}else{''}
$source=$source.Replace('__release__',$release)+[Environment]::NewLine+$t+[Environment]::NewLine+'}'+[Environment]::NewLine+$s
Add-Type -TypeDefinition $source
$result=[LockProbe21.Proof]::Run($base)
$result|Set-Content -LiteralPath ($base+'/probe.txt') -Encoding utf8
$result
if(!$result.Contains('priorKept=True refused=True hardConflict=False') -or
   !$result.Contains('AfterRelease=True seq=22 staleDenied=True') -or
   !$result.Contains('PostMoveCalls=1 confirmed=1 destination=valid')){
   throw 'A busy registration must be retryable. A stale writer must be refused.'
}
