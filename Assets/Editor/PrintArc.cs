using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// Use the shop coordinate frame. X follows the street, -Z points over the sidewalk.
internal static partial class CampusCut {
    public static float Projection(float x){
        const float radius=292f,half=41.75f;
        float d=Min(half,Abs(x+15.25f));
        return Sqrt(radius*radius-d*d)-Sqrt(radius*radius-half*half);
    }
    public static void ShopCurve(MeshFilter target,Mesh source,Transform frame,string id,bool fittings){
        var xf=frame.worldToLocalMatrix*target.transform.localToWorldMatrix;
        var inv=xf.inverse;
        var points=source.vertices;var normals=source.normals;
        var colors=source.colors32;var uv=source.uv;
        var ps=new P[points.Length];
        for(int j=0;j<ps.Length;j++)ps[j]=new P{index=j,position=points[j],normal=normals[j],
            local=xf.MultiplyPoint3x4(points[j]),color=colors[j],uv=uv[j]};
        var v=new List<Vector3>();var n=new List<Vector3>();var c=new List<Color32>();var tex=new List<Vector2>();
        var slots=new List<int>[source.subMeshCount];
        var original=new Dictionary<int,int>();var bent=new Dictionary<int,int>();
        int Store(P p,bool upper){
            var cache=upper?bent:original;
            if(p.index>=0 && cache.TryGetValue(p.index,out int k))return k;
            var q=p.local;
            if(upper){
                float strength=1-Clamp01((q.z-1.02f)/2.95f);
                float rise=Projection(q.x);
                float slope=(Projection(q.x+.04f)-Projection(q.x-.04f))/.08f;
                p.position-=inv.MultiplyVector(Vector3.forward*(strength*rise));
                // Inverse transpose of the curved wall's local displacement.
                var normal=xf.MultiplyVector(p.normal);
                if(q.z>1.02f&&q.z<3.97f)normal.z/=1+rise/2.95f;
                normal.x+=slope*strength*normal.z;
                p.normal=inv.MultiplyVector(normal).normalized;
            }
            int index=v.Count;
            if(p.index>=0)cache.Add(p.index,index);
            v.Add(p.position);n.Add(p.normal);c.Add(p.color);tex.Add(p.uv);
            return index;
        }
        // Cut long cornice and roof triangles into short chords. Retain the existing UVs.
        List<P> Split(List<P> poly,int axis,float limit,out List<P> far){
            var near=new List<P>(5);far=new List<P>(5);
            var last=poly[poly.Count-1];float a=last.local[axis]-limit;
            foreach(var p in poly){
                float b=p.local[axis]-limit;
                if(a*b<0){
                    var mid=P.Lerp(last,p,a/(a-b));near.Add(mid);far.Add(mid);
                }
                if(b<=0)near.Add(p);
                if(b>=0)far.Add(p);
                last=p;a=b;
            }
            return near;
        }
        for(int slot=0;slot<slots.Length;slot++){
            var src=source.GetTriangles(slot);var tri=slots[slot]=new List<int>(src.Length);
            void Emit(List<P> poly,bool upper){
                for(int j=2;j<poly.Count;j++){
                    tri.Add(Store(poly[0],upper));tri.Add(Store(poly[j-1],upper));tri.Add(Store(poly[j],upper));
                }
            }
            for(int j=0;j<src.Length;j+=3){
                var a=ps[src[j]];var b=ps[src[j+1]];var d=ps[src[j+2]];
                var bounds=new Bounds(a.local,Vector3.zero);bounds.Encapsulate(b.local);bounds.Encapsulate(d.local);
                var lo=bounds.min;var hi=bounds.max;
                // The shop fascia and lettering hang off the projecting edge. Leave all ground-floor windows in place.
                bool blade=lo.x> -3.71f && hi.x< -3.36f && lo.y>2.47f && hi.y<3.31f && hi.z<-.31f;
                bool fascia=fittings && (blade || (lo.x> -5.25f && hi.x<5.25f && lo.y>3.18f &&
                    hi.y<5.32f && lo.z<-.76f && hi.z<-.72f));
                const float y=3.944f;
                if(lo.z>=3.97f||(!fascia&&hi.y<y)||hi.x< -57||lo.x>26.5f){
                    tri.Add(Store(a,false));tri.Add(Store(b,false));tri.Add(Store(d,false));continue;
                }
                var piece=new List<P>{a,b,d};
                if(!fascia&&lo.y<y){
                    var bottom=Split(piece,1,y,out var top);Emit(bottom,false);piece=top;
                }
                float step=1.296875f;
                float x=-15.25f+step*(1+Floor((lo.x+15.25f)/step));
                while(x<hi.x-.0001f&&piece.Count>=3){
                    var first=Split(piece,0,x,out var next);
                    Emit(first,true);piece=next;x+=step;
                }
                Emit(piece,true);
            }
        }
        var m=new Mesh{name=id,indexFormat=v.Count>=65534?IndexFormat.UInt32:IndexFormat.UInt16};
        m.SetVertices(v);m.SetNormals(n);m.SetColors(c);m.SetUVs(0,tex);m.subMeshCount=slots.Length;
        for(int j=0;j<slots.Length;j++)m.SetTriangles(slots[j],j,false);
        m.RecalculateBounds();
        target.sharedMesh=GardenMesh.Persist(GardenMesh.folder+id+".asset",m);
        EditorUtility.SetDirty(target);
    }
}
