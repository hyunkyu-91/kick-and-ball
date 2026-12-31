#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
public sealed partial class Game {
    static void ContactAudit(StringBuilder log){
        var table=ReadStrips();
        foreach(var row in table){
            var tex=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/"+row.Value.path+".png");
            if(tex==null||tex.width!=1664||tex.height!=1248||tex.mipmapCount<2)
                throw new Exception("Invalid motion texture "+row.Key);
            foreach(var frame in row.Value.poses){
                var p=frame.origin+frame.marker;
                if(p.x<0||p.x>=416||p.y<0||p.y>=416)
                    throw new Exception("Point outside pose "+row.Key);
            }
        }
        if(table.Count!=14)throw new Exception("Missing motion sheets");
        var release=new Vector2(anchorStep[7],PitchFeet)+table["Bowl"].poses[7].Offset(PitchSize);
        var gap=Vector2.Distance(release,ServePoint(0,0,0));
        if(gap>.05f||BowlBeat(.999f,-.001f,true)!=7||BowlBeat(1,0,false)!=7)throw new Exception("Release discontinuity");
        log.AppendLine($"C15 import={table.Count} textures, release gap={gap:F4}px");
        foreach(var k in new[]{"StrikeRed","StrikeRedBoy","StrikeMint","StrikeMintGirl"}){
            bool replay=k.StartsWith("StrikeMint");
            var tip=table[k].poses[StrikeBeat(0)].Offset(replay?323:OpponentSize);
            if(tip.x> -50||Abs(tip.y+(replay?25:18))>20)throw new Exception("Check instep "+k+" "+tip);
            log.AppendLine($"C15 {k} contact pose=5 instep={tip}");
        }
        foreach(int hz in new[]{15,24,30,60,120}){
            for(int i=0;i<100;i++){
                float over=i/(100f*hz);
                if(StrikeBeat(over-Max(0,over-.022f))!=5||HandBeat(over)!=2)
                    throw new Exception("Skipped catch or strike at "+hz);
            }
        }
        if(LeapBeat(0)!=10||HandBeat(ReleaseAfter)!=6||SlideBeat(.20f)!=11)
            throw new Exception("Out of phase");
        log.AppendLine("C15 timings checked: 15,24,30,60,120 simulated fps, 100 onset phases per rate");
        Debug.Log("KB15 CONTACT PASS");
    }
    public static void WindBalance(){
        var args=Environment.GetCommandLineArgs();
        int k=Array.IndexOf(args,"-kbQA");
        if(k<0||k+1>=args.Length)throw new InvalidOperationException("KB13 QA path");
        var folder=Path.GetFullPath(args[k+1]);
        if(!folder.StartsWith(Path.GetFullPath("QA/KB16")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)
        && !folder.StartsWith(Path.GetFullPath("QA/KB18")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)
        && !folder.StartsWith(Path.GetFullPath("QA/KB17")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("QA isolation");
        Directory.CreateDirectory(folder);
        var report=new StringBuilder();
        ContactAudit(report);
        TransitionAudit(report);
        int losses=0,ups=0,tests=0,proof=0,blind=0,miss=0;
        Kick Short(int step)=>Kick.Solve(.120f,Kick.Ray(-29)*120,.215f,0,5,-1,0,.004f*step,0,step,-23);
        report.AppendLine($"low bend -23: base={Short(0).result} {Short(0).distance:F3}m step={Short(1).result} {Short(1).distance:F3}m");
        var rng=new System.Random(935311);
        float Between(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
        for(int i=0;i<18000;i++){
            int n=rng.Next(1,10),f=rng.Next(6),t=rng.Next(6),side=rng.Next(-1,2);
            float lane=Between(-1.05f,1.05f),timing=Between(-.175f,.175f);
            float angle=Between(-44,44),bend=i%3==0?0:Between(-27,27);
            Vector2 d=Kick.Ray(angle)*Between(54,i%2==0?132:242);
            float duration=Between(.11f,.32f),aid=i%7==0?.008f:0,extra=i%4==0?3:0;
            Kick Try(int l,int p,int a)=>Kick.Solve(timing,d,duration,lane,l,side,extra+p*1.25f,aid+a*.004f,p,a,bend);
            var prior=Try(n,f,t);
            void Compare(Kick next,string name){
                tests++;
                int delta=Kick.Value(next.result)-Kick.Value(prior.result);
                if(delta>0)ups++;
                if(delta<0&&losses++<5)report.AppendLine($"loss {i} {name} bend={bend:F2} len={d.magnitude:F2} {prior.result}->{next.result}");
            }
            Compare(Try(n+1,f,t),"level");Compare(Try(n,f+1,t),"power");Compare(Try(n,f,t+1),"accuracy");
        }
        report.AppendLine($"same input comparisons={tests} gain={ups} losses={losses}");
        for(int n=1;n<=10;n+=3){
            int hr=0,hit=0,total=0;
            for(int a=-24;a<=24;a+=4)for(int b=-90;b<=90;b+=3)for(int j=0;j<=2;j++){
                var ball=Kick.Solve(b*.001f,Kick.Ray(a)*(182+22*j),.224f,0,n);
                if(ball.Homer)hr++;if(Kick.Value(ball.result)>0)hit++;total++;
            }
            report.AppendLine($"lv={n} grid={total} hits={hit} HR={hr}");
        }
        foreach(float timing in new[]{.046f,.048f}){
            Kick Sample(int p,int t)=>Kick.Solve(timing,Vector2.down*230,.195f,0,1,0,p*1.25f,t*.004f,p,t);
            report.AppendLine($"exercise {(timing*1000):F0} ms: {Sample(0,0).distance:F3} {Sample(0,0).result} power={Sample(1,0).distance:F3} {Sample(1,0).result} touch={Sample(0,1).distance:F3} {Sample(0,1).result}");
        }
        int[] speed={1330,840,340};
        for(int tune=0;tune<=6;tune+=6)for(int pattern=0;pattern<4;pattern++){
            int pcount=0,swings=0,contact=0,live=0,hits=0,inner=0;
            for(int seed=0;seed<600;seed++){
                var log=default(Battery);
                for(int j=0;j<18;j++){
                    int sign=(seed%2==1?-1:1)*(pattern==1&&j%2==1?-1:1);
                    var p=Delivery.Roll((pattern==3?0:-55)*sign,(pattern==3?0:18)*sign,pattern>=2?1330:speed[j%3],1,0,tune);
                    if(!p.Legal)throw new Exception("Not a strike");
                    int order=seed%9+1;
                    var r=PlateRead.Judge(p,log,seed,order,0,j%3);
                    var q=p;q.bend=0;
                    var alt=PlateRead.Judge(q,log,seed,order,0,j%3);
                    if(alt.swing!=r.swing||alt.guess!=r.guess||alt.lag!=r.lag)blind++;
                    log.Add(p);
                    if(j<3)continue;
                    pcount++;if(r.swing)swings++;if(r.contact)contact++;if(r.Live)live++;
                    if(Kick.Value(r.Outcome)>0)hits++;if(j%3==2&&r.swing)inner++;
                }
            }
            report.AppendLine($"tune={tune} pattern={pattern} eligible={pcount} swing={swings} protect={inner} contact={contact} live={live} hits={hits}");
            if(pattern==0){proof+=contact;if(contact<400||swings>pcount*.92f)miss++;}
        }
        report.AppendLine($"early read changes={blind}");
        File.WriteAllText(Path.Combine(folder,"balance.txt"),report.ToString());
        Debug.Log($"KB15 BALANCE tests={tests} improved={ups} loss={losses} contacts={proof} leaks={blind}");
        if(!folder.EndsWith("Before",StringComparison.OrdinalIgnoreCase)&&(blind+miss+losses>0||ups==0||Short(1).result!=Result.Single||Short(0).result!=Result.Single))
            throw new InvalidOperationException("KB13 mechanical regression");
    }
}
}
#endif
