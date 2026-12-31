Shader "KickAndBall/TradeWind" {
Properties {
    _Tint("Fabric",Color)=(1,1,1,1)
    _MainTex("Print",2D)="white"{}
    _Secondary("Expression",2D)="white"{}
    _Number("Number",2D)="white"{}
    _Iris("Iris",Color)=(0,.7,.9,1)
    _Face("Face control",Vector)=(0,0,0,0)
    _Pose("Flavour",Vector)=(0,0,0,0)
    _Kind("Weave",Float)=0
    _Line("Contour",Float)=.001
    _Rival("Rival",Float)=0
    _Look18("Rookie look",Vector)=(0,0,0,0)
    _Club18("Club colour",Color)=(1,1,1,1)
    _Trim18("Trim",Color)=(1,1,1,1)
    _Crest18("Crest",2D)="black"{}
    _Badged18("Crest present",Float)=0
}
SubShader {
    Tags { "RenderType"="Opaque" "Queue"="Geometry" }
    Pass {
        Cull Front ZWrite On
        Offset 1,1
        CGPROGRAM
        #pragma editor_sync_compilation
        #pragma vertex edge
        #pragma fragment ink
        #include "UnityCG.cginc"
        half4 _Tint;
        float _Kind, _Line;
        float4 edge(appdata_base v):SV_POSITION {
            float4 pos=UnityObjectToClipPos(v.vertex);
            float3 n=mul((float3x3)UNITY_MATRIX_V,UnityObjectToWorldNormal(v.normal));
            pos.xy+=n.xy*float2(UNITY_MATRIX_P[0][0],UNITY_MATRIX_P[1][1])*_Line;
            return pos;
        }
        half4 ink():SV_Target {
            half3 shadow=half3(.046,.06,.135)+_Tint.rgb*.111;
            if(_Kind==4 || _Kind==1)shadow=half3(.46,.207,.233);
            return half4(shadow,1);
        }
        ENDCG
    }
    Pass {
        Cull Back ZWrite On
        CGPROGRAM
        #pragma target 3.0
        #pragma editor_sync_compilation
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        sampler2D _MainTex,_Secondary,_Number,_Crest18;
        float4 _Look18;
        half4 _Club18,_Trim18;
        float _Badged18;
        float4 _Face, _Pose;
        half4 _Tint, _Iris;
        float _Kind, _Rival;
        struct custom {float4 pos:SV_POSITION; float3 n:TEXCOORD0; float2 uv:TEXCOORD1; float2 mask:TEXCOORD2; float3 p:TEXCOORD3;};
        custom vert(appdata_full v){
            custom o;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.n=UnityObjectToWorldNormal(v.normal);o.uv=v.texcoord.xy;o.mask=v.texcoord1.xy;
            o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
            return o;
        }
        float oval(float2 p,float2 r,float k){return 1-smoothstep(1-k,1,length(p/r));}
        float paperSpot(float2 d,float2 w){float2 q=d/w;return 1-smoothstep(.05,1,dot(q,q));}
        half3 faceInk(custom i,float3 n){
            float2 uv=i.uv;
            float f=_Face.w,blink=_Face.x;
            float2 rel=float2(abs(uv.x-.5)-.252,uv.y-.601);
            float eye=(1-smoothstep(.19,.248,abs(rel.x)))*(1-smoothstep(.108,.151,abs(rel.y)));
            float ux=uv.x;
            uv.x-=_Face.y*oval(rel,float2(.157,.109),.58);
            // One continuous mapping through both the iris and lash. Do not
            // multiply eye expansion by a narrow mask at the inner corner.
            float angular=_Look18.x*step(.5,_Look18.y)*(1-step(1.5,_Look18.y));
            float roundFace=_Look18.x*step(1.5,_Look18.y);
            float bandY=1-smoothstep(.117,.224,abs(rel.y));
            float corner=1-smoothstep(.186,.249,abs(rel.x));
            float brow=smoothstep(.04,.135,rel.y)*(1-smoothstep(.181,.263,rel.y));
            float rise=.009+.006*f;
            uv.y+=brow*corner*(angular*(.014-.129*rel.x)-roundFace*(.022-.078*rel.x));
            float bend=angular*(.108*rel.y-.066*rel.x)-roundFace*(.115*rel.y-.046*rel.x);
            uv.y+=corner*bandY*(1-blink)*(bend-rise*rel.y*3);
            uv.x-=sign(uv.x-.5)*bandY*corner*rel.x*(.038*roundFace-.034*angular);
            // Move the lid boundary over the entire lash. Limit sampling to the eye band.
            float lash=.051*rel.x-.027+.013*f+.47*rel.x*rel.x;
            float by=uv.y-.601-lash;
            float pinch=max(.05,1-blink);
            float closed=(1-smoothstep(.004,.012,abs(by)))*(1-smoothstep(.139,.205,abs(rel.x)));

            float raised=_Pose.x;
            uv.y=lerp(uv.y,clamp(.601+lash+by/pinch,.482,.705),eye*saturate(blink*5));
            uv.y-=raised*.028*eye;
            uv.y-=raised*.049*smoothstep(.693,.75,uv.y);
            // Lower lip and cheek react to an earned celebration or a rival's surprise.
            float2 lip=float2(uv.x-.5,uv.y-.22);
            float mouth=oval(lip,float2(.193,.091),.3);
            uv.y-=mouth*((_Face.z+.34*roundFace-.33*angular)*lip.x*lip.x*1.18);
            uv.x+=mouth*lip.x*(.142*angular-.085*roundFace);
            float2 dua=uv;
            dua.y=clamp(.525+(uv.y-.602)*.902,.096,.94);
            half3 sampleA=tex2D(_MainTex,uv).rgb;
            half3 sampleB=tex2D(_Secondary,dua).rgb;
            half3 original=lerp(sampleA,sampleB,f);
            float iris=smoothstep(.018,.153,original.b-original.r)*eye;
            float l=dot(original,half3(.19,.55,.26));
            half3 tint=lerp(half3(.038,.051,.133),_Iris.rgb,smoothstep(.043,.49,l));
            tint=lerp(tint,lerp(_Iris.rgb*1.5,half3(1,1,.97),.6),smoothstep(.465,.889,l));
            original=lerp(original,tint,iris*.89);
            half3 base=half3(.997,.856,.783);
            half3 lid=lerp(base,half3(.168,.089,.16),closed);
            original=lerp(original,lid,eye*smoothstep(.59,.91,blink));
            original=lerp(base,original,i.mask.x);
            float openM=max(0,raised*.058+_Face.z*.012);
            // Replace the baked smile when the jaw opens. A crossfade along
            // both corners keeps the old lip from leaking through the new one.
            float erase=oval(lip,float2(.216,.088),.34)*smoothstep(.008,.027,openM);
            half3 jaw=lerp(tex2D(_MainTex,float2(uv.x,.294)).rgb,
                            tex2D(_Secondary,float2(dua.x,.247)).rgb,f);
            original=lerp(original,jaw,erase);
            float2 offset=lip+float2(0,.004);
            float shape=oval(offset,float2(.087+_Face.z*.022,max(.0005,openM)),.16)*smoothstep(.006,.021,openM);
            original=lerp(original,lerp(half3(.37,.105,.155),half3(.91,.42,.418),smoothstep(.016,.025,-offset.y)),shape);
            // On deeper tones, avoid tinting the whites of the eyes or highlights.
            float pearl=eye*smoothstep(.68,.91,min(original.b,original.g))*(1-smoothstep(.038,.146,original.r-original.b));
            float3 skin=lerp(original,original*(_Tint.rgb/base),1-max(iris,pearl*_Look18.x));
            // Watercolour over the keyed skin, leaving the eye whites and ink clear.
            float x=abs(ux-.5);
            float wash=1-smoothstep(.035,.19,abs(uv.y-.438));
            float warmth=wash*paperSpot(float2(x-.275,uv.y-.446),float2(.227,.115));
            float paper=smoothstep(.64,.92,original.r)*smoothstep(.42,.66,original.g);
            float plane=.070*abs(sin(ux*17+.41))+.102*abs(ux-.44);
            float fringe=smoothstep(.71,.73,i.uv.y+plane);
            float cheek=smoothstep(.60,.664,n.x-.19*n.y);
            float jawShade=smoothstep(.68,.77,-n.y-.15*n.z);
            float side=smoothstep(.29,.51,x);
            float shade=max(max(.75*fringe,cheek),max(.53*jawShade,.38*side))*(1-eye*.74);
            float bounce=smoothstep(.66,.975,-n.x+.21*n.y);
            float mid=(.42+.58*(1-smoothstep(.23,.45,x)))*saturate(n.z);
            skin*=lerp(half3(1.036,1.003,1.003),half3(.908,.691,.754),shade);
            skin+=paper*mid*half3(.056,.043,.049);
            skin+=paper*warmth*half3(.050,-.050,-.018);
            skin+=paper*bounce*half3(.181,.118,.065);
            // A narrow bounce at the cheek and a tapered nose plane. The
            // source line of the nose is almost invisible after skin tinting.
            float noseY=.369+.045*f;
            float2 tip=float2(ux-.491,uv.y-noseY);
            float nose=paperSpot(tip,float2(.026,.044))*saturate(.62+tip.x*24+tip.y*8);
            skin=lerp(skin,skin*half3(.936,.642,.636),nose*.82*paper);
            skin+=paperSpot(tip+float2(.015,-.011),float2(.012,.014))*half3(.132,.11,.078);
            // Keep the small ink accents of the portrait visible on deeper skin.
            float lipInk=smoothstep(.039,.132,base.g-original.g);
            skin*=1-.36*lipInk*mouth;
            float2 lipLight=float2(lip.x,lip.y+.045);
            skin+=paperSpot(lipLight,float2(.056,.009))*half3(.134,.105,.078)*paper;
            float headLight=smoothstep(.82,.96,-n.x+.17*n.y);
            skin+=half3(.171,.156,.086)*headLight;
            return saturate(skin);
        }
        half3 teamFabric(float2 uv,half3 original,float panel){
            // Re-ink the woven panels and piping. Keep the ivory feather,
            // existing gold seams, zip, stitching and ambient fold shading.
            float l=dot(original,half3(.195,.646,.159));
            float cyan=smoothstep(.012,.17,original.b-original.r);
            float bright=smoothstep(.61,.90,l);
            half3 deep=lerp(half3(.034,.048,.112),_Club18.rgb,.24);
            half3 enamel=lerp(deep,_Club18.rgb,smoothstep(.126,.676,l));
            enamel=lerp(enamel,_Trim18.rgb,.71*bright);
            enamel*=.70+.46*saturate(l*1.4);
            half3 cloth=lerp(original,enamel,cyan);
            if(panel>5.5)return cloth;
            // Cover the former four-point star in the baked front print.
            // On a trial shirt leave a plain woven shield.
            float2 p=(uv-float2(.693,.734))/float2(.067,.068);
            float d=abs(p.x)+abs(p.y);
            float edge=1-smoothstep(.971,1.046,d);
            half3 ground=lerp(deep,_Trim18.rgb,smoothstep(.822,.906,d));
            half3 patch=lerp(ground,half3(.998,.978,.935),_Badged18*(1-smoothstep(.774,.825,d)));
            cloth=lerp(cloth,patch,edge);
            float2 st=p*.408+.5;
            half4 animal=tex2D(_Crest18,saturate(st));
            float inside=1-step(.499,max(abs(st.x-.5),abs(st.y-.5)));
            return lerp(cloth,animal.rgb,_Badged18*inside*animal.a);
        }
        half4 frag(custom i):SV_Target{
            float3 n=normalize(mul((float3x3)UNITY_MATRIX_V,i.n));
            float3 light=normalize(float3(-.49,.705,.505));
            float ndl=dot(light,n);
            float cel=smoothstep(-.005,.044,ndl);
            float sf=saturate(.54+ndl*.46);
            float facing=saturate(n.z);
            float rim=pow(1-facing,3.67);
            float sun=smoothstep(.18,.84,-n.x+.76*n.y);
            half3 a=_Tint.rgb;
            if(_Kind==4)return half4(faceInk(i,n),1);
            if(_Kind==2){
                float2 uv=i.uv;
                float id=i.mask.y;
                float crossLine=uv.y+.046*sin(uv.x*3.14+.72+id*2.27)+id*.139;
                float soft=1-smoothstep(.013,.135,abs(crossLine-.465));
                float taper=smoothstep(.06,.32,uv.x)*(1-smoothstep(.49,.93,uv.x));
                float gloss=soft*taper*smoothstep(-.02,.52,n.y+.48*n.z);
                float edge=smoothstep(.018,.138,uv.x)*(1-smoothstep(.82,.993,uv.x));
                float stroke=1-smoothstep(.01,.041,abs(uv.x-.235-.083*uv.y));
                float accent=1-smoothstep(.006,.016,abs(uv.x-.292-.082*uv.y));
                float thread=(stroke*.60+accent*.47)*smoothstep(.12,.42,uv.y)*(1-smoothstep(.43,.80,uv.y));
                float lightSide=smoothstep(.027,.148,ndl+.14*id);
                half3 low=a*half3(.373,.344,.508)+half3(.044,.026,.092);
                half3 high=a*half3(.895,1.009,1.065)+half3(.059,.051,.073);
                half3 col=lerp(low,high,lightSide)*(.78+.225*sf);
                col*=i.mask.x*(.796+.204*edge);
                col+=(gloss*.21+thread*.145)*half3(.815,.782,1.0)*(.55+.45*lightSide);
                col+=pow(saturate(rim),.70)*lerp(half3(.120,.172,.314),half3(1,.733,.425),sun)*.86;
                col+=sun*sun*edge*half3(.076,.051,.027);
                return half4(saturate(col),1);
            }
            if(_Kind==5||_Kind==6){
                a=tex2D(_MainTex,i.uv).rgb;
                float nautical=smoothstep(.017,.127,a.b-a.r);
                if(_Look18.x>.5)a=teamFabric(i.uv,a,_Kind);
                if(_Kind==6){
                    float2 nd=(i.uv-float2(.5,.687))/float2(.226,.233)+.5;
                    float mask=tex2D(_Number,nd).a*step(max(abs(nd.x-.5),abs(nd.y-.5)),.497);
                    half3 numeral=_Look18.x>.5?lerp(half3(.023,.038,.09),_Club18.rgb,.50):half3(.047,.18,.285);
                    a=lerp(a,numeral,mask);
                    nautical=max(nautical,mask);
                }
                if(_Rival>.5&&_Look18.x<.5){
                    half3 red=lerp(half3(.335,.06,.15),half3(.962,.233,.265),saturate(a.g*1.32));
                    a=lerp(a,red,nautical);
                    if(_Kind==5){
                        float2 badge=(i.uv-float2(.692,.734))/float2(.063,.061);
                        float b=1-smoothstep(.88,.99,abs(badge.x)+abs(badge.y));
                        float bolt=step(abs(badge.x-(-.12+.32*step(badge.y,.01)+badge.y*.58)),.174)*step(abs(badge.y),.625);
                        a=lerp(a,lerp(half3(.905,.094,.14),half3(1,1,.915),bolt),b);
                    }
                }
                a*=.875+.127*i.mask.x;
            }
            half3 shade=a*half3(.608,.632,.77)+half3(.021,.027,.06);
            if(_Kind==1){
                shade=a*half3(.931,.704,.718);
                cel=smoothstep(-.192,-.122,ndl)*(.51+.49*i.mask.x);
            }
            half3 color=lerp(shade,a,cel)*(.932+.076*sf);
            if(_Kind==3){
                color=a*lerp(half3(.715,.47,.34),half3(1.01,.995,.931),cel);
                color+=half3(.345,.3,.163)*smoothstep(.41,.458,ndl);
                color+=.21*step(.82,ndl);
            }
            color+=.049*step(.89,ndl)*step(_Kind,.5)*half3(.62,.75,.81);
            color+=rim*lerp(half3(.076,.147,.202),half3(.928,.769,.38),sun)*lerp(.54,.72,sun);
            return half4(saturate(color),1);
        }
        ENDCG
    }
}
}
