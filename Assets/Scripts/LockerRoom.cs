using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
public sealed partial class Game {
    // All hit areas share the same rail as the artwork they operate on.
    float Rack=>Bottom-520;
    float SignHeader=>topPad+46;
    Rect SignBack=>Face(46,SignHeader,75,66);
    Rect RestoreFace=>Face(465,SignHeader,132,56);
    Rect ShuffleFace=>Face(71,Rack-95,116,55);
    Rect PoseFace(int i)=>Face(480,Rack-312+i*67,80,63);
    Rect StyleFace(int i)=>Face(105+i*165,Rack+163,154,117);
    Rect DyeFace(int i,bool hair)=>Face(144+68*i,Rack+(hair?264:330),62,60);
    Rect NameField=>new Rect(27,Rack+31,246,55);
    Rect ShirtLess=>Face(324,Rack+58.5f,55,55);
    Rect ShirtMore=>Face(487,Rack+58.5f,55,55);
    Rect NumberField=>Face(406,Rack+58.5f,94,55);
    bool DivideSave=>!freshPlayer||showRetryChoice;
    Rect SignCancel=>Face(95,Bottom-67,140,73);
    Rect SignOnce=>SignCancel;
    Rect SignSave=>DivideSave?Face(349,Bottom-67,330,74):Face(270,Bottom-67,486,78);
    static readonly string[] PoseTitles={"얼굴","킥","투구","주루"};
    static readonly string[] LookNames={"샤기 컷","포니테일","컬리 컷"};
    static readonly string[] NaturalHair={"남청색","적갈색","벽돌색"};
    static readonly string[] HairNames={"","남색","금색","은회색","보라색","장미색"};
    static readonly string[] IrisNames={"하늘색","청록색","파란색","보라색","먹색","호박색"};
    string ChosenTone(bool hair){
        if(!hair)return IrisNames[draft.eyes];
        return draft.hair==0?NaturalHair[draft.style]:HairNames[draft.hair];
    }
    void DrawSigning(){
        LockerPortrait();
        float y=Rack;
        Paper13(y-67);
        LockerPoses();
        RegistrationInputs();
        for(int i=0;i<Athlete.Styles;i++)StyleTicket(i);
        for(int i=0;i<2;i++){
            bool hair=i==0;
            float cy=DyeFace(0,hair).center.y;
            RWText(hair?"머리색":"눈동자",28,cy-10,20,Indigo,-1);
            RWText(ChosenTone(hair),28,cy+13,16,DimType,-1);
            for(int j=0;j<(hair?Athlete.Hairs:Athlete.Eyes);j++)DyeChoice(j,hair);
        }
        Dash(28,y+369,485,PrintLine);
        string message=lockerError;
        if(string.IsNullOrEmpty(message)){
            if(uniforms.Protected)message="기존 선수 보호 중  ·  이번에만 적용할 수 있어요";
            else if(offerReload)message="다른 곳에서 변경됐어요  ·  불러오면 편집 내용이 사라져요";
            else if(showRetryChoice)message="저장 실패  ·  다시 시도하거나 이번만 적용하세요";
        }
        bool warning=!string.IsNullOrEmpty(message);
        if(waitingForName||CompositionLive){
            message=waitingForName?"Enter로 마지막 글자 확정  ·  Esc로 취소":"한글 입력을 마치려면 Enter를 눌러 주세요";warning=false;
        }else if(!warning){
            if(!CompositionEnding&&!Athlete.CleanName(draftName,out _)){
                message="이름은 한글·영문·숫자 1~5자로 적어 주세요";warning=true;
            }else if(!Athlete.ReadNumber(draftNumber,out _)){
                message="등번호는 1~99 중에서 골라 주세요";warning=true;
            }else message=freshPlayer?"등록 후에도 홈에서 이름을 눌러 바꿀 수 있어요":"외형을 바꿔도 경기 기록과 능력치는 유지돼요";
        }
        RWText(message,270,y+392,message.Length>26?15:17,warning?new Color32(172,52,24,255):MutedInk);
        if(DivideSave)DrawButton(SignCancel,showRetryChoice?"이번만":"취소",0);
        string saveLabel=writingLook?"적용 중":uniforms.Protected?"이번만 적용":offerReload?"최신 선수 불러오기":
            showRetryChoice?"다시 저장":freshPlayer?"선수 등록":"변경 완료";
        MainAction(SignSave,waitingForName?"입력 확인 중":saveLabel,"",waitingForName);
        SigningFields();
    }
    void FashionPreview(float top,float baseY,float ht){
        if(previewPose==0)Vista();
        else StageFloor(baseY-54);
        float t=clock-approachAt;
        if(previewPose==0){
            float width=Min(551,ht*1.47f);
            Poster(0,draft,new Rect(277-width*.5f,top-15,width,ht+46),-16+fittingYaw,true);
        }else{
            float size=Min(ht*.84f,351),feet=baseY-54;
            Center("Shadow",255,feet,size*.79f,38,A(Harbour,.72f));
            var pose=previewPose==1?SeasideActor.Pose.Foot:previewPose==2?SeasideActor.Pose.Bowl:SeasideActor.Pose.Run;
            float f=Repeat(t,1.78f),u=Clamp01(f/1.33f);
            StageActor(0,draft,-1,pose,previewPose==3?t:u,previewPose==3?-42:previewPose==2?-12:-60,243,feet,size,576);
            if(previewPose==1){
                float h=Clamp01((u-.55f)*4.8f);
                float shift=Lerp(.273f,hero.Instep().x+.076f,S(.36f,.55f,u)*(1-S(.55f,.73f,u)));
                Ball(243+size*(shift+1.06f*h),feet-27-h*size*.77f,55,h*400);
            }else if(previewPose==2){
                Vector2 hand=new Vector2(243,feet)+size*hero.Palm(false,true);
                float z=S(.71f,.96f,u);
                Ball(Lerp(hand.x,420,z),Lerp(hand.y,feet-19,z),42+5*z,u*270);
            }
        }
    }
    void LockerPortrait(){
        float baseY=Rack-18,top=SignHeader+25,ht=baseY-top;
        bool body=previewPose!=0;
        GUI.color=Color.white;
        if(HasHero)FashionPreview(top,baseY,ht);
        else if(previewPose==3)RunPreview(top,ht);
        else StaticPreview(top,baseY,ht,body);
        SigningBar(top);
    }
    void StaticPreview(float top,float baseY,float ht,bool body){
        if(body){
            var pitch=Tex(previewPose==1?"Empty":"PlatePark");
            float height=Max(ht,463);
            GUI.DrawTextureWithTexCoords(new Rect(0,top,W,ht+1),pitch,new Rect(0,1-616f/H,1,height/H));
        }else{
            var bg=Tex("Players/Locker");
            float w=Max(W,(ht+34)*bg.width/bg.height);
            var field=new Rect((W-w)*.5f,baseY-w*bg.height/bg.width,w,w*bg.height/bg.width);
            GUI.DrawTexture(field,bg);
        }
        float intro=1-Clamp01((clock-approachAt)/.21f);
        float rest=Sin(clock*2.15f)*1.9f;
        float size=Min(441,(ht-(body?15:11)))*(1-intro*intro*.052f);
        float x=previewPose==1?244:270;
        float foot=baseY+(body?-9:3)+rest;
        if(body)Center("Shadow",previewPose==1?x-size*.32f:x,baseY-(previewPose==1?11:24),size*(previewPose==1?.54f:1),34,A(Wh,.88f));
        GUI.color=Color.white;
        GUI.DrawTexture(new Rect(x-size*.5f,foot-size,size,size),LookPreview(previewPose));
        if(previewPose==1){
            float toe=x+.481f*size,impact=foot-.59f*size;
            Center("Flash",toe,impact,98+rest*3,98+rest*3);
            Ball(toe+31,impact-8,77,rest*6);
        }
    }
    void SigningBar(float top){
        float cy=SignHeader;
        Img("Wind/Halo",0,-edge,540,177+edge);
        if(freshPlayer)Stamp(Mark13.Wing,49,cy,61);
        else Stamp(Mark13.Back,48+Lift(SignBack),cy,36,IsOver(SignBack)?Flare:Indigo);
        Lead(freshPlayer?"내 선수 만들기":"선수 편집",91,cy-1,30,Indigo,-1);
        var reset=RestoreFace;
        Stamp(Mark13.Reset,reset.x+24,cy+Lift(reset),26,IsOver(reset)?Flare:Indigo);
        RWText(freshPlayer?"초기화":"되돌리기",reset.x+45,cy-1+Lift(reset),18,Indigo,-1);
        if(previewPose==0){
            float y=Rack-225;
            Lead(draft.Shirt,14,y-56,62,Indigo,-1);
            if(!swivelling){
                Stamp(Mark13.Turn,62,y+1,45,Indigo);
                RWText("돌려보기",62,y+27,15,Indigo);
            }
        }
    }
    void LockerPoses(){
        for(int i=0;i<PoseTitles.Length;i++){
            Rect r=PoseFace(i);
            float x=r.center.x,y=r.center.y+Lift(r);
            bool sel=previewPose==i;
            var fill=Face(x,y,71,45);
            Fill(Move(fill,0,3),A(Indigo,.26f),22);
            Fill(fill,sel?Indigo:IsOver(r)?SkyMint:Sail,22);
            if(sel)Stamp(Mark13.Star,x-28,y-17,24,Foil);
            RWText(PoseTitles[i],x,y,19,sel?Color.white:Indigo);
        }
        var die=ShuffleFace;
        float dy=die.center.y+Lift(die);
        Fill(Face(die.center.x,dy,109,45),IsOver(die)?Lagoon:Indigo,23);
        Stamp(Mark13.Random,die.x+30,dy,23,Swirl);
        RWText("랜덤",die.x+76,dy,19,Sail);
    }
    void StyleTicket(int i){
        bool chosen=draft.style==i;
        var r=StyleFace(i);
        float cx=r.center.x,y=r.y+Lift(r);
        var back=GUI.matrix;
        Slant(cx,y+47,-.12f);
        Box(cx-73,y+6,146,77,chosen?Lagoon:IsOver(r)?SkyMint:new Color32(219,231,235,255));
        Img("Wind/Weave",cx-73,y+6,146,77,A(Color.white,.8f));
        GUI.matrix=back;
        var opt=draft;opt.style=i;
        if(HasHero)Poster(20+i,opt,new Rect(cx-68,y-3,136,86),-18,true,true);
        else GUI.DrawTextureWithTexCoords(new Rect(cx-52,y+3,104,71),StylePortrait(i),new Rect(.002f,.408f,.869f,.592f));
        if(chosen){
            Center("Spot",cx+56,y+19,29,29,Indigo);
            Stamp(Mark13.Check,cx+56,y+19,21,Color.white);
        }
        Box(cx-76,y+81,146,3,chosen?Flare:PrintLine);
        RWText(LookNames[i],cx,y+101,18,chosen?Lagoon:Indigo);
    }
    void Tick(float x,float y,Color ink,float s){
        Bar(new Vector2(x-9*s,y),new Vector2(x-2*s,y+7*s),4*s,ink);
        Bar(new Vector2(x-4*s,y+7*s),new Vector2(x+10*s,y-8*s),4*s,ink);
    }
    void DyeChoice(int i,bool hair){
        var r=DyeFace(i,hair);
        float x=r.center.x,y=r.center.y;
        bool chosen=(hair?draft.hair:draft.eyes)==i;
        var color=Swatch(i,hair,draft.style);
        float d=chosen?56:IsOver(r)?53:48;
        Center("Spot",x,y+2,d+1,d+1,chosen?Pine:Seam);
        Center("Spot",x,y,d,d,chosen?Sea:MutedInk);
        Center("Spot",x,y,d-4,d-4,Milk);
        if(!hair){
            float pupil=d-11;
            Center("Spot",x,y,pupil,pupil,Ocean);
            Center("Spot",x,y+1,pupil-5,pupil-5,color);
            Center("Spot",x,y+7,pupil*.59f,pupil*.33f,Color.Lerp(color,Wh,.31f));
            Center("Spot",x,y-2,pupil*.46f,pupil*.55f,Carbon);
            Center("Spot",x-6,y-8,9,9,Wh);
        }else{
            Center("Spot",x,y,d-10,d-10,Color.Lerp(color,Carbon,.28f));
            Center("Spot",x,y-3,d-12,d-16,color);
            Center("Spot",x-5,y-10,15,6,A(Milk,.26f));
        }
        if(chosen){
            Center("Spot",x+18,y+16,25,25,Pine);
            Center("Spot",x+18,y+16,22,22,Gold);
            Tick(x+18,y+16,Ocean,.67f);
        }
    }
    void RegistrationInputs(){
        float y=Rack;
        void InputBox(Rect box,bool focus){
            Box(box.x+1,box.y,box.width,box.height,A(Color.white,.95f));
            Box(box.x,box.yMax-1,box.width,focus?4:2,focus?Flare:IsOver(box)?Lagoon:DimType);
        }
        RWText("선수 이름",28,y+11,18,Indigo,-1);
        RWText("최대 5자",269,y+11,15,DimType,1);
        RWText("등번호",298,y+11,18,Indigo,-1);
        RWText("1 ~ 99",511,y+11,15,DimType,1);
        InputBox(NameField,inputFocus==1);
        InputBox(new Rect(297,NameField.y,217,55),inputFocus==2);
        for(int k=0;k<2;k++){
            Rect slot=k==0?ShirtLess:ShirtMore;
            float x=slot.center.x,z=slot.center.y+Lift(slot);
            Center("Spot",x,z,39,39,IsOver(slot)?Lagoon:Indigo);
            Stamp(k==0?Mark13.Minus:Mark13.Plus,x,z,21,Color.white);
        }
        if(draftName==""&&inputFocus!=1)RWText("이름 입력",40,NameField.center.y,22,MutedInk,-1);
        if(inputFocus!=1&&draftName.Length<=Athlete.NameLimit)Stamp(Mark13.Pencil,247,NameField.center.y,24,Lagoon);
    }
}
}
