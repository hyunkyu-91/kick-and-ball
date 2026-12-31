using System;
using System.IO;
using UnityEngine;
namespace KickAndBall {
public sealed partial class Game {
    // A second, independent rookie can try the other role. No deletion or replacement UI.
    bool gallery18;
    int current18;
    readonly Debut18[] profiles18=new Debut18[2];
    readonly bool[] unreadable18=new bool[2];
    bool AccessSlots18=>!string.IsNullOrEmpty(root18);
    Rect Switcher18=>Face(378,topPad+52,133,54);
    Rect File18(int i)=>Face(270,357+139*i,462,i==2?91:118);
    Rect CloseFiles18=>Face(270,753,414,67);
    string Folder18(int i)=>Path.Combine(root18,i==0?"Rookie18":"Rookie18B");
    DateTime Stamp18(int id){
        DateTime latest=DateTime.MinValue;
        for(int i=0;i<2;i++){
            var slot=Folder18(id);
            foreach(string name in new[]{"Registration/pass"+i+".json","Player02/wings"+i+".json","Running05/field"+i+".json"}){
                try{
                    var file=Path.Combine(slot,name);
                    if(File.Exists(file)&&File.GetLastWriteTimeUtc(file)>latest)latest=File.GetLastWriteTimeUtc(file);
                }catch(Exception e)when(MediaError(e)){}
            }
        }
        return latest;
    }
    void SelectRookie18(int id){
        current18=id;
        profileRoot=Folder18(id);
        pass18=new RookieStore18(profileRoot);
        data18=pass18.Read()??new Debut18{seed=qa?18031+id:(Guid.NewGuid().GetHashCode()&0x3fffffff)+1};
    }
    void OpenFiles18(){
        if(!AccessSlots18||phase!=Phase.Title||rwTraining)return;
        if(pendingSave)RetrySave();
        if(pendingSave||unwrittenFinal!=null){
            string msg=BlockWrites18?"마지막 판정 미저장 · 재실행 시 이전 판정으로 돌아가요":"기록 저장을 마치면 선수를 바꿀 수 있어요.";
            if(Story18)Alert18(msg,4);else Notice(msg,4);return;
        }
        for(int i=0;i<2;i++){
            var storeAt=new RookieStore18(Folder18(i));profiles18[i]=storeAt.Read();
            unreadable18[i]=storeAt.Blocked;
        }
        gallery18=true;pressed=aiming=false;finger=-1;seqClock18=clock;
        FX(0,.6f);
    }
    void SwitchRoot18(int id){
        // Only from a quiet home screen. No live editor, unsettled match or unsaved changes.
        if(!gallery18||pendingSave||unwrittenFinal!=null||phase!=Phase.Title||rwTraining)return;
        if(id<0&&!legacy18||id>1||id>=0&&unreadable18[id])return;
        if((id<0&&!RookieLook)||id>=0&&RookieLook&&id==current18){
            gallery18=false;
            if(guard18){Alert18("이 기록을 보호 중이에요. 다른 선수를 선택해 주세요.",4);return;}
            if(Story18)Enter18();else FX(0);return;
        }
        gallery18=drawer18=false;guard18=false;frozen18=null;fit18=null;editingLater18=false;
        statement18=watched18=filmToSigning18=false;slate18=sort18=previousBonus18=0;drill18=null;ink18.Clear();
        holdJournal=pendingSave=keepSingle=seriesGame=seriesCoach=false;
        pendingRound=null;pausedMatch=null;confirmLoss=lostCheckpoint=false;
        serialPage=0;lastSide=-1;lastWrittenTurn=-1;gameTag="";lastResultId="";m=null;
        selectedDuty=Match.Role.Kicker;selectedSlot=4;quick=paused=muted=practice=pitchMode=false;
        awarded=temporaryLook=pressed=aiming=derby=bullpen=protect=false;
        challenge=0;message="";noticeUntil=0;homeYaw=0;
        ReleaseFixture();DropPlayer();ApplyWardrobe(true);
        if(id<0){
            pass18=null;data18=null;current18=-1;profileRoot=root18;page18=Page18.Off;
        }else SelectRookie18(id);
        ReadBook();FindRound();ReadAthlete();
        if(id<0){
            Go(Phase.Title);Notice("기존 선수를 불러왔어요.",2);
        }else{
            Boot18();
            if(!guard18)Enter18();
        }
        nextMenuPress=MenuNow+.28;guardedPage=phase;lastMenuSpot=at;
        if(qa)Debug.Log("KB18 SWAP "+id+" "+page18+" games="+Fixtures18+" resume="+HasResume);
        FX(1,.72f);
    }
    void DrawSwitcher18(){
        var r=Switcher18;
        Fill(Move(r,0,Lift(r)),IsOver(r)?Jade18:Indigo,28);
        RWText("선수 선택",r.center.x,r.center.y+Lift(r),18,Snow18);
    }
    void Files18(){
        Box(0,-edge,540,960+2*edge,A(Midnight18,.83f));
        Fill(new Rect(21,124,498,712),Snow18,17);
        Lead("선수 선택",55,190,33,Indigo,-1);
        RWText("각 선수의 계약과 경기는 따로 저장돼요.",53,247,19,DimType,-1);
        for(int i=0;i<2;i++){
            var r=File18(i);var a=profiles18[i];var on=RookieLook&&i==current18;
            bool locked=unreadable18[i];
            Color active=IsOver(r)?Jade18:on?Indigo:Ice18;
            Color fg=on||IsOver(r)?Snow18:Indigo;
            Fill(r,active,8);
            if(a!=null&&a.Signed)Emblem18(a.club,94,r.center.y,78);
            else if(a==null)Stamp(Mark13.Plus,94,r.center.y,41,fg);
            else Lead(a.look.Shirt,97,r.center.y,38,fg);
            string name=locked?"저장 기록 보호 중":a==null?"새 신인 만들기":a.look.name;
            RWText(name,151,r.center.y-18,24,fg,-1);
            string note=locked?"원본을 유지합니다":a==null?"빈 선수칸":a.page<Page18.Test?"테스트 준비":
                (a.Signed?RookieClubs.Name(a.club):a.page==Page18.Test?"공개 테스트 "+a.N+"/5":"드래프트")+"   /   "+(a.arm?"투수":"타자");
            RWText(note,151,r.center.y+21,17,fg,-1);
            if(!locked)Stamp(Mark13.Right,461,r.center.y,28,fg);
        }
        if(legacy18)Pill18(File18(2),"KB17 기존 선수로 플레이",false,21);
        else RWText("새로운 선수로 다른 포지션에 도전해 보세요.",270,636,18,DimType);
        CTA18("닫기",true,CloseFiles18);
    }
    void PressFile18(Vector2 p,int action){
        if(action==0){
            pressed=clock-seqClock18>.22f;start=p;menuExcursion=0;return;
        }
        if(!pressed)return;
        menuExcursion=Mathf.Max(menuExcursion,(p-start).sqrMagnitude);
        if(action==1)return;
        pressed=false;
        if(action!=2||menuExcursion>35*35)return;
        if(Tapped(CloseFiles18,p)){gallery18=false;FX(0);return;}
        for(int i=0;i<2;i++)if(Tapped(File18(i),p)){SwitchRoot18(i);return;}
        if(legacy18&&Tapped(File18(2),p))SwitchRoot18(-1);
    }
}
}
