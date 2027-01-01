Shader "Hidden/Campus/FlightHeight" {
    // Editor bake only: every renderer is drawn with this shader from straight
    // above and writes its world-space Y into a float target. The highest
    // surface in each grid cell becomes the ceiling of the aerial flight field.
    SubShader {
        Pass {
            Cull Off
            ZTest LEqual
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Out { float4 pos:SV_POSITION; float height:TEXCOORD0; };
            Out vert(appdata_base v) {
                Out o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.height=mul(unity_ObjectToWorld,v.vertex).y;
                return o;
            }
            half4 frag(Out i):SV_Target {
                return half4(i.height,0,0,1);
            }
            ENDCG
        }
    }
}
