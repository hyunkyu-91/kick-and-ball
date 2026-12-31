Shader "Hidden/KickAndBall/Ink19" {
Properties { _MainTex ("Sports key art",2D)="white" {} }
SubShader {
 Cull Off ZWrite Off ZTest Always
 Pass {
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert_img
 #pragma fragment frag
 #pragma editor_sync_compilation
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _Cell, _Pupils;
 float3 _Hair,_Iris,_Skin,_Team;
 float zone(float2 d,float2 sz){float2 q=d/sz;return 1-smoothstep(.63,1.08,dot(q,q));}
 half4 frag(v2f_img i):SV_Target{
    float2 p=float2(i.uv.x,1-i.uv.y);
    float2 local=.007+.986*i.uv;
    float2 uv=(local+_Cell.xy)*.5;
    float3 c=tex2D(_MainTex,uv).rgb;
    float r=c.r,g=c.g,b=c.b;
    float3 rgb=c;
    float lum=dot(c,float3(.30,.54,.16));
    float purple=smoothstep(.015,.073,r-g)*smoothstep(.052,.157,b-g)*smoothstep(.025,.10,b-r);
    float brim=max(1-smoothstep(.21,.37,p.y),smoothstep(.76,.85,p.y));
    float3 dye=lerp(_Team*.28+float3(.013,.016,.047),_Team*1.09,smoothstep(.084,.55,lum));
    dye=lerp(dye,float3(.95,.95,1),smoothstep(.45,.97,lum));
    float lid=purple*brim;
    rgb=lerp(rgb,dye,lid);
    if(_Cell.z<5.5){
        float iris=max(zone(p-_Pupils.xy,float2(.045,.053)),zone(p-_Pupils.zw,float2(.038,.051)));
        float lens=iris*smoothstep(.075,.29,b-r)*smoothstep(.02,.16,g-r);
        float3 ring=lerp(float3(.012,.019,.086),_Iris*1.14,smoothstep(.096,.48,lum));
        ring=lerp(ring,float3(.90,.984,1),smoothstep(.50,.915,lum));
        float ink=smoothstep(.038,.166,b-r)*(1-smoothstep(.008,.132,g-r));
        ink*=(1-smoothstep(.37,.62,lum))*(1-smoothstep(.80,.86,p.y))*(1-lid);
        float strand=saturate((lum-.065)*5.32);
        float3 locks=lerp(float3(.054,.038,.109),_Hair*.58,strand);
        locks=lerp(locks,_Hair*1.20,smoothstep(.142,.375,lum));
        locks=lerp(locks,lerp(_Hair,1,.70),smoothstep(.31,.57,lum));
        rgb=lerp(rgb,locks,ink);
        rgb=lerp(rgb,ring,lens);
        // Pigment stays under the original shadow boundaries, rim light and sweat.
        float warm=smoothstep(.068,.151,r-b)*smoothstep(.006,.065,g-b);
        warm*=smoothstep(.42,.75,r)*(1-smoothstep(.87,.964,g));
        float3 tinted=c*(_Skin/float3(1,.861,.788));
        tinted=lerp(tinted,c,smoothstep(.84,.99,b)*.8);
        rgb=lerp(rgb,tinted,warm);
    }
    return float4(saturate(rgb),1);
 }
 ENDCG
 }
}
Fallback Off
}
