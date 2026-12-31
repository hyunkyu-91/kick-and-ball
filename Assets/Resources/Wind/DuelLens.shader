Shader "Kick/DuelLens" {
    Properties { _MainTex ("Stadium", 2D) = "white" {} }
    SubShader {
        Tags { "Queue"="Overlay" }
        ZTest Always ZWrite Off Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Frame; // overscan, screen pivot, original pivot, opponent end
            struct v2f { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert(appdata_base v) {
                v2f o;
                o.p=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy;
                return o;
            }
            // Keep the plate registered while tightening the angle across the stands.
            half4 frag(v2f i):SV_Target {
                float y=(1-i.uv.y)*(960+2*_Frame.x)-_Frame.x;
                float dist=y-_Frame.y;
                float upper=saturate(-dist/260);
                float lower=smoothstep(_Frame.y,630.,y);
                float sy=_Frame.z+dist/(_Frame.w>.5?1.27:1.48);
                if(dist>0)sy=lerp(_Frame.z,628.,dist/(628.-_Frame.y));
                if(y>628.)sy=628.+(y-628.)*332./(332.+_Frame.x);
                float sx=lerp(_Frame.w>.5?1.34:1.59,1.06,lower);
                float2 uv=float2(.5+(i.uv.x-.5)/sx,1-sy/960.);
                float2 r=(.1+1.38*smoothstep(.15,.70,upper))*float2(1./540.,1./960.);
                half3 c=tex2D(_MainTex,uv).rgb*.22;
                c+=(tex2D(_MainTex,uv+r).rgb+tex2D(_MainTex,uv-r).rgb+
                    tex2D(_MainTex,uv+r*float2(1,-1)).rgb+tex2D(_MainTex,uv+r*float2(-1,1)).rgb)*.115;
                c+=(tex2D(_MainTex,uv+float2(1.9*r.x,0)).rgb+tex2D(_MainTex,uv-float2(1.9*r.x,0)).rgb+
                    tex2D(_MainTex,uv+float2(0,1.9*r.y)).rgb+tex2D(_MainTex,uv-float2(0,1.9*r.y)).rgb)*.08;
                float side=smoothstep(.22,.58,abs(i.uv.x-.5));
                c=lerp(c,half3(.51,.74,.84),upper*.13);
                return half4(c*(1.-.17*side),1);
            }
            ENDCG
        }
    }
}
