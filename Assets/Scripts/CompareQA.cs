#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    float compareNext,compareStart;
    string deskProfile;
    int compareId;
    void CompareQA(){
        if(!qa||!isolatedProfile){Check03(false,"isolated profile");Finish03();return;}
        if(clock<.52f||clock<compareNext)return;
        if(clock>40){Check03(false,"compare timeout");Finish03();return;}
        void Press(Rect r)=>Tap(r.center.x,r.center.y);
        var pin=new Vector2(270,Bottom-119);
        void Mouse(Vector2 p,MouseFrame action)=>DispatchInput(false,false,false,false,false,0,action,
            new Vector2(dx+scale*p.x,Screen.height-dy-scale*p.y));
        compareNext=clock+.56f;
        switch(compareId++){
            case 0:
                Check03(phase==Phase.Title&&book.Bank==0,"start");Press(RWNav(0));break;
            case 1:
                Snap("entry");Press(TryoutButton);break;
            case 2:
                Check03(rwTraining&&trialOpen&&testKicks[0].result==Result.FlyOut&&!testKicks[1].Homer&&testKicks[2].Homer,"90m same sample");
                Check03(book.Bank==0&&book.force==0&&book.touch==0,"free at zero");
                compareNext=clock+.63f;break;
            case 3:Snap("example");break;
            case 4:
                Press(TrialPlay);Check03(trialLive&&!trialGrab,"tap enters trial");compareStart=clock;compareNext=clock+.7f;break;
            case 5:
                Snap("feed");compareNext=compareStart+1.4f-.002f;break;
            case 6:
                Mouse(pin,MouseFrame.Down);compareNext=clock;break;
            case 7:
                float u=Clamp01((clock-compareStart-1.4f+.001f)*5);
                Mouse(pin+Vector2.down*(u*239),u>=1?MouseFrame.Up:MouseFrame.Held);
                if(u<1){compareNext=clock;compareId--;break;}
                Check03(trialManual&&!trialLive&&testKicks[0].Homer&&book.Bank==0,"mouse-driven homer");break;
            case 8:Snap("movement");break;
            case 9:Snap("mine");break;
            case 10:
                Press(TrialPlay);compareNext=clock+2.14f;break;
            case 11:
                Check03(trialBad&&!trialLive&&book.Bank==0,"miss penalty leaked");Snap("late");break;
            case 12:
                Press(TrialSlot(2));
                Check03(!trialOpen&&rwTraining&&rwTechnical&&book.Bank==0,"no points spent on choice");
                Press(TrainApply);Check03(rwTraining,"double tap");break;
            case 13:
                Keys(true,false,false,false,false);Check03(!rwTraining,"keyboard");
                book.games=gameNo=1;
                Check03(Save()&&Save()&&book.Bank==1,"two generations");
                deskProfile=ReviewProfile();break;
            case 14:
                Press(RWNav(0));
                Mouse(new Vector2(157,Bottom-149),MouseFrame.Down);
                break;
            case 15:
                Mouse(new Vector2(157,Bottom-149),MouseFrame.Up);
                Check03(ReviewProfile()==deskProfile&&book.Bank==1,"held repeat after opening");
                Press(TryoutButton);break;
            case 16:
                Press(TrialPlay);Mouse(pin,MouseFrame.Down);Check03(trialGrab,"holding");break;
            case 17:
                Keys(true,false,false,false,false);
                Mouse(TrainApply.center,MouseFrame.Up);
                Check03(!trialOpen&&rwTraining&&ReviewProfile()==deskProfile,"stale release or trial modified files");
                break;
            case 18:Press(TryoutButton);break;
            case 19:
                Press(TrialClose);
                Mouse(new Vector2(420,Bottom-100),MouseFrame.Down);
                break;
            case 20:
                Mouse(new Vector2(420,Bottom-100),MouseFrame.Up);
                Check03(!trialOpen&&rwTraining&&ReviewProfile()==deskProfile&&book.Bank==1,"held repeat on exit");
                Press(TrainBack);break;
            case 21:Press(RWNav(2));break;
            case 22:Tap(393,StaffTop);break;
            case 23:Tap(213,StaffTop+173);break;
            case 24:Tap(270,Bottom-74);break;
            case 25:Check03(phase==Phase.Title&&trialArm,"pitcher role");Press(RWNav(0));break;
            case 26:Press(TryoutButton);break;
            case 27:
                Check03(trialOpen&&trialArm&&testThrows[1].speed>testThrows[0].speed&&testThrows[2].bend>testThrows[0].bend,"throw strength and spin");
                Snap("throw");break;
            case 28:Snap("curve");break;
            case 29:
                Press(TrialPlay);Mouse(pin,MouseFrame.Down);compareNext=clock;compareStart=clock;break;
            case 30:
                float v=Clamp01((clock-compareStart)*4);
                var curl=new Vector2(94*v*v*v-99*v,-240*v);
                Mouse(pin+curl,v>=1?MouseFrame.Up:MouseFrame.Held);
                if(v<1){
                    if(v>.58f&&v<.76f)Snap("throwAim");
                    compareId--;compareNext=clock;break;
                }
                Check03(trialManual&&!trialLive&&testThrows[0].Curved&&Abs(testThrows[0].Target-testThrows[2].Target)<.0001f,"gesture arc changed target");break;
            case 31:Snap("manual");break;
            case 32:Press(TrialSlot(1));Check03(!trialOpen&&rwTraining&&!rwTechnical&&ReviewProfile()==deskProfile,"paid compare");break;
            case 33:Press(TrainApply);Press(TrainApply);break;
            case 34:
                Check03(book.force==1&&book.touch==0&&book.Bank==0&&new BookStore(Path.Combine(qaDir,"Player02")).Read().force==1,"single paid training");
                Snap("done");Debug.Log("KB13 TRIAL PASS preview, mouse kick, timeout, escape, curve, untouched disk, single debit");break;
            default:Finish03();break;
        }
    }
}
}
#endif
