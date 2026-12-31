#if UNITY_EDITOR
using UnityEditor;
using System.IO;
using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    public static void WindChecks(){
        var args=Environment.GetCommandLineArgs();
        int k=Array.IndexOf(args,"-kbQA");
        if(k<0||k+1>=args.Length)throw new InvalidOperationException("KB13 QA path");
        var folder=Path.GetFullPath(args[k+1]);
        if(!folder.StartsWith(Path.GetFullPath("QA/KB15")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("QA isolation");
        Directory.CreateDirectory(folder);
        void Ensure(bool condition,string message){if(!condition)throw new Exception("KB13 "+message);}
        var a=new SeasideActor(null);
        var p=Athlete.Original;
        var p2=p;p2.style=1;p2.hair=3;p2.eyes=3;p2.number=45;
        var p3=p;p3.style=2;p3.hair=2;p3.eyes=1;p3.number=96;
        Color32[] Snap(string name,RenderTexture rt){
            var old=RenderTexture.active;
            try{
                RenderTexture.active=rt;
                var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);
                tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
                var px=tex.GetPixels32();int area=0;int minX=rt.width,maxX=0,minY=rt.height,maxY=0;
                for(int j=0;j<px.Length;j++)if(px[j].a>100){
                    area++;
                    minX=Min(j%rt.width,minX);maxX=Max(j%rt.width,maxX);minY=Min(j/rt.width,minY);maxY=Max(j/rt.width,maxY);
                }
                Debug.Log($"KB13 frame {name} coverage={area} bounds={minX},{minY}..{maxX},{maxY}");
                File.WriteAllBytes(Path.Combine(folder,name+".png"),tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                Ensure(area>100,$"empty {name}");
                return px;
            }finally{RenderTexture.active=old;}
        }
        int Diff(Color32[] x,Color32[] y,bool alpha=false){
            int n=0;for(int j=0;j<x.Length;j++)if(alpha?Abs(x[j].a-y[j].a)>32:
                Abs(x[j].r-y[j].r)+Abs(x[j].g-y[j].g)+Abs(x[j].b-y[j].b)>6)n++;
            return n;
        }
        RenderTexture prior=RenderTexture.active;
        var test=new RenderTexture(32,32,0);test.Create();
        try{
            Ensure(a.ok&&a.Missing==0,"mesh setup");
            RenderTexture.active=test;
            var r1=a.Draw(1,p,-1,SeasideActor.Pose.Lounge,.2f,-26,2,.89f,768);
            var r2=a.Draw(2,p,-1,SeasideActor.Pose.Kick,.71f,-26,2,.89f,768);
            var r3=a.Draw(3,p,-1,SeasideActor.Pose.Lounge,.2f,-26,2,.89f,768);
            Ensure(RenderTexture.active==test,"target");
            var A=Snap("front",r1);var B=Snap("drive",r2);var C=Snap("again",r3);
            int diff=Diff(A,B,true),same=Diff(A,C);
            Debug.Log($"KB13 alpha-change={diff} restored-err={same} skins={a.Skins} graphics={SystemInfo.graphicsDeviceType}");
            Snap("portrait",a.Draw(4,p,-1,SeasideActor.Pose.Face,.49f,-23,.555f,1.536f,612));
            Snap("other",a.Draw(4,p2,-1,SeasideActor.Pose.Face,.49f,24,.552f,1.537f,612));
            Snap("tail",a.Draw(2,p2,-1,SeasideActor.Pose.Run,.15f,62,2,.91f,768));
            Snap("blink",a.Draw(5,p,-1,SeasideActor.Pose.Face,2.638f,5,.49f,1.55f,512));
            Snap("rival",a.Draw(6,p3,3,SeasideActor.Pose.Bowl,.67f,-7,2,.89f,768));
            Snap("back",a.Draw(6,p3,-1,SeasideActor.Pose.Lounge,.72f,188,1.11f,1.277f,768));
            var upright=Snap("weights",a.Draw(7,p,-1,SeasideActor.Pose.Power,0,-29,2,.9f,620));
            var deep=Snap("squat",a.Draw(7,p,-1,SeasideActor.Pose.Power,.73f,-29,2,.9f,620));
            Ensure(Diff(upright,deep,true)>9000,"weights or squat");
            Snap("juggle",a.Draw(7,p,-1,SeasideActor.Pose.Control,0,-58,2,.9f,620));
            var contact=a.Instep();
            Snap("follow",a.Draw(7,p,-1,SeasideActor.Pose.Control,.16f,-58,2,.9f,620));
            Ensure((contact-a.JuggleContact).magnitude<.001f&&a.Instep().y<contact.y-.055f,"juggle");
            var after=Snap("clean",a.Draw(7,p,-1,SeasideActor.Pose.Lounge,.2f,-26,2,.89f,768));
            Ensure(Diff(A,after)<65,"leaked training prop");
            var first=a.Draw(8,p,-1,SeasideActor.Pose.Face,1,11,.5f,1.55f,420,true);
            int pre=a.Draws;
            var again=a.Draw(8,p,-1,SeasideActor.Pose.Face,1,11,.5f,1.55f,420,true);
            Ensure(first==again&&a.Draws==pre,"cache");
            a.Draw(8,p,-1,SeasideActor.Pose.Face,1,21,.5f,1.55f,420,true);
            a.Draw(8,p2,-1,SeasideActor.Pose.Face,1,21,.5f,1.55f,420,true);
            Ensure(a.Draws==pre+2,"cache invalidation");
            int mat0=Resources.FindObjectsOfTypeAll<Material>().Length;
            for(int j=0;j<100;j++)a.Draw(12,j%2==0?p:p2,j%2==0?-1:3,SeasideActor.Pose.Run,.03f*j,-18,2.466f,.87f,160);
            int mat1=Resources.FindObjectsOfTypeAll<Material>().Length;
            Ensure(mat1==mat0,$"materials {mat0}=>{mat1}");
            Ensure(diff>4000&&same<65,"pose ordering or restoration");
            var result=$"KB13 WIND PASS skins={a.Skins} alpha-change={diff} restored-err={same} materials={mat0}/{mat1} draws={a.Draws}";
            Debug.Log(result);File.WriteAllText(Path.Combine(folder,"report.txt"),result+"\n");
        }finally{RenderTexture.active=prior;test.Release();UnityEngine.Object.DestroyImmediate(test);a.Dispose();}
    }
}
}
#endif
