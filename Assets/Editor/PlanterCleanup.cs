using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Remove the two rectangular flower beds (planter box + soil bed + the 4 small round shrubs inside each)
// sitting on the two stage wings of the amphitheatre (音乐广场 · 舞台与水景 / 湖岸步道与广场绿植).
// Planter geometry lives in Building_002 sub1 (enamel bed) + sub2 (granite rim & walls);
// the 4+4 shrubs live in Building_080_noBenches sub2 (leaves). Everything else is kept.
public static partial class CampusBuild {
    const double PC_S=0.8977594717861237, PC_OX=727.0, PC_OZ=561.0;
    // survey rectangles of the two planters (x0,x1,z0,z1)
    static readonly double[,] PcRects={
        {894.60,898.55,471.20,480.40},
        {894.60,898.55,533.60,542.80},
    };
    static bool PcInside(double x,double y,double z,double ymax){
        if(y< -0.02||y>ymax)return false;
        for(int b=0;b<2;b++)
            if(x>=PcRects[b,0]&&x<=PcRects[b,1]&&z>=PcRects[b,2]&&z<=PcRects[b,3])return true;
        return false;
    }

    static Mesh PcCut(Mesh src, Transform xf, string newName, Func<double,double,double,bool> cut, out int removed){
        var verts=src.vertices;
        var wv=new Vector3[verts.Length];var sx=new double[verts.Length];var sy=new double[verts.Length];var sz=new double[verts.Length];
        for(int i=0;i<verts.Length;i++){
            wv[i]=xf.TransformPoint(verts[i]);
            sx[i]=wv[i].x/PC_S+PC_OX; sz[i]=PC_OZ-wv[i].z/PC_S; sy[i]=wv[i].y;
        }
        int nsub=src.subMeshCount;
        var nm=new Mesh();nm.name=newName;
        nm.vertices=verts;
        if(src.normals!=null&&src.normals.Length==verts.Length)nm.normals=src.normals;
        if(src.uv!=null&&src.uv.Length==verts.Length)nm.uv=src.uv;
        if(src.uv2!=null&&src.uv2.Length==verts.Length)nm.uv2=src.uv2;
        if(src.uv3!=null&&src.uv3.Length==verts.Length)nm.uv3=src.uv3;
        if(src.uv4!=null&&src.uv4.Length==verts.Length)nm.uv4=src.uv4;
        if(src.colors!=null&&src.colors.Length==verts.Length)nm.colors=src.colors;
        if(src.colors32!=null&&src.colors32.Length==verts.Length)nm.colors32=src.colors32;
        if(src.tangents!=null&&src.tangents.Length==verts.Length)nm.tangents=src.tangents;
        nm.subMeshCount=nsub;
        removed=0;
        var perSub=new int[nsub];
        for(int si=0;si<nsub;si++){
            var tris=src.GetTriangles(si);
            var keep=new List<int>(tris.Length);
            for(int k=0;k+2<tris.Length;k+=3){
                int a=tris[k],b=tris[k+1],c=tris[k+2];
                bool hit=cut(sx[a],sy[a],sz[a])&&cut(sx[b],sy[b],sz[b])&&cut(sx[c],sy[c],sz[c]);
                if(hit){removed++;perSub[si]++;}else{keep.Add(a);keep.Add(b);keep.Add(c);}
            }
            nm.SetTriangles(keep.ToArray(),si,false);
        }
        Debug.Log("PLANTER_CUT "+newName+" removed="+removed+" perSub="+string.Join("/",perSub));
        nm.RecalculateBounds();
        return nm;
    }

    public static void RemoveAmphiPlanters(){
        var scene=EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        // ---- Building_002 : stage & water (sub1 enamel bed, sub2 granite rim)
        Transform x2=null;Mesh m2=null;
        foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
            var f=r.GetComponent<MeshFilter>();
            if(f&&f.sharedMesh&&f.sharedMesh.name=="Building_002"){x2=r.transform;m2=f.sharedMesh;break;}
        }
        if(!x2)throw new Exception("Building_002 renderer not found");
        int rem2;
        var nm2=PcCut(m2,x2,"Building_002_noPlanters",(x,y,z)=>PcInside(x,y,z,0.40),out rem2);
        if(rem2!=56)throw new Exception("Building_002 removed count unexpected: "+rem2+" (expect 2*(8+20)=56)");
        // ---- Building_080_noBenches : shrubs in planters (leaves, sub2)
        Transform x8=null;Mesh m8=null;
        foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
            var f=r.GetComponent<MeshFilter>();
            if(f&&f.sharedMesh&&f.sharedMesh.name=="Building_080_noBenches"){x8=r.transform;m8=f.sharedMesh;break;}
        }
        if(!x8)throw new Exception("Building_080_noBenches renderer not found");
        int rem8;
        var nm8=PcCut(m8,x8,"Building_080_noPlanterShrubs",(x,y,z)=>{
            if(y<-0.30||y>1.10)return false;
            if(x<895.3||x>897.6)return false;
            return (z>=472.2&&z<=480.4)||(z>=533.6&&z<=542.0);
        },out rem8);
        if(rem8!=224)throw new Exception("Building_080 leaves removed count unexpected: "+rem8+" (expect 224)");
        // ---- save new assets
        const string dir="Assets/Campus/Gardens/";
        string a2=dir+"Building_002_noPlanters.asset",a8=dir+"Building_080_noPlanterShrubs.asset";
        AssetDatabase.DeleteAsset(a2);AssetDatabase.DeleteAsset(a8);
        AssetDatabase.CreateAsset(nm2,a2);AssetDatabase.CreateAsset(nm8,a8);
        AssetDatabase.SaveAssets();
        // ---- assign
        x2.GetComponent<MeshFilter>().sharedMesh=nm2;
        x8.GetComponent<MeshFilter>().sharedMesh=nm8;
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,main))throw new Exception("Save failed");
        AssetDatabase.SaveAssets();
        Debug.Log("PLANTER_CLEANUP_DONE");
    }
}
