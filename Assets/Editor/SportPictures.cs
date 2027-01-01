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

    public static void SportBefore()=>SportPictures("Logs/","pk",1920);
    public static void SportAfter()=>SportPictures("实机预览/球场与天健楼/","",2880);
    static void SportPictures(string path,string prefix,int width){
        EditorSceneManager.OpenScene(main);
        var cam=Camera.main;
        Directory.CreateDirectory(path);
        using(var log=new StreamWriter("Logs/parkBounds.txt")){
            foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)){
                var r=f.GetComponent<Renderer>();if(!r||!r.enabled)continue;
                var b=r.bounds;
                if(!b.Intersects(new Bounds(At(515,795,1),V(98,9,31)*Scale))&&!b.Intersects(new Bounds(At(338,596,1),V(50,8,83)*Scale)))continue;
                var p=f.transform.position/Scale;
                log.WriteLine($"{f.name} | {f.sharedMesh.name} | {727+p.x:F3} {561-p.z:F3} {p.y:F3} | {727+b.min.x/Scale:F2} {727+b.max.x/Scale:F2} {561-b.max.z/Scale:F2} {561-b.min.z/Scale:F2} {b.min.y/Scale:F3} {b.max.y/Scale:F3} | {f.transform.parent.name}");
            }
        }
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
        Shot("Gym",At(513,793,120),Vector3.zero,-32);
        Shot("GymClose",At(513,795,120),Vector3.zero,-26);
        Shot("Parking",At(518,791,6),At(497,805,1),60);
        Shot("Bay",At(490,796,2),At(496,806,1),55);
        Shot("Shed",At(551,790,5),At(535,805,1.83f),55);
        Shot("Green",At(542,788,2.45f),At(504,786,2.1f),63);
        Shot("Courts",At(406,598,155),Vector3.zero,-55,0);
        Shot("Corner",At(344,598,115),Vector3.zero,-34,-90);
        Shot("Store",At(335,602,4.9f),At(325,619,1.4f),56);
        Shot("Tennis",At(360,595,3.2f),At(338,574,1.35f),66);
        Shot("Courtyard",At(388,639,60),At(338,593,1.5f),58);
        Shot("Gate",At(334,638,1.84f),At(335,611,1.6f),67);
        Shot("Layout",At(406,597,146),Vector3.zero,-99,-90,true);
        cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(tex);
        Debug.Log("CAMPUS_SPORT_SHOTS");
    }
}
