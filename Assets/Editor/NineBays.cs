using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using static UnityEngine.Mathf;
using static CampusViews;

internal static partial class CampusCut {
    // All limits are measured along the survey X axis. Insert complete three-bay
    // sections between posts, keeping the stairs, gables and lettering rigid.
    public static void ExtendNine(MeshFilter filter,float gateShift,float endShift){
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(GardenMesh.folder+filter.sharedMesh.name+".asset");
        var toWorld=filter.transform.localToWorldMatrix;
        var toLocal=toWorld.inverse;
        var verts=mesh.vertices;
        var normals=mesh.normals;
        var uv=mesh.uv;
        var colors=mesh.colors;
        var input=new P[verts.Length];
        for(int i=0;i<input.Length;i++){
            var p=toWorld.MultiplyPoint3x4(verts[i])/Scale;
            p.x+=727;
            input[i]=new P{index=i,position=p,normal=toWorld.MultiplyVector(normals[i]).normalized,
                           color=colors[i],uv=uv[i]};
        }
        var v=new List<Vector3>();
        var n=new List<Vector3>();
        var c=new List<Color32>();
        var u=new List<Vector2>();
        var cache=new Dictionary<(int,int),int>();
        const float pitch=59f/13, left=686.5f+pitch, right=686.5f+9*pitch, span=3*pitch;
        int Add(P point,int section){
            if(point.index>=0 && cache.TryGetValue((point.index,section),out int index))return index;
            var pos=point.position;
            var normal=point.normal;
            switch(section){
                case 1:pos.x+=gateShift;break;
                case 2:pos.x+=endShift;break;
                case 3:
                    // Reverse the donor so the wider vertical ribs face the courtyard.
                    pos.x=left+(right+span-pos.x)*gateShift/span;
                    pos.z=2*(561-787)-pos.z;
                    normal.x*=-span/gateShift;normal.z=-normal.z;
                    break;
                case 4:
                    pos.x=right+gateShift+(pos.x-right)*(endShift-gateShift)/span;
                    normal.x*=span/(endShift-gateShift);
                    break;
                case 5:
                    // Expand the flat roof between intact stair huts and solar racks.
                    pos.x+=gateShift*InverseLerp(695,698,pos.x)+(endShift-gateShift)*InverseLerp(734,737,pos.x);
                    break;
            }
            int id=v.Count;
            pos.x-=727;
            v.Add(toLocal.MultiplyPoint3x4(pos*Scale));
            n.Add(toLocal.MultiplyVector(normal).normalized);
            c.Add(point.color);u.Add(point.uv);
            if(point.index>=0)cache[(point.index,section)]=id;
            return id;
        }
        var faces=new List<int>[mesh.subMeshCount];
        var poly=new List<P>(6);var clipped=new List<P>(6);
        void Clip(float limit,float sign){
            clipped.Clear();
            if(poly.Count==0)return;
            var prev=poly[poly.Count-1];
            float start=(prev.position.x-limit)*sign;
            foreach(var p in poly){
                float end=(p.position.x-limit)*sign;
                if((start<0)!=(end<0))clipped.Add(P.Lerp(prev,p,start/(start-end)));
                if(end>=0)clipped.Add(p);
                prev=p;start=end;
            }
            (clipped,poly)=(poly,clipped);
        }
        for(int slot=0;slot<mesh.subMeshCount;slot++){
            var tri=mesh.GetTriangles(slot);
            var dst=faces[slot]=new List<int>();
            for(int i=0;i<tri.Length;i+=3){
                var a=input[tri[i]];var b=input[tri[i+1]];var d=input[tri[i+2]];
                float lo=Min(a.position.x,Min(b.position.x,d.position.x));
                float hi=Max(a.position.x,Max(b.position.x,d.position.x));
                void Slice(float start,float end,int section){
                    if(hi<=start||lo>=end)return;
                    poly.Clear();poly.Add(a);poly.Add(b);poly.Add(d);
                    if(lo<start)Clip(start,1);
                    if(hi>end)Clip(end,-1);
                    for(int j=2;j<poly.Count;j++){
                        int x=Add(poly[0],section),y=Add(poly[j-1],section),z=Add(poly[j],section);
                        if(Vector3.Cross(v[y]-v[x],v[z]-v[x]).sqrMagnitude<1e-16f)continue;
                        dst.Add(x);dst.Add(y);dst.Add(z);
                    }
                }
                if(Min(a.position.y,Min(b.position.y,d.position.y))>=21.21f){
                    Slice(680,750,5);
                    continue;
                }
                Slice(680,left,0);Slice(left,right,1);Slice(right,750,2);
                Slice(right,right+span,3);Slice(right,right+span,4);
            }
        }
        var result=new Mesh{name=mesh.name,indexFormat=v.Count>=65535?IndexFormat.UInt32:IndexFormat.UInt16};
        result.SetVertices(v);result.SetNormals(n);result.SetColors(c);result.SetUVs(0,u);
        result.subMeshCount=faces.Length;
        for(int i=0;i<faces.Length;i++)result.SetTriangles(faces[i],i,false);
        result.RecalculateBounds();
        filter.sharedMesh=GardenMesh.Persist(GardenMesh.folder+"Extended_"+mesh.name+".asset",result);
        EditorUtility.SetDirty(filter);
        var lod=filter.GetComponentInParent<LODGroup>();
        if(lod){lod.RecalculateBounds();EditorUtility.SetDirty(lod);}
    }
}
