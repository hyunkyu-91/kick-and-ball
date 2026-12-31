using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
public sealed partial class Game {
    // The athlete pass stays in the sky, the match stub sits at the feet.
    // Each entry owns both its drawing bounds and its press/release target.
    enum LobbyItem { Match, Clutch, Derby, Practice, Series, Staff, Player, Sound }
    Rect LobbyFace(LobbyItem id){
        bool bat=selectedDuty==Match.Role.Kicker;
        switch(id){
            case LobbyItem.Match:return RWStart;
            case LobbyItem.Clutch:return RWQuick(1);
            case LobbyItem.Derby:return bat?RWQuick(2):Rect.zero;
            case LobbyItem.Practice:return RWQuick(0);
            case LobbyItem.Series:return RWNav(3);
            case LobbyItem.Staff:return RWNav(2);
            case LobbyItem.Player:return HasResume?new Rect(14,topPad+15,285,74):RWNav(1);
            default:return Face(483,topPad+53,68,68);
        }
    }
    void AthletePass(){
        Rect r=LobbyFace(LobbyItem.Player);
        bool hover=IsOver(r);
        if(Held(r))r.y+=3;
        float y=r.center.y;
        Fill(Move(r,0,3),A(Carbon,.52f),18);
        Fill(Grow(r,1),hover?Teal:Milk,18);
        Surface(Grow(r,-1),Stock.Dusk,17);
        int worn=selectedDuty==Match.Role.Kicker?book.equipped:book.armWorn;
        if(worn==0)Pictogram(Symbol.Notes,53,y,67);
        else if(selectedDuty==Match.Role.Kicker)Badge(worn,53,y,70,true);
        else Center("ArmBadge"+worn,53,y,69,69);
        NameLabel(93,y-13,23,112,Wh,-1);
        bool max=level==10;
        Text("Lv."+level,93,y+15,16,Teal,-1);
        SoftBox(140,y+12,61,8,3,Line);
        float fraction=max?1:points%100*.01f;
        if(fraction>0)SoftBox(140,y+12,61*fraction,8,3,max?Sun:Teal);
        Box(216,y-18,1,36,Line);
        Text(HasResume?"편집":book.Bank>0?"훈련":"수첩",248,y-1,18,!HasResume&&book.Bank>0?Gold:Wh);
        Arrow(282,y,7,Teal);
        if(!HasResume&&book.Bank>0){
            Center("Spot",285,y-29,36,36,Carbon);
            Center("Spot",285,y-29,32,32,Sun);
            Text(book.Bank.ToString(),285,y-30,18,Ink);
        }
    }
}
}
