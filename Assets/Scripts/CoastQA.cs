#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using UnityEngine;
namespace KickAndBall {
public sealed partial class Game {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    void CheckCoastIO(){
        if(!qa||!isolatedProfile){Check03(false,"sandbox required");Finish03();return;}
        try{
            string dest=System.IO.Path.Combine(qaDir,"journal-retry-test.txt");
            string staged=dest+".next";
            System.IO.File.WriteAllText(dest,"previous");
            System.IO.File.WriteAllText(staged,"current");
            void Block(int step){throw new System.IO.IOException("simulated unavailable destination");}
            bool reported=false;
            try{PromoteJournal(staged,dest,"current",Block);}
            catch(System.IO.IOException){reported=true;}
            Check03(reported&&System.IO.File.ReadAllText(dest)=="previous"&&System.IO.File.ReadAllText(staged)=="current","previous checkpoint preservation");
            int retries=PromoteJournal(staged,dest,"current",n=>{if(n<2)Block(n);});
            Check03(retries==2&&System.IO.File.ReadAllText(dest)=="current","retry recovery");
            book.games=gameNo=3;book.xp=points=321;level=book.Level;
            Check03(Save()&&book.Bank==3,"three sessions");
            string snapshot=JsonUtility.ToJson(book);
            var open=RWNav(0).center;
            Tap(open.x,open.y);
            Check03(rwTraining,"training route");
            rwDebounce=0;
            var go=RWStart.center;
            store.QABeforeSwap=()=>Block(0);
            try{Tap(go.x,go.y);}finally{store.QABeforeSwap=null;}
            RecordBook Reload()=>new BookStore(System.IO.Path.Combine(profileRoot,"Player02")).Read();
            Check03(message.Contains("저장 실패")&&JsonUtility.ToJson(book)==snapshot&&JsonUtility.ToJson(Reload())==snapshot&&rwTrainAt<0,"failed training rolls back");
            lastMenuSpot=Vector2.zero;nextMenuPress=0;
            Tap(go.x,go.y);
            Check03(book.Bank==2&&book.force==1&&rwTrainAt>=0,"successful retry");
            // Bypass general menu throttling and exercise the training guard itself.
            var before=JsonUtility.ToJson(book);
            clock+=.53f;lastMenuSpot=Vector2.zero;nextMenuPress=0;
            Tap(go.x,go.y);
            Check03(before==JsonUtility.ToJson(book)&&before==JsonUtility.ToJson(Reload())&&book.Bank==2,"repeat with points remaining");
            clock+=1.12f;Tap(go.x,go.y);
            Check03(book.Bank==1&&book.force==2&&Reload().force==2,"next intentional training");
            Debug.Log("KB12 retry="+retries+" full rollback checked, bank 3/2/2/1");
        }catch(System.Exception e){Debug.LogException(e);Check03(false,"coast storage audit");}
        Finish03();
    }
#endif
    float nextCoast;
    void CheckCoast(){
        if(!qa||!isolatedProfile){Check03(false,"sandbox required");Finish03();return;}
        if(clock<.72f||clock<nextCoast)return;
        nextCoast=clock+.53f;
        void Press(Rect r)=>Tap(r.center.x,r.center.y);
        Debug.Log($"KB12 flow={stage} page={phase} training={rwTraining} force={book.force} touch={book.touch} bank={book.Bank} role={selectedDuty} style={player.style} hair={player.hair}");
        switch(stage++){
          case 0:
            Check03(Editing&&freshPlayer,"new registration");Snap("create");break;
          case 1:Press(StyleFace(1));break;
          case 2:Press(DyeFace(3,true));break;
          case 3:Snap("custom");break;
          case 4:Press(SignSave);break;
          case 5:
            Check03(phase==Phase.Title&&player.style==1&&player.hair==3,"registered appearance");Snap("career");break;
          case 6:Tap(253,320);break;
          case 7:Snap("turn");break;
          case 8:Snap("returned");break;
          case 9:Press(RWNav(0));break;
          case 10:Check03(rwTraining&&book.Bank==0,"empty training");Snap("power");break;
          case 11:Press(RWControl(true));break;
          case 12:Check03(rwTraining&&rwTechnical,"technique selected");Snap("accuracy");break;
          case 13:Tap(52,53);break;
          case 14:
            Check03(!rwTraining,"back home");
            // Explicitly seed an earned point in this isolated test profile.
            book.games=gameNo=1;book.xp=points=101;level=book.Level;
            Check03(Save()&&book.Bank==1,"training fixture");break;
          case 15:Snap("earned");break;
          case 16:Press(RWGuide);break;
          case 17:Check03(rwTraining,"guide to training");Press(RWControl(true));break;
          case 18:Snap("ready");break;
          case 19:Press(RWStart);break;
          case 20:Press(RWStart);Snap("grown");break;
          case 21:
            Check03(rwTraining&&phase==Phase.Title&&book.Bank==0&&book.touch==1&&book.force==0,"repeated click");
            Check03(new BookStore(System.IO.Path.Combine(profileRoot,"Player02")).Read()?.touch==1,"saved training");
            break;
          case 22:Tap(270,Bottom-50);break;
          case 23:Press(RWNav(1));break;
          case 24:Check03(phase==Phase.Clubhouse,"records");Snap("records");break;
          case 25:Press(BookFooter);break;
          case 26:Press(RWNav(2));break;
          case 27:Check03(phase==Phase.Staff,"assignment");Tap(393,StaffTop);break;
          case 28:Snap("positions");Tap(213,StaffTop+173);break;
          case 29:Tap(270,Bottom-74);break;
          case 30:Check03(phase==Phase.Title&&(int)selectedDuty==2,"relief");Snap("pitcher");break;
          case 31:Press(RWNav(0));break;
          case 32:Check03(rwTraining&&book.touch==1,"pitcher development");Snap("pitchTraining");break;
          case 33:Tap(52,53);break;
          case 34:Press(RWNav(3));break;
          case 35:Check03(phase==Phase.Staff&&seriesCoach,"series role");Tap(270,Bottom-74);break;
          case 36:Check03(phase==Phase.Series,"player series entry");Snap("series");break;
          default:Finish03();break;
        }
    }
}
}
#endif
