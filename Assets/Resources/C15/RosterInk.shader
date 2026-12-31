Shader "Hidden/KickAndBall/RosterInk" {
Properties {
    _MainTex ("C15 motion sheet", 2D)="white" {}
    _Crest18 ("Club crest", 2D)="black" {}
}
SubShader {
    Tags { "Queue"="Overlay" }
    Cull Off ZWrite Off ZTest Always
    Blend SrcAlpha OneMinusSrcAlpha
    Pass {
    CGPROGRAM
    #pragma target 3.0
    #pragma vertex vert
    #pragma fragment paint
    #include "UnityCG.cginc"
    sampler2D _MainTex,_Crest18;
    float4 _Look18,_Club18,_Trim18,_Skin18,_Cap18,_Patch18;
    float _Badged18;
    float4 _AtlasCel;   // column, row, reflection (+1 / -1), opacity
    float4 _FaceMarks;  // pupil centres, in unmirrored artist coordinates
    float4 _Chest;      // ink centre, original width, height
    float4 _Cut;        // y-slope, x-shear, shirt number, original hair palette
    float4 _HairTint, _IrisTint;
    float4 _Detail;     // running, red, user, nominal scale

    struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float2 paper:TEXCOORD1; };
    v2f vert(appdata_base v){
        v2f o;
        o.vertex=UnityObjectToClipPos(v.vertex);
        float2 local=float2(.5+(v.texcoord.x-.5)*_AtlasCel.z,1-v.texcoord.y);
        o.uv=(_AtlasCel.xy+local)*float2(.25,1./3.);
        o.uv.y=1-o.uv.y;
        if(_Detail.z<-.5)o.uv=v.texcoord.xy;
        o.paper=(_Detail.w<0?362:416)*local;
        return o;
    }

    // The motion strips use three different paint ramps. Remap only the
    // corresponding pigment. Keep the caps, flesh and dark contour intact.
    float3 tintHair(float3 c,float2 p,float3 painted){
        float2 gaze=p-_FaceMarks.xy;
        float below=gaze.y;
        float2 radius=lerp(float2(5.1,4.2),float2(6,7),_Detail.x);
        float2 eyeA=gaze/radius;
        float2 eyeB=(p-_FaceMarks.zw)/radius;
        float pupil=min(dot(eyeA,eyeA),dot(eyeB,eyeB)+100*step(_FaceMarks.z,.1));
        float area=1-smoothstep(.58,1.32,pupil);
        float blue=smoothstep(.035,.18,c.b-c.r)*smoothstep(.022,.175,c.b-c.g);
        float redInk=(1-smoothstep(.70,.82,c.r))*smoothstep(.024,.11,c.r-c.b);
        float lens=area*max(blue,redInk)*smoothstep(.10,.32,max(c.r,c.b));
        float intensity=saturate(max(c.r,c.b)*1.15-.24);
        float3 eye=lerp(float3(.025,.041,.10),_IrisTint.rgb,saturate(intensity*1.32));
        eye=lerp(eye,float3(.90,.99,1),.51*smoothstep(.67,1,intensity));

        float r=c.r,g=c.g,b=c.b;
        float weight=0, u=0;
        float side=_Detail.x>.5?gaze.x:-gaze.x;
        float face=1-smoothstep(24+3*_Detail.x,34+4*_Detail.x,abs(side+11));
        if(_Cut.w<.5){
            // Chestnut. The hair shares the warm end of the skin ramp.
            // Saturated orange is skin, dark red below the eyes is a lip.
            float rb=r-b;
            float chestnut=smoothstep(.005,.056,rb)*smoothstep(.003,.044,r-g);
            float contour=1-smoothstep(.25*rb+.01,.40*rb+.034,g-b);
            float notCap=1-smoothstep(.29,.43,r-g);
            weight=chestnut*contour*notCap*(1-smoothstep(.71,.91,r));
            weight*=1-face*smoothstep(1,5,below);
            if(_Detail.y>.5)weight*=1-smoothstep(.06,.16,r-1.74*g);
            u=saturate((r-.049)*1.33+g*.15);
        }else if(_Cut.w<1.5){
            // Gold ponytail. The red cap has almost no green-blue spread.
            float rb=r-b, hue=(g-b)/max(.012,rb);
            float sun=smoothstep(.16,.32,rb)*smoothstep(.325,.49,hue);
            float umber=smoothstep(.065,.195,g-b)*smoothstep(.26,.54,rb);
            float cheek=1-smoothstep(.36,.48,rb);
            weight=max(sun,umber)*smoothstep(.10,.24,g)*(1-cheek*smoothstep(.64,.94,r));
            float skin=(1-smoothstep(.19,.28,g-b))*smoothstep(-18,-5,below);
            weight*=1-face*max(smoothstep(-2,3,below),skin);
            u=saturate(.22*r+1.15*g-.39*b-.10);
        }else{
            // Blue-black fringe on the red short-haired kick.
            weight=smoothstep(-.022,.025,b-r)*smoothstep(.002,.035,b-g)*(1-smoothstep(.36,.66,b));
            u=saturate((b-.032)*1.49);
        }
        // Limit the dye to the crown and bangs. The side facing the
        // ponytail extends below the eyes, unlike the front of the face.
        float bound=12+47*smoothstep(29,52,side);
        float mask=weight*(1-smoothstep(bound-5,bound+2,below))*(1-area);
        mask*=smoothstep(.048,.16,max(r,b));
        float3 pigment=lerp(float3(.028,.026,.07),_HairTint.rgb,saturate(.025+1.68*u));
        pigment=lerp(pigment,float3(1,.95,.92),.87*smoothstep(.55,1.02,u));
        if(_Look18.x>.5&&_Detail.z>.5&&_Look18.w>1.5){
            // The third cut shares its short contour with the first. Pick
            // out a swept forelock with a second ribbon of reflected light.
            float2 tuft=p-_Cap18.xy;
            float ridge=tuft.y-.23*tuft.x+2.2*sin(.19*tuft.x);
            float shine=1-smoothstep(.4,3.9,abs(ridge-(.5*_Cap18.w+17)));
            pigment=lerp(pigment,lerp(_HairTint.rgb,float3(.89,.944,1),.62),shine*.55);
        }
        return lerp(lerp(painted,pigment,mask),eye,lens);
    }
    // Same varsity artwork as Players/CustomPlayer.shader.
    float block(float2 p,float cx,float cy,float w,float h){
        float2 q=abs(p-float2(cx,cy))-float2(w,h);
        return max(q.x,q.y);
    }
    // Jersey figures have mitred corners, a flat foot on 1 and an angled
    // cross-stroke on 7. Distances use the same baseline on both digits.
    float varsity(float2 p,int digit){
        float2 q=abs(p);
        float outline=max(max(q.x-.324,q.y-.5),q.x+q.y-.744);
        if(digit==0){
            float hole=max(max(q.x-.119,q.y-.318),q.x+q.y-.397);
            return max(outline,-hole);
        }
        if(digit==1){
            return min(min(block(p,.029,0,.117,.5),block(p,0,.42,.253,.08)),
                max(block(p,-.074,-.376,.164,.124),-(p.y+p.x+.538)));
        }
        if(digit==7){
            float bar=block(p,0,-.404,.324,.096);
            return min(bar,max(abs(p.x+.545*p.y-.042)-.111,abs(p.y-.078)-.422));
        }
        if(digit==4){
            float leg=block(p,.126,0,.104,.5);
            float stem=block(p,-.214,-.222,.102,.278);
            return min(leg,min(stem,block(p,0,.071,.324,.099)));
        }
        float d=block(p,0,0,.324,.087);
        d=min(d,block(p,0,-.405,.324,.095));
        d=min(d,block(p,0,.405,.324,.095));
        if(digit==5||digit==6||digit==8||digit==9)d=min(d,block(p,-.222,-.239,.102,.21));
        if(digit==2||digit==3||digit==8||digit==9)d=min(d,block(p,.222,-.239,.102,.21));
        if(digit==2||digit==6||digit==8)d=min(d,block(p,-.222,.23,.102,.21));
        if(digit!=2)d=min(d,block(p,.222,.23,.102,.21));
        return max(outline,d);
    }

    float3 printShirt(float3 c,float2 p,float aa){
        if(_Chest.z<1||_Cut.z<1)return c;
        float2 d=p-_Chest.xy;
        d.y-=_Cut.x*d.x;
        d.x-=_Cut.y*d.y;
        float2 edge=abs(d)-.5*_Chest.zw;
        float edgeD=max(edge.x,edge.y);
        if(edgeD>5.5)return c;
        // Sleeves, hands and skin sit in front of the print in the catch poses.
        float cool=1-smoothstep(.043,.100,c.b-c.g);
        float skin=max(smoothstep(.045,.12,c.r-c.g),smoothstep(.064,.15,c.r-c.b));
        float cloth=cool*(1-skin);
        float2 q=d/_Chest.zw;
        float inkWhite=smoothstep(.31,.55,min(min(c.r,c.g),c.b));
        float wipe=max(cloth,.97*inkWhite*(1-skin))*(1-smoothstep(2.85,5.45,edgeD));
        float teal=smoothstep(.13,.31,c.g-c.r);
        float light=saturate(.52-q.y*.73-q.x*.28);
        float3 fabric=lerp(float3(.025,.34,.35),float3(.028,.627,.553),light);
        float3 base=lerp(c,fabric,wipe*(1-.72*teal*(1-inkWhite)));
        // Read the number from left to right regardless of the running direction.
        float sx=q.x*_AtlasCel.z;
        int n=(int)_Cut.z;
        int tens=(int)floor(_Cut.z*.1);
        int digit=sx<0?tens:n-tens*10;
        float2 xy=float2(sx*1.422+(sx<0?.37:-.37),q.y);
        float dist=varsity(xy,digit);
        float stroke=1-smoothstep(.031-aa,.031+aa,dist);
        float face=1-smoothstep(-aa,aa,dist);
        float3 edgeColor=lerp(base,float3(.012,.135,.18),stroke*.96);
        float3 thread=lerp(float3(1,.994,.94),float3(.718,.838,.887),saturate(.63*q.y+.35));
        return lerp(base,lerp(edgeColor,thread,face),cloth);
    }
    // Costume ink is applied in the original painting's colour space. The
    // numbers and badge coordinates move with each full-frame drawing.
    float3 uniform18(float3 c,float2 p){
        float3 deep=lerp(float3(.047,.058,.134),_Club18.rgb,.27);
        float3 paint=c;
        if(_Detail.y>.5){
            float crimson=smoothstep(.073,.27,c.r-max(c.g,c.b));
            crimson*=1-smoothstep(.023,.094,c.g-c.b);
            crimson*=smoothstep(.136,.386,c.r);
            float l=saturate(.94*c.r+.58*c.g);
            float3 thread=lerp(deep*.40,_Club18.rgb,smoothstep(.14,.908,l));
            thread=lerp(thread,lerp(_Club18.rgb,_Trim18.rgb,.47),smoothstep(.90,1,l));
            // Keep bright gold hair, cheeks, irises and open mouths.
            float cheek=1-smoothstep(19,32,abs(p.x-_Cap18.x));
            float lips=smoothstep(24,36,p.y-_Cap18.y)*(1-smoothstep(72,96,p.y-_Cap18.y));
            crimson*=1-.92*lips*cheek;
            paint=lerp(paint,thread,crimson);
            // Neutralise pink reflected light on the away whites.
            float rose=smoothstep(.037,.12,c.r-c.g)*smoothstep(.48,.78,c.g)
                       *(1-smoothstep(.006,.072,c.g-c.b));
            paint=lerp(paint,lerp(c.ggg,_Club18.rgb,.134),rose*.7);
        }else{
            float cyan=smoothstep(.028,.149,c.g-c.r)*(1-smoothstep(.046,.12,c.b-c.g));
            float l=saturate(1.45*c.g+.26*c.b);
            float3 panel=lerp(deep*.40,_Club18.rgb,smoothstep(.061,.887,l));
            panel=lerp(panel,_Trim18.rgb,.63*smoothstep(.632,.96,c.g));
            float blue=smoothstep(.017,.115,c.b-max(c.r,c.g))*(1-smoothstep(.39,.65,c.b));
            blue*=smoothstep(_FaceMarks.y+13,_FaceMarks.y+31,p.y);
            float3 navy=deep*clamp((c.b-.042)*3.21,.15,1.82);
            paint=lerp(paint,navy,blue*.91);
            paint=lerp(paint,panel,cyan);
            if(_Detail.z>.5){
                // Skin and chestnut hair overlap in hue. The existing hair
                // mask is composed afterwards from the unmodified source.
                float flesh=smoothstep(.034,.12,c.r-c.g)*smoothstep(.017,.106,c.g-c.b)
                           *smoothstep(.31,.68,c.r);
                float lum=dot(c,float3(.46,.41,.13));
                float3 sun=_Skin18.rgb*float3(.996,.925,.859);
                float3 shade=sun*float3(.609,.416,.458);
                float3 tone=lerp(shade,sun,saturate((lum-.35)*1.97));
                tone+=float3(.088,.062,.048)*smoothstep(.84,.97,lum);
                float2 cheek=(p-_FaceMarks.xy-float2(_Detail.x>.5?3:-3,10))/float2(13,6);
                tone=lerp(tone,tone*float3(1.02,.853,.865),_Look18.z*(1-smoothstep(.23,1,dot(cheek,cheek))));
                paint=lerp(paint,tone,flesh);
            }
        }
        return paint;
    }
    float3 capAndPatch18(float3 color,float3 c,float2 p){
        // Replace old stitched wings / lightning before applying the club's
        // alpha crest. The registration kit has an unbranded white crown.
        float2 v=p-_Cap18.xy;
        float2 cd=abs(v)-.5*_Cap18.zw;
        float cap=1-smoothstep(.21,2.8,max(cd.x,cd.y));
        float2 ch=p-_Patch18.xy;
        float2 sd=abs(ch)-.5*_Patch18.zw;
        float patch=(1-smoothstep(.83,3.2,max(sd.x,sd.y)))*step(.1,_Patch18.z);
        if(cap+patch<.001)return color;
        float f=saturate(.42+.013*v.x-.017*v.y);
        float3 ivory=lerp(float3(.828,.823,.873),float3(1,.99,.985),f);
        float old=1-smoothstep(.68,.935,min(c.r,c.g));
        color=lerp(color,ivory,cap*old);
        float textile=1-smoothstep(.049,.123,c.g-c.b);
        float3 fabric=lerp(.62*_Club18.rgb,_Club18.rgb,saturate(.6-.022*ch.y));
        float white=smoothstep(.24,.63,min(c.g,c.b));
        color=lerp(color,fabric,patch*textile*white);
        // Keep the asymmetrical animal emblem facing the same way as the
        // numerals on flipped players. Only one decal can cover this pixel.
        float2 fit=max(float2(1,1),float2(_Cap18.z*1.21,_Cap18.w*1.22));
        float diameter=min(fit.x,fit.y);
        float2 size=float2(1.08*diameter,diameter);
        size=lerp(size,max(float2(1,1),_Patch18.zw*1.22),step(.001,patch));
        float2 q=lerp(v,ch,step(.001,patch))/size;
        float2 uv=.5+q*float2(_AtlasCel.z,-1);
        float4 mark=tex2Dlod(_Crest18,float4(saturate(uv),0,0));
        float inside=1-smoothstep(.468,.501,max(abs(q.x),abs(q.y)));
        return lerp(color,mark.rgb,_Badged18*mark.a*inside*max(cap,patch*textile));
    }
    float2 eyeFold18(float2 p){
        // Coordinate shift only within 15 source pixels of the selected
        // player's eyes. Adjust brow tilt and eyelids independently of hair.
        float2 a=p-_FaceMarks.xy, b=p-_FaceMarks.zw;
        bool second=_FaceMarks.z>.1&&dot(b,b)<dot(a,a);
        float2 d=second?b:a;
        float spread=lerp(1.,1.17,_Detail.x);
        float side=_FaceMarks.z>.1?sign(_FaceMarks.x-_FaceMarks.z)*(second?-1:1):1;
        float2 lens=d/float2(14*spread,15*spread);
        float weight=1-smoothstep(.19,1,dot(lens,lens));
        float hard=step(.5,_Look18.y)*(1-step(1.5,_Look18.y));
        float soft=step(1.5,_Look18.y);
        float lid=-min(1,d.y*.133);
        float brow=smoothstep(.2,.62,lid);
        float slope=side*d.x;
        d.y=(hard*(d.y*.201+.204*slope-.93*brow)
             -soft*(d.y*.154+.123*slope-1.32*brow)
             -_Look18.z*(.108*d.y-.52*brow));
        d.x*=.058*hard-.086*soft-.053*_Look18.z;
        return d*weight;
    }
    float4 boot18(float2 uv){
        uv.y=_AtlasCel.x+uv.y*_AtlasCel.y;
        float4 s=tex2D(_MainTex,uv);
        float green=smoothstep(.037,.168,s.g-s.r);
        float dark=smoothstep(.043,.10,s.b-s.r)*(1-smoothstep(.38,.67,s.b));
        float3 navy=lerp(float3(.054,.057,.133),_Club18.rgb,.272);
        float3 sock=navy*clamp(s.b*3.36,.113,2.13);
        float3 paint=lerp(s.rgb,sock,dark);
        paint=lerp(paint,lerp(_Club18.rgb,_Trim18.rgb,smoothstep(.50,.84,s.g)),green);
        return float4(paint,s.a);
    }
    float4 paint(v2f v):SV_Target {
        if(_Detail.z<-.5)return boot18(v.uv);
        float2 uv=v.uv;
        if(_Look18.x>.5&&_Detail.z>.5)uv+=eyeFold18(v.paper)*float2(1./1664,-1./1248);
        float4 source=tex2Dbias(_MainTex,float4(uv,0,-.40));
        float aa=clamp(.61*fwidth(v.paper.y)/max(1.,_Chest.w),.019,.18);
        if(_Detail.w<0){
            source.a*=smoothstep(.055,.31,source.a);
            source.a*=smoothstep(0,3,min(v.paper.y,362-v.paper.y));
        }
        if(source.a<=.002)return 0;
        float3 color=source.rgb;
        if(_Look18.x<.5){
            if(v.paper.y<_FaceMarks.y+62)color=tintHair(color,v.paper,color);
            if(_Cut.z>.5)color=printShirt(color,v.paper,aa);
            return float4(color,source.a*_AtlasCel.w);
        }
        if(_Cut.z>.5)color=printShirt(color,v.paper,aa);
        color=uniform18(color,v.paper);
        if(_Cut.w<2.5&&v.paper.y<_FaceMarks.y+62)color=tintHair(source.rgb,v.paper,color);
        color=capAndPatch18(color,source.rgb,v.paper);
        return float4(color,source.a*_AtlasCel.w);
    }
    ENDCG
    }
}
Fallback Off
}
