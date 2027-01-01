using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static partial class CampusBuild {
    const float BP_S=0.8977594717861237f;
    static Vector3 BPW(float sx,float h,float sz){return new Vector3((sx-727f)*BP_S,h,(561f-sz)*BP_S);}
    static Vector2 BPSurv(Vector3 w){return new Vector2(727f+w.x/BP_S,561f-w.z/BP_S);}

    public static void BPDump(){
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        var sb=new System.Text.StringBuilder();
        foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)){
            if(f.sharedMesh==null)continue;
            var b=f.GetComponent<Renderer>().bounds;
            var c=BPSurv(b.center);
            if(c.x<600||c.x>830||c.y<380||c.y>620)continue;
            var a=BPSurv(new Vector3(b.min.x,b.center.y,b.max.z));
            var d=BPSurv(new Vector3(b.max.x,b.center.y,b.min.z));
            sb.AppendLine($"BP {f.name} | mesh={f.sharedMesh.name} | parent={f.transform.parent.name} | root={RootOf(f.transform)} | x[{a.x:0.0},{d.x:0.0}] z[{a.y:0.0},{d.y:0.0}] y[{b.min.y:0.0},{b.max.y:0.0}] h={b.size.y:0.0}");
        }
        Directory.CreateDirectory("Tools/_scratch");
        File.WriteAllText("Tools/_scratch/bprobe.txt",sb.ToString());
        Debug.Log("BP_DUMP_OK lines="+sb.ToString().Split('\n').Length);
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
    }
    static string RootOf(Transform t){string s=t.name;while(t.parent!=null&&t.parent.parent!=null){t=t.parent;s=t.name;}return s;}
    public static void BPRender(){
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        RenderSettings.fog=false;
        var go=new GameObject("BP_TempCam");
        var cam=go.AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.Skybox;cam.nearClipPlane=0.2f;cam.farClipPlane=2000f;
        var sun=UnityEngine.Object.FindFirstObjectByType<Light>();
        if(sun)RenderSettings.sun=sun;
        void Shot(string name,float cx,float cz,float halfV,bool ortho,Vector3 pos,Vector3 aim,float fov){
            var rt=new RenderTexture(1600,ortho?1200:900,24);rt.antiAliasing=2;
            cam.targetTexture=rt;
            if(ortho){
                cam.orthographic=true;cam.orthographicSize=halfV*BP_S;
                cam.transform.position=BPW(cx,90f,cz);cam.transform.rotation=Quaternion.Euler(90f,0f,0f);
            }else{
                cam.orthographic=false;cam.fieldOfView=fov;
                cam.transform.position=pos;cam.transform.rotation=Quaternion.LookRotation(aim-pos,Vector3.up);
            }
            cam.Render();RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();RenderTexture.active=null;
            File.WriteAllBytes("Logs/"+name+".jpg",tex.EncodeToJPG(92));
            UnityEngine.Object.DestroyImmediate(tex);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
        }
        Shot("bp_top",700f,485f,105f,true,Vector3.zero,Vector3.zero,60f);
        Shot("bp_top2",650f,485f,55f,true,Vector3.zero,Vector3.zero,60f);
        cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(go);
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        Debug.Log("BP_RENDER_OK");
    }
}
