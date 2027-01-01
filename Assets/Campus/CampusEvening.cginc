#ifndef CAMPUS_EVENING_INCLUDED
#define CAMPUS_EVENING_INCLUDED
float _CampusEvening;
float4x4 _CampusDesk,_CampusLetters;
sampler2D _CampusLampField;
float3 LampLight(float3 wp,float3 N,float3 V,float gloss){
    float2 site=wp.xz/920+.5;
    float4 lamps=tex2D(_CampusLampField,saturate(site));
    float2 projected=lamps.ba*2-1;
    float3 L=normalize(float3(projected.x,max(.063,sqrt(saturate(1-dot(projected,projected)))-wp.y*.103),projected.y));
    float3 tint=lamps.r*float3(1,.604,.27)+lamps.g*float3(.85,.94,1);
    float level=1-smoothstep(2.9,9.16,wp.y);
    float sheen=pow(saturate(dot(N,normalize(L+V))),lerp(8,86,gloss));
    return tint*level*(.143+.794*saturate(dot(N,L))+gloss*sheen*.637);
}
// The four rows follow the same curved soffit. Keep the work local to the
// gallery and evaluate only the nearest batten and the adjacent two, rather
// than adding hundreds of overlapping realtime lights to the campus.
float4 _WenboArc, _WenboRow;
float _WenboHalf;
float3 WenboLight(float3 wp,float3 N,float3 V,float gloss){
    float2 arcPos=(wp.xz-_WenboArc.xy)*_WenboArc.z;
    float h=wp.y*_WenboArc.z;
    UNITY_BRANCH if(arcPos.x<242 || abs(arcPos.y)>155 || h>19.4 || h<-.1)return 0;
    float level=clamp(floor((h+.012)/_WenboRow.w),0,3);
    // The south end has a semicircular landing with three existing
    // recessed lights at a different height under the top soffit.
    float landing=0;
    UNITY_BRANCH if(arcPos.y< -126){
        float2 offset=arcPos-float2(260.954,-135.855);
        float front=-.70710678*(offset.x+offset.y);
        float side=.70710678*(offset.y-offset.x);
        float below=4.142+level*_WenboRow.w-step(2.5,level)*.36-h;
        float mask=smoothstep(-.46,.86,front)*(1-smoothstep(7.3,9.1,length(offset)));
        mask*=1-smoothstep(.19,.38,-below);
        [unroll] for(int j=-1;j<=1;j++){
            float df=(j==0?5.244:4.8)-front;
            df-=.77*clamp(df,-1.344,1.344);
            float ds=j*3.033-side;
            float3 toLamp=float3(-.70710678*(df+ds),below,.70710678*(ds-df));
            float d2=dot(toLamp,toLamp);
            float facing=saturate(dot(N,toLamp)*rsqrt(d2+.001));
            landing+=mask*(.255+1.43*facing)/(1+.227*d2);
        }
    }
    float r=length(arcPos);
    float across=_WenboArc.w-r;
    UNITY_BRANCH if(across< -4.1 || across>13)return landing;
    float interval=_WenboRow.x;
    float lane=atan2(-arcPos.y,arcPos.x)/interval+_WenboRow.y*.5;
    float edge=min(lane,_WenboRow.y-lane);
    UNITY_BRANCH if(edge< -2.2)return landing;
    float dh=_WenboRow.z+level*_WenboRow.w-h;
    float2 normal=arcPos/r;
    float2 axis=float2(normal.y,-normal.x);
    float window=1-smoothstep(2.77,3.69,-across);
    float outside=lerp(6.3,12.5,1-smoothstep(.44,2.39,h));
    float cover=window*(1-smoothstep(3.38,outside,across));
    cover*=1-smoothstep(.21,.52,-dh);
    float direct=0,reflected=0,ceiling=0;
    float spacing=_WenboArc.w*interval;
    [unroll] for(int k=-1;k<=1;k++){
        float index=floor(lane)+k;
        float valid=step(0,index)*step(index+.5,_WenboRow.y);
        float ds=(index+.5-lane)*spacing;
        // Integrate the near end of a long diffuser and soften the centre.
        float u=ds-.78*clamp(ds,-_WenboHalf,_WenboHalf);
        float2 plane=normal*(across-u*u*.00172)+axis*u;
        float3 toTube=float3(plane.x,dh,plane.y);
        float d2=dot(toTube,toTube);
        float3 incoming=toTube*rsqrt(d2+.0001);
        float facing=saturate(dot(incoming,N));
        float gain=valid/(1+.24*d2);
        direct+=gain*(.115+.89*facing)*(.75+.25*saturate(incoming.y));
        float3 halfway=normalize(incoming+V+1e-5);
        reflected+=gain*pow(saturate(dot(N,halfway)),36);
        float falloff=max(0,abs(ds)-_WenboHalf);
        ceiling+=valid*exp2(-.92*across*across-.89*falloff*falloff);
    }
    // Diffuse bounce under each roof and on the plaster, with a longer
    // low-intensity pool on the steps in front of the open ground storey.
    float bounce=.119*smoothstep(-1.1,.52,edge)*(1-smoothstep(3.8,6.15,across));
    float soffit=(.21+.65*ceiling)*saturate(-N.y)*smoothstep(-1.1,.15,edge);
    float strip=1.72*direct+.35*reflected*gloss+soffit+bounce;
    return .93*strip*cover+landing;
}
float3 BlueHour(float3 day,float3 color,float3 wp,float3 N,float3 V,float gloss,float shade){
    float3 sky=day*float3(.043,.069,.121);
    float3 pools=LampLight(wp,N,V,gloss)+WenboLight(wp,N,V,gloss);
    float3 desk=mul(_CampusDesk,float4(wp,1)).xyz;
    UNITY_BRANCH if(abs(desk.x)<10 && abs(desk.z+2)<6 && desk.y<4.4) {
        // Light from the open counter and access reader across the entry and the steps.
        float3 d=float3(0,2,-.42)-desk;
        float falloff=1-smoothstep(2,6,length(d));
        float3 spill=float3(.489,.363,.253)*falloff*(.347+.65*saturate(dot(N,normalize(d+1e-5))));
        float3 reader=desk-float3(-1.664,1.919,-.961);
        float blue=exp(-dot(reader,reader)*2.72);
        float2 panel=abs(desk.zy-float2(-2.567,1.914));
        float screen=(1-smoothstep(.028,.14,panel.x))*(1-smoothstep(1.31,1.48,panel.y))
                    *(1-smoothstep(1.23,1.34,abs(desk.x-3.048)));
        float stepLight=(1-smoothstep(2.27,3.78,abs(desk.x)))*(1-smoothstep(3.66,4.89,-desk.z))
                      *(1-smoothstep(.63,.84,desk.y));
        pools+=screen*float3(.491,.448,.405)+stepLight*float3(.194,.218,.183);
        pools+=spill+float3(.183,.526,1.351)*blue;
        float fascia=(1-smoothstep(6.77,7.12,abs(desk.x)))*(1-smoothstep(.156,.554,abs(desk.z+3.16)))
                     *smoothstep(3.145,3.214,desk.y)*(1-smoothstep(4.227,4.361,desk.y));
        pools+=fascia*float3(.379,.344,.305);
    }
    float3 mark=mul(_CampusLetters,float4(wp,1)).xyz;
    float box=max(abs(mark.z)*4.3,max(abs(mark.x)*.35,abs(mark.y-1)*.87));
    pools+=float3(.416,.409,.388)*(1-smoothstep(.968,1.426,box));
    return sky+color*pools*lerp(.57,1,saturate(shade));
}
float3 EveningMist(float y) {
    return lerp(float3(.036,.061,.09),float3(.11,.144,.188),smoothstep(-4,170,y));
}
#endif
