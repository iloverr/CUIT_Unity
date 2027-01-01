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

    public static void DormFlipBefore()=>DormFlipPictures("Logs/","df",1920);
    public static void DormFlipAfter()=>DormFlipPictures("实机预览/宿舍门向调整/","",2880);
    static void DormFlipPictures(string path,string prefix,int width){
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

        foreach(int num in new[]{1,2,4,5,6,9}){
            var (x,z,_,_)=homes[num-1];
            int s=CampusRevision.SouthEntrance(num)?1:-1;
            Shot("Entry"+num,At(x,z+s*21.3f,3.5f),At(x,z+s*10.5f,2.26f),55);
            Shot("Front"+num,At(x,z+s*(num==4?19:26),num==4?6:12),At(x,z+s*13,num==4?2.3f:1),num==4?82:55);
            Shot("Back"+num,At(x,z-s*22,5.2f),At(x,z-s*10,1.6f),58);
        }
        Shot("Service9",At(708.2f,811.7f,3.62f),At(708.2f,797.7f,2.26f),77);
        Shot("Angle9",At(707,806,2.26f),At(713,797,2.61f),68);
        cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(tex);
        Debug.Log("CAMPUS_DORM_SHOTS");
    }
}
