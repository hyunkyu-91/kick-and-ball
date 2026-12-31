using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // Separate whole-body drawings for a relaxed watch, a braking side step
    // and looking back into the outfield. Positions in 362 px cells.
    readonly struct Mark19 {
        public readonly Vector2 sole,eye,cap,shirt;
        public Mark19(int x,int y,int ex,int ey,int cx,int cy,int sx,int sy){
            sole=new Vector2(x,y);eye=new Vector2(ex,ey);cap=new Vector2(cx,cy);shirt=new Vector2(sx,sy);
        }
    }
    static readonly Mark19[] watch19={
        new Mark19(188,355,202,83,192,43,194,155),
        new Mark19(182,356,197,84,189,49,194,156),
        new Mark19(182,355,195,82,188,44,191,153),
        new Mark19(177,355,193,84,186,50,188,158),
        new Mark19(168,339,245,84,236,45,218,160),
        new Mark19(168,340,242,85,226,53,211,157),
        new Mark19(167,339,234,83,230,44,208,157),
        new Mark19(161,340,241,86,218,51,210,158),
        new Mark19(191,351,210,67,189,31,191,144),
        new Mark19(189,351,207,68,188,35,186,145),
        new Mark19(190,351,204,67,183,33,185,143),
        new Mark19(190,351,205,67,183,38,187,143)
    };
    void Neutral19(int id,Vector2 at,float height,bool left,float opacity,float t,int mode,bool? offenseOurs=null){
        if(opacity<=0||Event.current!=null&&Event.current.type!=EventType.Repaint)return;
        bool away=offenseOurs.HasValue?!offenseOurs.Value:!pitchMode, mine=!away&&id==0&&(!offenseOurs.HasValue||!pitchMode);
        bool tail=away?!RedMale(id):mine?player.style==1:id%2==1;
        int column=(away?2:0)+(tail?1:0);
        int row=Clamp(mode,0,2);
        var ink=watch19[row*4+column];
        float scale=height/337f;
        Rect box=new Rect(at.x-(left?362-ink.sole.x:ink.sole.x)*scale,at.y-ink.sole.y*scale,362*scale,362*scale);
        var sheet=Tex("C15/Watch19");
        if(!ReadyInk18()){
            GUI.color=A(Color.white,opacity);
            GUI.DrawTextureWithTexCoords(box,sheet,new Rect((column+(left?1:0))*.25f,(2-row)/3f,left?-.25f:.25f,1f/3f));
            return;
        }
        int number=mine?player.number:away?0:Dye17.mintNumbers[id];
        if(!mine&&!away&&number==player.number)number=98;
        Color hair=mine?Swatch(player.hair,true,player.style):away?(Color)Dye17.redHair[id]:Dye17.mintHair[id];
        Color iris=mine?Swatch(player.eyes,false,player.style):(Color)EyeInk[(id*5+2)%EyeInk.Length];
        var m=rosterDye;
        m.SetVector(Dye17.cel,new Vector4(column,row,left?-1:1,opacity));
        m.SetVector(Dye17.detail,new Vector4(0,away?1:0,mine?1:0,-19));
        m.SetVector(Dye17.cut,new Vector4(0,0,number,away?(tail?(id==0?3:1):2):0));
        m.SetVector(Dye17.head,new Vector4(ink.eye.x,ink.eye.y,0,0));
        m.SetVector(Dye17.chest,new Vector4(ink.shirt.x,ink.shirt.y,row==2?50:39,row==2?45:36));
        m.SetVector(Dye17.cap,new Vector4(ink.cap.x,ink.cap.y,26,23));
        m.SetVector(Dye17.badge,new Vector4(ink.shirt.x,ink.shirt.y,0,0));
        m.SetColor(Dye17.hair,hair);m.SetColor(Dye17.iris,iris);
        if(RookieLook){
            var kit=new Kit18(this,away,mine,player.style);
            m.SetVector(Dye17.look,kit.look);
            m.SetTexture(Dye17.crest,kit.crest);m.SetFloat(Dye17.badged,kit.crest?1:0);
            m.SetColor(Dye17.club,kit.primary);m.SetColor(Dye17.trim,kit.trim);m.SetColor(Dye17.shade,kit.skin);
        }else m.SetVector(Dye17.look,Vector4.zero);
        GUI.color=Color.white;
        Graphics.DrawTexture(box,sheet,m);
    }
}
}
