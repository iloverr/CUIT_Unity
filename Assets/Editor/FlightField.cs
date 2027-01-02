using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static UnityEngine.Mathf;
using static CampusViews;

// Bakes the aerial collision field used by CampusFlight: rendered solid surfaces
// (buildings, roofs, walls, fences, railings, kerbs, terrain, trunks, furniture)
// are rasterised into a 3D voxel bitset, stored in
// Assets/Campus/Navigation/Flight.bytes and referenced by CampusFly.flightField.
// Soft foliage (materials leaves / evergreen: tree canopies, hanging willow
// sprays, shrubs) is left out, matching the walking grid which only blocks
// trunks, furniture and structures: a camera gliding under or past a tree must
// not catch in its leaves. A 3D field is still needed so that flying low along
// a road passes under canopies and roofs while walls, trunks and the ground
// collide.
public static class FlightField {
    const string scene="Assets/Scenes/Campus.unity";
    const string output="Assets/Campus/Navigation/Flight.bytes";
    const float Step=.5f, X0=290f, Z0=200f, X1=1180f, Z1=906f;
    const float YBase=-4f, YStep=.3f;
    const int NZ=180;
    const float S=.8977594717861237f;

    static int nx,ny,layerBytes;
    static byte[] bits;

    static int Ix(float sx){return FloorToInt((sx-X0)/Step);}
    static int Jz(float sz){return FloorToInt((sz-Z0)/Step);}

    // Soft vegetation that the walking camera walks under/through: excluded.
    static bool Soft(string material){
        return !string.IsNullOrEmpty(material)&&(material.Contains("leaves")||material.Contains("evergreen"));
    }

    static void Mark(int i,int j,int k){
        if(i<0||j<0||k<0||i>=nx||j>=ny||k>=NZ)return;
        int idx=j*nx+i;
        bits[k*layerBytes+(idx>>3)]|=(byte)(1<<(idx&7));
    }

    static bool Sep(float px,float py,float ax0,float ay0,float ax1,float ay1,float ax2,float ay2,float cx,float cy){
        float t0=ax0*px+ay0*py,t1=ax1*px+ay1*py,t2=ax2*px+ay2*py;
        float tmin=Min(t0,Min(t1,t2)),tmax=Max(t0,Max(t1,t2));
        float c=cx*px+cy*py;
        float h=(Abs(px)+Abs(py))*.5f;
        return tmax<c-h||tmin>c+h;
    }

    static bool TriSquare(float ax0,float ay0,float ax1,float ay1,float ax2,float ay2,int i,int j){
        float cx=i+.5f,cy=j+.5f;
        if(Max(ax0,Max(ax1,ax2))<i||Min(ax0,Min(ax1,ax2))>i+1)return false;
        if(Max(ay0,Max(ay1,ay2))<j||Min(ay0,Min(ay1,ay2))>j+1)return false;
        if(Sep(1,0,ax0,ay0,ax1,ay1,ax2,ay2,cx,cy))return false;
        if(Sep(0,1,ax0,ay0,ax1,ay1,ax2,ay2,cx,cy))return false;
        float ex=ax1-ax0,ey=ay1-ay0;
        if(Sep(-ey,ex,ax0,ay0,ax1,ay1,ax2,ay2,cx,cy))return false;
        ex=ax2-ax1;ey=ay2-ay1;
        if(Sep(-ey,ex,ax0,ay0,ax1,ay1,ax2,ay2,cx,cy))return false;
        ex=ax0-ax2;ey=ay0-ay2;
        if(Sep(-ey,ex,ax0,ay0,ax1,ay1,ax2,ay2,cx,cy))return false;
        return true;
    }

