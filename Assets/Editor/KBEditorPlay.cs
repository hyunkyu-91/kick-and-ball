using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// QA callbacks are only installed for a dedicated Editor process.
internal static class KBEditorPlay {
    const string Check="KB.EditorCheck";
    static bool Visual=>Array.IndexOf(Environment.GetCommandLineArgs(),"-kbVisual")>=0;

    [MenuItem("KickAndBall/Play in portrait %#k")]
    static void PortraitPlay()=>OpenPark(false);
    [MenuItem("KickAndBall/선수 만들기 및 편집")]
    static void MyPlayer()=>OpenPark(true);
    static void OpenPark(bool edit){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene("Assets/Park.unity");
        Portrait();
        SessionState.SetBool(KickAndBall.Game.OpenLockerOnce,edit);
        EditorApplication.EnterPlaymode();
    }
    static void Portrait(){
        EditorApplication.ExecuteMenuItem("Window/General/Game");
        string[] args=Environment.GetCommandLineArgs();
        int index=Array.IndexOf(args,"-kbView");
        string view=Visual&&index>=0&&index+1<args.Length?args[index+1]:"";
        if(view=="tall")PlayModeWindow.SetCustomRenderingResolution(540,1200,"Kick & Ball 9x20");
        else if(view=="desktop")PlayModeWindow.SetCustomRenderingResolution(486,864,"Kick & Ball desktop");
        else if(view=="small")PlayModeWindow.SetCustomRenderingResolution(360,640,"Kick & Ball compact");
        else if(view=="square")PlayModeWindow.SetCustomRenderingResolution(968,960,"Kick & Ball gutters");
        else PlayModeWindow.SetCustomRenderingResolution(540,960,"Kick & Ball 9x16");
    }
    public static void Run(){
        string[] args=Environment.GetCommandLineArgs();
        int scenario=Array.IndexOf(args,"-kb03"),dir=Array.IndexOf(args,"-kbQA");
        if((!Application.isBatchMode&&!Visual)||scenario<0||scenario+1>=args.Length||dir<0||dir+1>=args.Length)
            throw new InvalidOperationException("Dedicated Editor check with -kbQA and -kb03 required");
        string root=Path.GetFullPath("QA")+Path.DirectorySeparatorChar;
        string output=Path.GetFullPath(args[dir+1]);
        if(!output.StartsWith(root,StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Use an isolated folder inside QA");
        // Let the Editor finish its startup callbacks and first search index
        // before opening the scene and requesting a Play Mode domain reload.
        double earliest=EditorApplication.timeSinceStartup+8.5;
        void WhenIdle(){
            if(EditorApplication.timeSinceStartup<earliest||EditorApplication.isUpdating||EditorApplication.isCompiling)return;
            EditorApplication.update-=WhenIdle;
            try{Begin(args[scenario+1]);}
            catch(Exception ex){Debug.LogException(ex);EditorApplication.Exit(6);}
        }
        EditorApplication.update+=WhenIdle;
    }
    static void Begin(string scenario){
        var scene=EditorSceneManager.OpenScene("Assets/Park.unity");
        if(!scene.isLoaded||UnityEngine.Object.FindAnyObjectByType<KickAndBall.Game>()==null)
            throw new InvalidOperationException("Park has no game");
        if(Visual)Portrait();
        SessionState.SetBool(KickAndBall.Game.OpenLockerOnce,scenario=="lockerlaunch");
        SessionState.SetString(Check,scenario);
        SessionState.SetFloat(Check+".end",(float)EditorApplication.timeSinceStartup+720);
        SessionState.SetInt(Check+".result",-1);
        Listen();
        Debug.Log("KB EDITOR entering Play Mode in "+scene.path);
        EditorApplication.EnterPlaymode();
    }
    [InitializeOnLoadMethod]
    static void Listen(){
        if((!Application.isBatchMode&&!Visual)||SessionState.GetString(Check,"")=="")return;
        Application.logMessageReceived-=Observe;
        Application.logMessageReceived+=Observe;
        EditorApplication.update-=Tick;
        EditorApplication.update+=Tick;
    }
    static void Observe(string message,string trace,LogType kind){
        if(kind==LogType.Exception||kind==LogType.Error||kind==LogType.Assert)
            SessionState.SetInt(Check+".result",4);
        else if(message.StartsWith("KB03 PASS "+SessionState.GetString(Check,"")+" ",StringComparison.Ordinal)
            &&EditorApplication.isPlaying&&SessionState.GetInt(Check+".result",-1)<0)
            SessionState.SetInt(Check+".result",0);
    }
    static void Tick(){
        int result=SessionState.GetInt(Check+".result",-1);
        if(result<0&&EditorApplication.timeSinceStartup<SessionState.GetFloat(Check+".end",0))return;
        SessionState.EraseString(Check);
        EditorApplication.update-=Tick;
        Application.logMessageReceived-=Observe;
        Debug.Log("KB EDITOR Play Mode result "+result);
        EditorApplication.Exit(result<0?5:result);
    }
}
