Shader "Hidden/KickAndBall/ProfileInk20" {
Properties{ _MainTex ("Drawn portraits",2D)="white"{} }
SubShader{
 Cull Off ZWrite Off ZTest Always
 Pass{
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert_img
 #pragma fragment frag
 #pragma editor_sync_compilation
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _Cell, _Eyes;
 float3 _Hair, _Skin, _Eye, _Kit;
 float oval(float2 off,float2 span){
    float2 d=off/span;
    return 1-smoothstep(.48,1.0,dot(d,d));
 }
 // Distinguish the three expressions in the drawing itself. Keep sclera,
 // pupils, upper lid and the brow on one set of landmarks for every haircut.
 float2 impression(float2 q,float2 eye,float signSide,float wide,float sharp){
    float2 d=q-eye;
    float w=oval(d+float2(0,7),float2(50,69));
    float slope=(sharp*.131-wide*.119)*signSide;
    float brow=smoothstep(8,33,-d.y);
    float2 delta=float2(d.x*(wide*.056-sharp*.024),
       d.y*(sharp*.26-wide*.235)*(1-.88*brow)+slope*d.x+(5*wide-2*sharp)*brow);
    return q+delta*w;
 }
 float4 frag(v2f_img input):SV_Target {
    float2 p=float2(input.uv.x,1-input.uv.y)*512;
    float wide=step(1.5,_Cell.z),sharp=step(.5,_Cell.z)-wide;
    float2 q=impression(p,_Eyes.xy,-1,wide,sharp);
    q=impression(q,_Eyes.zw,1,wide,sharp);
    float2 mid=(_Eyes.xy+_Eyes.zw)*.5;
    float2 chin=q-mid;
    float jaw=smoothstep(36,99,chin.y)*(1-smoothstep(127,183,chin.y));
    q.x+=jaw*(sharp*.046-wide*.10)*chin.x*(1-smoothstep(78,134,abs(chin.x)));
    q.y+=jaw*(wide*7.5-sharp*2.5)*(1-smoothstep(52,105,abs(chin.x)));
    float2 uv=(clamp(q,1.5,510.5)+_Cell.xy*512)/float2(1536,1024);
    float4 src=tex2D(_MainTex,float2(uv.x,1-uv.y));
    float3 c=src.rgb;
    float r=c.r,g=c.g,b=c.b,l=dot(c,float3(.29,.56,.15));
    // The peach highlights and the blue eyes have separate pigment ranges.
    float iris=max(oval(q-_Eyes.xy,float2(16,15)),oval(q-_Eyes.zw,float2(16,15)));
    float lens=iris*smoothstep(.05,.27,b-r)*smoothstep(.005,.15,g-r);
    float3 pupil=lerp(float3(.012,.019,.055),_Eye*1.23,smoothstep(.11,.52,l));
    pupil=lerp(pupil,float3(.90,.985,1),smoothstep(.54,.97,l));
    // Indigo strands have a warm edge light. Preserve the fine dark outlines,
    // keep the whites of the jersey clean and let the sunlit edges shine.
    float ink=smoothstep(.024,.089,b-r)*smoothstep(.013,.068,b-g);
    ink*=(1-smoothstep(.0,.13,g-r))*(1-iris)*(1-smoothstep(.51,.74,l));
    float3 lockColor=lerp(float3(.022,.019,.065),_Hair*.80,smoothstep(.069,.203,l));
    lockColor=lerp(lockColor,_Hair*1.27,smoothstep(.19,.33,l));
    lockColor=lerp(lockColor,lerp(_Hair,float3(.955,.90,1),.68),smoothstep(.318,.536,l));
    float3 result=lerp(c,lockColor,ink);
    float cloth=smoothstep(.026,.113,g-r)*smoothstep(.036,.102,b-r)*smoothstep(322,356,p.y);
    float3 dyed=lerp(float3(.012,.048,.072),_Kit*1.14,smoothstep(.044,.43,l));
    dyed=lerp(dyed,float3(.89,.97,1),smoothstep(.418,.83,l));
    result=lerp(result,dyed,cloth*_Cell.w);
    float warm=smoothstep(.052,.17,r-b)*smoothstep(.009,.062,g-b);
    float skin=warm*smoothstep(.26,.62,r)*(1-smoothstep(.886,.98,g));
    // Leave gold piping and the blond glints on the crown out of the skin mask.
    float cheek=oval(q-mid-float2(-17,32),float2(180,160));
    float neck=smoothstep(267,301,p.y)*(1-smoothstep(60,103,abs(q.x-260)));
    skin*=max(cheek,neck);
    float3 paint=c*(_Skin/float3(1,.835,.762));
    paint+=float3(.115,.050,.024)*smoothstep(.75,.91,l)*(1-_Skin.g);
    result=lerp(result,paint,skin);
    result=lerp(result,pupil,lens);
    return float4(saturate(result),src.a);
 }
 ENDCG
 }
}
Fallback Off
}
