#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    void MeasureContact(){
        using(var target=new StreamWriter(Path.Combine(qaDir,"sweep.csv"))){
            target.WriteLine("level,shade,lane,len,deg,error,travel,angle,kind");
            foreach(int lv in new[]{1,5,10}){
                int total=0,hr=0,hit=0,down=0,drives=0,demoted=0,kept=0,baseDrop=0;
                for(int i=-8;i<=8;i++)for(int x=-200;x<=200;x+=20){
                    var k=Kick.Solve(i*.01f,new Vector2(x,-210),.215f,0,lv);
                    total++;if(k.Homer)hr++;
                    if(k.result>=Result.Single&&k.result<=Result.HomeRun)hit++;
                }
                Debug.Log($"KB03 SAMPLE old-grid Lv{lv} n={total} H={hit} HR={hr}");
                int aimed=0,centre=0,wide=0,blocked=0,low=0,pairs=0;
                foreach(int shift in new[]{-1,0,1})
                foreach(float lane in new[]{-.86f,0,.86f})
                foreach(int len in new[]{60,100,120,135,140,165,210,235})
                for(int a=-44;a<=44;a+=4)
                for(int n=-160;n<=160;n+=10){
                    var d=Kick.Ray(a)*len;
                    var k=Kick.Solve(n*.001f,d,.215f,lane,lv,shift);
                    target.WriteLine($"{lv},{shift},{lane:F2},{len},{a},{n},{k.distance:F2},{k.angle:F2},{k.result}");
                    if(lv==1){
                        var b=Kick.Solve(n*.001f,d,.215f,lane,10,shift);
                        var coached=Kick.Solve(n*.001f,d,.215f,lane,10,shift,9,.048f);
                        if(len>=136&&shift!=0&&Kick.Value(k.result)>0){
                            var middle=Kick.Solve(n*.001f,d,.215f,lane,5,shift);
                            if(Kick.Value(k.result)>Kick.Value(middle.result)||Kick.Value(middle.result)>Kick.Value(b.result))baseDrop++;
                            if(Kick.Value(k.result)>Kick.Value(b.result)||Kick.Value(b.result)>Kick.Value(coached.result))demoted++;
                            if(b.controlled)kept++;
                            drives++;
                        }
                        if(len<136&&k.result==Result.Single&&(b.result!=Result.Single||coached.result!=Result.Single))down++;
                    }
                    if(Abs(n)<=80&&shift!=0&&len==100){
                        if(Abs(a)==32&&a*shift<0){if(k.result==Result.Single)aimed++;pairs++;}
                        if(Abs(a)==32&&a*shift>0&&k.result==Result.Single)blocked++;
                        if(a==0&&k.result==Result.Single)centre++;
                        if(k.Homer||k.result==Result.FlyOut)low++;
                    }
                    if(k.Homer&&Abs(k.angle)>45)wide++;
                }
                if(lv==1){
                    Debug.Log($"KB03 CONTROL juniorHits={drives} savedByControl={kept} lostBases={baseDrop} downgraded={demoted}");
                    Check03(baseDrop==0&&demoted==0,"growth cost a hit");
                }
                Debug.Log($"KB03 LANE lv={lv} controlled n={pairs} open={aimed} through-defence={blocked} centre={centre} ground-to-fly={low} invalid-hr={wide} growth-lost-single={down}");
                Check03(aimed>blocked&&aimed>centre&&low==0&&wide==0&&down==0,"no placement value or lost single");
            }
        }
        int placement=0,constant=0,jack=0,read=0,homerPlus=0;
        for(int row=-3;row<=3;row++)for(int time=-10;time<=10;time++){
            float l=row*.28f,err=time*.01f;
            var plain=Kick.Solve(err,Vector2.down*231,.207f,l,1);
            var power=Kick.Solve(err,Kick.Ray(l*30)*231,.207f,l,1);
            var improved=Kick.Solve(err,Kick.Ray(l*30)*231,.207f,l,10);
            var ace=Kick.Solve(err,Kick.Ray(l*30)*231,.207f,l,10,0,9,.024f);
            if(plain.Homer)constant++;if(power.Homer)placement++;
            if(improved.Homer)jack++;if(ace.Homer)homerPlus++;
            if(!plain.Homer&&power.Homer)read++;
        }
        Debug.Log($"KB03 MATCH SIDE 147 inputs straight HR={constant}, matched HR={placement}, Lv10 HR={jack}, trained Lv10 HR={homerPlus}, turned={read}");
        Check03(placement>constant&&jack>placement&&homerPlus>jack&&homerPlus<147,"growth or aim has no value");
        // A plain short gap kick is safer than lofting at the same corner.
        int ground=0,deep=0,fly=0,totalShots=0;
        foreach(int shade in new[]{-1,1})foreach(float lane in new[]{-.86f,0,.86f})
        foreach(int a in new[]{32,36,40})for(int ms=-80;ms<=80;ms+=10){
            Vector2 d=Kick.Ray(-shade*a);
            Kick x=Kick.Solve(ms*.001f,d*100,.215f,lane,1,shade);
            Kick y=Kick.Solve(ms*.001f,d*210,.215f,lane,1,shade);
            if(x.result==Result.Single)ground++;
            if(y.result>=Result.Single&&y.result<=Result.HomeRun)deep++;
            if(y.result==Result.FlyOut)fly++;
            totalShots++;
        }
        Debug.Log($"KB03 CORNER total={totalShots} lowHit={ground} longHit={deep} fly={fly}");
        Check03(ground>deep&&fly>0&&deep>0,"corner choices collapsed");
        CheckSave();
    }
    void CheckSave(){
        var first=RecordBook.Start(3,120);
        var folder=Path.Combine(qaDir,"recovery");
        var a=new BookStore(folder);
        Check03(a.Read()==null&&a.Write(first),"blank save");
        first.Train(true);
        Check03(a.Write(first),"second save");
        var b=new BookStore(folder).Read();
        Check03(b!=null&&b.force==1&&b.Bank==2,"restart");
        File.WriteAllText(Path.Combine(folder,"wings1.json"),"{");
        var c=new BookStore(folder);
        var prior=c.Read();
        Check03(c.Recovered&&prior!=null&&prior.force==0&&prior.Bank==3&&c.Write(prior),"recover preceding copy");
        File.WriteAllText(Path.Combine(folder,"wings0.json"),"{\"format\":21}");
        var d=new BookStore(folder);var copy=d.Read();
        Check03(copy!=null&&d.Locked&&!d.Write(copy),"future data protection");
        Check03(!first.SetBadge(4)&&first.equipped==0,"locked badge");
        first.hits=8;first.homers=4;first.rbis=7;
        first.CreditTitles(true,true);
        Check03(first.badges==3&&!first.SetBadge(4),"premature advanced award");
        first.rbis++;first.CreditTitles(false,false);
        Check03(first.badges==7&&first.SetBadge(3)&&first.AddedMetres(true)>first.AddedMetres(false),"rbi threshold");
        first.homers++;first.CreditTitles(true,false);
        Check03(first.badges==15&&first.SetBadge(4)&&first.Valid(),"homer threshold");
        Debug.Log("KB03 BOOK two generations / recover damaged / block unknown / locked title exercised");
    }
}
}
#endif
