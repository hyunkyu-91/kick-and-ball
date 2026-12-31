Shader "Kick/MatchBall" {
    Properties {
        _MainTex ("Source", 2D) = "white" {}
        _Turn ("Rotation, tilt, scale",Vector) = (0,0,1,0)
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
            float4 _Turn;
            struct v2f { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert(appdata_base v){
                v2f o;
                o.p=UnityObjectToClipPos(v.vertex);
                o.uv=(v.texcoord.xy-.5)*2;
                return o;
            }
            float2 twirl(float2 p,float a){
                float c=cos(a),s=sin(a);
                return float2(c*p.x-s*p.y,s*p.x+c*p.y);
            }
            float lineAA(float d,float radius){
                float aa=clamp(fwidth(d)*.53,.001,.089);
                return 1.-smoothstep(radius-aa,radius+aa,abs(d));
            }
            half4 frag(v2f f) : SV_Target {
                // Analytic sphere in screen space. Rotate the rubber, not the light.
                float2 p=f.uv;
                float r=length(p);
                float aa=clamp(fwidth(r)*.64,.004,.12);
                float alpha=1.-smoothstep(.984-aa,.984+aa,r);
                float3 n=float3(p,sqrt(saturate(1.-dot(p,p))));
                float3 v=n;
                v.xy=twirl(v.xy,_Turn.y);
                v.yz=twirl(v.yz,.84+_Turn.x);
                v.xz=twirl(v.xz,-.49+.16*sin(_Turn.x));
                float3 key=normalize(float3(-.48,.71,.68));
                float light=dot(n,key);
                float high=smoothstep(.72,.756,light);
                float halfTone=smoothstep(.164,.211,light);
                float shadow=smoothstep(-.325,-.284,light);
                float3 red=lerp(float3(.42,.038,.15),float3(.76,.051,.201),shadow);
                red=lerp(red,float3(.97,.142,.178),halfTone);
                red=lerp(red,float3(1,.309,.135),high);
                float3 ivory=lerp(float3(.76,.449,.405),float3(1,.74,.42),shadow);
                ivory=lerp(ivory,float3(1,.964,.814),halfTone);
                float swirl=v.x+.24*v.y*v.z+.023*v.y;
                float ribbon=lineAA(swirl,.208);
                float pad=abs(swirl)-.209;
                float3 color=lerp(red,ivory,ribbon);
                float strength=_Turn.z;
                color=lerp(color,float3(1,.756,.255),lineAA(pad-.081,.024)*strength);
                float ridge=max(lineAA(pad,.012),lineAA(v.y+.049*v.z,.013)*.53);
                float lengthwise=lineAA(v.z-.065*v.y,.011)*.66;
                color*=1.-max(ridge,lengthwise)*strength*.42;
                float3 cells=sin(v*78.);
                color+=.023*cells.y*cells.x*cells.z*strength;
                float rim=smoothstep(.905,.959,r);
                color+=rim*(.15+.57*smoothstep(.34,.71,n.y-n.x))*float3(1,.64,.22);
                float2 g=twirl(p-float2(-.31,.51),-.51);
                float shine=length(g/float2(.132,.059));
                float spec=(1.-smoothstep(.68,1.,shine));
                spec+=1.-smoothstep(.024,.057,length(p-float2(-.465,.411)));
                color=lerp(color,float3(1,1,.97),saturate(spec+.28*smoothstep(.95,1.,light)));
                float pen=smoothstep(.939-aa,.939+aa,r);
                color=lerp(color,float3(.271,.053,.157),pen);
                return half4(saturate(color),alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
