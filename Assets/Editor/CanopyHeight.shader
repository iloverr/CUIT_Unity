Shader "Hidden/Campus/CanopyHeight" {
 Properties { _MainTex ("Cutout", 2D) = "white" {} _Cutoff ("Clip", Float) = 0 }
 SubShader {
  Pass {
   Cull Off ZTest Always ZWrite Off
   Blend One One
   BlendOp Max
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #include "UnityCG.cginc"
   sampler2D _MainTex; float _Cutoff;
   struct Out {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float height:TEXCOORD1;};
   Out vert(appdata_base v) {
     Out o;
     o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;
     o.height=mul(unity_ObjectToWorld,v.vertex).y;
     return o;
   }
   half4 frag(Out i):SV_Target {
     clip(tex2D(_MainTex,i.uv).a-_Cutoff);
     float y=i.height;
     // Low planting, overhead shade and multi-storey buildings have distinct footprints.
     float base=smoothstep(.083,.26,y)*(1-smoothstep(1.61,2.75,y));
     return half4(base,smoothstep(.44,5.6,y),smoothstep(8.6,20,y),1);
   }
   ENDCG
  }
 }
}
