using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
public sealed partial class Game {
    // Menu actions are committed on release. A rapid second down at the same
    // spot belongs to the page just closed, even when it is held longer.
    Vector2 lastMenuSpot;
    double nextMenuPress,trainAfter;
    bool testUnscaledMenu;
    double MenuNow=>qa&&!testUnscaledMenu?clock:Time.unscaledTimeAsDouble;
    Phase guardedPage;
    bool pressedRelief;
    bool BlockSecondPress(Vector2 p){
        // Reject the *press* throughout a transition. Otherwise a held
        // second click can outlive the delay and spend a token on release.
        if(rwTraining&&!trialOpen&&MenuNow<rwDebounce&&!TrainBack.Contains(p)&&!TrainClose.Contains(p))return true;
        if(Editing&&MenuNow<changedChoiceUntil&&InSigningActions(p))return true;
        if(!paused&&phase==Phase.Clubhouse&&MenuNow<trainAfter&&
            (TrainingFace(true).Contains(p)||TrainingFace(false).Contains(p)))return true;
        return !paused&&phase==guardedPage&&MenuNow<nextMenuPress&&(p-lastMenuSpot).sqrMagnitude<56*56;
    }
    void GuardTransition(Phase old,bool wasPaused,int bank,Vector2 p){
        if(phase==Phase.Clubhouse&&book.Bank<bank)trainAfter=MenuNow+.42;
        if(paused||old==phase&&!wasPaused)return;
        if(!wasPaused&&(old==Phase.Roll||old==Phase.Impact||old==Phase.Field||old==Phase.Auto||old==Phase.Recap&&phase==Phase.Roll))return;
        lastMenuSpot=p;guardedPage=phase;nextMenuPress=MenuNow+.30;
    }
    static Rect Face(float cx,float cy,float w,float h)=>new Rect(cx-w*.5f,cy-h*.5f,w,h);
    bool Tapped(Rect r,Vector2 p)=>r.Contains(start)&&r.Contains(p);
    bool Held(Rect r)=>pressed&&r.Contains(start)&&r.Contains(at)&&menuExcursion<=42*42;
    bool IsOver(Rect r){
        if(!MouseHints||qa)return false;
        Vector2 mouse=Input.mousePosition;
        return r.Contains(new Vector2((mouse.x-dx)/scale,(Screen.height-mouse.y-dy)/scale));
    }
    Rect SpeedFace=>Face(415,Bottom-87,155,60);
    static Rect PauseAudio=>Face(270,402,421,65);
    static Rect PauseResume=>Face(270,598,415,71);
    static Rect PauseBack=>Face(270,695,331,57);
    Rect AdvanceFace=>Face(177,Bottom-87,303,60);
    Rect ReliefFace=>Face(270,Bottom-83,332,68);
    static Rect TrainingFace(bool power)=>Face(power?145:395,380,232,120);
    Rect ResultBook=>chance.Valid&&!pitchMode?Face(157,Bottom-173,268,72):Face(270,Bottom-173,488,72);
    Rect ResultReview=>Face(409,Bottom-173,204,72);
    Rect ResultNext=>Face(157,Bottom-69,268,62);
    Rect ResultHome=>Face(409,Bottom-69,204,62);
    Rect ResultCredit=>Face(270,ReceiptY(584),494,120);
    Rect ScorePanel=>Face(270,ReceiptY(437),504,133);
    float ReceiptY(float y)=>y+Lerp(topPad*.64f,-bottomPad,InverseLerp(194,738,y));
}
}
