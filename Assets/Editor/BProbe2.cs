using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static partial class CampusBuild {
    static MeshFilter BPFind(string name){
        return UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).First(f=>f.name==name);
    }
    static Vector3 BPLocal(Vector3 w){var s=BPSurv(w);return new Vector3(s.x,w.y,s.y);}

    public static void BPTowerInfo(){
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        var sb=new System.Text.StringBuilder();
        var names=new[]{"文道楼 · 实训 A 座","文道楼 · 实训 B 座","文道楼 · 实训 C 座"};
        var boxes=new[]{new[]{672f,692f,462f,482f},new[]{672f,692f,518f,538f},new[]{640f,680f,570f,592f}};
        for(int bi=0;bi<3;bi++){
            var f=BPFind(names[bi]);
            sb.AppendLine("=== "+names[bi]+" mesh="+f.sharedMesh.name+" xfpos="+f.transform.position+" scale="+f.transform.lossyScale+" parent="+f.transform.parent.name);
            var m=f.sharedMesh;
            var verts=m.vertices;var tris=new List<int>[m.subMeshCount];
            for(int s=0;s<m.subMeshCount;s++)tris[s]=new List<int>(m.GetTriangles(s));
            var mats=f.GetComponent<Renderer>().sharedMaterials;
            for(int s=0;s<m.subMeshCount;s++){
                var set=new HashSet<int>(tris[s]);
                float x0=float.MaxValue,x1=float.MinValue,z0=float.MaxValue,z1=float.MinValue,y0=float.MaxValue,y1=float.MinValue;
                foreach(var vi in set){var w=f.transform.TransformPoint(verts[vi]);var sv=BPSurv(w);x0=Mathf.Min(x0,sv.x);x1=Mathf.Max(x1,sv.x);z0=Mathf.Min(z0,sv.y);z1=Mathf.Max(z1,sv.y);y0=Mathf.Min(y0,w.y);y1=Mathf.Max(y1,w.y);}
                sb.AppendLine($"  sub{s} mat={(s<mats.Length&&mats[s]?mats[s].name:"?")} tris={tris[s].Count/3} x[{x0:0.0},{x1:0.0}] z[{z0:0.0},{z1:0.0}] y[{y0:0.0},{y1:0.0}]");
            }
            var bx=boxes[bi];
            sb.AppendLine($"  --- tower box x[{bx[0]},{bx[1]}] z[{bx[2]},{bx[3]}] per-sub y histogram (0.1 bins)");
            for(int s=0;s<m.subMeshCount;s++){
                var hist=new SortedDictionary<int,int>();var xr=new SortedDictionary<int,float>();var zr=new SortedDictionary<int,float>();
                var set=new HashSet<int>(tris[s]);
                foreach(var vi in set){
                    var w=f.transform.TransformPoint(verts[vi]);var sv=BPSurv(w);
                    if(sv.x<bx[0]||sv.x>bx[1]||sv.y<bx[2]||sv.y>bx[3])continue;
                    int k=Mathf.RoundToInt(w.y*10f);hist[k]=hist.GetValueOrDefault(k)+1;
                }
                if(hist.Count==0)continue;
                sb.Append("    sub"+s+": ");
                foreach(var kv in hist) sb.Append($"y{kv.Key/10f:0.0}:{kv.Value} ");
                sb.AppendLine();
            }
            // fine: rim analysis near outer east edge of tower: vertices with x within 0.6 of max x in tower region, per height band
            var ybands=new SortedDictionary<int,List<Vector3>>();
            for(int s=0;s<m.subMeshCount;s++){
                var set=new HashSet<int>(tris[s]);
                foreach(var vi in set){
                    var w=f.transform.TransformPoint(verts[vi]);var sv=BPSurv(w);
                    if(sv.x<bx[0]||sv.x>bx[1]||sv.y<bx[2]||sv.y>bx[3])continue;
                    int k=Mathf.RoundToInt(w.y*2f);
                    if(!ybands.ContainsKey(k))ybands[k]=new List<Vector3>();
                    ybands[k].Add(sv);
                }
            }
            sb.AppendLine("  --- y-band (0.5) extremes x/z of tower box verts (all subs)");
            foreach(var kv in ybands){
                float mx=kv.Value.Max(p=>p.x),mnx=kv.Value.Min(p=>p.x),mz=kv.Value.Max(p=>p.y),mnz=kv.Value.Min(p=>p.y);
                int nAtMaxX=kv.Value.Count(p=>p.x>mx-0.3f), nAtMinX=kv.Value.Count(p=>p.x<mnx+0.3f);
                sb.AppendLine($"    y[{kv.Key/2f:0.0}] n={kv.Value.Count} x[{mnx:0.00},{mx:0.00}] z[{mnz:0.00},{mz:0.00}] nMaxX={nAtMaxX} nMinX={nAtMinX}");
            }
        }
        File.WriteAllText("Tools/_scratch/bptower.txt",sb.ToString());
        Debug.Log("BP_TOWER_OK lines="+sb.ToString().Split('\n').Length);
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
    }
    public static void BPRender2(){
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
        Shot("bp_towerA_top",680f,470.5f,16f,true,Vector3.zero,Vector3.zero,60f);
        Shot("bp_towerA_side",0f,0f,0f,false,BPW(710f,14f,470.5f),BPW(681f,10f,470.5f),32f);
        Shot("bp_towerA_topB",679f,525.8f,16f,true,Vector3.zero,Vector3.zero,60f);
        Shot("bp_towerC_top",660f,580f,16f,true,Vector3.zero,Vector3.zero,60f);
        cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(go);
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        Debug.Log("BP_RENDER2_OK");
    }

    public static void BPDumpVerts(){
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        var names=new[]{"文道楼 · 实训 A 座","文道楼 · 实训 B 座","文道楼 · 实训 C 座"};
        var rcts=new[]{new[]{658f,700f,450f,500f},new[]{658f,700f,505f,555f},new[]{630f,690f,555f,602f}};
        var sb=new System.Text.StringBuilder();
        for(int bi=0;bi<3;bi++){
            var f=BPFind(names[bi]);var m=f.sharedMesh;var verts=m.vertices;
            for(int s=0;s<m.subMeshCount;s++){
                var tris=m.GetTriangles(s);
                if(tris.Length==0)continue;
                var used=new HashSet<int>(tris);
                foreach(var vi in used){
                    var w=f.transform.TransformPoint(verts[vi]);var sv=BPSurv(w);
                    if(sv.x<rcts[bi][0]||sv.x>rcts[bi][1]||sv.y<rcts[bi][2]||sv.y>rcts[bi][3])continue;
                    sb.Append(bi).Append(' ').Append(s).Append(' ').Append(sv.x.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)).Append(' ')
                      .Append(w.y.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)).Append(' ').Append(sv.y.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)).AppendLine();
                }
            }
        }
        File.WriteAllText("Tools/_scratch/bp_verts.txt",sb.ToString());
        Debug.Log("BP_VERTS_OK lines="+sb.ToString().Split('\n').Length);
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
    }

    public static void BPRender3(){
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        RenderSettings.fog=false;
        var go=new GameObject("BP_TempCam");
        var cam=go.AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.Skybox;cam.nearClipPlane=0.1f;cam.farClipPlane=2000f;
        var sun=UnityEngine.Object.FindFirstObjectByType<Light>();
        if(sun)RenderSettings.sun=sun;
        void Shot(string name,float cx,float cz,float halfV,Vector3 pos,Vector3 aim,float fov){
            var rt=new RenderTexture(1600,900,24);rt.antiAliasing=2;
            cam.targetTexture=rt;
            if(halfV>0){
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
        Shot("bp_gapA_eye",0,0,0,BPW(698f,9.5f,466f),BPW(682f,4.2f,471f),36f);
        Shot("bp_gapA_pright",0,0,0,BPW(702f,5.2f,486f),BPW(684f,4.3f,476f),32f);
        Shot("bp_gapA_top",686f,474f,10f,Vector3.zero,Vector3.zero,60f);
        Shot("bp_gapA_top2",682f,470f,13f,Vector3.zero,Vector3.zero,60f);
        Shot("bp_gapA_north",0,0,0,BPW(660f,8f,440f),BPW(681f,4.5f,471f),36f);
        cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(go);
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        Debug.Log("BP_RENDER3_OK");
    }

    public static void BPRender4(){
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        RenderSettings.fog=false;
        var go=new GameObject("BP_TempCam");
        var cam=go.AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.Skybox;cam.nearClipPlane=0.1f;cam.farClipPlane=2000f;
        var sun=UnityEngine.Object.FindFirstObjectByType<Light>();
        if(sun)RenderSettings.sun=sun;
        void Shot(string name,Vector3 pos,Vector3 aim,float fov){
            var rt=new RenderTexture(1600,900,24);rt.antiAliasing=2;
            cam.targetTexture=rt;cam.orthographic=false;cam.fieldOfView=fov;
            cam.transform.position=pos;cam.transform.rotation=Quaternion.LookRotation(aim-pos,Vector3.up);
            cam.Render();RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();RenderTexture.active=null;
            File.WriteAllBytes("Logs/"+name+".jpg",tex.EncodeToJPG(92));
            UnityEngine.Object.DestroyImmediate(tex);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
        }
        Shot("bp_hi_ne",BPW(700f,30f,452f),BPW(682f,10f,470f),24f);
        Shot("bp_hi_e",BPW(712f,22f,478f),BPW(678f,10f,471f),22f);
        Shot("bp_hi_se",BPW(700f,24f,500f),BPW(678f,10f,472f),22f);
        Shot("bp_hi_n",BPW(676f,26f,440f),BPW(678f,8f,470f),22f);
        cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(go);
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        Debug.Log("BP_RENDER4_OK");
    }

    public static void BPDumpTris(){
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        var names=new[]{"文道楼 · 实训 A 座","文道楼 · 实训 B 座","文道楼 · 实训 C 座"};
        var sb=new System.Text.StringBuilder();
        for(int bi=0;bi<3;bi++){
            var f=BPFind(names[bi]);var m=f.sharedMesh;var verts=m.vertices;
            for(int s=0;s<m.subMeshCount;s++){
                if(s!=3&&s!=5&&s!=7&&s!=4&&s!=6)continue;
                var tris=m.GetTriangles(s);
                for(int k=0;k<tris.Length;k+=3){
                    var P=new Vector3[3];bool any=false;
                    for(int j=0;j<3;j++){var w=f.transform.TransformPoint(verts[tris[k+j]]);P[j]=BPLocal(w);}
                    // east tip region of each tower
                    float cx=bi==0?676.5f:bi==1?676.5f:653.4f;
                    float cz=bi==0?471f:bi==1?529f:585.7f;
                    foreach(var p in P) if((p.x>cx+8.0f||p.x<cx-8.0f)&&p.z>cz-4.2f&&p.z<cz+1.2f&&p.y>3.4f&&p.y<5.4f) any=true;
                    if(!any)continue;
                    sb.Append(bi).Append(' ').Append(s).Append(' ');
                    for(int j=0;j<3;j++) sb.Append(P[j].x.ToString("0.00")).Append(',').Append(P[j].y.ToString("0.00")).Append(',').Append(P[j].z.ToString("0.00")).Append(' ');
                    sb.AppendLine();
                }
            }
        }
        File.WriteAllText("Tools/_scratch/bp_tris_easttip.txt",sb.ToString());
        Debug.Log("BP_TRIS_OK lines="+sb.ToString().Split('\n').Length);
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
    }

    public static void BPRender5(){
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        RenderSettings.fog=false;
        var go=new GameObject("BP_TempCam");
        var cam=go.AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.Skybox;cam.nearClipPlane=0.05f;cam.farClipPlane=2000f;
        var sun=UnityEngine.Object.FindFirstObjectByType<Light>();
        if(sun)RenderSettings.sun=sun;
        void Shot(string name,Vector3 pos,Vector3 aim,float fov){
            var rt=new RenderTexture(1600,900,24);rt.antiAliasing=2;
            cam.targetTexture=rt;cam.orthographic=false;cam.fieldOfView=fov;
            cam.transform.position=pos;cam.transform.rotation=Quaternion.LookRotation(aim-pos,Vector3.up);
            cam.Render();RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();RenderTexture.active=null;
            File.WriteAllBytes("Logs/"+name+".jpg",tex.EncodeToJPG(92));
            UnityEngine.Object.DestroyImmediate(tex);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
        }
        // A tower level 1 parapet: y ~4.22..5.04
        Shot("bp_end_e",BPW(695f,4.7f,469f),BPW(686f,4.6f,471f),30f);
        Shot("bp_end_w",BPW(656f,4.7f,469f),BPW(666f,4.6f,471f),30f);
        Shot("bp_end_e_hi",BPW(696f,6.2f,466f),BPW(686f,4.6f,471f),32f);
        Shot("bp_end_w_hi",BPW(654f,6.2f,466f),BPW(666f,4.6f,471f),32f);
        cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(go);
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        Debug.Log("BP_RENDER5_OK");
    }

    public static void BPRender6(){
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        RenderSettings.fog=false;
        var go=new GameObject("BP_TempCam");
        var cam=go.AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.Skybox;cam.nearClipPlane=0.05f;cam.farClipPlane=2000f;
        var sun=UnityEngine.Object.FindFirstObjectByType<Light>();
        if(sun)RenderSettings.sun=sun;
        void Shot(string name,Vector3 pos,Vector3 aim,float fov){
            var rt=new RenderTexture(1600,900,24);rt.antiAliasing=2;
            cam.targetTexture=rt;cam.orthographic=false;cam.fieldOfView=fov;
            cam.transform.position=pos;cam.transform.rotation=Quaternion.LookRotation(aim-pos,Vector3.up);
            cam.Render();RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();RenderTexture.active=null;
            File.WriteAllBytes("Logs/"+name+".jpg",tex.EncodeToJPG(92));
            UnityEngine.Object.DestroyImmediate(tex);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
        }
        Shot("bp_roofE",BPW(703f,22.3f,460f),BPW(684f,20.9f,471f),35f);
        Shot("bp_roofE2",BPW(702f,25f,482f),BPW(683f,20.7f,472f),30f);
        Shot("bp_roofE3",BPW(690f,21.6f,450f),BPW(685f,20.9f,471f),30f);
        cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(go);
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        Debug.Log("BP_RENDER6_OK");
    }

    public static void BPRender7(){
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        RenderSettings.fog=false;
        var go=new GameObject("BP_TempCam");
        var cam=go.AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.Skybox;cam.nearClipPlane=0.02f;cam.farClipPlane=2000f;
        var sun=UnityEngine.Object.FindFirstObjectByType<Light>();
        if(sun)RenderSettings.sun=sun;
        void Shot(string name,Vector3 pos,Vector3 aim,float fov,bool ortho=false,float osize=1f){
            var rt=new RenderTexture(1600,1200,24);rt.antiAliasing=2;
            cam.targetTexture=rt;cam.orthographic=ortho;
            if(ortho){cam.orthographicSize=osize;cam.transform.position=pos;cam.transform.rotation=Quaternion.Euler(90f,0f,0f);}
            else{cam.fieldOfView=fov;cam.transform.position=pos;cam.transform.rotation=Quaternion.LookRotation(aim-pos,Vector3.up);}
            cam.Render();RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();RenderTexture.active=null;
            File.WriteAllBytes("Logs/"+name+".jpg",tex.EncodeToJPG(92));
            UnityEngine.Object.DestroyImmediate(tex);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
        }
        Shot("bp_tip_top20",BPW(686.5f,40f,471f),Vector3.zero,0f,true,2.2f*BP_S);
        Shot("bp_tip_top5",BPW(686.5f,40f,471f),Vector3.zero,0f,true,2.2f*BP_S);
        Shot("bp_tip_L5eye",BPW(696f,21.6f,463f),BPW(685f,20.65f,471f),24f);
        Shot("bp_tip_L4eye",BPW(696f,17.2f,463f),BPW(685f,16.85f,471f),24f);
        Shot("bp_tip_L5se",BPW(694f,20.4f,481f),BPW(685f,20.65f,471f),24f);
        cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(go);
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        Debug.Log("BP_RENDER7_OK");
    }
}
