using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {
    sealed partial class CampusRevision {
        // Geometry is built facing the observer. -Z points out towards the street
        // and +X always reads left to right, including the north-facing parcel desk.
        static void DisplayWindow(GardenMesh g,GardenMesh glass,float x,float floor,float z,
                                  float width,float top,int cells,bool door=false,bool open=false){
            float left=x-width*.5f,dx=width/cells;
            float transom=Lerp(floor,top,.816f);
            for(int j=0;j<=cells;j++){
                float l=left+j*dx,r=l+dx;
                float bottom=open&&j*2==cells?transom:floor;
                Block(g,"alloy",steel,l,(bottom+top)/2,z,.057f,top-bottom,.115f);
                if(j==cells)continue;
                void Lite(float lo,float hi){
                    glass.Pane(0xb9d1d4,V(l,lo,z),V(l,hi,z),V(r,hi,z),V(r,lo,z),j);
                }
                bool leaf=Abs(j+.5f-cells*.5f)<1;
                if(!open||!leaf)Lite(floor,transom);
                Lite(transom,top);
            }
            foreach(float h in new[]{transom,top-.04f})
                Block(g,"alloy",steel,x,h,z,width+.077f,.079f,.113f);
            // Keep the centre runway of a sliding door flush, including the lower rail.
            if(!open)Block(g,"alloy",steel,x,floor+.04f,z,width+.077f,.079f,.113f);
            else if(cells>2){
                float panel=width*.5f-dx;
                foreach(int s in new[]{-1,1})
                    Block(g,"alloy",steel,x+s*(dx+panel*.5f),floor+.04f,z,panel,.079f,.113f);
            }
            if(door&&!open)foreach(int s in new[]{-1,1}){
                var a=V(x+.103f*s,floor+.73f,z-.185f);
                g.Stem("alloy",0xcac4b3,a,a+Y*.916f,.022f,.022f,10,true);
                foreach(float y in new[]{.07f,.81f})g.Beam("alloy",steel,a+Y*y,a+Y*y+Z*.155f,.033f,.036f);
            }
        }
        static void FitOut(GardenMesh g,float left,float right,float front,float back,float baseY,float head,int tint){
            float x=(left+right)/2,z=(front+back)/2;
            var h=head-baseY;var width=right-left;
            Block(g,"retailWood",tint,x,baseY+h*.5f,back,width,h,.145f);
            Block(g,"retailTile",0xe8e1cc,x,baseY-.055f,z,width,.108f,back-front);
            Block(g,"retailWall",0xefeae0,x,head+.055f,z,width,.156f,back-front);
            foreach(float p in new[]{left,right})Block(g,"retailWall",0xd9d4c9,p,baseY+h*.5f,z,.167f,h,back-front);
            for(float y=front+.94f;y<back;y+=1.39f)
                Block(g,"opal",0xfff5de,x,head-.065f,y,width*.82f,.064f,.084f);
        }
        static void Fascia(GardenMesh g,float x,float h,float z,float w,float height,int shade,bool glow=true){
            Block(g,"alloy",0x8c9290,x,h,z+.12f,w+.061f,height+.075f,.249f);
            Block(g,glow?"shopSign":"enamel",shade,x,h,z,w,height,.103f);
            Block(g,"alloy",0xbdbfbe,x,h+height*.5f,z-.011f,w+.091f,.049f,.183f);
        }
        static void StoreAC(GardenMesh g,float x,float y,float z,int fans=1){
            Block(g,"enamel",0xdbd9cc,x,y+fans*.402f,z,1.084f,fans*.802f,.45f);
            foreach(int side in new[]{-1,1})
                Block(g,"iron",steel,x+side*.417f,y-.016f,z,.082f,.093f,.52f);
            for(int k=0;k<fans;k++){
                var a=V(x-.093f,y+.41f+.792f*k,z-.256f);
                g.Stem("resin",black,a,a-Z*.041f,.327f,.327f,24,true);
                for(int j=-6;j<=6;j++){
                    float r=Sqrt(.32f*.32f-Pow(j*.048f,2));
                    g.Box("alloy",0x7e8181,a-Z*.049f+Y*(j*.048f),V(r*2,.012f,.015f));
                }
                g.Stem("alloy",0x4a5256,a-Z*.048f,a-Z*.061f,.079f,.079f,10,true);
            }
        }
        void Stores(){
            const float printZ=796.25f;
            var back=Frame("11 幢西侧 · 天健东路文印室与后立面",572.9f,printZ,90);
            w.Cut(42,back,
                BoxLimits(-56.7f,-.3f,-6,26.2f,4.067f,.811f),
                BoxLimits(-4.89f,-.4f,-6,4.89f,4.06f,4.6f),
                BoxLimits(-3.16f,-.2f,6.06f,16.56f,3.96f,15),
                BoxLimits(-3.16f,3.5f,11.17f,16.56f,5.986f,15),
                // Far side of the campus, below the existing photographic sign.
                BoxLimits(-3.032f,-.24f,546.15f,16.534f,3.604f,551.51f));
            var exterior=w.Node(42).GetComponent<MeshRenderer>();
            var finishes=exterior.sharedMaterials;
            finishes[Array.IndexOf(w.data.rows[42].keys,"photo")]=GardenMesh.Mat("photoLightbox");
            exterior.sharedMaterials=finishes;EditorUtility.SetDirty(exterior);
            var g=new GardenMesh();var lights=new GardenMesh();
            Block(g,"renderCoat",0xd5d1c5,-15.25f,4.047f,-.038f,83.43f,.187f,1.76f);
            Block(g,"zinc",0x606767,-15.25f,8.733f,-.537f,84.1f,.202f,1.35f);
            Block(g,"alloy",0x858888,-15.25f,8.85f,-1.137f,84.1f,.156f,.124f);
            for(int i=0;i<16;i++){
                float x=(i+.5f)*5.1875f-56.75f;
                Block(g,"renderCoat",white,x-2.58f,6.35f,-.36f,.272f,4.71f,.96f);
                Block(g,"enamel",0xe5e3dc,x,7.763f,-.18f,4.59f,.171f,.553f);
                Block(g,"alloy",0xadafae,x,7.17f,-.146f,4.272f,.059f,.109f);
                Block(g,"alloy",0xacb2b4,x,6.23f,-.147f,.075f,2.597f,.094f);
                // Keep both existing passages aligned with their original throats.
                if(i==1||i==14){
                    float gate=i==1?-49:18.5f;
                    Block(g,"mosaic",0xd1cbc0,gate,3.722f,.824f,5.29f,.542f,1.496f);
                    foreach(float side in new[]{-1,1}){
                        Block(g,"mosaic",0xd1cbc0,gate+side*1.962f,1.752f,.827f,1.241f,3.55f,1.52f);
                        Block(g,"granite",0x9b978e,gate+side*1.471f,1.774f,.013f,.267f,3.557f,.281f);
                    }
                    Block(g,"opal",0xffe2b5,gate,3.423f,.479f,1.224f,.062f,.153f);
                    continue;
                }
                if(Abs(x)<5.15f)continue;
                Block(g,"mosaic",0xd1cbc0,x,2.01f,.833f,5.21f,4.08f,.216f);
                Glazing(g,x,.937f,.666f,3.678f,2.379f,4);
                Block(g,"granite",0xaaa99c,x,.889f,.604f,3.97f,.146f,.321f);
                Block(g,"opal",0xffe8b9,x,3.069f,.622f,3.54f,.425f,.017f);
                for(int m=-10;m<=10;m++)Block(g,"paintedSteel",0x404846,x+m*.165f,2.124f,.546f,.021f,2.367f,.024f);
                foreach(float level in new[]{1.57f,2.25f})Block(g,"paintedSteel",steel,x,level,.539f,3.7f,.041f,.027f);
                Block(g,"renderCoat",0xd5cfc3,x-2.58f,2,.624f,.296f,4.08f,.46f);
                if(i%3==0)StoreAC(g,x+1.87f,.165f,.168f,i%2==0?2:1);
            }
            // The print room sits on the back wall at the junction, opposite the gym.
            foreach(int side in new[]{-1,1})
                Block(g,"renderCoat",0xd1cdc0,side*5.01f,1.984f,.521f,.415f,4.028f,.514f);
            FitOut(g,-4.87f,4.87f,.25f,4.52f,.131f,3.68f,0xe2dfd4);
            Block(g,"mosaic",0xb5ab9d,-3.23f,1.98f,.401f,3.28f,4.04f,.24f);
            Block(g,"mosaic",0xb5ab9d,1.17f,1.98f,.401f,1.48f,4.04f,.24f);
            Block(g,"mosaic",0xb5ab9d,3.372f,.616f,.401f,2.95f,1.24f,.24f);
            Block(g,"mosaic",0xb5ab9d,.02f,3.447f,.401f,9.74f,1.21f,.24f);
            DisplayWindow(g,lights,-.58f,.138f,.315f,2.04f,2.93f,2,true,true);
            DisplayWindow(g,lights,3.38f,1.246f,.315f,2.9f,2.92f,3);
            Block(g,"retailWood",0x9a734c,2.81f,.646f,1.78f,3.48f,1.08f,.77f);
            Block(g,"retailStone",white,2.81f,1.22f,1.78f,3.62f,.103f,.846f);
            for(int j=0;j<3;j++){
                float x=-2.97f+1.56f*j;
                Block(g,"enamel",0xc7cdca,x,.738f,3.51f,1.25f,1.17f,1.05f);
                Block(g,"resin",black,x,1.347f,3.51f,1.26f,.124f,1.061f);
                Block(g,"enamel",white,x+.146f,1.51f,3.68f,.869f,.203f,.756f);
                for(int k=0;k<3;k++)Block(g,"resin",steel,x,.525f+.251f*k,2.976f,.534f,.042f,.039f);
            }
            Fascia(g,0,4.229f,-1.025f,10.15f,1.946f,0xd71938);
            Label(g,6,white,0,4.278f,-1.084f,"opal");
            for(int i=0;i<6;i++){
                float x=(i-2.5f)*1.586f;
                Block(g,"shopSign",0xfff7e8,x,3.806f,-1.099f,1.51f,.514f,.054f);
                Label(g,53+i,0x293653,x,3.698f,-1.136f);
            }
            Block(g,"shopSign",0xba1426,-3.53f,2.91f,-1.39f,.154f,.709f,2.061f);
            foreach(int s in new[]{-1,1})ImportWord(g,23,white,V(-3.53f+.081f*s,2.73f,-1.39f),-90*s,1,"BigLabels.bytes","opal");
            g.Place(back,"West_Shop_Rear");PorchGlass(back,lights,"Print_Glass");
            w.Rect(568.46f,739.57f,573.84f,822.16f,111);
            w.Rect(573.28f,739.32f,574.1f,822.56f);
            w.Rect(572.95f,791.38f,573.48f,801.11f);
            // Stay clear of the copier bank and the end of the cashier's counter.
            w.Rect(572.57f,794.89f,574.1f,796.43f,131);
            w.Rect(573.56f,791.94f,575.54f,796.97f,131);
            w.Rect(573.6f,797.13f,575.53f,800.83f);
            foreach(float z in new[]{747.25f,814.75f})w.Rect(571.4f,z-1.29f,574.42f,z+1.29f,111);
            WestShops();EastShops();ServiceRow();
        }
        void WestShops(){
            var t=Frame("10、11 幢之间 · 水果店与营业厅",583.14f,803,-90);
            var g=new GardenMesh();var glass=new GardenMesh();
            float[] bounds={-9.776f,-3.68f,2.14f,6.13f,9.8f};
            int[] colors={0x25874a,0x9d3435,0x532539,0xf5ecdf};
            for(int j=0;j<4;j++){
                float l=bounds[j],r=bounds[j+1],x=(l+r)*.5f,width=r-l;
                FitOut(g,l,r,-.04f,4.235f,.13f,3.53f,j==0?0xebe9d6:j==1?0x45352a:0xb7c8cf);
                DisplayWindow(g,glass,x,.141f,-.05f,width-.149f,3.548f,j<2?6:4,true,j!=1);
                Fascia(g,x,4.499f,-2.286f,width-.025f,1.823f,colors[j],j==0||j==3);
                Block(g,"zinc",0xa7a799,x,3.557f,-1.129f,width,.15f,2.322f);
                Block(g,"opal",0xfff3de,x,3.465f,-1,width*.58f,.033f,.084f);
                if(j==0)Label(g,8,white,x,4.079f,-2.36f,"shopSign");
                if(j==1){
                    Label(g,9,white,x,4.269f,-2.361f,"shopSign");
                    Label(g,42,0xdbcaae,x+.855f,3.87f,-2.36f,"shopSign");
                }
                if(j==2){
                    Label(g,40,0xaaddff,x,4.444f,-2.362f,"opal");
                    Label(g,41,white,x+.255f,4.028f,-2.36f,"shopSign");
                }
                if(j==3){
                    Label(g,10,0x982132,x,4.381f,-2.36f);
                    Label(g,43,0x373d46,x+.358f,4.064f,-2.36f);
                }
                ShopInterior(g,j,x,width);
            }
            Fascia(g,3.18f,7.787f,-.605f,10.36f,1.23f,0xeb9422);
            Label(g,11,white,3.127f,7.529f,-.67f,"opal");
            Label(g,59,white,1.05f,7.256f,-.67f,"opal");
            Block(g,"opal",white,7.528f,7.963f,-.69f,.197f,.526f,.073f);
            g.Triangle("opal",white,V(7.087f,7.796f,-.727f),V(7.947f,7.796f,-.727f),V(7.52f,7.373f,-.727f));
            StoreAC(g,9.12f,.149f,-.522f);
            g.Place(t,"West_Shops");PorchGlass(t,glass,"West_ShopGlass");
            w.Rect(583.14f,793.23f,585.44f,812.75f,111);
            w.Rect(582.93f,793.17f,583.49f,812.86f);
            foreach(int i in new[]{0,2,3}){
                float l=bounds[i],r=bounds[i+1],z=803-(l+r)*.5f;
                float opening=(r-l-.149f)/(i==0?6:4)-.197f;
                w.Rect(582.33f,z-opening,583.89f,z+opening,131);
                w.Rect(i==0?580.54f:581.016f,803-r+.36f,582.74f,803-l-.36f,131);
            }
            w.Rect(583.36f,793.34f,584.09f,794.58f);
        }
        // Keep the service aisle open at both phone counters. The salon is
        // seen through its closed doors and has mirrors, chairs and wash shelves.
        static void ShopInterior(GardenMesh g,int j,float x,float width){
            if(j==1){
                for(int n=-1;n<=1;n++){
                    float a=x+1.724f*n;
                    Block(g,"retailWood",0x442c24,a,1.924f,4.047f,1.373f,2.323f,.103f);
                    Block(g,"pane",0x899797,a,2.028f,3.97f,1.126f,1.762f,.071f);
                    foreach(int s in new[]{-1,1})
                        Block(g,"retailStone",0xd2c7ac,a+s*.591f,2.06f,3.92f,.023f,1.75f,.022f);
                    Block(g,"retailWood",0x835339,a,1.062f,3.793f,1.51f,.12f,.671f);
                    for(int k=0;k<4;k++){
                        var p=V(a+.533f-.149f*k,1.126f,3.706f);
                        g.Stem("retailStone",k%2==0?0xe4c381:0x787865,p,p+Y*(.172f+k*.03f),.049f,.046f,8,true);
                    }
                    var foot=V(a,.138f,2.214f);
                    g.Stem("polished",steel,foot,foot+Y*.05f,.382f,.352f,16,true);
                    g.Stem("alloy",steel,foot,foot+Y*.509f,.074f,.061f,10,true);
                    Block(g,"retailStone",0x312c2c,a,.697f,2.214f,.729f,.17f,.631f);
                    Block(g,"retailStone",0x332b28,a,.994f,1.919f,.674f,.611f,.149f);
                    foreach(int d in new[]{-1,1})Block(g,"retailStone",0x583c2d,a+.345f*d,.884f,2.25f,.082f,.253f,.55f);
                }
                return;
            }
            if(j>1){
                int accent=j==2?0x2b7196:0xa3392e;
                Block(g,"retailWall",0xedeee1,x,.661f,2.876f,width-.525f,1.046f,.796f);
                Block(g,"retailStone",accent,x,.921f,2.474f,width-.549f,.136f,.022f);
                Block(g,"retailStone",0xbabbbb,x,1.205f,2.876f,width-.412f,.096f,.87f);
                Block(g,"retailWall",0x363b42,x+.38f,1.417f,2.948f,.069f,.376f,.09f);
                Block(g,"retailStone",black,x+.368f,1.604f,2.909f,.733f,.443f,.081f);
                Block(g,"retailStone",accent,x,2.265f,4.051f,width-.358f,1.659f,.083f);
                if(j==2)Label(g,40,white,x,2.021f,3.988f,"opal",1.046f);
                else Label(g,10,white,x,2.024f,3.988f,"shopSign",.792f);
                for(int k=0;k<3;k++){
                    float a=x-1.218f+k*.322f;
                    Block(g,"retailStone",white,a,1.309f,2.729f,.236f,.104f,.218f);
                    Block(g,"retailStone",0x303439,a,1.48f,2.744f,.172f,.316f,.035f);
                    Block(g,"shopSign",k==1?0xd6a849:0x539bbd,a,1.48f,2.72f,.153f,.271f,.013f);
                }
                return;
            }
            // Three real produce shelves, with labels and side uprights.
            int[] types={0xd96945,0xdda72a,0x6e923a,0xaf3225,0x85a64b,0xf1c953};
            foreach(int sign in new[]{-1,1}){
                Block(g,"retailWood",0x724b36,x+sign*(width*.5f-.243f),1.397f,3.477f,.105f,2.54f,.912f);
                for(int i=0;i<=5;i++)Block(g,"alloy",0x505955,x+sign*(1.016f+.365f*i),1.647f,-.126f,.034f,2.994f,.031f);
            }
            for(int k=0;k<4;k++){
                var p=V(x,.692f+k*.483f,3.402f+k*.087f);
                g.Box("retailWood",0xb67d49,p,V(width-.518f,.088f,.77f));
                g.Box("retailWood",0x83623e,p+V(0,.117f,-.361f),V(width-.49f,.139f,.049f));
                for(int h=0;h<18;h++){
                    int tint=types[(k+h/3)%types.Length];
                    var item=p+V((h-8.5f)*(width-.767f)/18,.149f,-.171f);
                    g.Stem("retailStone",tint,item-Y*.111f,item,.071f,.134f,8,true);
                    g.Stem("retailStone",tint,item,item+Y*.125f,.134f,.052f,8,true);
                    g.Stem("retailWood",0x54633a,item+Y*.11f,item+V(.018f,.163f,0),.014f,.009f,5);
                    if(h%3==1)g.Box("retailWall",0xfdebc8,item+V(0,-.056f,-.232f),V(.422f,.113f,.027f));
                }
            }
        }
        void EastShops(){
            var t=Frame("1、2 幢之间 · 电信与超市",1117.58f,803,90);
            var g=new GardenMesh();
            Market(t,g);
            Fascia(g,-8.123f,4.75f,-.17f,5.58f,2.065f,0x225894);
            Label(g,12,white,-8.943f,4.527f,-.239f,"shopSign");
            Label(g,13,white,-8.92f,4.112f,-.241f,"shopSign");
            Block(g,"enamel",0xf6f4e9,-6.24f,4.75f,-.236f,1.76f,2.063f,.045f);
            Label(g,24,0x426984,-6.22f,4.447f,-.28f,"shopSign");
            Fascia(g,-1.51f,8.21f,.01f,10.37f,1.43f,0xe2ddcf,false);
            Label(g,14,0x294261,-1.51f,7.955f,-.058f);
            for(int j=0;j<4;j++){
                float x=-9.95f+j*5.93f;
                Block(g,"alloy",black,x,3.55f,-.007f,.351f,.201f,.214f);
                Block(g,"opal",white,x,3.445f,-.007f,.289f,.069f,.176f);
            }
            StoreAC(g,-7.83f,5.942f,1.619f);
            StoreAC(g,3.21f,.143f,1.394f,2);
            g.Place(t,"East_Shops");
        }
        void ServiceRow(){
            var t=Frame("3 幢北侧 · 快递服务与大学警务室",1074,710.45f,180);
            w.Cut(39,t,BoxLimits(-37,-.4f,-4,37,4.04f,3.66f),BoxLimits(-37,4,-4,37,5.34f,-.086f));
            var g=new GardenMesh();var windows=new GardenMesh();
            const int navy=0x1b335d,blue=0x21598e,green=0x247659;
            Block(g,"mosaic",white,0,2.157f,3.65f,71,4.32f,.21f);
            Block(g,"zinc",steel,0,4.011f,1.61f,71.32f,.156f,4.15f);
            foreach(int s in new[]{-1,1})Block(g,"mosaic",white,s*35.46f,2.053f,1.846f,.133f,4.21f,3.71f);
            // Large colour fields and raised wayfinding graphics on the delivery station.
            Block(g,"enamel",0xe7e8df,-28,2.075f,.154f,15,4.093f,.276f);
            Block(g,"enamel",0xc88544,-15.7f,2.054f,.166f,3.438f,4.132f,.312f);
            FitOut(g,-20.55f,-17.31f,0,3.52f,.126f,3.56f,0xcab99e);
            DisplayWindow(g,windows,-18.93f,.13f,-.028f,3.21f,3.483f,4,true);
            for(int u=0;u<6;u++){
                float x=-34.89f+u*2.39f;
                var p=V(x,1.184f,-.039f);
                for(int j=0;j<4;j++)g.Beam("enamel",0xc58d50,p+X*(.32f*j)-Y*.76f,p+X*(.32f*j+.36f)-Y*.184f,.133f,.028f);
            }
            for(int i=0;i<4;i++){
                var p=V(-31.38f+i*.374f,3.061f,-.042f);
                for(int s=-1;s<=1;s+=2)g.Beam("enamel",0x348953,p+Y*(s*.295f),p+X*.25f,.158f,.033f);
            }
            Label(g,25,black,-34.48f,3.13f,-.026f,"enamel",.76f);
            Label(g,45,black,-33.12f,3.152f,-.026f);
            Label(g,44,black,-23.6f,1.816f,-.026f);
            Label(g,25,black,-15.87f,2,-.024f,"enamel",1.96f);
            Block(g,"enamel",0xe4e2d7,-12.9f,2.014f,.068f,2.38f,3.85f,.201f);
            Label(g,49,black,-12.89f,2.05f,-.052f);Label(g,50,black,-12.89f,1.267f,-.052f);
            Fascia(g,-19.97f,4.326f,-1.395f,13.584f,1.329f,0x2b3034,false);
            Block(g,"shopSign",0xb72234,-19.953f,3.966f,-1.468f,13.464f,.064f,.04f);
            Label(g,25,white,-25.22f,4.151f,-1.471f,"shopSign",.923f);
            Label(g,29,white,-19.109f,4.197f,-1.477f,"shopSign");
            Block(g,"enamel",0x385449,-6.32f,1.98f,.655f,11.192f,3.95f,.192f);
            Fascia(g,-6.23f,4.19f,-1.307f,10.916f,1.128f,green,false);
            for(int i=0;i<3;i++){
                float x=-9.69f+i*3.39f;
                Block(g,"enamel",white,x,4.19f,-1.399f,3.111f,.736f,.094f);
                Label(g,46+i,green,x,3.949f,-1.456f,"shopSign");
                if(i<2){
                    Block(g,"paintedSteel",0x73aa39,x,1.714f,.173f,3.283f,3.26f,.216f);
                    for(int j=0;j<29;j++)Block(g,"paintedSteel",0x4c7d27,x,.237f+j*.106f,.043f,3.236f,.022f,.044f);
                }else Glazing(g,x,.161f,.033f,2.82f,3.23f,3,true);
            }
            Block(g,"zinc",0xb5b9b7,-6.12f,3.617f,-.545f,11.13f,.162f,2.069f);
            // White returns, blue plinth, glazed grilles, a set-back door and sign.
            Block(g,"mosaic",white,17.31f,1.998f,.13f,36.544f,4.016f,.23f);
            Block(g,"enamel",blue,13.52f,.592f,-.053f,29.058f,1.036f,.185f);
            Fascia(g,13.66f,4.263f,-1.352f,29.319f,1.72f,navy,false);
            Block(g,"alloy",0xcdd1c8,13.66f,3.467f,-1.416f,29.297f,.06f,.091f);
            Label(g,16,white,13.054f,3.887f,-1.456f,"shopSign");
            Label(g,17,white,24.65f,3.945f,-1.45f,"shopSign");
            Label(g,64,white,3.03f,4.085f,-1.45f,"shopSign");
            Block(g,"zinc",0xb6bab8,13.66f,3.444f,-.695f,29.384f,.11f,1.594f);
            foreach(float x in new[]{4.41f,9.87f,22.98f}){
                Glazing(g,x,1.286f,-.076f,4.493f,1.681f,6);
                Block(g,"enamel",white,x,3.071f,-.441f,4.832f,.187f,.864f);
                for(int j=-12;j<=12;j++)Block(g,"paintedSteel",steel,x+.168f*j,2.165f,-.204f,.021f,1.686f,.026f);
                for(int j=-2;j<=2;j++)Plant(t,x+j*.85f,-.57f,.631f,.54f,.554f,2,.13f);
            }
            for(int i=0;i<2;i++){
                float x=15.05f+2.53f*i;
                Block(g,"enamel",0x608ca2,x,1.486f,-.207f,1.684f,2.751f,.138f);
                Block(g,"paintedSteel",navy,x,.658f,-.306f,1.67f,1.11f,.096f);
                Block(g,"alloy",steel,x+.632f,1.46f,-.369f,.056f,.342f,.049f);
                Glazing(g,x-1.361f,1.233f,-.063f,.78f,1.619f,3);
            }
            Fascia(g,31.76f,4.288f,-1.374f,7.521f,1.534f,green,false);
            Label(g,51,white,30.04f,4.08f,-1.458f);Label(g,52,white,33.56f,4.08f,-1.458f);
            Glazing(g,30.11f,1.39f,-.057f,3.07f,1.24f,4);
            Glazing(g,33.38f,.121f,-.054f,1.66f,2.68f,2,true);
            for(int j=0;j<4;j++){
                float x=-2.93f+j*.749f;Bin(g,V(x,.113f,-1.78f),j*1.72f,j%2==0?0x265f8c:0x2c6046);
            }
            g.Place(t,"North_ServiceRow");PorchGlass(t,windows,"North_DeliveryGlass");
            w.Rect(1038.51f,707.9f,1109.75f,710.4f,111);
            w.Rect(1038.29f,710.26f,1109.8f,711);
            w.Rect(1074.22f,708.23f,1077.45f,709.23f);
        }
    }
}
