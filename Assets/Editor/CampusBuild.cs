using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static partial class CampusBuild {
    const string root="Assets/Campus/";
    const string main="Assets/Scenes/Campus.unity";
    [Serializable] public class Entry { public string name,id; public float x,y,z,distance;public int idx,kind; public string[] keys; }
    [Serializable] public class FinishSpec { public string key;public float metal,rough; }
    [Serializable] public class Data { public Entry[] rows; public FinishSpec[] materials; }

    static T Read<T>(string path) where T:UnityEngine.Object {
        var result=AssetDatabase.LoadAssetAtPath<T>(root+path);
        if(!result)throw new Exception("Missing asset "+path);
        return result;
    }
    static Material MaterialFor(Data data,string key,bool instance) {
        string path=root+"Materials/"+key+(instance?"_GPU":"")+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat)return mat;
        mat=new Material(Read<Shader>("Campus.shader"));
        mat.name=key;
        mat.enableInstancing=instance;
        var src=data.materials.FirstOrDefault(q=>q.key==key);
        mat.SetFloat("_Metal",src==null?(key=="iron"?.6f:0):src.metal);
        mat.SetFloat("_Smooth",src==null?.18f:1-src.rough);
        if(File.Exists(root+"Textures/"+key+".png"))mat.mainTexture=Read<Texture2D>("Textures/"+key+".png");
        string detail="plaster";
        Vector4 grid=Vector4.zero;
        switch(key){
            case "leaves":mat.SetFloat("_Style",3);mat.SetFloat("_Cutoff",.285f);break;
            case "sign":mat.SetFloat("_Cutoff",.36f);break;
            case "bark":case "mulch":detail="wood";break;
            case "asphalt":case "roadPaint":case "asphaltMix":case "paint":detail="asphalt";break;
            case "lawn":case "pitch":detail="turf";break;
            case "slab":case "granite":case "kerb":case "joint":case "pavers":detail="granite";break;
            case "ashlar":detail="stone";grid=new Vector4(1.14f,.66f);break;
            case "masonry":detail="stone";grid=new Vector4(.86f,.45f);break;
            case "bank":case "concrete":case "rock":case "perimeterBrick":detail="stone";break;
            case "class":case "renderCoat":break;
            case "dorm":case "mosaic":case "ceramic":detail="ceramic";grid=new Vector4(.263f,.134f);break;
            case "bricktile":case "tactile":detail="ceramic";break;
            case "paintedSteel":case "enamel":detail="paint";break;
            case "alloy":case "frame":case "metalType":case "iron":case "zinc":case "copper":detail="brushed";break;
            case "timber":detail="timber";break;
            case "water":case "lake":detail="ripples";mat.SetFloat("_Style",2);mat.SetFloat("_Smooth",.86f);break;
            case "glass":case "pane":mat.SetFloat("_Style",1);break;
            case "court":case "rubber":case "epdm":case "felt":detail="rubber";break;
        }
        mat.SetVector("_Grid",grid);
        mat.SetTexture("_Detail",Read<Texture2D>("Textures/detail_"+detail+".png"));
        AssetDatabase.CreateAsset(mat,path);
        return mat;
    }
    static Transform Add(string name, Transform parent=null){
        var t=new GameObject(name).transform;
        if(parent)t.SetParent(parent,false);
        return t;
    }
    static string Category(int j,Entry r){
        if(r.kind==2)return "09 实例铺装与植被";
        if(r.kind==1)return r.name.Contains("异形收边")?"08 铺砖收边":"07 地形水系与道路";
        if(j==0||j==67||j==68||j==69||j==82||j==85)return "06 道路桥梁与设施";
        if(j<=25||j==79)return "01 教学行政与图书馆";
        if(j<=42||j==93||j==94)return "02 宿舍与商铺";
        if(j<58)return "03 食堂与活动中心";
        if(j>=60 && j<67)return "04 体育场馆";
        if(j>=70 && j<=84)return "05 绿化与艺术长廊";
        return "10 校门及围栏";
    }
    public static void Build(){
        var data=JsonUtility.FromJson<Data>(File.ReadAllText(root+"Layout.json"));
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var campus=Add("常州信息职业技术大学");
        int j=0;
        foreach(var row in data.rows){
            var group=Category(j++,row);
            var parent=campus.Find(group);
            if(!parent)parent=Add(group,campus);
            var t=Add(row.name,parent);
            t.localPosition=new Vector3(row.x,row.y,row.z);
            var mesh=Read<Mesh>("Meshes/"+row.id+".asset");
            if(mesh.subMeshCount!=row.keys.Length)throw new Exception(row.name+" submesh mismatch");
            if(row.kind==2){
                var inst=t.gameObject.AddComponent<CampusInstances>();
                inst.prototype=mesh;
                inst.surface=MaterialFor(data,row.keys[0],true);
                inst.layout=Read<TextAsset>("Planting/Set_"+row.idx.ToString("000")+".bytes");
                inst.range=row.distance;
                inst.Prepare();
            }else{
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var rend=t.gameObject.AddComponent<MeshRenderer>();
                rend.sharedMaterials=row.keys.Select(k=>MaterialFor(data,k,false)).ToArray();
                rend.shadowCastingMode=row.kind==0?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
                rend.lightProbeUsage=LightProbeUsage.Off;
                rend.reflectionProbeUsage=ReflectionProbeUsage.Off;
            }
        }
        var sun=Add("日光").gameObject.AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.Euler(43,-42,0);
        sun.color=new Color(1,.973f,.922f);
        sun.intensity=1.13f;
        sun.shadows=LightShadows.Soft;
        sun.shadowNormalBias=.45f;
        sun.shadowBias=.032f;
        RenderSettings.sun=sun;
        RenderSettings.fog=true;
        RenderSettings.fogColor=new Color(.75f,.824f,.895f);
        RenderSettings.fogMode=FogMode.Exponential;
        RenderSettings.fogDensity=.00026f;
        var cam=Add("Main Camera").gameObject.AddComponent<Camera>();
        cam.gameObject.tag="MainCamera";
        cam.nearClipPlane=.08f;
        cam.farClipPlane=2600;
        cam.fieldOfView=53;
        cam.transform.position=new Vector3(80,48,-169);
        cam.transform.LookAt(new Vector3(53,10,-47));
        cam.backgroundColor=new Color(.7f,.82f,.934f);
        cam.gameObject.AddComponent<CampusFly>();

        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,main))throw new Exception("Save failed");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(main,true)};
        Check();
    }
    [MenuItem("Campus/Open Campus")]
    public static void Open(){
        if(SceneManager.GetActiveScene().path!=main){
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.OpenScene(main);
        }
        EditorApplication.delayCall -= FrameCampus;
        EditorApplication.delayCall += FrameCampus;
    }
    static void FrameCampus(){
        if(SceneManager.GetActiveScene().path!=main)return;
        var view=SceneView.lastActiveSceneView;
        if(view==null)view=EditorWindow.GetWindow<SceneView>();
        view.LookAt(new Vector3(0,0,0),Quaternion.Euler(52,-8,0),325f,false,true);
        view.Repaint();
    }
    public static void Check(){
        EditorSceneManager.OpenScene(main);
        long vertices=0,faces=0,count=0;
        var rootObject=GameObject.Find("常州信息职业技术大学");
        var data=JsonUtility.FromJson<Data>(File.ReadAllText(root+"Layout.json"));
        foreach(var mesh in data.rows.Select(row=>Read<Mesh>("Meshes/"+row.id+".asset"))){
            vertices+=mesh.vertexCount;
            if(!mesh.HasVertexAttribute(VertexAttribute.Color)||!mesh.HasVertexAttribute(VertexAttribute.Normal)||!mesh.HasVertexAttribute(VertexAttribute.TexCoord0))throw new Exception("Channels "+mesh.name);
            for(int j=0;j<mesh.subMeshCount;j++)faces+=mesh.GetIndexCount(j)/3;
        }
        var layers=rootObject.GetComponentsInChildren<CampusInstances>();
        bool fitted=rootObject.transform.Find(LakeGroup);
        foreach(var i in layers)count+=i.Prepare();
        var iris=layers.Single(t=>t.prototype.name=="Site_291");
        int expectedIris=fitted?7712:3735;
        if(iris.count!=expectedIris||fitted&&(iris.layout.name!="WaterIris"||
            layers.Count(t=>t.bankExclusions)!=5))throw new Exception("Riparian planting layers");
        Debug.Log($"CAMPUS_LOAD vertices={vertices} faces={faces} instances={count}");
        if(vertices!=8354654||faces!=4257622||count!=778797-3735+expectedIris)throw new Exception("Campus totals");
        var filters=rootObject.GetComponentsInChildren<MeshFilter>(true);
        foreach(var f in filters){
            var r=f.GetComponent<MeshRenderer>();
            var m=f.sharedMesh;
            if(!m || !r || r.sharedMaterials.Length!=m.subMeshCount ||
                r.sharedMaterials.Any(mat=>!mat||!mat.shader||!mat.shader.isSupported) ||
                !m.HasVertexAttribute(VertexAttribute.Color)||!m.HasVertexAttribute(VertexAttribute.Normal)||
                !m.HasVertexAttribute(VertexAttribute.TexCoord0)||!float.IsFinite(m.bounds.size.sqrMagnitude))
                throw new Exception("Mesh or material invalid "+f.name);
        }
        if(filters.Length<388 || rootObject.GetComponentsInChildren<CampusInstances>().Length!=10)
            throw new Exception("Scene incomplete");
        var garden=rootObject.transform.Find(GardenName);
        if(garden){
            var screens=garden.GetComponentsInChildren<MeshFilter>().Where(t=>t.sharedMesh.name.StartsWith("Motto_")).ToArray();
            if(screens.Length!=8 || !screens[0].name.EndsWith("因") || screens[0].transform.position.z>=screens[7].transform.position.z)
                throw new Exception("Missing or reversed motto");
            Debug.Log($"CAMPUS_GARDEN renderers={filters.Length} unique_meshes={filters.Select(t=>t.sharedMesh).Distinct().Count()}");
        }
        var cam=Camera.main;
        var rt=new RenderTexture(1600,900,24);
        rt.antiAliasing=2;
        cam.targetTexture=rt;
        QualitySettings.shadowDistance=220;
        void View(string title,Vector3 eye,Vector3 aim){
            cam.transform.position=eye;
            cam.nearClipPlane=Mathf.Clamp(eye.y*.0054f,.06f,2.8f);
            cam.transform.LookAt(aim);
            cam.Render();cam.Render();
            if(title=="parterre" || title=="street"){
                var paving=rootObject.GetComponentsInChildren<CampusInstances>().Where(b=>b.distantTop);
                Debug.Log($"CAMPUS_PAVING {title} original={paving.Sum(b=>b.closeCount)} far={paving.Sum(b=>b.distantCount)}");
            }
            RenderTexture.active=rt;
            var im=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            im.Apply();
            File.WriteAllBytes("Logs/"+title+".jpg",im.EncodeToJPG(95));
            UnityEngine.Object.DestroyImmediate(im);
            RenderTexture.active=null;
        }
        View("overview",cam.transform.position,new Vector3(53,10,-47));
        View("lake",new Vector3(35,3,-110),new Vector3(50,8,-48));
        View("street",new Vector3(45,1.85f,-113),new Vector3(-30,-6,-107));
        View("sports",new Vector3(-234,48,-205),new Vector3(-287,2,-158));
        View("teaching",new Vector3(150,25,-51),new Vector3(237,7,74));
        View("gate",new Vector3(58,12,315),new Vector3(58,4,261));
        View("south",new Vector3(46,99,-388),new Vector3(35,7,-169));
        View("map",new Vector3(10,665,-4),new Vector3(10,0,0));
        View("ground",new Vector3(45,1.8f,-113),new Vector3(38,-4,-111));
        foreach(var point in CampusViews.Points) {
            cam.fieldOfView=point.fov;
            View(point.id,point.eye,point.target);
        }
        Vector3 At(float x,float z,float h) => CampusViews.At(x,z,h);
        cam.fieldOfView=50;
        View("clearance",At(927,496,48),At(926.9f,496,0));
        View("dorm09",At(715,817,23),At(717,788,1));
        View("beds",At(631,758,34),At(631,740,0));
        View("dorm07",At(866,794,19),At(867,819,2));
        View("cafe",At(817,723,2),At(857,721,3));
        View("window",At(758,641,3.4f),At(745,625,5));
        View("lakeside",At(843,682,1.94f),At(803,657,1.34f));
        View("willows",At(737,681,1.92f),At(686,660,2.78f));
        View("riverside",At(982,665,3.35f),At(1058,671,2.48f));
        View("brick",At(569,856,1.84f),At(573.13f,858.822f,1.035f));
        View("balcony",At(704.15f,807.4f,12.79f),At(707.1f,796.8f,11.66f));
        View("grille",At(612.36f,753,2.58f),At(618.66f,744.6f,2.2f));
        var nav=cam.GetComponent<CampusFly>();
        if(nav && nav.destinations){
            nav.Prepare();
            void SpotCheck(int ix,bool foot,string title){
                nav.Visit(ix,foot);
                View(title,cam.transform.position,cam.transform.position+cam.transform.forward);
            }
            SpotCheck(30,true,"training");
            SpotCheck(117,false,"terrace");
            SpotCheck(113,false,"roof");
            SpotCheck(111,false,"amphi");
            SpotCheck(62,true,"bridge");
            SpotCheck(70,true,"gateFront");
            SpotCheck(73,false,"northScreen");
            SpotCheck(122,false,"apartments");
            SpotCheck(115,false,"access");
        }
        var water=rootObject.GetComponentInChildren<CampusWater>();
        if(water)Debug.Log($"CAMPUS_WATER draws={water.renderCount} lastBlend={water.lastStrength}");
        cam.targetTexture=null;
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
        if(ShaderUtil.ShaderHasError(Read<Shader>("Campus.shader")))throw new Exception("Shader failed");
        Debug.Log("CAMPUS_VERIFY_OK");
    }
}
