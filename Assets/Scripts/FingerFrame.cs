using UnityEngine;
namespace KickAndBall {
public sealed partial class Game {
    readonly struct FingerSample {
        public readonly int id,mode;
        public readonly Vector2 point;
        public FingerSample(int id,int mode,Vector2 point){
            this.id=id;this.mode=mode;this.point=point;
        }
    }
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
    FingerSample[] qaPointerBatch;
#endif
    FingerSample PollFinger(int i){
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
        if(qaPointerBatch!=null)return qaPointerBatch[i];
#endif
        var t=Input.GetTouch(i);
        int mode=t.phase==TouchPhase.Began?0:t.phase==TouchPhase.Ended?2:t.phase==TouchPhase.Canceled?3:1;
        Vector2 p=new Vector2((t.position.x-dx)/scale,(Screen.height-t.position.y-dy)/scale);
        return new FingerSample(t.fingerId,mode,p);
    }
    bool AcceptRetry=>!paused&&(pitchMode?phase==Phase.Ready:phase==Phase.Roll);
    void PointerFrame(int count){
        int prior=finger;
        if(prior>=0){
            bool found=false;
            for(int i=0;i<count;i++){
                var a=PollFinger(i);
                if(a.id!=prior)continue;
                found=true;
                bool retry=AcceptRetry;
                Touch(a.point,a.mode);
                if(a.mode<2)return;
                finger=-1;
                // A live pitch may accept another newly pressed thumb after
                // an interrupted or deliberately cancelled stroke. Never pass
                // a completed kick or a menu action into the next scene.
                if(!retry||!AcceptRetry)return;
                break;
            }
            CheckPointer(found);
        }
        // A stationary finger that was already down cannot take ownership.
        // A new Began is eligible in either order within the polling frame.
        for(int i=0;i<count;i++){
            var a=PollFinger(i);
            if(a.mode!=0||a.id==prior)continue;
            finger=a.id;Touch(a.point,0);return;
        }
    }
}
}
