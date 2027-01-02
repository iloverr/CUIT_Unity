using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {
    // Keep the original survey dimensions in homes for the source balcony generator.
    const int NineGate=728;
    const float GateMove=NineGate-716, EndMove=769-745.5f, AlignedServiceX=ServiceX+GateMove;
    const string NineGroup="9 幢 · 加长段铺地";

    static void NinePaving(Transform campus){
        var anchor=LocalFrame(NineGroup,campus,745,787);
        var g=new GardenMesh();
        var rng=new System.Random(902);
        void Pave(float left,float right,float back,float front,float top){
            float w=right-left,d=front-back;
            var middle=V((left+right)*.5f-745,top,787-(front+back)*.5f);
            g.Box("joint",0x87847d,middle-Y*.084f,V(w,.14f,d));
            int nx=RoundToInt(w/.71f),nz=Max(1,RoundToInt(d/.65f));
            for(int i=0;i<nx;i++)for(int j=0;j<nz;j++){
                var p=middle+V((i+.5f)*w/nx-w*.5f,-.022f,(j+.5f)*d/nz-d*.5f);
                g.Box("slab",i%15==0 || j==0?0xb6b6ae:0xcdcbc2,p,
                    V(w/nx-.006f,.044f,d/nz-.006f),.92f+.13f*(float)rng.NextDouble());
            }
        }
        Pave(745.63f,769.13f,797.1f,802.82f,.046f);
        Pave(746.9f,769.13f,775.95f,776.94f,.111f);
        Pave(769.13f,770.4f,775.95f,797.46f,.111f);
        g.Place(anchor,"DormNine_Verge",false);
        var corner=At(745,802.82f);
        var area=new Rect(corner.x,corner.z,25.41f*Scale,26.88f*Scale);
        foreach(var layer in campus.GetComponentsInChildren<CampusInstances>()){
            if(layer.layout.name is "Set_289" or "Set_290" or "Set_293" or "Set_295"){
                layer.plantedAreas=layer.plantedAreas.Append(area).ToArray();
                EditorUtility.SetDirty(layer);
            }
        }
        var cover=campus.GetComponentInChildren<CampusSward>();
        var tex=cover.distribution;
        var pixels=tex.GetRawTextureData<byte>();
        for(int j=0;j<tex.height;j++)for(int i=0;i<tex.width;i++){
            var p=cover.transform.TransformPoint(new Vector3(i*CampusSward.Step,0,-j*CampusSward.Step));
            if(area.Contains(new Vector2(p.x,p.z)))pixels[j*tex.width+i]=0;
        }
        tex.Apply(false,false);EditorUtility.SetDirty(tex);
    }

    static void NineWalk(CampusFly fly,Vector3 oldDisplay){
        var changes=fly.landscaping.ToList();
        // Keep the earlier survey patch indices stable. Regrade the two former
        // entrances before applying their actual door, tread and bin footprints.
        var w=new SurveyRepairs(null,null,null);
        w.Rect(686.5f,797.25f,769.1f,802.3f,46);
        w.Rect(708.9f,774.1f,735.1f,776.3f,111);
        w.Rect(721.2f,771.34f,734.8f,775.99f,111);
        w.Rect(746.4f,775.95f,770.38f,777,111);
        w.Rect(768.8f,776,770.38f,797.4f,111);
        w.Rect(686.4f,776.35f,769.24f,797.45f);
        var start=changes.FindLastIndex(p=>p.mm==510 && (p.center-At(716,798.32f)).sqrMagnitude<.001f);
        var end=changes.FindLastIndex(p=>p.mm==260 && (p.center-At(ServiceX,797.116f)).sqrMagnitude<.001f);
        if(start<0||end-start!=16)throw new InvalidDataException("Door footprint order");
        for(int i=start;i<=end;i++){
            var mark=changes[i];mark.center+=X*(GateMove*Scale);changes[i]=mark;
        }
        changes.InsertRange(start,w.patches);
        int display=changes.FindIndex(p=>p.mm==CampusWalk.Closed && (p.center-oldDisplay).sqrMagnitude<.0001f);
        if(display<0)throw new InvalidDataException("Display footprint");
        var board=changes[display];board.center+=X*(EndMove*Scale);changes[display]=board;
        fly.landscaping=changes.ToArray();EditorUtility.SetDirty(fly);
    }

    // One-time migration from the two unequal gables. Keep all original source meshes.
    public static void AlignNine(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch mode only");
        var scene=EditorSceneManager.OpenScene(main);
        var campus=GameObject.Find("常州信息职业技术大学").transform;
        if(campus.Find(NineGroup))throw new InvalidOperationException("Already extended");
        var all=campus.GetComponentsInChildren<MeshFilter>();
        MeshFilter Find(string id)=>all.Single(f=>f.sharedMesh&&f.sharedMesh.name==id);
        foreach(var id in new[]{"Building_034_clearEntry","Residence_09_Linens","Residence_09_Hardware"})
            CampusCut.ExtendNine(Find(id),GateMove,EndMove);
        var board=GameObject.Find("9 号公寓 · 东山墙").transform;
        NineWalk(Camera.main.GetComponent<CampusFly>(),board.position);
        board.position+=X*(EndMove*Scale);
        var lobby=GameObject.Find("一站式学生社区服务中心").transform;
        lobby.position+=X*(GateMove*Scale);
        Find("Home_Bins_09").transform.position+=X*(GateMove*Scale);
        Find("Dorm_Courtyard_09").transform.position+=X*(GateMove*Scale);
        // Transplant the one bush within the extended footprint to the new side lawn.
        var bushes=Find("Building_081_waterline");
        var mesh=UnityEngine.Object.Instantiate(bushes.sharedMesh);
        mesh.name=bushes.sharedMesh.name;
        var v=mesh.vertices;int moved=0;
        for(int i=0;i<v.Length;i++){
            var diff=(bushes.transform.TransformPoint(v[i])-At(750,786.5f))/Scale;
            if(Abs(diff.x)>2 || Abs(diff.z)>2)continue;
            v[i]+=bushes.transform.InverseTransformVector(V(EndMove,0,6)*Scale);moved++;
        }
        if(moved!=56)throw new InvalidDataException("Bush vertices "+moved);
        mesh.vertices=v;mesh.RecalculateBounds();
        bushes.sharedMesh=GardenMesh.Persist(GardenMesh.folder+"Nine_VergeShrubs.asset",mesh);
        EditorUtility.SetDirty(bushes);
        NinePaving(campus);
        var mood=Camera.main.GetComponent<CampusEvening>();
        UnityEngine.Object.DestroyImmediate(mood.luminaires.gameObject);
        EveningLighting(campus,campus.Find(SurveyGroup),JsonUtility.FromJson<Data>(File.ReadAllText(root+"Layout.json")));
        BakeHere(false);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,main))throw new IOException(main);
        Debug.Log("NINE_SAVED");
    }
}
