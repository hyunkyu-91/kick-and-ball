#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
namespace KickAndBall {
public sealed partial class Game {
    bool VerifyUniformRecords(){
        if(scenario!="lockerdata")return false;
        if(clock<.4f)return true;
        if(stage!=0)return true;
        stage=1;
        try{
            string testing=Path.Combine(qaDir,"IsolatedContract");
            string page=Path.Combine(testing,"Uniform01"),a=Path.Combine(page,"player0.json"),b=Path.Combine(page,"player1.json");
            Check03(Editing&&!hasCareer,"initial routing");
            var file=new AthleteStore(testing);
            var first=Athlete.Original;
            var second=new Athlete{name="민트윙스9",number=91,style=1,hair=5,eyes=5};
            var third=new Athlete{name="Crest",number=1,style=2,hair=2,eyes=1};
            Check03(!first.Equals(second)&&!first.SameArt(second)&&second.Valid&&third.Valid,"bad fixture");
            Check03(file.Read().Equals(first)&&!file.Found&&file.Sequence==0,"fresh record");
            var concurrent=new AthleteStore(testing);concurrent.Read();
            Check03(file.Write(first)==AthleteStore.Outcome.Saved&&file.Sequence==1&&File.Exists(a),"first commit");
            string saved=File.ReadAllText(a);
            Check03(file.Write(first)==AthleteStore.Outcome.Saved&&file.Sequence==1&&!File.Exists(b),"duplicate commit");
            Check03(concurrent.Write(second)==AthleteStore.Outcome.Changed&&!File.Exists(b),"stale writer");
            using(var block=new FileStream(Path.Combine(page,"write.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
                Check03(file.Write(second)==AthleteStore.Outcome.WriteFailed&&!File.Exists(b),"exclusive lock ignored");
            }
            file.BeforeCommit=()=>throw new IOException("QA blocked");
            Check03(file.Write(second)==AthleteStore.Outcome.WriteFailed&&!File.Exists(b)&&file.Sequence==1,"injected failure committed");
            file.BeforeCommit=null;
            Check03(File.ReadAllText(a)==saved&&Directory.GetFiles(page,"*.tmp").Length==0,"temp or altered old file");
            Check03(file.Write(second)==AthleteStore.Outcome.Saved&&file.Sequence==2&&File.ReadAllText(a)==saved,"rotate");
            string validB=File.ReadAllText(b);
            Check03(new AthleteStore(testing).Read().Equals(second),"second reload");
            using(var exclusive=new FileStream(b,FileMode.Open,FileAccess.Read,FileShare.None)){
                var locked=new AthleteStore(testing);
                Check03(locked.Read().Equals(first)&&locked.Protected&&locked.Write(third)==AthleteStore.Outcome.Protected,"locked latest");
            }
            File.WriteAllText(b,validB.Substring(0,validB.Length/2));
            var recovered=new AthleteStore(testing);
            Check03(recovered.Read().Equals(first)&&recovered.Recovered&&!recovered.Protected,"fallback");
            Check03(recovered.Write(third)==AthleteStore.Outcome.Saved&&File.ReadAllText(a)==saved,"replace broken slot");
            Check03(new AthleteStore(testing).Read().Equals(third),"read after recovery");
            Check03(file.Write(second)==AthleteStore.Outcome.Changed,"same sequence with different stamp");
            string future="{\"version\":2,\"data\":\"future\"}";
            File.WriteAllText(a,future);
            Check03(recovered.Write(second)==AthleteStore.Outcome.Protected&&recovered.Protected,"future introduced after start");
            string other=Path.Combine(qaDir,"LateProfile");
            var late=new AthleteStore(other);late.Read();
            Directory.CreateDirectory(Path.Combine(other,"Uniform01"));
            string added=Path.Combine(other,"Uniform01","player0.json");
            File.WriteAllText(added,future);
            Check03(late.Write(first)==AthleteStore.Outcome.Protected&&late.Protected&&late.Found&&
                Directory.GetFiles(Path.GetDirectoryName(added)).Length==1&&File.ReadAllText(added)==future,"preflight created a file");
            string race=Path.Combine(qaDir,"LatePromotion");
            var inFlight=new AthleteStore(race);inFlight.Read();
            string raceFile=Path.Combine(race,"Uniform01","player0.json");
            inFlight.BeforeCommit=()=>File.WriteAllText(raceFile,future);
            Check03(inFlight.Write(first)==AthleteStore.Outcome.Protected&&inFlight.Protected&&
                File.ReadAllText(raceFile)==future&&Directory.GetFiles(Path.GetDirectoryName(raceFile),"*.tmp").Length==0,"promotion replaced future page");
            Debug.Log("KB11 GUARD first probe preserved future without lock file, late replacement stopped before commit");
            Check03(recovered.Read().Equals(third)&&recovered.Protected&&File.ReadAllText(a)==future,"future and current");
            File.WriteAllText(a,"{}");File.WriteAllText(b,"{");
            Check03(recovered.Read().Equals(first)&&recovered.Protected&&recovered.Found&&
                recovered.Write(third)==AthleteStore.Outcome.Protected&&File.ReadAllText(a)=="{}"&&File.ReadAllText(b)=="{","keep damaged pair");
            string missing="{\"version\":1,\"sequence\":3,\"player\":{\"name\":\"가\",\"number\":6,\"style\":1,\"hair\":0}}";
            File.WriteAllText(b,"{\"version\":1,\"data\":\""+missing.Replace("\"","\\\"")+"\",\"check\":\""+Hash128.Compute(missing)+"\"}");
            recovered.Read();Check03(recovered.Protected,"missing eye index accepted");
            Debug.Log("KB11 STORAGE duplicate, stale x2, exclusive lock, blocked promotion, rotation, latest read lock, recovery, future guard x2, damaged pair and missing property OK");
            var badNames=new string[]{null,"","    ","ㅁ","ㄷㅏ","ㅋㅋㅋ","가나다라마바","<b>","한 줄","A\u200b","x\n1",
                "17.5","@\ud83d\udc26","a/b","9\\b","-1","\0"," \ud800 "};
            foreach(string invalid in badNames)
                Check03(!Athlete.CleanName(invalid,out _),"invalid name accepted length="+invalid?.Length);
            Check03(Athlete.CleanName("\u1112\u1169\u1103\u116E",out var clean)&&clean=="호두","NFD Hangul");
            Check03(Athlete.CleanName("  한별  ",out var trimmed)&&trimmed=="한별","trim outer spaces");
            var goodNames=new[]{"가","하늘킥","AA12F","가나다라힣","힣","Base9","zZoO0"};
            foreach(string valid in goodNames)
                Check03(Athlete.CleanName(valid,out string normalized)&&normalized==valid,"valid name");
            var badNumbers=new string[]{null,"","0","00","-1","-0","100","007","０"," 7","7 ","A","5.4"};
            foreach(string invalid in badNumbers)
                Check03(!Athlete.ReadNumber(invalid,out _),"invalid shirt");
            for(int i=1;i<=99;i++){
                Check03(Athlete.ReadNumber(i.ToString("D2"),out int n)&&n==i,"valid shirt");
                Check03(Athlete.ReadNumber(i.ToString(),out n)&&n==i,"valid unpadded shirt");
            }
            var styles=new[]{-1,Athlete.Styles,99};
            foreach(int index in styles){
                var invalid=first;invalid.style=index;
                Check03(file.Write(invalid)==AthleteStore.Outcome.Invalid,"range style");
            }
            foreach(int index in new[]{-1,Athlete.Eyes}){
                var invalid=first;invalid.eyes=index;
                Check03(file.Write(invalid)==AthleteStore.Outcome.Invalid,"range iris");
            }
            foreach(int index in new[]{-1,Athlete.Hairs}){
                var invalid=first;invalid.hair=index;
                Check03(file.Write(invalid)==AthleteStore.Outcome.Invalid,"range hair");
            }
            Debug.Log($"KB11 VALUES NFC, trim, {goodNames.Length} valid, {badNames.Length} invalid names, {badNumbers.Length} invalid shirt values, all 198 padded and plain, {styles.Length} invalid styles, hair and iris bounds");
            int combinations=0;
            for(int s=0;s<Athlete.Styles;s++)for(int h=0;h<Athlete.Hairs;h++)for(int e=0;e<Athlete.Eyes;e++)
                for(int n=1;n<=99;n++){
                    var t=new Athlete{name="새싹",style=s,hair=h,eyes=e,number=n};
                    var after=JsonUtility.FromJson<Athlete>(JsonUtility.ToJson(t));
                    Check03(after.Equals(t)&&after.Valid,"serialization");
                    combinations++;
                }
            Debug.Log("KB11 COMBINATIONS valid JSON round-trips "+combinations);
        }catch(Exception ex){Debug.LogException(ex);}
        Finish03();return true;
    }
}
}
#endif
