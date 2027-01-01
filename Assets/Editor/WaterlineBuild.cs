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

    const string LakeGroup="20 水岸、林下步道与门前铺地";
    public static void WaterlineBuild(){
        var scene=EditorSceneManager.OpenScene(main);
        var campus=GameObject.Find("常州信息职业技术大学").transform;
        var fly=Camera.main.GetComponent<CampusFly>();
        int original=fly.landscaping.Length;
        var old=campus.Find(LakeGroup);
        if(old){
            original=int.Parse(old.GetChild(0).name.Split(' ').Last());
            UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        var oldRail=campus.Find(SurveyGroup).Find("河湖 · 自然土坡与白柱绿栏");
        if(oldRail)UnityEngine.Object.DestroyImmediate(oldRail.gameObject);
        var site=Add(LakeGroup,campus);
        Add("原有漫游分区 "+original,site);
        var w=new SurveyRepairs(campus,site,JsonUtility.FromJson<Data>(File.ReadAllText(root+"Layout.json")));
        ExistingPlants(campus);
        random=new System.Random(231128);
        using(var f=new BinaryReader(File.OpenRead(dataFolder+"Waterline.bytes"))){
            if(f.ReadInt32()!=20261231)throw new InvalidDataException("Shore survey version");
            var shore=new Waterline(w,f);
            shore.Rebuild();
            if(f.BaseStream.Position!=f.BaseStream.Length)throw new InvalidDataException("Trailing shore data");
        }
        // Retain entrances, seats, the two garden courts and all other prior marks.
        fly.landscaping=fly.landscaping.Take(original).Concat(w.patches).ToArray();
        EditorUtility.SetDirty(fly);
        NavigationAudit();
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,main))throw new Exception(main);
        Debug.Log("CAMPUS_WATERLINE_SAVED marks="+w.patches.Count);
    }

    sealed partial class Waterline {
        readonly SurveyRepairs w;
        readonly BinaryReader f;
        public Waterline(SurveyRepairs repairs,BinaryReader data){w=repairs;f=data;}
        Vector2 Pair()=>new Vector2(f.ReadSingle(),f.ReadSingle());
        Vector2[] Line(){
            var p=new Vector2[f.ReadInt32()];
            for(int i=0;i<p.Length;i++)p[i]=Pair();
            return p;
        }
        // Stone, joints and the bank meshes all share this local origin.
        static Vector3 Plan(Vector2 p,float y)=>V(p.x-730,y,500-p.y);
        Transform Frame(string name)=>LocalFrame(name,w.site,730,500);
        static bool Bridge(Vector2 p)=>p.y>629 && (Abs(p.x-679)<6.5f||Abs(p.x-791)<12||Abs(p.x-924)<7||Abs(p.x-1032)<6.5f);
        string Label(int id)=>w.data.rows[id].id+"_waterline";
        void Replace(int i,Mesh mesh,bool persisted=false){
            mesh.name=Label(i);mesh.RecalculateBounds();
            var node=w.Node(i);
            node.sharedMesh=persisted?mesh:GardenMesh.Persist(GardenMesh.folder+mesh.name+".asset",mesh);
            EditorUtility.SetDirty(node);
        }
        void Turf(){
            var before=Read<Mesh>("Gardens/Site_000_revised.asset");
            int n=f.ReadInt32()*3;
            var dst=new Mesh();
            var vertices=new Vector3[n+16];
            var normals=new Vector3[n+16];var uv=new Vector2[n+16];var tint=new Color32[n+16];
            var ix=new int[n+24];
            var inv=w.Node(102).transform.worldToLocalMatrix;
            for(int j=0;j<n;j++){
                var p=Pair();
                vertices[j]=inv.MultiplyPoint3x4(At(p.x,p.y,-.009f));
                ix[j]=j;normals[j]=Y;uv[j]=Vector2.up;tint[j]=new Color32(41,63,17,255);
            }
            // The vertical perimeter skirts are unrelated to the two basins.
            int start=before.vertexCount-16;
            Array.Copy(before.vertices,start,vertices,n,16);
            Array.Copy(before.normals,start,normals,n,16);
            Array.Copy(before.colors32,start,tint,n,16);
            Array.Copy(before.uv,start,uv,n,16);
            var side=before.triangles;
            for(int j=0;j<24;j++)ix[n+j]=side[side.Length-24+j]-start+n;
            dst.vertices=vertices;dst.normals=normals;dst.colors32=tint;dst.uv=uv;dst.triangles=ix;
            Replace(102,dst);
        }
        Vector2[][] Surface(){
            int n=f.ReadInt32();
            var inv=w.Node(112).transform.worldToLocalMatrix;
            var v=new Vector3[n];var uv=new Vector2[n];var bed=new Vector3[n];
            for(int j=0;j<n;j++){
                var p=Pair();v[j]=inv.MultiplyPoint3x4(At(p.x,p.y,-.335f));
                uv[j]=new Vector2(f.ReadSingle(),0);bed[j]=Plan(p,-1.68f);
            }
            var ix=new int[f.ReadInt32()*3];
            for(int j=0;j<ix.Length;j++)ix[j]=f.ReadInt32();
            var dst=new Mesh{vertices=v,normals=Enumerable.Repeat(Y,n).ToArray(),colors32=Enumerable.Repeat(new Color32(255,255,255,255),n).ToArray(),uv=uv,triangles=ix};
            Replace(112,dst);
            var rings=new[]{Line(),Line()};
            var g=new GardenMesh();
            for(int j=0;j<ix.Length;j+=3)
                g.Triangle("bank",0x5e5140,bed[ix[j]],bed[ix[j+1]],bed[ix[j+2]]);
            foreach(var edge in rings)for(int j=0;j<edge.Length;j++){
                var a=edge[j];var b=edge[(j+1)%edge.Length];
                g.Quad("bank",0x554535,Plan(a,-1.75f),Plan(a,-.15f),Plan(b,-.15f),Plan(b,-1.75f));
            }
            var relative=w.Node(111).transform.worldToLocalMatrix*Matrix4x4.TRS(At(730,500),Quaternion.identity,Vector3.one*Scale);
            Replace(111,g.SaveRelativeTo(Label(111),relative),true);
            Debug.Log($"CAMPUS_LAKES faces={ix.Length/3} edges={rings.Sum(t=>t.Length)}");
            return rings;
        }
        void Footways(){
            var names=new[]{"北门东 · 林荫滨水步道","文博 A 座 · 临水小广场","文博 E 座 · 南弯步道","图书馆 · 东门弧形步道","行政楼东侧 · 通文枢路","校友林南 · 接弧廊步道"};
            int count=f.ReadInt32();
            for(int k=0;k<count;k++){
                var edge=Line();
                float minX=edge.Min(v=>v.x),minZ=edge.Min(v=>v.y);
                var g=new GardenMesh();
                void Fill(string key,int tint,float y,bool vary=false){
                    int n=f.ReadInt32();
                    for(int j=0;j<n;j++){
                        var a=Pair();var b=Pair();var c=Pair();
                        float q=vary ? .931f+.089f*PerlinNoise(Floor((a.x+b.x+c.x-3*minX)/1.98f)*1.87f+33.34f,
                            Floor((a.y+b.y+c.y-3*minZ)/1.98f)*2.54f+8.6f):1;
                        g.Triangle(key,tint,Plan(a,y),Plan(b,y),Plan(c,y),q);
                    }
                }
                Fill("joint",0x8f908d,.106f);
                Fill("granite",0xc9c8bd,.125f);
                Fill("granite",0x878a87,.117f);
                Fill("slab",k==0?0xd1cfc5:0xdddcd4,.119f,true);
                for(int j=0;j<edge.Length;j++){
                    var a=edge[j];var b=edge[(j+1)%edge.Length];
                    g.Quad("gardenKerb",0xabaea5,Plan(a,-.081f),Plan(a,.108f),Plan(b,.108f),Plan(b,-.081f));
                }
                g.Place(Frame(names[k]),"Shore_Walk_"+k,false);
            }
        }

        void Transplant(){
            var sources=new Dictionary<int,Mesh>();
            var points=new Dictionary<int,Vector3[]>();
            int n=f.ReadInt32();
            for(int j=0;j<n;j++){
                int id=f.ReadInt32(),start=f.ReadInt32(),size=f.ReadInt32();
                var distance=Pair();
                if(!sources.ContainsKey(id)){
                    string suffix=id switch{71 or 75 or 76 or 81=>"_south",74=>"_infill",77 or 394=>"_dormApproach",101=>"",_=>throw new InvalidDataException("Plant id "+id)};
                    var src=id==101?w.Source(id):Read<Mesh>("Gardens/"+w.data.rows[id].id+suffix+".asset");
                    sources[id]=UnityEngine.Object.Instantiate(src);
                    points[id]=src.vertices;
                }
                var shift=w.Node(id).transform.InverseTransformVector(V(distance.x,0,-distance.y)*Scale);
                for(int i=start;i<start+size;i++)points[id][i]+=shift;
            }
            foreach(var pair in sources){
                pair.Value.vertices=points[pair.Key];
                Replace(pair.Key,pair.Value);
            }
            var byName=w.campus.GetComponentsInChildren<LODGroup>().ToLookup(t=>t.name);
            var used=new HashSet<Transform>();
            int lod=f.ReadInt32();
            for(int i=0;i<lod;i++){
                var label=System.Text.Encoding.UTF8.GetString(f.ReadBytes(f.ReadInt32()));
                var a=Pair();var b=Pair();var from=At(a.x,a.y);var to=At(b.x,b.y);
                var found=byName[label].Select(r=>r.transform).Where(t=>!used.Contains(t))
                    .OrderBy(t=>Min((t.position-from).sqrMagnitude,(t.position-to).sqrMagnitude)).FirstOrDefault();
                if(!found||Min((found.position-from).magnitude,(found.position-to).magnitude)>.028f)
                    throw new InvalidOperationException($"Moved independently {label} {a} -> {b}");
                used.Add(found);found.position=to;EditorUtility.SetDirty(found);
            }
            int stems=f.ReadInt32();
            for(int i=0;i<stems;i++){
                var a=Pair();var b=Pair();
                if(a.y>231&&!(a.x<877&&Abs(a.y-260)<2))
                    w.Disc(a.x,a.y,.72f,-9);
                w.Disc(b.x,b.y,.57f);
            }
            Debug.Log($"CAMPUS_BANK_TREES stems={stems} independent={lod} assets={sources.Count}");
        }
        void Grades(){
            void Bands(int mm){
                int n=f.ReadInt32();
                for(int i=0;i<n;i++){
                    float x=f.ReadSingle(),b=f.ReadSingle(),z=f.ReadSingle();
                    w.Rect(x-.12f,z-.111f,b+.12f,z+.111f,mm);
                }
            }
            Bands(-9);Bands(CampusWalk.Closed);Bands(119);
            // Match the curved north boundary, not the old straight fence.
            var arc=Line();
            for(int k=1;k<arc.Length;k++)w.Strip(arc[k-1],arc[k],.25f);
        }
        void GroundCover(){
            foreach(var b in w.campus.GetComponentsInChildren<CampusInstances>()){
                if(b.prototype.name is "Site_289" or "Site_290" or "Site_293" or "Site_294" or "Site_295")
                    b.bankExclusions=Read<TextAsset>("Planting/Edge_"+b.prototype.name.Substring(5)+".bytes");
                else if(b.prototype.name=="Site_291")b.layout=Read<TextAsset>("Planting/WaterIris.bytes");
                else continue;
                EditorUtility.SetDirty(b);
            }
            var sward=w.campus.GetComponentInChildren<CampusSward>();
            var map=UnityEngine.Object.Instantiate(Read<Texture2D>("Gardens/Mown_Lawn.asset"));
            map.name="Mown_Waterline";
            var raw=map.GetRawTextureData<byte>();
            int count=f.ReadInt32();
            for(int k=0;k<count;k++)raw[f.ReadInt32()]=0;
            map.Apply(false,false);
            sward.distribution=GardenMesh.Persist(GardenMesh.folder+map.name+".asset",map);
            EditorUtility.SetDirty(sward);
        }
        public void Rebuild(){
            Turf();
            var rings=Surface();
            Footways();
            Transplant();
            Grades();
            GroundCover();
            Banks(rings);
            FinishApproaches();
            DryBanks(rings);
        }
        partial void FinishApproaches();

        // Bank cross-section from the planted toe up to the dry verge. A
        // continuous ribbon shares the same station on either side of a bend.
        void Banks(Vector2[][] rings){
            var t=Frame("河湖 · 草坡、白柱绿栏与水生植物");
            int part=0,rails=0,pads=0;
            for(int ri=0;ri<rings.Length;ri++){
                Vector2[] ring=rings[ri];int n=ring.Length;
                Vector2 Out(int i){
                    var d=(ring[(i+1)%n]-ring[i%n]).normalized;
                    return new Vector2(d.y,-d.x);
                }
                Vector2 Miter(int i){
                    var a=Out(i);var b=Out(i+n-1);
                    return (a+b)/Max(1.43f,1+Vector2.Dot(a,b));
                }
                var g=new GardenMesh();
                var emergent=new GardenMesh();
                int blades=0;
                for(int i=0;i<n;i++){
                    var a=ring[i];var b=ring[(i+1)%n];var mid=(a+b)*.5f;
                    var na=Miter(i);var nb=Miter(i+1);
                    Vector3 Pt(float at,float off,float height)=>Plan(Vector2.Lerp(a,b,at)+Vector2.Lerp(na,nb,at)*off,height);
                    float H(Vector2 v)=>PerlinNoise(v.x*.124f+5,v.y*.107f+39);
                    float Bank(Vector2 v)=>Lerp(-.82f,-.53f,H(v));
                    float ux=Bank(a),vx=Bank(b);
                    void Strip(string key,int col,float x,float y,float x2,float y2,bool first=false,bool last=false){
                        var l=Pt(0,first?ux:x,y);var r=Pt(1,first?vx:x,y);
                        var p=Pt(0,last?ux:x2,y2);var q=Pt(1,last?vx:x2,y2);
                        g.Quad(key,col,l,p,q,r,F(.966f,1.024f));
                    }
                    Strip("gardenSoil",0x5d4638,-1.41f,-.775f,-.68f,-.228f,false,true);
                    Strip("gardenSoil",0x776044,-.68f,-.228f,-.32f,-.055f,true);
                    Strip("mulch",0x7f6743,-.32f,-.055f,.014f,.019f);
                    Strip("meadow",0x748942,.014f,.019f,.44f,.086f);
                    Strip("meadow",0x778a42,.44f,.086f,.97f,.079f);
                    Strip("meadow",0x819350,.97f,.079f,1.4f,.027f);
                    Strip("meadow",0x84944f,1.4f,.027f,1.67f,-.055f);
                    if(!Bridge(mid)){
                        rails++;
                        var p=Pt(0,.87f,.08f);var q=Pt(1,.87f,.08f);
                        const int porcelain=0xf5f2e9;
                        foreach(float h in new[]{.164f,.561f})g.Beam("enamel",porcelain,p+Y*h,q+Y*h,.054f,.055f);
                        g.Box("enamel",porcelain,p+Y*.318f,V(.082f,.891f,.082f));
                        g.Box("enamel",porcelain,p+Y*.77f,V(.099f,.051f,.099f));
                        int count=CeilToInt((q-p).magnitude/.176f);
                        for(int j=1;j<count;j++)
                            g.Box("paintedSteel",0x238876,Vector3.Lerp(p,q,j/(float)count)+Y*.372f,V(.036f,.634f,.037f));
                        if(Bridge((b+ring[(i+2)%n])*.5f)){
                            g.Box("enamel",porcelain,q+Y*.318f,V(.082f,.891f,.082f));
                            g.Box("enamel",porcelain,q+Y*.77f,V(.099f,.051f,.099f));
                        }
                        bool formal=(mid.y<245&&mid.x<1059)||(mid.x>670&&mid.x<931&&mid.y>627);
                        bool east=ri==0&&mid.x>1103;
                        float cover=H(mid);
                        if(F()<(formal?.215f:.28f+cover*.336f)){
                            var c=Pt(F(.17f,.83f),.275f,.057f);
                            float high=F(.302f,.757f);
                            Shrub(t,F()<.083f?3:1,c,V(F(.72f,1.45f),formal?high*.78f:high,F(.63f,.98f)),F(0,360));
                        }
                        if(!formal||cover>.46f){
                            for(int j=0;j<(formal?4:10);j++){
                                float off=F(-.32f,.27f);
                                var cp=Pt(F(),off,off*.211f+.002f);
                                g.Spray(cp,X*.127f,Z*.147f,Y,Pick(0x596b2d,0x869042,0x75823f,0x607632),1,.77f);
                            }
                        }
                        // Restrict floating plants to the sheltered sides of the
                        // eastern lake and the inside of the two tributary curves.
                        bool pool=east && ((mid.y>317&&mid.y<533)||(mid.y>584&&mid.y<661));
                        bool creek=ri==1 && ((mid.y>570&&mid.y<652)||(mid.x>341&&mid.x<454));
                        if((pool||creek||mid.y<278&&mid.x>991) && cover>.44f&&F()<.77f){
                            int clusters=pool?4:2;
                            for(int j=0;j<clusters;j++){
                                float deep=pool?Lerp(2.19f,8.5f,Clamp01((cover-.41f)*2.97f)):2.53f;
                                float along=F(.1f,.9f);
                                var root=Pt(along,-F(1.69f,deep),-.321f);
                                int k=PadColony(emergent,root,F(.49f,.91f));
                                blades+=k;pads+=k;
                            }
                        }
                    }
                    if(i%72==71||i+1==n){
                        g.Place(Add("缓坡与栏杆 "+part,t),"Shore_Edge_"+part);
                        if(blades>0)emergent.Place(Add("浮叶群落 "+part,t),"Shore_Pads_"+part,false);
                        part++;blades=0;
                        g=new GardenMesh();emergent=new GardenMesh();
                    }
                }
            }
            Debug.Log($"CAMPUS_WETLAND reaches={part} rails={rails} pads={pads}");
        }
        static int PadColony(GardenMesh g,Vector3 p,float size){
            int n=FloorToInt(size*16);
            float baseRot=F(0,6.28f);
            for(int j=0;j<n;j++){
                float turn=baseRot+j*2.4f;
                var root=p+Radial(turn)*Sqrt((j+.28f)/n)*size+Y*F(.003f,.021f);
                float r=F(.092f,.186f);
                int color=Pick(0x558343,0x7d984a,0x577b37,0x698f50,0x456a39,0x77934b);
                Vector3 Rim(int i){
                    float phi=turn+i*.596f;
                    return root+Radial(phi)*(r*(1-.086f*Cos(i*.9f)))+Y*(.014f+.006f*Sin(3*phi));
                }
                for(int i=0;i<10;i++)g.Triangle("evergreen",color,root,Rim(i),Rim(i+1),F(.9f,1.06f));
            }
            return n;
        }
    }
}
