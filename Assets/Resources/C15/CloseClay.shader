Shader "Hidden/KickAndBall/CloseClay" {
Properties {
    _MainTex ("Infield",2D)="white"{}
    _SourceScale ("Bag zoom correction",Float)=2.20339
}
SubShader {
    Tags { "Queue"="Overlay" }
    Cull Off ZWrite Off ZTest Always
    Pass {
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert_img
        #pragma fragment frag
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        float _SourceScale;

        fixed4 frag(v2f_img i) : SV_Target {
            // Uniformly resample the existing painted base, including the
            // bevel and cast shadow. Borrow only clean neighbouring infield
            // for the exposed annulus. Both seams stay in featureless clay.
            const float2 space = float2(540,-960);
            const float2 anchor = float2(268,586) / space + float2(0,1);
            float2 xy = (i.uv-anchor)*space;
            float2 focus = xy-float2(0,7);
            float r = length(focus*float2(.875,1));
            float2 bagXY = xy*_SourceScale;
            float inner = length((bagXY-float2(0,7))*float2(.875,1));
            float2 fillUV = anchor+float2(-169+xy.x*.813,xy.y-8)/space;
            half3 clay = tex2D(_MainTex,i.uv).rgb;
            half3 filler = tex2D(_MainTex,fillUV).rgb;
            half3 bag = tex2D(_MainTex,anchor+bagXY/space).rgb;
            half3 field = lerp(filler,clay,smoothstep(74,89,r));
            return half4(lerp(bag,field,smoothstep(72,90,inner)),1);
        }
        ENDCG
    }
}
Fallback Off
}
