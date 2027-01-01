using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static CampusViews;
public static partial class CampusBuild {

    public static void LibrarySouth(){
        var scene=EditorSceneManager.OpenScene(main);
        var campus=GameObject.Find("常州信息职业技术大学").transform;
        const string group="15 图书馆南岸与侧门";
        var old=campus.Find(group);
        var fly=Camera.main.GetComponent<CampusFly>();
        int original=fly.landscaping.Length;
        if(old){
            original=int.Parse(old.GetChild(0).name.Split(' ').Last());
            UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        var site=Add(group,campus);
        Add("原有漫游分区 "+original,site);
        var w=new SurveyRepairs(campus,site,JsonUtility.FromJson<Data>(File.ReadAllText(root+"Layout.json")));
        random=new System.Random(40193);
        var work=new CampusRevision(w,null);
        work.Entrances();
        InitShrubs();
        work.LibraryBank();
        fly.landscaping=fly.landscaping.Take(original).Concat(w.patches).ToArray();
        EditorUtility.SetDirty(fly);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,main))throw new Exception(main);
        AssetDatabase.SaveAssets();
        LibraryCheck();
    }
    // Update only the new wall in an already landscaped scene.
    public static void CourtNorthWall(){
        var scene=EditorSceneManager.OpenScene(main);
        var campus=GameObject.Find("常州信息职业技术大学").transform;
        var site=campus.Find("15 图书馆南岸与侧门");
        if(!site)throw new InvalidOperationException("Missing courtyard group");
        var w=new SurveyRepairs(campus,site,JsonUtility.FromJson<Data>(File.ReadAllText(root+"Layout.json")));
        var old=site.Find(CampusRevision.NorthWallName);
        if(old)UnityEngine.Object.DestroyImmediate(old.gameObject);
        new CampusRevision(w,null).NorthWall();
        var fly=Camera.main.GetComponent<CampusFly>();
        fly.landscaping=fly.landscaping.Concat(w.patches.Where(p=>!fly.landscaping.Contains(p))).ToArray();
        EditorUtility.SetDirty(fly);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,main))throw new Exception(main);
        AssetDatabase.SaveAssets();
        CourtCheck();
    }
    sealed partial class CampusRevision {
        string SouthId(int i)=>w.data.rows[i].id+"_south";
        Mesh Prior(int i,string suffix="_revised")=>Read<Mesh>("Gardens/"+w.data.rows[i].id+suffix+".asset");
        static void FilterFaces(Mesh mesh,Func<int,int,int,bool> omit){
            for(int slot=0;slot<mesh.subMeshCount;slot++){
                var tri=mesh.GetTriangles(slot);var keep=new List<int>(tri.Length);
                for(int j=0;j<tri.Length;j+=3){
                    if(omit(tri[j],tri[j+1],tri[j+2]))continue;
                    keep.Add(tri[j]);keep.Add(tri[j+1]);keep.Add(tri[j+2]);
                }
                mesh.SetTriangles(keep,slot,false);
            }
        }
        void SaveSouth(int i,Mesh m){
            m.name=SouthId(i);m.RecalculateBounds();
            var f=w.Node(i);
            f.sharedMesh=GardenMesh.Persist(GardenMesh.folder+m.name+".asset",m);
            EditorUtility.SetDirty(f);
        }
        public void Entrances(){
            for(int j=0;j<3;j++)DiscHall(j+9,j==2?660:676.5f,461.9f+j*58);
            SideEntry(45,841.6f,774.92f,90,Prior(45),"Tower");
            SideEntry(4,702.61f,605.69f,99.57f,w.Source(4),"West");
            SideEntry(4,879.39f,605.69f,-99.57f,w.Node(4).sharedMesh,"East");
            var t=Frame("行政楼 · 天井南翼首层补墙",613,392.95f,180);
            var g=new GardenMesh();
            Block(g,"ashlar",0xd2d0c2,0,2.17f,.134f,18.15f,4.4f,.37f);
            Block(g,"granite",0x928f87,0,.151f,-.069f,18.15f,.304f,.09f);
            foreach(float z in new[]{375,391}){
                var p=V(4.5f,.06f,z-392.95f);
                g.Stem("enamel",0xd8d6c8,p,p+Y*4.28f,.305f,.305f,16,true);
                g.Stem("granite",0xaaa9a3,p,p+Y*.255f,.36f,.36f,16,true);
                w.Disc(608.5f,z,.4f);
            }
            g.Place(t,"Atrium_Infill");
            w.Rect(604,392.83f,622.02f,393.28f);
            NorthWall();
        }
        public const string NorthWallName="行政楼 · 天井北翼首层补墙";
        public void NorthWall(){
            // Follow the entire north facade, including the bays under the deck.
            // The passage east of the return at x=645.2 remains open.
            const float west=604.04f,east=645.2f,face=372.31f;
            var t=Frame(NorthWallName,(west+east)*.5f,face);
            var g=new GardenMesh();
            Block(g,"ashlar",0xd2d0c2,0,2.17f,.185f,east-west,4.4f,.37f);
            Block(g,"granite",0x928f87,0,.151f,-.018f,east-west,.304f,.09f);
            g.Place(t,"Atrium_North_Infill");
            w.Rect(west,face-.37f,east,face+.06f);
            // The old upper landing was still sampled at ground level here.
            w.Rect(east+.23f,371.45f,649.61f,372.17f,-9);
            w.Rect(east+.23f,372.18f,649.61f,373.85f,92);
        }
        void DiscHall(int id,float x,float z){
            var t=Frame("实训楼 "+(char)('A'+id-9)+" 座 · 圆廊内凹门厅",x,z,180);
            DiscShell(t,id);
            DiscFront(t,id);
            w.Rect(x-5.02f,z-2.9f,x+5.02f,z+2.28f,139);
            w.Rect(x-5.12f,z+2.33f,x+5.12f,z+2.56f);
        }
        void DiscShell(Transform t,int id){
            var f=w.Node(id);
            var src=UnityEngine.Object.Instantiate(Prior(id));
            var mat=t.worldToLocalMatrix*f.transform.localToWorldMatrix;
            var v=src.vertices;var col=src.colors32;
            // Only remove the brown portal, lettering and lintel. Its upper edge
            // intersects the circular balcony which stays at its original height.
            FilterFaces(src,(a,b,c)=>{
                var p=mat.MultiplyPoint3x4((v[a]+v[b]+v[c])/3);
                if(Abs(p.x)>9||p.z>3.45f||p.z< -4||p.y>4.94f)return false;
                var k=col[a];int rgb=k.r+(k.g<<8)+(k.b<<16);
                return p.z< -3.26f||rgb==0x405a76||rgb==0x394d68||rgb==0x1e2d41;
            });
            CampusCut.Carve(f,src,t,SouthId(id),BoxLimits(-6.3f,-.1f,-3.25f,6.3f,4.169f,6.65f),BoxLimits(-6.7f,0,-.45f,6.7f,4.21f,.22f));
            UnityEngine.Object.DestroyImmediate(src);
        }
        static void DiscFront(Transform t,int id){
            var g=new GardenMesh();
            const float face=2.38f;
            Block(g,"slab",0xbebbb3,0,.073f,.68f,12.61f,.13f,3.56f);
            Block(g,"renderCoat",0xe4e0d6,0,4.085f,1.87f,12.6f,.192f,4.7f);
            for(int i=-5;i<=5;i++)
                Block(g,"joint",0x918e83,i*1.1f,3.988f,1.03f,.012f,.012f,2.8f);
            for(int i=-2;i<=2;i++){
                var p=V(i*2.2f,3.985f,.62f);
                g.Stem("alloy",steel,p-Y*.058f,p,.174f,.174f,20,true);
                g.Stem("opal",white,p-Y*.081f,p-Y*.054f,.145f,.145f,20,true);
            }
            foreach(int s in new[]{-1,1}){
                Block(g,"ashlar",0xd1ccbf,s*5.69f,2.02f,3.14f,1.28f,4.09f,1.79f);
                // Return the jambs along the original 8.6 m cylinder.
                for(int j=0;j<9;j++){
                    Vector3 Arc(int n){
                        float u=5.08f+n*.15f;
                        return V(u*s,2.037f,9.1f-Sqrt(8.6f*8.6f-u*u));
                    }
                    g.Beam("ashlar",0xd2d0c2,Arc(j),Arc(j+1),.29f,4.12f);
                }
            }
            EntryGlass(t,g,"Disc_"+id,10.17f,face,4.01f,8,StepRise*5);
            if(t)g.Place(t,"Rotunda_"+id);
            else g.Save("Rotunda_"+id);
        }
        void SideEntry(int id,float x,float z,float yaw,Mesh source,string name){
            bool lib=id==4;
            var t=Frame(!lib?"第一食堂 · 塔楼小门":"图书馆 · "+(x>791?"东":"西")+"侧小门",x,z,yaw);
            var g=new GardenMesh();float width=lib?7.02f:2.57f,h=lib?3.82f:3.39f;
            CampusCut.Carve(w.Node(id),source,t,SouthId(id),BoxLimits(-width/2,0,-.81f,width/2,h,4.14f));
            foreach(int s in new[]{-1,1})
                Block(g,"ashlar",0xd1cebf,s*(width*.5f-.076f),h*.5f,.209f,.165f,h,.71f);
            Block(g,"ashlar",0xd1cebf,0,h-.074f,.2f,width,.16f,.73f);
            float depth=lib?3.04f:1.33f;
            Block(g,"slab",0xd5d1c8,0,.068f,.46f-depth*.5f,width,.14f,depth);
            EntryGlass(t,g,name,width-.29f,.43f,h-.146f,lib?6:2);
            g.Place(t,"SideDoor_"+name);
            Threshold(w,new(x,z),yaw,width,depth);
        }
        static void EntryGlass(Transform t,GardenMesh g,string name,float width,float face,float h,int cells,float lift=0){
            var glass=new GardenMesh();
            DisplayWindow(g,glass,0,.138f+lift,face,width,h,cells,true);
            if(t)PorchGlass(t,glass,"Recessed_Glass_"+name);
            else glass.Save("Recessed_Glass_"+name);
            const int blue=0x1e4168;
            Block(g,"alloy",black,0,Lerp(.138f+lift,h,.816f),face-.026f,width,.136f,.162f);
            Block(g,"enamel",blue,0,1.305f+lift,face-.066f,width,.123f,.014f);
            for(int i=0;i<cells;i++){
                float u=width*((i+.5f)/cells-.5f);
                Block(g,"enamel",white,u,1.306f+lift,face-.077f,.16f,.021f,.01f);
            }
            const float depth=3.36f;
            Block(g,"foyerTile",0xe4e1d7,0,.072f+lift,face+depth/2,width+.04f,.132f,depth);
            Block(g,"foyerWall",white,0,h+.019f,face+depth/2,width+.04f,.081f,depth);
            Block(g,"foyerWall",0xbab9b4,0,h/2,face+depth,width+.08f,h,.14f);
            foreach(int s in new[]{-1,1}){
                Block(g,"foyerWall",0xb7b6ad,s*(width/2+.048f),h/2,face+depth/2,.118f,h,depth);
                Block(g,"foyerStone",blue,s*width*.33f,h*.5f,face+depth-.105f,width*.072f,h,.092f);
            }
            Block(g,"foyerStone",blue,0,h*.631f,face+depth-.09f,width,.084f,.031f);
            if(cells>2){
                float back=face+depth-.185f;
                Block(g,"foyerStone",0x4e5d68,0,1.38f+lift,back,2.28f,2.65f,.151f);
                Block(g,"foyerWall",0x909fa5,0,1.35f+lift,back-.082f,2.08f,2.42f,.062f);
                Block(g,"alloy",steel,0,1.35f+lift,back-.128f,.044f,2.45f,.033f);
                foreach(int s in new[]{-1,1}){
                    Block(g,"foyerStone",0x25446a,s*width*.412f,1.96f+lift*.5f,back,width*.105f,1.5f,.087f);
                    for(int i=0;i<6;i++)Block(g,"foyerWall",white,s*width*.412f,2.43f+lift*.5f-.16f*i,back-.05f,width*(i==0?.055f:.078f),i==0?.07f:.029f,.018f);
                }
            }
            for(int i=0;i<2;i++)Block(g,"opal",white,0,h-.054f,face+.91f+1.47f*i,width*.81f,.06f,.141f);
        }

        static Vector3 ToSite(Vector3 v){
            var p=v/Scale;
            return V(p.x+727,p.y,561-p.z);
        }
        void RiverTrees(){
            // Each imported crown has its own range in the leaf submesh.
            // Translate both ranges as one so the crown stays on its original trunk.
            var moves=new (int id,int a,int b,int c,int d,float x,float z,float u,float v)[]{
                (71,18964,19360,81584,81868,695.7800f,643.6837f,690f,650.6f),
                (71,19756,20152,82144,82428,703.4000f,643.3542f,701f,650.6f),
                (71,20152,20548,82428,82712,711.0200f,640.3509f,709f,652.5f),
                (71,20944,21340,82988,83272,718.6400f,643.7567f,715f,653.9f),
                (71,21736,22132,83556,83840,726.2600f,642.5066f,725f,650.3f),
                (71,22528,22924,84116,84400,733.8800f,641.1008f,735f,652.4f),
                (71,23320,23716,84676,84960,741.5000f,642.8968f,742f,650.2f),
                (71,24112,24508,85236,85520,749.1200f,643.3961f,748f,655f),
                (71,24904,25300,85796,86080,756.7400f,643.6059f,756f,654f),
                (71,25696,26092,86364,86648,764.3600f,640.4118f,766f,652.4f),
                (71,27280,27676,87492,87776,832.9400f,641.2141f,832f,648.9f),
                (71,28072,28468,88060,88344,840.5600f,643.6637f,840f,647.6f),
                (71,28468,28864,88344,88628,848.1800f,642.0607f,848f,646.2f),
                (73,14212,14520,26468,26640,805.0000f,651.0000f,808f,655f),
                (75,20372,20768,92816,93092,703.2988f,632.4280f,727f,656f),
                (76,30316,30712,69356,69632,874.2263f,631.7829f,876.4f,636.7f),
                (76,41668,41756,78436,78712,900.6674f,626.2194f,899f,635.4f),

            };
            foreach(var group in moves.GroupBy(q=>q.id)){
                int id=group.Key;
                var m=UnityEngine.Object.Instantiate(id==71?w.Source(id):Prior(id,"_infill"));
                var ps=m.vertices;
                foreach(var q in group){
                    Vector3 delta=At(q.u,q.v)-At(q.x,q.z);
                    for(int j=q.a;j<q.b;j++)ps[j]+=delta;
                    for(int j=q.c;j<q.d;j++)ps[j]+=delta;
                    w.Disc(q.x,q.z,1.12f,-9);
                    w.Disc(q.u,q.v,.56f);
                }
                m.vertices=ps;SaveSouth(id,m);
            }
            var cedar=w.campus.GetComponentsInChildren<Transform>().Single(o=>o.name=="雪松 150");
            cedar.position=At(899,635.4f);
            var mulch=UnityEngine.Object.Instantiate(Prior(394,"_infill"));
            var mat=w.Node(394).transform;
            var pts=mulch.vertices;
            FilterFaces(mulch,(a,b,c)=>{
                var p=ToSite(mat.TransformPoint((pts[a]+pts[b]+pts[c])/3));
                if(p.x<682||p.x>920||p.z<620||p.z>653)return false;
                foreach(var q in moves)if((p.x-q.x)*(p.x-q.x)+(p.z-q.z)*(p.z-q.z)<3.6f)return true;
                return false;
            });
            SaveSouth(394,mulch);
            var bushes=UnityEngine.Object.Instantiate(Prior(81,"_infill"));
            var bush=w.Node(81).transform;
            var leaves=bushes.vertices;
            for(int j=0;j<leaves.Length;j+=56){
                var p=ToSite(bush.TransformPoint((leaves[j]+leaves[j+1]+leaves[j+2]+leaves[j+3])*.25f));
                if(p.x<683||p.x>920||Abs(p.z-CampusWalk.LibraryRoadZ(p.x))>3.92f)continue;
                for(int k=j;k<j+56;k++)leaves[k]-=Z*(CampusWalk.LibraryRoadZ(p.x)+6.22f-p.z)*Scale;
            }
            bushes.vertices=leaves;SaveSouth(81,bushes);
            var fixtures=UnityEngine.Object.Instantiate(Prior(68,"_revised_noTileBenches"));
            var original=w.Node(68).transform;
            var pv=fixtures.vertices;
            for(int j=0;j<pv.Length;j++){
                var p=ToSite(original.TransformPoint(pv[j]));
                if(p.x<769||p.x>813||p.z<644||p.z>646)continue;
                pv[j]+=V(Sign(p.x-791)*6,.183f,9f)*Scale;
            }
            fixtures.vertices=pv;SaveSouth(68,fixtures);
        }
        public void LibraryBank(){
            RiverTrees();
            var t=Frame("图书馆南岸 · 林荫座椅与东西支路",791,640);
            var g=new GardenMesh();
            Vector3 P(float x,float z,float h)=>V(x-791,h,640-z);
            const int road=0x494f54,edging=0xbcbab0;
            void Edge(Vector3 a,Vector3 b){
                g.Beam("granite",edging,a-Y*.085f,b-Y*.085f,.148f,.24f);
            }
            foreach(int side in new[]{-1,1}){
                float start=side<0?682.65f:802.05f,end=side<0?779.95f:920.41f;
                float Level(float x)=>Lerp(.012f,.149f,Clamp01(Min(x-682.65f,920.41f-x)/1.15f));
                int count=CeilToInt(end-start);
                for(int j=0;j<count;j++){
                    float a=Lerp(start,end,(float)j/count),b=Lerp(start,end,(j+1f)/count);
                    float l=CampusWalk.LibraryRoadZ(a),r=CampusWalk.LibraryRoadZ(b);
                    Vector3 A(float d)=>P(a,l+d,Level(a));Vector3 B(float d)=>P(b,r+d,Level(b));
                    g.Quad("asphalt",road,A(-2.5f),B(-2.5f),B(2.5f),A(2.5f));
                    foreach(int s in new[]{-1,1})Edge(A(s*2.53f),B(s*2.53f));
                    w.Strip(new(a,l),new(b,r),2.52f,RoundToInt(Level((a+b)/2)*1000));
                }
                float wing=side<0?699:806.5f,last=side<0?775.5f:883;
                float Wall(float x)=>633.05f-.16857f*Abs(x-791);
                Vector3 Grass(float x,bool front)=>P(x,front?CampusWalk.LibraryRoadZ(x)-2.56f:Wall(x),.183f);
                for(float x=wing;x<last;x++){
                    float b=Min(x+1,last);
                    g.Quad("lawn",0x8da75d,Grass(x,false),Grass(b,false),Grass(b,true),Grass(x,true));
                    w.Rect(x,Wall(x)+.25f,b,CampusWalk.LibraryRoadZ(x)-2.59f,183);
                }
                foreach(float x in new[]{wing,last})Edge(Grass(x,false),Grass(x,true));
                // Follow the wing glazing with a low interrupted hedge, no canopy.
                for(float x=wing+2;x<last-1;x+=1.19f){
                    float z=Wall(x)+2.71f;
                    int i=FloorToInt((x-wing)/1.19f);
                    if(i%16>=13)continue;
                    Plant(t,x-791,640-z,1.54f,.67f+.12f*Cos(i),1.45f,i%16<3?2:1,.181f);
                    if(i%16<8)Plant(t,x-791,639-z,1.38f,.42f,1.09f,3,.181f);
                }
                float center=791+side*22;
                w.Rect(center-5.2f,635.1f,center+5.2f,636.9f);
                float x0=side<0?775.5f:802.05f,x1=side<0?779.95f:806.5f;
                g.Quad("slab",0xd1cec6,P(x0,638,.135f),P(x1,638,.135f),
                    P(x1,CampusWalk.LibraryRoadZ(x1)-2.51f,.135f),P(x0,CampusWalk.LibraryRoadZ(x0)-2.51f,.135f));
                w.Rect(x0,639.42f,x1,642.18f,135);
            }
            // The stone balustrades, bank profile and existing water stay in place.
            float Bridge(float z){
                if(z<648)return .149f;
                if(z<652)return Lerp(.149f,.561f,(z-648)/4);
                if(z<=686)return .561f;
                return Lerp(.561f,.139f,(z-686)/4);
            }
            for(float z=642.5f;z<690;z+=.5f){
                float b=z+.5f;
                Vector3 L(float q)=>P(779.95f,q,Bridge(q));Vector3 R(float q)=>P(802.05f,q,Bridge(q));
                g.Quad("asphalt",road,L(z),R(z),R(b),L(b));
                if(z>=647.5f&&z<652){Edge(L(z),L(b));Edge(R(z),R(b));}
                if(z>=643.5f)w.Rect(779.98f,z,802.02f,b,RoundToInt(1000*Bridge(z+.25f)));
            }
            g.Place(t,"South_Asphalt");
            var seats=w.campus.GetComponentsInChildren<MeshFilter>().Where(f=>f.sharedMesh&&f.sharedMesh.name=="SlatBench"&&f.transform.parent.name.StartsWith("北岸草坪")).ToList();
            if(seats.Count!=12)throw new Exception("Check existing bench count "+seats.Count);
            foreach(var seat in seats){
                // Backrest is on +Z. Keep the user's individual bank tangents.
                if(seat.transform.forward.z>0)seat.transform.Rotate(0,180,0,Space.World);
                seat.transform.parent.name=seat.transform.parent.name.Replace("朝湖","朝图书馆");
                var p=ToSite(seat.transform.position);
                var d=seat.transform.right;
                w.Strip(new(p.x-d.x,p.z+d.z),new(p.x+d.x,p.z-d.z),.39f);
            }
        }
}}
