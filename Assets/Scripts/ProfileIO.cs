using System;
using System.IO;
using UnityEngine;
namespace KickAndBall {
public sealed partial class Game {
    string profileRoot;
    bool isolatedProfile;
    static bool VerificationRequest(string[] args){
        foreach(string name in args){
            switch(name.ToLowerInvariant()){
                case "-kbqa":case "-kb03":case "-kblogic":case "-cuts":case "-check":case "-sweep":
                case "-demo":case "-record":case "-printfallback":case "-interrupt":
                    return true;
            }
        }
        return false;
    }
    bool OpenProfile(){
        // The Unity Editor and test runners never load exported game data.
        // The Android and Web players don't expose the desktop test ports.
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        qaDir=Arg("-kbQA");qa=!string.IsNullOrWhiteSpace(qaDir)&&!qaDir.StartsWith("-");
        if(qa){
            string live=Path.GetFullPath(Application.persistentDataPath).TrimEnd('/','\\');
            string test=Path.GetFullPath(qaDir).TrimEnd('/','\\');
            if(test.Equals(live,StringComparison.OrdinalIgnoreCase)||
               test.StartsWith(live+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))return false;
            isolatedProfile=true;profileRoot=qaDir=test;
            Directory.CreateDirectory(qaDir);InitQA();return true;
        }
        if(VerificationRequest(Environment.GetCommandLineArgs()))return false;
#endif
        isolatedProfile=Application.isEditor||Application.isBatchMode;
        profileRoot=isolatedProfile?Path.Combine(Application.temporaryCachePath,"KickPreview"):Application.persistentDataPath;
        return true;
    }
    // Training and title changes spend a resource or affect performance.
    // Only commit them after saving the new page succeeds.
    bool TrainOnce(bool power){
        int f=book.force,t=book.touch;
        bool asKicker=selectedDuty==Match.Role.Kicker;
        if(asKicker)StartReceipt();
        if(!book.Train(power)){
            FX(0);Notice((power?f:t)>=6?"이 훈련을 모두 마쳤어요":"9이닝 경기나 승부처 첫 성공으로 훈련하세요");
            return false;
        }
        if(!Save()){
            book.force=f;book.touch=t;
            Notice("저장 실패   ·   훈련 기회를 그대로 돌려드렸어요",4);
            return false;
        }
        FX(1);
        lastPower=power;practiceFlash=clock;
        if(!asKicker){
            if(qa){
                // Fixed practice ball, not the match record. No opposing hitter or RNG.
                var old=Delivery.Roll(-13,18,1330,level,f,t);
                var after=Delivery.Roll(-13,18,1330,level,book.force,book.touch);
                Debug.Log($"KB08 THROW sample old={old.speed:F2} next={after.speed:F2} spin={old.bend:F4}->{after.bend:F4} plate={old.Target:F4}->{after.Target:F4} ms={(old.Travel-after.Travel)*1000:F2}");
            }
            Notice(power?"구속 훈련   ·   최고 구속 +1 km/h":"회전 훈련   ·   커브 회전 +5%",local:true);
            return true;
        }
        RecordReceipt(power);
        Notice(power?"장타 훈련  ·  최대 비거리 +1.25 m":"정확도 훈련  ·  정타 여유 +4 ms",local:true);
        return true;
    }
    bool Wear(int id){
        int previous=book.equipped;
        if(!book.SetBadge(id))return false;
        if(!Save()){
            book.equipped=previous;
            Notice("저장 실패   ·   이전 칭호를 유지합니다",4);
            return false;
        }
        FX(1);return true;
    }
    string SwitchFile=>Path.Combine(profileRoot,"controls-02.txt");
    void ReadSwitches(){
        // One-way fallback for a player migrating from the old game settings.
        ReadRole();
        muted=book.quiet;feedback=!book.noHaptics;quick=book.fast;
        try{
            if(!File.Exists(SwitchFile))return;
            string row=File.ReadAllText(SwitchFile);
            if(row.Length!=4||!row.StartsWith("KB1")||row[3]<'0'||row[3]>'7')return;
            int bits=row[3]-'0';
            muted=(bits&1)!=0;feedback=(bits&2)==0;quick=(bits&4)!=0;
        }catch(Exception e) when(e is IOException||e is UnauthorizedAccessException){
            Notice("이전 환경설정을 불러올 수 없어요",4);
        }
    }
    void SaveSwitches(){
        // No setting toggle should rotate either of the player's score files.
        try{
            int flags=(muted?1:0)|(feedback?0:2)|(quick?4:0);
            Directory.CreateDirectory(profileRoot);
            File.WriteAllText(SwitchFile,"KB1"+flags);
        }catch(Exception e) when(e is IOException||e is UnauthorizedAccessException){
            Notice("환경설정은 이번 실행에만 적용됩니다",4);
        }
    }
}
}
