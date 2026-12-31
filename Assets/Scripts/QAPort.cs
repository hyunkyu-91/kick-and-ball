using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
    int frame,take;bool demo,record;
    bool logicOnly;
    string signal,shotPath;
    int testTop,testBottom;
    void InitQA(){
        int.TryParse(Arg("-testTop"),out testTop);
        int.TryParse(Arg("-testBottom"),out testBottom);
        if(testTop+testBottom>0)Debug.Log($"KB05 INSET fakeTop={testTop} fakeBottom={testBottom}");
        demo=Arg("-demo")=="yes"; packedMovie=Arg("-record")=="packed";record=packedMovie||Arg("-record")=="yes";
        signal=Path.Combine(qaDir,"input.txt");shotPath=Path.Combine(qaDir,"frames");
        if(record){Directory.CreateDirectory(shotPath);Time.captureFramerate=Arg("-fps")=="60"?60:30;}
        if(Arg("-cuts")=="yes"){
            cuts=true;demo=false;
            Time.captureFramerate=Arg("-fps")=="60"?60:Arg("-fps")=="15"?15:Arg("-fps")=="20"?20:30;
            Debug.Log("KB03 CAPTURE "+Time.captureFramerate);
            contactInterrupt=Arg("-interrupt")=="yes";
            Application.logMessageReceived+=TrackErrors;
        }
        if(record)File.WriteAllText(Path.Combine(qaDir,"fps.txt"),Time.captureFramerate.ToString());
        if(packedMovie)StartCoroutine(RecordPixels());
        if(Arg("-sweep")=="yes"){demo=false;sweep=true;}
        if(Arg("-check")=="yes")CheckKicks();
        EnableSeries();
        logicOnly=qa&&isolatedProfile&&Application.isBatchMode&&Arg("-kbLogic")=="yes"&&
            !record&&!demo&&!cuts&&!string.IsNullOrEmpty(scenario);
        if(logicOnly){
            Application.targetFrameRate=-1;
            Debug.Log("KB13 isolated logic run. No visual captures, fixed step "+Time.captureFramerate);
        }
    }
    void CheckKicks(){
        string f=Path.Combine(qaDir,"balance.csv");
        using(var w=new StreamWriter(f)){
            w.WriteLine("level,timing,x,y,duration,distance,angle,result");
            int total=0,h1=0,h10=0;
            for(int i=-30;i<=30;i++)for(int x=-240;x<=240;x+=20)for(int d=60;d<=240;d+=30){
                var a=Kick.Solve(i*.01f,new Vector2(x,-d),.215f,0,1);
                var b=Kick.Solve(i*.01f,new Vector2(x,-d),.215f,0,10);
                if(a.distance>b.distance+.001f||a.Homer&&!b.Homer)Debug.LogError("Nonmonotonic kick distance");
                if(a.Homer)h1++;if(b.Homer)h10++;total++;
                w.WriteLine($"1,{i},{x},{d},215,{a.distance:F2},{a.angle:F2},{a.result}");
                w.WriteLine($"10,{i},{x},{d},215,{b.distance:F2},{b.angle:F2},{b.result}");
            }
            Debug.Log($"KB SAMPLES {total} HR1 {h1} HR10 {h10}");
        }
    }
    void Tap(float x,float y){ Touch(new Vector2(x,y),0);Touch(new Vector2(x,y),2); }
    void TapLobby(LobbyItem id){
        Check03(phase==Phase.Title&&!HasResume,"expected main lobby for "+id);
        var center=LobbyFace(id).center;
        Tap(center.x,center.y);
    }
    void Snap(string k){if(logicOnly||record&&k!="home")return;ScreenCapture.CaptureScreenshot(Path.Combine(qaDir,k+".png"));}
    bool QAControl(){
        if(frame++==0){Snap("home");return false;}
        if(record&&!packedMovie)ScreenCapture.CaptureScreenshot(Path.Combine(shotPath,"frame"+frame.ToString("D5")+".png"));
        if(frame%6==0||demo){
            if(frame%6==0)File.WriteAllText(Path.Combine(qaDir,"state.txt"),$"{phase} {age:F3} {m?.Inning} {m?.Away}-{m?.Home} PA {m?.PA} {result} paused={paused} {point:F3} {lane:F2} {clock:F2}");
            if(File.Exists(signal)){
                string cmd;
                try{cmd=File.ReadAllText(signal).Trim();File.Delete(signal);}catch(IOException){return false;}
                foreach(string line in cmd.Split('\n')){
                    var a=line.Trim().Split(' ');
                    if(a[0]=="exit"){
#if UNITY_EDITOR
                        Finish03();
#else
                        Application.Quit();
#endif
                    }
                    if(a[0]=="snap")Snap(Path.GetFileName(a[1]));
                    if(a[0]=="tap")Tap(float.Parse(a[1]),float.Parse(a[2]));
                    if(a[0]=="demo")demo=true;
                    if(a[0]=="swipe"){targetX=float.Parse(a[1]);targetY=float.Parse(a[2]);timing=float.Parse(a[3]);gesture=true;}
                }
            }
        }
        if(scenario=="debutLens21"){LensQA21();return true;}
        if(cuts)CheckCuts();
        if(sweep)Sweep();
        if(scenario=="call21"||scenario=="callArm21"||scenario=="callOut21"||scenario=="callHomer21"||
           scenario=="callArmHR21"||scenario=="skipKick21"||scenario=="skipArm21"||scenario=="crossKick21"||scenario=="crossArm21"||
           scenario=="callArmOut21"||scenario=="callArmFly21"||scenario=="callFly21"||scenario=="callThrough21"||
           scenario=="beforeKick21"||scenario=="beforeArm21"||scenario=="pauseKick21"||scenario=="pauseArm21"){
            ResumeCallQA21();return true;
        }
        CampaignQA();
        if(demo&&clock>1.4f){
            if(phase==Phase.Title)TapLobby(LobbyItem.Match);
            else if(phase==Phase.Auto&&age>.88f&&!quick)Tap(415,Bottom-87);
            else if(offerCall){if(age>.98f)Tap(213,callY);}
            else if((phase==Phase.Ready&&age>.86f)||(phase==Phase.Roll&&!gesture&&age<.15f&&!outside)){
                if(phase==Phase.Ready)Tap(270,Bottom-119);
                if(outside)return false;
                var d=new[]{new Vector2(-30,83),new Vector2(99,182),new Vector2(-100,203),new Vector2(0,234),new Vector2(55,178)}[take%5];
                timing=take==0?.136f:take==1?.048f:take==3?-.012f:take==4?.083f:0;targetX=d.x;targetY=d.y;take++;gesture=true;
            }else if(phase==Phase.Final&&age>2.25f)Application.Quit();
        }
        if(phase==Phase.Roll&&gesture){
            float stroke=.206f*(1-.47f*slowed);
            float t=(age-point-timing+stroke)/stroke;
            if(t>=0){
                Vector2 v=new Vector2(270,Bottom-128)+new Vector2(targetX,-targetY)*Clamp01(t);
                if(!pressed)Touch(new Vector2(270,Bottom-128),0);
                Touch(v,t<1?1:2);
                if(t>=1)gesture=false;
            }
        }
        if(demo&&clock>95)Application.Quit();
        return false;
    }
    bool cuts,contactInterrupt;
    int savedFrame,interruptState;
    float savedAge;
    int cutErrors;
    void TrackErrors(string message,string stack,LogType type){
        if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)cutErrors++;
    }
    int testStep;
    bool cutPaused;
    int pauseFrame,freeze;
    float hold;
    void CheckCuts(){
        if(clock>45||frame>3500){Debug.LogError($"KB02 Timeout: {testStep}");Application.Quit(3);return;}
        if(clock<.4f)return;
        if(testStep==0){
            TapLobby(LobbyItem.Practice);Tap(120,topPad+46);
            testStep++;
        }
        if(testStep==1&&phase==Phase.Ready&&age>.24f){
            Tap(270,Bottom-119);
            targetX=-57;targetY=213;timing=-.012f;gesture=true;testStep++;return;
        }
        if(testStep==2&&IsHomer){
            // Suspend once just before and once just after the very first contact.
            if(contactInterrupt&&interruptState<2){
                if(!paused&&age+.00001f>=Contact){
                    savedFrame=frame;savedAge=age;
                    OnApplicationPause(true);
                    Debug.Log($"KB02 SUSPEND {interruptState} age={age:F3} contact={contactStamp:F3} frame={frame}");
                    return;
                }
                if(paused){
                    if(frame-savedFrame<8)return;
                    if(age!=savedAge||((contactStamp<0)!=(interruptState==0)))Debug.LogError("KB02 contact drift on pause");
                    OnApplicationPause(false);Tap(270,596);
                    Debug.Log($"KB02 RESUME {interruptState} age={age:F3} contact={contactStamp:F3} frame={frame}");
                    interruptState++;
                }
            }
            if(contactStamp<0&&age+.00001f<Contact)Snap("approach");
            if(contactStamp<0&&age+.00001f>=Contact)Snap("strike");
            if(Beat>=0&&Beat<Stop&&freeze<4){Snap("freeze"+freeze);freeze++;}
            if(Beat>.34f&&Beat<Second)Snap("pitcher");
            if(Beat>.60f&&Beat<Third)Snap("pair");
            if(cue==3&&Beat>.92f&&!cutPaused){
                Snap("triple");cutPaused=true;
                return;
            }
            if(cutPaused&&pauseFrame==0){
                pauseFrame=frame;hold=Beat;OnApplicationPause(true);
                Debug.Log($"KB02 PAUSE beat={Beat:F3} frame={frame}");
                return;
            }
            if(paused&&frame>=pauseFrame+14){
                if(Abs(Beat-hold)>.001f)Debug.LogError("KB02 pause drift");
                OnApplicationPause(false);Tap(270,596);
                Debug.Log($"KB02 CONTINUE beat={Beat:F3} frame={frame}");
                if(paused)Debug.LogError("KB02 failed to return to the shot");
                Tap(482,topPad+54);Tap(120,Bottom-77);
                if(phase!=Phase.Impact||paused)Debug.LogError("KB02 hidden control");
                testStep++;
            }
        }
        if(testStep==3&&phase==Phase.Recap&&age>.82f){
            if(trial!=1||trialHR!=1||m.PA!=0)Debug.LogError("KB02 duplicate or missing practice HR");
            Snap("landed");testStep++;return;
        }
        if(testStep==4&&phase==Phase.Recap){
            Tap(480,topPad+50);feedback=false;Tap(105,402);Tap(270,596);
            if(!muted||feedback)Debug.LogError("KB02 option failure");
            Tap(270,Bottom-67);
            Tap(270,Bottom-119);targetX=57;targetY=213;timing=-.012f;gesture=true;
            testStep++;
        }
        if(testStep==5&&IsHomer&&cue==3&&Beat>.99f){Snap("silent");testStep++;}
        if(testStep==6&&phase==Phase.Recap&&age>.56f){
            if(trial!=2||trialHR!=2||feedback||!muted)Debug.LogError("KB02 second homer");
            Tap(480,topPad+50);feedback=true;Tap(105,402);Tap(270,596);
            Tap(120,topPad+48);Tap(270,Bottom-67);Tap(270,Bottom-119);
            targetX=80;targetY=203;timing=-.012f;gesture=true;testStep++;
        }
        if(testStep==7&&phase==Phase.Recap&&age>.52f){
            if(contactInterrupt&&interruptState!=2)Debug.LogError("KB02 missed interruption");
            if(trial!=3||trialHR!=2||kick.Homer||Level!=1||!feedback||muted||kick.quality<.91f)Debug.LogError("KB02 non-homer guard");
            if(cutErrors==0)Debug.Log("KB02 CUTS PASSED 2 HR + 1 perfect non-HR, pause, mute, vibration, practice totals");
            Application.logMessageReceived-=TrackErrors;
            Application.Quit(cutErrors==0?0:3);testStep++;
        }
    }
    bool sweep;
    int check;
    void Sweep(){
        // Exercise actual tap and stroke handlers. These are scripted inputs, never recorded results.
        if(clock>50){Debug.LogError("KB sweep timeout "+check);Application.Quit(3);}
        if(clock<.6f)return;
        if(check==0){TapLobby(LobbyItem.Practice);check++;}
        else if(check==1&&phase==Phase.Ready&&age>.35f){if(age<.47f){if(frame%6==0)Snap("training");return;}Tap(270,Bottom-119);check++;}
        else if(check==2&&phase==Phase.Roll&&age>.45f){
            Tap(484,topPad+55);if(!paused)Debug.LogError("pause not active");check++;
        }
        else if(check==3&&paused&&frame%12==0){Snap("pause");check++;}
        else if(check==4&&frame%12==0){
            Tap(100,402);Tap(105,484);if(!muted||!feedback)Debug.LogError("pause hint changed PC settings");
            Tap(100,402);Tap(105,484);Tap(245,598);check++;
        }
        else if(check==5&&phase==Phase.Roll&&!paused){
            gesture=true;targetX=-57;targetY=213;timing=-.013f;check++;
        }
        else if(check==6&&phase==Phase.Recap&&age>.5f){
            Snap("compare1"); Debug.Log("KB LV1 "+kick.distance);check++;
        }
        else if(check==7&&phase==Phase.Recap&&age>.86f){Tap(141,topPad+55);Tap(250,Bottom-63);check++;}
        else if(check==8&&phase==Phase.Ready&&age>.34f){
            if(Level!=10)Debug.LogError("change level failed");
            Tap(270,Bottom-116);gesture=true;targetX=-57;targetY=213;timing=-.013f;check++;
        }
        else if(check==9&&phase==Phase.Recap&&age>.85f){
            Snap("compare10"); Debug.Log("KB LV10 "+kick.distance);check++;
        }
        else if(check==10&&phase==Phase.Recap&&age>1.1f){
            Tap(484,topPad+55);Tap(250,695);if(phase!=Phase.Title||points!=0)Debug.LogError("practice contaminated save");
            TapLobby(LobbyItem.Match);check++;
        }
        else if(check==11&&phase==Phase.Auto&&age>.29f){Tap(176,Bottom-89);check++;}
        else if(check==12&&phase==Phase.Ready&&age>.4f){if(age<.56f){if(frame%6==0)Snap("ready");return;}Tap(275,Bottom-118);check++;}
        else if(check==13&&phase==Phase.Ready&&m.PA==1){
            if(m.AB!=1||m.Hits!=0||m.Inning<=1)Debug.LogError("strikeout follow-through failed");
            Debug.Log("KB SWEEP PASS pause sound vibrate level comparison no practice reward skip to player full count strikeout next inning");
            Application.Quit();check++;
        }
    }
    float targetX,targetY,timing;
    bool gesture;
#else
    bool QAControl()=>false;
#endif
}
}
