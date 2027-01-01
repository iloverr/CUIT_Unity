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

    public static void FacadeBefore()=>FacadePictures("Logs/","fac",1920);
    public static void FacadeAfter()=>FacadePictures("实机预览/连廊小门与宿舍入口/","",2880);
    static void FacadePictures(string path,string prefix,int width){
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




        for(int j=0;j<3;j++){
            float x=j==2?640:649,z=492+58*j;
            Shot("South"+(char)('A'+j),At(x,z+16,3.4f),At(x,z,3.37f),47);
            float rx=j==2?660:676.5f,rz=461.9f+j*58;
            Shot("Main"+(char)('A'+j),At(rx,rz-10,2.13f),At(rx,rz,1.77f),52);
            if(j==2)break;
            z=509+j*58;
            Shot("Link"+(j==0?"AB":"BC"),At(547.5f,z,2.21f),At(555,z,1.93f),52);
            Shot("Side"+j,At(549.9f,z-4,2.76f),At(555,z,1.68f),58);
        }
        Shot("West",At(535,538,14),At(555,538,6),67);
        Shot("Room",At(546.56f,793,2.5f),At(546.56f,809.35f,2),43);
        for(int j=0;j<homes.Length;j++){
            var (x,z,_,_)=homes[j];
            int s=CampusRevision.SouthEntrance(j+1)?1:-1;
            Shot("Dorm"+(j+1).ToString("D2"),At(x-.83f*s,z+s*15.52f,1.92f),At(x,z+s*9.66f,1.73f),59);
        }
        cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(tex);
        Debug.Log("CAMPUS_FACADE_SHOTS");
    }
}
