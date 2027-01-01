using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static CampusViews;
using static CampusEvening;

public static partial class CampusBuild {

    const string WenboLamps="21 文博楼 · 正面长廊灯管";
    static void InstallWenbo(Transform campus,CampusEvening mood){
        var old=campus.Find(WenboLamps);
        if(old)UnityEngine.Object.DestroyImmediate(old.gameObject);
        var frame=LocalFrame(WenboLamps,campus,681,475);
        var g=new GardenMesh();
        // Two battens per structural bay. The housings hang below the slats;
        // the feet reach through to the four continuous soffits.
        for(int i=0;i<WenboBays;i++){
            float theta=(i-(WenboBays-1)*.5f)*BayAngle;
            var axis=Radial(theta);
            var tangent=Vector3.Cross(Y,axis);
            var p=axis*WenboRadius+Y*TubeY;
            void Box(int tint,float x,float y,float z,float w,float h,float d){
                g.Oriented("enamel",tint,p+axis*x+Y*y+tangent*z,axis*(w*.5f),Y*(h*.5f),-tangent*(d*.5f));
            }
            Box(0xc7c8c2,0,.103f,0,.207f,.088f,1.946f);
            Box(0xf0f1ed,0,.061f,0,.274f,.023f,1.966f);
            for(int side=-1;side<=1;side+=2){
                Box(0xb2b5b3,0,.18f,side*.628f,.147f,.098f,.146f);
                Box(0xbec0bc,0,.028f,side*.936f,.251f,.116f,.083f);
                Box(0xe6e5df,.124f*side,.047f,0,.022f,.039f,1.801f);
                var c=p+axis*(.066f*side);
                g.Stem("opal",0xffffff,c-tangent*TubeHalf,c+tangent*TubeHalf,.038f,.038f,10);
            }
        }
        var row=g.Asset("Wenbo_TubeRow");
        for(int k=0;k<4;k++){
            var level=Spot((k+1)+" 层 · 双管吸顶灯",frame,Y*(Storey*k));
            GardenMesh.Place(level,row.Item1,row.Item2,false);
        }
        mood.wenboGallery=frame;
        EditorUtility.SetDirty(mood);
    }
    public static void WenboLights(){
        var scene=EditorSceneManager.OpenScene(main);
        var campus=GameObject.Find("常州信息职业技术大学").transform;
        InstallWenbo(campus,Camera.main.GetComponent<CampusEvening>());
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,main))throw new IOException(main);
        Debug.Log($"CAMPUS_WENBO_LIGHTS levels=4 fixtures={4*WenboBays} tubes={8*WenboBays}");
    }
}
