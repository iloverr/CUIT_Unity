Shader "Campus/Daylight" {
 Properties {
   _Vapour ("Cloud layers",2D)="gray"{}
   _SunDir ("Direction to sun",Vector)=(.54,.65,-.54,0)
   _Mist ("Horizon",Color)=(.814,.862,.91,1)
   _Zenith ("High sky",Color)=(.196,.442,.713,1)
   _Cover ("High clouds",Range(0,1))=.43
 }
 SubShader {
   Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
   Cull Off ZWrite Off
   Pass {
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #pragma target 3.5
    #include "UnityCG.cginc"
    sampler2D _Vapour;
    float4 _SunDir,_Mist,_Zenith;
    float _Cover,_CampusEvening;
    struct Sky {float4 pos:SV_POSITION; float3 ray:TEXCOORD0;};
    Sky vert(appdata_base v) {
        Sky o;o.pos=UnityObjectToClipPos(v.vertex);o.ray=v.vertex.xyz;return o;
    }
    half4 frag(Sky i):SV_Target{
        float3 d=normalize(i.ray),sun=normalize(_SunDir.xyz);
        float h=saturate(d.y), align=saturate(dot(sun,d));
        float3 blue=lerp(_Mist.rgb,_Zenith.rgb,pow(h,.438));
        float2 p=d.xz/max(.071,d.y+.116);
        float4 broad=tex2D(_Vapour,p*float2(.134,.281)+float2(.17,.47));
        float4 cloud=tex2D(_Vapour,p*.365+.125*broad.rg);
        float4 small=tex2D(_Vapour,p*.836+cloud.gr*.067);
        float4 vapor=tex2D(_Vapour,p*float2(1.2,2.43)+small.gr*.033);
        float field=dot(broad.rg,float2(.47,.22))+.18*cloud.a+.088*small.g+.042*vapor.r;
        float cover=smoothstep(.57,.779,field+.13*(_Cover-.5));
        float veil=smoothstep(.57,.87,.58*cloud.r+.16*broad.g+.19*small.b+.07*vapor.g);
        float3 tone=lerp(float3(.579,.645,.729),float3(.991,.968,.917),.32+.59*small.r+.072*vapor.a);
        float3 result=lerp(blue,tone,smoothstep(.004,.155,h)*(.55*cover+.125*veil)*saturate(_Cover*1.94));
        result+=float3(1,.813,.551)*(.267*pow(align,7.5)+.81*pow(align,111)+1.13*pow(align,931)+6.4*smoothstep(.999935,.999989,align));
        UNITY_BRANCH if(_CampusEvening>.5){
            float west=saturate(dot(normalize(float3(-.884,.015,.461)),d));
            float glow=pow(west,4)*exp(-h*9.36);
            float3 twilight=lerp(float3(.081,.117,.174),float3(.0037,.013,.058),pow(h,.428));
            twilight+=float3(.42,.146,.051)*glow;
            float3 plume=lerp(float3(.027,.038,.071),float3(.294,.139,.124),glow)*(.74+.43*small.r);
            result=lerp(twilight,plume,smoothstep(.006,.101,h)*(.487*cover+.168*veil));
            return half4(lerp(float3(.036,.061,.09),result,smoothstep(-.084,.038,d.y)),1);
        }
        return half4(lerp(_Mist.rgb,result,smoothstep(-.13,.0,d.y)),1);
    }
    ENDCG
   }
 }
 Fallback Off
}
