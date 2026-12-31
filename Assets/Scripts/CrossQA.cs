#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // Explicit failure-injection and staged visuals. No production input,
    // player preferences or official result fixture is used.
    bool CrossQA(){
        if(clock<.32f)return true;
        if(scenario=="groundfinish"){
            if(stage==0){
                selectedDuty=Match.Role.Closer;
                StartMatch();AutoStep();
                SimMound(Result.GroundOut);SimMound(Result.GroundOut);
                LetGo(Delivery.Roll(4,0,903));
                read=new PlateRead{swing=true,contact=true};
                kick=new Kick{who=3,duration=.9f,low=true,height=13,distance=27,landing=Kick.Defender(3,0),result=Result.GroundOut};
                Go(Phase.Field);stage=1;
            }else if(phase==Phase.Recap&&stage==1&&age>.43f){
                Snap("lastOut");stage++;
                Check03(m.Done&&m.Home>m.Away&&m.HomeRuns[8]==-1&&m.Retired==3&&m.LastOuts==2&&result==Result.GroundOut,"bottom should not play");
            }else if(phase==Phase.Final&&age>.28f){
                Check03(stage==2&&book.pitchGames==1&&m.Assignment==Match.Role.Closer&&book.armHonours==4&&book.strikeouts==0,"not paid");
                Snap("lastResult");Finish03();
            }
            if(clock>10){Check03(false,"no finish");Finish03();}
            return true;
        }
        if(scenario=="cross"){
            LineupQA21();BroadcastQA21();AllTurns();NoPracticeCredit();
            Finish03();return true;
        }
        float[] ticks={-.067f,.005f,.136f,.251f,.362f,.4002f,.519f,.769f,.898f,1.031f};
        int which=stage/ticks.Length, tick=stage%ticks.Length;
        if(which==12){Debug.Log("KB06 EXCHANGE mint+red 10 throwers 2 unassisted 120 cue points");Finish03();return true;}
        if(tick==0){
            bool mint=which>=6;
            int id=which%6;
            pitchMode=mint;
            practice=true;derby=false;protect=bullpen=false;
            m=mint?Match.Pitching(521,Match.Role.Starter):new Match(521,1);
            shift=0;hook=0;
            int who=id==5?1:id;
            var mark=Kick.Defender(who,0);
            if(id==1)mark+=new Vector2(-99,-42);
            kick=new Kick{who=who,duration=.9f,low=true,height=12,distance=(mark-Kick.Home).magnitude/10,landing=mark,result=Result.GroundOut};
            Check03(CarryFirst(kick)==(id==5),"short field play "+which);
            string key=(pitchMode?"M":"D")+who+"_";
            foreach(var name in exchangeArt)Check03(GuardId(who,name)==key+name,"missing pose "+key+name);
            Go(Phase.Field);
        }
        age=kick.duration+ticks[tick];
        Snap("cell"+which+"_"+tick);
        stage++;return true;
    }
    void AllTurns(){
        int count=0,crossed=0,claims=0;
        for(int role=0;role<4;role++)for(int rep=0;rep<64;rep++){
            int initial=57+rep*811,bat=rep%9+1;
            var match=role==0?new Match(initial,bat):Match.Pitching(initial,(Match.Role)role);
            match.StartJournal();
            int guard=0,step=rep;
            while(!match.Done&&guard++<512){
                if(match.Mine){
                    int v=(step++%9);
                    claims|=1<<v;
                    match.Play((Result)v);
                }else {
                    int n=match.Runs;match.Auto();crossed+=match.Runs-n;
                }
                var b=Match.Replay(initial,(Match.Role)role,bat,match.Tape);
                Check03(b!=null&&match.Tape==b.Tape&&match.Inning==b.Inning&&match.Top==b.Top&&match.Outs==b.Outs&&match.Bases==b.Bases&&
                    match.Order==b.Order&&match.PlayerBase==b.PlayerBase&&match.Runs==b.Runs&&match.PA==b.PA&&match.RBI==b.RBI&&match.Done==b.Done&&
                    match.Ks==b.Ks&&match.Faced==b.Faced&&match.Pitches==b.Pitches&&match.Conceded==b.Conceded&&match.PeakStreak==b.PeakStreak&&
                    match.CleanFrames==b.CleanFrames&&match.Away==b.Away&&match.Home==b.Home&&match.Balls==b.Balls&&match.Strikes==b.Strikes,"diverged during replay");
                if(match.OnStaff)Check03(match.PlayerBase+match.PA+match.Runs+match.Hits+match.AB+match.HR+match.RBI==0,"bat issue from pitcher");
                count++;
            }
            Check03(match.Done&&Match.Replay(initial,(Match.Role)role,bat,match.Tape+"a")==null,"beyond nine innings");
        }
        Check03(claims==511&&crossed>0,"missing replay branches");
        Debug.Log($"KB06 REPLAY games=256 snapshots={count} inputs={claims} playerRunsAfterAuto={crossed}");
    }
    void NoPracticeCredit(){
        // Seed the older bank so both generations must exist before the check.
        Check03(Save() && book.revision==1,"four-file test needs a new QA folder");
        selectedDuty=Match.Role.Closer;StartMatch();
        int guard=0;
        while(!m.Done&&guard++<256){
            if(m.MyPitch&&phase==Phase.Ready)SimMound(Result.Strike);
            else AutoStep();
        }
        Check03(m.Done&&book.pitchGames==1&&book.armHonours==7&&book.strikeouts==3,"closer award");
        var done=m;var tag=gameTag;
        string career=JsonUtility.ToJson(book);int rev=book.revision;
        int page=serialPage;
        string[] pages={SlotName(0),SlotName(1),Path.Combine(profileRoot,"Player02","wings0.json"),Path.Combine(profileRoot,"Player02","wings1.json")};
        foreach(string path in pages) Check03(File.Exists(path)&&new FileInfo(path).Length>20,"missing QA page "+Path.GetFileName(path));
        string Files()=>string.Join("|",Array.ConvertAll(pages,path=>File.Exists(path)?Convert.ToBase64String(File.ReadAllBytes(path)):"missing"));
        string disk=Files();
        Debug.Log("KB06 BASELINE field0 field1 Player02/wings0 Player02/wings1 sizes="+string.Join(",",Array.ConvertAll(pages,path=>new FileInfo(path).Length.ToString())));
        Arm(true,true);
        SimMound(Result.HomeRun);SimMound(Result.HomeRun);
        Check03(!m.Done&&m.Theirs>m.Ours&&protect&&m.MyPitch,"practice dropped before 3 outs");
        for(int i=0;i<3;i++)SimMound(Result.GroundOut);
        Settle(false);
        Check03(m.Done&&m.Retired==3&&phase==Phase.Final&&Files()==disk,"paid practice");
        Arm(true,false);
        for(int i=0;i<8;i++)SimMound(Result.FlyOut);
        Check03(bullpen&&trial==8&&m.Outs==2&&m.MyPitch&&Files()==disk,"bullpen");
        m=done;practice=protect=bullpen=awarded=false;gameTag=tag;
        Settle(false);FindRound();
        Check03(awarded&&page==serialPage&&!HasResume&&book.revision==rev&&JsonUtility.ToJson(book)==career&&Files()==disk,"changed sealed career");
        Debug.Log("KB06 PRACTICE refusal: 9th blown lead 3 outs + bullpen 8 appearances + settled game unchanged (memory and all four files)");
    }
}
}
#endif
