using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {
    // Positions in these edits refer to the same east/south survey as Locations.json.
    // A revision always starts from the unmodified source. Preserve the anchor,
    // UVs, exact lane positions, material slots and any previously assigned family.
    sealed class SurveyRepairs {
        public readonly Transform campus,site;
        public readonly Data data;
        public readonly List<CampusWalk.Patch> patches=new List<CampusWalk.Patch>();
        public SurveyRepairs(Transform root,Transform group,Data src){
            campus=root;site=group;data=src;
        }
        public void Rect(float x0,float z0,float x1,float z1,int mm=CampusWalk.Closed){
            patches.Add(new CampusWalk.Patch{
                center=At((x0+x1)*.5f,(z0+z1)*.5f),
                halfSize=new Vector2(Abs(x0-x1),Abs(z0-z1))*(Scale*.5f),
                mm=mm,overwrite=true
            });
        }
        public void Strip(Vector2 a,Vector2 b,float radius,int mm=CampusWalk.Closed,float extend=.09f){
            var d=b-a;var c=(a+b)*.5f;
            patches.Add(new CampusWalk.Patch{
                center=At(c.x,c.y),heading=Atan2(d.y,d.x)*Rad2Deg,
                halfSize=new Vector2(d.magnitude*.5f+extend,radius)*Scale,mm=mm,overwrite=true
            });
        }
        public void Disc(float x,float z,float radius,int mm=CampusWalk.Closed){
            patches.Add(new CampusWalk.Patch{center=At(x,z),halfSize=Vector2.one*radius*Scale,round=true,mm=mm,overwrite=true});
        }
        public Mesh Source(int index)=>Read<Mesh>("Meshes/"+data.rows[index].id+".asset");
        public MeshFilter Node(int index)=>Original(campus,data.rows[index]);
        public string Id(int index)=>data.rows[index].id+"_revised";
        public void Change(int id,Func<int,Vector3,uint,bool> keep,Func<Vector3,Vector3> shift=null,
                           Func<Vector3,Vector3,Vector3> normals=null) {
            var node=Node(id);
            Mesh src=Source(id);
            var v=src.vertices;var n=src.normals;var uv=src.uv;var col=src.colors32;
            var origin=node.transform.position;
            Vector3 Survey(Vector3 p){
                var d=(p+origin)/Scale;return V(d.x+727,d.y,561-d.z);
            }
            var ps=Array.ConvertAll(v,Survey);
            var inside=new List<int>();
            var lookup=Enumerable.Repeat(-1,v.Length).ToArray();
            var slots=new int[src.subMeshCount][];
            for(int j=0;j<src.subMeshCount;j++){
                var tri=src.GetTriangles(j);
                var target=new List<int>();
                for(int k=0;k<tri.Length;k+=3){
                    int t=tri[k];var c=col[t];
                    uint tint=(uint)c.r+((uint)c.g<<8)+((uint)c.b<<16);
                    var mid=(ps[t]+ps[tri[k+1]]+ps[tri[k+2]])/3;
                    if(!keep(j,mid,tint))continue;
                    for(int i=0;i<3;i++){
                        int old=tri[k+i];
                        if(lookup[old]<0){lookup[old]=inside.Count;inside.Add(old);}
                        target.Add(lookup[old]);
                    }
                }
                slots[j]=target.ToArray();
            }
            var dst=new Mesh{name=Id(id),indexFormat=inside.Count>=65534?IndexFormat.UInt32:IndexFormat.UInt16};
            Vector3 Moved(int k){
                if(shift==null)return v[k];
                var d=shift(ps[k])-ps[k];
                return v[k]+V(d.x,d.y,-d.z)*Scale;
            }
            dst.SetVertices(inside.Select(Moved).ToList());
            dst.SetNormals(inside.Select(k=>normals!=null?normals(ps[k],n[k]):n[k]).ToList());
            dst.SetUVs(0,inside.Select(k=>uv[k]).ToList());dst.SetColors(inside.Select(k=>col[k]).ToList());
            dst.subMeshCount=slots.Length;
            for(int j=0;j<slots.Length;j++)dst.SetTriangles(slots[j],j,false);
            dst.RecalculateBounds();
            node.sharedMesh=GardenMesh.Persist(GardenMesh.folder+dst.name+".asset",dst);
            EditorUtility.SetDirty(node);
        }
        public void Cut(int id,Transform frame,params Bounds[] boxes){
            var target=Node(id);
            Mesh src=id==105?Read<Mesh>("Gardens/Site_003_approach.asset"):Source(id);
            CampusCut.Carve(target,src,frame,Id(id),boxes);
        }
        public void ShortenGallery(){
            // Station 41 is the last complete double pier before the diagonal
            // path leading towards the library. Remove all seven following bays.
            const float x=895.729318f,z=574.28116f;
            var tip=LocalFrame("艺术长廊 · 南端收口",site,x,z,24.183f);
            // The path grows along local -Z.
            Cut(3,tip,BoxLimits(-12,-1,-40,12,8,-.394f));
            var g=new GardenMesh();
            var along=new Vector2(-.409662f,.912237f);
            var across=new Vector2(.912237f,.409662f);
            var p=new Vector2(x,z);
            for(int j=1;j<=7;j++){
                float theta=.422917f+.025298f*j;
                var q=new Vector2(737+174*Cos(theta),503+174*Sin(theta));
                var v=new Vector2(Cos(theta),Sin(theta));
                Strip(q-v*4.43f,q+v*4.43f,2.38f,-9);
            }
            foreach(float side in new[]{-1f,1f}){
                float w=side*2.64f;
                g.Box("granite",0xdbd1b9,V(w,4.966f,-.396f),V(.57f,.446f,.093f));
                g.Box("renderCoat",0xf4eee2,V(w,5.252f,-.405f),V(.645f,.148f,.124f));
                g.Box("granite",0xe6dece,V(w,5.834f,-.41f),V(.62f,.208f,.14f));
                g.Box("granite",0xada6a0,V(w,.261f,-.403f),V(.745f,.182f,.069f));
                var o=p+across*w;
                Disc(o.x,o.y,.514f);
            }
            // Low dressed-stone return at the open end and a tread onto the
            // crossing walk. The walkway is restored in the former blocked cells.
            g.Box("granite",0xb8b3a5,V(0,.098f,-.412f),V(8,.158f,.082f));
            for(int i=0;i<10;i++){
                var o=V((i-4.5f)*.795f,.09f,-.668f);
                g.Stone("granite",0xc1bcb0,o-X*.396f+Z*.218f,o+X*.396f+Z*.218f,
                    o+X*.396f-Z*.218f,o-X*.396f-Z*.218f,Y,.095f,.007f,1);
            }
            Strip(p-across*4+along*.651f,p+across*4+along*.651f,.24f,90);
            // A short, flush approach only as far as the near edge of the path.
            float Stop(float u){
                var q=p+across*u;
                float slope=34f/42f;
                return (572+slope*(q.x-880)-q.y-3.145f)/(along.y-slope*along.x);
            }
            for(int j=0;j<10;j++)for(int i=0;i<8;i++){
                float lo=(i-4)*.682f+.003f,hi=lo+.676f;
                Vector3 AtEnd(float offset,float f)=>V(offset,.04f,-Lerp(.89f,Stop(offset),f));
                float a=j*.1f+.00071f,b=j*.1f+.09929f;
                g.Stone("slab",0xc6bdab,AtEnd(lo,a),AtEnd(hi,a),AtEnd(hi,b),AtEnd(lo,b),Y,.063f,.003f,.952f+.036f*Sin(1.33f*i+4*j));
            }
            Strip(p+along*.92f,p+along*Stop(0),2.724f,40);
            Strip(new Vector2(883.4f,574.75f),new Vector2(909,595.47f),2.42f,37);
            Disc(882.58499f,584.8169f,.527f);
            g.Place(tip,"Arcade_End");
        }
    }
}
