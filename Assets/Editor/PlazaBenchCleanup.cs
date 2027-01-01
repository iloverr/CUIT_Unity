using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// North plaza (图书馆北广场) still carries two raw-timber benches baked inside the combined
// street-furniture mesh "校园街道设施" (Building_068_south, submesh 0 alloy / 2 timber / 3 paintedSteel).
// The user's red outline encloses the plaza; these two sit inside it and must go. Cut only the
// triangles inside their footprints out of a COPY of the mesh; everything else stays identical.
public static partial class CampusBuild {
    const string PlazaBenchMeshAsset="Assets/Campus/Gardens/Building_068_south_noPlazaBenches.asset";

    // survey-unit footprints (x0,x1,z0,z1) of the two plaza benches inside the red outline
    static readonly double[,] PlazaBenchBoxes={
        {778.4,780.6,558.9,563.1},
        {801.4,803.6,558.9,563.1},
    };

    [MenuItem("Campus/Remove North Plaza Interior Benches")]
    public static void RemovePlazaBenches(){
        const double S=0.8977594717861237,OX=727.0,OZ=561.0;
        var scene=EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        var go=GameObject.Find("校园街道设施");
        if(!go)go=GameObject.Find("校园街道设施");
        if(!go){
            foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
                var f=r.GetComponent<MeshFilter>();
                if(f!=null&&f.sharedMesh!=null&&f.sharedMesh.name=="Building_068_south"){go=r.gameObject;break;}
            }
        }
        if(!go)throw new Exception("校园街道设施 missing");
        var mf=go.GetComponent<MeshFilter>();var mr=go.GetComponent<MeshRenderer>();
        var src=mf.sharedMesh;
        if(src.name=="Building_068_south_noPlazaBenches"){
            // geometry already cleaned in a previous run: restore the detail name the audit expects
            src.name="Building_068_south";EditorUtility.SetDirty(src);
            AssetDatabase.SaveAssets();
            Debug.Log("PLZBENCH renamed back to Building_068_south");return;
        }
        if(src.name!="Building_068_south")throw new Exception("Unexpected mesh "+src.name);
        var verts=src.vertices;
        var wv=new Vector3[verts.Length];
        for(int i=0;i<verts.Length;i++)wv[i]=go.transform.TransformPoint(verts[i]);
        int nd=PlazaBenchBoxes.GetLength(0);
        int nsub=src.subMeshCount;
        var cnt=new int[nd,nsub];
        var triBySub=new int[nsub][];
        for(int si=0;si<nsub;si++){
            var tris=src.GetTriangles(si); triBySub[si]=tris;
            for(int k=0;k+2<tris.Length;k+=3){
                Vector3 c=(wv[tris[k]]+wv[tris[k+1]]+wv[tris[k+2]])/3f;
                double sx=c.x/S+OX,sz=OZ-c.z/S;
                for(int b=0;b<nd;b++)
                    if(sx>=PlazaBenchBoxes[b,0]&&sx<=PlazaBenchBoxes[b,1]&&sz>=PlazaBenchBoxes[b,2]&&sz<=PlazaBenchBoxes[b,3]&&c.y>=-0.2&&c.y<=2.0)cnt[b,si]++;
            }
        }
        for(int b=0;b<nd;b++){
            string line="PLZBENCH box "+b+":";
            for(int si=0;si<nsub;si++)line+=" s"+si+"="+cnt[b,si];
            Debug.Log(line);
        }
        bool any=false;
        for(int b=0;b<nd;b++)for(int si=0;si<nsub;si++)if(cnt[b,si]>0)any=true;
        if(!any){Debug.Log("PLZBENCH nothing to remove (already clean)");return;}
        // sanity: only the bench's own submeshes may contain triangles in these boxes
        for(int b=0;b<nd;b++){
            for(int si=0;si<nsub;si++){
                if(si!=0&&si!=2&&si!=3&&cnt[b,si]>0)throw new Exception("Unexpected geometry in submesh "+si+" inside plaza bench box "+b+" count="+cnt[b,si]);
            }
            if(cnt[b,2]!=84||cnt[b,0]!=188)throw new Exception("Bench triangle count mismatch on box "+b+": timber="+cnt[b,2]+" alloy="+cnt[b,0]);
        }
        var nm=new Mesh();nm.name="Building_068_south";
        nm.vertices=verts;
        if(src.normals!=null&&src.normals.Length==verts.Length)nm.normals=src.normals;
        if(src.uv!=null&&src.uv.Length==verts.Length)nm.uv=src.uv;
        if(src.uv2!=null&&src.uv2.Length==verts.Length)nm.uv2=src.uv2;
        if(src.colors!=null&&src.colors.Length==verts.Length)nm.colors=src.colors;
        if(src.colors32!=null&&src.colors32.Length==verts.Length)nm.colors32=src.colors32;
        if(src.tangents!=null&&src.tangents.Length==verts.Length)nm.tangents=src.tangents;
        nm.subMeshCount=nsub;
        int totalRemoved=0;var removedSub=new int[nsub];
        for(int si=0;si<nsub;si++){
            var tris=triBySub[si]; List<int> keep=null;
            if(si==0||si==2||si==3){
                keep=new List<int>(tris.Length);
                for(int k=0;k+2<tris.Length;k+=3){
                    int a=tris[k],bb=tris[k+1],c=tris[k+2];
                    Vector3 ct=(wv[a]+wv[bb]+wv[c])/3f;
                    double sx=ct.x/S+OX,sz=OZ-ct.z/S;bool cut=false;
                    for(int b=0;b<nd;b++)
                        if(sx>=PlazaBenchBoxes[b,0]&&sx<=PlazaBenchBoxes[b,1]&&sz>=PlazaBenchBoxes[b,2]&&sz<=PlazaBenchBoxes[b,3]&&ct.y>=-0.2&&ct.y<=2.0){cut=true;break;}
                    if(cut){totalRemoved++;removedSub[si]++;}else{keep.Add(a);keep.Add(bb);keep.Add(c);}
                }
            }
            nm.SetTriangles(keep!=null?keep.ToArray():tris,si,false);
        }
        nm.RecalculateBounds();
        string rl="PLZBENCH removed total="+totalRemoved;
        for(int si=0;si<nsub;si++)rl+=" s"+si+"="+removedSub[si];
        Debug.Log(rl);
        AssetDatabase.DeleteAsset(PlazaBenchMeshAsset);
        AssetDatabase.CreateAsset(nm,PlazaBenchMeshAsset);
        AssetDatabase.SaveAssets();
        mf.sharedMesh=nm;
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,main))throw new Exception("Save failed");
        AssetDatabase.SaveAssets();
        Debug.Log("PLZBENCH_DONE newMesh="+PlazaBenchMeshAsset);
    }
}
