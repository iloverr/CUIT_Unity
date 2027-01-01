Shader "Campus/Exterior" {
 Properties {
  _MainTex ("Surface", 2D) = "white" {}
  _Detail ("Slopes / colour / roughness", 2D) = "gray" {}
  _Weather ("Weather variation", 2D) = "gray" {}
  _ShadeField ("Baked surrounding shade", 2D) = "white" {}
  _Tint ("Tint", Color) = (1,1,1,1)
  _RoomLighting ("Fixture height, first row, pitch, intensity",Vector)=(0,0,0,0)
  _BatchColor ("Instance tint", Vector) = (1,1,1,1)
  _Metal ("Metalness",Range(0,1)) = 0
  _Smooth ("Gloss",Range(0,1)) = .2
  _Style ("Finish profile",Float) = 0
  _Grid ("Pitch, joint width and bevel",Vector) = (0,0,0,0)
  _Surface ("Tile length, bump, variation, roughness weight",Vector) = (1.63,.81,.069,.39)
  _Cutoff ("Cutout",Range(0,1)) = 0
  [HideInInspector] _EveningCourts ("Evening reflections", 2DArray) = "" {}
  [HideInInspector] _Courts ("Local reflections", 2DArray) = "" {}
  [HideInInspector] _Points ("Probe centres", 2D) = "black" {}
  [HideInInspector] _Places ("Probe selection", 2D) = "black" {}
  [HideInInspector] _UseProbes ("Has local probes", Float) = 0
  _GlassFilm ("Glass tint", Color) = (.61,.73,.81,1)
  _Glazing ("Reflection, blinds, curtains, roughness", Vector) = (.37,.23,1,.15)
  [HideInInspector] _Mirror ("River reflection", 2D) = "black" {}
  [HideInInspector] _MirrorStrength ("Mirror blend", Float) = 0
  [HideInInspector] _Pool ("Stage pool", Float) = 0
 }
 SubShader {
 Tags { "RenderType"="Opaque" "Queue"="Geometry" }
 Cull Off
 Pass {
 Tags { "LightMode"="ForwardBase" }
 AlphaToMask On
 CGPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #pragma multi_compile_fog
 #pragma shader_feature_local _ CAMPUS_GLASS CAMPUS_WATER CAMPUS_FOLIAGE CAMPUS_METAL CAMPUS_INTERIOR
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 #include "AutoLight.cginc"
 #include "CampusEvening.cginc"
 sampler2D _MainTex,_Detail,_Weather,_ShadeField;
 float4 _Tint,_Grid,_Surface,_RoomLighting;
 float _Style,_Metal,_Smooth,_Cutoff;
 UNITY_INSTANCING_BUFFER_START(CampusProps)
 UNITY_DEFINE_INSTANCED_PROP(float4,_BatchColor)
 UNITY_INSTANCING_BUFFER_END(CampusProps)
 struct OutV {
   float4 pos:SV_POSITION;
   // Thin bevels can be visible only to one MSAA sample. Evaluate attributes
   // inside the covered triangle instead of extrapolating across a tile edge.
   centroid float2 uv:TEXCOORD0;
   centroid float3 wp:TEXCOORD1;
   centroid float3 n:TEXCOORD2;
   centroid float4 col:COLOR;
   SHADOW_COORDS(3)
   UNITY_FOG_COORDS(4)
   #if defined(CAMPUS_WATER) || defined(CAMPUS_INTERIOR)
   float4 screenPos:TEXCOORD5;
   #endif
 };
 float Hash21(float2 p){
    float3 k=frac(p.xyx*float3(.1031,.11369,.13787));
    k+=dot(k,k.yzx+19.19);
    return frac((k.x+k.y)*k.z);
 }
 #if defined(CAMPUS_GLASS) || defined(CAMPUS_METAL)
 #include "CampusGlass.cginc"
 #elif defined(CAMPUS_WATER)
 #include "CampusWater.cginc"
 #elif defined(CAMPUS_INTERIOR)
 sampler2D _Mirror;
 float _MirrorStrength,_CampusCapture;
 #endif
 OutV vert(appdata_full v){
    UNITY_SETUP_INSTANCE_ID(v);
    OutV o;
    #if defined(CAMPUS_FOLIAGE)
      if(_Style==35){
          // Sink the short blades gently into the existing turf before they
          // are culled. Roots stay in place and distant ground has no hard rim.
          float3 foot=mul(unity_ObjectToWorld,float4(0,0,0,1)).xyz;
          float nearFade=1-smoothstep(8.9,15.4,distance(_WorldSpaceCameraPos,foot));
          v.vertex.y=lerp(-.009,v.vertex.y,nearFade);
      }
    #endif
    o.wp=mul(unity_ObjectToWorld,v.vertex).xyz;
    #if defined(CAMPUS_WATER)
      float2 p=o.wp.xz;
      float wave=sin(dot(p,float2(1.46,.97))+_Time.y*.92)+.49*sin(dot(p,float2(-.81,2.49))-_Time.y*1.18);
      o.wp.y+=wave*.013*(1-_Pool)*saturate(1-v.texcoord.y);
      o.pos=UnityWorldToClipPos(o.wp);
      o.screenPos=ComputeScreenPos(o.pos);
    #else
      o.pos=UnityObjectToClipPos(v.vertex);
      #if defined(CAMPUS_INTERIOR)
      o.screenPos=ComputeScreenPos(o.pos);
      #endif
    #endif
    o.n=UnityObjectToWorldNormal(v.normal);
    o.uv=v.texcoord.xy;
    #if defined(UNITY_INSTANCING_ENABLED)
      // The paving prototypes are centred unit slabs. Keep an independent edge mask per block.
      if(_Style==10 || _Style==14)o.uv=v.vertex.xz;
    #endif
    o.col=v.color*_Tint*UNITY_ACCESS_INSTANCED_PROP(CampusProps,_BatchColor);
    TRANSFER_SHADOW(o);
    UNITY_TRANSFER_FOG(o,o.pos);
    return o;
 }
 float3 SkyLobe(float h){
    float3 earth=lerp(float3(.067,.075,.068),float3(.172,.191,.159),saturate(1+h));
    float3 air=lerp(float3(.73,.801,.832),float3(.197,.364,.619),sqrt(saturate(h)));
    return lerp(earth,air,smoothstep(-.11,.12,h));
 }
 float3 DirectGloss(float3 N,float3 L,float3 V,float nl,float nv,float rough,float3 f0){
    float3 H=normalize(V+L);
    float nh=saturate(dot(N,H));
    float lh=saturate(dot(L,H));
    float a=rough*rough;
    float denom=nh*nh*(a*a-1)+1;
    float D=a*a/max(.0003,UNITY_PI*denom*denom);
    float k=(rough+1)*(rough+1)*.125;
    float vis=.25/max(.001,(nl*(1-k)+k)*(nv*(1-k)+k));
    float3 fres=f0+(1-f0)*pow(1-lh,5);
    return min(1.85,D*vis*fres*nl);
 }
 half4 frag(OutV i):SV_Target{
    float3 E=_WorldSpaceCameraPos-i.wp;
    float distanceM=max(.001,length(E));
    float3 V=E/distanceM;
    float3 L=normalize(_WorldSpaceLightPos0.xyz);
    float3 sun=_LightColor0.rgb;
    float shadow=SHADOW_ATTENUATION(i);
    float leafCoverage=1;
    float3 col;
    #if defined(CAMPUS_WATER)
        col=WaterColour(i.uv,i.wp,V,L,sun,distanceM,shadow,i.screenPos.xy/i.screenPos.w);
    #else
    float4 tex=tex2D(_MainTex,i.uv);
    if(_Cutoff>0){
        leafCoverage=saturate((tex.a-_Cutoff)/max(fwidth(tex.a),.04)+.5);
        clip(leafCoverage-.001);
    }
    float3 c=tex.rgb*i.col.rgb;
    float3 N=normalize(i.n);
    float2 siteUV=saturate(i.wp.xz/920+.5);
    float2 field=tex2D(_ShadeField,siteUV).rg;
    float contact=lerp(field.r,1,smoothstep(.32,2.15,i.wp.y));
    float area=lerp(field.g,1,smoothstep(.8,9.6,i.wp.y));
    float ao=contact*area;
    #if defined(CAMPUS_FOLIAGE)
        float up=saturate(N.y*.58+.5);
        float incidence=dot(N,L);
        float trans=saturate(dot(-V,L));
        float back=.27*saturate(-incidence)+.42*pow(trans,4);
        float3 fill=lerp(float3(.236,.281,.26),float3(.486,.557,.638),up);
        float4 leafVar=tex2D(_Weather,(i.wp.xz+i.wp.yy*float2(.27,.71))*.161);
        float3 autumn=lerp(float3(.816,.923,.989),float3(1.168,1.023,.823),leafVar.g);
        float pigment=lerp(.889,1.092,leafVar.b);
        c*=autumn*pigment;
        float core=smoothstep(.1,2.1,i.wp.y);
        if(_Style==21)c*=lerp(.942,1,smoothstep(.014,.206,i.wp.y));
        else if(_Style==35){
            float dry=smoothstep(-.087,.234,leafVar.a-.51+.132*(leafVar.b-.5));
            c*=lerp(float3(.852,.944,.776),float3(1.35,1.008,.711),dry);
            c*=.97+.165*i.uv.y;
        }
        else c*=.81+.11*core+.08*smoothstep(2,9,i.wp.y);
        float3 lighting=fill*ao+sun*(.048+shadow*(.174+.72*saturate(incidence)+back*float3(1.08,1.06,.58)));
        float3 H=normalize(V+L);
        lighting+=.207*shadow*sun*pow(saturate(abs(dot(N,H))),14)*leafVar.a;
        float3 foliage=c*lighting;
        float leafgray=dot(foliage,float3(.213,.715,.072));
        if(_Style==21||_Style==35){
            float winter=smoothstep(193,219,length(i.wp.xz-float2(-41.297,77.207)))*
                (1-smoothstep(233,244,length(i.wp.xz-float2(-41.297,77.207))))*smoothstep(113,139,i.wp.x);
            foliage*=lerp(float3(1.07,1,.981),float3(1.58,1.12,.948),winter);
        }
        col=lerp(foliage,leafgray.xxx,_Style==21?.165:.091);
        UNITY_BRANCH if(_CampusEvening>.5){
            col=BlueHour(col,c,i.wp,N,V,.024,ao);
        }
    #else
    if(dot(N,V)<0)N=-N;
    bool horiz=abs(N.y)>.65;
    float3 T=horiz?float3(1,0,0):normalize(float3(N.z,0,-N.x));
    T=normalize(T-dot(T,N)*N);
    float3 B=normalize(cross(N,T));
    float3 amb=lerp(float3(.204,.197,.174),float3(.421,.494,.611),saturate(N.y*.5+.5));
    #if defined(CAMPUS_GLASS)
        col=Glazing(i.uv,i.wp,N,V,T,B,L,sun,amb*ao+sun*saturate(dot(N,L))*shadow,c,distanceM,shadow);
    #else
        float2 p=horiz?i.wp.xz:float2(dot(T,i.wp),i.wp.y);
        if(_Style==17 && horiz)p=p.yx;
        float2 mapOrigin=p;
        if(_Style==19)p=lerp(p,i.uv*float2(1.31,1.76),step(.0001,dot(fwidth(i.uv),float2(1,1)))*.82);
        float4 d=tex2D(_Detail,p/max(.02,_Surface.x));
        float4 w=tex2D(_Weather,mapOrigin/22.73)-.5;
        float4 v=tex2D(_Weather,p/5.462+.133)-.5;
        float gain=2*d.b+.085*w.g+.056*w.a;
        float2 slope=(d.xy-.5)*2*_Surface.y;
        if(horiz)slope.y*=-sign(N.y);
        float rough=lerp(1-_Smooth,d.a,_Surface.w);
        float fineAO=1;
        float metal=_Metal;
        if(_Style==6 || _Style==7){
            float4 patch=tex2D(_Weather,i.wp.xz/49.41+.34)-.5;
            float health=saturate(.51+patch.r*.98+w.b*.73+v.g*.55);
            float3 tint=lerp(float3(1.16,.975,.681),float3(.596,.837,.81),health);
            c*=lerp(1,tint,_Style==6?1:.29);
            gain+=(_Style==6?.51:.18)*patch.a+.251*w.r+.237*v.g;
            float4 clump=tex2D(_Weather,p/1.31)-.5;
            float4 straw=tex2D(_Detail,p*.713+v.ra*.052);
            if(_Style==6) {
                float fading=smoothstep(.018,.36,.52*clump.g+.62*w.a+.53*v.a+.27*patch.g);
                float3 hay=float3(.248,.184,.079)*(.88+.23*straw.b);
                c=lerp(c,hay,fading*.69);
                gain+=clump.a*.14+(straw.b-.5)*.436;
                float4 turf=tex2D(_Detail,p*2.317+v.ra*.137);
                gain+=.84*(turf.b-.5);
                slope+=.61*(turf.rg-.5);
                c*=float3(.93,.895,.837);
            }
            if(_Style==6){
                // Drier grass along the teaching walk, cooler turf on the shaded bank.
                float radius=length(i.wp.xz-float2(-41.297,77.207));
                float winter=smoothstep(193,219,radius)*(1-smoothstep(233,244,radius))*smoothstep(113,139,i.wp.x);
                c=lerp(c,float3(.357,.292,.116)*(1+v.a*.21+patch.g*.27),winter*.61);
            }
        }else if(_Style==8){
            gain+=w.a*.29+w.r*.24+v.g*.246+v.b*.149;
            float grain=tex2D(_Detail,p*1.726+float2(.27,.219)).b-.5;
            float4 road=tex2D(_Weather,p/3.174+.319)-.5;
            float fracture=1-smoothstep(.002,.015+fwidth(road.r)*.47,abs(road.r+.13*v.b));
            float mottle=road.b*.22+road.g*.109;
            gain+=grain*.69+mottle-.078*fracture*smoothstep(.06,.24,v.r);
            rough+=v.a*.12+road.a*.072;
            c*=float3(.866,.859,.835);
            c+=float3(.006,.004,.001)*smoothstep(-.024,.23,w.r+v.g);
        }else if(_Style==9){
            float worn=tex2D(_Detail,p*1.213).b+v.a*.079;
            gain+=.252*v.r+.14*w.b;
            c*=.836-.244*(1-smoothstep(.15,.351,worn));
        }else if(_Style==10 || _Style==24){
            gain+=v.r*.136+w.a*.094;
            float4 stone=tex2D(_Weather,p*.981+float2(.03,.32))-.5;
            float4 flecks=tex2D(_Weather,p*2.082+stone.gb*.114)-.5;
            float patina=stone.r*.172+stone.a*.109+v.g*.108;
            gain+=patina+flecks.g*.112;
            if(horiz&&_Style==10) {
                float jointDust=0;
                #if defined(UNITY_INSTANCING_ENABLED)
                    float nearRim=.497-max(abs(i.uv.x),abs(i.uv.y));
                    jointDust=1-smoothstep(.006,.045+stone.a*.031,nearRim);
                #endif
                float pores=1-smoothstep(.211,.45,d.b+flecks.r*.067);
                float wear=smoothstep(.071,.36,stone.g*.53+flecks.b*.34+v.g*.35);
                gain+=stone.b*.167+flecks.r*.087-pores*.17-wear*.157-jointDust*(.069+.167*stone.b);
                c*=lerp(float3(.812,.823,.867),float3(.679,.655,.603),wear);
                rough+=.14*flecks.b+.097*stone.g+.048*jointDust;
            }
        }else if(_Style==11){
            gain*=lerp(.34,.956,smoothstep(13,94,distanceM));
        }else if(_Style==12){
            float moist=1-smoothstep(-.36,-.031,i.wp.y+w.g*.195);
            c*=lerp(1,float3(.56,.69,.55),moist);
            rough-=moist*.25;
        }else if(_Style==5){
            float moss=smoothstep(-.021,.16,w.r*.49+v.b*.53+d.b-.5);
            c*=lerp(float3(.84,.72,.68),float3(.86,1.13,.72),moss);
            gain+=.41*v.r+.29*w.a;
        }else if(_Style==13){
            float4 rain=tex2D(_Weather,p*float2(.56,.087)+w.rg*.09)-.5;
            float streak=smoothstep(.092,.389,rain.b+.281*w.r-.083*v.g);
            gain+=.099*w.a+.075*v.b+rain.g*.072-.087*streak;
            rough+=.106*rain.a;
        }else if(_Style==14){
            gain+=w.b*.061+v.g*.064;
            rough+=.077*v.a;
        }else if(_Style==15){
            float satin=tex2D(_Weather,p*float2(.26,6.92)).b-.5;
            gain+=v.a*.082+w.r*.098+satin*.114;rough+=w.b*.093+satin*.097;
        }else if(_Style==16 || _Style==18){
            gain+=v.g*.27+w.r*.19;
            if(_Style==18)c=lerp(c,float3(.017,.019,.022),.29);
        }else if(_Style==17 || _Style==19){
            gain+=.16*v.b+.132*w.g;
            if(_Style==19) {
                float4 fiber=tex2D(_Weather,p*float2(1.92,.361))-.5;
                gain+=.273*fiber.r+.224*fiber.g-.046;
                float chalk=smoothstep(.173,.31,dot(i.col.rgb,float3(.3,.53,.17)));
                gain*=lerp(1,1.31+.25*fiber.a,step(i.wp.y,1.38)*chalk);
                c=lerp(c,c*float3(.978,1.01,1.114),chalk);
            }
        }else if(_Style==29){
            // The original survey has a separate, unbounded ground apron around the site.
            float4 broad=tex2D(_Weather,p/168.57+w.gr*.053)-.5;
            float4 low=tex2D(_Weather,p/61.49+.13)-.5;
            float drying=smoothstep(-.29,.411,broad.r+.65*low.b+v.g*.24+low.r*.39);
            float3 sod=lerp(float3(.107,.174,.083),float3(.276,.276,.159),drying);
            sod*=.931+w.r*.28+low.g*.16+broad.b*.39;
            float road=step(-.305,i.wp.y);
            float stripe=1-smoothstep(.001,.014,abs(i.wp.y+.1706));
            float3 roadColor=lerp(float3(.096,.112,.123),float3(.473,.466,.398),stripe);
            c=lerp(sod,roadColor,road*(1-smoothstep(129,481,max(abs(p.x)-438,abs(p.y)-324))));
            gain+=w.r*.276+v.r*.11;
        }else if(_Style==34){
            // Frosted barrel roof. Analytic coverage of one seam per pitch filters
            // thin glazing supports at oblique and aerial viewing distances.
            float2 bay=i.uv;
            float2 footprint=clamp(fwidth(bay),.0003,1);
            float2 halfWidth=float2(.023,.022);
            float2 x=frac(bay+.5)-.5;
            float2 lo=x-.5*footprint;
            float2 hi=x+.5*footprint;
            float2 coverage=saturate((min(hi,halfWidth)-max(lo,-halfWidth))/footprint);
            float alias=smoothstep(.26,.68,max(footprint.x,footprint.y));
            coverage=lerp(coverage,halfWidth*2,alias);
            float seam=1-(1-coverage.x)*(1-coverage.y);
            float fire=Hash21(floor(bay)+.23)-.5;
            float2 edge=abs(x);
            float dust=(1-smoothstep(.017,.167+footprint.x,edge.x))*.11
                      +(1-smoothstep(.02,.084+footprint.y,edge.y))*.063;
            float4 run=tex2D(_Weather,bay*float2(2.38,.113)+.37)-.5;
            gain=1+w.b*.114+w.r*.053+v.a*.046;
            gain+=(fire*.106-dust+run.b*.115)*(1-alias);
            rough=.369+.09*w.b+.067*v.r+.067*fire*(1-alias)+.111*seam;
            c=lerp(c,float3(.135,.157,.179),seam);
            metal=lerp(.115,.472,seam);
            fineAO=1-.13*seam;
        }else if(_Style==32){
            // Soft feather shafts and a cool reflected colour close to the waterline.
            float crosswise=i.uv.x*21.0;
            float fuzz=(1-smoothstep(.084,.441,fwidth(crosswise)))*sin(crosswise*6.283185+2*i.uv.y);
            float wet=1-smoothstep(-.302,-.134,i.wp.y);
            c*=lerp(float3(.951,.985,1),float3(.675,.829,.862),wet);
            gain=1+fuzz*.017+v.r*.043;
            slope*=.24;
            rough=.68-wet*.184;
        }else if(_Style==27){
            // Keep the weave in world units so a wider shirt doesn't magnify the yarn.
            float2 weave=mapOrigin*float2(314,356);
            float2 lint=sin(weave*6.2831853)*(1-smoothstep(.15,.56,fwidth(weave)));
            slope+=lint*.051;
            float4 fibres=tex2D(_Weather,mapOrigin*float2(5.4,.76))-.5;
            gain+=dot(lint,float2(.034,.038))+fibres.a*.216+fibres.g*.15;
            rough=max(.738,rough);
        }else if(_Style==28){
            // Pressed grille, centre cap and intake slots on the powder-coated condenser.
            float2 uv=i.uv;
            float2 xy=(uv-float2(.371,.5))*float2(1.03,.783);
            float r=length(xy);
            float aa=clamp(fwidth(r),.0001,.047);
            float louvres=uv.y*26;
            float bars=uv.x*39;
            float horizontal=smoothstep(.09,.28,abs(frac(louvres)-.5));
            float vertical=smoothstep(.39,.484,abs(frac(bars)-.5));
            float detail=1-smoothstep(.21,.96,max(fwidth(louvres),fwidth(bars)));
            float ribs=lerp(.32,max(horizontal*.63,vertical*.75),detail);
            float fan=smoothstep(.068-aa,.068+aa,r)*(1-smoothstep(.316-aa,.316+aa,r));
            float lip=1-smoothstep(.006,.008+aa,abs(r-.328));
            float slit=smoothstep(.772,.79,uv.x)*smoothstep(.052,.065,.99-uv.x)
                      *smoothstep(.31,.321,.5-abs(uv.y-.353));
            gain*=lerp(1,.134+ribs,fan)*lerp(1,.32+ribs,slit);
            gain+=lip*.152;
            fineAO-=fan*.22;
            if(uv.x>.752&&uv.x<.951&&uv.y>.75&&uv.y<.864)c*=float3(.105,.291,.574);
        }else if(_Style==22 || _Style==39){
            gain=1+v.b*.028;
        }
        if(_Grid.x>.001){
            float2 pitch=max(.001,_Grid.xy);
            float2 q=p/pitch;
            if(_Style==26)q=i.uv*float2(8,7);
            if(_Style==25)q=i.uv*float2(8,12);
            float2 pixel=max(fwidth(q)*pitch,.00009);
            if(_Style==26 || _Style==24)q.x+=frac(floor(q.y)*.5);
            float2 fraction=frac(q);
            float2 distToEdge=min(fraction,1-fraction)*pitch;
            float2 aa=pixel*.59;
            float gap=_Grid.z;
            float2 fill=(1-smoothstep(gap*.47-aa,gap*.47+aa,distToEdge))*min(1,gap*1.84/pixel);
            float seam=max(fill.x,fill.y);
            float2 lip=(1-smoothstep(gap*.32,gap*1.17+aa,distToEdge))*(1-fill)*min(1,gap*1.92/pixel);
            slope+=lip*sign(fraction-.5)*_Grid.w;
            float grain=Hash21(floor(q))-.5;
            float keep=1-smoothstep(.27,1.05,max(pixel.x/pitch.x,pixel.y/pitch.y));
            gain+=grain*_Surface.z*keep;
            gain*=1-seam*(_Style==18||_Style==26?.196:.413);
            rough+=seam*.172;
            fineAO-=seam*.135;
            if(!horiz)gain-=.034*(.73+.31*v.b)*exp(-distToEdge.y*19)*keep;
        }
        if(!horiz && _Style!=15 && _Style!=22 && _Style!=39 && _Style!=32){
            float low=1-smoothstep(-.096,.866,i.wp.y+.176*v.g);
            gain-=low*(.151+.149*w.r+.161*v.g)+max(0,w.b+v.a*.61)*_Surface.z*.58;
        }
        N=normalize(N+T*slope.x+B*slope.y);
        float3 albedo=c*clamp(gain,.15,1.79);
        rough=clamp(rough,.136,.956);
        float nv=max(.009,saturate(dot(N,V))),nl=saturate(dot(N,L));
        float3 R=reflect(-V,N);
        float3 f0=lerp(.034,albedo,metal);
        float3 indirect=SkyLobe(R.y);
        #if defined(CAMPUS_METAL)
            // Polish keeps nearby buildings visible on a handrail, while brushed trim
            // returns a softer band of reflected lawn, sky and masonry.
            UNITY_BRANCH if(distanceM<138){
                float lod=clamp(.23+rough*8.9+smoothstep(8,100,distanceM)*1.93,.47,7.3);
                float3 scene=ProbeLight(i.wp,N,R,lod,indirect);
                float strength=(1-smoothstep(72,138,distanceM))*lerp(.93,.37,rough);
                indirect=lerp(indirect,scene*1.42,strength);
            }
        #endif
        float3 fres=f0+(max(1-rough,f0)-f0)*pow(1-nv,5);
        float3 spec=DirectGloss(N,L,V,nl,nv,rough,f0);
        float3 body=albedo*(1-.75*metal);
        float3 bounce=amb*ao*fineAO+sun*nl*shadow*lerp(.69,1,ao);
        if(_Style==19)bounce*=.89+.11*smoothstep(0,1,i.wp.y);
        col=body*bounce+(indirect*fres*(.886-.612*rough)*ao*fineAO+sun*shadow*spec);
        UNITY_BRANCH if(_CampusEvening>.5){
            col=BlueHour(col,albedo*(1-.476*metal),i.wp,N,V,1-rough,ao*fineAO);
            // Warm opal lanterns, wall-mounted reader and enamel letters.
            if(_Style==0 && i.wp.y>4.7 && abs(i.col.r-1)<.008 && abs(i.col.g-.886)<.009 && abs(i.col.b-.604)<.01)
                col+=float3(1.54,1.111,.615);
            if(_Style==33)col+=albedo*1.85;
            #if defined(CAMPUS_METAL)
                col+=indirect*fres*(.872-.616*rough)*ao*fineAO;
            #endif
        }
        #if defined(CAMPUS_METAL)
            // Polished cylindrical pulls reflect the tall jambs and bright
            // transom as long glints. Filter the streaks to their pixel footprint.
            if(metal>.89 && distanceM<26){
                float3 refl=normalize(mul((float3x3)unity_WorldToObject,R));
                float edge=abs(refl.x);
                float df=min(.28,fwidth(edge));
                float flash=1-smoothstep(.029,.073+df*.52,abs(edge-.838));
                float stripe=1-smoothstep(.011,.041+df*.51,abs(edge-.385));
                float ceiling=1-smoothstep(.015,.074+df*.5,abs(refl.y-.597));
                float band=(.59*flash+.283*stripe+.19*ceiling)*(.88+.12*refl.y);
                col=col*lerp(.49,1.13,abs(refl.z))+float3(.98,.971,.915)*band*
                    (1-smoothstep(12,26,distanceM))*saturate(1-df*2.73);
            }
        #endif
        #if defined(CAMPUS_INTERIOR)
            // Three strip fixtures in the service hall. Evaluate the broad diffuse
            // pools and polished tile reflections in the room's own coordinate system.
            float3 q=mul(unity_WorldToObject,float4(i.wp,1)).xyz;
            float3 light=0;
            float shine=0;
            float3 ray=mul((float3x3)unity_WorldToObject,reflect(-V,normalize(i.n)));
            UNITY_BRANCH if(_RoomLighting.w>0){
                // Long ceiling fixtures in the glazed entries and retail units.
                // Evaluate the luminous strips locally, even on an oblique door.
                float yLight=_RoomLighting.x;
                float3 hit=q+ray*max(0,yLight-q.y)/max(.025,ray.y);
                float3 diffuse=0;
                float3 tubeTint=lerp(float3(.94,.937,.892),float3(1,1,1),_CampusEvening);
                float glint=0;
                [unroll] for(int k=0;k<3;k++){
                    float row=_RoomLighting.y+k*_RoomLighting.z;
                    float3 d=float3(0,yLight-q.y,row-q.z);
                    float3 direction=normalize(mul((float3x3)unity_ObjectToWorld,d));
                    float incoming=saturate(.43+.57*dot(direction,N));
                    diffuse+=incoming*tubeTint/(1+.32*dot(d,d));
                    float err=abs(hit.z-row);
                    glint+=exp(-err*err*96);
                }
                float ceiling=saturate(-N.y);
                float3 tone=lerp(float3(1,.935,.82),float3(1,.978,.965),saturate(yLight-3.45));
                tone=lerp(tone,float3(1,1,1),_CampusEvening);
                float3 ambient=lerp(.31,.58,_CampusEvening)*tone;
                col+=albedo*(ambient+.73*diffuse+.146*ceiling)*fineAO*_RoomLighting.w;
                if(_Style==14 && N.y>.9)col+=tone*glint*saturate(ray.y*4)*.34*(1-rough);
            }else{
            float3 hit=q+ray*max(0,3.218-q.y)/max(.025,ray.y);
            [unroll] for(int j=-1;j<=1;j++){
                float3 lamp=float3(1.38*j,3.218,1.47);
                float3 d=lamp-q;
                float3 dir=normalize(mul((float3x3)unity_ObjectToWorld,d));
                float irr=saturate(.26+.74*dot(dir,N))*saturate(d.y*.72);
                light+=float3(1,.834,.647)*irr/(1+dot(d,d)*.316);
                float2 err=max(0,abs(hit.xz-lamp.xz)-float2(.51,.106));
                shine+=exp(-dot(err,err)*37);
            }
            // Match the lower light level at the counter in the evening. There
            // is a little warm spill on the wood, without lighting the whole wall.
            float3 inside=albedo*(float3(.229,.151,.087)+light*.62)*fineAO;
            col+=inside*lerp(1,float3(.468,.357,.392),_CampusEvening);
            if(_Style==14 && N.y>.9){
                float2 stool=float2(q.x-.203,q.z-1.784);
                stool.x-=clamp(round(stool.x/1.38),-1,1)*1.38;
                float2 foot=abs(stool)-.135;
                col*=1-.394*exp(-dot(foot,foot)*263)-.282*exp(-dot(stool,stool)*11);
                col*=1-.51*smoothstep(1.94,2.453,q.z);
                float strength=_MirrorStrength*(1-_CampusCapture);
                UNITY_BRANCH if(strength>.001){
                    float2 st=i.screenPos.xy/i.screenPos.w;
                    float3 reflected=tex2D(_Mirror,clamp(st+slope*.014,.002,.998)).rgb;
                    float fresnel=.108+.697*pow(1-nv,3);
                    col=lerp(col,reflected,saturate(strength*fresnel*(1-rough*.63)*fineAO));
                }
                col+=float3(.152,.122,.083)*shine*saturate(ray.y*5)*(1-rough);
            }
            }
        #endif
        if(_Style==37){
            // A second clear layer over the opaque cast resin, strongest at a
            // grazing angle. Small softboxes reflect across the curved white shell.
            float coat=.033+.306*pow(1-nv,4);
            float3 hi=reflect(-V,N);
            float lobe=pow(saturate(dot(hi,normalize(float3(-.52,.79,-.32)))),159);
            col+=coat*(.6+.8*albedo)*lerp(.36,.07,_CampusEvening)
                +float3(.714,.708,.621)*lobe*(1-.67*_CampusEvening);
        }
        if(_Style==38)col+=albedo*(.049+.739*_CampusEvening);
        if(_Style==30)col=albedo*1.93+col*.18;
        if(_Style==31){
            // Resolve the emitting diode cells only at close range.
            float2 diode=i.uv*float2(48,48);
            float crisp=1-smoothstep(.175,.493,max(fwidth(diode).x,fwidth(diode).y));
            float lamp=1-smoothstep(.234,.449,length(frac(diode)-.5));
            col=col*.11+albedo*(.865+.025*v.g)*lerp(1,lamp*2.384,crisp)*(.681+.319*nv);
        }
        if(_Style==22 || _Style==39)col=lerp(col,albedo,.22);
        if(_Style==39)col+=albedo*(.10+1.27*_CampusEvening);
        if(_Style==27)col+=albedo*(.056+.098*pow(1-nv,3))*ao*(1-.81*_CampusEvening);
    #endif
    #endif
    #endif
    float3 fogHue=lerp(unity_FogColor.rgb,EveningMist(i.wp.y),_CampusEvening);
    UNITY_APPLY_FOG_COLOR(i.fogCoord,col,float4(fogHue,1));
    // Fade only beyond the surveyed context. Preserve contrast over the campus even
    // in the top-down inspection view and make the far plane meet the sky smoothly.
    float2 excess=max(0,abs(i.wp.xz+float2(6,0))-float2(439,323));
    float outside=length(excess);
    float haze=smoothstep(3,516,outside)*smoothstep(14,248,distanceM);
    float3 hazeColor=lerp(float3(.397,.475,.481),float3(.63,.711,.804),smoothstep(162,662,outside));
    float3 subdued=lerp(col,dot(col,float3(.27,.62,.11)).xxx,smoothstep(0,214,outside)*.217);
    col=lerp(subdued,lerp(hazeColor,EveningMist(i.wp.y),_CampusEvening),haze);
    return half4(col,leafCoverage);
 }
 ENDCG
 }
 Pass {
 Tags { "LightMode"="ShadowCaster" }
 ZWrite On
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_shadowcaster
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _Cutoff;
 struct OutShadow { V2F_SHADOW_CASTER; float2 uv:TEXCOORD1; };
 OutShadow vert(appdata_full v) {
  UNITY_SETUP_INSTANCE_ID(v);
  OutShadow o;
  o.uv=v.texcoord.xy;
  TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
  return o;
 }
 float4 frag(OutShadow i) : SV_Target {
  clip(tex2D(_MainTex,i.uv).a-_Cutoff);
  SHADOW_CASTER_FRAGMENT(i)
 }
 ENDCG
 }
 }
}
