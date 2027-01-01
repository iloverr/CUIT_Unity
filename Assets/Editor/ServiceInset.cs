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

    // Reuse the existing topiary models without touching other landscaping.
    static void ExistingPlants(Transform campus){
        var table=campus.GetComponentsInChildren<MeshFilter>()
            .Where(f=>f.sharedMesh&&f.sharedMesh.name.StartsWith("Shrub_")).ToLookup(f=>f.sharedMesh.name);
        (Mesh,Material[]) Model(string name){
            var sample=table[name].FirstOrDefault();
            return sample?(sample.sharedMesh,sample.GetComponent<MeshRenderer>().sharedMaterials):default;
        }
        shrubs=Enumerable.Range(0,6).Select(i=>(Model("Shrub_"+i+"_Detail"),Model("Shrub_"+i+"_Far"))).ToArray();
    }
    public static void ServiceInset(){
        var scene=EditorSceneManager.OpenScene(main);
        var campus=GameObject.Find("常州信息职业技术大学").transform;
        var area=campus.Find(SurveyGroup).Find("9 幢 · 学生社区服务中心");
        var old=area.Find("一站式学生社区服务中心");
        var fly=Camera.main.GetComponent<CampusFly>();
        var data=JsonUtility.FromJson<Data>(File.ReadAllText(root+"Layout.json"));
        ExistingPlants(campus);
        UnityEngine.Object.DestroyImmediate(old.gameObject);
        ServiceLobby(campus,area,data.rows[34]);
        var w=new SurveyRepairs(campus,area,data);
        new CampusRevision(w,null).ClearDorm(8);
        var mood=Camera.main.GetComponent<CampusEvening>();
        if(mood&&mood.luminaires)UnityEngine.Object.DestroyImmediate(mood.luminaires.gameObject);
        EveningLighting(campus,campus.Find(SurveyGroup),data);
        var grades=new List<CampusWalk.Patch>();
        ServiceGrades(grades);
        // Only replace the old service-zone marks. Do not disturb the dorm core.
        bool Local(CampusWalk.Patch p){
            var q=(p.center-At(700.5f,796))/Scale;
            return (Abs(q.x)<.001f||Abs(q.x-(ServiceX-700.5f))<.001f||Abs(q.x-(ServiceX-700.59f))<.001f)&&Abs(q.z)<5.25f&&p.overwrite&&!p.round&&p.halfSize.x<9.18f*Scale;
        }
        var shore=campus.Find(LakeGroup);
        int count=shore?int.Parse(shore.GetChild(0).name.Split(' ').Last()):fly.landscaping.Length;
        var prior=fly.landscaping.Take(count).Where(p=>!Local(p)).Concat(grades).ToArray();
        if(shore)shore.GetChild(0).name="原有漫游分区 "+prior.Length;
        fly.landscaping=prior.Concat(fly.landscaping.Skip(count)).ToArray();
        EditorUtility.SetDirty(fly);
        var lobby=area.Find("一站式学生社区服务中心");
        var fascia=lobby.GetComponentsInChildren<MeshFilter>().Single(f=>f.sharedMesh.name=="Service_Header");
        float front=561-fascia.GetComponent<MeshRenderer>().bounds.min.z/Scale;
        if(front>=ParapetZ || front<ServiceZ+3.10f)throw new InvalidOperationException("Fascia outside reveal");
        Debug.Log($"CAMPUS_SERVICE_INSET letters={front:F3} outer={ParapetZ:F3} margin={(ParapetZ-front)*Scale:F3}m");
        NavigationAudit();
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,main))throw new Exception(main);
        Debug.Log("CAMPUS_INSET_SAVED");
    }
}
