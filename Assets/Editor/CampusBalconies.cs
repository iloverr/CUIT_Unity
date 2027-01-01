using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using static CampusViews;
using static UnityEngine.Mathf;

// Keep the first import and its material slots intact. Only the generic drying blocks and
// outdoor units are replaced. Coordinates here follow the original apartment bay spacing.
public static partial class CampusBuild {
    const string BalconyRoot="12 学生公寓 · 阳台细部";
    static void CleanBalcony(MeshFilter target, Entry row, int index,int bays,int racks,int units){
        var (x,z,w,_)=homes[index];
        var src=Read<Mesh>("Meshes/"+row.id+".asset");
        var mask=new bool[src.vertexCount];
        Vector3[] vertices=src.vertices;
        int oldFabric=0,oldUnits=0;
        for(int j=0;j<vertices.Length;j++){
            var p=(vertices[j]+target.transform.position-At(x,z))/Scale;
            float depth=Abs(p.z), u=-p.x*Sign(p.z);
            float step=w/(float)bays;
            float bay=(u+w*.5f)/step-.5f;
            float offset=(bay-Round(bay))*step;
            bool cloth=Abs(Abs(depth-9.97f)-.045f)<.00062f &&
                       Abs(Abs(offset-.79f*Round(offset/.79f))-.28f)<.00062f;
            bool condenser=Abs(Abs(depth-9.63f)-.09f)<.00062f && Abs(Abs(offset)-.585f)<.00062f;
            if(cloth)oldFabric++;
            if(condenser)oldUnits++;
            mask[j]=cloth||condenser;
        }
        if(oldFabric!=racks*72||oldUnits!=units*24)
            throw new Exception($"Balcony shape mismatch {row.name} cloth={oldFabric}/{racks*72} AC={oldUnits}/{units*24}");
        var result=UnityEngine.Object.Instantiate(src);
        result.name=row.id+"_balcony";
        int removed=0;
        for(int j=0;j<src.subMeshCount;j++){
            int[] tri=src.GetTriangles(j);
            var keep=new List<int>(tri.Length);
            for(int k=0;k<tri.Length;k+=3){
                bool drop=mask[tri[k]];
                if(drop!=mask[tri[k+1]]||drop!=mask[tri[k+2]])throw new Exception("Partial balcony triangle "+row.id);
                if(drop){removed++;continue;}
                keep.Add(tri[k]);keep.Add(tri[k+1]);keep.Add(tri[k+2]);
            }
            result.SetTriangles(keep,j,false);
        }
        if(removed!=12*(racks*3+units))throw new Exception("Unexpected balcony cuts "+row.id);
        result.RecalculateBounds();
        target.sharedMesh=GardenMesh.Persist(GardenMesh.folder+result.name+".asset",result);
        EditorUtility.SetDirty(target);
    }
    static void OutdoorUnit(GardenMesh g,GardenMesh fine, Vector3 pos,Vector3 u,Vector3 outward) {
        const int steel=0x929695;
        int enamel=Pick(0xd8dbd4,0xe0ddd2,0xe2e1df,0xbabfc0,0xd3d2cd);
        var front=pos+outward*.214f;
        g.Box("enamel",enamel,pos,V(1.057f,.81f,.407f));
        var a=u*.516f;var b=Y*.392f;
        g.Quad("condenser",enamel,front-a-b,front+a-b,front+a+b,front-a+b);
        for(int i=-1;i<=1;i+=2){
            var basePt=pos+u*.37f*i-outward*.237f-Y*.444f;
            fine.Box("alloy",steel,basePt+outward*.194f,V(.061f,.052f,.56f));
            fine.Beam("alloy",steel,basePt-Y*.333f,basePt+outward*.366f,.036f,.049f);
            fine.Box("alloy",steel,basePt-Y*.077f,V(.075f,.633f,.059f));
        }
        var neck=pos+u*.51f+Y*.092f;
        var end=neck+u*.143f-Y*.17f;
        fine.Stem("enamel",0xbfc0b9,neck,end,.033f,.042f,5);
        fine.Stem("enamel",0xbfc0b9,end,end-outward*.267f-Y*.14f,.042f,.035f,5);
    }
    static int FabricTone() => Pick(0xe4e0d2,0xded8cc,0xf4f0e5,0xb6c5d6,0x55718c,0x445168,0x56657a,0xaaadae,
        0x393d43,0x635b61,0x342f36,0x989899,0xc0928a,0x9e6059,0xc2ab87,0xe1adb2,0x7a706f,0x9da5aa,0x69786f,
        0xb4c4c1,0xe6e3d8,0xd4c4ab,0x343641,0x3b465c,0xe9e4e0,0x4f6077,0x8f91a2,0xf1c885);
    static void Linen(GardenMesh g,GardenMesh fine, Vector3 hook,Vector3 u,Vector3 outDir,float available) {
        float angle=F(-.59f,.59f);
        Vector3 across=u*Cos(angle)+outDir*Sin(angle),front=outDir*Cos(angle)-u*Sin(angle);
        int hue=FabricTone(), wire=Pick(0x465462,0xbab5a6,0x907e6c,0x465359);
        float type=F();
        bool pants=type<.18f, towel=type>=.82f, shirt=!pants&&!towel;
        float width=Min(available*(shirt?.93f:.84f),F(.425f,.563f));
        if(pants){width*=.822f;hue=Pick(0x273448,0x546077,0x39435a,0x83898c,0x687888,0x434448);}
        float length=pants?F(.84f,1.16f):towel?F(.65f,1.18f):F(.602f,1.05f);
        var neck=hook-Y*(towel?.014f:F(.117f,.172f));
        if(!towel){
            fine.Beam("alloy",wire,hook+Y*.014f,neck-Y*.033f,.014f,.014f);
            for(int sign=-1;sign<=1;sign+=2)
                fine.Beam("alloy",wire,neck,neck+across*width*.475f*sign-Y*.101f,.017f,.014f);
        }
        float arc=F(-.069f,.049f),phase=F(0,6.28f),slant=F(-.088f,.064f),waver=F(.01f,.027f);
        bool trim=hue%4==0;
        float spacing=13.4f+4.53f*Cos(phase);
        Vector3 Point(float x,float t){
            float a=Abs(x*2);
            float hem=(Sin(x*15+phase)*.021f+x*slant)*t;
            float y=shirt?Lerp(.049f+a*.074f+.031f*Exp(-a*a*36),length,t):t*length+(towel?0:.073f);
            float depth=(.62f+.43f*t)*Sin(spacing*x+phase+Sin(x*5+t*2)*.72f)*waver+arc*t*t;
            depth+=.007f*Sin(x*32+t*3.42f+phase)+.023f*(1-a*a);
            float shape=shirt?1-.148f*Sin(t*3.444f):1;
            return neck+across*(x*width*shape+slant*t)+front*depth-Y*(y+hem);
        }
        void Strip(float start,float end,int steps,float top,float bottom){
            g.Drape(Point,hue,start,end,steps,top,bottom,trim && bottom>.99f);
        }
        if(pants){
            Strip(-.5f,.5f,4,0,.29f);
            for(int sign=-1;sign<=1;sign+=2)Strip(.034f*sign,.50f*sign,3,.29f,1);
        }else{
            Strip(-.5f,.5f,8,0,.36f);
            Strip(-.5f,.5f,8,.36f,.69f);
            Strip(-.5f,.5f,8,.69f,1);
            if(shirt){
                float hem=F(.33f,.84f);
                for(int j=0;j<6;j++){
                    float x0=Lerp(-.181f,.181f,j/6f),x1=x0+.362f/6f;
                    Vector3 Collar(float at)=>Point(at,0)+.005f*front;
                    fine.Quad("cotton",hue,Collar(x0),Collar(x1),Collar(x1)-Y*.017f,Collar(x0)-Y*.017f,.57f);
                }
                for(int sign=-1;sign<=1;sign+=2){
                    var a=Point(sign*.5f,0);var b=Point(sign*.5f,.36f);
                    var end=Point(sign*.504f,hem)+front*.032f;
                    var elbow=Point(sign*(.803f-hem*.14f),hem-.066f)+front*.042f;
                    g.Quad("cotton",hue,a,b,end,elbow,.896f,1.07f);
                    g.Triangle("cotton",hue,a,elbow,a+across*.071f*sign-Y*.066f,1.03f);
                }
            }else{
                for(int sign=-1;sign<=1;sign+=2)
                    fine.Box("enamel",0xcbb8ac,neck+across*(sign*.158f),V(.029f,.084f,.043f));
            }
        }
    }