    // Rasterise one triangle given in voxel coordinates:
    // x = (surveyX-X0)/Step, y = (worldY-YBase)/YStep, z = (surveyZ-Z0)/Step.
    static void RasterTri(float ax,float ay,float az,float bx,float by,float bz,float cx,float cy,float cz){
        float nxv=(by-ay)*(cz-az)-(bz-az)*(cy-ay);
        float nyv=(bz-az)*(cx-ax)-(bx-ax)*(cz-az);
        float nzv=(bx-ax)*(cy-ay)-(by-ay)*(cx-ax);
        float aax=Abs(nxv),aay=Abs(nyv),aaz=Abs(nzv);
        if(aax<1e-9f&&aay<1e-9f&&aaz<1e-9f)return;
        if(aaz>=aax&&aaz>=aay){
            // project onto (x,y); z is affine.
            float gx=-nxv/nzv,gy=-nyv/nzv;
            int i0=FloorToInt(Min(ax,Min(bx,cx))),i1=FloorToInt(Max(ax,Max(bx,cx)));
            int j0=FloorToInt(Min(ay,Min(by,cy))),j1=FloorToInt(Max(ay,Max(by,cy)));
            float dz=(Abs(gx)+Abs(gy))*.5f;
            for(int j=j0;j<=j1;j++)for(int i=i0;i<=i1;i++){
                if(!TriSquare(ax,ay,bx,by,cx,cy,i,j))continue;
                float zc=az+gx*(i+.5f-ax)+gy*(j+.5f-ay);
                int k0=FloorToInt(zc-dz),k1=FloorToInt(zc+dz);
                for(int k=k0;k<=k1;k++)Mark(i,j,k);
            }
        }else if(aax>=aay){
            // project onto (z,y); x is affine.
            float gz=-nzv/nxv,gy=-nyv/nxv;
            int j0=FloorToInt(Min(az,Min(bz,cz))),j1=FloorToInt(Max(az,Max(bz,cz)));
            int k0=FloorToInt(Min(ay,Min(by,cy))),k1=FloorToInt(Max(ay,Max(by,cy)));
            float dx=(Abs(gz)+Abs(gy))*.5f;
            for(int k=k0;k<=k1;k++)for(int j=j0;j<=j1;j++){
                if(!TriSquare(az,ay,bz,by,cz,cy,j,k))continue;
                float xc=ax+gz*(j+.5f-az)+gy*(k+.5f-ay);
                int i0=FloorToInt(xc-dx),i1=FloorToInt(xc+dx);
                for(int i=i0;i<=i1;i++)Mark(i,j,k);
            }
        }else{
            // project onto (x,z); y is affine.
            float gx=-nxv/nyv,gz=-nzv/nyv;
            int i0=FloorToInt(Min(ax,Min(bx,cx))),i1=FloorToInt(Max(ax,Max(bx,cx)));
            int j0=FloorToInt(Min(az,Min(bz,cz))),j1=FloorToInt(Max(az,Max(bz,cz)));
            float dy=(Abs(gx)+Abs(gz))*.5f;
            for(int j=j0;j<=j1;j++)for(int i=i0;i<=i1;i++){
                if(!TriSquare(ax,az,bx,bz,cx,cz,i,j))continue;
                float yc=ay+gx*(i+.5f-ax)+gz*(j+.5f-az);
                int k0=FloorToInt(yc-dy),k1=FloorToInt(yc+dy);
                for(int k=k0;k<=k1;k++)Mark(i,j,k);
            }
        }
    }

    static float Pxv(float sx){return (sx-X0)/Step;}
    static float Pzv(float sz){return (sz-Z0)/Step;}
    static float Pyv(float y){return (y-YBase)/YStep;}

