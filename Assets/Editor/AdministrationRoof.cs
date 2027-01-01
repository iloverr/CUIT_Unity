using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {
    sealed partial class CampusRevision {

        static float Roll(float low,float high,float x){
            float t=Clamp01((x-low)/(high-low));
            return t*t*(3-2*t);
        }
        // The entire roof, including the return behind the courtyard, shares
        // one height function. Only the outer lip of the northern wing dips low.
        static float RoofLevel(float x,float z){
            float east=Roll(605,633,x);
            float north=1-Roll(371.5f,388.3f,z);
            float slope=3.55f*(1-Roll(337,367.5f,z));
            float turn=4.39f+.34f*Roll(351,379,z)+2.8f*Roll(642.8f,660,x);
            return 19.16f-Lerp(slope,turn,east)*north+.32f*Roll(608,655,x)*Roll(388,426,z);
        }
        static Vector2 Cubic2(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float u){
            float r=1-u;
            return a*(r*r*r)+b*(3*r*r*u)+c*(3*r*u*u)+d*(u*u*u);
        }
        void Administration(){
            var t=Frame("文枢楼 · 连续卷曲屋面与天井",622,382);
            const float depth=.802f;
            // Replace the original independent eaves, preserving the curtain walls,
            // the vent louvers, the colonnades and each column's surveyed footprint.
            w.Change(12,(s,p,c)=>p.y<18.045f && c!=0x738085 && c!=0x6c7a7f && s!=12 && !(c==0xbab7a6 && p.x>605 && p.y<=4.51f && p.z>372.2f && p.z<372.61f) && !(s==3 && c==0xafc6cc && p.y<4.9f && p.x>604.2f && p.z>371.9f && p.z<394.1f),p=>{
                p.y=Min(p.y,RoofLevel(p.x,p.z)-depth+.054f);return p;
            });
            w.Change(13,(s,p,c)=>s!=0||c==0xafc6cc,p=>{
                if(p.y>11.8f&&p.x>621.9f&&(p.z>365||p.x>645.5f))
                    p.y=RoofLevel(p.x,p.z)-depth+.042f;
                return p;
            });
            w.Change(14,(s,p,c)=>p.y<17.93f,p=>{
                if(p.y>18.4f)p.y=RoofLevel(p.x,p.z)-depth+.045f;
                return p;
            });
            var g=new GardenMesh();
            Vector3 P(Vector2 pos)=>V(pos.x-622,RoofLevel(pos.x,pos.y),382-pos.y);
            // Scan each half from the west wall to the point of the cantilever.
            // The four Bezier curves are tangent at the back of the open court.
            // End faces follow the same samples as the upper and lower surfaces.
            const float west=583.82f,throat=604.9f,east=659.96f,mid=382.83f;
            void Edge(Vector3 a,Vector3 b){
                if((b-a).sqrMagnitude<.000001f)return;
                var low=Y*depth;
                g.Quad("renderCoat",white,a,a-low,b-low,b);
                g.Quad("renderCoat",white,b,b-low,a-low,a);
                g.Beam("alloy",0xc9c8bf,a+Y*.018f,b+Y*.018f,.124f,.075f);
                g.Beam("enamel",0xe5e4dc,a-low,b-low,.078f,.073f);
            }
            foreach(bool north in new[]{true,false}){
                float rim=north?337.5f:427.5f;
                var start=new Vector2(throat,mid);
                var hook=north?new Vector2(622.1f,376.75f):new Vector2(619.42f,388.17f);
                var tip=new Vector2(east,rim);
                Vector2 Bore(float u)=>north?
                    Cubic2(start,new(604.9f,372.18f),new(615.2f,372.52f),hook,u):
                    Cubic2(start,new(604.9f,393.1f),new(617.4f,395.31f),hook,u);
                Vector2 Lip(float u)=>north?
                    Cubic2(hook,new(644.83f,375.14f),new(658.66f,358.32f),tip,u):
                    Cubic2(hook,new(641.39f,388.25f),new(658.26f,404.69f),tip,u);
                void Zone(Func<float,Vector2> inner,int steps,bool outside,bool rounded=false){
                    Vector2 Outer(float u){
                        float x=inner(u).x;
                        float r=Clamp(3.15f-(x-west),0,3.15f);
                        float turn=rounded?3.15f-Sqrt(Max(0,3.15f*3.15f-r*r)):0;
                        return new Vector2(x,rim+(north?turn:-turn));
                    }
                    Vector3 Face(float u,float v)=>P(Vector2.LerpUnclamped(Outer(u),inner(u),north?v:1-v));
                    g.Surface("flatRoof",0x48464d,steps,58,Face);
                    g.Surface("renderCoat",0xeae9e1,steps,58,(u,v)=>Face(u,1-v)-Y*depth);
                    for(int i=0;i<steps;i++){
                        float a=(float)i/steps,b=(i+1f)/steps;
                        Edge(P(Outer(a)),P(Outer(b)));
                        if(outside)Edge(P(inner(b)),P(inner(a)));
                    }
                    if(!rounded)return;
                    for(int i=0;i<58;i++)Edge(Face(0,i/58f),Face(0,(i+1)/58f));
                }
                Zone(u=>new Vector2(LerpUnclamped(west,throat,u),mid),58,false,true);
                Zone(Bore,52,true);
                Zone(Lip,92,true);
            }
            g.Place(t,"Admin_Spiral");
            CourtGarden(Add("架空二层 · 东阶与下层花园",t));
        }
        void CourtGarden(Transform t){
            // Retain the side gallery and the plaza planting outside the stair.
            w.Change(15,(s,p,c)=>p.x>677 || p.z<372.24f && p.x<645.28f && (s==4||c==0x6c7a7f||c==0xffffff||p.z<361));
            var g=new GardenMesh();
            Vector3 P(float x,float y,float z)=>V(x-622,y,382-z);
            void Box(string key,int tint,float x0,float x1,float z0,float z1,float lo,float hi){
                g.Box(key,tint,P((x0+x1)/2,(lo+hi)/2,(z0+z1)/2),V(x1-x0,hi-lo,z1-z0));
            }
            for(int j=0;j<40;j++){
                float a=372.25f+j*.5375f,b=a+.5375f;
                Vector3 R(float z)=>P(CampusWalk.CourtEdge(z),.092f,z);
                g.Quad("lawn",0x849e54,P(604.35f,.092f,a),R(a),R(b),P(604.35f,.092f,b));
                g.Quad("slab",0xbcb9b0,R(a),P(651,.092f,a),P(651,.092f,b),R(b));
            }
            w.Rect(605.6f,373.8f,650.66f,392,92);
            w.Rect(623.75f,392,650.66f,393.75f,92);
            w.Rect(636,393.3f,650.66f,399,0);
            for(int j=0;j<2;j++){
                float x=j==0?610:618,z=j==0?377:389;
                var basePt=P(x,.09f,z);
                g.Stem("bark",0x604637,basePt,basePt+Y*2.72f,.138f,.085f,14);
                for(int i=0;i<24;i++){
                    float a=i*PI/12;
                    var pt=basePt+V(2.44f*Cos(a),0,1.44f*Sin(a));
                    Plant(t,pt.x,pt.z,1.04f,.51f+.21f*Sin(3*a),.89f,i%4==0?2:1,.084f);
                    if(i%6!=0)continue;
                    var crown=Vector3.Lerp(basePt,pt,.54f)+Y*(2.92f+.46f*Cos(a));
                    g.Stem("bark",0x68513e,basePt+Y*1.48f,crown,.075f,.042f,9);
                    Plant(t,crown.x,crown.z,2.91f,2.98f,2.91f,j,crown.y-.45f);
                }
                w.Rect(x-2.8f,z-1.94f,x+2.8f,z+1.94f);
            }
            void Deck(float a,float b,float c,float d,int nx,int nz){
                Box("renderCoat",0xe0dbd1,a,b,c,d,3.88f,4.25f);
                float dx=(b-a)/nx,dz=(d-c)/nz;
                for(int i=0;i<nx;i++)for(int j=0;j<nz;j++)
                    g.Box("slab",j%8==3&&i%8==3?0xb0afaa:0xe3e0d6,P(a+(i+.5f)*dx,4.28f,c+(j+.5f)*dz),
                          V(dx-.007f,.08f,dz-.007f),F(.94f,1.02f));
            }
            // Parametric slab. Each paving joint, fascia and rail samples the same two curves.
            Vector3 EdgePt(float x,float z,float y){
                float ax=Clamp01((632.6f-x)/8.85f);
                float az=Clamp01((z-384)/9.75f);
                return P(x+ax*(CampusWalk.CourtEdge(z)-623.75f),y,z+az*(CampusWalk.CourtSide(x)-393.75f));
            }
            const int nx=48,nz=40;
            Vector3 Grid(float i,float j,float h)=>EdgePt(623.75f+27.25f*i/nx,372.25f+21.5f*j/nz,h);
            for(int i=0;i<nx;i++)for(int j=0;j<nz;j++){
                Vector3 A(float u,float v)=>Grid(i+u,j+v,4.32f);
                var a=A(0,0); var b=A(1,0);var c=A(1,1);var d=A(0,1);
                g.Quad("joint",0x88857e,a-Y*.012f,b-Y*.012f,c-Y*.012f,d-Y*.012f);
                g.Quad("renderCoat",white,d-Y*.44f,c-Y*.44f,b-Y*.44f,a-Y*.44f);
                g.Quad("slab",i%11==6&&j%10==4?0xb2b3ae:0xe3e0d6,A(.006f,.006f),A(.994f,.006f),
                       A(.994f,.994f),A(.006f,.994f),F(.94f,1.02f));
                void Face(Vector3 p,Vector3 q){
                    g.Quad("renderCoat",white,p,p-.44f*Y,q-.44f*Y,q);
                    g.Beam("granite",stone,p-.035f*Y,q-.035f*Y,.085f,.074f);
                }
                if(i==0)Face(d,a);
                if(j==nz-1)Face(c,d);
                if(j==0)Face(a,b);
                if(i==nx-1)Face(b,c);
            }
            Deck(645.2f,651,367.5f,372.25f,7,6);
            foreach(float x in new[]{630.15f,636.6f,642f,650.25f}){
                float finish=CampusWalk.CourtSide(x);
                Box("renderCoat",0xd5cfc5,x-.235f,x+.235f,372.28f,finish-.32f,3.51f,3.89f);
                foreach(float z in new[]{373.12f,finish-.92f}){
                    g.Stem("renderCoat",0xd9d5cd,P(x,0,z),P(x,3.88f,z),.347f,.347f,24);
                    g.Stem("granite",0x96928a,P(x,0,z),P(x,.32f,z),.394f,.394f,24);
                    w.Rect(x-.55f,z-.55f,x+.55f,z+.55f);
                }
            }
            void Rail(Vector3 a,Vector3 b){
                int n=CeilToInt((a-b).magnitude/1.55f);
                foreach(float h in new[]{.21f,.57f,1.1f})g.Beam("alloy",0x586066,a+Y*h,b+Y*h,.061f,.055f);
                for(int i=0;i<=n;i++){
                    var p=Vector3.Lerp(a,b,i/(float)n);
                    g.Stem("paintedSteel",0x424b50,p,p+Y*1.1f,.038f,.038f,8);
                }
            }
            void CurveRail(int count,Func<float,Vector3> at){
                for(int j=0;j<=count;j++){
                    var p=at(j/(float)count);
                    if(j%2==0)g.Stem("paintedSteel",0x424b50,p,p+Y*1.1f,.038f,.038f,8);
                    if(j==0)continue;
                    var q=at((j-1f)/count);
                    foreach(float h in new[]{.21f,.57f,1.1f})g.Beam("alloy",0x586066,p+Y*h,q+Y*h,.061f,.055f);
                }
            }
            CurveRail(nz,f=>Grid(0,nz*f,4.32f)+X*.135f);
            // Turn the guard rail back to the two jamb-side columns; leave an open approach.
            CurveRail(4,f=>Grid(4*f,nz,4.32f)+Z*.135f);
            CurveRail(nx-13,f=>Grid(13+(nx-13)*f,nz,4.32f)+Z*.135f);
            Deck(626.02f,631.14f,393.75f,395.65f,9,3);
            Rail(P(631.13f,4.32f,393.615f),P(631.13f,4.32f,394.54f));
            CourtEntrance();
            Rail(P(623.885f,4.32f,372.25f),P(640,4.32f,372.43f));
            Rail(P(645.38f,4.32f,367.68f),P(645.38f,4.32f,372.25f));
            Rail(P(645.38f,4.32f,367.68f),P(651,4.32f,367.68f));
            const float left=367.5f,right=393.75f,mid=(left+right)/2;
            w.Rect(650.8f,left-.38f,674,right+.38f);
            float cursor=674;
            for(int i=1;i<=27;i++){
                float h=.16f*i;
                float next=cursor-(i%9==0?7f/3:.66666667f);
                if(i==27)next=651;
                Box("granite",0x908a81,next,cursor,left,right,-.04f,h-.055f);
                Box("slab",0xc2bcb0,next,cursor+.018f,left,right,h-.055f,h);
                Box("granite",0x78766d,cursor-.084f,cursor-.046f,left,right,h,h+.005f);
                w.Rect(next-.02f,left+.16f,cursor+.02f,right-.16f,i*160);
                foreach(float z in new[]{left-.19f,right+.19f}){
                    Box("ashlar",0xd0cbbf,next,cursor,z-.19f,z+.19f,0,h+.38f);
                    Box("slab",0xe6e0d5,next,cursor,z-.23f,z+.23f,h+.38f,h+.46f);
                }
                if(i%9==0){
                    float x=(next+cursor)/2;
                    var pt=P(x,h,mid);
                    g.Stem("granite",0x9c6249,pt,pt+Y*.68f,.65f,.91f,16,true);
                    g.Stem("gardenSoil",0x574139,pt+Y*.67f,pt+Y*.704f,.84f,.84f,16,true);
                    Plant(t,pt.x,pt.z,1.31f,1.64f,1.32f,0,h+.68f);
                    w.Rect(x-.99f,mid-.98f,x+.99f,mid+.98f);
                }
                cursor=next;
            }
            g.Place(t,"Admin_Atrium");
        }
    }
}
