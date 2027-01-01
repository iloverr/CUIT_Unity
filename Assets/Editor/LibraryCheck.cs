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

    public static void CourtCheck(){
        EditorSceneManager.OpenScene(main);
        LibraryShots("Logs/","lib",1920,true);
        Debug.Log("CAMPUS_COURT_SHOTS");
    }
    public static void CourtProof(){
        EditorSceneManager.OpenScene(main);
        LibraryShots("实机预览/行政楼天井/","",2880,true);
        Debug.Log("CAMPUS_COURT_SHOTS");
    }
    public static void LibraryProof(){
        EditorSceneManager.OpenScene(main);
        LibraryShots("实机预览/图书馆南岸/","",2880);
        Debug.Log("CAMPUS_LIB_OK");
    }
    public static void LibraryCheck(){
        EditorSceneManager.OpenScene(main);
        var cam=Camera.main;
        var region=new Bounds(At(791,640,2),V(265,10,39)*Scale);
        using(var log=new StreamWriter("Logs/libsite.txt")){
            foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)){
                var r=f.GetComponent<Renderer>();if(!r||!r.enabled||!region.Intersects(r.bounds))continue;
                var b=r.bounds;var p=f.transform.position/Scale;
                log.WriteLine($"{f.name} | {f.sharedMesh.name} | {727+p.x:F3} {561-p.z:F3} {p.y:F3} {f.transform.eulerAngles.y:F1} | {727+b.min.x/Scale:F2} {727+b.max.x/Scale:F2} {561-b.max.z/Scale:F2} {561-b.min.z/Scale:F2} {b.min.y/Scale:F3} {b.max.y/Scale:F3} | {f.transform.parent.name}");
            }
        }
        LibraryShots("Logs/","lib",1920);
        Debug.Log("CAMPUS_LIB_OK");
    }
    static void LibraryShots(string path,string prefix,int width,bool courtOnly=false){
        Directory.CreateDirectory(path);
        var cam=Camera.main;
        int height=width*9/16;
        var rt=new RenderTexture(width,height,24){antiAliasing=4};
        var tex=new Texture2D(width,height,TextureFormat.RGB24,false);
        cam.targetTexture=rt;cam.aspect=16f/9;QualitySettings.shadowDistance=265;
        void Shot(string name,Vector3 eye,Vector3 target,float angle){
            cam.transform.position=eye;cam.orthographic=angle<0;
            if(angle<0){cam.transform.rotation=Quaternion.Euler(90,0,0);cam.orthographicSize=-angle*Scale;}
            else{cam.transform.LookAt(target);cam.fieldOfView=angle;}
            cam.nearClipPlane=.16f;cam.Render();
            RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,width,height),0,0,false);tex.Apply();
            File.WriteAllBytes(path+prefix+name+".jpg",tex.EncodeToJPG(96));
        }
        if(courtOnly){
            Shot("north",At(614,390,2.65f),At(622,372,3.68f),63);
            Shot("northWest",At(622,383,2.1f),At(610,372,2.73f),60);
            Shot("northEast",At(635,388,2.19f),At(635,372,2.35f),64);
            Shot("under",At(647,382,1.95f),At(616,382,1.96f),75);
            Shot("south",At(616,379,2.7f),At(612,393,3.7f),59);
            Shot("both",At(628,383,2.51f),At(608,383,2.78f),80);
            Shot("exit",At(648,382,1.87f),At(647.65f,371,1.9f),68);
        }else{
        Shot("Long",At(800,637,154),Vector3.zero,-77);
        Shot("Plan",At(791,637,135),Vector3.zero,-56);
        Shot("Aerial",At(791,735,78),At(791,631,2),48);
        Shot("West",At(781,643,2.3f),At(742,635,2),65);
        Shot("East",At(805,643,2.3f),At(850,632,2),65);
        Shot("discA",At(676.5f,439,4.6f),At(676.5f,462,5),54);
        Shot("discB",At(682,505,2.1f),At(676.5f,520,3.6f),52);
        Shot("discC",At(659,566,2.1f),At(660,579,3.1f),48);
        Shot("tower",At(810,765,3.9f),At(842,765,8),53);
        Shot("libW",At(683,602,3),At(702.6f,605.7f,3.25f),54);
        Shot("libE",At(899,602,3),At(879.4f,605.7f,3.25f),54);
        Shot("adminS",At(619,381,3.1f),At(612,394,3.7f),64);
        Shot("adminN",At(615,387,3.1f),At(609,372,3.7f),64);
        Shot("adminRoom",At(610,381,2),At(616,393,2),72);
        Shot("seatsWest",At(763,643,1.85f),At(748,648,1.3f),50);
        Shot("seatsEast",At(848,639,2.12f),At(858,641,1.3f),58);
        Shot("riverView",At(738.32f,652.84f,1.78f),At(737.8f,639,3.46f),62);
        Shot("seatAndLibrary",At(750,650,1.75f),At(760,641,2.82f),57);
        Shot("benchNear",At(740,644,1.79f),At(737.7f,648.2f,.88f),53);
        Shot("junction",At(791,654,7.25f),At(791,641,0),62);
        Shot("drive",At(791,680,2),At(791,634,4),57);
        Shot("towerDoor",At(830,773,2),At(841,774,2.7f),48);
        Shot("adminWall",At(616,379,2.7f),At(612,393,3.7f),59);
        Shot("discCside",At(655,566,1.9f),At(660,580,2.93f),48);
        cam.GetComponent<CampusEvening>().Show(true);
        Shot("evening",At(680,508.5f,1.65f),At(676.5f,521,2.54f),49);
        }
        RenderTexture.active=null;cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(tex);
    }
}
