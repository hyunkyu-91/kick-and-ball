using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    AudioSource fx, stands,parkBed;
    float bedVolume;
    readonly AudioClip[] effects=new AudioClip[18];
    // Local nonmusical effects: switch, confirmation, catch, boot impact, sweet spot,
    // firework, out, and the ball rolling over grass and clay.
    void InitSound(){
        fx=gameObject.AddComponent<AudioSource>();fx.spatialBlend=0;fx.playOnAwake=false;
        int sr=24000;
        var rand=new System.Random(725);
        float[] lengths={.12f,.26f,.21f,.48f,.74f,1.61f,.29f,1.18f,.268f,.20f,.31f,.44f,.27f,.74f};
        for(int j=0;j<lengths.Length;j++){
            float len=lengths[j];
            var data=new float[(int)(sr*len)];
            float smooth=0,phaseV=0;
            for(int i=0;i<data.Length;i++){
                float t=(float)i/sr,n=(float)rand.NextDouble()*2-1;
                smooth+=.26f*(n-smooth);
                float v=0;
                switch(j){
                    case 0: v=(.3f*Sin(t*4150)+n*.6f)*Exp(-83*t);break;
                    case 1: v=(Sin(t*(3510+t*5100))*.32f+n*.05f)*Exp(-14*t);break;
                    case 2: v=(Sin(920*t)+n)*.53f*Exp(-31*t);break;
                    case 3:case 4:
                        phaseV+=2*PI*(74+205*Exp(-53*t))/sr;
                        v=.63f*Sin(phaseV)*Exp(-12*t)+n*.63f*Exp(-58*t)+smooth*Exp(-8*t)*.61f;
                        if(j==4)v+=.32f*Sin(phaseV*2.24f)*Exp(-9*t)+.8f*smooth*Sin(12*t)*Exp(-4*t);
                        break;
                    case 5:
                        for(int b=0;b<5;b++){
                            float p=t-.22f*b;if(p<0)break;
                            v+=(.8f*smooth+.46f*Sin(p*(510+b*51)))*Exp(-8*p);
                        }break;
                    case 6:v=(Sin(t*1324)+Sin(t*1530))*.16f*Exp(-9*t);break;
                    case 7:v=smooth*(.15f+.42f*t)*(.75f+.24f*Sin(t*51));break;
                    case 8: // dry pressure pulse and echo on the second haptic, no music
                        float echo=t-(HitMs+GapMs)*.001f;
                        // Midrange transients keep the two attacks clear on a phone speaker.
                        v=(.62f*Sin(2*PI*(70*t+.88f*(1-Exp(-97*t))))+.37f*n*Exp(-94*t))*Exp(-27*t);
                        v+=.28f*Sin(2*PI*(248*t+.47f*(1-Exp(-114*t))))*Exp(-43*t);
                        if(echo>=0){
                            v+=.60f*Sin(2*PI*(59*echo+.75f*(1-Exp(-90*echo))))*Exp(-25*echo);
                            v+=.29f*Sin(2*PI*(193*echo+.62f*(1-Exp(-108*echo))))*Exp(-39*echo);
                            v+=.14f*n*Exp(-198*echo);
                        }
                        break;
                    case 9: case 10: case 11: case 12:
                        // Three tapered paper sweeps followed by the page snap.
                        float z=t/len;
                        float accent=j==10?.26f:j==11?.49f:j==12?.79f:.19f;
                        float env=z<accent?z/accent:1-(z-accent)/(1-accent);
                        float air=j==11?smooth:((.11f+.34f*z)*n+.62f*smooth);
                        v=env*env*(air+.29f*Sin(t*(j==10?2280:974)*(1-.68f*z)));
                        if(j==10)v+=.08f*Sin(t*(11760-2200*t))*Exp(-14*t);
                        break;
                    case 13:
                        // Compressed rubber releasing into a short rising air rush.
                        phaseV+=2*PI*(84+256*Exp(-47*t))/sr;
                        v=(.75f*Sin(phaseV)+smooth*.65f)*Exp(-12*t)+n*.62f*Exp(-64*t);
                        v+=smooth*.75f*Sin(t*8)*Exp(-3*t);
                        break;
                }
                data[i]=Clamp(v,-.98f,.98f)*Min(1,(len-t)*28);
            }
            AudioClip clip=AudioClip.Create("ParkFX"+j,data.Length,1,sr,false);clip.SetData(data,0);effects[j]=clip;
        }
        // A heel impact followed by loose grit, two separate dry footsteps.
        for(int step=0;step<2;step++){
            float dust=0,low=0,mid=0;
            float[] trail=new float[(int)(sr*.32f)];
            for(int i=0;i<trail.Length;i++){
                float t=(float)i/sr,n=(float)rand.NextDouble()*2-1;
                dust+=.31f*(n-dust);mid+=.106f*(n-mid);low+=.021f*(n-low);
                float drag=Max(0,t-.042f-.013f*step);
                float scuff=Min(1,drag*71)*Exp(-15*drag)*(.66f+.23f*Sin(266*t)+.11f*Cos(412*t));
                float heel=Exp(-29*t)*Min(1,620*t);
                float snap=Max(0,t-.026f);
                float sole=Min(1,800*snap)*Exp(-63*snap);
                trail[i]=Clamp((low*3.2f+mid*.87f)*heel+(mid*.95f+dust*.3f)*sole
                    +(dust*.41f+mid*.44f+n*.13f)*scuff,-.84f,.84f)*Min(1,(.32f-t)*35);
            }
            var shoe=AudioClip.Create("Grit"+step,trail.Length,1,sr,false);
            shoe.SetData(trail,0);effects[16+step]=shoe;
        }
        stands=gameObject.AddComponent<AudioSource>();
        stands.spatialBlend=0;stands.playOnAwake=false;
        stands.clip=effects[14]=Resources.Load<AudioClip>("ParkRoar");
        reel20=gameObject.AddComponent<AudioSource>();
        reel20.spatialBlend=0;reel20.playOnAwake=false;reel20.loop=false;
        parkBed=gameObject.AddComponent<AudioSource>();
        parkBed.playOnAwake=false;parkBed.spatialBlend=0;parkBed.loop=true;parkBed.volume=0;
        parkBed.clip=Resources.Load<AudioClip>("ParkBed");
        if(qa&&stands.clip!=null)Debug.Log("KB02 ROAR "+stands.clip.frequency+" Hz channels "+stands.clip.channels);
    }
    float CrowdLevel(){
        if(Story18)return Audience18();
        if(muted||paused||IsHomer)return 0;
        if(offerCall)return .05f;
        switch(phase){
            case Phase.Auto:return AutoRuns>0?Lerp(.184f,.092f,Clamp01(clock-playClock)):.075f;
            case Phase.Ready:return .108f;
            case Phase.Roll:return Lerp(.112f,.019f,S(.42f,.87f,pitchMode?age/delivery.Travel:dropTime));
            case Phase.Field:return kick.Homer?0:Clean?.17f:.11f;
            case Phase.Recap:return kick.Homer?0:m.LastRuns>0?.19f:.085f;
            case Phase.Final:case Phase.RallyResult:return .05f*(1-S(.24f,1.37f,age));
            default:return 0;
        }
    }
    void LateUpdate(){
        if(filmHold20!=0||!parkBed||!parkBed.clip)return;
        var goal=CrowdLevel();
        bedVolume=muted||paused||IsHomer?0:MoveTowards(bedVolume,goal,Time.unscaledDeltaTime*(goal>bedVolume?.48f:1.2f));
        parkBed.volume=bedVolume;
        if(!parkBed.isPlaying&&bedVolume>.0001f)parkBed.Play();
        else if(phase==Phase.Title&&parkBed.isPlaying&&bedVolume<=0)parkBed.Stop();
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        if(qa&&record&&frame>=2)BedFrame();
#endif
    }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
    bool exportingCrowd;
    void BedFrame(){
        if(!exportingCrowd){
            var t=parkBed.clip;
            if(t.frequency!=24000||t.channels!=1){Debug.LogError("Expected mono 24kHz bed");return;}
            float[] data=new float[t.samples];t.GetData(data,0);
            byte[] bytes=new byte[data.Length*4];System.Buffer.BlockCopy(data,0,bytes,0,bytes.Length);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(qaDir,"bed.raw"),bytes);
            exportingCrowd=true;
        }
        System.IO.File.AppendAllText(System.IO.Path.Combine(qaDir,"bed.tsv"),frame+"\t"+RoundToInt(10000*bedVolume)+"\n");
    }
#endif
    void PauseSound(){
        if(fx!=null)fx.Stop();
        if(stands!=null)stands.Pause();
    }
    int lastChoice20=-1;
    void FX(int id,float volume=1f){
        if(muted||fx==null||!effects[id])return;
        if(id==0&&Editing18){
            if(lastChoice20==Time.frameCount)return;
            lastChoice20=Time.frameCount;
        }
        if(id==15){if(!reel20)return;reel20.volume=volume*.78f;reel20.Play();}
        else if(id==14){stands.volume=volume*.78f;stands.Play();}
        else fx.PlayOneShot(effects[id],volume*.78f);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        if(qa&&record){
            string file=System.IO.Path.Combine(qaDir,"cue"+id+".raw");
            if(!System.IO.File.Exists(file)){
                var data=new float[effects[id].samples];effects[id].GetData(data,0);
                var bytes=new byte[data.Length*4];System.Buffer.BlockCopy(data,0,bytes,0,bytes.Length);
                System.IO.File.WriteAllBytes(file,bytes);
            }
            System.IO.File.AppendAllText(System.IO.Path.Combine(qaDir,"events.tsv"),frame+"\t"+id+"\t"+(int)(volume*1000)+"\n");
        }
#endif
    }
}
}
