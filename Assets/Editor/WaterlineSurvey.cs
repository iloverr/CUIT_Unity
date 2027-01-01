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

    // Optional ground survey for the bank and entrance fit checks. All output
    // stays outside Assets. Vertex coordinates are in the original plan grid.
    public static void SurveyFootways(){
        EditorSceneManager.OpenScene(main);
        var campus=GameObject.Find("常州信息职业技术大学").transform;
        var cam=Camera.main;
        var nav=cam.GetComponent<CampusFly>();
        var floor=new CampusWalk(nav.elevations,nav.landscaping,nav.removedShrubCells);
        var dest="Logs/SurfaceSurvey/";
        Directory.CreateDirectory(dest);
        using(var bin=new BinaryWriter(File.Create(dest+"heights.bin")))
            for(int j=0;j<CampusWalk.Depth;j++)for(int i=0;i<CampusWalk.Width;i++)
                bin.Write((short)RoundToInt(1000*floor.Height(305+i*.25f,230+j*.25f)));
        var list=new List<string>();int count=0;
        Vector3 Survey(Vector3 p)=>new Vector3(p.x/Scale+727,p.y/Scale,561-p.z/Scale);
        using(var bin=new BinaryWriter(File.Create(dest+"top.bin"))){
            void Tri(int id,Vector3 p,Vector3 q,Vector3 r){
                if(Max(p.y,Max(q.y,r.y))<-.55f||Min(p.y,Min(q.y,r.y))>1.65f)return;
                var n=Vector3.Cross(q-p,r-p);
                if(Abs(n.y)<.0001f||n.y*n.y<n.sqrMagnitude*.24f)return;
                bin.Write(id);count++;
                void Point(Vector3 a){bin.Write(a.x);bin.Write(a.y);bin.Write(a.z);}
                Point(p);Point(q);Point(r);
            }
            foreach(var f in campus.GetComponentsInChildren<MeshFilter>()){
                var mesh=f.sharedMesh;var mr=f.GetComponent<MeshRenderer>();
                if(!mesh||!mr||!mr.enabled||!mesh.isReadable)continue;
                var low=Survey(mr.bounds.min);var high=Survey(mr.bounds.max);
                var t=Survey(f.transform.position);
                list.Add($"{mesh.name}\t{f.transform.parent.name}/{f.name}\t{t.x:F3}\t{t.y:F3}\t{t.z:F3}\t{low.x:F3}\t{low.y:F3}\t{high.z:F3}\t{high.x:F3}\t{high.y:F3}\t{low.z:F3}");
                if(low.y>1.65f||high.y<-.55f||mesh.name.StartsWith("Lake_Bank_"))continue;
                var mt=f.transform.localToWorldMatrix;
                var pts=mesh.vertices;var normals=mesh.normals;
                for(int j=0;j<pts.Length;j++)pts[j]=Survey(mt.MultiplyPoint3x4(pts[j]));
                for(int j=0;j<mesh.subMeshCount;j++){
                    string mat=mr.sharedMaterials[j].name;
                    if(new[]{"leaves","bark","evergreen","litter","blades","sedge","lawnSprigs"}.Contains(mat))continue;
                    var ix=mesh.GetTriangles(j);
                    for(int k=0;k<ix.Length;k+=3){
                        if(normals.Length==pts.Length&&mt.MultiplyVector(normals[ix[k]]+normals[ix[k+1]]+normals[ix[k+2]]).y<=0) continue;
                        Tri(list.Count-1,pts[ix[k]],pts[ix[k+1]],pts[ix[k+2]]);
                    }
                }
            }
            // Inspect the transformed instanced stone faces as actually prepared
            // by the scene, including exclusions and gym approach corrections.
            foreach(var batch in campus.GetComponentsInChildren<CampusInstances>()){
                if(!batch.fitGymPaving)continue;
                batch.Prepare();
                var field=typeof(CampusInstances).GetField("batches",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                var boxes=field.GetValue(batch) as System.Collections.IEnumerable;
                list.Add($"{batch.prototype.name}\t{batch.name}/pavers\t0\t0\t0\t0\t0\t0\t0\t0\t0");
                foreach(object b in boxes){
                    var transforms=(Matrix4x4[])b.GetType().GetField("transforms").GetValue(b);
                    foreach(var m in transforms){
                        Vector3 P(float x,float z)=>Survey(m.MultiplyPoint3x4(new Vector3(x,0,z)));
                        var p=P(-.5f,.5f);var q=P(.5f,.5f);var r=P(.5f,-.5f);var s=P(-.5f,-.5f);
                        Tri(list.Count-1,p,q,r);Tri(list.Count-1,p,r,s);
                    }
                }
            }
        }
        File.WriteAllLines(dest+"surfaces.tsv",list);
        var data=JsonUtility.FromJson<Data>(File.ReadAllText(root+"Layout.json"));
        var byName=campus.GetComponentsInChildren<MeshFilter>().Select(f=>f.sharedMesh).Where(m=>m).Distinct().ToArray();
        File.WriteAllLines(dest+"sources.txt",data.rows.Select(m=>{
            var mesh=byName.FirstOrDefault(asset=>asset.name.StartsWith(m.id));
            return mesh?AssetDatabase.GetAssetPath(mesh):"";
        }));
        Debug.Log($"CAMPUS_SURVEY_OK surfaces={list.Count} facets={count} marks={nav.landscaping.Length}");
    }
}
