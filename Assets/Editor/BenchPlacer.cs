using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Places copies of the existing SlatBench along the hand-marked park paths.
// Only creates its own child group "公园长椅 · 手绘路网"; every pre-existing bench and prop is left untouched.
public static partial class CampusBuild {
    const string ParkBenchGroup="公园长椅 · 手绘路网";
    const string BenchPlanFile=dataFolder+"BenchPlan.csv";

    [MenuItem("Campus/Place Park Benches (BenchPlan)")]
    public static void PlaceParkBenches(){
        var scene=EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        var rootObject=GameObject.Find("常州信息职业技术大学");
        if(!rootObject)throw new Exception("Campus root missing");
        var benches=rootObject.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="木条长椅与步道灯");
        if(!benches)throw new Exception("Bench parent '木条长椅与步道灯' missing");
        var sourceFilter=benches.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f=>f.sharedMesh&&f.sharedMesh.name=="SlatBench");
        if(!sourceFilter)throw new Exception("SlatBench mesh not found on existing benches");
        var sourceMesh=sourceFilter.sharedMesh;
        var sourceMats=sourceFilter.GetComponent<MeshRenderer>().sharedMaterials;
        if(sourceMats==null||sourceMats.Length!=sourceMesh.subMeshCount)throw new Exception("SlatBench material mismatch");
        var existingBefore=benches.GetComponentsInChildren<MeshFilter>(true).Where(f=>f!=sourceFilter&&f.name.StartsWith("长椅 ")).Select(f=>f.name).OrderBy(n=>n).ToArray();

        string[] lines;
        try{lines=File.ReadAllLines(BenchPlanFile);}
        catch(Exception e){throw new Exception("Cannot read "+BenchPlanFile+": "+e.Message);}
        // Old instance of OUR OWN group only is replaced; nothing else is ever destroyed.
        var previous=benches.Find(ParkBenchGroup);
        if(previous)UnityEngine.Object.DestroyImmediate(previous.gameObject);
        var group=Add(ParkBenchGroup,benches);
        group.localPosition=Vector3.zero;group.localRotation=Quaternion.identity;group.localScale=Vector3.one;

        const double S=0.8977594717861237,OX=727.0,OZ=561.0;
        var subgroups=new Dictionary<string,Transform>();
        int count=0; var first=Vector3.zero;
        foreach(var raw in lines){
            if(string.IsNullOrWhiteSpace(raw)||raw[0]=='#')continue;
            var p=raw.Split('|');
            if(p.Length!=5)throw new Exception("Bad BenchPlan line: "+raw);
            float sx=float.Parse(p[1],CultureInfo.InvariantCulture);
            float sz=float.Parse(p[2],CultureInfo.InvariantCulture);
            float fx=float.Parse(p[3],CultureInfo.InvariantCulture);
            float fz=float.Parse(p[4],CultureInfo.InvariantCulture);
            string gn=p[0];
            if(!subgroups.TryGetValue(gn,out var sub)){
                sub=Add(gn,group);
                sub.localPosition=Vector3.zero;sub.localRotation=Quaternion.identity;sub.localScale=Vector3.one;
                subgroups[gn]=sub;
            }
            count++;
            var t=Add("公园长椅 "+count.ToString("000"),sub);
            t.position=new Vector3((float)((sx-OX)*S),0f,(float)((OZ-sz)*S));
            // SlatBench faces local -Z (backrest at +Z); forward=+Z is the back, so aim local -Z at the road.
            // Survey +Z is north, Unity +Z is south -> world forward = (fx, 0, -fz); yaw from local -Z.
            float yaw=Mathf.Atan2(-fx,fz)*Mathf.Rad2Deg;
            t.rotation=Quaternion.Euler(0f,yaw,0f);
            t.localScale=Vector3.one;
            GardenMesh.Place(t,sourceMesh,sourceMats);
            if(count==1)first=t.position;
        }
        if(count==0)throw new Exception("BenchPlan is empty");

        var existingAfter=benches.GetComponentsInChildren<MeshFilter>(true).Where(f=>f!=sourceFilter&&!f.transform.IsChildOf(group)&&f.name.StartsWith("长椅 ")).Select(f=>f.name).OrderBy(n=>n).ToArray();
        if(!existingBefore.SequenceEqual(existingAfter))
            throw new Exception("Pre-existing benches changed: "+string.Join(",",existingBefore)+" -> "+string.Join(",",existingAfter));

        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,main))throw new Exception("Save failed");
        AssetDatabase.SaveAssets();
        Debug.Log($"BENCH_PLACED count={count} groups={subgroups.Count} keptExisting={existingAfter.Length} first=({first.x:F2},{first.y:F2},{first.z:F2})");
        Check();
    }

    [MenuItem("Campus/Render Bench Views")]
    public static void RenderBenchViews(){
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        var cam=Camera.main;
        if(!cam)throw new Exception("No main camera");
        const double S=0.8977594717861237,OX=727.0,OZ=561.0;
        Vector3 W(double sx,double sz,double h)=>new Vector3((float)((sx-OX)*S),(float)h,(float)((OZ-sz)*S));
        var rt=new RenderTexture(1600,900,24);rt.antiAliasing=2;
        cam.targetTexture=rt;QualitySettings.shadowDistance=220;
        void Shot(string title,Vector3 eye,Vector3 aim,float fov=55f){
            cam.fieldOfView=fov;
            cam.transform.position=eye;
            cam.nearClipPlane=Mathf.Clamp(eye.y*.0054f,.06f,2.8f);
            cam.transform.LookAt(aim);
            cam.Render();cam.Render();
            RenderTexture.active=rt;
            var im=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();
            File.WriteAllBytes("Logs/bench_"+title+".jpg",im.EncodeToJPG(93));
            UnityEngine.Object.DestroyImmediate(im);
            RenderTexture.active=null;
        }
        Shot("ring_top",new Vector3(W(791,479,0).x,175f,W(791,479,0).z),W(791,479,0),42f);
        Shot("ring_oblique",W(690,590,42),W(800,470,0),55f);
        Shot("west_avenue",W(703,535,2.2),W(702,430,1.2),60f);
        Shot("diagonal",W(735,460,2.0),W(800,440,1.0),60f);
        Shot("library_south",W(700,712,26),W(760,640,0),55f);
        Shot("south_road",W(600,714,3.2),W(700,714,1.2),60f);
        Shot("east_bowl",W(950,640,10),W(890,585,0),55f);
        // step-2 rework views
        Shot("park2_top",new Vector3(W(850,520,0).x,230f,W(850,520,0).z),W(850,520,0),42f);
        Shot("arc_top",new Vector3(W(896,505,0).x,95f,W(896,505,0).z),W(896,505,0),42f);
        Shot("arc_eye",W(868,528,3.0),W(884,505,1.2),60f);
        Shot("bend_eye",W(898,566,2.6),W(878,576,1.2),60f);
        Shot("arc_eye2",W(858,505,2.4),W(884,505,1.4),60f);
        Shot("west2_eye",W(720,545,6),W(708,470,1.2f),60f);
        Shot("west2_eyeb",W(700,430,1.8f),W(704,540,1.2f),60f);
        Shot("diag2_eye",W(730,470,2.0f),W(800,440,1.0f),60f);
        cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);
        Debug.Log("BENCH_VIEWS_OK");
    }
}
