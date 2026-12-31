using UnityEngine;
using static UnityEngine.Mathf;
namespace KickAndBall {
public sealed partial class Game {
    // Production art anchors, measured from the top left of each painting.
    // Eyelids, hair and the shirt print are independent of the runner's feet.
    struct InkMap {
        public Vector2 paper;
        public Vector4 head,a,b,shirt,old,source,fit,avoid;
        public float rotation,lean;
        public Color fabric;
        public InkMap(int w,int h,Vector4 hair,Vector4 left=default,Vector4 right=default){
            paper=new Vector2(w,h);head=hair;a=left;b=right;
            shirt=old=avoid=default;
            source=fit=new Vector4(0,0,1,1);rotation=lean=0;
            fabric=new Color32(27,191,157,255);
        }
        public InkMap Print(float cx,float cy,float w,float h,float angle,float skew,Vector4 old7=default){
            shirt=new Vector4(cx,cy,w,h);
            rotation=angle;lean=skew;old=old7;
            return this;
        }
        public InkMap Protect(float x1,float y1,float x2,float y2){
            avoid=new Vector4(x1,y1,x2,y2);return this;
        }
    }
    static Vector4 V(float a,float b,float c,float d)=>new Vector4(a,b,c,d);
    static bool IndividualPainting(string id){
        switch(id){
            case "HoduPass":case "Hodu":case "HoduRoll":case "Instinct":case "Duel":
            case "Coach":case "SecondTalk":case "ScoutNote":case "DriveStart":
            case "DriveBest":case "HoduSpark":case "HoduFocus":return true;
            default:return false;
        }
    }
    static string ArtworkPath(string id,int who){
        if(who==0&&id=="HoduSpark")return "Players/Classic/Spark";
        if(who==0&&id!="Hodu"&&id!="HoduPass"&&id!="HoduRoll")return TexturePath(id);
        string path=who==1?"Players/Swift/":who==2?"Players/Crest/":"Players/Classic/";
        return path+(id=="Hodu"?"Kick":id=="HoduPass"?"Pass":id=="HoduRoll"?"Roll":
            id=="Instinct"?"Instinct":"Scenes/"+id);
    }
    static InkMap Painting(string id,int who){
        bool first=who==0,swift=who==1;
        switch(id){
          case "HoduPass":
            if(first)return new InkMap(1254,1254,V(104,189,880,707),V(605,469,48,74),V(728,500,34,62))
                .Print(578,1093,289,215,0,.115f);
            if(swift)return new InkMap(1254,1254,V(0,122,872,950),V(602,473,54,75),V(730,508,38,65))
                .Print(575,1091,276,219,0,.11f);
            return new InkMap(1254,1254,V(135,215,886,711),V(612,460,47,66),V(729,502,32,55))
                .Print(580,1095,272,219,0,.11f);
          case "Hodu":
            if(first)return new InkMap(1254,1254,V(366,85,797,331),V(615,292,25,40),V(677,302,23,37))
                .Print(493,487,126,92,9,.16f);
            if(swift)return new InkMap(1254,1254,V(151,43,811,425),V(625,291,27,42),V(687,306,18,33))
                .Print(492,490,122,91,9,.15f);
            return new InkMap(1254,1254,V(352,111,800,348),V(619,286,22,32),V(678,303,17,27))
                .Print(493,488,117,87,9,.15f);
          case "HoduRoll":
            if(first)return new InkMap(1254,1254,V(490,117,1031,450),V(825,393,33,43),V(901,399,27,43))
                .Print(661,612,113,83,2,.35f);
            if(swift)return new InkMap(1254,1254,V(283,81,1028,535),V(824,383,36,51),V(902,398,25,40))
                .Print(655,613,112,84,3,.36f);
            return new InkMap(1254,1254,V(486,174,1043,456),V(828,383,28,40),V(901,395,23,33))
                .Print(655,610,111,82,2,.36f);
          case "Instinct":
            if(first)return new InkMap(1122,1402,V(0,189,1080,1070),V(546,571,78,76),V(769,603,47,64));
            if(swift)return new InkMap(1122,1402,V(0,0,1122,1193),V(554,581,86,96),V(768,617,50,79));
            return new InkMap(1122,1402,V(0,200,1032,1038),V(589,563,71,86),V(778,610,42,66));
          case "Coach":
            return new InkMap(1882,836,V(0,50,578,836));
          case "ScoutNote":
            return new InkMap(1672,941,V(321,406,440,496));
          case "Duel":
            if(first)return new InkMap(1923,818,V(0,0,915,810),V(521,449,78,115),V(685,497,47,88));
            if(swift)return new InkMap(1922,818,V(0,0,934,818),V(525,450,77,121),V(681,495,42,84));
            return new InkMap(1922,818,V(0,0,949,705),V(519,449,70,121),V(693,492,39,85));
          case "SecondTalk":
            return new InkMap(1672,941,V(1018,102,1672,654),V(1144,457,20,51),V(1218,463,31,57));
          case "HoduFocus":
            return new InkMap(1536,1024,V(804,20,1528,708),V(swift?1033:1039,452,35,47),V(1141,414,39,49)).Protect(797,502,1125,719);
          case "HoduSpark":
            return new InkMap(1536,1024,V(940,94,1536,675),V(1100,363,22,38),V(1194,326,29,44))
                .Protect(1060,388,1243,593).Print(1250,865,203,151,11,.27f);
          case "DriveStart":
            return new InkMap(1983,793,V(1289,60,1964,750),V(1458,362,24,50),V(1559,335,31,59)).Protect(1451,397,1611,499);
          case "DriveBest":
            return new InkMap(1983,793,V(1294,43,1983,694)).Protect(1485,371,1726,572);
          default:return default;
        }
    }
}
}