    static (int total,int grills,int units) DressHome(Transform campus,Transform parent,Entry row,int index){
        var (x,z,w,north)=homes[index];
        random=new System.Random(413790+index*433);
        var primary=new GardenMesh();var accents=new GardenMesh();
        Transform holder=Spot(row.name,parent,At(x,z));
        holder.name=row.name+" · 晾台";
        holder.localScale=Vector3.one*Scale;
        int bays=FloorToInt(w/4.5f+.5f),oldRacks=0,units=0,total=0,grills=0;
        float pitch=w/(float)bays;
        for(int side=-1;side<=1;side+=2) {
            Vector3 u=X*side,front=-Z*side;
            bool entry=side==(north?-1:1);
            for(int floor=0;floor<6;floor++)for(int k=0;k<bays;k++){
                float center=-w*.5f+(k+.5f)*pitch;
                if((floor<2 && Abs(center)<6)||(index==8&&entry&&floor==0&&center<-5&&center>-25))continue;
                bool oldRack=floor>0 && k%2==0,ac=k%3==1;
                if(oldRack)oldRacks++;
                if(ac)units++;
                float l=center-pitch*.5f+(k%3==0?.414f:.128f);
                float r=center+pitch*.5f-((k+1)%3==0?.414f:.128f);
                if(center<-5.55f)r=Min(r,-6.82f);
                if(center>5.55f)l=Max(l,6.82f);
                if(center>-5.55f&&center<5.55f){l=Max(l,-5.52f);r=Min(r,5.52f);}
                // Rear stairwell glazing passes in front of the middle bays.
                if(!entry){if(center<0)r=Min(-2.35f,r);else l=Max(l,2.35f);}
                if(r-l<.677f)continue;
                float y=floor*3.5f;
                Vector3 AtBay(float s,float h,float depth)=>u*s+front*depth+Y*(y+h);
                if(floor==0){
                    const int chrome=0xc2c5c4;
                    int n=CeilToInt((r-l)/.171f);
                    for(int j=0;j<=n;j++){
                        float t=Lerp(l,r,j/(float)n);
                        accents.Box("alloy",chrome,AtBay(t,2.307f,10.309f),V(j%6==0?.029f:.018f,2.33f,.026f));
                    }
                    foreach(float h in new[]{1.23f,1.976f,2.217f,3.41f})
                        accents.Box("alloy",chrome,AtBay((l+r)*.5f,h,10.328f),V(r-l,.026f,.037f));
                    grills++;
                }
                if(ac&&r-l>1.5f){
                    bool right=F()>.5f;
                    float t=right?r-.719f:l+.72f;
                    OutdoorUnit(primary,accents,AtBay(t,1.62f,9.383f),u,front);
                    if(right)r-=.959f;else l+=.96f;
                }
                if(!oldRack&&F()<(floor==0?.65f:.19f))continue;
                float left=Max(l+.057f,center-1.58f), rightmost=Min(r-.057f,center+1.58f);
                if(rightmost-left<.493f)continue;
                float a=oldRack?Max(l,center-1.59f):left,b=oldRack?Min(r,center+1.59f):rightmost;
                // The legacy rod is held at 2.87 m. New rods and hooks meet that exact level.
                if(!oldRack)
                    primary.Box("paintedSteel",0x596164,AtBay((a+b)*.5f,2.8925f,9.95f),V(b-a+.07f,.037f,.037f));
                foreach(float t in new[]{a+.052f,b-.052f})
                    accents.Box("alloy",0x858b8c,AtBay(t,3.197f,9.95f),V(.023f,.625f,.026f));
                if(F()<.054f)continue;
                int num=Max(1,FloorToInt((rightmost-left)/F(.489f,.759f)));
                float inc=(rightmost-left)/num;
                for(int j=0;j<num;j++){
                    if(F()<.116f)continue;
                    float t=left+inc*(j+F(.391f,.609f));
                    Linen(primary,accents,AtBay(t,2.869f,9.95f),u,front,inc);
                    total++;
                }
            }
        }
        var target=campus.GetComponentsInChildren<MeshFilter>().Single(f=>f.name==row.name);
        CleanBalcony(target,row,index,bays,oldRacks,units);
        string id="Residence_"+(index+1).ToString("00");
        void Detail(GardenMesh g,string name,string key,float limit){
            var slot=Add(name,holder);
            var r=g.Place(Add("模型",slot),id+key);
            var lod=slot.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.1f,new Renderer[]{r})});
            lod.RecalculateBounds();
            float threshold=Min(.87f,lod.size*Scale/limit);
            lod.SetLODs(new[]{new LOD(threshold,new Renderer[]{r})});
        }
        Detail(primary,"衣物、晾杆和外机","_Linens",278);
        Detail(accents,"一层防护栏、衣架和机架","_Hardware",122);
        return (total,grills,units);
    }
    public static void Balconies(){
        var scene=EditorSceneManager.OpenScene(main);
        var campus=GameObject.Find("常州信息职业技术大学").transform;
        var prev=campus.Find(BalconyRoot);
        if(prev)UnityEngine.Object.DestroyImmediate(prev.gameObject);
        var row=JsonUtility.FromJson<Data>(File.ReadAllText(root+"Layout.json")).rows;
        var parent=Add(BalconyRoot,campus);
        foreach(var key in new[]{"cotton","condenser"}){
            string path=surfaces+key+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){
                m=new Material(GardenMesh.Mat("enamel")){name=key};
                AssetDatabase.CreateAsset(m,path);
            }
            SetSurface(m);
        }
        int items=0,grills=0,oldUnits=0;
        for(int i=0;i<homes.Length;i++){
            var b=DressHome(campus,parent,row[26+i],i);
            items+=b.total;grills+=b.grills;oldUnits+=b.units;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,main))throw new Exception("Balcony save failed");
        Debug.Log($"CAMPUS_BALCONIES count={homes.Length} textiles={items} security_grilles={grills} old_units={oldUnits}");
        Audit();
    }
}
