Shader "Kick/TripleImpact" {
    Properties {
        _MainTex ("Bolts", 2D) = "black" {}
        _Pitcher ("Thrower", 2D) = "black" {}
        _Batter ("Wings", 2D) = "black" {}
        _Fans ("Fans", 2D) = "black" {}
    }
    SubShader {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        ZTest Always ZWrite Off Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Batter, _Fans, _Pitcher;
            float4 _RivalRect, _HoduRect, _FansRect; // x,y,1/w,1/h in viewport
            float4 _Spark19;
            float4 _Wipes; // rival, Hodu, fans, exit
            float4 _Print; // page aspect h/w, hinge y, seconds, intensity

            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v){
                v2f o;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.uv=float2(v.texcoord.x,1.0-v.texcoord.y);
                return o;
            }
            float2 plate(float2 pos, float4 box) {
                float2 uv=(pos-box.xy)*box.zw;
                return float2(uv.x,1.-uv.y);
            }
            half4 frag(v2f i) : SV_Target {
                float2 p=i.uv;
                float aspect=_Print.x;
                float y=_Print.y;
                float t=_Print.z;
                // Signed distances from the two ink strokes. A rectangle becomes exactly
                // three triangles and the portraits themselves are never skewed.
                float above=(p.x*y-p.y)*aspect*rsqrt(1.+y*y*aspect*aspect);
                float below=(p.y-1.+p.x*(1.-y))*aspect*rsqrt(1.+(1.-y)*(1.-y)*aspect*aspect);
                float edge=max(above,below);
                bool top=above>=0;
                bool bottom=below>=0;
                float4 region = top?_RivalRect:(bottom?_FansRect:_HoduRect);
                float2 uv=plate(p,region);
                float open=top?_Wipes.x:(bottom?_Wipes.z:_Wipes.y);
                // Each face is cut in across its own edge, revealing the frozen kick beneath.
                float slope=abs(p.y-y)*aspect;
                float reach=(top?y:(1.-y))*aspect;
                reach*=rsqrt(1.+reach*reach);
                float lead=top? (above-(1.-open)*reach) :
                           bottom? (below-(1.-open)*reach) :
                            ((open*1.3-p.x-.15*slope)-.028);
                float exitCut=1.10-_Wipes.w*1.19-p.x+.075*(p.y-.5);
                float cov=min(lead,exitCut);
                float soft=max(.0006,fwidth(edge)*.56);
                if(open<=0.00001 || cov<-.027) discard;
                half4 key=top?tex2D(_Pitcher,uv):(bottom?tex2D(_Fans,uv):tex2D(_Batter,uv));
                float2 q=(p-(top?float2(.694,.134):float2(.354,.425)))*float2(1.,aspect);
                half3 tone=top?half3(.954,.19,.133):half3(.013,.78,.756);
                float angle=atan2(q.y,q.x);
                float streak=pow(saturate(sin(angle*47.+2.3*sin(angle*14.))),8.)*smoothstep(.15,.71,length(q));
                float pulse=1.-saturate(length(q)*1.46);
                float2 screen=frac((p*float2(1.,aspect))*86.)-.5;
                float dots=1.-smoothstep(.14,.295,length(screen));
                half3 glow=lerp(tone*.73,half3(.98,.94,.75),.13+.87*pulse);
                glow+=half3(.4,.63,.59)*(streak+.13*dots);
                key.a*=step(max(abs(uv.x-.5),abs(uv.y-.5)),.49999);
                if(!bottom && _Print.w>.5){
                    float margin=.5-max(abs(uv.x-.5),abs(uv.y-.5));
                    float paper=smoothstep(.011,.129,margin+streak*.042);
                    key.a*=paper;
                    glow=lerp(glow,half3(.996,.967,.816),.22+.6*streak);
                    key.rgb+=streak*.18*(1.-smoothstep(.04,.26,margin));
                }
                half3 art=bottom?key.rgb:lerp(glow,key.rgb,key.a);
                float glint=saturate(1.-abs(t-.865)*5.1);
                float2 gleam=uv-_Spark19.xy;
                float spike=pow(saturate(1.-abs(gleam.x)*16.-abs(gleam.y)*379.),2.)+
                       pow(saturate(1.-abs(gleam.x)*340.-abs(gleam.y)*24.),2.);
                if(!top&&!bottom)art+=glint*(spike*2.1+max(0.,1.-length(gleam)*27.)*.59)*half3(1.,.89,.58);
                float mag = (top?_Wipes.x:bottom?_Wipes.z:_Wipes.y);
                art += .15 * saturate(1.-mag*1.35)*half3(1.,.9,.72);
                // A cream gutter, dark keylines, a very fine coloured rim on the far side.
                float pen=abs(edge);
                float isInk=1.-smoothstep(.014-soft,.014+soft,pen);
                float milk=1.-smoothstep(.006-soft,.006+soft,pen);
                half3 black=half3(.028,.039,.076);
                half3 paper=half3(1.,.98,.90);
                half3 rim=top?half3(1.,.25,.055):bottom?half3(1.,.76,.14):half3(.06,.93,.80);
                float accent=saturate(1.-abs(pen-.0168)*355.);
                art=lerp(art,rim,accent*.85);
                art=lerp(art,lerp(black,paper,milk),isInk);
                float traveling=abs(p.x-(t-.81)*1.86);
                float spark=saturate(1.-pen*36.)*saturate(1.-traveling*7.);
                art+=spark*half3(.97,.72,.36);
                float knife=1.-smoothstep(.002,.019,abs(cov));
                if(mag<.997 || _Wipes.w>.002){
                    art=lerp(art,black,saturate((.022-abs(cov))*450.));
                    art=lerp(art,half3(1.,.94,.64),knife);
                }
                return half4(art,smoothstep(-.019,-.015,cov));
            }
            ENDCG
        }
    }
    Fallback Off
}
