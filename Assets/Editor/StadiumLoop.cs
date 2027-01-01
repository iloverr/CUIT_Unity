using UnityEngine;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {
    static void PerimeterSection(GardenMesh g,Vector3 start,Vector3 end){
        const float h=.5f/Scale,top=2.13f;
        const int black=0x222524;
        float len=(end-start).magnitude;
        var dir=(end-start)/len;var side=Vector3.Cross(dir,Y);
        var mid=(start+end)*.5f;var axis=(end-start)*.5f;
        g.Oriented("perimeterBrick",0x944833,mid+Y*(h*.5f-.018f),axis+dir*.019f,Y*(h*.5f+.018f),side*.143f);
        g.Oriented("granite",0x865141,mid+Y*(h-.032f),axis,Y*.032f,side*.158f);
        foreach(float y in new[]{h+.18f,top-.346f})
            g.Oriented("paintedSteel",black,mid+Y*y,axis,Y*.025f,side*.022f);
        int n=CeilToInt(len/2.72f);
        for(int i=0;i<=n;i++){
            var p=start+dir*(len*i/n);
            g.Box("paintedSteel",black,p+Y*((h+top)*.5f),V(.077f,top-h,.077f));
            g.Box("iron",0x3d3937,p+Y*(top-.014f),V(.094f,.047f,.094f));
            if(i==n)break;
            int m=CeilToInt(len/n/.154f);
            for(int j=1;j<m;j++){
                var v=p+dir*(j*len/n/m);
                g.Box("paintedSteel",black,v+Y*((h+top-.119f)*.5f),V(.022f,top-h-.119f,.022f));
                g.Stem("paintedSteel",black,v+Y*(top-.12f),v+Y*(top-.009f),.04f,.001f,4);
            }
        }
    }
    sealed partial class SportsYard {
        // The two long surviving straights have ends at x=322 and x=461.
        // Extend their exact tangents to paved bends instead of capping the ends.
        void RingRoad(){
            var g=new GardenMesh();
            void Section(float length,System.Func<float,Vector2> at,System.Func<float,Vector2> normal,
                         float from,float to,bool lowStart=false,bool lowEnd=false,bool open=false){
                int n=CeilToInt(length/1.24f);
                float Level(float t)=>.043f*Min(lowStart?Clamp01(length*t/3):1,lowEnd?Clamp01(length*(1-t)/3):1);
                Vector3 Point(float t,float side,float dh=0){
                    var q=at(t)+normal(t)*side;
                    return P(q,Level(t)+dh);
                }
                for(int i=0;i<n;i++){
                    float a=i/(float)n,b=(i+1f)/n;
                    float u=Lerp(from,to,a),v=Lerp(from,to,b);
                    void Strip(string key,int tint,float x0,float x1,float y0,float y1,float h){
                        var p=Point(a,x0,h);var q=Point(b,y0,h);var r=Point(b,y1,h);var s=Point(a,x1,h);
                        if(Vector3.Cross(q-p,r-p).y<0)g.Quad(key,tint,s,r,q,p);else g.Quad(key,tint,p,q,r,s);
                    }
                    Strip("asphalt",0x565b60,-u,u,-v,v,0);
                    work.Strip(at(a),at(b),(u+v)*.5f,RoundToInt(Level((a+b)/2)*1000),.035f);
                    for(int sign=-1;sign<=1;sign+=2){
                        float w=u*sign,z=v*sign;
                        Strip("roadPaint",0xc0c7b9,w-.24f*sign,w-.17f*sign,z-.24f*sign,z-.17f*sign,.007f);
                        // A flush gutter at the equipment bay and at the guardhouse.
                        bool flush=open || at(a).x>455 && at(a).y>845 && at(a).y<851;
                        float h=flush?.039f:.087f;
                        g.Beam("kerb",flush?0x80827c:0xb9b7aa,Point(a+.002f/n,w+.058f*sign,h-.072f),
                               Point(b-.002f/n,z+.058f*sign,h-.072f),.142f,.144f);
                        if(i%12==6){
                            var p=Point((a+b)/2,(w+z)*.5f-sign*.455f,.01f);
                            var x=P(at(b))-P(at(a));x.Normalize();
                            var y=Vector3.Cross(x,Y);
                            g.Oriented("iron",0x343c3e,p,x*.37f,Y*.012f,y*.138f);
                            for(int j=-5;j<=5;j++)g.Oriented("alloy",0x707370,p+Y*.014f+x*(.061f*j),x*.011f,Y*.006f,y*.129f);
                        }
                    }
                }
            }
            void Line(float x,float z,float ex,float ez,float w,float end,bool lo=false,bool hi=false,bool flush=false){
                var a=Q(x,z);var b=Q(ex,ez);var d=(b-a).normalized;
                Section((b-a).magnitude,t=>Vector2.Lerp(a,b,t),t=>Q(-d.y,d.x),w,end,lo,hi,flush);
            }
            void Turn(float x,float z,float r,float start,float stop,float w,float end,bool flush=false){
                Vector2 Rad(float t){float a=Lerp(start,stop,t);return Q(Cos(a),Sin(a));}
                Section(r*Abs(stop-start),t=>Q(x,z)+r*Rad(t),Rad,w,end,false,false,flush);
            }
            Line(322,684,322,666,3,3,true);
            Turn(339,666,17,PI,1.5f*PI,3,3,true);
            Line(339,649,386,649,3,3,false,true,true);
            Line(322,839,322,846.26f,3,2.58f,true);
            Turn(337,846.26f,15,PI,.5f*PI,2.58f,2.15f);
            Line(337,861.26f,450,861.26f,2.15f,2.15f);
            Turn(450,850.26f,11,.5f*PI,0,2.15f,2.72f);
            Line(461,850.26f,461,839,2.72f,3.3f,false,true);
            // Restore a level pedestrian connection from the path to the unchanged booth.
            Pad(g,"slab",0xb3afa6,463.77f,846.64f,464.73f,848.86f,.057f);
            work.Rect(463.72f,846.64f,464.73f,848.86f,57);
            g.Place(Add("环场沥青路 · 转弯、低缘石与雨水篦",zone),"Athletics_Circuit",false);
        }

        void OutsideRail(bool refresh=false){
            var g=new GardenMesh();
            void Run(Vector2 a,Vector2 b){
                PerimeterSection(g,P(a),P(b));
                work.Strip(a,b,.323f);
            }
            const float rear=866.63f, car=512.74f;
            Run(Q(East,855),Q(East,rear));
            Run(Q(West,CourtEnd),Q(West,rear));Run(Q(West,rear),Q(car-2.29f,rear));
            Run(Q(car+2.29f,rear),Q(558.7f,rear));Run(Q(558.7f,rear),Q(558.7f,860));
            Run(Q(ReturnFenceX,WhiteZ),Q(ReturnFenceX,rear));
            if(refresh){g.Save("Athletics_Outer");return;}
            g.Place(Add("运动区与青教公寓 · 砖基尖顶外围栏",zone),"Athletics_Outer");
            var gate=new GardenMesh();
            Vector2 Point(float z)=>Q(Lerp(car,511,InverseLerp(rear,875,z)),z);
            // The car lane meets the existing footway at a raised crossing.
            for(int i=0;i<28;i++){
                float a=Lerp(850.3f,885.12f,i/28f),b=Lerp(850.3f,885.12f,(i+1f)/28);
                var p=Point(a);var q=Point(b);
                float h0=.059f*(1-InverseLerp(882.4f,885.12f,a)),h1=.059f*(1-InverseLerp(882.4f,885.12f,b));
                var d=X*2.28f;
                gate.Quad("asphalt",0x595d62,P(p,h0)-d,P(p,h0)+d,P(q,h1)+d,P(q,h1)-d);
                work.Strip(p,q,2.29f,(int)(1000*h0));
                for(int s=-1;s<=1;s+=2){
                    gate.Beam("roadPaint",0xe8e2cf,P(p,h0+.006f)+X*(s*2.037f),P(q,h1+.006f)+X*(s*2.037f),.073f,.009f);
                }
            }
            for(int s=-1;s<=1;s+=2){
                var foot=P(car+2.042f*s,rear);
                gate.Box("iron",0x484d50,foot+.126f*Y,V(.58f,.18f,.68f));
                gate.Box("paintedSteel",0xecac39,foot+.734f*Y,V(.439f,1.132f,.462f));
                gate.Box("iron",0x242d34,foot+1.28f*Y,V(.47f,.165f,.481f));
                gate.Box("enamel",0x222c32,foot+Y*.898f,V(.445f,.582f,.47f));
                gate.Box("led",0xe13924,foot+Y*1.074f-Z*.245f,V(.257f,.044f,.024f));
                work.Disc(car+s*2.042f,rear,.428f);
            }
            var o=P(car,rear,1.154f);
            gate.Box("enamel",0xf3f2e9,o,V(3.923f,.135f,.089f));
            for(int j=-4;j<=4;j++)gate.Box("paintedSteel",0xc82d28,o+X*(j*.437f),V(.193f,.138f,.098f));
            var post=P(car+2.033f,rear+1.53f);
            gate.Stem("alloy",0x69717b,post,post+Y*1.794f,.053f,.045f,10);
            gate.Box("iron",0x343e42,post+Y*1.665f,V(.353f,.37f,.43f));
            gate.Box("led",0x46987a,post+Y*1.671f-Z*.221f,V(.229f,.102f,.016f));
            work.Disc(car+2.033f,rear+1.53f,.29f);
            work.Rect(car-1.99f,rear-.22f,car+1.99f,rear+.22f);
            gate.Place(Add("青教公寓 · 车辆道闸与读卡器",zone),"Faculty_Barrier");
        }
    }
}
