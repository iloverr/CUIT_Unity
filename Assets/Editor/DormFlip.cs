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

    public static void DormFlip(){
        var scene=EditorSceneManager.OpenScene(main);
        var campus=GameObject.Find("常州信息职业技术大学").transform;
        const string group="19 宿舍楼门向与垃圾桶";
        var old=campus.Find(group);
        var fly=Camera.main.GetComponent<CampusFly>();
        int original=fly.landscaping.Length;
        if(old){
            original=int.Parse(old.GetChild(0).name.Split(' ').Last());
            UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        var site=Add(group,campus);
        Add("原有漫游分区 "+original,site);
        var w=new SurveyRepairs(campus,site,JsonUtility.FromJson<Data>(File.ReadAllText(root+"Layout.json")));
        var revision=new CampusRevision(w,null);
        revision.FlipDorms();
        var mood=Camera.main.GetComponent<CampusEvening>();
        if(mood&&mood.luminaires)UnityEngine.Object.DestroyImmediate(mood.luminaires.gameObject);
        EveningLighting(campus,campus.Find(SurveyGroup),w.data);
        fly.landscaping=fly.landscaping.Take(original).Concat(w.patches).ToArray();
        EditorUtility.SetDirty(fly);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,main))throw new Exception(main);
        AssetDatabase.SaveAssets();

    }


    sealed partial class CampusRevision {
        public void FlipDorms(){
            random=new System.Random(47103);
            ClearApproach();
            var desk=w.campus.GetComponentsInChildren<Transform>().Single(t=>t.name=="一站式学生社区服务中心");
            foreach(int num in new[]{1,2,4,5,6,9}){
                var (x,z,_,_)=homes[num-1];
                int s=SouthEntrance(num)?1:-1;
                var old=w.campus.GetComponentsInChildren<MeshFilter>().SingleOrDefault(f=>f.sharedMesh&&f.sharedMesh.name==$"Home_Bins_{num:D2}");
                if(old){
                    if(num is 5 or 6 or 9)KeepPaving(old,num);
                    else UnityEngine.Object.DestroyImmediate(old.gameObject);
                }
                // Reopen the former bin footprints and reset the old treads.
                if(num==1)w.Rect(x-10.15f,z+10.59f,x-6.84f,z+12.56f,111);
                else{
                    float bx=x+5.86f*s;
                    w.Rect(bx-.9f,z-13.09f*s,bx+.9f,z-(num==9?15.65f:16.6f)*s,111);
                }
                w.Rect(x-5.4f,z-s*11.32f,x+5.4f,z-s*12.82f,111);
                w.Rect(x-5.4f,z-s*10.28f,x+5.4f,z-s*11.29f);
                w.Rect(x-2.48f,z+s*10.3f,x+2.48f,z+s*11.63f,111);
                Residence(num-1);
                if(num==9)CutServiceFront(w.Node(34),desk,w.data.rows[34]);
                ClearDorm(num-1);
            }
            Debug.Log("CAMPUS_DORM_FLIP north=1,2 south=4,5,6,9");
        }
        static void KeepPaving(MeshFilter f,int num){
            // These original aprons are also part of the footway. Keep the paving,
            // including the planting bed around the existing tree at number 6.
            var r=f.GetComponent<MeshRenderer>();
            var m=UnityEngine.Object.Instantiate(f.sharedMesh);
            var mats=r.sharedMaterials;
            int start=Array.FindIndex(mats,t=>t.name=="joint");
            if(start<=0)throw new Exception("Missing courtyard paving "+num);
            var tris=Enumerable.Range(start,m.subMeshCount-start).Select(i=>m.GetTriangles(i)).ToArray();
            m.subMeshCount=tris.Length;
            for(int i=0;i<tris.Length;i++)m.SetTriangles(tris[i],i,false);
            m.name=$"Dorm_Courtyard_{num:D2}";
            f.sharedMesh=GardenMesh.Persist(GardenMesh.folder+m.name+".asset",m);
            r.sharedMaterials=mats.Skip(start).ToArray();
            f.name=num+" 幢 · 北侧铺地";
            EditorUtility.SetDirty(f);EditorUtility.SetDirty(r);
        }
        void ClearApproach(){
            // Keep the two osmanthus trees and their root patches on the grass
            // either side of the north walk. Use the original per-tree ranges.
            var trees=UnityEngine.Object.Instantiate(Prior(77,"_infill"));
            var soil=UnityEngine.Object.Instantiate(Prior(394,"_south"));
            var v=trees.vertices;var p=soil.vertices;
            void Shift(int a,int b,float x,float z,float nx,float nz,int c,int count){
                var delta=At(nx,nz)-At(x,z);
                for(int i=a;i<a+308;i++)v[i]+=delta;
                for(int i=b;i<b+172;i++)v[i]+=delta;
                for(int i=c;i<c+count;i++)p[i]+=delta;
                w.Disc(x,z,1.15f,-9);
                w.Disc(nx,nz,.63f);
            }
            Shift(24596,112912,1076.9535f,765.5379f,1067.9f,765.94f,35955,30);
            Shift(44572,127396,1080.2643f,763.8027f,1085.82f,766.74f,35877,21);
            void Set(int id,Mesh m,Vector3[] points){
                m.vertices=points;m.RecalculateBounds();
                m.name=w.data.rows[id].id+"_dormApproach";
                var node=w.Node(id);
                node.sharedMesh=GardenMesh.Persist(GardenMesh.folder+m.name+".asset",m);
                EditorUtility.SetDirty(node);
            }
            Set(77,trees,v);Set(394,soil,p);
            var corner=At(1069.88f,769.76f);
            var apron=new Rect(corner.x,corner.z,14.24f*Scale,6.96f*Scale);
            foreach(var layer in w.campus.GetComponentsInChildren<CampusInstances>()){
                if(layer.layout.name is "Set_289" or "Set_290" or "Set_293" or "Set_295"){
                    if(layer.plantedAreas.Contains(apron))continue;
                    layer.plantedAreas=layer.plantedAreas.Append(apron).ToArray();
                    EditorUtility.SetDirty(layer);
                }
            }
        }
    }
}
