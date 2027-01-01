using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

// Clip a small part of an imported shell in a chosen local frame. The source mesh
// stays on disk. All remaining faces keep their UVs, split normals and slot order.
internal static partial class CampusCut {
    struct P {
        public int index;
        public Vector3 local,position,normal;
        public Color color;
        public Vector2 uv;
        public static P Lerp(P a,P b,float f) => new P{
            index=-1,local=Vector3.Lerp(a.local,b.local,f),
            position=Vector3.Lerp(a.position,b.position,f),
            normal=Vector3.Lerp(a.normal,b.normal,f).normalized,
            color=Color.Lerp(a.color,b.color,f),uv=Vector2.Lerp(a.uv,b.uv,f)
        };
    }
    public static void Carve(MeshFilter target, Mesh src, Transform frame, string id,params Bounds[] holes){
        Partition(target,src,frame,id,false,holes);
    }
    // Revolve a symmetric section in place. Interpolate all triangle channels
    // at the two saw cuts, so the long facade bands retain their outer ends.
    public static void TurnCore(MeshFilter target,Mesh src,Transform frame,string id,float half){
        Partition(target,src,frame,id,true,new[]{new Bounds(Vector3.zero,new Vector3(half*2,66,37))});
    }
    public static void Setback(MeshFilter target, Transform frame,string id,Bounds opening,float depth){
        Partition(target,target.sharedMesh,frame,id,false,new[]{opening},depth);
    }
    // Re-use an intact adjacent ground floor bay including its original UVs,
    // grille, frame and reveals. Only the portion inside 'bay' is repeated.
    public static void RestoreBay(MeshFilter target,Mesh src,Transform frame,string id,Bounds bay,params Bounds[] holes){
        Partition(target,src,frame,id,false,holes,0,bay);
    }
    static void Partition(MeshFilter target,Mesh src,Transform frame,string id,bool turn,Bounds[] holes,float depth=0,Bounds? bay=null){
        var positions=src.vertices;
        var normals=src.normals;
        var tcs=src.uv;
        var rgba=src.colors;
        var xf=frame.worldToLocalMatrix * target.transform.localToWorldMatrix;
        var along=xf.inverse.MultiplyVector(Vector3.right*depth);
        var rotation=xf.inverse*Matrix4x4.Scale(new Vector3(-1,1,-1))*xf;
        var points=new P[positions.Length];
        var outP=new List<Vector3>();
        var outN=new List<Vector3>();
        var outC=new List<Color32>();
        var outUV=new List<Vector2>();
        var map=new int[positions.Length];
        for(int i=0;i<positions.Length;i++){
            points[i]=new P{index=i,local=xf.MultiplyPoint3x4(positions[i]),position=positions[i],
                            normal=normals[i],color=rgba[i],uv=tcs[i]};
            map[i]=-1;
        }
        int Store(P p){
            if(p.index>=0 && map[p.index]!=-1)return map[p.index];
            int next=outP.Count;
            if(p.index>=0)map[p.index]=next;
            outP.Add(p.position);outN.Add(p.normal);outC.Add(p.color);outUV.Add(p.uv);
            return next;
        }
        var surfaces=new List<int>[src.subMeshCount];
        var index=new List<int>();
        int clipped=0;
        void Emit(List<P> face,int hole){
            if(face.Count<3)return;
            if(hole>=holes.Length){
                for(int k=2;k<face.Count;k++){
                    var q=face[0];var a=face[k-1];var b=face[k];
                    if(Vector3.Cross(a.position-q.position,b.position-q.position).sqrMagnitude<1e-16f)continue;
                    index.Add(Store(q));index.Add(Store(a));index.Add(Store(b));
                }
                return;
            }
            bool copying=hole<0;
            var box=copying?bay.Value:holes[hole];
            // The full-height round posts run into the soffit. Take the heads with
            // their shafts without moving the upper roof or any roof trim.
            if(depth>0){
                Color32 tint=face[0].color;
                if(tint.r==127&&tint.g==125&&tint.b==125)box.max+=Vector3.up*1.2f;
            }
            var bounds=new Bounds(face[0].local,Vector3.zero);
            foreach(var p in face)bounds.Encapsulate(p.local);
            if(!box.Intersects(bounds)){if(!copying)Emit(face,hole+1);return;}
            clipped++;
            // Sutherland-Hodgman with the outside of each plane emitted to the next cut.
            for(int k=0;k<6&&face.Count>=3;k++){
                int axis=k/2;
                float dir=k%2==0?1:-1;
                float limit=dir>0?box.min[axis]:box.max[axis];
                float Value(P p)=>dir*(p.local[axis]-limit);
                var pass=new List<P>(6);var taken=new List<P>(6);
                var before=face[face.Count-1];
                float start=Value(before);
                foreach(P q in face){
                    float end=Value(q);
                    if((start<0)!=(end<0)){
                        P mid=P.Lerp(before,q,start/(start-end));
                        pass.Add(mid);taken.Add(mid);
                    }
                    if(end<0)pass.Add(q);else taken.Add(q);
                    before=q;start=end;
                }
                if(!copying)Emit(pass,hole+1);
                face=taken;
            }
            if(copying && face.Count>=3){
                var shift=xf.inverse.MultiplyVector(Vector3.right*box.size.x);
                for(int k=0;k<face.Count;k++){
                    var p=face[k];p.index=-1;p.position+=shift;face[k]=p;
                }
                Emit(face,holes.Length);
            }
            if(depth>0 && face.Count>=3){
                for(int k=0;k<face.Count;k++){
                    var v=face[k];
                    v.index=-1;
                    v.position+=along*Mathf.Clamp01((box.max.x-v.local.x)/(box.max.x-2.22f));
                    face[k]=v;
                }
                Emit(face,hole+1);
            }
            if(turn && face.Count>=3){
                for(int k=0;k<face.Count;k++){
                    var v=face[k];
                    v.position=rotation.MultiplyPoint3x4(v.position);
                    v.normal=rotation.MultiplyVector(v.normal);
                    face[k]=v;
                }
                Emit(face,hole+1);
            }
        }
        var tri=new List<P>(3);
        for(int slot=0;slot<src.subMeshCount;slot++){
            int[] triangles=src.GetTriangles(slot);
            index=new List<int>(triangles.Length);surfaces[slot]=index;
            for(int i=0;i<triangles.Length;i+=3){
                tri.Clear();tri.Add(points[triangles[i]]);tri.Add(points[triangles[i+1]]);tri.Add(points[triangles[i+2]]);
                Emit(tri,0);
                if(bay.HasValue)Emit(tri,-1);
            }
        }
        if(clipped==0||outP.Count<64)throw new Exception("Cut missed "+id);
        var edited=new Mesh{name=id,indexFormat=outP.Count>=65534?IndexFormat.UInt32:IndexFormat.UInt16};
        edited.SetVertices(outP);edited.SetNormals(outN);edited.SetColors(outC);edited.SetUVs(0,outUV);
        edited.subMeshCount=surfaces.Length;
        for(int j=0;j<surfaces.Length;j++)edited.SetTriangles(surfaces[j],j,false);
        edited.RecalculateBounds();
        target.sharedMesh=GardenMesh.Persist(GardenMesh.folder+id+".asset",edited);
        EditorUtility.SetDirty(target);
    }
}
