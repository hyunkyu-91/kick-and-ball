using System.Collections.Generic;
using UnityEngine;
namespace KickAndBall {
public sealed partial class Game {
    // Character art lives in the same paper rectangle as the original.
    // Foot placement, travel time and the collision model stay unchanged.
    readonly struct PlayerCel {
        public readonly string atlas;
        public readonly InkMap map;
        public PlayerCel(InkMap print){atlas=null;map=print;}
        public PlayerCel(InkMap print,string sheet,int w,int h,Vector4 cell,Vector4 fit){
            atlas=sheet;
            print.source=V(cell.x/w,cell.y/h,cell.z/w,cell.w/h);
            float size=print.paper.x;
            print.fit=fit/size;
            map=print;
        }
    }
    static InkMap PosePrint(int size,int chin,Vector4 eyes,Vector4 shirt,float turn,float lean,Vector4 old=default){
        bool close=size>256;
        Vector4 irisA=eyes.x>0?V(eyes.x,eyes.y,close?18:9,close?26:13):default;
        Vector4 irisB=eyes.z>0?V(eyes.z,eyes.w,close?18:8,close?26:12):default;
        // Keep lips and skin below the eyes clear of the hair dye. On
        // closed-eye frames the player's smile occupies the same area.
        var ink=new InkMap(size,size,V(close?102:0,0,size,chin),irisA,irisB);
        if(close){
            ink.head.w=303;
            ink=ink.Protect(165,eyes.y>0?eyes.y+19:190,222,254);
        }
        else if(eyes.x>0){
            float mid=eyes.z>0?(eyes.x+eyes.z)*.5f:eyes.x;
            float y=Mathf.Max(eyes.y,eyes.w)+7;
            ink=ink.Protect(mid-8,y,mid+10,y+21);
        }
        return ink.Print(shirt.x,shirt.y,shirt.z,shirt.w,turn,lean,old);
    }
    // The three registrations for a frame follow the player's style order.
    // Every crop has transparent padding. Coordinates are in artist pixels.
    static class PlayerMotionData {
        public static readonly Dictionary<string,PlayerCel[]> Frames=new Dictionary<string,PlayerCel[]>{
            {"hero0",new[]{
                new PlayerCel(PosePrint(256,132,V(131.5f,73,152.5f,73.3f),V(132,134,29,22),2,0.08f,V(122,121,143,148))),
                new PlayerCel(PosePrint(256,147,V(133.8f,76,153.7f,76.1f),V(129,138,29,22),2,0.08f),"Players/Swift/Action/Hero",1254,1254,V(151,16,368,589),V(46.389f,12.389f,148.212f,237.222f)),
                new PlayerCel(PosePrint(256,134,V(134.1f,77,153,77.9f),V(131,136,29,22),2,0.08f),"Players/Crest/Action/Hero",1254,1254,V(181,14,330,581),V(61.118f,12.366f,134.764f,237.267f)),
            }},
            {"hero1",new[]{
                new PlayerCel(PosePrint(256,160,V(151.1f,116.5f,171.2f,115.5f),V(132,162,22,15),9,0.32f,V(116,151,146,174))),
                new PlayerCel(PosePrint(256,156,V(150.8f,114.3f,170.9f,115),V(128,158,22,15),9,0.32f),"Players/Swift/Action/Hero",1254,1254,V(730,87,337,501),V(54.799f,45.369f,137.402f,204.262f)),
                new PlayerCel(PosePrint(256,159,V(153.2f,118.5f,171.6f,120.1f),V(128,161,22,15),9,0.32f),"Players/Crest/Action/Hero",1254,1254,V(744,78,342,503),V(59.064f,45.376f,138.873f,204.248f)),
            }},
            {"hero2",new[]{
                new PlayerCel(PosePrint(256,128,V(143.2f,70.1f,164.2f,76.3f),V(135,130,22,17),12,0.18f,V(124,118,148,143))),
                new PlayerCel(PosePrint(256,147,V(145.1f,71.8f,164.1f,77.8f),V(135,130,22,17),12,0.18f),"Players/Swift/Action/Hero",1254,1254,V(159,647,338,587),V(52.574f,15.404f,134.852f,234.192f)),
                new PlayerCel(PosePrint(256,128,V(145.4f,74.2f,163.8f,79.6f),V(134,130,22,17),12,0.18f),"Players/Crest/Action/Hero",1254,1254,V(190,647,295,576),V(68.013f,15.373f,119.974f,234.254f)),
            }},
            {"hero3",new[]{
                new PlayerCel(PosePrint(256,127,V(125.1f,72.8f,145,74.5f),V(130,129,26,19),3,0.08f,V(121,116,143,145))),
                new PlayerCel(PosePrint(256,147,V(124.6f,72.5f,141.4f,74.2f),V(134,140,26,19),3,0.08f),"Players/Swift/Action/Hero",1254,1254,V(715,646,384,592),V(47.894f,13.404f,153.202f,236.192f)),
                new PlayerCel(PosePrint(256,136,V(126,76.2f,146.6f,78.7f),V(130,138,26,19),3,0.08f),"Players/Crest/Action/Hero",1254,1254,V(741,642,347,591),V(59.16f,13.401f,138.681f,236.197f)),
            }},
            {"heroRun0",new[]{
                new PlayerCel(PosePrint(256,143,V(171.6f,101,187.3f,101.1f),V(146,145,23,16),16,0.27f,V(134,132,158,157))),
                new PlayerCel(PosePrint(256,147,V(171.4f,99.8f,187.6f,104.2f),V(141,143,23,16),16,0.27f),"Players/Swift/Action/HeroRun",1254,1254,V(60,31,523,553),V(33.158f,27.488f,197.684f,209.024f)),
                new PlayerCel(PosePrint(256,144,V(172,103.2f,186.1f,104.3f),V(139,146,23,16),16,0.27f),"Players/Crest/Action/HeroRun",1254,1254,V(84,37,483,527),V(35.645f,27.412f,191.711f,209.175f)),
            }},
            {"heroRun1",new[]{
                new PlayerCel(PosePrint(256,143,V(158,101.3f,172.5f,101.3f),V(130,145,21,15),19,0.25f,V(116,132,143,157))),
                new PlayerCel(PosePrint(256,147,V(159,101.4f,173.8f,105.5f),V(126,142,21,15),19,0.25f),"Players/Swift/Action/HeroRun",1254,1254,V(766,31,408,577),V(47.481f,27.46f,157.029f,222.079f)),
                new PlayerCel(PosePrint(256,143,V(155.7f,103.3f,171.4f,105.9f),V(124,145,21,15),19,0.25f),"Players/Crest/Action/HeroRun",1254,1254,V(756,43,358,550),V(57.673f,27.384f,144.653f,222.232f)),
            }},
            {"heroRun2",new[]{
                new PlayerCel(PosePrint(256,131,V(166,95.7f,0,0),V(122,133,13,17),6,0.15f,V(112,119,131,147))),
                new PlayerCel(PosePrint(256,147,V(167.6f,93.7f,0,0),V(131,134,13,17),6,0.15f),"Players/Swift/Action/HeroRun",1254,1254,V(46,656,559,562),V(26.058f,24.498f,209.874f,211.004f)),
                new PlayerCel(PosePrint(256,134,V(169.3f,97.5f,0,0),V(126,136,13,17),6,0.15f),"Players/Crest/Action/HeroRun",1254,1254,V(57,668,545,534),V(23.243f,24.418f,215.513f,211.163f)),
            }},
            {"heroRun3",new[]{
                new PlayerCel(PosePrint(256,139,V(165,98.4f,176.5f,97.5f),V(135,141,19,15),16,0.25f,V(124,128,147,155))),
                new PlayerCel(PosePrint(256,147,V(162.9f,99.3f,176.2f,99.1f),V(132,141,19,15),16,0.25f),"Players/Swift/Action/HeroRun",1254,1254,V(745,651,429,586),V(41.114f,24.464f,164.773f,225.073f)),
                new PlayerCel(PosePrint(256,140,V(160.8f,101,176,100.1f),V(133,142,19,15),16,0.25f),"Players/Crest/Action/HeroRun",1254,1254,V(746,667,368,553),V(55.887f,24.378f,149.226f,224.244f)),
            }},
            {"Slide0",new[]{
                new PlayerCel(PosePrint(256,170,V(161.8f,127.6f,0,0),V(141,172,20,15),1,0.2f,V(132,159,152,183))),
                new PlayerCel(PosePrint(256,170,V(159.6f,126.7f,0,0),V(136,172,20,15),1,0.2f),"Players/Swift/Action/SlideA",2172,724,V(79,51,581,597),V(42.313f,52.683f,191.365f,196.635f)),
                new PlayerCel(PosePrint(256,169,V(159.8f,129,0,0),V(139,171,20,15),1,0.2f),"Players/Crest/Action/SlideA",1254,1254,V(79,67,479,510),V(49.444f,52.454f,185.112f,197.092f)),
            }},
            {"Slide1",new[]{
                new PlayerCel(PosePrint(256,180,V(138.1f,137.7f,0,0),V(128,182,19,16),-12,0.02f,V(117,169,140,197))),
                new PlayerCel(PosePrint(256,182,V(143.1f,137.1f,0,0),V(130,184,19,16),-12,0.02f),"Players/Swift/Action/SlideA",2172,724,V(718,131,636,556),V(29.727f,62.657f,213.546f,186.686f)),
                new PlayerCel(PosePrint(256,183,V(137.7f,141.1f,0,0),V(128,185,19,16),-12,0.02f),"Players/Crest/Action/SlideA",1254,1254,V(684,97,492,476),V(47.782f,62.427f,193.436f,187.145f)),
            }},
            {"Slide2",new[]{
                new PlayerCel(PosePrint(256,192,V(113.7f,154.4f,0,0),V(118,194,19,16),-17,-0.13f,V(106,181,131,210))),
                new PlayerCel(PosePrint(256,194,V(118,153.5f,0,0),V(118,196,19,16),-17,-0.13f),"Players/Swift/Action/SlideA",2172,724,V(1384,183,728,509),V(7.395f,80.675f,241.211f,168.651f)),
                new PlayerCel(PosePrint(256,196,V(117.5f,156.1f,0,0),V(119,198,19,16),-17,-0.13f),"Players/Crest/Action/SlideA",1254,1254,V(66,725,510,431),V(39.929f,80.43f,200.142f,169.139f)),
            }},
            {"Slide3",new[]{
                new PlayerCel(PosePrint(256,184,V(135.6f,140.9f,0,0),V(123,186,19,16),-4,0.07f,V(113,173,135,200))),
                new PlayerCel(PosePrint(256,186,V(140,140.7f,0,0),V(121,188,19,16),-4,0.07f),"Players/Swift/Action/SlideB",2172,724,V(75,170,574,517),V(29.073f,67.593f,201.863f,181.813f)),
                new PlayerCel(PosePrint(256,186,V(133,144.9f,0,0),V(115,188,19,16),-4,0.07f),"Players/Crest/Action/SlideA",1254,1254,V(669,700,509,457),V(38.54f,67.405f,202.92f,182.189f)),
            }},
            {"Slide4",new[]{
                new PlayerCel(PosePrint(256,176,V(177.2f,137,0,0),V(145,178,21,14),4,0.42f,V(130,167,159,189))),
                new PlayerCel(PosePrint(256,177,V(174.9f,137.9f,0,0),V(142,179,21,14),4,0.42f),"Players/Swift/Action/SlideB",2172,724,V(841,167,439,520),V(56.978f,64.578f,156.054f,184.844f)),
                new PlayerCel(PosePrint(256,177,V(175.7f,139.7f,0,0),V(138,179,21,14),4,0.42f),"Players/Crest/Action/SlideB",1774,887,V(175,155,549,652),V(61.424f,64.87f,155.152f,184.261f)),
            }},
            {"Slide5",new[]{
                new PlayerCel(PosePrint(256,147,V(180.4f,105.3f,0,0),V(152,149,22,15),13,0.39f,V(137,136,165,161))),
                new PlayerCel(PosePrint(256,147,V(178,104.8f,0,0),V(146,148,22,15),13,0.39f),"Players/Swift/Action/SlideB",2172,724,V(1594,76,447,615),V(61.7f,32.59f,157.59f,216.82f)),
                new PlayerCel(PosePrint(256,151,V(181.1f,108.9f,0,0),V(149,153,22,15),13,0.39f),"Players/Crest/Action/SlideB",1774,887,V(1019,94,562,725),V(59.631f,32.806f,167.738f,216.388f)),
            }},
            {"Fist0",new[]{
                new PlayerCel(PosePrint(418,271,V(168.8f,168.1f,211.8f,170),V(229,321,78,61),3,0.09f,V(201,281,258,360))),
                new PlayerCel(PosePrint(418,269,V(170.2f,171,212.4f,166.3f),V(229,319,78,61),3,0.09f),"Players/Swift/Action/FistA",2172,724,V(87,20,616,684),V(52.038f,15.728f,349.914f,388.544f)),
                new PlayerCel(PosePrint(418,271,V(166.4f,163.5f,206.8f,159.9f),V(229,321,78,61),3,0.09f),"Players/Crest/Action/FistA",2172,724,V(82,7,544,697),V(52.406f,15.771f,303.187f,388.459f)),
            }},
            {"Fist1",new[]{
                new PlayerCel(PosePrint(418,269,V(163.9f,167.6f,207.3f,169.2f),V(223,319,78,61),3,0.09f,V(195,279,253,359))),
                new PlayerCel(PosePrint(418,269,V(163,170.4f,203.9f,165.7f),V(223,319,78,61),3,0.09f),"Players/Swift/Action/FistA",2172,724,V(824,21,580,684),V(60.842f,14.722f,330.326f,389.556f)),
                new PlayerCel(PosePrint(418,269,V(162.2f,162.7f,202.2f,159.1f),V(221,319,78,61),3,0.09f),"Players/Crest/Action/FistA",2172,724,V(822,7,528,697),V(56.365f,15.771f,294.27f,388.459f)),
            }},
            {"Fist2",new[]{
                new PlayerCel(PosePrint(418,269,V(158.8f,167,202.2f,169.8f),V(219,319,78,61),3,0.09f,V(191,280,249,360))),
                new PlayerCel(PosePrint(418,271,V(155.8f,171.3f,195.9f,166.8f),V(217,321,78,61),3,0.09f),"Players/Swift/Action/FistA",2172,724,V(1578,20,533,684),V(81.618f,15.728f,302.764f,388.544f)),
                new PlayerCel(PosePrint(418,269,V(155.7f,162.9f,196,160.2f),V(219,319,78,61),3,0.09f),"Players/Crest/Action/FistA",2172,724,V(1611,7,463,697),V(84.978f,15.771f,258.044f,388.459f)),
            }},
            {"Fist3",new[]{
                new PlayerCel(PosePrint(418,272,V(167.5f,162,210.6f,162.3f),V(228,322,77,62),4,0.09f,V(199,281,258,360))),
                new PlayerCel(PosePrint(418,272,V(169.6f,162.2f,213.2f,155.5f),V(228,322,77,62),4,0.09f),"Players/Swift/Action/FistB",2172,724,V(96,19,578,695),V(71.464f,15.764f,323.072f,388.472f)),
                new PlayerCel(PosePrint(418,274,V(164.5f,159.1f,204.1f,156.3f),V(226,324,77,62),4,0.09f),"Players/Crest/Action/FistB",2172,724,V(135,9,499,702),V(77.667f,16.798f,274.666f,386.403f)),
            }},
            {"Fist4",new[]{
                new PlayerCel(PosePrint(418,266,V(161.9f,152,207.2f,146.6f),V(221,316,77,61),5,0.09f,V(193,275,253,357))),
                new PlayerCel(PosePrint(418,266,V(164.2f,153.5f,208.3f,146.2f),V(221,316,77,61),5,0.09f),"Players/Swift/Action/FistB",2172,724,V(759,19,646,695),V(34.93f,16.77f,360.14f,387.46f)),
                new PlayerCel(PosePrint(418,264,V(163.4f,155.3f,205.3f,150.5f),V(221,314,77,61),5,0.09f),"Players/Crest/Action/FistB",2172,724,V(783,8,587,703),V(35.258f,16.796f,323.483f,387.409f)),
            }},
            {"Fist5",new[]{
                new PlayerCel(PosePrint(418,280,V(0,0,0,0),V(231,330,77,61),2,0.1f,V(202,289,261,372))),
                new PlayerCel(PosePrint(418,280,V(0,0,0,0),V(231,330,77,61),2,0.1f),"Players/Swift/Action/FistB",2172,724,V(1550,23,559,691),V(77.816f,21.786f,309.378f,382.428f)),
                new PlayerCel(PosePrint(418,278,V(0,0,0,0),V(231,328,77,61),2,0.1f),"Players/Crest/Action/FistB",2172,724,V(1569,6,516,705),V(75.08f,21.831f,279.839f,382.339f)),
            }},
            {"Fist6",new[]{
                new PlayerCel(PosePrint(418,280,V(0,0,0,0),V(238,330,76,60),3,0.1f,V(207,291,267,372))),
                new PlayerCel(PosePrint(418,288,V(0,0,0,0),V(246,338,76,60),3,0.1f),"Players/Swift/Action/FistC",2172,724,V(122,17,528,699),V(89.935f,18.795f,291.121f,385.411f)),
                new PlayerCel(PosePrint(418,290,V(0,0,0,0),V(242,340,76,60),3,0.1f),"Players/Crest/Action/FistC",2172,724,V(127,7,497,703),V(81.272f,18.807f,272.456f,385.386f)),
            }},
            {"Fist7",new[]{
                new PlayerCel(PosePrint(418,278,V(0,0,0,0),V(221,328,78,61),4,0.09f,V(192,287,251,369))),
                new PlayerCel(PosePrint(418,278,V(0,0,0,0),V(221,328,78,61),4,0.09f),"Players/Swift/Action/FistC",2172,724,V(823,18,545,698),V(85.24f,16.78f,302.511f,387.441f)),
                new PlayerCel(PosePrint(418,276,V(0,0,0,0),V(221,326,78,61),4,0.09f),"Players/Crest/Action/FistC",2172,724,V(845,5,469,705),V(90.143f,16.802f,257.714f,387.396f)),
            }},
            {"Fist8",new[]{
                new PlayerCel(PosePrint(418,276,V(158.2f,168.1f,202.6f,165.4f),V(218,326,76,60),3,0.08f,V(189,285,249,368))),
                new PlayerCel(PosePrint(418,280,V(158.9f,170.1f,201.5f,159.9f),V(232,330,76,60),3,0.08f),"Players/Swift/Action/FistC",2172,724,V(1565,18,527,698),V(91.74f,16.78f,292.521f,387.441f)),
                new PlayerCel(PosePrint(418,282,V(156.3f,161,197,157.2f),V(230,332,76,60),3,0.08f),"Players/Crest/Action/FistC",2172,724,V(1581,5,457,705),V(94.44f,16.802f,251.121f,387.396f)),
            }},
            {"M0_idle",new[]{
                new PlayerCel(PosePrint(256,143,V(116,101,138.5f,100.9f),V(128,145,25,18),0,0,V(117,132,139,156))),
                new PlayerCel(PosePrint(256,147,V(116.5f,102.6f,139.5f,102.5f),V(128,146,25,18),0,0),"Players/Swift/Action/FieldA",1254,1254,V(108,37,459,575),V(44.313f,38.533f,168.385f,210.935f)),
                new PlayerCel(PosePrint(256,151,V(116.4f,107.7f,139.3f,106.1f),V(128,153,25,18),0,0),"Players/Crest/Action/FieldCatch",1254,1254,V(90,41,448,567),V(45.151f,38.512f,166.698f,210.977f)),
            }},
            {"M0_scoop",new[]{
                new PlayerCel(PosePrint(256,145,V(135.1f,99.1f,152.3f,97),V(133,147,16,16),1,0.06f,V(125,133,144,159))),
                new PlayerCel(PosePrint(256,147,V(135.1f,98.3f,153.5f,96.5f),V(133,143,14,15),1,0.06f),"Players/Swift/Action/FieldA",1254,1254,V(710,38,459,572),V(39.821f,32.241f,174.359f,217.279f)),
                new PlayerCel(PosePrint(256,144,V(136.3f,101.8f,153.6f,99.8f),V(130,146,16,16),1,0.06f),"Players/Crest/Action/FieldCatch",1254,1254,V(715,52,449,555),V(46.633f,34.479f,170.735f,211.042f)),
            }},
            {"M0_catch0",new[]{
                new PlayerCel(PosePrint(256,152,V(114.9f,110.8f,138.2f,111.1f),V(127,154,19,14),0,0,V(117,144,138,165))),
                new PlayerCel(PosePrint(256,152,V(115.6f,112,138.6f,112.1f),V(128,154,19,14),0,0),"Players/Swift/Action/FieldA",1254,1254,V(98,675,469,562),V(43.19f,48.57f,167.619f,200.859f)),
                new PlayerCel(PosePrint(256,158,V(115.1f,117.2f,138.8f,116.2f),V(128,160,19,14),0,0),"Players/Crest/Action/FieldCatch",1254,1254,V(86,685,464,549),V(44.519f,49.543f,168.961f,199.913f)),
            }},
            {"M0_catch1",new[]{
                new PlayerCel(PosePrint(256,130,V(116.8f,84.1f,138.4f,84.1f),V(128,132,24,18),0,0,V(118,120,138,145))),
                new PlayerCel(PosePrint(256,147,V(117.2f,88.8f,139.5f,88.6f),V(129,136,24,18),0,0),"Players/Swift/Action/FieldA",1254,1254,V(710,653,454,583),V(40.672f,23.972f,175.665f,225.575f)),
                new PlayerCel(PosePrint(256,141,V(117.1f,87.7f,138.2f,86.9f),V(128,143,24,18),0,0),"Players/Crest/Action/FieldCatch",1254,1254,V(715,658,454,575),V(41.024f,30.476f,172.952f,219.048f)),
            }},
            {"M0_Gather",new[]{
                new PlayerCel(PosePrint(256,139,V(144.3f,76.7f,154.7f,76),V(137,141,20,15),10,0.19f,V(124,129,152,153))),
                new PlayerCel(PosePrint(256,147,V(142.3f,75.9f,156.3f,79.3f),V(130,141,20,15),10,0.19f),"Players/Swift/Action/FieldB",1254,1254,V(82,37,466,577),V(20.589f,15.819f,188.822f,233.802f)),
                new PlayerCel(PosePrint(256,142,V(143.8f,81.1f,156.7f,78.3f),V(133,144,20,15),10,0.19f),"Players/Crest/Action/FieldThrow",1254,1254,V(92,28,425,554),V(37.377f,19.388f,171.245f,223.223f)),
            }},
            {"M0_wind0",new[]{
                new PlayerCel(PosePrint(256,128,V(128.3f,77.1f,141,72.7f),V(110,130,25,19),1,0.04f,V(99,115,122,145))),
                new PlayerCel(PosePrint(256,147,V(128.6f,78.7f,141.2f,75.8f),V(110,130,25,19),1,0.04f),"Players/Swift/Action/FieldB",1254,1254,V(695,41,519,572),V(24.84f,22.19f,206.33f,227.4f)),
                new PlayerCel(PosePrint(256,131,V(129.2f,81.2f,138.2f,81),V(110,133,25,19),1,0.04f),"Players/Crest/Action/FieldThrow",1254,1254,V(722,34,468,548),V(32.8f,24.356f,192.4f,225.289f)),
            }},
            {"M0_drive",new[]{
                new PlayerCel(PosePrint(256,136,V(159,85.2f,0,0),V(144,138,18,17),13,0.02f,V(134,122,155,152))),
                new PlayerCel(PosePrint(256,147,V(159.3f,84.6f,0,0),V(144,138,18,17),13,0.02f),"Players/Swift/Action/FieldB",1254,1254,V(658,631,530,616),V(38.3f,10.83f,205.39f,238.72f)),
                new PlayerCel(PosePrint(256,134,V(158,89.7f,0,0),V(141,136,18,17),13,0.02f),"Players/Crest/Action/FieldThrow",1254,1254,V(73,638,472,593),V(36.39f,9.379f,191.221f,240.241f)),
            }},
            {"M0_throw0",new[]{
                new PlayerCel(PosePrint(256,103,V(151.1f,81.2f,0,0),V(0,0,0,0),0,0,V(0,0,0,0))),
                new PlayerCel(PosePrint(256,147,V(153.5f,81.3f,0,0),V(0,0,0,0),0,0),"Players/Swift/Action/FieldB",1254,1254,V(57,678,541,570),V(25.413f,29.153f,209.173f,220.393f)),
                new PlayerCel(PosePrint(256,107,V(150.9f,84.8f,0,0),V(0,0,0,0),0,0),"Players/Crest/Action/FieldThrow",1254,1254,V(650,666,543,568),V(21.263f,26.464f,208.473f,218.071f)),
            }},
            {"M0_run0",new[]{
                new PlayerCel(PosePrint(256,126,V(170.7f,83.1f,0,0),V(146,128,20,16),17,0.15f,V(135,115,159,142))),
                new PlayerCel(PosePrint(256,147,V(171.5f,84.2f,0,0),V(147,130,20,16),17,0.15f),"Players/Swift/Action/FieldRun",1254,1254,V(61,35,516,547),V(30.519f,21.359f,203.972f,216.222f)),
                new PlayerCel(PosePrint(256,131,V(169.1f,89.5f,0,0),V(143,133,20,16),17,0.15f),"Players/Crest/Action/FieldRun",1254,1254,V(73,42,484,545),V(33.962f,22.421f,191.076f,215.158f)),
            }},
            {"M0_run1",new[]{
                new PlayerCel(PosePrint(256,129,V(162.9f,85,0,0),V(139,131,20,16),13,0.24f,V(126,116,155,145))),
                new PlayerCel(PosePrint(256,147,V(165.5f,86.4f,0,0),V(140,133,20,16),13,0.24f),"Players/Swift/Action/FieldRun",1254,1254,V(740,35,404,570),V(50.669f,24.319f,159.662f,225.262f)),
                new PlayerCel(PosePrint(256,135,V(161.2f,92,0,0),V(131,137,20,16),13,0.24f),"Players/Crest/Action/FieldRun",1254,1254,V(793,43,358,566),V(61.927f,25.423f,141.147f,223.154f)),
            }},
            {"M0_run2",new[]{
                new PlayerCel(PosePrint(256,105,V(168.2f,82.9f,0,0),V(0,0,0,0),0,0,V(0,0,0,0))),
                new PlayerCel(PosePrint(256,147,V(164,83,0,0),V(0,0,0,0),0,0),"Players/Swift/Action/FieldRun",1254,1254,V(49,661,555,544),V(11.738f,21.418f,219.514f,215.164f)),
                new PlayerCel(PosePrint(256,110,V(167.4f,88.3f,0,0),V(0,0,0,0),0,0),"Players/Crest/Action/FieldRun",1254,1254,V(45,658,539,547),V(24,22.434f,211,214.132f)),
            }},
            {"M0_run3",new[]{
                new PlayerCel(PosePrint(256,131,V(157.6f,87.4f,0,0),V(138,133,17,14),9,0.1f,V(128,121,150,142))),
                new PlayerCel(PosePrint(256,147,V(158.2f,86.6f,0,0),V(142,131,17,14),9,0.1f),"Players/Swift/Action/FieldRun",1254,1254,V(751,661,394,572),V(51.537f,23.207f,155.926f,226.376f)),
                new PlayerCel(PosePrint(256,135,V(155,93.2f,0,0),V(131,137,15,13),9,0.1f),"Players/Crest/Action/FieldRun",1254,1254,V(784,658,366,566),V(56.022f,25.416f,144.957f,224.168f)),
            }},
            {"M0_Jump0",new[]{
                new PlayerCel(PosePrint(256,151,V(186.9f,102.5f,0,0),V(157,153,20,14),11,0.25f,V(143,141,170,163))),
                new PlayerCel(PosePrint(256,151,V(185.8f,103.6f,0,0),V(154,153,20,14),11,0.25f),"Players/Swift/Action/FieldJump",1254,1254,V(92,90,431,494),V(43.422f,53.412f,171.157f,196.177f)),
                new PlayerCel(PosePrint(256,151,V(187,107.1f,0,0),V(154,153,20,14),11,0.25f),"Players/Crest/Action/FieldJump",1254,1254,V(116,74,421,493),V(45.234f,53.408f,167.532f,196.184f)),
            }},
            {"M0_Jump1",new[]{
                new PlayerCel(PosePrint(256,120,V(138.3f,66.7f,150,65.6f),V(133,122,19,14),1,0.3f,V(121,111,145,135))),
                new PlayerCel(PosePrint(256,147,V(138.4f,71.8f,151.1f,67.7f),V(126,128,19,14),1,0.3f),"Players/Swift/Action/FieldJump",1254,1254,V(712,47,447,553),V(32.821f,20.341f,185.357f,229.317f)),
                new PlayerCel(PosePrint(256,129,V(139.2f,73.5f,151.3f,69),V(128,131,19,14),1,0.3f),"Players/Crest/Action/FieldJump",1254,1254,V(694,65,437,536),V(31.975f,20.288f,187.049f,229.424f)),
            }},
            {"M0_Jump2",new[]{
                new PlayerCel(PosePrint(256,126,V(158.8f,73.5f,0,0),V(155,128,16,17),4,0.23f,V(144,113,167,142))),
                new PlayerCel(PosePrint(256,147,V(154.3f,74,0,0),V(154,127,16,17),4,0.23f),"Players/Swift/Action/FieldJump",1254,1254,V(98,634,425,590),V(39.986f,-0.234f,180.039f,249.929f)),
                new PlayerCel(PosePrint(256,133,V(158.6f,80.2f,0,0),V(154,135,16,17),4,0.23f),"Players/Crest/Action/FieldJump",1254,1254,V(120,646,428,574),V(40.88f,7.297f,182.24f,244.406f)),
            }},
            {"M0_Jump3",new[]{
                new PlayerCel(PosePrint(256,137,V(168.4f,91.3f,0,0),V(156,139,16,15),4,0.14f,V(146,129,165,148))),
                new PlayerCel(PosePrint(256,147,V(166.5f,88.8f,0,0),V(157,132,14,14),4,0.14f),"Players/Swift/Action/FieldJump",1254,1254,V(697,716,427,512),V(45.107f,31.727f,181.786f,217.976f)),
                new PlayerCel(PosePrint(256,133,V(167.1f,95.3f,0,0),V(154,135,14,14),4,0.14f),"Players/Crest/Action/FieldJump",1254,1254,V(695,703,414,505),V(49.451f,36.366f,169.099f,206.268f)),
            }},
        };
    }
}
}
