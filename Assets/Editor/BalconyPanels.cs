using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class CampusBuild {
    const float BG_S=0.8977594717861237f;
    static Vector3 BGW(float sx,float y,float sz){return new Vector3((sx-727f)*BG_S,y,(561f-sz)*BG_S);}

    static Mesh BGUnitBox(){
        var path="Assets/Campus/Meshes/BalconyGuardPanel.asset";
        var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(m!=null && m.HasVertexAttribute(VertexAttribute.Color))return m;
        if(m!=null){AssetDatabase.DeleteAsset(path);}
        var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var col=new List<Color>();var tri=new List<int>();
        // 6 faces, 4 verts each, flat normals
        void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 nrm){
            int i=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);
            for(int k=0;k<4;k++){n.Add(nrm);uv.Add(Vector2.zero);col.Add(Color.white);}
            tri.Add(i);tri.Add(i+1);tri.Add(i+2);tri.Add(i);tri.Add(i+2);tri.Add(i+3);
        }
        float h=0.5f;
        Face(new Vector3(-h,-h,-h),new Vector3(-h,-h,h),new Vector3(-h,h,h),new Vector3(-h,h,-h),Vector3.left);
        Face(new Vector3(h,-h,h),new Vector3(h,-h,-h),new Vector3(h,h,-h),new Vector3(h,h,h),Vector3.right);
        Face(new Vector3(-h,-h,h),new Vector3(h,-h,h),new Vector3(h,h,h),new Vector3(-h,h,h),Vector3.forward);
        Face(new Vector3(h,-h,-h),new Vector3(-h,-h,-h),new Vector3(-h,h,-h),new Vector3(h,h,-h),Vector3.back);
        Face(new Vector3(-h,h,-h),new Vector3(-h,h,h),new Vector3(h,h,h),new Vector3(h,h,-h),Vector3.up);
        Face(new Vector3(-h,-h,h),new Vector3(-h,-h,-h),new Vector3(h,-h,-h),new Vector3(h,-h,h),Vector3.down);
        m=new Mesh();m.name="BalconyGuardPanel";m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.SetColors(col);m.SetTriangles(tri,0);m.RecalculateBounds();
        AssetDatabase.CreateAsset(m,path);AssetDatabase.SaveAssets();
        return m;
    }

    public static void BuildBalconyPanels(){
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        var roots=new[]{"文道楼 · 实训 A 座","文道楼 · 实训 B 座","文道楼 · 实训 C 座"};
        var xl=new float[]{684.90f,684.90f,668.40f};
        var xr=new float[]{688.12f,688.12f,671.62f};
        var xl5=new float[]{684.98f,684.98f,668.48f};
        var xr5=new float[]{688.50f,688.50f,672.00f};
        var zc=new float[]{471.00f,529.00f,587.00f};
        var zc5=new float[]{471.00f,529.00f,587.00f};
        var lo=new float[]{3.72f,7.81f,11.89f,15.98f,19.60f};
        var hi=new float[]{5.19f,9.27f,13.36f,17.44f,20.99f};
        var box=BGUnitBox();
        int made=0;
        var log=new System.Text.StringBuilder();
        for(int bi=0;bi<3;bi++){
            var root=BGFind(roots[bi]);
            if(root==null)throw new System.Exception("root not found "+roots[bi]);
            var mf=root.GetComponentInChildren<MeshFilter>();
            var mr=root.GetComponentInChildren<MeshRenderer>();
            var mat=mr.sharedMaterials[3];
            for(int k=root.childCount-1;k>=0;k--){
                var ch=root.GetChild(k);
                if(ch.name.StartsWith("圆形阳台端板"))UnityEngine.Object.DestroyImmediate(ch.gameObject);
            }
            for(int li=0;li<5;li++){
                string nm="圆形阳台端板 "+roots[bi].Replace("文道楼 · ","")+" L"+(li+1);
                float x0=(li<4)?xl[bi]:xl5[bi],x1=(li<4)?xr[bi]:xr5[bi];
                float yc=(lo[li]+hi[li])*0.5f;
                float zcut=(li<4)?zc[bi]:zc5[bi];
                float w=(x1-x0)*BG_S,h=hi[li]-lo[li],t=0.20f*BG_S;
                var go=new GameObject(nm);
                go.transform.SetParent(root,false);
                var wp=BGW((x0+x1)*0.5f,yc,zcut+0.08f);
                go.transform.position=wp;
                go.transform.rotation=root.rotation;
                var ls=root.lossyScale;
                go.transform.localScale=new Vector3(w/ls.x,h/ls.y,t/ls.z);
                go.AddComponent<MeshFilter>().sharedMesh=box;
                var r=go.AddComponent<MeshRenderer>();
                r.sharedMaterial=mat;
                made++;
                log.AppendLine("PANEL "+nm+" world="+wp+" size="+w.ToString("0.00")+"x"+h.ToString("0.00")+"x"+t.ToString("0.00"));
            }
        }
        File.WriteAllText("Tools/_scratch/balcony_panels.txt",log.ToString());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("BALCONY_PANELS_OK count="+made);
    }

    static Transform BGFind(string name){
        foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(t.name==name)return t;
        return null;
    }

    public static void BalconyViews(){
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        RenderSettings.fog=false;
        var go=new GameObject("BG_TempCam");
        var cam=go.AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.Skybox;cam.nearClipPlane=0.03f;cam.farClipPlane=2000f;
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
        Shot("bal_A_fromE",BGW(700f,10f,471f),BGW(684f,8.5f,471f),45f);
        Shot("bal_A_fromNE",BGW(700f,14f,455f),BGW(682f,9f,471f),40f);
        Shot("bal_A_fromN",BGW(676.5f,16f,446f),BGW(680f,9f,470f),40f);
        Shot("bal_B_fromE",BGW(700f,10f,529f),BGW(684f,8.5f,529f),45f);
        Shot("bal_C_fromE",BGW(685f,10f,587f),BGW(668f,8.5f,587f),45f);
        Shot("bal_C_fromNE",BGW(690f,14f,566f),BGW(664f,9f,585f),40f);
        Shot("bal_A_L1",BGW(694f,5.6f,465f),BGW(686f,4.7f,471f),30f);
        Shot("bal_A_L5",BGW(694f,21.6f,465f),BGW(686f,20.6f,471f),30f);
        Shot("bal_A_L1low",BGW(697f,2.9f,467f),BGW(686f,4.4f,471f),40f);
        Shot("bal_A_L4low",BGW(697f,15.4f,467f),BGW(686f,16.9f,471f),40f);
        Shot("bal_C_L2low",BGW(682f,7.0f,583f),BGW(670f,8.2f,587f),40f);
        cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(go);
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        Debug.Log("BAL_VIEWS_OK");
    }

    public static void BalconyViews2(){
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        RenderSettings.fog=false;
        var go=new GameObject("BG_TempCam");
        var cam=go.AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.Skybox;cam.nearClipPlane=0.03f;cam.farClipPlane=2000f;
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
        void Top(string name,float cx,float cz,float halfV){
            var rt=new RenderTexture(1600,1200,24);rt.antiAliasing=2;
            cam.targetTexture=rt;cam.orthographic=true;cam.orthographicSize=halfV*BG_S*1.3333f;
            cam.transform.position=BGW(cx,90f,cz);cam.transform.rotation=Quaternion.Euler(90f,0f,0f);
            cam.Render();RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();RenderTexture.active=null;
            File.WriteAllBytes("Logs/"+name+".jpg",tex.EncodeToJPG(92));
            UnityEngine.Object.DestroyImmediate(tex);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
        }
        Top("bal2_A_topE",684f,469f,5f);
        Top("bal2_C_topE",668f,585f,5f);
        Shot("bal2_A_e",BGW(694f,7.0f,478f),BGW(684f,6.0f,470f),40f);
        Shot("bal2_A_se",BGW(696f,4.0f,482f),BGW(683f,6.0f,469f),45f);
        Shot("bal2_A_ne",BGW(696f,5.5f,457f),BGW(684f,6.0f,470f),40f);
        Shot("bal2_A_s",BGW(683f,6.0f,483f),BGW(686f,5.5f,470f),40f);
        Shot("bal2_C_e",BGW(678f,7.0f,594f),BGW(668f,6.0f,586f),40f);
        cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(go);
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        Debug.Log("BAL_VIEWS2_OK");
    }

    public static void BalconyViews3(){
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        RenderSettings.fog=false;
        var go=new GameObject("BG_TempCam");
        var cam=go.AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.5f,.65f,.8f);
        cam.nearClipPlane=0.02f;cam.farClipPlane=2000f;cam.orthographic=true;
        cam.orthographicSize=9f*BG_S*1.3333f;
        var sun=UnityEngine.Object.FindFirstObjectByType<Light>();
        if(sun)RenderSettings.sun=sun;
        void Plan(string name,float cx,float cz,float ycam){
            var rt=new RenderTexture(1600,1200,24);rt.antiAliasing=2;
            cam.targetTexture=rt;
            cam.transform.position=BGW(cx,ycam,cz);cam.transform.rotation=Quaternion.Euler(90f,0f,0f);
            cam.Render();RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();RenderTexture.active=null;
            File.WriteAllBytes("Logs/"+name+".jpg",tex.EncodeToJPG(92));
            UnityEngine.Object.DestroyImmediate(tex);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
        }
        Plan("bal3_A_L1plan",684f,469f,6.5f);
        Plan("bal3_A_L2plan",684f,469f,10.6f);
        Plan("bal3_A_L5plan",684f,469f,30f);
        Plan("bal3_C_L1plan",668f,585f,6.5f);
        cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(go);
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        Debug.Log("BAL_VIEWS3_OK");
    }
}
