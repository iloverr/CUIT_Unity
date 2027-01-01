using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// The white-tiled promenade in front of the 文博楼 teaching buildings (east side of the S1 arc road)
// carries 8 baked benches that live inside the combined street-furniture mesh ("校园街道设施",
// Building_068_revised). They share that mesh with lamps, bins, paving and furniture elsewhere,
// so they cannot be deleted as GameObjects. This cuts only the timber slats (submesh 2) and the
// alloy frame parts (submesh 0) of those 8 benches out of a COPY of the mesh; everything else
// (tile paving, lamps, bins, green-belt benches, other furniture on campus) stays identical.
public static partial class CampusBuild {
    const string TileBenchMeshAsset="Assets/Campus/Gardens/Building_068_revised_noTileBenches.asset";

    // survey-unit footprints (x0,x1,z0,z1) of the 13 timber benches on the white tiles
    // (the 13th, at the 文博楼 B round pavilion, is made of small separate alloy/timber parts, same 188+84 tris)
    static readonly double[,] TileBenchBoxes={
        {929.40,931.40,357.60,360.60},
        {939.91,941.55,383.14,386.03},
        {944.16,945.68,396.23,399.13},
        {947.76,949.15,409.51,412.42},
        {952.94,954.08,436.55,439.42},
        {954.52,955.52,450.22,453.08},
        {955.41,956.28,463.96,466.79},
        {954.96,955.90,491.44,494.29},
        {953.66,954.74,505.12,507.99},
        {951.67,952.88,518.73,521.62},
        {945.68,947.15,545.58,548.48},
        {941.69,943.28,558.75,561.65},
        {937.04,938.75,571.72,574.61},
    };

    [MenuItem("Campus/Remove Tile Promenade Benches")]
    public static void RemoveTileBenches(){
        const double S=0.8977594717861237,OX=727.0,OZ=561.0;
        var scene=EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        var go=GameObject.Find("校园街道设施");
        if(!go)throw new Exception("校园街道设施 missing");
        var mf=go.GetComponent<MeshFilter>();var mr=go.GetComponent<MeshRenderer>();
        var src=mf.sharedMesh;
        if(src.name!="Building_068_revised"&&src.name!="Building_068_revised_noTileBenches")throw new Exception("Unexpected mesh "+src.name);
        var verts=src.vertices;
        var wv=new Vector3[verts.Length];
        for(int i=0;i<verts.Length;i++)wv[i]=go.transform.TransformPoint(verts[i]);
        // pre-check: count triangles per bench box & submesh
        int nd=TileBenchBoxes.GetLength(0);
        var timCnt=new int[nd];var allCnt=new int[nd];
        for(int si=0;si<src.subMeshCount;si++){
            var tris=src.GetTriangles(si);
            for(int k=0;k+2<tris.Length;k+=3){
                Vector3 c=(wv[tris[k]]+wv[tris[k+1]]+wv[tris[k+2]])/3f;
                double sx=c.x/S+OX,sz=OZ-c.z/S;
                for(int b=0;b<nd;b++){
                    if(sx>=TileBenchBoxes[b,0]-0.5&&sx<=TileBenchBoxes[b,1]+0.5&&sz>=TileBenchBoxes[b,2]-0.5&&sz<=TileBenchBoxes[b,3]+0.5&&c.y<=2.2){
                        if(si==2)timCnt[b]++;if(si==0)allCnt[b]++;
                    }
                }
            }
        }
        int expectedBenches=0;
        for(int b=0;b<nd;b++){
            Debug.Log("TILEBENCH box "+b+" timberTris="+timCnt[b]+" alloyTris="+allCnt[b]);
            if(timCnt[b]==84){ if(allCnt[b]<150||allCnt[b]>220)throw new Exception("Alloy count mismatch on box "+b+": "+allCnt[b]); expectedBenches++; }
            else if(timCnt[b]!=0||allCnt[b]!=0)throw new Exception("Timber count mismatch on box "+b+": "+timCnt[b]+" alloy="+allCnt[b]);
        }
        // build filtered mesh
        var nm=new Mesh();nm.name="Building_068_revised_noTileBenches";
        nm.vertices=verts;
        if(src.normals!=null&&src.normals.Length==verts.Length)nm.normals=src.normals;
        if(src.uv!=null&&src.uv.Length==verts.Length)nm.uv=src.uv;
        if(src.uv2!=null&&src.uv2.Length==verts.Length)nm.uv2=src.uv2;
        if(src.colors!=null&&src.colors.Length==verts.Length)nm.colors=src.colors;
        if(src.colors32!=null&&src.colors32.Length==verts.Length)nm.colors32=src.colors32;
        if(src.tangents!=null&&src.tangents.Length==verts.Length)nm.tangents=src.tangents;
        nm.subMeshCount=src.subMeshCount;
        int totalRemoved=0;var removedSub=new int[src.subMeshCount];
        for(int si=0;si<src.subMeshCount;si++){
            var tris=src.GetTriangles(si);
            List<int> keep=null;
            if(si==0||si==2){
                keep=new List<int>(tris.Length);
                for(int k=0;k+2<tris.Length;k+=3){
                    int a=tris[k],bb=tris[k+1],c=tris[k+2];
                    Vector3 ct=(wv[a]+wv[bb]+wv[c])/3f;
                    double sx=ct.x/S+OX,sz=OZ-ct.z/S;bool cut=false;
                    for(int b=0;b<nd;b++){
                        if(sx>=TileBenchBoxes[b,0]-0.5&&sx<=TileBenchBoxes[b,1]+0.5&&sz>=TileBenchBoxes[b,2]-0.5&&sz<=TileBenchBoxes[b,3]+0.5&&ct.y<=2.2){cut=true;break;}
                    }
                    if(cut){totalRemoved++;removedSub[si]++;}else{keep.Add(a);keep.Add(bb);keep.Add(c);}
                }
            }
            nm.SetTriangles(keep!=null?keep.ToArray():tris,si,false);
        }
        nm.RecalculateBounds();
        Debug.Log("TILEBENCH removed total="+totalRemoved+" sub0="+removedSub[0]+" sub2="+removedSub[2]);
        if(totalRemoved!=expectedBenches*(84+188))throw new Exception("Unexpected removed triangle count "+totalRemoved+" expected="+expectedBenches*(84+188));
        // save copy as new asset and assign
        AssetDatabase.DeleteAsset(TileBenchMeshAsset);
        AssetDatabase.CreateAsset(nm,TileBenchMeshAsset);
        AssetDatabase.SaveAssets();
        mf.sharedMesh=nm;
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,main))throw new Exception("Save failed");
        AssetDatabase.SaveAssets();
        Debug.Log("TILEBENCH_DONE removed="+totalRemoved+" newMesh="+TileBenchMeshAsset+" rendererMats="+mr.sharedMaterials.Length);
    }
}
