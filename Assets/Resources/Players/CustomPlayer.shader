Shader "Hidden/KickAndBall/CustomPlayer" {
Properties { _MainTex ("Team artwork", 2D)="white" {} }
SubShader {
    Cull Off ZWrite Off ZTest Always
    Pass {
    CGPROGRAM
    #pragma target 3.0
    #pragma vertex vert_img
    #pragma fragment paint
    #include "UnityCG.cginc"
    sampler2D _MainTex;
    float4 _Head, _EyeA, _EyeB, _Look, _Hair, _Iris;
    float4 _Print, _Axis, _Paper, _Fabric, _OldArea;
    float4 _Sheet, _Avoid;
    float4 _Fit;
    float _Portrait;
    float zone(float2 pixel,float4 box){
        float2 t=min(pixel-box.xy,box.zw-pixel);
        return step(0,min(t.x,t.y));
    }
    float eye(float2 pixel,float4 ellipse){
        float2 q=(pixel-ellipse.xy)/max(ellipse.zw,float2(.5,.5));
        return 1-smoothstep(.239,.361,dot(q,q));
    }
    float3 shade(float3 pigment,float strength){
        // Preserve the ink contour, base and specular bands of the cel.
        float3 dark=lerp(float3(.027,.038,.086),pigment,.092);
        float3 top=lerp(pigment,float3(1,.976,.95),.87);
        float3 c=lerp(dark,pigment,saturate((strength-.055)*1.91));
        return lerp(c,top,saturate((strength-.579)*2.04));
    }
    float3 dye(float3 c,float2 pixel){
        float w=c.r-c.b;
        float warm=smoothstep(.027,.122,w)*smoothstep(.008,.072,c.r-c.g);
        float h=(c.g-c.b)/max(.006,w);
        // Highlights and whites stay in the original palette. A second
        // contour near the eyes keeps the base tone separate from the hair.
        float lens=max(eye(pixel,_EyeA),eye(pixel,_EyeB));
        float ink=smoothstep(.108,.25,c.r);
        // Keep the dark pupil, white reflection and skin beside a turned eye.
        float iris=warm*ink*lens*smoothstep(.15,.31,c.r);
        if(_Look.x>1.5)iris*=(1-smoothstep(.33,.47,h))*(1-smoothstep(.71,.86,c.r));
        float3 newEye=shade(_Iris.rgb,.77*c.r+.20*c.g);
        float hair;
        if(_Look.x<.5){
            float core=1-smoothstep(.576,.759,c.r);
            float rim=(1-smoothstep(.29,.39,h))*(1-smoothstep(.674,.85,c.r));
            float sun=smoothstep(.47,.61,w)*(1-smoothstep(.334,.56,h));
            hair=max(core,max(rim,sun)*_Look.w);
            if(_Portrait==1){
                if(pixel.y<359||pixel.x<390)hair=max(hair,smoothstep(.36,.49,w));
                if(pixel.y>575&&pixel.x>428&&pixel.x<750)hair=0;
                float2 ear=(pixel-float2(389,520))/float2(43,63);
                hair*=smoothstep(.92,1.22,dot(ear,ear));
            }else if(_Portrait==2){
                float2 ear=(pixel-float2(506,271))/float2(23,34);
                hair*=smoothstep(.75,1.22,dot(ear,ear));
                if(pixel.y>299&&pixel.x>523)hair=0;
            }else if(_Portrait==3){
                float2 ear=(pixel-float2(683,380))/float2(31,43);
                hair*=smoothstep(.88,1.22,dot(ear,ear));
                if(pixel.y>409&&pixel.x>703)hair=0;
            }
        }else{
            float limit=_Look.x<1.5?.258:.199;
            hair=(1-smoothstep(limit-.076,limit+.044,h))*smoothstep(-.27,-.11,h);
            if(_Paper.x>1400&&_Look.x<1.5)
                hair=max(hair,(1-smoothstep(.12,.32,h))*smoothstep(-.54,-.19,h)*(1-smoothstep(.24,.39,c.r)));
            // The high ponytail is clear of skin on the portrait.
            if(_Look.x<1.5&&_Portrait==1&&(pixel.x<326||pixel.y<346))
                hair=max(hair,1-smoothstep(.34,.42,h));
        }
        hair*=warm*ink*(1-saturate(lens*18));
        if(_Paper.x==418&&_Look.x<.5&&pixel.x<124&&pixel.y>130)hair=0;
        // Deep auburn under the stadium roof has little red-blue separation.
        // Restrict this extra tint to the shaded fringe and the ponytail.
        if(_Paper.x==1983&&_Look.x>.5&&_Look.x<1.5&&(pixel.x>1664||pixel.y<268)){
            float deep=smoothstep(.035,.113,c.r-c.g)*(1-smoothstep(.22,.42,c.r));
            hair=max(hair,deep);
        }
        float3 newHair=shade(_Hair.rgb,c.r*.958+c.g*.125);
        c=lerp(c,newHair,hair*_Look.y);
        return lerp(c,newEye,iris*_Look.z);
    }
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
    float3 printShirt(float3 c,float2 pixel){
        if(_Paper.z<1||_Print.w<1)return c;
        float2 u=pixel-_Print.xy;
        float2 p=float2(dot(u,_Axis.xy),dot(u,float2(-_Axis.y,_Axis.x)));
        p.x+=_Axis.z*p.y;
        float2 box=abs(p/_Print.zw);
        if(_Axis.w>.5&&zone(pixel,_OldArea)>.5){
            // The original uniform carries a baked-in 7. Use the matching
            // shirt colour only within its marked print area on that pose.
            float thread=1-smoothstep(.17,.42,c.g-c.r);
            float border=1-smoothstep(.39,.61,c.g);
            float palm=smoothstep(.048,.14,c.r-c.g)*smoothstep(.06,.17,c.r-c.b);
            c=lerp(c,_Fabric.rgb,max(thread,border)*(1-palm));
        }
        if(box.y>.62||box.x>.66)return c;
        // Hands and dark sleeves can cover part of a crouching player's chest.
        if(c.g-c.r<.092||c.b-c.r<.053||c.g<c.b-.055)return c;
        float count=_Paper.z;
        if(_Paper.w>.5)p.x=-p.x;
        float2 f=p/_Print.ww;
        int digit=(int)count;
        if(count>=10){
            int high=(int)floor(count*.1);
            bool left=p.x<0;
            digit=left?high:digit-high*10;
            f.x=p.x/_Print.z*1.392+(left?.365:-.365);
        }else f.x*=max(1,.66*_Print.w/_Print.z);
        float dist=varsity(f,digit);
        float aa=max(.006,.57/_Print.w);
        float ink=1-smoothstep(.02-aa,.02+aa,dist);
        float face=1-smoothstep(-aa,aa,dist);
        float3 fabric=lerp(c,float3(.035,.258,.299),ink);
        float3 pigment=lerp(float3(1,.993,.947),float3(.902,.948,.97),saturate(f.y+.4));
        return lerp(fabric,pigment,face);
    }
    float4 paint(v2f_img v) : SV_Target {
        float2 canvas=float2(v.uv.x,1-v.uv.y);
        float2 p=(canvas-_Fit.xy)/_Fit.zw;
        float2 src=_Sheet.xy+p*_Sheet.zw;
        float2 uv=float2(src.x,1-src.y);
        float4 pixel=tex2D(_MainTex,uv);
        float2 px=canvas*_Paper.xy;
        if(min(min(p.x,p.y),min(1-p.x,1-p.y))<0)return 0;
        if(zone(px,_Head)>.5&&zone(px,_Avoid)<.5)pixel.rgb=dye(pixel.rgb,px);
        pixel.rgb=printShirt(pixel.rgb,px);
        return pixel;
    }
    ENDCG
    }
}
Fallback Off
}