    [MenuItem("Campus/Bake Flight Field")]
    public static void Build(){
        var sceneRef=EditorSceneManager.OpenScene(scene,OpenSceneMode.Single);
        if(!sceneRef.IsValid())throw new Exception("Campus scene missing");
        nx=RoundToInt((X1-X0)/Step);ny=RoundToInt((Z1-Z0)/Step);
        layerBytes=(nx*ny+7)/8;
        bits=new byte[layerBytes*NZ];
        var rends=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
        long tris=0;int rendCount=0;
        var sw=System.Diagnostics.Stopwatch.StartNew();
        foreach(var r in rends){
            if(!r||!r.enabled||!r.gameObject.activeInHierarchy)continue;
            var mf=r.GetComponent<MeshFilter>();
            if(!mf||!mf.sharedMesh||!mf.sharedMesh.isReadable)continue;
            var mesh=mf.sharedMesh;
            var mat=r.transform.localToWorldMatrix;
            var v=mesh.vertices;
            var gp=new Vector3[v.Length];
            for(int i=0;i<v.Length;i++){
                var w=mat.MultiplyPoint3x4(v[i]);
                float sx=w.x/S+727f,sz=561f-w.z/S;
                gp[i]=new Vector3(Pxv(sx),Pyv(w.y),Pzv(sz));
            }
            int subCount=mesh.subMeshCount;
            var slots=r.sharedMaterials;
            for(int s=0;s<subCount;s++){
                if(s<slots.Length&&slots[s]&&Soft(slots[s].name))continue;
                var tr=mesh.GetTriangles(s);
                for(int t=0;t+2<tr.Length;t+=3){
                    var A=gp[tr[t]];var B=gp[tr[t+1]];var C=gp[tr[t+2]];
                    RasterTri(A.x,A.y,A.z,B.x,B.y,B.z,C.x,C.y,C.z);
                }
                tris+=tr.Length/3;
            }
            rendCount++;
        }
        sw.Stop();
        long occupied=0;
        for(int k=0;k<NZ;k++){
            int off=k*layerBytes;
            for(int b=0;b<layerBytes;b++){
                byte x=bits[off+b];
                while(x!=0){occupied++;x&=(byte)(x-1);}
            }
        }
        Directory.CreateDirectory("Assets/Campus/Navigation");
        using(var ms=new MemoryStream())
        using(var bw=new BinaryWriter(ms)){
            bw.Write(nx);bw.Write(ny);bw.Write(NZ);
            bw.Write(X0);bw.Write(Z0);bw.Write(Step);
            bw.Write(YBase);bw.Write(YStep);
            bw.Write(bits);
            File.WriteAllBytes(output,ms.ToArray());
        }
        AssetDatabase.Refresh();
        var asset=AssetDatabase.LoadAssetAtPath<TextAsset>(output);
        if(!asset)throw new Exception("Flight field not imported");
        var fly=UnityEngine.Object.FindFirstObjectByType<CampusFly>(FindObjectsInactive.Include);
        if(!fly)throw new Exception("CampusFly missing");
        float coverage=occupied/(float)((long)nx*ny*NZ);
        Debug.Log($"FLIGHT_FIELD_OK nx={nx} ny={ny} nz={NZ} renderers={rendCount} tris={tris} occupied={occupied} ({coverage:P2}) seconds={sw.Elapsed.TotalSeconds:F1} bytes={new FileInfo(output).Length}");
        if(coverage<.0005f)throw new Exception("Implausible coverage "+coverage);
        if(tris<1000000)throw new Exception("Too few triangles "+tris);
        fly.flightField=asset;
        EditorUtility.SetDirty(fly);
        EditorSceneManager.MarkSceneDirty(fly.gameObject.scene);
        EditorSceneManager.SaveScene(fly.gameObject.scene);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Campus/Test Flight Field")]
    public static void Test(){
        EditorSceneManager.OpenScene(scene,OpenSceneMode.Single);
        var asset=AssetDatabase.LoadAssetAtPath<TextAsset>(output);
        var field=new CampusFlight(asset);
        if(!field.ready)throw new Exception("Flight field not ready");
        Vector3 W(float sx,float h,float sz){return new Vector3((sx-727f)*S,h,(561f-sz)*S);}
        Debug.Log($"FLIGHT_LOAD nx={field.Width} ny={field.Height} nz={field.Layers} voxels={field.Occupied}");
        // Facade: fly level at y=5 into the round tower, must stop outside its wall.
        var p=W(676.5f,5f,445f);
        for(int k=0;k<80;k++)p=field.Advance(p,new Vector3(0,0,-1.1f));
        float finalZ=561f-p.z/S;
        Debug.Log($"FLIGHT_BLOCK z={finalZ:F2} y={p.y:F2} overlap={field.Penetration(p):F1}");
        if(finalZ>462.2f||finalZ<458f)throw new Exception("Aerial camera wall stop wrong "+finalZ);
        if(field.Penetration(p)>.001f)throw new Exception("Camera ended embedded");
        // A dropped frame must not tunnel through the facade. Keeping forward
        // pressed while ascending or backing off must not lock the camera.
        var rush=field.Advance(W(676.5f,5f,445f),Vector3.back*88);
        if(!field.Fits(rush)||Vector3.Distance(p,rush)>.01f)throw new Exception("High speed wall sweep");
        var up=field.Advance(p,new Vector3(0,1,-1));
        var back=field.Advance(p,Vector3.forward*2);
        if(!field.Fits(up)||up.y<p.y+.98f||back.z<p.z+1.99f)throw new Exception("Wall slide or retreat");
        var inside=p+Vector3.back*.1f;
        if(field.Fits(inside)||!field.Fits(field.Advance(inside,Vector3.zero)))throw new Exception("Embedded preset");
        int contacts=0;
        for(int i=-12;i<=12;i++){
            var delta=new Vector3(i*.19f,0,-20);
            var start=W(676.5f,5f,445f);
            var stop=field.Advance(start,delta);
            if(!field.Fits(stop))throw new Exception("Diagonal contact "+i);
            if((start+delta-stop).sqrMagnitude>.01f)contacts++;
        }
        if(contacts<10)throw new Exception("Missing facade collisions");
        Debug.Log("FLIGHT_SWEEP_OK diagonal contacts="+contacts);
        // Same line above the roof: free flight crosses the building.
        p=W(676.5f,26f,445f);
        for(int k=0;k<80;k++)p=field.Advance(p,new Vector3(0,0,-1.1f));
        if(561f-p.z/S<470f)throw new Exception("Aerial camera blocked above roof");
        Debug.Log($"FLIGHT_OVER z={561f-p.z/S:F2} y={p.y:F2}");
        // Descend over the plaza: settles a little above the paving.
        p=W(791f,30f,555f);
        for(int k=0;k<120;k++)p=field.Advance(p,new Vector3(0,-.5f,0));
        Debug.Log($"FLIGHT_LAND y={p.y:F2} overlap={field.Penetration(p):F1}");
        if(p.y<.3f||p.y>1.2f)throw new Exception("Camera landing height wrong "+p.y);
        // Ground-hugging along tree-lined roads: must not be stopped by canopies above.
        void Road(string name,Vector2Collection pts){
            var a=pts[0];var p0=W(a.x,.55f,a.y);
            int stuck=0,total=0;
            for(int k=0;k+1<pts.Count;k++){
                var u=pts[k];var v=pts[k+1];
                float dxv=v.x-u.x,dzv=v.y-u.y;
                float len=(float)Math.Sqrt(dxv*dxv+dzv*dzv);
                int n=Max(1,CeilToInt(len*S/.2f));
                var step=new Vector3(dxv*S/n,0,-dzv*S/n);
                for(int q=0;q<n;q++){
                    var before=p0;
                    p0=field.Advance(p0,step);
                    if((p0-before).magnitude<step.magnitude*.25f)stuck++;
                    total++;
                }
            }
            Debug.Log($"FLIGHT_ROAD {name} total={total} stuck={stuck} end=({561f-p0.z/S:F1},{p0.x/S+727f:F1}) y={p0.y:F2}");
            if(stuck>total*.02f)throw new Exception("Low road flight stuck on "+name+" "+stuck+"/"+total);
        }
        Road("R02",new Vector2Collection(new Vector2(773f,301f),new Vector2(714.6f,301f),new Vector2(551.75f,301f),new Vector2(535f,318.5f),new Vector2(535f,362.75f)));
        Road("StreetNorth",new Vector2Collection(new Vector2(535f,688.42f),new Vector2(800f,688.42f),new Vector2(1136f,688.42f)));
        Road("WestSpine",new Vector2Collection(new Vector2(548f,445f),new Vector2(548f,540f),new Vector2(548f,632f)));
        // Every landmark preset the camera can jump to must be a free position.
        var fly=UnityEngine.Object.FindFirstObjectByType<CampusFly>(FindObjectsInactive.Include);
        if(!fly||!fly.destinations)throw new Exception("Landmarks missing");
        var places=JsonUtility.FromJson<CampusFly.Guide>(fly.destinations.text).locations;
        if(places==null||places.Length==0)throw new Exception("Landmarks empty");
        int blocked=0;
        foreach(var q in places){
            if(field.Overlap(W(q.x,q.h,q.z))>0)blocked++;
        }
        Debug.Log($"FLIGHT_PRESETS total={places.Length} blocked={blocked}");
        if(blocked>places.Length/20)throw new Exception("Too many presets embedded "+blocked);
        Debug.Log("FLIGHT_TEST_OK");
    }
}

// Minimal growable list used only by FlightField.Test road cases.
public sealed class Vector2Collection : System.Collections.Generic.List<Vector2> {
    public Vector2Collection(params Vector2[] items):base(items){}
}
