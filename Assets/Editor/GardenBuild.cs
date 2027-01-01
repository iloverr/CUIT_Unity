using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {
    internal const string GardenName="11 实拍补植与校园文化";
    const string dataFolder="Assets/Editor/SiteData/";
    [Serializable] public class Cut { public int id,first,end; }
    [Serializable] public class CutList { public Cut[] cuts; }
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static Transform Spot(string name,Transform parent,Vector3 pos,float yaw=0){
        var t=Add(name,parent);
        t.localPosition=pos;t.localRotation=Quaternion.Euler(0,yaw,0);
        return t;
    }
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static Vector3 Radial(float t)=>V(Cos(t),0,-Sin(t));
    static Vector3 Ring(float r,float t)=>At(681,475)+Radial(t)*r*Scale;
    static System.Random random;
    static float F(float a=0,float b=1)=>a+(b-a)*(float)random.NextDouble();
    static int Pick(params int[] colors)=>colors[random.Next(colors.Length)];

    // Keep the original exports untouched. Only whole specimens or old sign surfaces are omitted.
    static void Prune(Transform campus){
        var data=JsonUtility.FromJson<Data>(File.ReadAllText(root+"Layout.json"));
        var work=JsonUtility.FromJson<CutList>(File.ReadAllText(dataFolder+"Infill.json"));
        foreach(var group in work.cuts.GroupBy(c=>c.id)){
            var entry=data.rows[group.Key];
            var target=campus.GetComponentsInChildren<MeshFilter>().Single(f=>f.name==entry.name);
            var src=Read<Mesh>("Meshes/"+entry.id+".asset");
            var mask=new bool[src.vertexCount];
            foreach(var cut in group)for(int k=cut.first;k<cut.end;k++)mask[k]=true;
            var result=UnityEngine.Object.Instantiate(src);
            result.name=entry.id+"_infill";
            SetBackCourtTrees(group.Key,result,target.transform);
            if(group.Key==81)CampusRevision.SetBackWalkShrubs(result,target.transform);
            for(int j=0;j<src.subMeshCount;j++){
                int[] tri=src.GetTriangles(j);
                var keep=new List<int>(tri.Length);
                for(int k=0;k<tri.Length;k+=3){
                    bool drop=mask[tri[k]];
                    if(drop!=mask[tri[k+1]]||drop!=mask[tri[k+2]])throw new Exception("Cut crosses triangle "+entry.id);
                    if(!drop){keep.Add(tri[k]);keep.Add(tri[k+1]);keep.Add(tri[k+2]);}
                }
                result.SetTriangles(keep,j,false);
            }
            result.RecalculateBounds();
            target.sharedMesh=GardenMesh.Persist(GardenMesh.folder+result.name+".asset",result);
            EditorUtility.SetDirty(target);
        }
    }
    static void Motto(Transform parent){
        // South end first, readable from the teaching forecourt. Front faces local -Z.
        var text=Spot("因为常信，所以自信 · 彩色立体字",parent,At(925.15f,493.2f),-113.05f);
        const string caption="因为常信所以自信";
        int[] colors={0x146bb0,0xe78336,0x1175c5,0xf0b52c,0x169960,0x36a2da,0xe47435,0xd2386d};
        using var f=new BinaryReader(File.OpenRead(dataFolder+"Letters.bytes"));
        Vector3 Next()=>new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
        for(int i=0;i<caption.Length;i++){
            var g=new GardenMesh();
            int count=f.ReadInt32();
            for(int j=0;j<count;j++){
                var mode=f.ReadByte();
                g.Triangle("enamel",colors[i],Next(),Next(),Next(),mode==1?1.34f:mode==3?.67f:mode==2?.78f:1);
            }
            for(int d=-1;d<=1;d+=2){
                g.Box("alloy",0x424a50,V(.31f*d,.11f,.111f),V(.036f,.35f,.042f));
                g.Box("alloy",0x4a5150,V(.31f*d,-.051f,.075f),V(.178f,.031f,.39f));
                g.Stem("alloy",0x60686b,V(.31f*d,.08f,.122f),V(.31f*d,-.048f,.251f),.013f,.013f,6);
            }
            g.Box("paintedSteel",0x5e6565,V(0,.072f,.105f),V(1.07f,.041f,.037f));
            var t=Spot((i+1).ToString("00")+" · "+caption[i],text,V((i-3.5f)*1.68f+(i<4?-.46f:.46f),.068f,0));
            g.Place(t,"Motto_"+i);
        }
        if(f.BaseStream.Length!=f.BaseStream.Position)throw new InvalidDataException("Unexpected letter data");
    }
    public static void Plant(){
        var scene=EditorSceneManager.OpenScene(main);
        var campus=GameObject.Find("常州信息职业技术大学").transform;
        var previous=campus.Find(GardenName);
        if(previous)UnityEngine.Object.DestroyImmediate(previous.gameObject);
        var parent=Add(GardenName,campus);
        Prune(campus);
        var boulevard=Add("文博楼弧道 · 长廊东侧",parent);
        Motto(boulevard);
        GreenFinishes();
        Avenue(boulevard);
        Residences(parent);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,main))throw new Exception("Garden save");
        Check();
    }
}
