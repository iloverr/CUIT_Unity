Shader "Hidden/Campus/Optics" {
 Properties { _MainTex ("Camera",2D)="white"{} }
 SubShader {
  ZWrite Off ZTest Always Cull Off
  CGINCLUDE
  #include "UnityCG.cginc"
  sampler2D _MainTex, _Contact;
  UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
  float4 _MainTex_TexelSize,_Contact_TexelSize,_Focal,_Response;
  float2 DepthUV(float2 uv) {
     #if UNITY_UV_STARTS_AT_TOP
       if(_MainTex_TexelSize.y<0)uv.y=1-uv.y;
     #endif
     return uv;
  }
  float DepthM(float2 uv){
      return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(uv,0,0)));
  }
  float3 ViewPos(float2 uv){
      // The mask runs at half resolution. Reconstruct the position at the same full-
      // resolution texel centre used for the point depth read, even on odd viewports.
      float2 px=clamp(floor(uv*_MainTex_TexelSize.zw),0,_MainTex_TexelSize.zw-1);
      float2 sampleUV=(px+.5)*abs(_MainTex_TexelSize.xy);
      return float3((sampleUV*2-1)*_Focal.xy,1)*DepthM(sampleUV);
  }
  float3 Delta(float2 uv, float3 p, float2 stepUV) {
      float3 a=ViewPos(uv+stepUV)-p,b=p-ViewPos(uv-stepUV);
      return abs(a.z)<abs(b.z)?a:b;
  }
  float4 Obscurance(v2f_img i):SV_Target {
      float2 uv=(floor(DepthUV(i.uv)*_MainTex_TexelSize.zw)+.5)*abs(_MainTex_TexelSize.xy);
      float3 p=ViewPos(uv);
      if(p.z>166)return float4(1,p.z,0,0);
      float2 pixel=abs(_MainTex_TexelSize.xy);
      float3 dx=Delta(uv,p,float2(pixel.x,0));
      float3 dy=Delta(uv,p,float2(0,pixel.y));
      float3 N=normalize(cross(dy,dx));
      float r=_Response.y*(.73+.63*smoothstep(6,40,p.z));
      float size=clamp(_Focal.z*r/p.z,3,116);
      float2 screen=floor(uv*_MainTex_TexelSize.zw*.5);
      float spin=frac(52.982*(frac(dot(screen,float2(.06711056,.00583715))))) * 6.283185;
      float2 dir=float2(cos(spin),sin(spin));
      float sum=0;
      [unroll] for(int j=0;j<14;j++){
          float t=(j+.63)/14;
          float2 q=saturate(uv+dir*pixel*(1.35+size*t*t));
          float3 w=ViewPos(q)-p;
          float len2=dot(w,w);
          float horizon=max(0,dot(w,N)*rsqrt(len2+.000012)-.088);
          sum+=horizon*saturate(1-len2/(r*r));
          dir=mul(float2x2(-.73737,-.67549,.67549,-.73737),dir);
      }
      float ao=exp2(-sum*.333*_Response.x*(1-smoothstep(75,166,p.z)));
      return float4(max(.394,ao),p.z,0,0);
  }
  float3 Response(float3 scene,float2 uv){
      float3 x=max(0,scene)*_Response.z;
      float l=dot(x,float3(.2126,.7152,.0722));
      // Gentle shoulder for pale stone and sunlit metal. Cool skylight survives in shade.
      float3 c=x*(1.022-.128*exp(-l*9.0));
      c*=lerp(float3(.981,1,1.034),float3(1.038,1.004,.96),smoothstep(.09,.62,l));
      float3 excess=max(0,c-.675);
      c=min(c,.675)+.325*(1-exp(-excess*3.07));
      c=lerp(c,dot(c,float3(.2126,.7152,.0722)).xxx,.039);
      c*=1-.092*dot(uv-.5,uv-.5);
      return lerp(x,c,_Response.w);
  }
  float4 Composite(v2f_img i):SV_Target {
      float3 c=tex2D(_MainTex,i.uv).rgb;
      float z=DepthM(DepthUV(i.uv));
      float2 size=_Contact_TexelSize.xy;
      float2 tile=i.uv*_Contact_TexelSize.zw-.5;
      float2 base=(floor(tile+.5)+.5)*size;
      float2 sum=.0;
      [unroll] for(int j=-1;j<=1;j++){
          [unroll] for(int k=-1;k<=1;k++){
              float2 uv=base+float2(k,j)*size;
              float2 a=tex2Dlod(_Contact,float4(uv,0,0)).rg;
              float2 d=(uv-i.uv)*_Contact_TexelSize.zw;
              float dz=(z-a.g)/(.034+.009*z);
              float w=1/((.52+dot(d,d))*(1+dz*dz));
              sum+=float2(a.r,1)*w;
          }
      }
      float occ=(sum.x+.024)/(sum.y+.024);
      return float4(Response(c*lerp(1,occ,float3(.949,1,1.05)),i.uv),1);
  }
  float4 Grade(v2f_img i):SV_Target {
      return float4(Response(tex2D(_MainTex,i.uv).rgb,i.uv),1);
  }
  // Follow local contrast along the edge, preserving one-pixel facade details.
  float Luma(float3 c){return sqrt(max(0,dot(c,float3(.2126,.7152,.0722))));}
  float4 EdgeResolve(v2f_img i):SV_Target {
      float2 uv=i.uv, px=abs(_MainTex_TexelSize.xy);
      float3 m=tex2D(_MainTex,uv).rgb;
      float3 u=tex2D(_MainTex,uv+float2(0,px.y)).rgb;
      float3 d=tex2D(_MainTex,uv-float2(0,px.y)).rgb;
      float3 l=tex2D(_MainTex,uv-float2(px.x,0)).rgb;
      float3 r=tex2D(_MainTex,uv+float2(px.x,0)).rgb;
      float M=Luma(m),U=Luma(u),D=Luma(d),L=Luma(l),R=Luma(r);
      float hi=max(M,max(max(U,D),max(L,R))),lo=min(M,min(min(U,D),min(L,R)));
      float delta=hi-lo;
      float strength=smoothstep(.035,.135,delta/(hi+.22));
      float3 result=m;
      if(strength>.01){
          float2 axis=float2(U-D,L-R);
          axis/=max(.025,max(abs(axis.x),abs(axis.y)));
          float2 span=axis*px;
          float3 a=tex2Dlod(_MainTex,float4(uv+span*.55,0,0)).rgb;
          float3 b=tex2Dlod(_MainTex,float4(uv-span*.55,0,0)).rgb;
          float3 nearPair=(a+b)*.5;
          float3 farPair=(tex2Dlod(_MainTex,float4(uv+span*1.48,0,0)).rgb+
                          tex2Dlod(_MainTex,float4(uv-span*1.48,0,0)).rgb)*.5;
          float3 candidate=lerp(nearPair,farPair,.32);
          float limit=1-smoothstep(.18,.43,abs(Luma(candidate)-M)/max(delta,.001));
          result=lerp(m,candidate,strength*limit*.85);
      }
      float3 detail=m-(u+d+l+r)*.25;
      result+=clamp(detail*.15,-.009,.009)*(1-strength);
      return float4(max(result,0),1);
  }
  ENDCG
  Pass {
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert_img
   #pragma fragment Obscurance
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert_img
   #pragma fragment Composite
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert_img
   #pragma fragment Grade
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert_img
   #pragma fragment EdgeResolve
   ENDCG
  }
 }
}
