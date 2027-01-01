Shader "Campus/Lobby glazing" {
 Properties{
    _EveningCourts ("Evening reflections",2DArray)=""{}
    _Courts ("Local reflections", 2DArray) = "" {}
    _Points ("Probe centres",2D)="black"{}
    _Places ("Probe selection",2D)="black"{}
    _Weather ("Smudges",2D)="gray"{}
    _UseProbes ("Probe mix",Float)=1
    _GlassFilm ("Glass",Color)=(.66,.74,.82,1)
    _Glazing ("Light return",Vector)=(.43,0,0,.16)
    [HideInInspector] _Mirror ("Door reflection", 2D) = "black" {}
    [HideInInspector] _MirrorStrength ("Reflection blend", Float) = 0
    _Opacity ("Tint density",Range(.08,.6))=.28
 }
 SubShader{
    Tags { "Queue"="Transparent" "RenderType"="Transparent" }
    Pass{
      Tags { "LightMode"="ForwardBase" }
      Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma target 3.5
      #pragma multi_compile_fog
      #include "UnityCG.cginc"
      #include "Lighting.cginc"
      sampler2D _Weather,_Mirror;
      float _MirrorStrength;
      float _Opacity;
      float Hash21(float2 p){
          float3 k=frac(p.xyx*float3(.1031,.11369,.13787));
          k+=dot(k,k.yzx+19.19);
          return frac((k.x+k.y)*k.z);
      }
      #include "CampusEvening.cginc"
      #define CAMPUS_CLEAR_DOOR 1
      #include "CampusGlass.cginc"
      struct v2f{float4 pos:SV_POSITION;float4 screenPos:TEXCOORD4;centroid float2 uv:TEXCOORD0;centroid float3 p:TEXCOORD1;float3 n:TEXCOORD2;UNITY_FOG_COORDS(3)};
      v2f vert(appdata_base v){
          v2f o;
          o.pos=UnityObjectToClipPos(v.vertex);
          o.screenPos=ComputeScreenPos(o.pos);
          o.p=mul(unity_ObjectToWorld,v.vertex).xyz;o.n=UnityObjectToWorldNormal(v.normal);
          o.uv=v.texcoord.xy; UNITY_TRANSFER_FOG(o,o.pos);return o;
      }
      half4 frag(v2f i):SV_Target{
          float3 eye=_WorldSpaceCameraPos-i.p,V=normalize(eye),N=normalize(i.n);
          if(dot(N,V)<0)N=-N;
          float3 T=normalize(float3(N.z,0,-N.x));
          float3 B=cross(N,T);
          float3 tint=Glazing(i.uv*float2(.25,1),i.p,N,V,T,B,normalize(_WorldSpaceLightPos0.xyz),
                         _LightColor0.rgb,.46,1,length(eye),1);
          float nv=saturate(dot(N,V));
          float near=_MirrorStrength*(1-_CampusCapture);
          UNITY_BRANCH if(near>.001){
              float2 uv=i.screenPos.xy/i.screenPos.w;
              float2 bow=(i.uv-.5)*.00123+(tex2D(_Weather,i.uv*1.67).rg-.5)*.00089;
              float3 across=tex2D(_Mirror,clamp(uv+bow,.001,.999)).rgb;
              float3 film=float3(.821,.916,.951);
              float3 reflected=across*film*(.548+.287*(1-nv)+.47*_CampusEvening);
              tint=lerp(tint,reflected+.113*tint,near*.932);
          }
          float3 fogHue=lerp(unity_FogColor.rgb,EveningMist(i.p.y),_CampusEvening);
          UNITY_APPLY_FOG_COLOR(i.fogCoord,tint,float4(fogHue,1));
          float2 d=min(i.uv,1-i.uv);
          float rim=1-smoothstep(.001,.009,min(d.x,d.y));
          float opacity=_Opacity+.03*_CampusEvening+.428*pow(1-nv,4)+.17*rim;
          return half4(tint*1.24+float3(.013,.019,.021),saturate(opacity));
      }
      ENDCG
    }
 }
}
