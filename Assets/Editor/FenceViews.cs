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

    public static void FenceBefore()=>FencePictures("Logs/","fn",1920);
    public static void FenceAfter()=>FencePictures("实机预览/围界与实训楼台阶/","",2880);
    static void FencePictures(string path,string prefix,int width){
        EditorSceneManager.OpenScene(main);
        var cam=Camera.main;
        Directory.CreateDirectory(path);
        int height=width*9/16;
        var rt=new RenderTexture(width,height,24){antiAliasing=4};
        var tex=new Texture2D(width,height,TextureFormat.RGB24,false);
        cam.targetTexture=rt;cam.aspect=16f/9;QualitySettings.shadowDistance=245;
        void Shot(string name,Vector3 eye,Vector3 target,float angle,float turn=180,bool vertical=false){
            if(vertical){rt.Release();rt.width=height;rt.height=width;tex.Reinitialize(height,width);cam.aspect=9f/16;}
            cam.transform.position=eye;cam.orthographic=angle<0;
            if(angle<0){cam.transform.rotation=Quaternion.Euler(90,turn,0);cam.orthographicSize=-angle*Scale;}
            else{cam.transform.LookAt(target);cam.fieldOfView=angle;}
            cam.nearClipPlane=.12f;cam.Render();
            RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);tex.Apply();
            File.WriteAllBytes(path+prefix+name+".jpg",tex.EncodeToJPG(96));RenderTexture.active=null;
        }



        Shot("Court",At(356,624,21),At(327,622,1),57);
        Shot("Faculty",At(515,811,160),Vector3.zero,-45,180);
        Shot("Gate",At(332,633,2.2f),At(340,636,1.6f),65);
        Shot("Wall",At(526,799,8.4f),At(494,817,1.46f),50);
        Shot("Corner",At(563,788,28),At(532,822,1),53);
        Shot("Landing",At(674,513.2f,4.19f),At(676.5f,520.8f,1.28f),51);
        for(int j=0;j<3;j++){
            float x=j==2?660:676.5f,z=461.9f+58*j;
            Shot("Steps"+(char)('A'+j),At(x+7,z-9,2.93f),At(x,z,1.7f),53);
            Shot("Door"+(char)('A'+j),At(x,z-10,2.13f),At(x,z,1.77f),52);
        }
        cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(tex);
        Debug.Log("CAMPUS_FENCE_SHOTS");
    }
}
