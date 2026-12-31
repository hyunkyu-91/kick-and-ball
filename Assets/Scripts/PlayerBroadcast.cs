using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
public sealed partial class Game {
    // Keep the portraits on the controlled player's side of the broadcast.
    // Only the compact score and occupied bases stay over a live ball.
    bool TrackingField=>phase==Phase.Field||phase==Phase.Recap&&(pitchMode?read.Live:kick.distance>0&&(!kick.Homer||HomeScene21));

    void FaceNumber(float x,float y,bool compact){
        float w=compact?62:78,h=compact?46:57;
        var card=Face(x,y,w,h);
        Fill(Grow(card,1),Carbon,9);
        Surface(card,Stock.Mint,8);
        GUI.color=Color.white;
        if(HasHero)Portrait(9,player,new Rect(card.x-2,card.y-6,w+4,h+6),true);
        else GUI.DrawTextureWithTexCoords(new Rect(card.x-2,card.y-6,w+4,h+6),Tex("HoduPass"),new Rect(.005f,.352f,.835f,.648f));
        float px=card.x+(compact?12:14),py=card.yMax-6;
        Fill(Face(px,py,compact?30:36,compact?20:24),Carbon,5);
        Text(PlayerNumber,px,py-1,compact?15:18,Milk);
    }
    void AtPlateID(float line){
        bool title=ownTraining&&book.equipped>0;
        FaceNumber(51,line-1,false);
        float width=title?78:111;
        NameLabel(100,line-12,22,width,Milk,-1);
        Text(title?Titles[book.equipped]:DisplayedOrder,100,line+13,16,Teal,-1);
        if(title){
            Center("Spot",201,line,46,46,Ink);
            Badge(book.equipped,201,line,43,true);
        }
    }
    void MyPitchLine(float line,int count){
        var card=new Rect(15,line-25,299,49);
        Fill(card,A(Indigo,.96f),9);
        FaceNumber(47,line-1,true);
        NameLabel(90,line-11,18,95,Milk,-1);
        Text(RoleName(m.Assignment)+" 투수",90,line+10,15,Teal,-1);
        Box(190,line-15,1,30,Line);
        Text(count+"구",217,line-1,count>99?15:18,Milk);
        Text(m.Ks+"삼진",274,line-1,17,Teal);
    }
    void InPlayBoard(float y,int inning,bool top){
        // Same team order and scores as the full scorebug. Count and pitch
        // profile can wait until the next pitch; keep the sky and grass clear.
        Line21 live=LiveNumbers21();
        var band=new Rect(16,y+3,406,58);
        Fill(band,Indigo,10);
        Fill(new Rect(16,y+3,182,58),Parchment,9);
        float cy=band.center.y;
        Center("Mint",42,cy,33,30);
        Lead(live.ours.ToString(),82,cy-1,live.ours>99?19:26,Indigo);
        RWText(":",109,cy-2,19,DimType);
        Lead(live.theirs.ToString(),136,cy-1,live.theirs>99?19:26,Indigo);
        Center("Bolt",174,cy,32,30);
        Box(198,cy-17,1,34,Line);
        Text(inning+"회",226,cy-1,20,Milk);
        Text(top?"초":"말",255,cy-1,18,Gold);
        LiveBags21(305,cy,.8f,live.bags);
        Box(345,cy-17,1,34,Line);
        Text("OUT",383,cy-11,14,Ice);
        for(int i=0;i<3;i++)Center("Spot",366+i*17,cy+10,12,12,i<live.outs?Red:Line);
    }
}
}
