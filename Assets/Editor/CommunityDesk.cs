using UnityEngine;
using UnityEditor;
using System;
using System.Linq;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {
    static void CarvedScreen(GardenMesh g,float x,float front,float half){
        const int powder=0xf2f0e5;
        const float y0=.576f,y1=3.278f;
        var centre=V(x,(y0+y1)*.5f,front);
        float full=2*half;
        g.Box("enamel",0x746f66,centre+Z*.088f,V(full,y1-y0,.049f));
        for(int s=-1;s<=1;s+=2)
            g.Box("enamel",powder,centre+X*s*(half-.041f),V(.082f,y1-y0,.044f));
        for(int j=0;j<3;j++)
            g.Box("enamel",powder,V(x,Lerp(y0+.041f,y1-.041f,j*.5f),front),V(full,.083f,.047f));
        const float step=.077f;
        float rise=step*.8660254f;
        // Stagger the perforations on a triangular lattice. The lower density close to the
        // top and bottom of each panel follows the powder-coated screen at the entrance.
        void Cell(Vector3 a,Vector3 b,Vector3 c){
            var p=(a+b+c)/3;
            float rim=Min(y1-p.y,p.y-y0);
            float flare=Abs((p.x-x)/half);
            float shape=.785f*SmoothStep(.094f,1,InverseLerp(.043f,.281f,rim-.371f*flare*flare+F(-.108f,.146f)));
            var l=Vector3.Lerp(p,a,shape);var r=Vector3.Lerp(p,b,shape);var s=Vector3.Lerp(p,c,shape);
            g.Quad("enamel",powder,a,b,r,l);
            g.Quad("enamel",powder,b,c,s,r);
            g.Quad("enamel",powder,c,a,l,s);
            var thickness=Z*.006f;
            g.Quad("enamel",0xaba99f,l,r,r+thickness,l+thickness);
            g.Quad("enamel",0xaea998,r,s,s+thickness,r+thickness);
            g.Quad("enamel",0xccc7b6,s,l,l+thickness,s+thickness);
        }
        int num=FloorToInt((full-.058f)/step),layers=FloorToInt((y1-y0)/rise);
        for(int j=0;j<layers;j++){
            float y=y0+j*rise;
            var start=V(x-num*.5f*step,y,front-.013f);
            for(int i=0;i<num;i++){
                var l=start+X*(i*step);var r=l+X*step;
                var v=Y*(j%2==0?rise:-rise);
                if(j%2==1){l+=Y*rise;r+=Y*rise;}
                var p=(l+r)*.5f+v;
                Cell(l,r,p);
                if(i+1<num)Cell(p,r,p+X*step);
                if(i==0)g.Triangle("enamel",powder,l,l+v,p);
                if(i==num-1)g.Triangle("enamel",powder,p,r,r+v);
            }
        }
    }
    static void Counter(GardenMesh g) {
        // This short, closed vestibule is visible through the two clear leaves.
        const int ivory=0xeadbc7,bar=0xc5c4b7;
        g.Box("lobbyWall",ivory,V(0,1.985f,3.825f),V(5.4f,3.04f,.16f));
        for(int k=-1;k<=1;k+=2)g.Box("lobbyWall",ivory,V(2.648f*k,1.986f,1.61f),V(.191f,3.08f,4.56f));

        g.Box("lobbyWall",0xf9f6e9,V(0,3.401f,1.595f),V(5.66f,.213f,4.38f));
        for(int i=-1;i<2;i++){
            float x=1.38f*i;
            g.Box("luminous",0xf9ebd9,V(x,3.261f,1.47f),V(1.188f,.047f,.323f),1.69f);
            g.Box("lobbyWood",0xaa9b8a,V(x,1.062f,2.78f),V(1.375f,.89f,.71f));
            g.Box("lobbyWood",0x49382c,V(x,.617f,2.793f),V(1.372f,.105f,.634f));
            g.Box("enamel",0x413d39,V(x,1.54f,2.72f),V(.351f,.231f,.225f));
            g.Box("enamel",bar,V(x,1.425f,2.38f),V(1.37f,.287f,.088f));
            g.Box("alloy",0x343d41,V(x,1.622f,2.82f),V(.21f,.34f,.13f));
            g.Box("enamel",0x292d32,V(x,1.834f,2.806f),V(.585f,.369f,.073f));
            for(int k=0;k<16;k++)g.Box("iron",0x17191a,V(x-.198f+.027f*k,1.973f,2.765f),V(.014f,.027f,.012f));
            g.Box("luminous",0x88ab82,V(x+.241f,1.68f,2.767f),V(.012f,.005f,.007f));
            g.Stem("alloy",0x555159,V(x,1.422f,2.343f),V(x,1.422f,2.325f),.091f,.09f,18,true);
            g.Box("alloy",0xd0cfcb,V(x,1.866f,2.762f),V(.072f,.027f,.011f));
            var p=V(x+.203f,.586f,1.784f);
            g.Stem("paintedSteel",0x353033,p+Y*.432f,p+Y*.493f,.203f,.201f,18,true);
            for(int k=0;k<4;k++){
                var dir=Radial(.7854f+k*PI*.5f);
                g.Stem("polished",bar,p+dir*.191f-Y*.024f,p+dir*.14f+Y*.444f,.021f,.019f,6);
                g.Stem("polished",bar,p+dir*.178f+Y*.161f,p+Radial(.7854f+(k+1)*PI*.5f)*.178f+Y*.161f,.011f,.011f,5);
            }
        }
        g.Box("lobbyStone",0xe7e1d6,V(0,1.604f,2.696f),V(4.211f,.077f,.883f));
        g.Box("lobbyWall",0xe4c8ae,V(0,2.368f,3.708f),V(3.708f,1.171f,.123f));
        ImportWord(g,1,0x5b433b,V(0,2.172f,3.628f),0,.587f);
        for(int i=0;i<5;i++)g.Box("lobbyWood",0x90785e,V(2.146f,1.06f+i*.477f,3.479f),V(.667f,.046f,.419f));
    }
    static void InformationPanel(GardenMesh g,Vector3 p,float yaw,int words,float size=1){
        var rot=Quaternion.Euler(0,yaw,0);
        Vector3 Map(float x,float y,float z)=>p+rot*V(x*size,y,z);
        void Panel(float x,float y,float z,float w,float h,int color){
            g.Oriented("enamel",color,Map(x,y,z),rot*X*w*.5f*size,Y*h*.5f,rot*Z*.009f);
        }
        Panel(0,0,.011f,.938f,1.366f,0x6b7472);
        Panel(0,0,0,.913f,1.326f,0xe0ddd0);
        Panel(0,.546f,-.021f,.914f,.235f,0x196460);
        Panel(0,-.584f,-.021f,.914f,.149f,0x307770);
        ImportWord(g,words,0xf3f0e5,Map(0,.494f,-.034f),yaw,.88f*size);
        for(int j=0;j<8;j++){
            Panel(0,.377f-j*.11f,-.02f,.804f,.006f,0x86978b);
            Panel(-.253f,.321f-j*.11f,-.02f,.143f,.044f,0x4b7567);
            for(int k=0;k<3;k++)Panel(.133f,.349f-j*.11f-k*.0238f,-.018f,F(.304f,.503f),.008f,0x898578);
        }
    }

    static void HeartPlinth(Transform campus,Transform parent){
        // Facing north. A person moving south from the service centre reads I, heart, 常, 信.
        var strip=campus.Find(GardenName).GetComponentsInChildren<Transform>()
            .Single(t=>t.name=="西侧绿化带" && t.parent.name.StartsWith("08"));
        foreach(Transform t in strip){
            if(!t.name.StartsWith("修剪绿篱"))continue;
            float x=t.position.x/Scale+727;
            if(x>695.8f&&x<705.16f)t.gameObject.SetActive(false);
        }
        var centre=LocalFrame("学服对面 · I ♥ 常信",parent,700.5f,812.287f,180);
        int indigo=0x152d55,vermilion=0xbb2234;
        var baseRail=new GardenMesh();
        baseRail.Box("paintedSteel",0x152954,V(0,.234f,0),V(5.61f,.249f,.521f));
        baseRail.Box("alloy",0x343e4f,V(0,.138f,0),V(5.4f,.113f,.451f));
        baseRail.Box("enamel",0x244478,V(0,.368f,0),V(5.654f,.032f,.54f));
        // Concrete anchor pads and galvanised feet sit directly under the enamel box.
        for(int k=-2;k<=2;k++){
            baseRail.Box("concrete",0x8f887b,V(k*1.28f,.091f,0),V(.324f,.104f,.612f));
            for(int d=-1;d<=1;d+=2){
                var p=V(k*1.28f,.15f,d*.265f);
                baseRail.Box("alloy",0x838d94,p,V(.212f,.021f,.092f));
                for(int s=-1;s<=1;s+=2)baseRail.Stem("alloy",0xa7a497,p+X*(s*.078f),p+X*(s*.078f)+Y*.034f,.013f,.013f,6,true);
            }
        }
        baseRail.Place(Add("深蓝底座",centre),"Heart_Plinth");
        var verge=new GardenMesh();
        for(int j=0;j<870;j++){
            var p=V(F(-5.53f,5.53f),.081f,F(-.92f,1.114f));
            if(Abs(p.x)<2.869f&&Abs(p.z)<.305f||Abs(Abs(p.x)-4.419f)<.145f&&Abs(p.z+.294f)<.152f)continue;
            float size=F(.043f,.119f)*(.822f+.179f*Sin(p.x*4.62f+p.z));
            var tint=Pick(0x657233,0x828348,0x637140,0x565d33,0x7d8340);
            for(int i=0;i<9;i++){
                var n=Radial(i*2.4f+F(0,.29f));
                var side=Vector3.Cross(Y,n)*F(.002f,.007f);
                var root=p+n*F(.008f,.038f);
                var mid=root+Y*(size*.63f)+n*size*.167f;
                verge.Quad("evergreen",tint,root-side,root+side,mid+side,mid-side,.57f,1.71f);
                verge.Triangle("evergreen",tint,mid-side,mid+side,root+n*size*F(.33f,1.035f)+Y*size,F(.88f,1.23f));
            }
            if(j%4==0){
                var n=Radial(F(0,6.28f));
                Leaf(verge,p+Y*.006f,n*F(.06f,.11f),Vector3.Cross(Y,n)*.021f,Pick(0xa28242,0x937443,0x666330),.78f);
            }
        }
        verge.Place(Add("字架林下 · 草簇和落叶",centre),"Heart_Verge",false);
        float[] centers={-2.181f,-.994f,.482f,1.809f};
        for(int j=0;j<4;j++){
            var g=new GardenMesh();
            ImportWord(g,5+j*2,0xfaf5eb,V(0,0,.131f));
            ImportWord(g,6+j*2,j==1?vermilion:indigo,V(0,0,-.115f));
            g.Box("alloy",0xbabdc6,V(0,-.041f,.041f),V(.17f,.062f,.117f));
            g.Place(Spot(new[]{"I","红心","常","信"}[j],centre,V(centers[j],.441f,0)),"Heart_Letter"+j);
        }
        for(int d=-1;d<=1;d+=2){
            var g=new GardenMesh();
            g.Stem("paintedSteel",0x3b5357,Y*.005f,Y*.56f,.134f,.086f,10,true);
            g.Stem("paintedSteel",0x33464d,Y*.48f,Y*3.3f,.076f,.049f,10);
            g.Stem("paintedSteel",0x374b51,Y*3.22f,Y*3.338f,.193f,.174f,12,true);
            g.Stem("opal",0xf4edd7,Y*3.338f,Y*3.764f,.162f,.242f,12,true);
            g.Stem("paintedSteel",0x3f5251,Y*3.762f,Y*3.88f,.284f,.138f,12,true);
            g.Place(Spot("草坪庭院灯",centre,V(d*4.419f,.021f,-.294f)),"Heart_Column"+(d+1));
        }
        // The lettering faces the service counter. Small trees stand behind the rail
        // inside the existing bed, well clear of the footway and lamp posts.
        var grove=campus.Find(GardenName).GetComponentsInChildren<MeshFilter>();
        for(int j=0;j<4;j++){
            (Mesh,Material[]) Tree(string suffix){
                var model=grove.First(f=>f.sharedMesh.name=="Camphor_"+j+suffix);
                return (model.sharedMesh,model.GetComponent<MeshRenderer>().sharedMaterials);
            }
            var stem=Spot("字架后小乔木 "+(j+1),centre,V(-5.13f+3.23f*j,.089f,j%2==0?2.53f:3.71f),82*j+17);
            stem.localScale=V(.54f+.023f*j,.487f+(j%3)*.061f,.487f);
            DetailPair(stem,Tree("_Detail"),Tree("_Far"),.169f,.005f);
        }
        for(int j=0;j<8;j++)Shrub(centre,j%2,V((j-3.5f)*.98f,.071f,1.319f),V(1.319f,F(.636f,1.046f),1.068f),F(0,360));
    }
    // South balcony parapet at 797.395. Both the letters and the nosing of
    // the third tread sit inside that line. The dorm door has its own frame.
    const float ServiceX=702.5f,ServiceZ=793.61f,ParapetZ=797.395f;
    static void CutServiceFront(MeshFilter target,Transform t,Entry row){
        // Both entrances face south. Only cut the service bays to the left of the dorm.
        var original=Read<Mesh>("Gardens/"+row.id+"_balcony.asset");
        CampusCut.RestoreBay(target,original,t,row.id+"_service",
            BoxLimits(686.5f-ServiceX,-1,-3.836f,691.038f-ServiceX,4.282f,.085f),
            BoxLimits(691.038f-ServiceX,-1,-6.98f,6.89f,4.282f,.085f),
            BoxLimits(-2.55f,.371f,-.05f,2.55f,3.366f,3.68f));
    }
    static void StudentService(Transform campus,Transform parent,Entry row){
        var area=Add("9 幢 · 学生社区服务中心",parent);
        ServiceLobby(campus,area,row);
        HeartPlinth(campus,area);
    }
    static void ServiceLobby(Transform campus,Transform area,Entry row){
        random=new System.Random(91228);
        var t=LocalFrame("一站式学生社区服务中心",area,ServiceX,ServiceZ);
        CutServiceFront(Original(campus,row),t,row);
        int mullion=0x494745;
        var g=new GardenMesh();
        Counter(g);
        var floor=new GardenMesh();
        floor.Box("lobbyTile",0xc6b09f,V(0,.469f,1.628f),V(5.46f,.191f,4.47f));
        var floorObject=Add("服务中心 · 抛光地砖",t);
        floorObject.gameObject.layer=LayerMask.NameToLayer("TransparentFX");
        floor.Place(floorObject,"Service_Floor",false);
        floorObject.gameObject.AddComponent<CampusPlanarFinish>().floor=true;
        var glazing=new GardenMesh();
        for(int d=-1;d<=1;d+=2){
            g.Box("renderCoat",0xe1dfd1,V(4.38f*d,1.95f,-.201f),V(5.106f,2.881f,.487f));
            g.Box("renderCoat",0xd5d6cc,V(d*1.942f,1.96f,-1.442f),V(.301f,2.75f,2.397f));
            g.Box("alloy",mullion,V(1.75f*d,1.96f,-.606f),V(.127f,2.836f,.187f));
            g.Box("enamel",0x574c42,V(d*.855f,3.211f,-.593f),V(1.726f,.224f,.134f));
            float x=d*.836f;
            glazing.Quad("glass",0xffffff,V(x-.832f,.573f,-.621f),V(x+.832f,.573f,-.621f),V(x+.832f,3.1f,-.621f),V(x-.832f,3.1f,-.621f));
            g.Box("alloy",0x9a9a92,V(d*.013f,1.867f,-.644f),V(.021f,2.61f,.032f));
            g.Box("alloy",mullion,V(x,.603f,-.617f),V(1.658f,.073f,.086f));
            float handle=.162f*d;
            g.Stem("polished",0xdddac9,V(handle,1.284f,-.773f),V(handle,2.71f,-.773f),.027f,.027f,12,true);
            for(float h=1.435f;h<2.7f;h+=1.143f)
                g.Stem("polished",0xc9c4b3,V(handle,h,-.765f),V(handle,h,-.585f),.023f,.021f,10);
            g.Box("alloy",0x392f2d,V(handle,1.908f,-.772f),V(.097f,.256f,.061f));
            {
                var pane=V(d*4.335f,1.984f,-.475f);
                g.Box("pane",0x989f9e,pane,V(2.783f,1.703f,.071f));
                for(int j=-7;j<=7;j++)
                    g.Box("alloy",0x968e81,pane+V(j*.193f,0,-.119f),V(.023f,1.742f,.024f));
                foreach(float h in new[]{-.858f,.84f,.128f})g.Box("alloy",0x636367,pane+V(0,h,-.119f),V(2.878f,.048f,.044f));
            }
            // The landing is interrupted only at the three entrance treads.
            g.Box("concrete",0x769175,V(d*4.675f,.275f,-1.75f),V(4.471f,.548f,3.461f));
            g.Box("granite",0x687667,V(d*4.675f,.549f,-1.765f),V(4.49f,.065f,3.501f));
        }
        g.Box("alloy",0x2a3535,V(0,3.126f,-.723f),V(3.489f,.115f,.075f));
        g.Box("alloy",0x242220,V(0,3.127f,-.787f),V(.179f,.071f,.064f));
        for(int k=-1;k<=1;k++)g.Stem("luminous",0x39e595,V(k*.051f,3.127f,-.821f),V(k*.051f,3.127f,-.836f),.013f,.013f,10,true);
        PorchGlass(t,glazing,"Service_Glass");
        g.Box("granite",0x657564,V(0,.282f,-1.657f),V(4.894f,.564f,2.104f));
        for(int j=0;j<3;j++){
            float top=.561f-.169f*j;
            float z=-2.71f-.39f*j;
            g.Box("concrete",0x729271,V(0,top*.5f,z),V(4.899f,top,.413f));
            g.Box("granite",0x738b7b,V(0,top-.012f,z),V(4.908f,.046f,.406f));
            g.Box("cotton",0x343035,V(-.09f,top+.022f,z),V(1.598f,.029f,.417f));
            g.Box("cotton",0x2f2f33,V(-.09f,top-.07f,z-.203f),V(1.598f,.189f,.027f));
        }
        g.Box("cotton",0x343237,V(-.09f,.586f,-1.626f),V(1.598f,.033f,2.056f));
        // Close the reveals right back to the inner window wall. The west
        // pier now meets the repeated dorm bay, the east meets no. 9.
        var reveal=new GardenMesh();
        float front=ServiceZ-ParapetZ;
        void Return(float l,float r){
            reveal.Box("mosaic",0xdad6ca,V((l+r)/2,2.125f,(front+.249f)/2),V(r-l,4.328f,.249f-front));
            reveal.Box("granite",0xbab6ad,V((l+r)/2,.15f,front-.012f),V(r-l,.243f,.042f));
        }
        // Continue the neighbouring window grille on the restored bay.
        for(int i=-10;i<=10;i++)
            reveal.Box("alloy",0x9a9a95,V(-9.193f+i*.209f,1.815f,-3.731f),V(.022f,2.029f,.028f));
        foreach(float y in new[]{.819f,1.52f,1.72f,2.813f})
            reveal.Box("alloy",0x9a9a95,V(-9.193f,y,-3.748f),V(4.376f,.029f,.031f));
        Return(-6.976f,-6.875f);Return(6.875f,7.055f);
        reveal.Box("renderCoat",0xe3e1d8,V(0,4.305f,(front+.216f)/2),V(13.84f,.116f,.216f-front));
        reveal.Box("mosaic",0xe1dcca,V(0,4.311f,front+.04f),V(13.82f,.122f,.083f));
        // Recess the face by a hand's width below the balcony drip. A deeper
        // shadow gap would hide the lettering from the upper oblique view.
        const float fascia=.477f;
        reveal.Box("alloy",0x334331,V(0,4.219f,-3.076f-fascia),V(13.755f,.061f,.066f));
        // Back of the fascia, window heads and the sill must remain closed
        // even at grazing incidence, including through the entrance glass.
        reveal.Box("renderCoat",0xdad6c9,V(0,3.51f,.011f),V(13.776f,.574f,.178f));
        reveal.Box("alloy",0x82867e,V(0,.567f,-.611f),V(3.624f,.041f,.158f));
        foreach(int d in new[]{-1,1}){
            reveal.Box("concrete",0xc7c5b9,V(4.623f*d,.314f,.022f),V(4.54f,.647f,.51f));
            reveal.Box("enamel",0xe8e6df,V(4.46f*d,3.214f,-1.521f),V(4.94f,.039f,3.024f));
        }
        // The public paving begins at 797.100. Overlap its backing by
        // 25 mm under the side plinths and 200 mm under the central treads.
        reveal.Place(Add("学服内嵌门洞 · 两侧贴砖墙、顶封与门槛",t),"Service_Reveals");
        var screens=new GardenMesh();
        foreach(float x in new[]{2.413f,3.683f})CarvedScreen(screens,x,-2.568f,.636f);
        screens.Place(Add("三角镂空金属隔屏",t),"Service_Screens");
        var side=new GardenMesh();
        CarvedScreen(side,0,0,1.155f);
        side.Place(Spot("西侧窗边镂空隔屏",t,V(-6.79f,0,-1.814f),-90),"Service_WestScreen");
        g.Box("alloy",0x434e3b,V(0,3.732f,-1.508f-fascia/2),V(13.788f,1.019f,3.073f+fascia));
        for(int j=0;j<9;j++){
            int paint=j%3==0?0x7e9e40:0x82a345;
            g.Box("enamel",paint,V((j-4)*1.526f,3.74f,-3.084f-fascia),V(1.522f,1.002f,.14f));
        }
        g.Box("enamel",0x658735,V(0,3.228f,-3.091f-fascia),V(13.745f,.059f,.203f));
        var words=new GardenMesh();
        ImportWord(words,0,0xfffcf0,V(-4.06f,3.511f,-3.161f),0,.807f);
        ImportWord(words,1,0xfdfbf1,V(.207f,3.461f,-3.161f),0,.807f);
        ImportWord(words,2,0xf6f6ec,V(4.419f,3.632f,-3.161f),0,.735f);
        words.Box("enamel",0xf3eee6,V(4.419f,3.542f,-3.179f),V(4.185f,.026f,.047f));
        words.Place(Spot("绿底中英文立体字",t,V(0,0,-fascia)),"Service_Header");
        InformationPanel(g,V(-1.754f,2.312f,-2.181f),-90,4,.849f);
        InformationPanel(g,V(-1.754f,2.312f,-1.366f),-90,3,.849f);
        g.Box("alloy",0x404347,V(-1.698f,1.884f,-.838f),V(.176f,.325f,.147f));
        g.Box("enamel",0x1f2226,V(-1.698f,1.885f,-.914f),V(.159f,.307f,.01f));
        g.Box("luminous",0x659ac5,V(-1.698f,1.919f,-.921f),V(.127f,.17f,.012f),1.438f);
        g.Stem("polished",0x647884,V(-1.698f,2.017f,-.918f),V(-1.698f,2.017f,-.93f),.009f,.009f,10,true);
        for(int i=0;i<3;i++)g.Box("luminous",0xcbdcdc,V(-1.698f,1.88f-i*.013f,-.929f),V(.102f-i*.016f,.006f,.006f));
        InformationPanel(g,V(5.03f,1.697f,-2.213f),-8,3);
        for(int d=-1;d<=1;d+=2)g.Box("alloy",0x777e70,V(5.03f+d*.374f,.818f,-2.144f),V(.045f,.648f,.045f));
        foreach(float x in new[]{-4.891f,6.126f}){
            var p=V(x,.554f,-2.682f);
            g.Stem("enamel",0x813a25,p,p+Y*.418f,.241f,.333f,14,true);
            g.Stem("enamel",0x974932,p+Y*.41f,p+Y*.475f,.349f,.351f,14,true);
            g.Stem("gardenSoil",0x5c4a35,p+Y*.472f,p+Y*.488f,.318f,.318f,12,true);
            Shrub(t,0,p+Y*.436f,V(.908f,1.293f,.882f),F(0,360));
        }
        g.Place(Add("门廊、台阶与室内服务台",t),"Service_Hall");
        Debug.Log("CAMPUS_SERVICE 9 / lobby, enamel screens and four plinth elements");
    }
}
