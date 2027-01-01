using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {
    sealed partial class CampusRevision {
        readonly SurveyRepairs w;
        const int white=0xf5f2e9, steel=0x505f65,stone=0xbdb9ae,black=0x232c32;
        readonly CampusNursery trees;
        public CampusRevision(SurveyRepairs repairs,CampusNursery nursery){w=repairs;trees=nursery;}
        void VergeTree(Transform parent,Vector3 p,int variant,float width,float height){
            var t=Spot("香樟 · "+variant,parent,p,variant*114.89f);
            t.localScale=V(width,height,width*.94f);
            var (near,far)=trees.trees[variant];
            DetailPair(t,near,far,.155f,.0047f);
        }
        Transform Frame(string label,float x,float z,float yaw=0)=>LocalFrame(label,w.site,x,z,yaw);
        static void Block(GardenMesh g,string key,int tint,float x,float y,float z,float a,float b,float c)
            =>g.Box(key,tint,V(x,y,z),V(a,b,c));
        static void Label(GardenMesh g,int i,int col,float x,float y,float z,string key="enamel",float size=1)
            =>ImportWord(g,i,col,V(x,y,z),0,size,"BigLabels.bytes",key);
        static void Glazing(GardenMesh g,float x,float bottom,float z,float width,float height,int n,bool door=false){
            Block(g,"pane",0x9fbcca,x,bottom+height*.5f,z,width,height,.06f);
            for(int i=0;i<=n;i++)
                Block(g,"alloy",steel,x+width*((float)i/n-.5f),bottom+height*.5f,z-.045f,.067f,height,.094f);
            foreach(float y in new[]{0,height*.785f,height})
                Block(g,"alloy",steel,x,bottom+y,z-.046f,width+.078f,.079f,.103f);
            if(!door)return;
            for(int s=-1;s<=1;s+=2){
                var p=V(x+s*.13f,bottom+.83f,z-.204f);
                g.Stem("alloy",0xd3c598,p,p+Y*.78f,.024f,.024f,10,true);
                foreach(float y in new[]{.09f,.68f})g.Beam("alloy",steel,p+Y*y,p+Y*y+Z*.14f,.035f,.035f);
            }
        }
        void Plant(Transform t,float x,float z,float width,float height,float depth,int variety=1,float h=.09f){
            Shrub(t,variety,V(x,h,z),V(width,height,depth),F(-8,8));
        }
        public void Build(){
            random=new System.Random(27731);
            LaySouthWalk();Paving();Shore();Bridge();Lawn();Canteens();Training();Administration();Residences();Stores();SouthStreet();
        }
        void Paving(){
            // Lift the joint faces of cut stones with the full, instanced slabs.
            // Keep bevels intact, stretching only the vertical return to grade.
            for(int id=119;id<390;id++){
                var node=w.Node(id);
                bool cut=node.sharedMesh.name==w.Id(id);
                if(!cut && node.sharedMesh.name.EndsWith("_raised"))continue;
                var src=cut?node.sharedMesh:w.Source(id);
                string name=w.data.rows[id].id+"_raised";
                var dst=UnityEngine.Object.Instantiate(src);
                dst.name=name;
                var v=dst.vertices;float pivot=node.transform.position.y;
                for(int j=0;j<v.Length;j++)if(v[j].y+pivot>.017f)v[j].y+=.073f;
                dst.vertices=v;dst.RecalculateBounds();
                node.sharedMesh=GardenMesh.Persist(GardenMesh.folder+name+".asset",dst);
                EditorUtility.SetDirty(node);
            }
        }
        void Shore(){
            // Recover the exact closed contours from the top vertices of the retaining wall.
            var mesh=w.Source(111);var origin=w.Node(111).transform.position;
            var line=mesh.vertices.Select(p=>(p+origin)/Scale).Where(p=>Abs(p.y+.151f)<.001f)
                .Select(p=>new Vector2(p.x+727,561-p.z)).ToArray();
            if(line.Length%2!=0)throw new Exception("Incomplete shore");
            w.Change(110,(i,p,c)=>true,p=>p-Y*.94f);
            var t=Frame("河湖 · 自然土坡与白柱绿栏",730,500);
            int part=0;var g=new GardenMesh();
            Vector3 P(Vector2 p,float h)=>V(p.x-730,h,500-p.y);
            bool Crossing(Vector2 p)=>p.y>630 && (Abs(p.x-679)<6.5f||Abs(p.x-791)<12||Abs(p.x-924)<7||Abs(p.x-1032)<6.5f);
            // The source is a pair of closed polygon rings. At joins the survey
            // inserts very short faces. Merge these before offsetting the land
            // edge, otherwise a normal from a millimetre-long edge folds the bank.
            var ring=new System.Collections.Generic.List<Vector2>();
            int total=0;
            void Loop(){
                if(ring.Count>1&&(ring[ring.Count-1]-ring[0]).sqrMagnitude<.046f)ring.RemoveAt(ring.Count-1);
                int points=ring.Count;
                if(points<3)throw new Exception("Shore ring is incomplete");
                float area=0;
                for(int k=0;k<points;k++){
                    Vector2 a=ring[k],b=ring[(k+1)%points];
                    area+=a.x*b.y-a.y*b.x;
                }
                if(area<0)ring.Reverse();
                Vector2 Out(int i){
                    Vector2 d=(ring[(i+1)%points]-ring[i%points]).normalized;
                    return new Vector2(d.y,-d.x);
                }
                Vector2 Join(int i){
                    var n=Out(i);var last=Out(i+points-1);
                    return (n+last)/Max(1.15f,1+Vector2.Dot(n,last));
                }
                int panels=0;
                for(int k=0;k<points;k++){
                    Vector2 a=ring[k],b=ring[(k+1)%points];
                    var na=Join(k);var nb=Join(k+1);
                    float len=(a-b).magnitude;
                    int count=Max(1,CeilToInt(len/1.97f));
                    for(int j=0;j<count;j++){
                        Vector2 Edge(float f,float off)=>Vector2.Lerp(a,b,f)+Vector2.Lerp(na,nb,f)*off;
                        float f0=(float)j/count,f1=(float)(j+1)/count;
                        Vector3 Pt(float f,float off,float h)=>P(Edge(f,off),h);
                        void Ribbon(string key,int tint,float u,float h,float v,float h2){
                            var l=Pt(f0,u,h);var r=Pt(f1,u,h);var m=Pt(f1,v,h2);var n=Pt(f0,v,h2);
                            g.Quad(key,tint,l,n,m,r,F(.958f,1.016f));
                        }
                        Ribbon("gardenSoil",0x694936,-1.09f,-.596f,-.69f,-.231f);
                        Ribbon("gardenSoil",0x886345,-.69f,-.231f,-.314f,-.056f);
                        Ribbon("mulch",0x906e4b,-.314f,-.056f,.032f,.028f);
                        Ribbon("meadow",0x708435,.032f,.028f,.61f,.093f);
                        Ribbon("meadow",0x738944,.61f,.093f,1.13f,.084f);
                        Ribbon("meadow",0x7b9148,1.13f,.084f,1.66f,-.039f);
                        if(Crossing(Edge((f0+f1)/2,.8f)))continue;
                        panels++;
                        var p=Pt(f0,.87f,.087f);var q=Pt(f1,.87f,.087f);
                        foreach(float y in new[]{.164f,.561f})g.Beam("enamel",white,p+Y*y,q+Y*y,.054f,.055f);
                        g.Box("enamel",white,p+Y*.334f,V(.082f,.853f,.082f));
                        g.Box("enamel",white,p+Y*.771f,V(.099f,.051f,.099f));
                        int n=CeilToInt((p-q).magnitude/.176f);
                        for(int m=1;m<n;m++){
                            var o=Vector3.Lerp(p,q,(float)m/n);
                            g.Box("paintedSteel",0x238876,o+Y*.372f,V(.036f,.634f,.037f));
                        }
                        w.Strip(Edge(f0,.87f),Edge(f1,.87f),.177f);
                        if(len/count>1&&F(0,1)<.36f){
                            var c=Pt((f0+f1)/2,.27f,.057f);
                            Plant(t,c.x,c.z,.813f,F(.36f,.59f),.71f,1,c.y);
                            for(int h=0;h<7;h++){
                                var root=Pt(F(.05f,.96f),F(-.29f,-.12f),-.045f);
                                g.Spray(root,X*.126f,Z*.157f,Y,Pick(0x566528,0x909252,0x768742),1,.84f);
                            }
                        }
                    }
                    if(panels>=95||k==points-1){
                        g.Place(Add("河岸 "+part,t),"Lake_Bank_"+part++);g=new GardenMesh();
                        total+=panels;panels=0;
                    }
                }
                ring.Clear();
            }
            int loops=0;
            for(int i=0;i<line.Length;i+=2){
                var a=line[i];var b=line[i+1];
                if(ring.Count==0||(a-ring[ring.Count-1]).sqrMagnitude>=.046f)ring.Add(a);
                if(i+2==line.Length||(b-line[i+2]).sqrMagnitude>.0001f){
                    if((b-ring[0]).sqrMagnitude>.0001f)throw new Exception("Open bank contour");
                    Loop();loops++;
                }
            }
            if(loops!=2||total<700)throw new Exception("Lake perimeter coverage");
            Debug.Log($"CAMPUS_BANKS loops={loops} panels={total}");
        }
        void Bridge(){
            var t=Frame("文博楼 E 座 · 石栏桥",1032,668,180);
            var g=new GardenMesh();
            Block(g,"concrete",0xb5b1a9,0,.536f,0,9.3f,.026f,34);
            for(int i=-7;i<=7;i++)Block(g,"granite",0x82827c,0,.55f,i*2,9.3f,.004f,.019f);
            Block(g,"roadPaint",white,0,.554f,0,.14f,.004f,34);
            for(int s=-1;s<=1;s+=2){
                for(int i=-17;i<=17;i++)Block(g,"granite",0xdad8ce,s*5.51f,1.016f,i,.138f,.78f,.16f);
                Block(g,"granite",0xf1eee3,s*5.49f,1.402f,0,.22f,.145f,34);
                float end=s*13.85f;
                foreach(float z in new[]{end-1.48f,end+1.48f})Block(g,"roadPaint",0xe4b748,0,.56f,z,8.16f,.007f,.112f);
                Block(g,"roadPaint",0xe4b748,4*s,.56f,end,.115f,.007f,3);
                g.Beam("roadPaint",0xe4b748,V(-4,.559f,end-1.47f*s),V(4,.559f,end+1.47f*s),.106f,.006f);
                ImportWord(g,21,0xf6c645,V(0,.565f,end),0,1,"BigLabels.bytes","roadPaint",p=>V(p.x*s,-p.z*.11f,(p.y-.49f)*s));
            }
            var banner=Spot("桥侧安全提示",t,V(5.246f,1.31f,6),90);
            g.Place(t,"East_Bridge");
            g=new GardenMesh();
            Block(g,"felt",0xb82431,0,0,0,9,.93f,.035f);
            Label(g,20,white,0,-.28f,-.022f);g.Place(banner,"Bridge_Banner");
        }
        void Lawn(){
            var g=new GardenMesh();
            var t=Frame("体育部 · 临时休息室与器材库",535.5f,803.55f,180);
            var glass=new GardenMesh();
            Block(g,"ashlar",0xd7d6cc,0,2.04f,4.189f,25,4.1f,.222f);
            Block(g,"retailTile",0xcccbc3,0,.043f,2.15f,25,.172f,4.3f);
            Block(g,"retailWall",0xf2f3e7,0,3.816f,2.15f,25,.383f,4.3f);
            Block(g,"retailWall",0xf9f6ea,0,1.95f,3.991f,24.9f,3.73f,.169f);
            foreach(float x in new[]{-12.19f,12.19f,-5.175f,8.625f}){
                float width=Abs(x)>12?.62f:.16f;
                Block(g,"ashlar",0xd7d6cc,x,2.04f,2.15f,width,4.1f,4.3f);
            }
            for(int j=-2;j<=2;j++)foreach(float d in new[]{.91f,2.3f,3.69f})
                Block(g,"opal",0xfffbe4,j*4.65f,3.477f,d,4.1f,.066f,.163f);
            for(int j=0;j<7;j++){
                float a=-10.29f+j*3.41f;
                Block(g,"retailStone",0x808c88,a,1.239f,3.595f,1.9f,2.23f,.621f);
                for(int k=0;k<3;k++){
                    float x=a+(k-1)*.62f;
                    Block(g,"retailStone",0xaeb6ac,x,1.237f,3.26f,.604f,2.213f,.056f);
                    for(int m=0;m<4;m++)Block(g,"retailStone",0x434848,x,2.127f-m*.054f,3.223f,.339f,.021f,.015f);
                    Block(g,"alloy",steel,x+.215f,1.143f,3.214f,.033f,.167f,.052f);
                }
                if(j==1||j==6)continue;
                Block(g,"retailWood",0xb89262,a,.65f,1.74f,2.26f,.072f,.434f);
                foreach(int k in new[]{-1,1})Block(g,"alloy",steel,a+k*.78f,.366f,1.74f,.14f,.5f,.409f);
            }
            Block(g,"flatRoof",0x737978,0,4.076f,2,25.17f,.18f,4.12f);
            Block(g,"ashlar",0xdad9d1,0,3.388f,.13f,25,1.037f,.252f);
            Block(g,"renderCoat",white,0,3.67f,-.096f,25.22f,.99f,.307f);
            for(int i=-3;i<=3;i++){
                float x=i*3.45f;
                if(i==-2||i==3){
                    DisplayWindow(g,glass,x,.129f,-.051f,2,2.94f,2,true);
                    foreach(int side in new[]{-1,1})
                        Block(g,"ashlar",0xdeddd7,x+side*1.365f,1.58f,.08f,.74f,3.19f,.26f);
                    Block(g,"granite",stone,x,.063f,-.33f,2.54f,.146f,.71f);
                }else{
                    DisplayWindow(g,glass,x,.71f,-.054f,2.94f,2.92f,4);
                    Block(g,"ashlar",0xdad9d1,x,.34f,.09f,3.45f,.76f,.273f);
                    Block(g,"granite",0x939791,x,.18f,.052f,3.45f,.399f,.25f);
                    foreach(int side in new[]{-1,1})
                        Block(g,"ashlar",0xe1ded7,x+side*1.596f,1.942f,.084f,.264f,2.51f,.274f);
                    Block(g,"granite",stone,x,.65f,-.109f,3.12f,.13f,.22f);
                    for(int j=-8;j<=8;j++)Block(g,"paintedSteel",steel,x+j*.166f,1.81f,-.195f,.022f,2.22f,.024f);
                    foreach(float y in new[]{1.04f,2.29f})Block(g,"paintedSteel",steel,x,y,-.192f,2.97f,.039f,.038f);
                    for(int j=-1;j<=1;j++)Plant(t,x+j*.91f,-.52f,1.05f,.68f,.77f,1,0);
                }
                Block(g,"renderCoat",white,x+1.692f,1.59f,-.058f,.25f,3.19f,.22f);
            }
            g.Place(t,"Sports_Rest");
            PorchGlass(t,glass,"Sports_RestGlass");
            foreach(int s in new[]{-1,1}){
                VergeTree(t,V(s*14.86f,-.011f,1.29f),s+2,.83f,.966f);
                w.Disc(535.5f-14.86f*s,804.84f,.367f);
            }
            w.Rect(522.73f,803.41f,548.27f,808);
            t=Frame("图书馆 · 北阶两侧绿篱",791,585);
            g=new GardenMesh();
            for(int s=-1;s<=1;s+=2){
                float x=30.3f*s;
                Block(g,"gardenKerb",0xc2beae,x,.154f,-3,16.1f,.232f,10.7f);
                Block(g,"meadow",0x729049,x,.271f,-3,15.93f,.048f,10.52f);
                for(int j=0;j<12;j++)for(int r=0;r<3;r++)
                    Plant(t,x+(j-5.5f)*1.25f,-3.9f-r*1.23f,1.87f,1.1f+r*.19f,1.85f,r==0?2:1,.265f);
                for(int j=-2;j<=2;j++)Plant(t,x+j*2.74f,-1.47f,2.1f,F(1.18f,1.69f),2,0,.26f);
                w.Rect(791+x-7.66f,585.48f,791+x+7.66f,592.7f);
            }
            g.Place(t,"Library_Hedges");
        }
        void Canteens(){
            var g=new GardenMesh();
            var t=Frame("天泽楼 · 南侧小门三级台阶",730.82f,761.7f,90);
            // Raise the sill and shorten the bottom panes, preserving the transom and sign.
            w.Change(51,(s,p,c)=>true,p=>{
                if(p.x<730.93f&&p.z>759.55f&&p.z<763.85f&&p.y<2.7f)
                    p.y+=.474f*(1-p.y/2.7f);
                return p;
            });
            for(int k=0;k<3;k++){
                float h=.56f-.15f*k,d=1.18f+.39f*k;
                Block(g,"granite",0x99958d,0,h*.5f-.021f,-d*.5f,4.56f,h-.042f,d+.04f);
                for(int j=-2;j<=2;j++)
                    Block(g,"slab",0xc1bcb0,j*.92f,h-.022f,-d+(k==0?.564f:.165f),.915f,.044f,k==0?1.208f:.389f);
                for(int j=0;j<3;j++)Block(g,"iron",steel,0,h+.002f,-d+.032f+j*.028f,4.52f,.005f,.013f);
                w.Rect(730.82f-d,759.38f,730.82f-(k==0?.08f:d-.391f),764.02f,RoundToInt(1000*h));
            }
            w.Rect(730.76f,759.55f,731.05f,763.85f);
            g.Place(t,"Tianze_BackSteps");
            // Follow the same arc at every mullion. Retain the original glass rake.
            w.Change(53,(slot,p,c)=>slot!=6||p.y>=8.87f,BowPanel,
                (p,n)=>{n.z-=n.x*.01648f*(p.z-740)*Clamp01((p.x-747.64f)/1.61f);return n.normalized;});
            t=Frame("天泽楼 · 弧形玻璃幕墙金属收口",750.57f,740);
            g=new GardenMesh();
            for(int j=0;j<42;j++){
                Vector3 Point(int i,float y){
                    float z=Lerp(-18.24f,18.24f,i/42f);
                    return V(Bow(740+z)+(y-5.39f)*.1839f+.018f,y,-z);
                }
                var p=Point(j,5.39f);var q=Point(j+1,5.39f);
                g.Beam("alloy",0x939ea0,p-Y*.245f,q-Y*.245f,.15f,.512f);
                g.Quad("renderCoat",0xb6b3a9,p-Y*.49f,q-Y*.49f,V(-3,.0f+4.90f,q.z),V(-3,4.9f,p.z));
                g.Beam("enamel",white,Point(j,12.69f),Point(j+1,12.69f),.33f,.31f);
                g.Quad("zinc",0x7c8789,Point(j+1,12.81f),Point(j,12.81f),V(-3,12.81f,p.z),V(-3,12.81f,q.z));
            }
            g.Place(t,"Tianze_Bow");
            DiningGallery();DiningEntry();
            w.Change(45,(s,p,c)=>true,p=>p+Y*(4.7f*Clamp01((p.y-12)/8)));
            t=Frame("天润楼 · 教工餐厅内退门廊",858,727.72f,90);
            w.Cut(43,t,BoxLimits(-2.56f,-.3f,-1,5.22f,4.1f,3.35f));
            w.Cut(44,t,BoxLimits(.32f,-.3f,-5,5.24f,4.44f,3.35f));
            w.Change(48,(s,p,c)=>s!=0,p=>p+V(3.32f,.36f,4.55f));
            g=new GardenMesh();
            Block(g,"ashlar",0xdcdad2,1.31f,2.09f,3.48f,8.07f,4.2f,.25f);
            Block(g,"ashlar",0xe1ded5,-2.55f,2.01f,1.665f,.19f,4.18f,3.37f);
            // Retain the back wall across the former door. The new leaves face
            // west at the right end of the landing, beside a full-height splayed jamb.
            Block(g,"ashlar",0xe1ded5,5.45f,2.4f,1.73f,.72f,4.86f,3.59f);
            Block(g,"renderCoat",white,1.285f,4.083f,1.52f,7.91f,.145f,3.91f);
            Block(g,"ashlar",0xdbd9d0,2.88f,4.471f,1.64f,4.9f,.66f,3.54f);
            var start=V(2.426f,0,-5.06f);var end=V(5.1f,0,-.08f);
            var along=end-start;
            var inward=Vector3.Cross(Y,along).normalized;
            void Return(string mat,int color,float lo,float hi,float thickness){
                g.Oriented(mat,color,(start+end)*.5f+Y*((lo+hi)/2)+inward*(thickness/2),
                           along*.504f,Y*((hi-lo)/2),inward*(thickness/2));
            }
            // Close the cut edges of the original annular slab with a continuous soffit.
            Block(g,"renderCoat",0xdedcd6,2.86f,4.477f,-2.49f,5.12f,.14f,5.11f);
            Block(g,"ashlar",0xdfddd5,.33f,4.637f,-2.49f,.14f,.442f,5.11f);
            Block(g,"alloy",0x777b7d,2.426f,2.37f,-5.011f,.139f,4.29f,.118f);
            Block(g,"granite",0x908d85,2.426f,.165f,-5.014f,.29f,.292f,.178f);
            Return("ashlar",0xd7d5cc,0,4.81f,.36f);
            Return("granite",0x989891,.04f,.314f,.40f);
            g.Beam("granite",0x969187,start+Y*.15f,end+Y*.15f,.095f,.29f);
            Block(g,"ashlar",0xd7d5cc,5.72f,2.4f,-2.53f,1.24f,4.82f,5.1f);
            for(int i=0;i<20;i++)
                w.Rect(853+i*.25f,730.16f+i*.134f,853.25f+i*.25f,734.05f);
            w.Rect(858,732.82f,861.5f,734.05f);
            w.Strip(new(852.94f,730.146f),new(857.92f,732.82f),.17f);
            for(int i=0;i<4;i++)Label(g,i,0x9f413b,-3.93f,7.27f-1.42f*i,-.142f);
            // Suspended lightbox below the soffit, with room for its two hangers.
            foreach(float x in new[]{2.30f,4.40f})
                Block(g,"alloy",steel,x,3.883f,1.242f,.051f,.279f,.072f);
            Block(g,"alloy",0x384c64,3.35f,3.466f,1.247f,2.876f,.675f,.164f);
            Block(g,"luminous",0x1256a3,3.35f,3.466f,1.148f,2.772f,.61f,.036f);
            Label(g,22,white,3.35f,3.273f,1.116f,"opal",.89f);
            foreach(float x in new[]{-1.42f,1.43f,4.16f}){
                var p=V(x,4.02f,.422f);
                g.Stem("alloy",steel,p,p-Y*.074f,.164f,.141f,16,true);
                g.Stem("opal",white,p-Y*.075f,p-Y*.095f,.129f,.124f,16,true);
            }
            // A recessed entry with a level landing and a narrow left-hand ramp.
            const float left=-2.449f, joint=-1.253f, right=4.55f;
            const float x0=858f, z0=727.72f, rise=.44f, run=3.6f;
            Block(g,"granite",0xa8a092,1.32f,.209f,1.635f,7.57f,.427f,3.49f);
            for(int i=0;i<12;i++)for(int j=0;j<6;j++)
                Block(g,"slab",0xafa79d,1.32f+(i-5.5f)*.629f,.421f,.181f+j*.581f,.623f,.038f,.575f);
            w.Rect(857.887f,725.279f,861.15f,732.72f,440);
            for(int j=1;j<3;j++){
                float h=rise-.11f*j,d=.11f+j*.355f;
                float p=(joint+right)*.5f;
                Block(g,"granite",0x8e8882,p,(h-.032f)*.5f,-d+.1775f,right-joint,h-.032f,.355f);
                for(int i=0;i<4;i++)
                    Block(g,"slab",stone,p+(i-1.5f)*(right-joint)/4,h-.0235f,-d+.1775f,(right-joint)/4-.004f,.047f,.351f);
                for(int line=0;line<3;line++)
                    Block(g,"iron",0x64615c,p,h+.001f,-d+.025f+line*.019f,right-joint,.003f,.008f);
                w.Rect(x0-d,z0+joint,x0-d+.3549f,z0+right,RoundToInt(h*1000));
            }
            Vector3 Grade(float x,float f)=>V(x,Lerp(.112f,rise,f),-.11f-run*(1-f));
            // Model the stone return at both sides so the slope is solid from ground level.
            for(int k=0;k<18;k++){
                float u=k/18f,v=(k+1)/18f;
                var a=Grade(left,u);var b=Grade(left,v);
                var c=Grade(joint,v);var d=Grade(joint,u);
                g.Quad("granite",0x96928e,a,b,c,d,k%3==0?.914f:1);
                Vector3 Toe(Vector3 p)=>V(p.x,.031f,p.z);
                g.Quad("granite",stone,b,a,Toe(a),Toe(b));
                g.Quad("granite",stone,d,c,Toe(c),Toe(d));
                if(k%3==0)g.Beam("iron",steel,a,d,.013f,.004f);
                w.Rect(x0+a.z,z0+left,x0+b.z,z0+joint,RoundToInt(500*(a.y+b.y)));
            }
            var l=Grade(left,0);var r=Grade(joint,0);
            g.Quad("granite",stone,l,r,r-Y*.108f,l-Y*.108f);
            w.Strip(new Vector2(857.98f,725.17f),new Vector2(861.31f,725.17f),.132f);
            w.Strip(new Vector2(857.93f,732.87f),new Vector2(861.31f,732.87f),.15f);
            w.Rect(861.2f,725.15f,861.55f,733.5f);
            g.Place(t,"Staff_Dining");
            t=Frame("一食堂北侧 · 绿化与回收房",834.8f,714.43f);
            g=new GardenMesh();
            RecyclingBooth(t,g);
            int tree=0;
            foreach(float x in new[]{-19.82f,-10.06f,-.91f}){
                Block(g,"gardenKerb",stone,x,.187f,5.33f,8.61f,.244f,4.04f);
                Block(g,"meadow",0x89844e,x,.317f,5.33f,8.35f,.048f,3.87f);
                for(int m=0;m<75;m++){
                    var q=V(x+F(-4f,4f),.35f,F(3.56f,7.11f));
                    g.Spray(q,X*F(.09f,.25f),Z*F(.08f,.19f),Y,m%2==0?0x9b7548:0xb28b5c,1,.87f);
                }
                for(int j=-3;j<=3;j++)Plant(t,x+1.09f*j,4.28f,1.47f,.79f,1.33f,1,.34f);
                for(int j=-1;j<=1;j+=2)
                    VergeTree(t,V(x+2.51f*j,.336f,5.92f),tree++%5,F(.608f,.79f),F(.81f,.994f));
                w.Rect(830.5f+x,707.1f,839+x,711.12f);
            }
            g.Place(t,"Dining_Green");
        }
        void Training(){
            for(int i=0;i<3;i++)RestoreSouth(i);
            // Bring the two existing full-height supports to the tangent points of the round landings.
            w.Change(16,(slot,p,c)=>true,p=>{
                if(Vector2.Distance(new(p.x,p.z),new(930.94f,616.19f))<.74f)p+=V(2.72f,0,-3.02f);
                if(Vector2.Distance(new(p.x,p.z),new(943.91f,622.92f))<.74f)p+=V(-1.88f,0,-3.77f);
                return p;
            });
            GalleryReturns();
            var end=Frame("文博楼 · 南廊平台柱头",941.86f,610.94f);
            var joints=new GardenMesh();
            foreach(var p in new[]{V(-8.20f,0,-2.23f),V(.17f,0,-8.21f)}){
                for(int j=0;j<3;j++){
                    float h=4.338f+j*4.9f;
                    joints.Stem("granite",stone,p+Y*h,p+Y*(h+.55f),.64f,.77f,24,true);
                    joints.Beam("renderCoat",white,p+Y*(h+.31f),p*.785f+Y*(h+.31f),1.16f,.62f);
                }
                w.Disc(941.86f+p.x,610.94f-p.z,.764f);
            }
            // The south landings have a timber slat soffit with strip lights. Tie the
            // two columns into the outer nose at each surveyed floor, including the roof.
            var facing=V(-.7071068f,0,-.7071068f);
            var side=V(-.7071068f,0,.7071068f);
            for(int level=0;level<4;level++){
                float h=level<3?4.319f+4.9f*level:18.659f;
                var center=V(.094f,h,.085f);
                int lining=level==0?0x999187:0x745041;
                const float radius=7.842f;
                for(int j=0;j<48;j++){
                    Vector3 Pt(int i){
                        float a=i*PI/48;
                        return center+radius*(side*Cos(a)+facing*Sin(a));
                    }
                    var from=Pt(j);var to=Pt(j+1);
                    joints.Triangle("enamel",lining,center,from,to);
                    if(level<3){
                        joints.Quad("renderCoat",0xbab6ab,to,from,from+Y*.764f,to+Y*.764f);
                        joints.Beam("alloy",0x7f8583,from+Y*.416f,to+Y*.416f,.032f,.032f);
                    }
                }
                if(level>0)for(int j=-51;j<=51;j++){
                    float along=j*.148f;
                    var p=center+along*side-Y*.041f;
                    float endR=Sqrt(7.74f*7.74f-along*along);
                    joints.Beam("enamel",j%3==0?0xa87b5f:0x956749,p,p+endR*facing,.086f,.076f);
                }
                for(int i=-1;i<=1;i++){
                    var p=center+facing*(i==0?5.244f:4.8f)+side*(i*3.033f)-Y*.103f;
                    joints.Beam("alloy",steel,p-facing*1.344f,p+facing*1.344f,.207f,.085f);
                    joints.Beam("opal",level==0?0xffe9be:0xf3f8ff,p-facing*1.275f-Y*.074f,
                                p+facing*1.275f-Y*.074f,.14f,.073f);
                }
            }
            joints.Place(end,"Wenbo_Joints");
        }

    }
}
