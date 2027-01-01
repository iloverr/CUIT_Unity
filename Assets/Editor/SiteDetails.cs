using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static CampusViews;
using Model=System.ValueTuple<UnityEngine.Mesh,UnityEngine.Material[]>;

public static partial class CampusBuild {
    const string SurveyGroup="14 实拍细节 · 学服、文道、文博与北广场";
    static Bounds BoxLimits(float x,float y,float z,float right,float up,float north){
        var b=new Bounds();b.SetMinMax(V(x,y,z),V(right,up,north));return b;
    }
    static Transform LocalFrame(string name,Transform parent,float x,float z,float yaw=0,float height=0){
        var t=Spot(name,parent,At(x,z,height),yaw);t.localScale=Vector3.one*Scale;return t;
    }
    static void ImportWord(GardenMesh g,int order,int tint,Vector3 position, float yaw=0,float scale=1,
                           string source="CommunityLetters.bytes",string finish="enamel",Func<Vector3,Vector3> warp=null){
        using var f=new BinaryReader(File.OpenRead(dataFolder+source));
        for(int i=0;i<order;i++){int n=f.ReadInt32();f.BaseStream.Seek(n*37L,SeekOrigin.Current);}
        var orientation=Quaternion.Euler(0,yaw,0);
        Vector3 Next(){
            var p=V(f.ReadSingle(),f.ReadSingle(),f.ReadSingle())*scale;
            return position+orientation*(warp==null?p:warp(p));
        }
        int count=f.ReadInt32();
        for(int i=0;i<count;i++){
            int mode=f.ReadByte();
            g.Triangle(finish,tint,Next(),Next(),Next(),mode==1?1.22f:mode==3?.726f:1);
        }
    }
    static void InitShrubs(){
        shrubs=new (Model,Model)[6];
        for(int j=0;j<shrubs.Length;j++)shrubs[j]=Topiary(j);
    }
    static Material LobbyMaterial(){
        string path=GardenMesh.folder+"EntranceGlass.mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){
            m=new Material(Read<Shader>("DoorGlass.shader")){name="EntranceGlass"};
            AssetDatabase.CreateAsset(m,path);
        }
        var sample=GardenMesh.Mat("pane");
        foreach(string slot in new[]{"_Courts","_EveningCourts","_Points","_Places","_Weather"})m.SetTexture(slot,sample.GetTexture(slot));
        m.SetFloat("_UseProbes",1);m.SetFloat("_Opacity",.29f);
        EditorUtility.SetDirty(m);
        return m;
    }
    static void PorchGlass(Transform t,GardenMesh g,string key){
        var glass=GardenMesh.Place(Add("玻璃门扇",t),g.Save(key),new[]{LobbyMaterial()},false);
        if(key=="Service_Glass"){
            glass.gameObject.layer=LayerMask.NameToLayer("TransparentFX");
            glass.gameObject.AddComponent<CampusPlanarFinish>();
        }
    }
    static MeshFilter Original(Transform campus,Entry row)=>campus.GetComponentsInChildren<MeshFilter>().Single(f=>f.name==row.name);
    // Existing north gate display has a 16 by 9 array of cabinets. The reference
    // shows a red light field. Preserve the frame, gaps, stand and backing.
    static void GateDisplay(Transform group){
        var frame=LocalFrame("北门西侧信息屏 · 点阵模组",group,756,309.007f);
        var tiles=new GardenMesh();
        const float dx=10.832f/16,dy=6.381f/9;
        for(int i=0;i<16;i++)for(int j=0;j<9;j++){
            var p=V((i-7.5f)*dx,.641f+(j+.5f)*dy,0);
            var w=X*(dx-.0068f)*.5f;
            var h=Y*(dy-.0076f)*.5f;
            float edge=.803f+.156f*Sin((i+.5f)*PI/16)+.038f*Cos(3*j+1.7f*i);
            tiles.Quad("led",0x9e172f,p-w-h,p+w-h,p+w+h,p-w+h,edge,.992f);
        }
        tiles.Place(frame,"North_Display",false);
    }
    static void PavingDetail(Transform campus){
        var top=new GardenMesh();
        const float r=.498f;
        top.Quad("slab",0xffffff,V(-r,0,r),V(r,0,r),V(r,0,-r),V(-r,0,-r));
        var model=top.Save("Paving_Top");
        foreach(var batch in campus.GetComponentsInChildren<CampusInstances>()){
            if(batch.surface.name!="slab_GPU" && batch.surface.name!="bricktile_GPU")continue;
            batch.distantTop=model;
            // Preserve the seven-millimetre bevel when extending the straight
            // side faces down from the raised paving. The source mesh stays intact.
            var raised=UnityEngine.Object.Instantiate(batch.prototype);
            var vp=raised.vertices;
            for(int j=0;j<vp.Length;j++)if(vp[j].y>-.99f)
                vp[j].y*=.03411486f/(.03411486f+.073f);
            raised.vertices=vp;raised.RecalculateBounds();
            raised.name=batch.prototype.name+"_kerb";
            batch.raisedStone=GardenMesh.Persist(GardenMesh.folder+raised.name+".asset",raised);
            EditorUtility.SetDirty(batch);
        }
    }
    public static void SurveyDetails(){
        var scene=EditorSceneManager.OpenScene(main);
        var campus=GameObject.Find("常州信息职业技术大学").transform;
        var prev=campus.Find(SurveyGroup);
        if(prev)UnityEngine.Object.DestroyImmediate(prev.gameObject);
        var group=Add(SurveyGroup,campus);
        var data=JsonUtility.FromJson<Data>(File.ReadAllText(root+"Layout.json"));
        SetupDetailFinishes();
        InitShrubs();
        StudentService(campus,group,data.rows[34]);
        EastEntries(campus,group,data);
        var nursery=new CampusNursery(campus);
        Wenhui(group,nursery);
        PavingDetail(campus);
        Prune(campus);
        NorthPlanting(group,nursery);
        EntryGardens(group,nursery);
        GateDisplay(group);
        GateApproaches(campus,group,data.rows[105]);
        ReplantCedars(group);
        LakeSwans(group,campus.GetComponentInChildren<CampusWater>());
        var repair=new SurveyRepairs(campus,group,data);
        repair.ShortenGallery();
        new SportsYard(repair).Build();
        new CafeCourt(repair).Build();
        new CampusRevision(repair,nursery).Build();
        EveningLighting(campus,group,data);
        Windows(campus.gameObject);
        foreach(var m in AllSurfaces())SetSurface(m);
        SetupNavigation(campus.gameObject,Camera.main,repair.patches);
        Groundcover(campus,group,Camera.main.GetComponent<CampusFly>());
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,main))throw new Exception("Details save failed");
        // Dispose the graphics buffers of the previous mesh generation before rendering.
        // CopySerialized preserves the GUID but native renderers can retain old submesh slots.
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        EditorUtility.UnloadUnusedAssetsImmediate();
        DetailsQA();
    }
}
