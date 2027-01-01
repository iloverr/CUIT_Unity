using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using static CampusViews;

public static partial class CampusBuild {
    // Fixed scene-camera shots are diagnostic files in Logs and are not imported as textures.
    public static void Tour(){
        EditorSceneManager.OpenScene(main);
        NavigationAudit();
        var cam=Camera.main;
        var ctrl=cam.GetComponent<CampusFly>();
        ctrl.Prepare();
        string folder="Logs/Survey";
        Directory.CreateDirectory(folder);
        var buffer=new RenderTexture(1152,648,24){antiAliasing=2};
        cam.targetTexture=buffer;
        var image=new Texture2D(buffer.width,buffer.height,TextureFormat.RGB24,false);
        var area=new Rect(0,0,buffer.width,buffer.height);
        void Frame(string name){
            cam.Render();
            RenderTexture.active=buffer;
            image.ReadPixels(area,0,0,false);
            image.Apply(false);
            File.WriteAllBytes(folder+"/"+name+".jpg",image.EncodeToJPG(94));
        }
        try {
            for(int k=0;k<ctrl.landmarks.Length;k++){
                ctrl.Visit(k,false);
                if(ctrl.walking || !float.IsFinite(cam.transform.forward.x))throw new Exception("Air pose "+k);
                Frame("sky"+k);
                if(k==0)continue;
                ctrl.Visit(k,true);
                if(!ctrl.walking)throw new Exception("Foot pose "+k);
                Frame("foot"+k);
                if(k%25==24)Debug.Log("CAMPUS_SIGHTLINES "+(k+1));
            }
            for(int n=0;n<Points.Length;n++){
                ctrl.Inspect(n);
                if(ctrl.walking || (cam.transform.position-Points[n].eye).magnitude>.001f)
                    throw new Exception("Shot "+n);
            }
        }finally{
            cam.targetTexture=null;RenderTexture.active=null;buffer.Release();
            UnityEngine.Object.DestroyImmediate(buffer);UnityEngine.Object.DestroyImmediate(image);
        }
        Debug.Log($"CAMPUS_TOUR_OK {ctrl.landmarks.Length} aerial, {ctrl.landmarks.Length-1} walking, {Points.Length} inspection");
    }
}
