Shader "Campus/Lantern optical glow" {
 SubShader {
  Tags { "Queue"="Transparent+50" "RenderType"="Transparent" "DisableBatching"="True" }
  Pass {
    Cull Off ZWrite Off ZTest LEqual Blend One One
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    float _CampusEvening;
    struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 tint:COLOR;};
    v2f vert(appdata_full v){
        v2f o;
        float4 p=float4(UnityObjectToViewPos(v.vertex),1);
        float radius=v.normal.y;
        float fade=saturate((-p.z-radius*.32)/max(.09,radius*.39))*(1-smoothstep(125,422,-p.z));
        float size=radius+min(.75,max(0,-p.z)*.0048);
        // Offset along the viewing ray so the glare stays centred at the
        // edges of a wide field of view, even when passing next to a lamp.
        p.xyz-=normalize(p.xyz+1e-7)*min(radius*.268,length(p.xyz)*.44);
        p.xy+=size*v.texcoord.xy;
        o.pos=mul(UNITY_MATRIX_P,p);
        o.uv=v.texcoord.xy;
        o.tint=v.color.rgb*fade*_CampusEvening;
        return o;
    }
    half4 frag(v2f i):SV_Target {
        float rr=dot(i.uv,i.uv);
        float halo=.054*exp(-rr*4.4)+.372*exp(-rr*21.4)+2.61*exp(-rr*106);
        halo+=.28*exp(-594*i.uv.y*i.uv.y-16*i.uv.x*i.uv.x);
        return half4(i.tint*halo*(1-smoothstep(.61,1,rr)),0);
    }
    ENDCG
  }
 }
}
