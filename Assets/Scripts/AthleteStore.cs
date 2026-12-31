using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace KickAndBall {
    // The local game has one playing career. Editing a uniform must not
    // change a career revision, a lineup, a fixture or a running play.
    internal sealed class AthleteStore {
        const int Format=1, SizeLimit=8192;
        [Serializable] sealed class Card {
            public int version,sequence;
            public Athlete player;
        }
        [Serializable] sealed class Cover {
            public int version;
            public string data,check;
        }
        internal enum Outcome { Saved, Invalid, Protected, Changed, WriteFailed }
        readonly string folder;
        int newest=-1;
        string newestCheck;
        public int Sequence{get;private set;}
        public bool Protected{get;private set;}
        public bool Found{get;private set;}
        public bool Recovered{get;private set;}
        public AthleteStore(string root){folder=Path.Combine(root,"Uniform01");}
        string Page(int n)=>Path.Combine(folder,n==0?"player0.json":"player1.json");
        static bool StorageFault(Exception e)=>e is IOException||e is UnauthorizedAccessException||e is ArgumentException||
            e is System.Security.SecurityException||e is NotSupportedException||e is InvalidOperationException||
            e is FormatException||e is InvalidDataException||e is OverflowException;
        static bool Decode(string json,out Card card,out string check,out bool future){
            card=null;check="";future=false;
            var cover=JsonUtility.FromJson<Cover>(json);
            if(cover==null)return false;
            if(cover.version>Format){future=true;return false;}
            if(cover.version!=Format||string.IsNullOrEmpty(cover.data)||
                Hash128.Compute(cover.data).ToString()!=cover.check)return false;
            var c=JsonUtility.FromJson<Card>(cover.data);
            if(c==null)return false;
            if(c.version>Format){future=true;return false;}
            // Round-trip the canonical payload to reject missing fields, including
            // indices whose zero values would otherwise look like valid choices.
            if(c.version!=Format||c.sequence<1||!c.player.Valid||JsonUtility.ToJson(c)!=cover.data)return false;
            card=c;check=cover.check;return true;
        }
        public Athlete Read(){
            newest=-1;Sequence=0;newestCheck=null;
            Protected=Found=Recovered=false;bool bad=false;
            Athlete player=Athlete.Original;
            for(int slot=0;slot<2;slot++){
                try{
                    var file=Page(slot);
                    using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
                        Found=true;
                        if(stream.Length>SizeLimit){Protected=true;continue;}
                        using(var reader=new StreamReader(stream,new UTF8Encoding(false,true))){
                            if(!Decode(reader.ReadToEnd(),out var c,out var check,out bool future)){
                                if(future)Protected=true;
                                bad=true;continue;
                            }
                            if(c.sequence==Sequence&&check!=newestCheck)Protected=true;
                            if(c.sequence<=Sequence)continue;
                            newest=slot;Sequence=c.sequence;newestCheck=check;player=c.player;
                        }
                    }
                }catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
                catch(Exception e) when(StorageFault(e)){
                    Found=true;bad=true;
                    if(!(e is ArgumentException||e is FormatException||e is OverflowException||e is InvalidDataException))
                        Protected=true;
                }
            }
            if((Found&&newest<0)||Sequence==int.MaxValue)Protected=true;
            Recovered=bad&&newest>=0;
            return player;
        }
#if UNITY_EDITOR
        internal Action BeforeCommit;
#endif
        Outcome? CheckHead(Athlete next,bool reuse){
            var current=new AthleteStore(Path.GetDirectoryName(folder));
            var value=current.Read();
            if(current.Protected){
                Protected=true;
                Found|=current.Found;
                return Outcome.Protected;
            }
            if(current.Sequence!=Sequence||current.newestCheck!=newestCheck||current.newest!=newest)
                return Outcome.Changed;
            if(reuse&&newest>=0&&!current.Recovered&&value.Equals(next))return Outcome.Saved;
            return null;
        }
        public Outcome Write(Athlete player){
            if(!player.Valid)return Outcome.Invalid;
            if(Protected)return Outcome.Protected;
            string tmp=null;
            try{
                // Probe before creating even the lock if a newer or unreadable
                // file has appeared since the screen was opened.
                var preflight=CheckHead(player,false);
                if(preflight.HasValue)return preflight.Value;
                Directory.CreateDirectory(folder);
                // Only writers of this sidecar take the lock. Never hold it while
                // the player is choosing a look or typing a name.
                using(var gate=new FileStream(Path.Combine(folder,"write.lock"),FileMode.OpenOrCreate,FileAccess.Write,FileShare.None)){
                    var state=CheckHead(player,true);
                    if(state.HasValue)return state.Value;
                    int next=newest==0?1:0;
                    var data=JsonUtility.ToJson(new Card{version=Format,sequence=Sequence+1,player=player});
                    string digest=Hash128.Compute(data).ToString();
                    string text=JsonUtility.ToJson(new Cover{version=Format,data=data,check=digest});
                    byte[] bytes=Encoding.UTF8.GetBytes(text);
                    string path=Page(next);
                    tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                    using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                        stream.Write(bytes,0,bytes.Length);
                        stream.Flush(true);
                    }
                    string staged=File.ReadAllText(tmp);
                    if(staged!=text||!Decode(staged,out var card,out var stamp,out _)||stamp!=digest||
                        !card.player.Equals(player)||card.sequence!=Sequence+1)throw new IOException("Uniform read-back");
#if UNITY_EDITOR
                    BeforeCommit?.Invoke();
#endif
                    state=CheckHead(player,false);
                    if(state.HasValue)return state.Value;
                    if(File.Exists(path))File.Replace(tmp,path,null);
                    else File.Move(tmp,path);
                    tmp=null;
                    newest=next;Sequence++;newestCheck=digest;
                    Found=true;Recovered=false;
                    return Outcome.Saved;
                }
            }catch(Exception e) when(StorageFault(e)){return Outcome.WriteFailed;}
            finally{
                // Clean up only the incomplete file owned by this call.
                if(tmp!=null)try{File.Delete(tmp);}catch(Exception e) when(StorageFault(e)){}
            }
        }
    }
}
