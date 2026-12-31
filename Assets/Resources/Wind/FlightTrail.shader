Shader "Kick/FlightTrail" {
    Properties { _MainTex ("White",2D) = "white" {} }
    SubShader {
        ZWrite Off ZTest Always Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _Trail, _Tint;
            struct v2f { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert(appdata_base v){
                v2f o;
                o.p=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                return o;
            }
            half4 frag(v2f f):SV_Target {
                float u=f.uv.x;
                float v=(.5-f.uv.y)*_Trail.x-4*u*(1-u)*_Trail.y;
                float w=lerp(.025, .43+.13*_Trail.z, u);
                float d=abs(v)/max(w,.01);
                float a=clamp(fwidth(d),.03,.25);
                float edge=1.-smoothstep(.79-a,.94+a,d);
                float shine=1.-smoothstep(.25-a,.4+a,d);
                float thin=1.-smoothstep(.035,.13,abs(d-.66));
                float3 c=lerp(_Tint.rgb,float3(1,.985,.84),saturate(shine*.94+thin*.54));
                float alpha=saturate(u*1.32)*(.14*exp(-d*d)+edge*(.61+.21*_Trail.z)+.2*shine);
                return half4(c,alpha*_Trail.w);
            }
            ENDCG
        }
    }
}
