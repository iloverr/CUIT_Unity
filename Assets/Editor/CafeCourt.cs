using System;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {
    // West-facing frontage. Local right is south, -Z towards the forecourt.
    sealed partial class CafeCourt {
        const float FaceX=861.27f, FaceZ=711.81f, Grade=.124f;
        const int White=0xfff9ef, Ebony=0x262629, Red=0xc51a29, Silver=0xbababa;
        const string Resin="resin", Sign="shopSign", Steel="paintedSteel";
        readonly SurveyRepairs work;
        readonly Transform front;
        readonly System.Random rng=new System.Random(41227);
        float Rand(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
        public CafeCourt(SurveyRepairs repair){
            work=repair;
            front=LocalFrame("天润楼 · 茶饮店与咖啡外摆",work.site,FaceX,FaceZ,90);
        }
        // A signed diameter would invert one component of the normal; always
        // use positive radii. Set the winding so the front faces local -Z.
        static void Ellipse(GardenMesh g,string key,int tint,Vector3 o,float rx,float ry,float rz,int n=24,int m=14){
            g.Surface(key,tint,n,m,(u,v)=>{
                float a=u*2*PI,b=(v-.5f)*(PI-.001f);
                return o+V(rx*Cos(a)*Cos(b),ry*Sin(b),-rz*Sin(a)*Cos(b));
            });
        }
        static void Word(GardenMesh g,int id,int tint,Vector3 p,float scale=1,string finish=Sign)=>
            ImportWord(g,id,tint,p,0,scale,"ShopLetters.bytes",finish);
        void OutdoorPaving(){
            var floor=new GardenMesh();
            const float s=.373f;
            floor.Box("granite",0x635c51,V(0,Grade-.034f,-3.85f),V(s*48,.032f,7.934f));
            for(int i=-24;i<24;i++)for(int j=0;j<21;j++){
                var p=V(s*(i+.5f),Grade,-s*(j+.5f));
                var x=X*(s*.493f);var z=Z*(s*.493f);
                bool band=i==0||j==10||i==-23||i==22||j==20;
                floor.Stone("coffeeStone",band?0x89979a:0xcebb97,p-x+z,p+x+z,p+x-z,p-x-z,Y,.023f,.0027f,Rand(.918f,1.048f));
            }
            floor.Place(Add("米黄色方砖 · 青灰分隔带",front),"Cafe_Paving",false);
            work.Rect(FaceX-7.94f,FaceZ-9.01f,FaceX+.027f,FaceZ+9.01f,RoundToInt(Grade*1000));
            work.Rect(FaceX-.33f,FaceZ-8.28f,FaceX+.89f,FaceZ+8.31f);
        }
        void Valance(GardenMesh g,float left,float right,int main,int shade){
            int scallops=RoundToInt((right-left)/.547f);
            float z=-2.089f;
            Vector3 S(float u,float v){
                float fold=Sin(u*PI*scallops);
                return V(Lerp(left,right,u),Lerp(3.617f,3.048f,v)-.047f*Sin(v*PI)-.023f*fold*fold,
                          Lerp(-.492f,z,v));
            }
            int steps=scallops*8;
            for(int i=0;i<steps;i++){
                float u=i/(float)steps,v=(i+1f)/steps;
                int color=i%8==0?shade:main;
                for(int k=0;k<4;k++){
                    float a=k*.25f,b=a+.25f;
                    g.Quad("chintz",color,S(u,a),S(v,a),S(v,b),S(u,b),.979f,1.006f);
                }
                Vector3 Drop(float t)=>V(Lerp(left,right,t),2.793f-.081f*Abs(Sin(t*PI*scallops)),z-.02f*Cos(t*PI*scallops));
                g.Quad("chintz",main,S(u,1),S(v,1),Drop(v),Drop(u),.893f,.875f);
                g.Beam("chintz",shade,Drop(v),Drop(u),.016f,.024f);
            }
            g.Beam("polished",0xddd9c8,V(left-.017f,3.048f,z-.043f),V(right+.017f,3.048f,z-.043f),.038f,.051f);
            foreach(var x in new[]{left+.153f,right-.153f}){
                g.Beam("alloy",0x7f8282,V(x,3.492f,-.063f),V(x,2.998f,z+.047f),.044f,.073f);
                g.Beam("alloy",0x636565,V(x,2.22f,-.102f),V(x,3.095f,-1.633f),.042f,.035f);
            }
        }
        void Frontage(){
            var g=new GardenMesh();
            g.Box("renderCoat",0xebe7df,V(0,3.564f,1.818f),V(16.93f,.241f,4.357f));
            foreach(float x in new[]{-8.318f,8.318f})
                g.Box("renderCoat",0xe9e8dc,V(x,2.664f,2.026f),V(.222f,5.32f,4.25f));
            g.Box("zinc",0xbbc2bf,V(0,5.747f,-.13f),V(16.80f,.111f,1.416f));
            g.Box("alloy",Ebony,V(0,4.636f,-.171f),V(16.58f,2.013f,.773f));
            g.Box(Sign,0xc31325,V(-2.84f,4.657f,-.641f),V(10.89f,1.995f,.243f));
            g.Box(Steel,0x2c2926,V(5.497f,4.657f,-.631f),V(5.552f,1.995f,.211f));
            for(int i=0;i<21;i++){
                g.Box("enamel",i%3==0?0x2c2b29:0x302f2d,V(2.852f+.2645f*i,4.656f,-.734f),V(.2475f,1.971f,.063f));
            }
            g.Box("polished",Silver,V(0,5.71f,-.821f),V(16.796f,.102f,.072f));
            g.Box("alloy",0xd8d6d2,V(0,3.643f,-.796f),V(16.652f,.042f,.047f));
            g.Box("alloy",0x393637,V(2.705f,4.656f,-.768f),V(.04f,2.097f,.059f));
            Word(g,0,0xfff9f3,V(-1.629f,3.981f,-.784f));
            // The upper line is proud of the dark ribbed cladding.
            Word(g,1,White,V(5.492f,4.704f,-.814f));
            Word(g,2,White,V(5.492f,4.138f,-.815f));
            Valance(g,-8.202f,2.642f,0xc04558,0xae374c);
            Valance(g,2.717f,8.193f,0xb04455,0xa13749);
            // The small exterior logo is a low relief in the fascia.
            Emblem(g,V(-7.124f,4.691f,-.831f),.932f);
            g.Place(Add("双店招 · 不锈钢压边与波浪布篷",front),"Cafe_Fascia");
        }
        void Counter(){
            var g=new GardenMesh();
            var glass=new GardenMesh();
            void Panel(float x,float y,float z,float w,float h,float d,int tint,string key="enamel")=>
                g.Box(key,tint,V(x,y,z),V(w,h,d));
            Panel(0,.045f,1.967f,16.56f,.094f,4.045f,0xbbb2a2,"coffeeStone");
            Panel(0,1.77f,3.852f,16.561f,3.54f,.153f,0x66584d,"renderCoat");
            Panel(0,3.384f,1.98f,16.45f,.121f,4.04f,0xada091);
            Panel(2.622f,1.768f,1.797f,.173f,3.545f,4.025f,0xae1c29);
            Panel(-2.796f,.633f,.316f,10.765f,1.137f,.677f,0xf6e9d5);
            Panel(-2.796f,.171f,-.021f,10.775f,.149f,.096f,0xb31722);
            Panel(-2.796f,1.25f,.228f,10.806f,.106f,.986f,0x938574,"polished");
            Panel(-2.796f,1.217f,-.219f,10.749f,.084f,.113f,0xf7efe1);
            Panel(-8.058f,1.795f,-.126f,.143f,3.463f,.165f,Red);
            Panel(2.575f,1.785f,-.126f,.143f,3.49f,.167f,Red);
            Panel(-5.944f,1.484f,-.218f,3.989f,.463f,.06f,0xc71a23);
            Word(g,5,White,V(-6.12f,1.368f,-.26f),1.27f);
            Panel(-3.836f,2.952f,.164f,8.34f,.459f,.432f,0xb12026);
            Panel(-1.991f,1.254f,3.477f,8.237f,.894f,.603f,0xaca094,"timber");
            foreach(float x in new[]{-7.48f,-6.4f,-4.54f,.661f,1.771f}){
                Panel(x,1.69f,.56f,.732f,.752f,.677f,0x625c59);
                Panel(x,1.81f,.205f,.542f,.255f,.036f,0x23353a,"polished");
                Panel(x,1.948f,.164f,.12f,.019f,.043f,0x72cfbf,"shopSign");
            }
            for(int i=0;i<7;i++){
                float x=-7.334f+1.39f*i;
                Panel(x,2.603f,3.601f,1.274f,1.058f,.119f,0x3c3935);
                Panel(x,2.603f,3.53f,1.183f,.951f,.024f,i%3==0?0xe6c295:0xf2e0ce,"shopSign");
                Panel(x,2.938f,3.507f,.87f,.105f,.023f,Red);
                for(int j=0;j<5;j++){
                    Panel(x-.14f,2.751f-.112f*j,3.502f,Rand(.365f,.625f),.025f,.034f,0x594636);
                    Panel(x+.435f,2.751f-.112f*j,3.502f,.09f,.032f,.034f,0x713239);
                }
            }
            for(int i=0;i<9;i++){
                var p=V(-3.83f+.482f*i,1.312f,.096f);
                int cup=i%3==0?0xf6e9d9:i%3==1?0xbd614d:0xeda346;
                g.Stem("enamel",cup,p,p+.302f*Y,.076f,.102f,12,true);
                g.Stem("enamel",0xf7efd6,p+.302f*Y,p+.334f*Y,.117f,.112f,14,true);
                g.Stem("enamel",Red,p+.33f*Y,p+.467f*Y+X*.044f,.012f,.012f,8);
            }
            // The take-away opening has fixed panes on the two ends only.
            void Light(float a,float b,float lo,float top,float z){
                glass.Quad("pane",White,V(a,lo,z),V(a,top,z),V(b,top,z),V(b,lo,z));
            }
            foreach(var q in new[]{(-7.958f,-5.99f),(-5.99f,-4.02f),(-.277f,1.116f),(1.116f,2.518f)}){
                Light(q.Item1,q.Item2,1.302f,3.29f,-.104f);
                Panel(q.Item2,2.29f,-.119f,.047f,1.982f,.041f,0x4b4039,Steel);
            }
            Word(g,8,White,V(-2.186f,2.85f,-.073f));
            Panel(-2.8f,.692f,-.056f,10.57f,.804f,.046f,0xead4b9);
            Emblem(g,V(-6.07f,.701f,-.11f),.452f);
            for(int i=0;i<5;i++){
                float x=-3.218f+i*1.223f;
                Panel(x,.695f,-.107f,1.173f,.754f,.012f,i%2==0?0x94c5d7:0xe6af95);
                var p=V(x,.399f,-.136f);
                g.Stem("enamel",i%2==0?0xffefc3:0xae2843,p,p+.384f*Y,.098f,.158f,14,true);
                g.Stem("enamel",White,p+.384f*Y,p+.433f*Y,.162f,.168f,12,true);
                g.Stem("enamel",Red,p+.43f*Y,p+.612f*Y+X*.046f,.013f,.013f,8);
                for(int k=0;k<3;k++)Ellipse(g,"enamel",0xffcd52,p+V(-.31f+.044f*k,.379f-.131f*k,0),.047f,.047f,.021f,8,5);
            }

            // Fixed lights, a transom, two narrow pivot leaves and tubular pulls.
            const int metal=0x312e2d;
            float[] jamb={2.722f,4.169f,5.149f,6.129f,8.178f};
            for(int i=0;i<jamb.Length;i++){
                float x=jamb[i];
                Panel(x,1.711f,-.029f,.059f,3.27f,.095f,metal,Steel);
                if(i==0)continue;
                float prev=jamb[i-1],w=x-prev;
                Light(prev,x,.127f,2.61f,-.035f);
                Light(prev,x,2.639f,3.32f,-.035f);
                Panel((prev+x)*.5f,.157f,-.04f,w,.135f,.104f,metal,Steel);
                if(i==1||i==4)Panel((prev+x)*.5f,1.116f,-.053f,w,.032f,.021f,0x928f84,Steel);
            }
            Panel(5.45f,2.621f,-.037f,5.49f,.082f,.107f,metal,Steel);
            Panel(5.45f,3.292f,-.037f,5.49f,.082f,.107f,metal,Steel);
            foreach(float side in new[]{-1f,1f}){
                float x=5.149f+.128f*side;
                foreach(float h in new[]{1.04f,1.79f})
                    g.Stem("polished",Silver,V(x,h,-.18f),V(x,h,.079f),.014f,.014f,10,true);
                foreach(float z in new[]{-.18f,.079f})
                    g.Stem("polished",0xc8b799,V(x,.942f,z),V(x,1.884f,z),.022f,.022f,10,true);
            }
            Panel(3.85f,1.871f,-.069f,.493f,.365f,.031f,metal);
            Word(g,7,White,V(3.85f,1.919f,-.086f),.195f,"enamel");
            for(int i=0;i<3;i++)Panel(3.85f,1.857f-i*.053f,-.09f,.247f+i*.039f,.012f,.013f,0xd7cbbc);
            // Timber slats around the bar, a brewer, the twin grinders and shelves.
            Panel(5.846f,.648f,2.198f,4.221f,1.119f,.726f,0x362a26,"lobbyWood");
            for(int i=0;i<39;i++)Panel(3.798f+.108f*i,.663f,1.821f,.091f,.955f,.066f,i%3==0?0x74513a:0x815b45,"lobbyWood");
            Panel(5.839f,1.222f,2.167f,4.343f,.094f,.866f,0xe0c8a9,"lobbyStone");
            Panel(5.613f,1.618f,2.33f,1.143f,.486f,.408f,0x393939);
            Panel(5.613f,1.71f,2.093f,1.09f,.194f,.088f,0xc7b590,"alloy");
            Panel(5.613f,1.32f,2.12f,1.14f,.046f,.6f,0xadaba9,"alloy");
            for(int i=0;i<3;i++){
                float x=5.273f+.34f*i;
                Panel(x,1.58f,2.009f,.103f,.039f,.221f,0x444141);
                var cup=V(x,1.349f,1.972f);
                g.Stem("enamel",White,cup,cup+.136f*Y,.057f,.072f,10,true);
            }
            for(int i=0;i<2;i++){
                var p=V(6.779f+i*.382f,1.271f,2.233f);
                g.Box("alloy",0x383535,p+Y*.189f,V(.264f,.378f,.316f));
                g.Stem("iron",0x876d50,p+.39f*Y,p+.592f*Y,.078f,.15f,12,true);
                g.Stem(Steel,Ebony,p+.591f*Y,p+.619f*Y,.161f,.161f,12,true);
            }
            Panel(5.47f,2.574f,3.714f,3.54f,.85f,.091f,0x352d2b,"lobbyWood");
            Word(g,7,White,V(5.448f,2.465f,3.658f));
            for(int j=0;j<2;j++){
                float h=1.649f+j*.421f;
                Panel(7.358f,h,3.57f,1.587f,.042f,.35f,0x865636,"lobbyWood");
                for(int i=0;i<7;i++){
                    var p=V(6.703f+.216f*i,h+.024f,3.521f);
                    g.Stem("enamel",i%2==0?0xab815a:White,p,p+.277f*Y,.081f,.078f,10,true);
                    g.Stem("alloy",Ebony,p+.276f*Y,p+.3f*Y,.082f,.081f,10,true);
                }
            }
            for(int j=0;j<2;j++)for(int i=0;i<8;i++){
                var p=V(-7.227f+2.067f*i,3.307f,.838f+1.697f*j);
                g.Stem("alloy",0x4f4a44,p,p+Y*.025f,.145f,.128f,12,true);
                g.Stem("opal",0xffdfa9,p-.013f*Y,p,.116f,.116f,14,true);
            }
            g.Place(Add("茶饮取餐口 · 咖啡吧台与门扇五金",front),"Cafe_Counter");
            PorchGlass(front,glass,"Cafe_Glass");
        }
        public void Build(){
            work.Cut(47,front,BoxLimits(-10,-.5f,-10,10,5.29f,3.86f),
                              BoxLimits(-10,5.29f,-10,10,5.788f,.032f));
            work.Cut(68,front,BoxLimits(-.2f,-.4f,-8,5f,1.8f,3.65f));
            OutdoorPaving();
            Frontage();
            Counter();
            Figure();
            Seating();
            Planters();
            PlazaDisplay();
        }
    }
}
