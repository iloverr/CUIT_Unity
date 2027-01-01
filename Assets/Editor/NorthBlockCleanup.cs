using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Removes the two raised dark-green flat blocks (long, low slabs) on the lawn between the
// 图文信息中心 south facade and the 天鹅湖 north shore. They are baked into "图书馆 · 南北题字与钢架"
// (Building_008): 8 enamel (sub0) + 2 granite (sub1) triangles per block. Only those 20 triangles
// are cut out of a copy of the mesh; everything else in the mesh stays identical.
public static partial class CampusBuild {
    const string NorthBlockMeshAsset="Assets/Campus/Meshes/Building_008_noBlocks.asset";
    static readonly double[,] NorthBlockBoxes={ {718.0,760.0,631.0,642.0}, {822.0,864.0,631.0,642.0} };

    [MenuItem("Campus/Remove North Bank Blocks")]
    public static void RemoveNorthBankBlocks(){
        const double S=0.8977594717861237,OX=727.0,OZ=561.0;
        var scene=EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        GameObject go=null; MeshRenderer mr=null; MeshFilter mf=null;
        foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
            var f=r.GetComponent<MeshFilter>();
            if(f&&f.sharedMesh&&f.sharedMesh.name.Contains("Building_008")){go=r.gameObject;mr=r;mf=f;break;}
        }
        if(!go)throw new Exception("Building_008 renderer missing");
        var src=mf.sharedMesh;
        if(src.name!="Building_008"&&src.name!="Building_008_noBlocks")throw new Exception("Unexpected mesh "+src.name);
        var verts=src.vertices;
        var wv=new Vector3[verts.Length];
        for(int i=0;i<verts.Length;i++)wv[i]=go.transform.TransformPoint(verts[i]);
        int nd=2;
        var remSub=new int[src.subMeshCount];
        var keptCount=new int[src.subMeshCount];
        var nm=new Mesh();nm.name="Building_008_noBlocks";
        nm.vertices=verts;
        if(src.normals!=null&&src.normals.Length==verts.Length)nm.normals=src.normals;
        if(src.uv!=null&&src.uv.Length==verts.Length)nm.uv=src.uv;
        if(src.uv2!=null&&src.uv2.Length==verts.Length)nm.uv2=src.uv2;
        if(src.colors!=null&&src.colors.Length==verts.Length)nm.colors=src.colors;
        if(src.colors32!=null&&src.colors32.Length==verts.Length)nm.colors32=src.colors32;
        if(src.tangents!=null&&src.tangents.Length==verts.Length)nm.tangents=src.tangents;
        nm.subMeshCount=src.subMeshCount;
        int totalRemoved=0;
        for(int si=0;si<src.subMeshCount;si++){
            var tris=src.GetTriangles(si);
            List<int> keep=null;
            if(si==0||si==1){
                keep=new List<int>(tris.Length);
                for(int k=0;k+2<tris.Length;k+=3){
                    int a=tris[k],bb=tris[k+1],c=tris[k+2];
                    Vector3 ct=(wv[a]+wv[bb]+wv[c])/3f;
                    double sx=ct.x/S+OX,sz=OZ-ct.z/S;bool cut=false;
                    if(ct.y>=0.03f&&ct.y<=1.2f){
                        for(int b=0;b<nd;b++){
                            if(sx>=NorthBlockBoxes[b,0]&&sx<=NorthBlockBoxes[b,1]&&sz>=NorthBlockBoxes[b,2]&&sz<=NorthBlockBoxes[b,3]){cut=true;break;}
                        }
                    }
                    if(cut){totalRemoved++;remSub[si]++;}else{keep.Add(a);keep.Add(bb);keep.Add(c);}
                }
            }
            nm.SetTriangles(keep!=null?keep.ToArray():tris,si,false);
        }
        nm.RecalculateBounds();
        Debug.Log("NBLOCK removed total="+totalRemoved+" sub0="+remSub[0]+" sub1="+remSub[1]+" src="+src.name);
        bool alreadyDone=src.name=="Building_008_noBlocks";
        if(!alreadyDone && !(remSub[0]==16&&remSub[1]==4))throw new Exception("Unexpected removed triangle count "+totalRemoved+" (sub0="+remSub[0]+", sub1="+remSub[1]+")");
        if(alreadyDone && totalRemoved!=0)throw new Exception("Unexpected extra removal");
        if(totalRemoved>0){
            AssetDatabase.DeleteAsset(NorthBlockMeshAsset);
            AssetDatabase.CreateAsset(nm,NorthBlockMeshAsset);
            AssetDatabase.SaveAssets();
            mf.sharedMesh=nm;
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene,main))throw new Exception("Save failed");
            AssetDatabase.SaveAssets();
        }
        Debug.Log("NBLOCK_DONE removed="+totalRemoved+" mesh="+mf.sharedMesh.name+" asset="+NorthBlockMeshAsset);
    }
}


