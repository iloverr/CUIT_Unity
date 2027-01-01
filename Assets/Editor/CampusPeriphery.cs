using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {
    const string EdgeGroup="13 校外远景 · 道路绿带";
    // Only low-detail outer context. Keep all structures, road crossings and the walk grid clear.
    static bool OnOuterRoad(float x,float z){
        if(z>=166 && z<=935 && x>=244 && x<=1209)return true;
        if((z<185||z>923)&&(Abs(x-791)<16||Abs(x-300)<15||Abs(x-1183)<21))return true;
        for(int i=0;i<=2;i++){
            if(Abs(x-(173-144*i))<13 || Abs(x-(1233+184*i))<13)return true;
            if(Abs(z-(153-195*i))<16||Abs(z-(955+195*i))<16)return true;
        }
        return false;
    }
    static void MarginTree(GardenMesh mesh,Vector3 ground,float size,int hue){
        float radius=size*F(.273f,.48f);
        float crown=size*.69f;
        var trunk=ground+Y*(size*.61f);
        mesh.Stem("bark",0x756957,ground,trunk,.294f,.141f,4);
        float phase=F(0,2*PI);
        for(int n=0;n<5;n++){
            var dir=Radial(phase+2*PI*n/5);
            var p=ground+Y*(crown+F(-.46f,.53f))+dir*radius*.268f;
            var across=Vector3.Cross(dir,Y);
            var v=Y*size*F(.307f,.43f)+dir*F(.03f,.51f);
            mesh.Spray(p,across*radius,v,(dir+Y*.862f).normalized,hue,random.Next(3),F(.963f,1.181f));
        }
        mesh.Spray(ground+Y*(size*.872f),X*radius,Z*radius,Y,hue,random.Next(3),1.19f);
    }
    public static void Periphery(){
        var scene=EditorSceneManager.OpenScene(main);
        var campus=GameObject.Find("常州信息职业技术大学").transform;
        var prev=campus.Find(EdgeGroup);
        if(prev)UnityEngine.Object.DestroyImmediate(prev.gameObject);
        var t=Add(EdgeGroup,campus);
        var road=campus.GetComponentsInChildren<MeshRenderer>().Single(s=>s.name=="外围道路");
        string path=surfaces+"verge.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!material){
            material=new Material(GardenMesh.Mat("建筑与植被")){name="verge"};
            AssetDatabase.CreateAsset(material,path);
        }
        SetSurface(material);
        road.sharedMaterial=material;
        EditorUtility.SetDirty(road);
        random=new System.Random(2236931);
        int count=0;
        for(int side=0;side<4;side++){
            bool alongX=side<2;
            int cells=alongX?9:6;
            for(int i=0;i<cells;i++){
                float start=(alongX?-75:155)+180*i;
                var center=At(alongX?start+90:side==2?116:1363,alongX?side==0?15:1071:start+90,-.42f);
                var group=new GardenMesh();
                for(int k=0;k<25;k++){
                    float along=start+F(0,180);
                    float across=F(1,289);
                    if(k<7)across=F(6,72);
                    var tone=Pick(0x506638,0x466339,0x495f38,0x56734a,0x5b6547,0x466047,0x717647,0x63794b);
                    int n=random.Next(5,14);
                    float size=F(7.2f,13.94f);
                    for(int j=0;j<n;j++){
                        float u=along+F(-31,31), v=across+F(-19,23);
                        float x=alongX?u:side==2?226-v:1223+v;
                        float z=alongX?side==0?132-v:975+v:u;
                        if(OnOuterRoad(x,z))continue;
                        MarginTree(group,At(x,z,-.43f)-center,size*F(.76f,1.125f),tone);count++;
                    }
                }
                string key="OuterBelt_"+side+"_"+i;
                group.Place(Spot("远景林带 "+side+"-"+i,t,center),key,false);
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,main))throw new Exception("Context save failed");
        Debug.Log("CAMPUS_PERIPHERY trees="+count);
        Audit();
    }
}
