Shader "KickAndBall/Seabreeze" {
 Properties {
 _Tint("Local",Color)=(1,1,1,1)
 _Kind("Kind",float)=0
 _Line("Contour",float)=0.0016
 }
 SubShader {
 Tags {"RenderType"="Opaque" "Queue"="Geometry"}
 Pass {
   Cull Front ZWrite On
   CGPROGRAM
   #pragma editor_sync_compilation
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _Line; half4 _Tint;
   float4 vert(appdata_base v):SV_POSITION{
    float4 p=UnityObjectToClipPos(v.vertex);
    float3 viewN=mul((float3x3)UNITY_MATRIX_V,UnityObjectToWorldNormal(v.normal));
    p.xy+=viewN.xy*float2(UNITY_MATRIX_P[0][0],UNITY_MATRIX_P[1][1])*_Line;
    p.z+=.00017;
    return p;
   }
   half4 frag():SV_Target{return half4(_Tint.rgb*.16+half3(.035,.038,.096),1);}
   ENDCG
 }
 Pass {
   Cull Back ZWrite On
   CGPROGRAM
   #pragma editor_sync_compilation
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   half4 _Tint; half _Kind;
   struct vf {float4 pos:SV_POSITION; float3 n:TEXCOORD0;float3 world:TEXCOORD1;};
   vf vert(appdata_base v){
    vf o;o.pos=UnityObjectToClipPos(v.vertex);
    o.n=UnityObjectToWorldNormal(v.normal);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    return o;
   }
   half4 frag(vf i):SV_Target{
    half3 n=normalize(mul((float3x3)UNITY_MATRIX_V,i.n));
    float key=dot(n,normalize(float3(-.48,.73,.53)));
    float d=smoothstep(-.06,.035,key);
    float soft=saturate(key*.5+.5);
    float rim=pow(1-saturate(n.z),3.5);
    float glint=smoothstep(.26,.74,-n.x+.74*n.y);
    float3 base=_Tint.rgb;
    float3 shade=base*float3(.64,.65,.78)+float3(.022,.028,.063);
    if(_Kind==1){shade=base*float3(.98,.78,.8);d=lerp(.4,1.,smoothstep(-.42,-.26,key));}
    float3 col=lerp(shade,base,d)*(.934+soft*.09);
    if(_Kind==2){
       col+=float3(.093,.149,.213)*smoothstep(.91,.96,key);
       col+=float3(.04,.063,.085)*d;
    }
    if(_Kind==3)col+=float3(.17,.145,.048)*smoothstep(.38,.415,key);
    col+=rim*lerp(float3(.14,.19,.28),float3(.97,.79,.36),glint)*lerp(.24,.83,glint);
    if(_Kind==4) col=base;
    return half4(saturate(col),1);
   }
   ENDCG
 }
 }
}
