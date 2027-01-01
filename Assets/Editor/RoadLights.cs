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

    const string RoadLightGroup="22 道路补灯 · 路口与沿线步道";
    const float PoleRadius=.334f;

    // Coordinates are in the same survey frame as RoadWalk.txt. The base rests
    // on the verge or paving. Local -Z points from the pole towards the street.
    // Columns: section, X, Z, walk height in mm, yaw, optional finished paving
    // height in mm where a later stone overlay is higher than the walk surface.
    static IEnumerable<(string label,Vector3 foot,float yaw,float ground)> StreetSites(){
        float Number(string s)=>float.Parse(s,System.Globalization.CultureInfo.InvariantCulture);
        foreach(string line in File.ReadLines(dataFolder+"RoadLights.txt")){
            var parts=line.Split(' ');
            if(parts.Length<5||parts.Length>6)throw new InvalidDataException(line);
            float ground=Number(parts[3])*.001f;
            float baseY=parts.Length==6?Number(parts[5])*.001f:ground;
            yield return (parts[0],At(Number(parts[1]),Number(parts[2]),baseY),Number(parts[4]),ground);
        }
    }

    static void AuditRoadLights(Transform campus,CampusEvening mood){
        var group=campus.Find(RoadLightGroup);
        var sites=StreetSites().ToArray();
        if(!group||group.childCount!=sites.Length)throw new InvalidDataException("Streetlight count");
        var field=mood.luminaires.GetComponent<MeshFilter>();
        var halos=field.sharedMesh.vertices.Select(p=>field.transform.TransformPoint(p)).ToArray();
        for(int k=0;k<sites.Length;k++){
            var t=group.GetChild(k);var site=sites[k];
            var bulb=t.TransformPoint(V(0,5.456f,-.86f));
            if((site.foot-t.position).sqrMagnitude>.0001f||Abs(DeltaAngle(t.eulerAngles.y,site.yaw))>.01f||
               t.GetComponent<MeshFilter>().sharedMesh.name!="SolarPost"||
               !t.GetComponent<MeshRenderer>().sharedMaterials.Any(m=>m.name=="opal")||
               halos.Count(p=>(p-bulb).sqrMagnitude<.0001f)!=4)
                throw new InvalidDataException("Streetlight mounting or glow "+t.name);
        }
        Debug.Log($"CAMPUS_ROAD_LAMPS verified={sites.Length}");
    }

    public static void RoadLights(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch mode only");
        var scene=EditorSceneManager.OpenScene(main);
        var campus=GameObject.Find("常州信息职业技术大学").transform;
        var nav=Camera.main.GetComponent<CampusFly>();
        var mood=Camera.main.GetComponent<CampusEvening>();
        var patches=nav.landscaping.ToList();
        var old=campus.Find(RoadLightGroup);
        if(old){
            // Only replace our own individual post footprints. Preserve later
            // edits to entrances, bridges and other landscape collision data.
            foreach(var f in old.GetComponentsInChildren<MeshFilter>()){
                var pos=f.transform.position;
                int index=patches.FindLastIndex(t=>t.round&&t.mm==CampusWalk.Closed&&
                    t.halfSize.x==PoleRadius&&(t.center-pos).sqrMagnitude<.00001f);
                if(index<0)throw new InvalidDataException("Pole footprint changed "+f.name);
                patches.RemoveAt(index);
            }
            UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        var ground=new CampusWalk(nav.elevations,patches.ToArray(),nav.removedShrubCells);
        var source=campus.GetComponentsInChildren<MeshFilter>().First(m=>m.sharedMesh.name=="SolarPost");
        var mats=source.GetComponent<MeshRenderer>().sharedMaterials;
        var rootNode=Add(RoadLightGroup,campus);
        int count=0;
        var sites=StreetSites().ToArray();
        foreach(var site in sites){
            var p=site.foot;
            float h=ground.Height(727+p.x/Scale,561-p.z/Scale);
            if(Abs(site.ground-h)>.002f)throw new InvalidDataException($"Check ground {site.label} {p} height {h}");
            var t=Spot(site.label+" · 路灯 "+(++count).ToString("000"),rootNode,Vector3.zero,site.yaw);
            t.position=p;
            t.localScale=Vector3.one*Scale;
            GardenMesh.Place(t,source.sharedMesh,mats);
            patches.Add(new CampusWalk.Patch{center=p,halfSize=Vector2.one*PoleRadius,round=true,mm=CampusWalk.Closed});
        }
        nav.landscaping=patches.ToArray();
        AuditRoads(new CampusWalk(nav.elevations,nav.landscaping,nav.removedShrubCells));
        EditorUtility.SetDirty(nav);
        UnityEngine.Object.DestroyImmediate(mood.luminaires.gameObject);
        EveningLighting(campus,campus.Find(SurveyGroup),JsonUtility.FromJson<Data>(File.ReadAllText(root+"Layout.json")));
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,main))throw new IOException(main);
        Debug.Log($"CAMPUS_ROAD_LIGHTS added={count} sections={sites.Select(p=>p.label).Distinct().Count()}");
    }
}
