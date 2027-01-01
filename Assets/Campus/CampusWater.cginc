#ifndef CAMPUS_WATER_INCLUDED
#define CAMPUS_WATER_INCLUDED

sampler2D _Mirror;
float _MirrorStrength;
float _Pool;
float _CampusCapture;
float4 _Wake0,_Wake1,_Wake2;
// A pressure wave normal and a short trail in the local frame of each hull.
// No opaque decals are drawn over the shore reflection.
float3 Ripple(float2 p,float t,float4 source,float chop){
    float2 delta=p-source.xy;
    float d2=dot(delta,delta);
    UNITY_BRANCH if(d2>15.3 || dot(source.zw,source.zw)<.5)return 0;
    float2 axis=source.zw,side=float2(-axis.y,axis.x);
    float2 q=float2(dot(side,delta),dot(axis,delta));
    float2 s=q*float2(1,.72);
    float dst=max(length(s),.006);
    float damp=1-smoothstep(.37,2.55,dst);
    float wave=sin(19.7*dst-3.34*t+chop*1.3)+.31*sin(26*dst-3.88*t);
    float stern=smoothstep(.14,1.14,-q.y)*(1-smoothstep(1.81,3.6,-q.y));
    float along=abs(q.x)+.48*q.y;
    float flank=(1-smoothstep(.012,.51,abs(along-.21)))*stern;
    float2 bow=(side*s.x+axis*(s.y*.72))/dst;
    float2 trail=side*sign(q.x)+axis*.48;
    float2 slope=bow*wave*damp*.062 + trail*flank*sin(19*along-t*1.61+chop)*.069;
    float contact=1-smoothstep(.195,.409,length(q*float2(1,.51)));
    return float3(slope,contact);
}
float3 WaterColour(float2 uv,float3 wp,float3 V,float3 L,float3 sun,float range,float shade,float2 screenUV){
    float close=1-smoothstep(23,131,range);
    float t=_Time.y*lerp(1,.42,_Pool);
    float2 p=wp.xz;
    float4 a=tex2D(_Detail,p*.146+float2(.006,-.009)*t);
    float4 b=tex2D(_Detail,p.yx*.34+float2(-.016,.014)*t);
    float4 c=tex2D(_Detail,p*.682+float2(.014,-.031)*t);
    float2 gradient=(a.xy+a.zw-1)*.118+(b.xy+b.zw-1)*.071+(c.xy+c.zw-1)*.034*close;
    float contact=0;
    UNITY_BRANCH if(_Pool<.5 && range<65){
        float chop=b.z+c.y-1;
        float3 wake=Ripple(p,t,_Wake0,chop)+Ripple(p,t+.832,_Wake1,chop)+Ripple(p,t+2.711,_Wake2,chop);
        gradient+=wake.xy*(1-smoothstep(29,64,range));
        contact=wake.z;
    }
    gradient*=lerp(1,.65,_Pool);
    float3 N=normalize(float3(gradient.x,1,gradient.y));
    float3 R=reflect(-V,N);
    float ndv=saturate(dot(N,V));
    float fres=.047+.893*pow(1-ndv,4.6);
    float broad=tex2D(_Weather,p/34).r;
    float depth=smoothstep(.09,3.32,uv.x+(.35-broad)*.57);
    float3 bed=lerp(float3(.122,.179,.103),float3(.027,.105,.096),depth)*(.79+.33*broad);
    bed=lerp(bed,float3(.038,.138,.163),_Pool);
    float3 reflected=lerp(float3(.131,.204,.196),float3(.316,.498,.692),smoothstep(.03,.37,R.y));
    // The distortion footprint contracts in the grazing view at the waterline.
    UNITY_BRANCH if(_CampusEvening>.5){
        bed=bed*float3(.036,.057,.109)+LampLight(wp,N,V,.56)*bed*.49;
        reflected*=float3(.052,.096,.202);
        sun*=.017;
    }
    float2 st=screenUV+gradient*float2(.127,.188)*(.81+.49*close)*lerp(.66,1,smoothstep(.06,.42,V.y));
    float weight=_MirrorStrength*(1-_Pool)*(1-_CampusCapture);
    UNITY_BRANCH if(weight>.001){
        float3 image=tex2D(_Mirror,clamp(st,.002,.998)).rgb;
        float edgeFade=smoothstep(-.018,.024,min(min(st.x,st.y),min(1-st.x,1-st.y)));
        reflected=lerp(reflected,image,weight*edgeFade);
    }
    float3 col=lerp(bed*(.49+.49*shade),reflected*(.89+.1*broad),.117+fres*.777);
    col+=sun*shade*(.44*pow(saturate(dot(R,L)),508)+.081*pow(saturate(dot(R,L)),59));
    return col*(1-contact*.392);
}
#endif
