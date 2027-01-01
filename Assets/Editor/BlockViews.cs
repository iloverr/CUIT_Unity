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

    public static void BlockBefore()=>BlockPictures("Logs/","br",1920);
    public static void BlockAfter()=>BlockPictures("实机预览/青教公寓与门厅/","",2880);
    static void BlockPictures(string path,string prefix,int width){
        EditorSceneManager.OpenScene(main);
        var cam=Camera.main;
        Directory.CreateDirectory(path);
        using(var log=new StreamWriter("Logs/blockBounds.txt")){
            foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)){
                var r=f.GetComponent<Renderer>();if(!r||!r.enabled)continue;
                var b=r.bounds;
                if(!b.Intersects(new Bounds(At(520,815,15),V(147,56,96)*Scale))&&!b.Intersects(new Bounds(At(338,596,1),V(50,8,83)*Scale)))continue;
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


        Shot("Corner",At(578,765,65),At(526,817,1),57);
        Shot("High",At(502,758,59),At(512,822,8),62);
        Shot("East",At(563,794,13),At(544,823,1.9f),56);
        Shot("Rest",At(557.8f,820,2.55f),At(553.25f,828,2.34f),65);
        Shot("Hotel",At(510,880,14),At(503,837,18),66);
        Shot("Arc",At(560,736,6.34f),At(571,781,4.16f),62);
        Shot("Print",At(551,794,3),At(573,795,3),50);
        Shot("Roof",At(571,781,130),Vector3.zero,-30,90);
        Shot("Blade",At(566,785,2.1f),At(571,796,3.46f),59);
        Shot("Street",At(564,749,1.75f),At(573,767,4.16f),74);
        for(int j=0;j<3;j++){
            float x=j==2?660:676.5f,z=461.9f+j*58;
            Shot("Door"+(char)('A'+j),At(x,z-9,2.05f),At(x,z+2,2.02f),53);
            Shot("Side"+(char)('A'+j),At(x+9,z-8,3.38f),At(x,z,2.18f),53);
        }
        Shot("Cafe",At(863.81f,690.5f,6.11f),At(865.8f,703.3f,3.66f),46);
        Shot("CafeAngle",At(850.8f,695,3.29f),At(861,704,3.42f),54);
        Shot("GymPlan",At(521,789,145),Vector3.zero,-50,-90);
        var dusk=cam.GetComponent<CampusEvening>();
        bool initial=dusk.active;
        dusk.Show(true);
        Shot("NightAngle",At(564,749,1.75f),At(573,767,4.16f),74);
        Shot("CafeNight",At(850.8f,695,3.29f),At(861,704,3.42f),54);
        dusk.Show(initial);
        Shot("Plan",At(521,789,145),Vector3.zero,-78,-90,true);
        cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(tex);
        Debug.Log("CAMPUS_BLOCK_SHOTS");
    }
}
