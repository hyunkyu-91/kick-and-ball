#if UNITY_EDITOR
using UnityEngine;
namespace KickAndBall {
public sealed partial class Game {
    // The badge and game totals below are a constructed profile for input tests only.
    bool CheckMenuFlow(){
        if(scenario=="interface")return InterfaceTour();
        if(scenario=="menuedge")return CheckMenuEdges();
        if(scenario!="menuflow")return false;
        if(clock>8){Check03(false,"menu flow timeout "+stage+" "+phase);Finish03();return true;}
        if(stage==0&&age>.45f){
            book=RecordBook.Start(1,80);gameNo=1;points=80;
            book.hits=book.homers=4;book.rbis=4;book.badges=1;
            StartMatch();StageMatch();stage++;
        }else if(stage==1&&age>.52f){
            Check03(book.Owns(4)&&book.Bank==2&&book.equipped==0,"constructed HR title");
            Snap("final");stage++;
        }else if(stage==2&&age>.84f){
            Tap(157,Bottom-182);stage++;
        }else if(stage==3&&age>.085f){
            Tap(157,Bottom-182);
            Debug.Log($"KB10 REPEAT book page={phase} title={book.equipped} rev={book.revision}");
            Check03(phase==Phase.Clubhouse&&book.equipped==0&&book.revision==1,"second press equipped a badge");
            Snap("book");stage++;
        }else if(stage==4&&age>.62f){
            Tap(145,354);stage++;
        }else if(stage==5&&age>.76f){
            Tap(145,354);
            Debug.Log($"KB10 REPEAT train force={book.force} left={book.Bank} rev={book.revision}");
            Check03(book.force==1&&book.Bank==1&&book.revision==2,"two training debits");
            Snap("train");stage++;
        }else if(stage==6&&age>1.24f){
            BackToTitle();stage++;
        }else if(stage==7&&age>.48f){
            Tap(81,topPad+52);stage++;
        }else if(stage==8&&age>.09f){
            Tap(81,topPad+52);
            Debug.Log($"KB10 REPEAT profile page={phase}");
            Check03(phase==Phase.Clubhouse,"double click closed the profile");
            stage++;
        }else if(stage==9&&age>.48f){
            BackToTitle();StartMatch();Tap(-10,275);
            Debug.Log($"KB10 REPEAT gutter page={phase} order={m.LastOrder} mine={m.Mine}");
            Check03(phase==Phase.Auto&&!m.Mine&&m.LastOrder==0,"off-screen click advanced game");
            Tap(227,Bottom-87);
            Check03(phase==Phase.Ready&&m.Mine,"skip button no longer works");
            stage++;
        }else if(stage==10&&age>.19f)Finish03();
        return true;
    }
    double edgeStarted;
    bool CheckMenuEdges(){
        if(stage==0&&clock<.4f)return true;
        var entry=LobbyFace(LobbyItem.Player).center;
        var begin=LobbyFace(LobbyItem.Match).center;
        Vector2 ScreenAt(Vector2 p)=>new Vector2(dx+p.x*scale,Screen.height-dy-p.y*scale);
        void InputAt(Vector2 p,int mouse,bool back=false,bool space=false)=>
            DispatchInput(back,space,false,false,false,0,mouse==0?MouseFrame.Down:MouseFrame.Up,ScreenAt(p));
        if(stage==0){
            Debug.Log($"KB10 EDGE screen {Screen.width}x{Screen.height} scale={scale} inset={topPad} origin={dx},{dy}");
            foreach(var r in new[]{entry,begin,LobbyFace(LobbyItem.Practice).center,LobbyFace(LobbyItem.Sound).center})
                Check03((PointOnPitch(ScreenAt(r))-r).sqrMagnitude<.0001f,"screen location mismatch");
            foreach(float travel in new[]{42.1f,42f,41.9f}){
                Touch(entry,0);Touch(entry+Vector2.right*travel,1);Touch(entry,2);
                Debug.Log($"KB10 EDGE travel {travel:F1} {phase}");
                Check03((travel>42&&phase==Phase.Title)||(travel<=42&&phase==Phase.Clubhouse),"movement boundary");
                if(phase!=Phase.Title)Keys(true,false,false,false,false);
            }
            DispatchInput(false,false,false,false,false,0,MouseFrame.Down|MouseFrame.Up,ScreenAt(entry));
            Check03(phase==Phase.Clubhouse&&!pressed,"down and up in one snapshot");
            Debug.Log("KB10 EDGE simultaneous down/up triggered a single action");
            Keys(true,false,false,false,false);
            InputAt(begin,0);
            DispatchInput(false,false,false,false,false,0,MouseFrame.None,ScreenAt(begin));
            Check03(phase==Phase.Title&&!pressed,"missing mouse release was kept");
            InputAt(begin,0);
            InputAt(begin,2,false,true);
            Check03(phase==Phase.Auto&&!pressed&&m.LastOrder==0,"Space and release advanced two pages");
            while(!m.Mine)m.Auto();
            Ready();
            var launch=new Vector2(270,Bottom-105);
            InputAt(launch,0,true,true);
            Check03(paused&&!pressed&&phase==Phase.Ready&&pitchNo==0,"escape + start");
            InputAt(launch,2,true);
            Check03(!paused&&!pressed&&phase==Phase.Ready,"mouse released on resume");
            InputAt(launch,0,false,true);
            Check03(!pressed&&!aiming&&phase==Phase.Roll&&pitchNo==1,"space + launch started a swipe");
            InputAt(launch,2);
            Check03(!pressed&&!aiming&&phase==Phase.Roll&&pitchNo==1,"release leaked to pitch");
            BackToTitle();OpenStaff();Go(Phase.Title);
            // Test the ordinary wall clock route with the simulation frozen.
            testUnscaledMenu=true;Time.timeScale=0;edgeStarted=MenuNow;
            GuardTransition(Phase.Staff,false,book.Bank,entry);
            Check03(BlockSecondPress(entry)&&BlockSecondPress(entry+Vector2.right*55.9f)&&
                !BlockSecondPress(entry+Vector2.right*56)&&!BlockSecondPress(entry+Vector2.right*56.1f),"near boundary");
            Touch(entry,0);Check03(!pressed,"unguarded second down");stage++;
        }else if(stage==1&&MenuNow-edgeStarted>.34){
            Check03(Time.timeScale==0&&!BlockSecondPress(entry),"guard stuck while time paused");
            Touch(entry,2);Check03(phase==Phase.Title&&!pressed,"held second click leaked");
            Debug.Log($"KB10 EDGE unscaled={MenuNow-edgeStarted:F3}s paused={Time.timeScale} keyboard, pointer and radius OK");
            Time.timeScale=1;testUnscaledMenu=false;Finish03();
        }
        return true;
    }
    // Fast visual review. Only the last game uses prescribed outcomes.
    float nextPanel;
    bool InterfaceTour(){
        if(clock>26){Check03(false,"interface timeout "+stage+" "+phase);Finish03();return true;}
        // Simulation time is deliberately stationary while the pause sheet is up.
        if(!paused&&(clock<.45f||clock<nextPanel))return true;
        nextPanel=clock+.52f;
        void See(Phase page,string id){
            Check03(phase==page,id+" expected "+page+" got "+phase);
            Snap(id);
        }
        void Back()=>Keys(true,false,false,false,false);
        switch(stage++){
            case 0:See(Phase.Title,"lobby");break;
            case 1:TapLobby(LobbyItem.Player);break;
            case 2:See(Phase.Clubhouse,"player");break;
            case 3:Back();TapLobby(LobbyItem.Derby);break;
            case 4:See(Phase.DriveHub,"derby");break;
            case 5:Back();TapLobby(LobbyItem.Clutch);break;
            case 6:See(Phase.Rallies,"ninth");break;
            case 7:Back();TapLobby(LobbyItem.Practice);break;
            case 8:See(Phase.Ready,"practice");break;
            case 9:
                Back();Check03(paused,"practice pause");
                bool prior=feedback;
                Tap(140,482);Check03(prior==feedback&&paused,"PC instruction had a hidden action");
                Snap("pause");break;
            case 10:Tap(269,695);TapLobby(LobbyItem.Staff);break;
            case 11:See(Phase.Staff,"coach");break;
            case 12:Tap(393,StaffTop);Snap("roles");break;
            case 13:Tap(267,Bottom-74);break;
            case 14:See(Phase.Title,"pitchTitle");break;
            case 15:TapLobby(LobbyItem.Practice);break;
            case 16:See(Phase.Ready,"bullpen");break;
            case 17:Back();Tap(270,695);TapLobby(LobbyItem.Staff);break;
            case 18:Tap(147,StaffTop);Tap(268,Bottom-74);break;
            case 19:TapLobby(LobbyItem.Match);break;
            case 20:See(Phase.Auto,"auto");break;
            case 21:if(phase==Phase.Auto)Tap(142,Bottom-83);break;
            case 22:See(Phase.Ready,"kick");break;
            case 23:Back();Tap(270,695);break;
            case 24:Check03(HasResume,"journal");See(Phase.Title,"continue");break;
            case 25:Tap(270,Bottom-91);Check03(confirmLoss,"ask first");Snap("confirm");break;
            case 26:
                var drop=new Vector2(391,Bottom-206);
                Touch(drop,0);Back();Touch(drop,2);
                Check03(!confirmLoss&&HasResume&&phase==Phase.Title,"release leaked from cancelled drop");
                Tap(270,Bottom-206);StageMatch();break;
            case 27:See(Phase.Final,"score");break;
            case 28:Tap(413,ResultCredit.center.y-31);Check03(breakdown,"show credit");Snap("credit");break;
            case 29:Back();Tap(AwardRow.center.x,AwardRow.center.y);break;
            case 30:See(Phase.Clubhouse,"honours");break;
            case 31:Tap(145,354);Check03(rwTraining&&book.Bank==1&&book.force==0,"preview");break;
            case 32:Tap(TrainApply.center.x,TrainApply.center.y);Check03(book.force==1&&book.Bank==0,"train");break;
            case 33:See(Phase.Clubhouse,"strength");break;
            case 34:Back();Check03(!rwTraining,"close preview");break;
            case 35:Back();Back();Check03(phase==Phase.Final,"rapid back must stop at results");break;
            case 36:Back();break;
            case 37:See(Phase.Title,"grown");break;
            case 38:TapLobby(LobbyItem.Series);break;
            case 39:Tap(270,Bottom-74);break;
            case 40:See(Phase.Series,"series");break;
            default:Finish03();break;
        }
        return true;
    }
}
}
#endif
