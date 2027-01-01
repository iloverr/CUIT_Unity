using UnityEngine;
using static UnityEngine.Mathf;

public static partial class CampusBuild {
    sealed partial class CafeCourt {
        // Embossed enamel badge made up of several layers on the shop front.
        static void Emblem(GardenMesh g,Vector3 p,float sc){
            Vector3 P(float x,float y,float z)=>p+V(x,y,z)*sc;
            void Oval(float x,float y,float z,float w,float h,int tone,bool border=false){
                if(border)Ellipse(g,"enamel",0x3b211d,P(x,y,z+.007f),(w+.027f)*sc,(h+.027f)*sc,.019f*sc,24,9);
                Ellipse(g,Sign,tone,P(x,y,z),w*sc,h*sc,.024f*sc,24,9);
            }
            void Stroke(float x,float y,float a,float b,float z,float r,int tone){
                g.Stem("enamel",tone,P(x,y,z),P(a,b,z),r*sc,r*sc,8,true);
            }
            Oval(.177f,-.331f,-.003f,.587f,.448f,0x991b28,true);
            Oval(.102f,-.387f,-.036f,.546f,.46f,White,true);
            Oval(.546f,-.291f,-.071f,.15f,.222f,White);
            Oval(-.368f,-.147f,-.068f,.242f,.123f,White);
            Oval(.119f,.282f,-.093f,.449f,.353f,White,true);
            for(int side=-1;side<=1;side+=2)Oval(.09f+side*.132f,.351f,-.13f,.051f,.083f,0x253f94);
            Oval(-.09f,.203f,-.134f,.065f,.044f,0xcb2b31);
            Oval(.164f,.27f,-.145f,.103f,.053f,0xe6a119);
            for(int j=0;j<12;j++){
                float a=j/6f-1,b=a+1/6f;
                Stroke(.114f+a*.163f,.103f+a*a*.064f,.114f+b*.163f,.103f+b*b*.064f,-.143f,.013f,Ebony);
            }
            Oval(.116f,.614f,-.123f,.174f,.041f,White,true);
            for(int i=-1;i<=1;i++){
                float x=.116f+.179f*i,y=.836f-.042f*Abs(i);
                Stroke(.116f+.119f*i,.618f,x,y,-.116f,.051f,Ebony);
                Stroke(.116f+.119f*i,.618f,x,y,-.145f,.039f,White);
                Oval(x,y,-.179f,.046f,.049f,White,true);
            }
            Stroke(-.555f,-.802f,-.595f,.18f,-.129f,.047f,Ebony);
            Stroke(-.555f,-.802f,-.595f,.18f,-.153f,.029f,0xffc660);
            g.Stem("enamel",0xffba37,P(-.596f,.111f,-.148f),P(-.618f,.538f,-.148f),.034f*sc,.136f*sc,12,true);
            for(int k=0;k<3;k++)Oval(-.619f,.55f+.109f*k,-.187f,.142f-.038f*k,.109f,White,true);
        }
        // All facial markings conform to the snowball. Flat decals otherwise
        // vanish into the sides of the shell as seen from the shop doorway.
        static void Face(GardenMesh g,Vector3 head){
            const float xrad=.515f,yrad=.443f,zrad=.469f;
            const int Iris=0x1e4599;
            Ellipse(g,Resin,White,head,xrad,yrad,zrad,52,34);
            Vector3 Mark(float x,float y,float lift=0){
                float z=zrad*Sqrt(Max(.01f,1-x*x/(xrad*xrad)-y*y/(yrad*yrad)));
                return head+V(x,y,-z-.005f-lift);
            }
            void Disk(float x,float y,float halfX,float halfY,int tint,float layer=0){
                g.Surface(Resin,tint,27,5,(s,t)=>{
                    float a=PI*s*2,r=.001f+t*.999f;
                    return Mark(x+halfX*r*Cos(a),y+halfY*r*Sin(a),layer+.003f*(1-r*r));
                });
            }
            foreach(float sign in new[]{-1f,1f}){
                float x=sign*.253f;
                Disk(x,.127f,.067f,.126f,Iris);
                Disk(x-.029f,.178f,.018f,.025f,White,.006f);
                Disk(x+.027f,.075f,.011f,.015f,White,.006f);
                Disk(.348f*sign,-.073f,.071f,.048f,0xe88886);
                for(int i=0;i<8;i++){
                    Vector3 Star(int l){
                        float a=PI*l/4,r=l%2==0?.049f:.018f;
                        return Mark(x+.014f+Cos(a)*r*.68f,.129f+Sin(a)*r,.009f);
                    }
                    g.Triangle(Resin,White,Mark(x+.014f,.129f,.01f),Star(i+1),Star(i));
                }
            }
            // Open mouth with two coloured surfaces sharing the curved smile.
            Vector3 Lip(float u,float v){
                float a=(u-.5f)*2;
                float h=Sqrt(1-.998f*a*a);
                float bottom=-.116f-.19f*h+.034f*a*a,top=-.116f+.042f*h+.034f*a*a;
                return Mark(a*.218f,Lerp(bottom,top,v),.007f);
            }
            g.Surface(Resin,0xb62230,31,9,(s,t)=>Lip(1-s,t));
            g.Surface(Resin,0xf06a72,28,5,(s,t)=>Lip(.9f-.8f*s,t*(.53f-.31f*Abs(s*2-1)))-Z*.0047f);
            var start=Mark(0,.059f,-.035f);
            var end=start+V(.031f,.112f,-.237f);
            var axis=(end-start).normalized;
            var right=Vector3.Cross(axis,Y).normalized;
            var high=Vector3.Cross(axis,right);
            g.Surface(Resin,0xf09a23,26,13,(s,t)=>{
                float a=s*2*PI;
                return Vector3.LerpUnclamped(start,end,t)+(.108f*(1-.836f*t)+.013f*Sin(t*PI))*(right*Cos(a)+high*Sin(a));
            });
            Ellipse(g,Resin,0xf09a23,end,.018f,.018f,.018f,10,7);
        }
        static void Crown(GardenMesh g,Vector3 top){
            g.Stem(Resin,0xeee6d6,top,top+.06f*Y,.158f,.166f,28,true);
            Vector3 Band(float a,float r){
                float ridge=Pow(Abs(Cos(a*2)),3.1f);
                return top+Radial(a)*(r+.033f*ridge)+Y*(.151f+.114f*ridge);
            }
            foreach(float r in new[]{.199f,.177f})
                g.Surface(Resin,White,52,7,(u,v)=>Vector3.LerpUnclamped(top+Radial(2*PI*u)*(r-.052f),Band(2*PI*u,r),v));
            g.Surface(Resin,White,52,1,(u,v)=>Band(2*PI*u,.199f-.022f*v));
            for(int i=0;i<4;i++)Ellipse(g,Resin,White,Band(PI*i*.5f,.188f),.043f,.043f,.043f,14,10);
        }
        static void Heart(GardenMesh g,Vector3 o){
            // Closed, rounded red shell. A narrow, softly curved crease divides the lobes.
            g.Surface(Resin,0xd80726,72,27,(s,v)=>{
                float a=2*PI*s,b=(v-.5f)*(PI-.001f);
                float x=Sin(a),side=Cos(b);
                float y=13*Cos(a)-5*Cos(2*a)-2*Cos(3*a)-Cos(4*a);
                return o+V(.362f*side*x*x*x,.0218f*side*(y+2.13f),-.207f*Sin(b));
            });
        }
        void Figure(){
            var g=new GardenMesh();
            var o=V(-1.38f,Grade,-6.36f);
            void Base(float y,float h,float r1,float r2,int tint){
                g.Stem(Resin,tint,o+Y*y,o+Y*(y+h),r1,r2,60,true);
            }
            Base(0,.051f,.763f,.758f,0x94121f);
            Base(.042f,.067f,.759f,.715f,0xc51929);
            Base(.093f,.517f,.703f,.704f,0xb81828);
            Base(.566f,.045f,.703f,.753f,0xa01524);
            Base(.611f,.069f,.755f,.74f,0xd12131);
            Base(.68f,.013f,.736f,.708f,0xc52a34);
            // Follow the plinth with the lettering instead of a rectangular plate.
            CurvedName(g,o);
            Ellipse(g,Resin,White,o+1.272f*Y,.631f,.627f,.629f,42,28);
            g.Surface(Resin,0xc91428,46,16,(u,v)=>{
                float a=LerpUnclamped(-PI-.43f,.43f,u),h=1-v;
                float r=.411f+h*.307f+.036f*Sin(a*11+.318f)*h;
                return o+Radial(a)*r+Y*(.954f+.877f*v+.071f*Sin(a*5)*h);
            });
            Ellipse(g,Resin,Red,o+Y*1.765f,.522f,.119f,.517f,36,12);
            var head=o+Y*2.128f;
            Face(g,head);
            Crown(g,head+.402f*Y);
            Heart(g,o+V(0,1.582f,-.598f));
            for(int s=-1;s<=1;s+=2){
                var a=o+V(s*.467f,1.632f,-.161f);
                var b=o+V(s*.572f,1.381f,-.571f);
                var c=o+V(s*.256f,1.536f,-.724f);
                g.Surface(Resin,White,20,18,(u,v)=>{
                    var tangent=Vector3.LerpUnclamped(b-a,c-b,v).normalized;
                    var up=Vector3.Cross(Y,tangent).normalized;
                    var rot=Vector3.Cross(tangent,up);
                    var q=a*(1-v)*(1-v)+b*(2*v*(1-v))+c*v*v;
                    return q+(.138f+.013f*v)*(up*Cos(u*2*PI)+rot*Sin(u*2*PI));
                });
                Ellipse(g,Resin,White,c,.153f,.151f,.144f,22,13);
            }
            g.Place(Add("抱心雪王 · 树脂雕塑与红色圆台",front),"Cafe_Figure");
            work.Disc(FaceX+o.z,FaceZ+o.x,.802f);
        }
        static void CurvedName(GardenMesh g,Vector3 o){
            ImportWord(g,4,White,o,0,1,"ShopLetters.bytes","enamel",p=>{
                float a=p.x/.716f,r=.709f-p.z;
                return V(Sin(a)*r,.231f+p.y,-Cos(a)*r);
            });
        }
    }
}
