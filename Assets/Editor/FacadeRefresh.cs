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

    public static void FacadeRefresh(){
        var scene=EditorSceneManager.OpenScene(main);
        var campus=GameObject.Find("常州信息职业技术大学").transform;
        const string group="18 文道连廊与公寓入口";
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
        revision.UpdateFacades();
        var mood=Camera.main.GetComponent<CampusEvening>();
        if(mood&&mood.luminaires)UnityEngine.Object.DestroyImmediate(mood.luminaires.gameObject);
        EveningLighting(campus,campus.Find(SurveyGroup),w.data);
        fly.landscaping=fly.landscaping.Take(original).Concat(w.patches).ToArray();
        EditorUtility.SetDirty(fly);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,main))throw new Exception(main);
        AssetDatabase.SaveAssets();
        FacadeBefore();
    }

    sealed partial class CampusRevision {
        // The imported shell still contains complete first-floor windows behind the
        // earlier doorway. Keep their original mullions, sills and wall texture.
        void RestoreSouth(int j){
            float x=j==2?640:649,z=492+j*58;
            int id=9+j;
            w.Change(id,(slot,p,tint)=>{
                if(Abs(p.x-x)>6.1f||p.y>4.59f||p.z<z-.51f||p.z>z+3.52f)return true;
                string key=w.data.rows[id].keys[slot];
                return key switch{
                    "renderCoat"=>tint!=0xd8ebef && tint!=0x4d5a67,
                    "pane"=>tint!=0xd8caaf,
                    "granite"=>tint!=0xd8ebef&&tint!=0x727c77,
                    "enamel"=>tint!=0x4d5a67,
                    "alloy"=>tint!=0x4e402d,
                    "metalType" or "copper"=>false,
                    _=>true
                };
            });
            w.Rect(x-7.2f,z+.18f,x+7.2f,z+3.76f,111);
            w.Rect(x-6.1f,z-2.1f,x+6.1f,z+.17f);
        }
        void CorridorEntry(int j){
            float z=509+58*j;
            var t=Frame("文道楼 · "+(j==0?"AB":"BC")+" 连廊西门",554.84f,z,90);
            var f=w.Node(9+j);
            // Centre the opening on two existing glazing modules.
            CampusCut.Carve(f,f.sharedMesh,t,SouthId(9+j),BoxLimits(-1.49f,-.05f,-.5f,1.49f,3.16f,3.81f));
            var g=new GardenMesh();
            foreach(int s in new[]{-1,1}){
                Block(g,"alloy",steel,s*1.45f,1.64f,.072f,.101f,3.08f,.38f);
                Block(g,"ashlar",0xd2cfc7,s*1.52f,.513f,.087f,.205f,.88f,.36f);
            }
            Block(g,"alloy",steel,0,3.134f,.078f,3.02f,.11f,.4f);
            Block(g,"slab",0xcac7bf,0,.064f,-.406f,3.57f,.148f,1.32f);
            Block(g,"granite",0x999990,0,.113f,-1.06f,3.57f,.05f,.075f);
            EntryGlass(t,g,"Link_"+j,2.81f,.217f,3.115f,2);
            g.Place(t,"Wendao_Link_"+j);
            w.Rect(553.74f,z-1.77f,554.89f,z+1.77f,138);
            w.Rect(554.92f,z-1.5f,555.45f,z+1.5f);
        }
        void RestWindows(){
            var t=Frame("休息室 · 临天健楼侧窗",546.56f,809.35f,180);
            var g=new GardenMesh();
            foreach(var (u,width,bays) in new[]{(-4.47f,1.73f,2),(-1.29f,2.7f,3),(3.23f,3.65f,4)}){
                Glazing(g,u,1.02f,-.037f,width,1.58f,bays);
                Block(g,"granite",stone,u,.95f,-.085f,width+.22f,.137f,.288f);
                Block(g,"alloy",0x899391,u,2.641f,-.067f,width+.166f,.064f,.19f);
                foreach(var side in new[]{-1,1})
                    Block(g,"alloy",steel,u+side*width*.5f,1.81f,-.052f,.086f,1.59f,.137f);
            }
            g.Place(t,"Rest_EndWindows");
        }
        public void ClearDorm(int j){
            var f=w.Node(j+26);
            string key=w.data.rows[j+26].id;
            string name=key+"_clearEntry";
            var source=f.sharedMesh;
            if(source.name==name)source=Prior(j+26,j==8?"_service":SouthEntrance(j+1)==homes[j].north?"_revised":"_balcony");
            var copy=UnityEngine.Object.Instantiate(source);
            var color=copy.colors32;
            var (x,z,_,_)=homes[j];
            float side=SouthEntrance(j+1)?1:-1;
            var v=copy.vertices;
            var counts=new int[3];
            FilterFaces(copy,(a,b,c)=>{
                var k=color[a];
                if(k.r!=45||k.g!=64||k.b!=78)return false;
                var p=f.transform.TransformPoint((v[a]+v[b]+v[c])/3)/Scale;
                float u=p.x+727-x,d=(561-p.z-z)*side;
                int slot=RoundToInt(u/1.23f);
                if(Abs(slot)>1||Abs(u-slot*1.23f)>.14f||d<10.13f||d>11.43f||p.y<.58f||p.y>1.62f)return false;
                counts[slot+1]++;
                return true;
            });
            if(counts.Any(n=>n!=12))throw new Exception($"Unexpected dorm blocks {j+1}: "+string.Join(",",counts));
            copy.name=name;
            f.sharedMesh=GardenMesh.Persist(GardenMesh.folder+name+".asset",copy);
            EditorUtility.SetDirty(f);
        }
        public void UpdateFacades(){
            for(int j=0;j<3;j++){
                var entry=w.campus.GetComponentsInChildren<MeshFilter>().SingleOrDefault(f=>f.sharedMesh&&f.sharedMesh.name=="Wendao_South_"+j);
                if(entry)UnityEngine.Object.DestroyImmediate(entry.gameObject);
                RestoreSouth(j);
                var disc=w.campus.GetComponentsInChildren<MeshFilter>().Single(f=>f.sharedMesh&&f.sharedMesh.name=="Rotunda_"+(9+j));
                DiscShell(disc.transform,9+j);
                if(j<2)CorridorEntry(j);
            }
            RestWindows();
            for(int j=0;j<homes.Length;j++)ClearDorm(j);
            Debug.Log("CAMPUS_FACADES south=3 linkDoors=2 windowGroups=3 dormBlocksRemoved=36");
        }
    }
}
