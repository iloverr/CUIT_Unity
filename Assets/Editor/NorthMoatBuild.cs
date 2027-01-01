using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class CampusBuild {
    const float NR_S = 0.8977594717861237f;
    static Vector3 NRW(float sx, float h, float sz) {
        return new Vector3((sx - 727f) * NR_S, h, (561f - sz) * NR_S);
    }
    static MeshRenderer NFFind(string meshName) {
        foreach (var mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
            var f = mr.GetComponent<MeshFilter>();
            if (f != null && f.sharedMesh != null && f.sharedMesh.name == meshName) return mr;
        }
        return null;
    }
    struct NMV {
        public float sx, sy, sz, u, v, nx, ny, nz, cr, cg, cb, ca;
    }

    static List<NMV> NmClip(List<NMV> poly, bool keepLess, float lim) {
        var res = new List<NMV>();
        for (int i = 0; i < poly.Count; i++) {
            var a = poly[i]; var b = poly[(i + 1) % poly.Count];
            bool ina = keepLess ? (a.sx <= lim) : (a.sx >= lim);
            bool inb = keepLess ? (b.sx <= lim) : (b.sx >= lim);
            if (ina) res.Add(a);
            if (ina != inb) {
                float t = (lim - a.sx) / (b.sx - a.sx);
                NMV m = a;
                m.sx = lim; m.sy = a.sy + (b.sy - a.sy) * t; m.sz = a.sz + (b.sz - a.sz) * t;
                m.u = a.u + (b.u - a.u) * t; m.v = a.v + (b.v - a.v) * t;
                m.nx = a.nx + (b.nx - a.nx) * t; m.ny = a.ny + (b.ny - a.ny) * t; m.nz = a.nz + (b.nz - a.nz) * t;
                m.cr = a.cr + (b.cr - a.cr) * t; m.cg = a.cg + (b.cg - a.cg) * t;
                m.cb = a.cb + (b.cb - a.cb) * t; m.ca = a.ca + (b.ca - a.ca) * t;
                res.Add(m);
            }
        }
        return res;
    }

    public static void NorthMoatBuild(){
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        var mr=NFFind("Building_096_northMoat") ?? NFFind("Building_096");
        if(mr==null)throw new Exception("Building_096 not found");
        var mf=mr.GetComponent<MeshFilter>();
        var srcMesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Campus/Meshes/Building_096.asset");
        if(srcMesh==null)throw new Exception("Building_096.asset not found");
        var old=UnityEngine.Object.Instantiate(srcMesh);
        var xf=mr.transform;
        const float S=0.8977594717861237f, OX=727f, OZ=561f;
        Vector3 W(float sx,float y,float sz){return new Vector3((sx-OX)*S,y,(OZ-sz)*S);}
        // ---- path ----
        var path=new List<Vector2>();
        foreach(var ln in File.ReadAllLines("Tools/_scratch/nm_path.csv")){
            var p=ln.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
            if(p.Length>=2)path.Add(new Vector2(float.Parse(p[0]),float.Parse(p[1])));
        }
        int n=path.Count;
        var ps=new float[n];ps[0]=0;
        for(int i=1;i<n;i++)ps[i]=ps[i-1]+Vector2.Distance(path[i],path[i-1]);
        float L=ps[n-1];
        const float W0=2.720f;
        int N=Mathf.RoundToInt(L/W0);
        float w=L/N;
        Vector2 At(float s,out Vector2 tan){
            s=Mathf.Clamp(s,0,L);
            int lo=0,hi=n-1;
            while(hi-lo>1){int mid=(lo+hi)/2;if(ps[mid]<=s)lo=mid;else hi=mid;}
            float seg=ps[hi]-ps[lo];float t=seg>1e-5f?(s-ps[lo])/seg:0f;
            var a=path[lo];var b=path[hi];
            tan=(b-a).normalized;
            return a+(b-a)*t;
        }
        // ---- source module ----
        const float XL=857.009f, XR=859.729f, ZC=261.0f, ACUT=824.37f;
        var wv=old.vertices;var uv=old.uv;var nr=old.normals;
        var hasCol=old.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color);
        var col=hasCol?old.colors:null;
        var sv=new Vector2[wv.Length];var wy=new float[wv.Length];
        for(int i=0;i<wv.Length;i++){
            var wp=xf.TransformPoint(wv[i]);
            sv[i]=new Vector2(wp.x/S+OX,OZ-wp.z/S); wy[i]=wp.y;
        }
        var outV=new List<Vector3>[2];var outN=new List<Vector3>[2];var outUv=new List<Vector2>[2];var outT=new List<int>[2];var outC=new List<Color>[2];
        for(int q=0;q<2;q++){outV[q]=new List<Vector3>();outN[q]=new List<Vector3>();outUv[q]=new List<Vector2>();outT[q]=new List<int>();outC[q]=new List<Color>();}
        float[] ax=new float[3],az=new float[3],ay=new float[3],au=new float[3],av=new float[3],anx=new float[3],any=new float[3],anz=new float[3];
        Color[] ac=new Color[3];
        int kept=0,mod=0;
        Vector3 pw=xf.position; // world position of object; rotation identity, scale 1
        for(int sm=0;sm<old.subMeshCount;sm++){
            var tris=old.GetTriangles(sm);
            for(int i=0;i<tris.Length;i+=3){
                for(int k=0;k<3;k++){
                    int vi=tris[i+k];
                    ax[k]=sv[vi].x;az[k]=sv[vi].y;ay[k]=wy[vi];au[k]=uv[vi].x;av[k]=uv[vi].y;anx[k]=nr[vi].x;any[k]=nr[vi].y;anz[k]=nr[vi].z;
                    ac[k]=hasCol?col[vi]:Color.white;
                }
                float mn=Mathf.Min(ax[0],Mathf.Min(ax[1],ax[2]));
                float mx=Mathf.Max(ax[0],Mathf.Max(ax[1],ax[2]));
                if(mn<ACUT-1e-4f){
                    var poly=new List<NMV>();
                    for(int k=0;k<3;k++)poly.Add(new NMV{sx=ax[k],sy=ay[k],sz=az[k],u=au[k],v=av[k],nx=anx[k],ny=any[k],nz=anz[k],cr=ac[k].r,cg=ac[k].g,cb=ac[k].b,ca=ac[k].a});
                    var cl=NmClip(poly,true,ACUT);
                    if(cl.Count>=3){
                        for(int k=1;k<cl.Count-1;k++){
                            foreach(var v in new[]{cl[0],cl[k],cl[k+1]}){
                                outV[sm].Add(W(v.sx,v.sy,v.sz)-pw);
                                outN[sm].Add(new Vector3(v.nx,v.ny,v.nz).normalized);
                                outUv[sm].Add(new Vector2(v.u,v.v));
                                outC[sm].Add(new Color(v.cr,v.cg,v.cb,v.ca));
                                outT[sm].Add(outV[sm].Count-1);
                            }
                        }
                        kept++;
                    }
                }
                if(mx>XL && mn<XR){
                    var poly=new List<NMV>();
                    for(int k=0;k<3;k++)poly.Add(new NMV{sx=ax[k],sy=ay[k],sz=az[k],u=au[k],v=av[k],nx=anx[k],ny=any[k],nz=anz[k],cr=ac[k].r,cg=ac[k].g,cb=ac[k].b,ca=ac[k].a});
                    var c1=NmClip(poly,false,XL);if(c1.Count<3)continue;
                    var c2=NmClip(c1,true,XR);if(c2.Count<3)continue;
                    for(int m=0;m<c2.Count;m++){
                        var v=c2[m];
                        v.u=(v.sx-XL);      // relative to module left post centre (0..W0)
                        c2[m]=v;
                    }
                    for(int modk=0;modk<N;modk++){
                        float sm2=modk*w;
                        for(int k=1;k<c2.Count-1;k++){
                            foreach(var v in new[]{c2[0],c2[k],c2[k+1]}){
                                float s=sm2+v.u*(w/W0);
                                Vector2 tan;var c=At(s,out tan);
                                float norx=-tan.y, norz=tan.x;
                                float dz=v.sz-ZC;
                                float sx2=c.x+norx*dz, sz2=c.y+norz*dz;
                                Vector3 wp=W(sx2,v.sy,sz2);
                                float n2x=tan.x*v.nx-tan.y*v.nz;
                                float n2z=tan.y*v.nx+tan.x*v.nz;
                                outV[sm].Add(wp-pw);
                                outN[sm].Add(new Vector3(n2x,v.ny,-n2z).normalized);
                                outUv[sm].Add(new Vector2(s,v.v));
                                outC[sm].Add(new Color(v.cr,v.cg,v.cb,v.ca));
                                outT[sm].Add(outV[sm].Count-1);
                            }
                        }
                        mod++;
                    }
                }
            }
        }
        var mesh=new Mesh();mesh.name="Building_096_northMoat";mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        var allV=new List<Vector3>(outV[0].Count+outV[1].Count);
        var allN=new List<Vector3>(outN[0].Count+outN[1].Count);
        var allU=new List<Vector2>(outUv[0].Count+outUv[1].Count);
        var allC=new List<Color>(outC[0].Count+outC[1].Count);
        var allT=new List<int>[2];allT[0]=new List<int>();allT[1]=new List<int>();
        for(int sm=0;sm<2;sm++){
            int basei=allV.Count;
            allV.AddRange(outV[sm]);allN.AddRange(outN[sm]);allU.AddRange(outUv[sm]);allC.AddRange(outC[sm]);
            foreach(var t in outT[sm])allT[sm].Add(t+basei);
        }
        mesh.SetVertices(allV);mesh.SetNormals(allN);mesh.SetUVs(0,allU);
        mesh.SetColors(allC);
        mesh.subMeshCount=2;
        mesh.SetTriangles(allT[0],0);mesh.SetTriangles(allT[1],1);
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        string assetPath="Assets/Campus/Meshes/Building_096_northMoat.asset";
        AssetDatabase.DeleteAsset(assetPath);
        AssetDatabase.CreateAsset(mesh,assetPath);
        mf.sharedMesh=mesh;
        Debug.Log("NM_FENCE_BUILT verts="+allV.Count+" tris="+(allT[0].Count/3+allT[1].Count/3)+" kept="+kept+" modules="+N+" w="+w+" L="+L);

        // ---- trees ----
        var allLg=UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None);
        var cedar=new SortedDictionary<string,Transform>();var camphor=new SortedDictionary<string,Transform>();Transform willow=null;
        foreach(var g in allLg){
            if(g.lodCount!=2)continue;
            var rs=g.GetComponentsInChildren<MeshFilter>(true);
            Mesh nearM=null;
            foreach(var r in rs){if(r.sharedMesh&&(r.sharedMesh.name.EndsWith("_Detail")||r.sharedMesh.name.EndsWith("_Far"))){if(r.sharedMesh.name.EndsWith("_Far"))nearM=r.sharedMesh;}}
            if(nearM==null)continue;
            string mn=nearM.name;
            if(mn.StartsWith("Cedar_")&&g.name.StartsWith("雪松 ")){cedar[mn]=g.transform;}
            else if(mn.StartsWith("Camphor_")&&g.name.StartsWith("实景乔木 ")){camphor[mn]=g.transform;}
            else if(mn.StartsWith("RiverWillow_")&&g.name.StartsWith("河柳 ")){willow=g.transform;}
        }
        Debug.Log("NM_TEMPLATES cedar="+cedar.Count+" camphor="+camphor.Count+" willow="+(willow!=null));
        var cedarL=cedar.Values.ToList();var camL=camphor.Values.ToList();
        var root=GameObject.Find("常州信息职业技术大学");
        var oldGrp=GameObject.Find("北围 · 环河围栏绿带");
        if(oldGrp!=null)UnityEngine.Object.DestroyImmediate(oldGrp);
        var grp=new GameObject("北围 · 环河围栏绿带");
        if(root!=null)grp.transform.SetParent(root.transform,false);
        int total=0;
        var lines=File.ReadAllLines("Tools/_scratch/nm_trees.csv");
        int ti=0;
        foreach(var ln in lines){
            if(string.IsNullOrWhiteSpace(ln))continue;
            var p=ln.Split(',');
            string row=p[0].Trim();float tx=float.Parse(p[1]);float tz=float.Parse(p[2]);
            Transform tpl;string typ;float f;
            if(row=="out"){
                if(ti%13==5&&camL.Count>0){tpl=camL[(ti)%camL.Count];typ="香樟";f=0.86f+(ti*13%15)/100f;}
                else {tpl=cedarL[ti%cedarL.Count];typ="雪松";f=0.30f+(ti*29%7)/100f;}
            }else{
                int m=ti%6;
                if(m==1&&willow!=null){tpl=willow;typ="河柳";f=0.9f+(ti*7%10)/100f;}
                else if(m==4&&camL.Count>0){tpl=camL[(ti+1)%camL.Count];typ="香樟";f=0.85f+(ti*11%12)/100f;}
                else {tpl=cedarL[(ti+2)%cedarL.Count];typ="雪松";f=0.55f+(ti*31%15)/100f;}
            }
            var g=UnityEngine.Object.Instantiate(tpl.gameObject);
            g.transform.SetParent(grp.transform,false);
            g.transform.position=W(tx,0,tz);
            float yaw=Mathf.Repeat(ti*137.508f+23f,360f);
            g.transform.rotation=Quaternion.Euler(0,yaw,0);
            var ls=tpl.lossyScale;
            g.transform.localScale=new Vector3(ls.x*f,ls.y*f,ls.z*f);
            g.name="北围·"+typ+" "+total.ToString("000");
            total++;ti++;
        }
        Debug.Log("NM_TREES_PLANTED "+total);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),"Assets/Scenes/Campus.unity");
        AssetDatabase.SaveAssets();
        Debug.Log("NM_BUILD_OK");
    }

    public static void NMColorInfo(){
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        var mr=NFFind("Building_096_northMoat") ?? NFFind("Building_096");
        var m=mr.GetComponent<MeshFilter>().sharedMesh;
        var sb=new StringBuilder();
        sb.AppendLine("name="+m.name+" verts="+m.vertexCount+" hasColor="+m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)+" hasNormal="+m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal)+" hasUV="+m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0));
        if(m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)){
            var c=m.colors;
            float minr=1e9f,maxr=-1e9f,ming=1e9f,maxg=-1e9f,minb=1e9f,maxb=-1e9f,mina=1e9f,maxa=-1e9f;
            foreach(var q in c){minr=Mathf.Min(minr,q.r);maxr=Mathf.Max(maxr,q.r);ming=Mathf.Min(ming,q.g);maxg=Mathf.Max(maxg,q.g);minb=Mathf.Min(minb,q.b);maxb=Mathf.Max(maxb,q.b);mina=Mathf.Min(mina,q.a);maxa=Mathf.Max(maxa,q.a);}
            sb.AppendLine("r "+minr+".."+maxr+" g "+ming+".."+maxg+" b "+minb+".."+maxb+" a "+mina+".."+maxa);
            for(int i=0;i<Mathf.Min(8,c.Length);i++)sb.AppendLine("c["+i+"]="+c[i]);
        }
        sb.AppendLine("attrs="+string.Join(",",System.Enum.GetNames(typeof(UnityEngine.Rendering.VertexAttribute))));
        File.WriteAllText("Tools/_scratch/nm_color.txt",sb.ToString(),Encoding.UTF8);
        Debug.Log("NM_COLOR_OK");
    }

    public static void NMCanopyDump(){
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        var sb=new StringBuilder();
        const float S=0.8977594717861237f;
        var allLg=UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None);
        var seen=new HashSet<string>();
        foreach(var g in allLg){
            if(g.lodCount!=2)continue;
            var mfs=g.GetComponentsInChildren<MeshFilter>(true);
            foreach(var mf in mfs){
                var m=mf.sharedMesh;if(m==null||!m.name.EndsWith("_Detail"))continue;
                if(!seen.Add(m.name))continue;
                var mr=mf.GetComponent<MeshRenderer>();
                var mats=mr.sharedMaterials;
                float minLeaf=1e9f,maxY=-1e9f,minX=1e9f,maxX=-1e9f,minZ=1e9f,maxZ=-1e9f;
                var v=m.vertices;
                for(int si=0;si<m.subMeshCount;si++){
                    string mn=mats[Mathf.Min(si,mats.Length-1)]?mats[Mathf.Min(si,mats.Length-1)].name:"";
                    if(!(mn.Contains("leaves")||mn.Contains("evergreen")))continue;
                    var idx=m.GetTriangles(si);
                    foreach(var vi in idx){
                        var p=v[vi];
                        // local mesh coordinates: convert to world scale via object's lossy scale y
                        minLeaf=Mathf.Min(minLeaf,p.y);
                        maxY=Mathf.Max(maxY,p.y);
                        minX=Mathf.Min(minX,p.x);maxX=Mathf.Max(maxX,p.x);
                        minZ=Mathf.Min(minZ,p.z);maxZ=Mathf.Max(maxZ,p.z);
                    }
                }
                float sy=mf.transform.lossyScale.y;float sx=mf.transform.lossyScale.x;
                sb.AppendLine(m.name+" lossy=("+sx.ToString("0.00")+","+sy.ToString("0.00")+") leafMinY="+minLeaf.ToString("0.00")+" ("+(minLeaf*sy).ToString("0.00")+" world) leafMaxY="+(maxY*sy).ToString("0.00")+" width="+((maxX-minX)*sx).ToString("0.00"));
            }
        }
        File.WriteAllText("Tools/_scratch/nm_canopy.txt",sb.ToString(),Encoding.UTF8);
        Debug.Log("NM_CANOPY_OK");
    }

    public static void NorthMoatReTrees(){
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        const float S=0.8977594717861237f, OX=727f, OZ=561f;
        Vector3 W(float sx,float y,float sz){return new Vector3((sx-OX)*S,y,(OZ-sz)*S);}
        var oldGrp=GameObject.Find("北围 · 环河围栏绿带");
        if(oldGrp!=null)UnityEngine.Object.DestroyImmediate(oldGrp);
        var allLg=UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None);
        var cedar=new SortedDictionary<string,Transform>();var camphor=new SortedDictionary<string,Transform>();Transform willow=null;
        foreach(var g in allLg){
            if(g.lodCount!=2)continue;
            var rs=g.GetComponentsInChildren<MeshFilter>(true);
            Mesh nearM=null;
            foreach(var r in rs){if(r.sharedMesh&&r.sharedMesh.name.EndsWith("_Far")){nearM=r.sharedMesh;}}
            if(nearM==null)continue;
            string mn=nearM.name;
            if(mn.StartsWith("Cedar_")&&g.name.StartsWith("雪松 ")){cedar[mn]=g.transform;}
            else if(mn.StartsWith("Camphor_")&&g.name.StartsWith("实景乔木 ")){camphor[mn]=g.transform;}
            else if(mn.StartsWith("RiverWillow_")&&g.name.StartsWith("河柳 ")){willow=g.transform;}
        }
        var cedarL=cedar.Values.ToList();var camL=camphor.Values.ToList();
        var root=GameObject.Find("常州信息职业技术大学");
        var grp=new GameObject("北围 · 环河围栏绿带");
        if(root!=null)grp.transform.SetParent(root.transform,false);
        int total=0;int ti=0;
        foreach(var ln in File.ReadAllLines("Tools/_scratch/nm_trees.csv")){
            if(string.IsNullOrWhiteSpace(ln))continue;
            var p=ln.Split(',');
            string row=p[0].Trim();float tx=float.Parse(p[1]);float tz=float.Parse(p[2]);
            Transform tpl;string typ;float f;
            if(row=="out"){
                if(ti%13==5&&camL.Count>0){tpl=camL[(ti)%camL.Count];typ="香樟";f=0.86f+(ti*13%15)/100f;}
                else {tpl=cedarL[ti%cedarL.Count];typ="雪松";f=0.30f+(ti*29%7)/100f;}
            }else{
                int m=ti%6;
                if(m==1&&willow!=null){tpl=willow;typ="河柳";f=0.9f+(ti*7%10)/100f;}
                else if(m==4&&camL.Count>0){tpl=camL[(ti+1)%camL.Count];typ="香樟";f=0.85f+(ti*11%12)/100f;}
                else {tpl=cedarL[(ti+2)%cedarL.Count];typ="雪松";f=0.55f+(ti*31%15)/100f;}
            }
            var g=UnityEngine.Object.Instantiate(tpl.gameObject);
            g.transform.SetParent(grp.transform,false);
            g.transform.position=W(tx,0,tz);
            g.transform.rotation=Quaternion.Euler(0,Mathf.Repeat(ti*137.508f+23f,360f),0);
            var ls=tpl.lossyScale;
            g.transform.localScale=new Vector3(ls.x*f,ls.y*f,ls.z*f);
            g.name="北围·"+typ+" "+total.ToString("000");
            total++;ti++;
        }
        Debug.Log("NM_RETREES "+total);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),"Assets/Scenes/Campus.unity");
        AssetDatabase.SaveAssets();
        Debug.Log("NM_RETREES_OK");
    }

    public static void NMViews(){
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        RenderSettings.fog=false;
        var go=new GameObject("NM_TempCam");
        var cam=go.AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.Skybox;cam.nearClipPlane=0.2f;cam.farClipPlane=2000f;
        var sun=UnityEngine.Object.FindFirstObjectByType<Light>();
        if(sun)RenderSettings.sun=sun;
        void Shot(string name,float cx,float cz,float halfV,bool ortho,Vector3 pos,Vector3 aim,float fov){
            var rt=new RenderTexture(1600,ortho?1200:900,24);rt.antiAliasing=2;
            cam.targetTexture=rt;
            if(ortho){
                cam.orthographic=true;cam.orthographicSize=halfV*NR_S;
                cam.transform.position=NRW(cx,90f,cz);cam.transform.rotation=Quaternion.Euler(90f,0f,0f);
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
        Shot("nm_top",980f,250f,110f,true,Vector3.zero,Vector3.zero,60f);
        Shot("nm_close",990f,240f,60f,true,Vector3.zero,Vector3.zero,60f);
        Shot("nm_eye_road",0f,0f,0f,false,NRW(990f,2.0f,209f),NRW(990f,1.1f,222f),58f);
        Shot("nm_eye_west",0f,0f,0f,false,NRW(852f,2.2f,213f),NRW(862f,1.0f,240f),58f);
        Shot("nm_eye_east",0f,0f,0f,false,NRW(1100f,2.2f,214f),NRW(1108f,1.0f,235f),58f);
        cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(go);
        EditorSceneManager.OpenScene(main,OpenSceneMode.Single);
        Debug.Log("NM_VIEWS_DONE");
    }
}
