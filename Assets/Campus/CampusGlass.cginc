#ifndef CAMPUS_GLASS_INCLUDED
#define CAMPUS_GLASS_INCLUDED
UNITY_DECLARE_TEX2DARRAY(_Courts);
UNITY_DECLARE_TEX2DARRAY(_EveningCourts);
sampler2D _Places, _Points;
float4 _Points_TexelSize;
float4 _GlassFilm;    // linear tint
float _CampusWindowTone; // 0 white, 1 warm yellow
float4 _Glazing;      // reflection, blind density, curtains, roughness
float _UseProbes;
float _CampusCapture;

float3 LocalFace(float idx,float3 ray,float3 wp,float3 normal,float lod){
    float3 center=tex2Dlod(_Points,float4((idx+.5)*_Points_TexelSize.x,.5,0,0)).xyz;
    // Project against a plane parallel to this facade. A ray-length correction based on
    // elevation bends reflected columns at the lower edge of an otherwise flat door.
    float3 delta=wp-center;
    float separation=dot(delta,normal);
    float3 tangent=delta-normal*separation;
    float offset=sqrt(dot(tangent.xz,tangent.xz)+.001);
    float parallax=lerp(.79,.16,smoothstep(8,55,offset));
    float3 correction=(tangent*float3(parallax,.744,parallax)+normal*clamp(separation*.43,-17.,12.));
    float depth=34.+max(-separation-12.,0.)*.54;
    float3 r=ray*depth+correction*max(.05,dot(ray,normal));
    float3 m=abs(r);
    float2 uv;
    float face;
    if(m.y>max(m.x,m.z)){
        face=r.y>0?4:5;
        uv=float2(r.x,r.y>0?-r.z:r.z)/m.y;
    }else if(m.x>m.z) {
        face=r.x>0?1:3;
        uv=float2(r.x>0?-r.z:r.z,r.y)/m.x;
    }else{
        face=r.z>0?0:2;
        uv=float2(r.z>0?r.x:-r.x,r.y)/max(.001,m.z);
    }
    float3 address=float3(clamp(uv*.5+.5,.001,.999),idx*6+face);
    UNITY_BRANCH if(_CampusEvening>.5)return UNITY_SAMPLE_TEX2DARRAY_LOD(_EveningCourts,address,max(.01,lod-.77)).rgb;
    return UNITY_SAMPLE_TEX2DARRAY_LOD(_Courts,address,lod).rgb;
}
// Glass and brushed metal share the same corrected reflection directions. Blend
// neighbouring courtyards only where both probes have a valid line of sight.
float3 ProbeLight(float3 wp,float3 N,float3 R,float lod,float3 ambient){
    UNITY_BRANCH if(_CampusCapture<.5 && _UseProbes>.5){
        float2 site=(wp.xz+N.xz*17)*float2(1,-1)/840+.5;
        float3 keys=tex2Dlod(_Places,float4(site,0,0)).rgb;
        float2 ids=round(keys.rg*255);
        float3 seen=LocalFace(ids.x,R,wp,N,lod);
        UNITY_BRANCH if(keys.b>.002)seen=lerp(seen,LocalFace(ids.y,R,wp,N,lod),keys.b);
        return seen;
    }
    return ambient;
}
float3 Glazing(float2 uv,float3 wp,float3 N,float3 V,float3 T,float3 B,float3 L,float3 sun,
               float3 incident,float3 tint,float range,float shade){
    float2 grid=uv*float2(4,1),pane=frac(grid);
    float2 pd=max(fwidth(grid),.00001);
    float2 edge=min(pane,1-pane);
    float visible=1-smoothstep(.075,.33,max(pd.x,pd.y));
    float inset=lerp(1,smoothstep(.002,.014+pd.x*.62,edge.x)*smoothstep(.001,.008+pd.y*.62,edge.y),visible);
    float2 id=floor(grid)+float2(round(dot(N,wp)*.88)*3,0);
    // The seed is constant within each pane, including when viewed obliquely.
    float k=Hash21(id+float2(13.31,7.9));
    float2 planePos=abs(N.y)<.8?float2(dot(wp,T),wp.y):wp.xz;
    float4 stain=tex2D(_Weather,planePos/7.83)-.5;
    float4 fine=tex2D(_Weather,planePos/1.49)-.5;
    float nv=clamp(dot(V,N),.014,1);
    float2 bow=(pane-.5)*(.0026+.005*pow(saturate(abs(pane.x-.5)*2),5))+(k-.5)*float2(.004,.0028);
    bow=bow*visible+stain.ra*.003+fine.ga*.00073;
    float3 micro=normalize(N+bow.x*T+bow.y*B);
    float3 R=reflect(-V,micro);
    float3 seen=lerp(float3(.08,.108,.094),float3(.4,.58,.8),smoothstep(-.14,.21,R.y));
    float lod=.09+_Glazing.w*2.39+smoothstep(18,180,range)*2.27;
    seen=ProbeLight(wp,N,R,lod,seen);
    seen=lerp(seen,dot(seen,float3(.2126,.7152,.0722)).xxx,.16);
    #if defined(CAMPUS_CLEAR_DOOR)
    // The counter, walls, lamps and floor are modelled behind this glass.
    // Retain actual transmitted light; never add simulated curtains or windows.
    float edgeFilm = 1-smoothstep(0,.054,min(edge.x,edge.y));
    float3 layer = seen*lerp(float3(.698,.802,.892),_GlassFilm.rgb,.28)
                 *(.49+.49*pow(1-nv,4))*(1-stain.r*.033-edgeFilm*.16);
    layer+=float3(.019,.026,.028)+max(0,fine.g*stain.r)*.051;
    layer+=sun*shade*pow(saturate(dot(L,R)),670)*.32*(1-_CampusEvening);
    return layer;
    #else
    // Recessed reveals trace a short ray behind the insulated glass unit.
    float2 inside=pane-float2(dot(T,V),dot(B,V))*float2(.118,.055)/max(.3,nv);
    float2 roomEdge=min(inside,1.-inside);
    float reveal=smoothstep(.001,.042,min(roomEdge.x,roomEdge.y));
    float upper=smoothstep(.58,.86,inside.y);
    float room=.104+.125*k+.019*stain.g;
    float3 interior=lerp(float3(.021,.028,.034),room*_GlassFilm.rgb*(.61+upper*.51),reveal);
    float curtain=smoothstep(.75,.81,k)*smoothstep(.48,.65,inside.x);
    float blind=step(k,_Glazing.y)*smoothstep(.32+k*.82,.35+k*.82,inside.y);
    // Filter small folds before the slats reach sub-pixel size. Door families have
    // no curtains. Keep their handles and reflected paths unobstructed.
    float pleat=.5+.5*sin(inside.x*57+k*13)*(1-smoothstep(.016,.061,pd.x));
    float slat=.5+.5*cos(inside.y*149)*(1-smoothstep(.008,.035,pd.y));
    float shadeCloth=max(blind,curtain)*_Glazing.z;
    float3 linen=lerp(float3(.189,.211,.211),float3(.282,.247,.207),k);
    float fabric=lerp(.57+.42*pleat,.727+.19*slat,blind);
    interior=lerp(interior,linen*fabric,shadeCloth*.84);
    float rail=1-smoothstep(.008,.018+pd.y,abs(inside.y-.716));
    interior*=1-rail*.24*visible;
    float rim=1-smoothstep(0,.081,min(edge.x,edge.y));
    float4 run=tex2D(_Weather,planePos*float2(1.274,.196)+fine.xy*.062)-.5;
    float streak=smoothstep(.097,.405,run.r+.38*stain.g)*visible;
    float residue=max(0,stain.r*fine.b)*.098+.018*rim+.021*streak;
    seen*=1-.061*streak-.035*rim;
    float fres=.047+.89*pow(1-nv,4);
    float3 film=lerp(float3(.66,.803,.875),_GlassFilm.rgb,.32);
    float ref=_Glazing.x+.59*fres;
    float3 c=interior*(.46+incident*.22)*(.68+.32*tint)*(1-.16*rim)+seen*film*ref+residue*.28;
    c+=sun*shade*pow(saturate(dot(L,R)),670)*.46;
    UNITY_BRANCH if(_CampusEvening>.5) {
        float3 dark=BlueHour(c,tint*.164,wp,N,V,.836,.86);
        dark+=seen*film*(ref+.154)*.967;
        // Reconstruct a fixed centre on the window plane. A regular classroom
        // or dorm window has four panes per UV unit. For curtain walls use
        // a physical bay width instead, so large sheets light in small groups.
        float apartment=smoothstep(.29,.39,_Glazing.y);
        float regular=step(.82,_Glazing.z);
        float2 gx=ddx(grid),gy=ddy(grid),dest=.5-pane;
        dest.x+=regular*(1.5-floor(frac(uv.x)*4));
        float det=gx.x*gy.y-gy.x*gx.y;
        float2 shift=float2(dest.x*gy.y-dest.y*gy.x,dest.y*gx.x-dest.x*gx.y);
        float3 delta=(ddx(wp)*shift.x+ddy(wp)*shift.y)/(abs(det)>1e-11?det:1);
        float3 center=wp+delta;
        float2 roomId=floor(float2(dot(center,T)*lerp(.18,.247,regular),center.y*lerp(.261,.352,apartment))+.39);
        roomId+=float2(2.35,9.31)+round(dot(N,center)*.88)*3.31;
        // Separate hashes keep occupancy and intensity fixed across tone changes.
        float occupied=step(.53-.113*apartment,Hash21(roomId));
        float3 temp=lerp(float3(1,1,1),float3(1,.595,.192),_CampusWindowTone);
        float level=lerp(.74,1.43,Hash21(roomId+float2(17.3,5.61)));
        // Vary the wash from sill to ceiling. Through a recess, a narrow
        // ceiling strip comes into view from the street and disappears from
        // above. Use continuous coordinates behind the mullions.
        float2 ray=float2(dot(T,V),V.y)/max(.35,nv);
        float xRoom=planePos.x-ray.x*1.24;
        float yRoom=pane.y-ray.y*.54;
        float dx=abs(frac(xRoom*.331)-.5);
        float dy=abs(yRoom-1.073);
        float lamp=(1-smoothstep(.176,.197+pd.x*.29,dx))*(1-smoothstep(.015,.024+pd.y,dy));
        float wash=.39+.32*saturate(inside.y)+.256*upper;
        float detail=visible*(1-smoothstep(58,148,range));
        wash+=detail*(.092*cos(xRoom*2.08)*smoothstep(.14,.92,inside.y)+.71*lamp*(1-shadeCloth));
        float edgeShade=lerp(.26,1,reveal)*wash;
        float slatShade=lerp(1,.119+.623*fabric,shadeCloth);
        float glow=level*edgeShade*slatShade*(1-.57*rail*visible);
        float glass=1-smoothstep(.31,.69,abs(N.y));
        c=dark+temp*occupied*glass*glow*(.70+.30*nv);
        return lerp(float3(.009,.013,.017),c,inset);
    }
    return lerp(float3(.018,.023,.028)*incident,c,inset);
    #endif
}
#endif
