using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // The player faces +Z after the FBX axis conversion. Convert each
    // local bind basis once; no dependency on the exporter's Euler order.
    sealed class SeasideActor {
        const int Layer=29;
        public enum Pose { Lounge, Run, Kick, Bowl, Defend, Celebrate, Power, Control, Face, Foot, Receive, Reach, Exchange, Slide, Track, Surprise, Resolve }
        readonly Dictionary<string,Transform> nodes=new Dictionary<string,Transform>();
        readonly Dictionary<string,Quaternion> bind=new Dictionary<string,Quaternion>(),axis=new Dictionary<string,Quaternion>();
        readonly Dictionary<string,Color> colors=new Dictionary<string,Color>();
        readonly Dictionary<string,Material> inks=new Dictionary<string,Material>();
        readonly Dictionary<int,RenderTexture> staticViews=new Dictionary<int,RenderTexture>();
        readonly Dictionary<int,int> signatures=new Dictionary<int,int>();
        readonly GameObject pivot;
        readonly Camera view;
        readonly Vector3 anchor=new Vector3(19,43,3);
        public readonly bool ok;
        readonly Dictionary<int,Texture2D> digits=new Dictionary<int,Texture2D>();
        readonly Texture2D dawn=Resources.Load<Texture2D>("Wind/Dawn"),dusk=Resources.Load<Texture2D>("Wind/Dusk");
        readonly Texture2D home=Resources.Load<Texture2D>("Wind/Breeze"),away=Resources.Load<Texture2D>("Wind/Flight");
        int outfit=-1,kitKey18;
        readonly Game stage;
        Kit18 kit;
        bool kickWithLeft;
        int materialMiss;
        public int Draws{get;private set;}
        public int Skins{get;private set;}
        public int Missing=>materialMiss;
        readonly bool compact;
        public float liveClock;
        public SeasideActor(Camera main,bool field=false,Game owner=null){
            stage=owner;
            compact=field;
            var model=Resources.Load<GameObject>(field?"Wind/DiamondSD":"Wind/Seabird");
            var shader=Resources.Load<Shader>("Wind/TradeWind");
            var palette=Resources.Load<TextAsset>("Wind/inks");
            if(!model||!shader||!palette||!shader.isSupported||!dawn||!dusk||!home||!away){Debug.LogError("KB13 missing model, shader, palette or paint");return;}
            foreach(var line in palette.text.Split('\n')){
                var row=line.Trim().Split(',');
                if(row.Length==2&&ColorUtility.TryParseHtmlString("#"+row[1],out var c))colors[row[0]]=c;
            }
            pivot=new GameObject("Seabird • player stage");
            var actor=UnityEngine.Object.Instantiate(model,pivot.transform,false);
            foreach(var tr in actor.GetComponentsInChildren<Transform>(true)){
                string key=tr.name;
                tr.gameObject.layer=Layer;
                if(nodes.ContainsKey(key))throw new InvalidOperationException("Ambiguous avatar transform "+key);
                nodes[key]=tr;bind[key]=tr.localRotation;axis[key]=tr.rotation;
            }
            foreach(var animator in actor.GetComponentsInChildren<Animator>(true))animator.enabled=false;
            foreach(var r in actor.GetComponentsInChildren<Renderer>(true)){
                if(r is SkinnedMeshRenderer mesh){
                    Skins++;
                    mesh.updateWhenOffscreen=true;mesh.quality=SkinQuality.Bone4;
                    mesh.forceMatrixRecalculationPerRender=true;
                    mesh.localBounds=new Bounds(Vector3.zero,Vector3.one*5);
                }
                var all=r.sharedMaterials;
                for(int i=0;i<all.Length;i++){
                    var name=all[i].name.Split(' ')[0].Split('.')[0];
                    if(!inks.TryGetValue(name,out var mat)){
                        mat=new Material(shader){name="Wind "+name,hideFlags=HideFlags.DontSave};
                        if(!colors.TryGetValue(name,out var ink)){
                            materialMiss++;ink=all[i].color;colors[name]=ink;Debug.LogError("KB13 material "+name);
                        }
                        inks.Add(name,mat);mat.SetColor("_Tint",ink);
                        bool metal=name.Contains("Gold")||name=="Gem"||name=="Pearl";
                        int kind=name=="Face"?4:name.StartsWith("Skin")?1:name=="Hair"?2:metal?3:name=="Jacket"?5:name=="Reverse"?6:0;
                        mat.SetFloat("_Kind",kind);
                        mat.SetFloat("_Line",name.StartsWith("Shoe")?.00037f:name=="Face"?.00128f:kind==1?.0013f:kind==2?.00112f:metal?.00036f:.00155f);
                        if(kind==4){mat.SetTexture("_MainTex",dawn);mat.SetTexture("_Secondary",dusk);}
                        if(kind==5||kind==6)mat.SetTexture("_MainTex",kind==5?home:away);
                    }
                    all[i]=mat;
                }
                r.sharedMaterials=all;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows=false;r.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
                r.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
            }
            if(main)main.cullingMask&=~(1<<Layer);
            view=new GameObject("KB13 portrait").AddComponent<Camera>();
            view.enabled=false;view.cullingMask=1<<Layer;
            view.orthographic=true;view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=Color.clear;
            view.allowHDR=false;view.allowMSAA=true;view.useOcclusionCulling=false;
            view.nearClipPlane=.05f;view.farClipPlane=16;
            view.transform.rotation=Quaternion.Euler(0,180,0);
            ok=(compact||nodes.ContainsKey("GymPair"))&&nodes.ContainsKey("Head")&&nodes.ContainsKey("FootL")&&nodes.ContainsKey("Hips")&&inks.ContainsKey("Face")&&inks.ContainsKey("Reverse")&&Skins>6;
            Debug.Log((field?"KB14 SD ready=":"KB13 model ready=")+ok+" head "+(ok?nodes["Head"].position.ToString("F3"):"?")+" arm "+(ok?nodes["UpperArmL"].position.ToString("F3"):"?")+" skins="+Skins+" palette="+string.Join(",",inks.Keys));
            pivot.SetActive(false);
        }
        void Rotate(string n,float x,float y,float z){
            if(!nodes.TryGetValue(n,out var a))return;
            a.localRotation=bind[n]*Quaternion.Inverse(axis[n])*Quaternion.Euler(x,y,z)*axis[n];
        }
        void Dye(string n,Color value){if(inks.TryGetValue(n,out var mat))mat.SetColor("_Tint",value);}
        static readonly int[] bars={119,36,93,109,46,107,123,37,127,111};
        // Print the two-digit number on the back; the plate is authored at 128²
        // so a shirt needs one inexpensive sampler, even in a distant field shot.
        Texture2D Number(int number){
            if(digits.TryGetValue(number,out var existing))return existing;
            const int w=128;
            var tex=new Texture2D(w,w,TextureFormat.RGBA32,true){name="Seabird "+number,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
            var px=new Color32[w*w];
            for(int y=0;y<w;y++)for(int x=0;x<w;x++){
                int v=127-y,tx=x-(y-64)/12;
                int k=tx>=64?number%10:number/10;
                int u=tx-(tx>=64?70:6);
                if(v<12||v>=116||u<0||u>51||Min(u,51-u)+Min(v-12,115-v)<7)continue;
                int bit=v<25?1:v>=103?64:Abs(v-64)<=6?8:0;
                if(u<13&&v>=20&&v<=108)bit|=v<64?2:16;
                if(u>38&&v>=20&&v<=108)bit|=v<64?4:32;
                if(k==1&&v<26&&u>31)bit|=4;
                if((bars[k]&bit)!=0)px[y*w+x]=new Color32(255,255,255,255);
            }
            tex.SetPixels32(px);tex.Apply(true,true);digits[number]=tex;return tex;
        }
        void Kit(Athlete p,int opponent,int key){
            if(outfit==key&&kitKey18==kit.key)return;
            bool rival=opponent>=0;
            for(int i=0;i<3;i++)nodes[i==0?"HairA":i==1?"HairB":"HairC"].gameObject.SetActive(i==p.style);
            foreach(var pair in inks)pair.Value.SetColor("_Tint",colors[pair.Key]);
            Color tone=Swatch(p.hair,true,p.style);
            Dye("Hair",tone);Dye("UnderHair",Color.Lerp(tone,new Color(.04f,.05f,.13f),.62f));
            inks["Face"].SetColor("_Iris",Swatch(p.eyes,false,p.style));
            inks["Reverse"].SetTexture("_Number",Number(p.number));
            inks["Jacket"].SetFloat("_Rival",rival?1:0);inks["Reverse"].SetFloat("_Rival",rival?1:0);
            if(rival){
                var black=new Color32(62,23,53,255);
                var scarlet=new Color32(232,50,66,255);
                var red=new Color32(165,22,55,255);
                Dye("Ocean",red);Dye("Cyan",scarlet);Dye("Lacquer",scarlet);Dye("ShoeMint",scarlet);
                Dye("Teal",red);Dye("Binding",red);Dye("ShoeTeal",red);Dye("Marine",black);Dye("Twill",black);
                Dye("Mint",Milk);Dye("Silk",scarlet);Dye("Gem",scarlet);
            }
            if(opponent>=0&&(opponent%4==3||opponent%5==2)){
                var skin=opponent%4==3?new Color32(182,111,82,255):new Color32(239,176,134,255);
                Dye("Face",skin);Dye("Skin",skin);
            }
            // Reset state on both transitions. A stage may be reused after
            // closing registration or loading a previous career.
            foreach(string zone in KitPanels){
                var panel=inks[zone];
                panel.SetVector("_Look18",kit.look);
                if(kit.key==0||zone=="Face")continue;
                panel.SetColor("_Club18",kit.primary);
                panel.SetColor("_Trim18",kit.trim);
                panel.SetTexture("_Crest18",kit.crest);
                panel.SetFloat("_Badged18",kit.crest?1:0);
            }
            if(kit.key!=0){
                if(!rival){
                    Dye("Face",kit.skin);Dye("Skin",kit.skin);
                    Dye("SkinRose",kit.skin*new Color(.93f,.69f,.61f));
                    Dye("SkinLip",kit.skin*new Color(.83f,.51f,.49f));
                }
                var deep=Color.Lerp(new Color(.047f,.062f,.141f),kit.primary,.32f);
                var band=Color.Lerp(deep,kit.primary,.63f);
                Dye("Ocean",band);Dye("Cyan",kit.primary);Dye("Teal",kit.primary);
                Dye("Lacquer",kit.primary);Dye("ShoeTeal",kit.primary);Dye("Binding",band);
                Dye("Marine",deep);Dye("Twill",deep);Dye("ShoeNavy",deep);
                Dye("Mint",kit.trim);Dye("Silk",kit.primary);Dye("Gem",kit.trim);
                Dye("ShoeMint",kit.trim);Dye("Feather",kit.trim);
            }
            outfit=key;kitKey18=kit.key;
        }
        static readonly string[] KitPanels={"Jacket","Reverse","Face"};
        void Expression(Athlete p,Pose pose,float t){
            bool ambient=pose==Pose.Lounge||pose==Pose.Face||pose==Pose.Power||pose==Pose.Control;
            float blink=ambient?1-S(.024f,.093f,Abs(Repeat(t+.812f,4.36f)-3.45f)):0;
            if(compact&&(pose==Pose.Receive||pose==Pose.Slide||pose==Pose.Defend||pose==Pose.Track))
                blink=1-S(.012f,.074f,Abs(Repeat(liveClock+p.number*.63f,3.65f)-2.84f));
            float gaze=ambient?.014f*Sin(1.7f*t+1)+.006f*Sin(3.8f*t):0;
            float smile=pose==Pose.Celebrate?1:ambient?.35f+.27f*Sin(1.3f*t):-.51f;
            float wow=pose==Pose.Surprise?1:pose==Pose.Celebrate?.38f:0;
            var ink=inks["Face"];
            ink.SetVector("_Face",new Vector4(blink,gaze,smile,kit.key!=0?kit.look.z:(p.style==1?1:0)));
            ink.SetVector("_Pose",new Vector4(wow,0,0,0));
        }
        void Place(Pose pose,float t,float orient){
            float bob=Sin(t*2.7f),step=Sin(t*10),s=0,brace=0;
            float turn=orient,neck=-Clamp(DeltaAngle(0,orient),-35,35)*.58f, lean=0,hip=0,rise=0,twist=-6,tilt=-2;
            float al=-6,ar=-16,el=-12,er=-24,zl=-4,zr=2,tl=-4,tr=7,sl=4,sr=1,ll=-4,lr=3;
            float footTilt=0;
            if(compact&&pose==Pose.Run){
                // A shorter stride, an air phase just after toe-off, then a flexed landing.
                t*=1.19f;
                step=Sin(t*10);bob=Sin(t*20);
            }
            switch(pose){
            case Pose.Lounge:case Pose.Face:case Pose.Surprise:case Pose.Resolve:
                turn+=2.6f*Sin(t*1.07f);
                lean=1.15f+bob*1.26f;tilt=-3.6f+Sin(t*.91f)*2.6f;hip=-3.25f;
                twist=-9+Sin(t*1.38f)*2.7f;neck+=8;
                al=17+2*bob;el=-19;zl=0;
                ar=-3+bob*2;er=-17;zr=-.8f;
                tr=1;sr=3;tl=-15;sl=18;ll=-8;lr=3;
                if(pose==Pose.Surprise){neck=-3;tilt=-6;lean=-5;}
                if(pose==Pose.Resolve){neck=-8;tilt=4;lean=8;}
                break;
            case Pose.Run:
                turn+=4*step;lean=14;neck=0;rise=.077f*Abs(Cos(t*10));
                twist=18*step;tl=-14-46*step;tr=-14+46*step;sl=32+38*Max(0,Sin(t*10+2));sr=32+38*Max(0,-Sin(t*10+2));
                al=48*step;ar=-48*step;el=er=-67;lr=ll=0;
                if(compact){
                    rise=.066f*step*step;lean=12;twist=14*step;
                    tl=-19-44*step;tr=-19+44*step;
                    sl=24+57*Max(0,Sin(t*10+1.30f));sr=24+57*Max(0,-Sin(t*10+1.30f));
                    al=40*step;ar=-40*step;el=er=-60;zl=-12;zr=12;
                }
                break;
            case Pose.Kick:case Pose.Foot:
                // Plant, backswing, extension, follow-through and recovery.
                s=SmoothStep(0,1,InverseLerp(.26f,.55f,t));
                float w=SmoothStep(0,1,InverseLerp(0,.29f,t));
                float f=SmoothStep(0,1,InverseLerp(.62f,.98f,t));
                float snap=SmoothStep(0,1,InverseLerp(.43f,.64f,t));
                float kickBlend=1-f;
                brace=w*kickBlend;
                turn+=(-16+32*s)*brace;lean=(15-25*s)*brace+4;hip=-9*brace;
                twist=(24-54*s)*brace;neck=-9;tilt=8*brace;
                tr=brace*(30-130*s);sr=(80*w-79*snap)*kickBlend+2;
                tl=-13-8*brace;sl=14+9*brace;ll=-4;lr=8;
                al=brace*(-46+89*s);ar=brace*(55-88*s);zl=-brace*49;zr=brace*46;
                el=-33;er=-35;footTilt=22*brace;
                if(pose==Pose.Foot){
                    // Rollers meet a low instep. Keep the heel down until contact,
                    // then let the leg extend up and across the body.
                    float meet=S(.28f,.55f,t),sweep=S(.56f,.79f,t),rest=1-S(.80f,1,t);
                    tr=(26*w-52*meet-69*sweep)*rest;
                    sr=(73*w-53*meet-18*sweep)*rest+2;
                    hip=-3*rest*meet;footTilt=6*meet+13*sweep;
                    lean=6+8*w-11*sweep;neck=25+7*brace;
                    float ready=Sin(liveClock*3.22f)*(1-S(0,.14f,t));
                    tl-=3*ready;sl+=4*ready;al+=3*ready;ar-=2*ready;
                }
                break;
            case Pose.Bowl:
                float a=SmoothStep(0,1,InverseLerp(.03f,.62f,t)),b=SmoothStep(0,1,InverseLerp(.59f,.84f,t));
                float c=SmoothStep(0,1,InverseLerp(.84f,1f,t));
                turn+=-19*a+23*b;neck=-2-1.5f*b;lean=9+37*a-26*c;tilt=-8;hip=-6;
                tr=6+39*a;sr=8+9*b;tl=-11-50*a+22*c;sl=13+59*a-24*c;
                ar=-22+70*a-128*b-29*c;er=-24+23*a;zr=8+18*a;
                al=-20-48*a+70*b;el=-14;zl=-29*a;twist=28*a-38*b;
                float breath=Sin(liveClock*2.65f)*(1-S(0,.13f,t));
                lean+=1.8f*breath;tilt+=.96f*breath;ar+=2*breath;al-=2*breath;
                float gatherBack=S(1,1.57f,t);
                ar=Lerp(ar,-15,gatherBack);er=Lerp(er,-35,gatherBack);zr=Lerp(zr,8,gatherBack);
                tr=Lerp(tr,-21,gatherBack);sr=Lerp(sr,36,gatherBack);
                tl=Lerp(tl,-34,gatherBack);sl=Lerp(sl,41,gatherBack);
                al=Lerp(al,-13,gatherBack);el=Lerp(el,-33,gatherBack);
                hip=Lerp(hip,0,gatherBack);twist=Lerp(twist,1,gatherBack);
                ll-=gatherBack*9;lr+=gatherBack*10;
                break;
            case Pose.Defend:
                lean=23+bob*3;tl=-41;tr=-37;ll=-19;lr=18;sr=49;sl=48;
                al=ar=-4;el=er=-36;neck=0;twist=3;
                if(compact){lean+=1.95f*Sin(liveClock*3+t);neck=6*Sin(liveClock*1.89f+t);}
                break;
            case Pose.Slide:
                // Extend the leading leg to the bag; the trailing knee and arm take the load.
                s=SmoothStep(0,1,Clamp01(t/.15f));neck=8;
                tl=-Lerp(33,87,s);sl=Lerp(12,3,s);tr=-Lerp(65,112,s);sr=Lerp(67,51,s);
                al=Lerp(8,43,s);ar=-52;el=-13;er=-36;zl=-32;zr=33;
                lean=-Lerp(15,32,s);twist=-17;tilt=9;footTilt=-22;
                if(compact){
                    float settle=S(.19f,.58f,t);
                    lean+=14*settle;neck=4-8*settle;tilt=4;tr+=19*settle;
                    sl+=9*settle;ar+=18*settle;al+=7*settle;
                    lean+=2.6f*settle*Sin(liveClock*4);neck+=settle*(19f+4*Sin(liveClock*2.2f));
                    al-=8*settle*Cos(liveClock*3.54f);er+=6*settle*Sin(liveClock*3.54f);
                }
                break;
            case Pose.Receive:
                lean=19;neck=1;tl=tr=-42;sl=sr=50;ll=-17;lr=17;
                al=ar=-21;el=er=-31;zl=16;zr=-16;twist=0;
                if(compact){
                    float recoil=Sin(PI*Clamp01(t/.255f));
                    lean-=recoil*10;el=er=-26-recoil*24;al=ar=-25+12*recoil;
                    sl=sr=52+11*recoil;tl=tr=-43-7*recoil;neck=4;
                    float steady=Sin(liveClock*3.25f)*S(.26f,.56f,t);
                    lean+=2*steady;neck+=6*steady;el-=3*steady;er-=3*steady;
                }
                break;
            case Pose.Exchange:
                s=Clamp01(t);neck=-7;tl=-32;sl=36;tr=-29;sr=34;lr=17;ll=-13;
                float gather=SmoothStep(0,1,InverseLerp(0,.38f,s));
                float windup=SmoothStep(0,1,InverseLerp(.28f,.67f,s));
                float release=SmoothStep(0,1,InverseLerp(.68f,1,s));
                lean=66-50*gather-18*windup+22*release;
                tl-=34*(1-gather);sl+=41*(1-gather);tr-=32*(1-gather);sr+=38*(1-gather);
                twist=-12-30*windup+65*release;
                al=-5-36*gather-93*windup+49*release;el=-4-17*gather-27*windup+39*release;
                ar=-9-35*gather+90*windup;er=-12-20*windup;zl=21-49*windup+34*release;zr=-19+36*windup;
                break;
            case Pose.Reach:
                s=Clamp01(t);neck=-10;lean=11-12*s;
                al=ar=-32-117*s;el=er=-34+23*s;zl=17;zr=-17;
                if(compact){
                    lean=16-21*s;tilt=0;neck=2;
                    al=ar=-32-49*s;el=er=-28+24*s;zl=24;zr=-24;
                }
                tl=-40+34*s;tr=-27+26*s;sl=49-39*s;sr=34-23*s;twist=2;
                break;
            case Pose.Track:
                neck=7;lean=-18;tl=-18;sl=23;tr=16;sr=18;
                al=-35;el=-83;ar=12;zr=15;break;
            case Pose.Celebrate:
                s=Sin(Clamp01(t)*PI);ar=-132*s;zr=18;er=-26;el=-35;al=20;hip=4*s;
                rise=.14f*s;lean=-10*s;tl=-18*s;tr=15*s;break;
            case Pose.Power:
                // A front squat. Keep the weights close to each shoulder, hips back,
                // knees in line with the toes. Slow into the bottom, drive out.
                s=Repeat(t*.79f,1f);
                brace=s<.58f?SmoothStep(0,1,s/.58f):1-SmoothStep(0,1,(s-.58f)/.39f);
                tl=tr=-7-55*brace;sl=sr=9+78*brace;ll=-10;lr=10;
                al=ar=-15-24*brace;el=er=-115+7*brace;zl=-4;zr=4;
                lean=5+21*brace;twist=0;tilt=0;neck*=.25f;
                break;
            case Pose.Control:
                // Catch the descending ball with the laces, extend, reset, return.
                s=Repeat(t*JuggleRate,1);
                float lift=SmoothStep(0,1,s/.15f)*(1-SmoothStep(0,1,(s-.15f)/.36f));
                float cushion=1-SmoothStep(0,1,s/.39f)+SmoothStep(0,1,(s-.76f)/.24f);
                tr=-5-28*cushion-26*lift;sr=10+10*cushion-8*lift;footTilt=-13*cushion-10*lift;
                al=8+16*lift;ar=-9-15*lift;er=-36;el=-30;tilt=5;zl=-20;zr=12;
                lean=9-12*lift;neck+=9;twist=9;
                break;
            }
            // Reflect the authored kick inside its facing basis. Do not
            // negate the model scale, camera, print, field direction or pitch arm.
            kickWithLeft=kit.left&&(pose==Pose.Kick||pose==Pose.Foot||pose==Pose.Control);
            if(kickWithLeft){
                turn=2*orient-turn;hip=-hip;twist=-twist;tilt=-tilt;
                (al,ar)=(ar,al);(el,er)=(er,el);(zl,zr)=(-zr,-zl);
                (tl,tr)=(tr,tl);(sl,sr)=(sr,sl);(ll,lr)=(-lr,-ll);
            }
            pivot.transform.SetPositionAndRotation(anchor,Quaternion.Euler(0,turn,0));
            Rotate("Hips",0,0,hip);Rotate("Spine",lean*.7f,twist*.5f,tilt*.32f);
            Rotate("Chest",lean*.3f,twist*.5f,bob*.9f);
            Rotate("Neck",-lean*.58f,neck*.55f,0);
            Rotate("Head",-lean*.29f+1.8f*bob,neck*.45f+2*Sin(t*1.14f),tilt*.6f);
            Rotate("UpperArmL",al,0,zl);Rotate("UpperArmR",ar,0,zr);
            Rotate("ForearmL",el,-8,8);Rotate("ForearmR",er,8,-8);
            Rotate("ThighL",tl,0,ll-hip);Rotate("ThighR",tr,0,lr-hip);
            Rotate("ShinL",sl,0,0);Rotate("ShinR",sr,0,0);
            Rotate("FootL",-tl-sl+(kickWithLeft?footTilt:0),kickWithLeft?-9:-7,-ll);
            Rotate("FootR",-tr-sr+(kickWithLeft?0:footTilt),kickWithLeft?7:9,-lr);
            float sway=pose==Pose.Run?step*13f:pose==Pose.Kick||pose==Pose.Foot?brace*17f:4f*Sin(2.2f*t);
            float liftLocks=compact&&pose==Pose.Slide?33*S(.0f,.18f,t):0;
            Rotate("TailBase",sway-3+liftLocks,4*Sin(2.8f*t),6f*Sin(2.1f*t));
            Rotate("TailTip",6+1.12f*sway+3*Cos(2.7f*t),-4f,4*Sin(1.7f*t+.4f));
            Rotate("Bangs",sway*.17f,1.8f*Sin(1.62f*t),-1+2.4f*Sin(t*2.2f));
            Rotate("EarDrop",sway*.9f,0,-tilt+4.4f*Sin(2.85f*t));
            Rotate("Sash",11+sway*.95f,4*Sin(t*1.2f),Max(0,-ll)*.6f+5f*Sin(t*3.1f));
            Rotate("SashEnd",4+7*Cos(2.6f*t)+.72f*sway,6,3*Sin(2*t));
            float low=Min(nodes["FootL"].position.y,nodes["FootR"].position.y)-anchor.y;
            pivot.transform.position+=new Vector3(0,(compact?.102f:.094f)-low+rise,0);
            if(pose==Pose.Power){
                var root=pivot.transform;
                var feet=.5f*(nodes["FootL"].position+nodes["FootR"].position);
                var hold=root.InverseTransformPoint(feet);
                root.position-=root.TransformVector(hold.x,0,hold.z+.008f);
            }
        }
        // Project the fist into the same orthographic image the renderer uses.
        // Offsets are in units of full player height measured from the planted foot.
        public const float JuggleRate=.845f;
        public Vector2 JuggleContact { get; private set; }
        public Vector2 Instep(){
            string foot=kickWithLeft?"FootL":"FootR";
            var shoe=nodes[foot].position-anchor;
            var toe=shoe+nodes[foot].rotation*Quaternion.Inverse(axis[foot])*new Vector3(0,-.042f,.139f);
            return new Vector2(-toe.x,-toe.y)*(1.37f/2.466f);
        }
        public Vector2 Palm(bool both=false,bool right=false){
            Vector3 Point(string suffix){
                var wrist=nodes["Hand"+suffix].position;
                return wrist+nodes["Hand"+suffix].rotation*Quaternion.Inverse(axis["Hand"+suffix])*new Vector3(suffix=="L"?-.007f:.007f,-.074f,.024f);
            }
            var v=(both?(Point("L")+Point("R"))*.5f:Point(right?"R":"L"))-anchor;
            return new Vector2(-v.x,-v.y)*(1.37f/2.466f);
        }
        public RenderTexture Draw(int id,Athlete p,int rival,Pose pose,float t,float angle,float height,float center,int resolution,bool reusable=false){
            int look=((((p.style*6+p.hair)*6+p.eyes)*101+p.number)*12+rival+1);
            // Only explicitly fixed render requests are reusable. The transform
            // requested by Palm/Instep is always evaluated immediately.
            kit=stage&&stage.RookieLook?new Kit18(stage,rival>=0,rival<0,p.style):default;
            var sig=HashCode.Combine(look,(int)pose,t,angle,height,center,kit.key);
            if(staticViews.TryGetValue(id,out var rt)&&rt!=null&&rt.width==resolution&&rt.IsCreated()&&reusable&&signatures.TryGetValue(id,out int old)&&sig==old)return rt;
            if(rt==null||rt.width!=resolution){
                if(rt){rt.Release();Kill(rt);}
                rt=new RenderTexture(resolution,resolution,24,RenderTextureFormat.ARGB32){
                    antiAliasing=resolution>256?4:2,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,name="Seabird "+id,hideFlags=HideFlags.DontSave};
                staticViews[id]=rt;
            }
            if(!rt.IsCreated())rt.Create();
            RenderTexture prior=RenderTexture.active,oldTarget=view.targetTexture;
            bool ui=Event.current!=null;
            var current=ui?GUI.matrix:Matrix4x4.identity;
            bool enabled=pivot.activeSelf;
            try{
                Kit(p,rival,look);pivot.SetActive(true);
                if(!compact)nodes["GymPair"].gameObject.SetActive(pose==Pose.Power);
                if(pose==Pose.Control){Place(pose,0,angle);JuggleContact=Instep();}
                Expression(p,pose,t);Place(pose,t,angle);
                view.targetTexture=rt;view.aspect=1;view.orthographicSize=height/2;
                Vector3 frame=anchor+new Vector3(0,center,5);
                if(pose==Pose.Surprise||pose==Pose.Resolve){
                    var eye=nodes["Head"].position+nodes["Head"].rotation*Quaternion.Inverse(axis["Head"])*new Vector3(0,.071f,.089f);
                    frame.x=eye.x;frame.y=eye.y;
                }
                view.transform.position=frame;
                view.Render();
                signatures[id]=sig;Draws++;
            }finally{view.targetTexture=oldTarget;RenderTexture.active=prior;if(ui)GUI.matrix=current;pivot.SetActive(enabled);}
            return rt;
        }
        static void Kill(UnityEngine.Object obj){
            if(!obj)return;
            if(!Application.isPlaying)UnityEngine.Object.DestroyImmediate(obj);
            else UnityEngine.Object.Destroy(obj);
        }
        public void Dispose(){
            if(view){view.targetTexture=null;Kill(view.gameObject);}
            if(pivot)Kill(pivot);
            foreach(var m in inks.Values)Kill(m);
            foreach(var d in digits.Values)Kill(d);
            foreach(var rt in staticViews.Values)if(rt){rt.Release();Kill(rt);}
        }
    }
    SeasideActor hero,diamond;
    SeasideActor FieldModel {
        get{
            if(diamond==null)diamond=new SeasideActor(GetComponent<Camera>(),true,this);
            return diamond.ok?diamond:hero;
        }
    }
    bool HasHero {
        get{
            if(hero==null)hero=new SeasideActor(GetComponent<Camera>(),false,this);
            return hero.ok;
        }
    }
    Athlete Rival(int i){
        // Across the nine opposition players no hairstyle and colour pair repeats.
        i=(i%9+9)%9;
        var a=Athlete.Original;a.style=(i+1+i/6)%3;a.hair=(i*5+2)%6;a.eyes=i%6;a.number=11+i*7;return a;
    }
    void StageActor(int slot,Athlete p,int rival,SeasideActor.Pose pose,float t,float yaw,float x,float feet,float height,int res,bool freeze=false,float opacity=1){
        float span=height*1.37f;
        var actor=slot>=100&&slot<=123?FieldModel:hero;
        actor.liveClock=clock;
        var tex=actor.Draw(slot,p,rival,pose,t,yaw,2.466f,.87f,res,freeze);
        GUI.color=A(Color.white,opacity);
        GUI.DrawTexture(new Rect(x-span/2,feet-span*(.5f+.87f/2.466f),span,span),tex);
    }
    void Portrait(int slot,Athlete p,Rect rect,bool fixedView=false){
        var rt=hero.Draw(slot,p,-1,SeasideActor.Pose.Face,fixedView?1:clock,-14,.866f,1.417f,fixedView?192:576,fixedView);
        float ratio=rect.height/rect.width;
        GUI.color=Color.white;
        GUI.DrawTextureWithTexCoords(rect,rt,new Rect(0,1-ratio,1,ratio));
    }
}
}
