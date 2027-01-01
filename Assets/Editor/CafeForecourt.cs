using UnityEngine;
using static UnityEngine.Mathf;

public static partial class CampusBuild {
    sealed partial class CafeCourt {
        static void Chair(GardenMesh g,Vector3 origin,Vector3 away){
            var across=Vector3.Cross(Y,away);
            Vector3 P(float x,float y,float z)=>origin+across*x+Y*y+away*z;
            g.Oriented(Steel,0x312f2e,P(0,.489f,0),across*.253f,Y*.018f,away*.214f);
            foreach(float s in new[]{-1f,1f}){
                foreach(float t in new[]{-1f,1f}){
                    var foot=P(.244f*s,.019f,.211f*t);
                    g.Stem(Steel,0x252225,foot,P(.2f*s,.484f,.152f*t),.014f,.018f,8);
                    g.Stem("epdm",0x141314,foot-Y*.018f,foot+.026f*Y,.016f,.014f,8,true);
                }
                g.Stem(Steel,0x252326,P(.214f*s,.467f,.153f),P(.231f*s,.759f,.196f),.017f,.017f);
                g.Stem(Steel,Ebony,P(-.209f,.352f,.171f*s),P(.209f,.352f,.171f*s),.009f,.009f);
            }
            Vector3 Back(float a,float v){
                float u=2*a-1;
                return P(u*(.248f+v*.038f),.652f+.233f*v-.022f*u*u,.259f-.083f*u*u+.061f*v);
            }
            g.Surface(Steel,0x2a2725,12,3,Back);
            for(int i=0;i<12;i++)g.Stem(Steel,0x2b2624,Back(i/12f,1),Back((i+1)/12f,1),.012f,.012f,6);
        }
        void Seating(){
            var g=new GardenMesh();
            void Set(float x,float z,float angle){
                var p=V(x,Grade,z);
                g.Stem(Steel,0x2f2b2b,p+Y*.757f,p+Y*.803f,.517f,.521f,28,true);
                g.Stem("enamel",0x3e3937,p+.802f*Y,p+.812f*Y,.519f,.515f,32,true);
                for(int i=0;i<4;i++){
                    var dir=Radial(i*PI*.5f+.397f);
                    g.Stem(Steel,0x282525,p+dir*.398f,p+dir*.294f+.761f*Y,.018f,.024f,8,true);
                    g.Stem(Steel,Ebony,p+dir*.356f+.28f*Y,p-dir*.356f+.28f*Y,.012f,.012f);
                }
                for(int i=0;i<3;i++){
                    var outwards=Radial(i*2*PI/3+angle+Rand(-.16f,.16f));
                    var loc=p+outwards*Rand(.761f,.924f);
                    Chair(g,loc,(outwards+.079f*Radial(angle)).normalized);
                    work.Disc(FaceX+loc.z,FaceZ+loc.x,.304f);
                }
                work.Disc(FaceX+z,FaceZ+x,.515f);
            }
            Set(-5.486f,-4.41f,.25f);Set(5.186f,-4.047f,1.969f);
            var o=V(8.034f,Grade,-5.21f);
            g.Box("granite",0x232123,o+.077f*Y,V(1.153f,.154f,1.114f));
            g.Stem("alloy",0x413a32,o+.15f*Y,o+.413f*Y,.124f,.084f,14,true);
            g.Stem("alloy",0x554940,o+.41f*Y,o+4.371f*Y,.041f,.041f,12,true);
            // Closed parasol with a twisted lower skirt, tension strap and short fly.
            Vector3 Pleat(float a,float v,bool hood){
                float y=hood?3.452f+.789f*v:.822f+3.273f*v;
                float b=2*PI*a+v*(hood?.016f:.297f);
                float wave=Pow(.5f+.5f*Cos(9*b),.418f);
                float r=hood?.123f+.361f*(1-v):.172f+.234f*Pow(Abs(v-.677f)*1.68f,1.43f);
                return o+Radial(a*2*PI)*(r*(.633f+wave*.415f))+Y*(y+.228f*(1-v)*(1-wave));
            }
            foreach(bool hood in new[]{false,true})
                g.Surface("chintz",hood?0xb5a38d:0xae9b7f,99,15,(a,v)=>Pleat(a,v,hood));
            g.Stem("chintz",0x8f795e,o+Y*2.94f,o+Y*3.05f,.196f,.191f,24,true);
            g.Stem(Steel,0x605448,o+4.217f*Y,o+4.342f*Y,.137f,.046f,14,true);
            work.Rect(FaceX+o.z-.55f,FaceZ+o.x-.56f,FaceX+o.z+.55f,FaceZ+o.x+.56f);
            foreach(float x in new[]{-7.637f,8.622f}){
                var b=V(x,Grade,-.625f);
                g.Box(Steel,0x89292c,b+.465f*Y,V(.438f,.917f,.403f));
                g.Box(Steel,0xb63d39,b+.95f*Y,V(.462f,.068f,.417f));
                g.Box("enamel",0x331b1e,b+Y*.755f-.21f*Z,V(.342f,.178f,.019f));
                work.Disc(FaceX+b.z,FaceZ+b.x,.282f);
            }
            g.Place(Add("黑色弯背椅 · 咖啡桌与收拢遮阳伞",front),"Cafe_Furniture");
        }
        void Planters(){
            var g=new GardenMesh();
            void Planter(float x,float z,float w,float d,float h,bool badge){
                int shell=badge?0xf9f7ef:0x302c29;
                var p=V(x,Grade,z);
                g.Box("granite",0x473f38,p+.043f*Y,V(w-.09f,.084f,d-.084f));
                foreach(float a in new[]{-1f,1f}){
                    g.Box("enamel",shell,p+V(0,.5f*h+.02f,a*(d*.5f-.021f)),V(w,h-.04f,.042f));
                    g.Box("enamel",shell,p+V(a*(w*.5f-.02f),.5f*h+.02f,0),V(.04f,h-.04f,d-.084f));
                }
                if(badge)Word(g,3,0x22456b,p+V(0,h*.483f,-d*.5f-.005f),1,"enamel");
                var basePoint=p+Y*(h-.098f);
                g.Box("mulch",0x51372a,basePoint,V(w-.083f,.059f,d-.079f));
                var greens=new[]{0x29603c,0x518561,0x28785b,0x346e47,0x4d7042,0x97553e,0x9b7049};
                int n=CeilToInt(w/.196f),m=CeilToInt(d/.213f);
                for(int i=0;i<n;i++)for(int j=0;j<m;j++){
                    var root=basePoint+X*((i+.5f+Rand(-.22f,.22f)-n*.5f)*(w-.103f)/n)
                                     +Z*((j+.5f+Rand(-.22f,.22f)-m*.5f)*(d-.074f)/m);
                    int tint=greens[rng.Next(0,rng.NextDouble()<.67?5:7)];
                    float tall=Rand(.124f,.257f),rot=Rand(-.6f,1.3f);
                    var branch=root+Y*tall*.735f;
                    g.Stem("evergreen",0x544931,root,branch,.006f,.003f,4);
                    for(int k=0;k<8;k++){
                        var f=Radial(k*2.431f+rot);
                        var u=Vector3.Cross(f,Y)*Rand(.029f,.057f);
                        var b=branch-Y*(k*.011f);
                        float arm=Rand(.092f,.217f),drop=Rand(.072f,.179f);
                        var mid=b+f*arm*.577f+Y*Rand(.082f,.143f);
                        var tip=mid+f*arm*.53f-Y*drop;
                        float lum=Rand(.89f,1.35f);
                        foreach(float s in new[]{1f,-1f}){
                            var q=mid+u*s-Y*.024f;
                            g.Triangle("evergreen",tint,b,mid,q,lum);
                            g.Triangle("evergreen",tint,mid,tip,q,lum*1.117f);
                        }
                        if(k%2==0)g.Triangle("evergreen",0x9bb58e,b,mid+.003f*Y,mid+u*.17f-.001f*Y);
                    }
                }
                work.Rect(FaceX+z-d*.5f,FaceZ+x-w*.5f,FaceX+z+d*.5f,FaceZ+x+w*.5f);
            }
            Planter(1.228f,-6.398f,3.076f,.955f,1.068f,true);
            Planter(7.755f,-2.203f,.932f,1.597f,.883f,false);
            g.Place(Add("校名花箱 · 彩叶与虎斑叶",front),"Cafe_Flowers");
        }
    }
}
