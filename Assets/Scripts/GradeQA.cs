#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using UnityEngine;
using static UnityEngine.Mathf;
using System.IO;
namespace KickAndBall {
public sealed partial class Game {
    void CareerLoadQA(){
        Check03(isolatedProfile&&qa&&profileRoot==qaDir&&phase==Phase.Title&&!store.Locked&&!pendingSave&&book.Valid(),"clean career load");
        if(scenario=="kb12Load"){
            Check03(book.revision==3&&book.xp==101&&book.Level==2&&book.Bank==0&&book.touch==1&&book.games==1,"KB12 record");
            Check03(player.name=="호두"&&player.number==7&&player.style==1&&player.hair==3&&player.eyes==0&&uniforms.Found,"KB12 appearance");
            Check03(card.Exists&&card.duty==Match.Role.Middle&&card.played==0&&selectedDuty==Match.Role.Middle,"KB12 role");
        }else{
            Check03(book.revision==6&&book.homers==10&&book.Grade(false,4)==2&&book.equipped==1&&book.armWorn==2,"titles after relaunch");
            Check03(Abs(book.AddedTime(false)-.04f)<.00001f&&Abs(book.PitchCurve-.2f)<.00001f,"perks after relaunch");
        }
        Debug.Log($"KB13 READBACK {scenario} number={player.number} xp={book.xp} role={selectedDuty} games={book.games} homeRuns={book.homers} revision={book.revision}");
        Snap("restored");
    }
    void GradeQA(){
        if(!qa||!isolatedProfile){Check03(false,"isolated profile");Finish03();return;}
        if(clock<.44f||clock<compareNext)return;
        compareNext=clock+.56f;
        void Click(Rect r)=>Tap(r.center.x,r.center.y);
        switch(stage++){
        case 0:
            book.games=gameNo=1;
            Check03(Save(),"bank");Click(RWNav(0));break;
        case 1:Click(TryoutButton);break;
        case 2:Click(TrialSlot(2));break;
        case 3:Check03(sampleSelected&&rwTechnical,"selected comparison");Snap("plan");break;
        case 4:Click(TrainApply);break;
        case 5:
            Check03(rwWentUp&&book.Bank==0&&book.touch==1&&receipt==SelectedComparison(true)&&showGain&&
                receipt.Contains("88.6")&&receipt.Contains("90.0"),"trial inconsistent with reward");
            var current=Kick.Solve(.048f,Vector2.down*230,.195f,0,book.Level,0,book.AddedMetres(false),book.AddedTime(false),book.force,book.touch);
            Check03(current.Homer&&current.distance==testKicks[2].distance,"changed preview");Snap("paid");break;
        case 6:Click(TrainBack);break;
        case 7:
            Check03(!rwTraining,"return");
            // Construct veteran thresholds only in the private QA directory.
            book.xp=points=920;level=book.Level;book.games=gameNo=25;
            book.badges=15;book.equipped=4;book.hits=31;book.homers=9;book.rbis=23;
            book.touch=book.force=6;
            book.pitchGames=12;book.careerPitches=146;book.outsPitched=63;
            book.strikeouts=32;book.armHonours=7;book.armWorn=1;
            Check03(book.Valid()&&Save()&&book.Grade(false,4)==1&&book.AddedMetres(false)==10.5f,"veteran HR");
            StartMatch();StageMatch();
            Check03(book.homers==10&&GainedGrade(false)==4&&book.Grade(false,4)==2&&book.AddedMetres(false)==11.75f,"second HR grade");
            break;
        case 8:Snap("newgrade");break;
        case 9:Click(AwardRow);break;
        case 10:Snap("marks");Check03(phase==Phase.Clubhouse,"marks");break;
        case 11:Tap(231,ClubRow(1));break;
        case 12:
            Check03(book.equipped==1&&book.Grade(false,1)==3&&Abs(book.AddedTime(false)-.04f)<.00001f,"plus 8 ms");
            Snap("select");break;
        case 13:
            Click(BookFooter);
            Check03(phase==Phase.Final,"through record");break;
        case 14:Click(ResultHome);break;
        case 15:
            Check03(phase==Phase.Title,"home");
            selectedDuty=Match.Role.Starter;Click(RWNav(1));break;
        case 16:Tap(382,477);break;
        case 17:
            Check03(showArmTitles&&book.PitchBonus(0,0)==5&&book.PitchBonus(1,0)==0,"first / other");
            Snap("armMarks");break;
        case 18:
            Tap(406,TitleLine(2));
            Check03(book.armWorn==2&&Abs(book.PitchCurve-.2f)<.00001f,"tier 2 spin");
            var stored=new BookStore(Path.Combine(qaDir,"Player02")).Read();
            Check03(stored.Valid()&&stored.armWorn==2&&stored.Grade(false,4)==2&&stored.equipped==1&&stored.revision==book.revision,"read back");
            Debug.Log($"KB13 GRADES homeRun={stored.homers} more=1.25m timing={stored.AddedTime(false):F3}s spin={stored.PitchCurve} revision={stored.revision}");
            Snap("armNew");break;
        default:Finish03();break;
        }
    }
}
}
#endif
