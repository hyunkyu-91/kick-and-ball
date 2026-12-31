using System;
using UnityEngine;

namespace KickAndBall {
public sealed partial class Game {
    const int HitMs=34, GapMs=62, EchoMs=42;
#if UNITY_ANDROID && !UNITY_EDITOR
    AndroidJavaClass pulse;
    bool motorReady;
    void PrepareMotor() {
        if(motorReady)return;
        try {
            if(pulse==null)pulse=new AndroidJavaClass("kr.mintpark.kickandball.KickPulse");
            using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))
                motorReady=pulse.CallStatic<bool>("prepare",activity,HitMs,GapMs,EchoMs);
        } catch(Exception e){ DisableMotor(e); }
    }
    void DisableMotor(Exception e) {
        motorReady=false;
        pulse?.Dispose(); pulse=null;
        Debug.LogWarning("Haptics unavailable. "+e.Message);
    }
    void OnApplicationFocus(bool focused){
        if(!focused)OnApplicationPause(true);
        else if(feedback&&!motorReady)PrepareMotor();
    }
    void SendPulse(bool pair){
        if(!motorReady)return;
        try {pulse.CallStatic("play",pair);}
        catch(Exception e){DisableMotor(e);}
    }
    void StopMotor(){
        if(!motorReady)return;
        try {pulse.CallStatic("cancel");}
        catch(Exception e){DisableMotor(e);}
    }
#else
    void PrepareMotor(){}
    void SendPulse(bool pair){}
    void StopMotor(){}
#endif
    void OnDestroy(){
        ReleaseOpening18();
        ReleaseCloseClay19();
        ReleasePortraits19();
        ReleasePhoto20();
        ReleaseLook17();
        hero?.Dispose();diamond?.Dispose();
        if(matchBall!=null)Destroy(matchBall);
        if(trailInk!=null)Destroy(trailInk);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        CloseRecorder();
#endif
        StopMotor();
#if UNITY_ANDROID && !UNITY_EDITOR
        pulse?.Dispose();
#endif
        if(comic!=null)Destroy(comic);
        if(scoutGround!=null)Destroy(scoutGround);
        ReleaseWardrobe();
        if(uniformDye!=null)Destroy(uniformDye);
        foreach(var ramp in ramps)if(ramp!=null)Destroy(ramp);
    }
    void KickPulse(bool pair){
        if(!feedback)return;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        if(qa)Debug.Log(pair?$"KB02 HAPTIC_REQUEST {HitMs}/{GapMs}/{EchoMs} (simulation)":"KB02 HAPTIC_REQUEST 18 (simulation)");
#endif
        SendPulse(pair);
    }
}
}
