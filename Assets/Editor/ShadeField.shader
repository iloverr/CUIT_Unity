Shader "Hidden/Campus/ShadeField" {
 Properties { _MainTex ("Footprint",2D) = "black" {} }
 SubShader {
  Pass {
   ZWrite Off ZTest Always Cull Off
   CGPROGRAM
   #include "UnityCG.cginc"
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.5
   sampler2D _MainTex;
   float4 _MainTex_TexelSize;
   float3 gather(float2 uv, float lod) {
     float2 d = _MainTex_TexelSize.xy*exp2(lod)*.52;
     return (tex2Dlod(_MainTex,float4(uv+d,0,lod)).rgb+tex2Dlod(_MainTex,float4(uv-d,0,lod)).rgb+
        tex2Dlod(_MainTex,float4(uv+float2(-d.x,d.y),0,lod)).rgb+tex2Dlod(_MainTex,float4(uv+float2(d.x,-d.y),0,lod)).rgb)*.25;
   }
   half4 frag(v2f_img i):SV_Target {
     float3 local=gather(i.uv,.15)*.57+gather(i.uv,1.54)*.31+gather(i.uv,2.72)*.12;
     float3 mid=gather(i.uv,2.65)*.6+gather(i.uv,4.21)*.4;
     float3 far=gather(i.uv,5.13)*.7+gather(i.uv,6.42)*.3;
     float edge=saturate(max(local.r,.69*local.b)+.083*local.g);
     float cloud=saturate(.57*mid.g+.22*mid.b+.28*far.b+.19*far.g);
     return half4(1-.515*sqrt(edge),1-.418*cloud,1-.294*mid.g,1);
   }
   ENDCG
  }
 }
}
