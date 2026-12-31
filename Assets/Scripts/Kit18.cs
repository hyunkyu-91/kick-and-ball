using UnityEngine;
using static UnityEngine.Mathf;

namespace KickAndBall {
public sealed partial class Game {
    // A rendering snapshot. Nothing here is persistent or copied into Athlete.
    // face control = active, selected face, sex, hairstyle. Non-player bodies
    // keep their authored anatomy, head and complexion.
    readonly struct Kit18 {
        public readonly Color primary,trim,skin;
        public readonly Texture crest;
        public readonly Vector4 look;
        public readonly bool left;
        public readonly int key;
        public Kit18(Game game,bool away,bool mine,int style){
            int club=away?game.AwayClub18:game.HomeClub18;
            bool signed=club>=0&&club<8;
            primary=signed?RookieClubs.Main(club):(Color)new Color32(65,96,154,255);
            trim=signed?RookieClubs.Accent(club):(Color)new Color32(167,218,245,255);
            crest=signed?game.Crest18(club):null;
            int face=mine?Clamp(game.Face18,0,2):0;
            int tone=mine?Clamp(game.Skin18,0,3):0;
            skin=tone==1?new Color32(255,235,222,255):tone==2?new Color32(222,157,117,255):
                 tone==3?new Color32(147,84,62,255):new Color32(255,220,201,255);
            bool female=mine?game.Female18:style==1;
            look=new Vector4(1,face,female?1:0,style);
            left=mine&&game.Left18;
            key=1+(((((club+1)*4+tone)*3+face)*2+(female?1:0))*2+(left?1:0))*2+(mine?1:0);
        }
    }
}
}
