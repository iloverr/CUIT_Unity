using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Geometry is built in the local frame of the object, then saved as editable Unity meshes.
// Reusing an asset keeps its GUID and references when the garden is regenerated.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal sealed class GardenMesh {
    internal const string folder="Assets/Campus/Gardens/";
    readonly List<Vector3> vert=new List<Vector3>(), norm=new List<Vector3>();
    readonly List<Color32> col=new List<Color32>();
    readonly List<Vector2> uv=new List<Vector2>();
    readonly Dictionary<string,List<int>> sub=new Dictionary<string,List<int>>();
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static readonly Dictionary<int,Color> colors=new Dictionary<int,Color>();
    static Color Linear(int hex){
        if(!colors.TryGetValue(hex,out Color c)){
            c=((Color)new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255)).linear;
            colors.Add(hex,c);
        }
        return c;
    }
    static Vector3 Normal(Vector3 a,Vector3 b,Vector3 c){
        var n=Vector3.Cross(b-a,c-a);
        return n.sqrMagnitude>1e-20f ? n/n.magnitude : Y;
    }
    void Push(Vector3 p,Vector3 n,Color c,Vector2 tc){
        vert.Add(p);norm.Add(n);col.Add(c);uv.Add(tc);
    }
    void Indices(string key,bool quad) {
        int k=vert.Count;
        if(!sub.TryGetValue(key,out var list)){list=new List<int>();sub.Add(key,list);}
        list.Add(k);list.Add(k+1);list.Add(k+2);
        if(quad){list.Add(k);list.Add(k+2);list.Add(k+3);}
    }
    public void Triangle(string key,int tint,Vector3 a,Vector3 b,Vector3 c,float light=1){
        var n=Normal(a,b,c);
        var color=Linear(tint)*light;
        Indices(key,false);
        Push(a,n,color,Vector2.zero);Push(b,n,color,Vector2.right);Push(c,n,color,Vector2.up);
    }
    public void Quad(string key,int tint,Vector3 a,Vector3 b,Vector3 c,Vector3 d,float light=1,float upper=1){
        var n=Normal(a,b,c);
        var color=Linear(tint)*light;
        Indices(key,true);
        Push(a,n,color,Vector2.zero);Push(b,n,color,Vector2.right);
        Push(c,n,color*upper,Vector2.one);Push(d,n,color*upper,Vector2.up);
    }
    // A laid stone has a narrow arris on each exposed edge, plus returns into the
    // shadow joint. The four corners lie on the face plane, ordered around it.
    public void Stone(string key,int tint,Vector3 a,Vector3 b,Vector3 c,Vector3 d,
                      Vector3 outwards,float depth,float cut,float light){
        Vector3 Inset(Vector3 p,Vector3 next,Vector3 last)=>
            p+((next-p).normalized+(last-p).normalized)*cut;
        var p=Inset(a,b,d);var q=Inset(b,c,a);
        var r=Inset(c,d,b);var s=Inset(d,a,c);
        Quad(key,tint,p,q,r,s,light);
        void Return(Vector3 u,Vector3 v,Vector3 i,Vector3 j){
            var lo=u-outwards*cut;var hi=v-outwards*cut;
            Quad(key,tint,i,j,hi,lo,light*.963f);
            Quad(key,tint,lo,hi,v-outwards*depth,u-outwards*depth,light*.623f);
        }
        Return(a,b,p,q);Return(b,c,q,r);Return(c,d,r,s);Return(d,a,s,p);
    }
    // Smooth patches for curved detailing. Share all interior points and sample the
    // mathematical surface on either side of the seam to keep the normals continuous.
    public void Surface(string key,int tint,int nx,int ny,Func<float,float,Vector3> at,float brightness=1) {
        var color=Linear(tint)*brightness;
        if(!sub.TryGetValue(key,out var idx)){idx=new List<int>();sub.Add(key,idx);}
        for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++){
            float s=i/(float)nx,t=j/(float)ny;
            var p=at(s,t);
            var du=(at(s+.003f,t)-at(s-.003f,t))*166.6667f;
            var dv=(at(s,Min(1,t+.003f))-at(s,Max(0,t-.003f)))*166.6667f;
            var normal=Vector3.Cross(du.normalized,dv.normalized).normalized;
            if(normal.sqrMagnitude<.5f)normal=Y;
            int k=vert.Count,m=k+nx+1;
            Push(p,normal,color,new Vector2(s,t));
            if(i==nx || j==ny)continue;
            idx.Add(k);idx.Add(k+1);idx.Add(m+1);
            idx.Add(k);idx.Add(m+1);idx.Add(m);
        }
    }
    // An upright light occupies one quarter of the facade atlas. Its horizontal
    // axis follows the lower edge even on an oblique wall or a clipped gable.
    public void Pane(int tint, Vector3 a,Vector3 b,Vector3 c,Vector3 d, int bay=0,float lights=1){
        Indices("pane",true);
        Color shade=Linear(tint);
        float u=bay*.25f,v=u+lights*.25f;
        var normal=Normal(a,b,c);
        Push(a,normal,shade,new Vector2(u,0));Push(b,normal,shade,new Vector2(v,0));
        Push(c,normal,shade,new Vector2(v,1));Push(d,normal,shade,new Vector2(u,1));
    }
    // The uv is expressed in structural bays. Keep it continuous across each
    // transverse joint, including the panels truncated by the splayed door opening.
    public void RoofRibbon(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float span,int tint){
        Indices("skylight",true);
        var color=Linear(tint);
        void AddPanelPoint(Vector3 p){
            float pitch=55.18f/span*Pow(Clamp01(1+p.x/span),1.48f);
            var normal=new Vector3(pitch,1,0).normalized;
            Push(p,normal,color,new Vector2((Abs(p.z)-2.28f)/1.545f,80*(1+p.x/span)));
        }
        AddPanelPoint(a);AddPanelPoint(b);AddPanelPoint(c);AddPanelPoint(d);
    }
    // Smooth normals across the folds, retaining creases in the outer silhouette.
    public void Drape(Func<float,float,Vector3> point, int tint, float u0,float u1,int count,float upper,float lower,bool trim=false){
        var main=Linear(tint);
        var thread=Color.Lerp(main,new Color(.32f,.34f,.38f),.48f);
        int baseVertex=vert.Count;
        if(!sub.TryGetValue("cotton",out var idx)){idx=new List<int>();sub.Add("cotton",idx);}
        for(int i=0;i<=count;i++){
            float x=Lerp(u0,u1,i/(float)count);
            for(int j=0;j<2;j++){
                float y=j==0?upper:lower;
                var p=point(x,y);
                var dx=point(x+.023f,y)-point(x-.023f,y);
                var dy=point(x,y+.046f)-point(x,y-.046f);
                var n=Vector3.Cross(dx,dy).normalized;
                float variation=.933f+.061f*Sin(x*19+y*2)+.055f*y;
                var color=trim&&j==1 ? thread : main;
                Push(p,n,color*variation,new Vector2(x+.5f,y));
            }
            if(i>=count)continue;
            int a=baseVertex+i*2;
            idx.Add(a);idx.Add(a+2);idx.Add(a+3);idx.Add(a);idx.Add(a+3);idx.Add(a+1);
        }
    }
    public void Box(string key,int tint,Vector3 center,Vector3 size,float light=1) =>
        Oriented(key,tint,center,X*(size.x*.5f),Y*(size.y*.5f),Z*(size.z*.5f),light);
    public void Oriented(string key,int tint,Vector3 o,Vector3 x,Vector3 y,Vector3 z,float light=1){
        if(Vector3.Dot(Vector3.Cross(x,y),z)<0)z=-z;
        for(int side=-1;side<=1;side+=2) {
            var p=o+z*side;var u=x*side;
            Quad(key,tint,p-u-y,p+u-y,p+u+y,p-u+y,light*.91f,1.08f);
            p=o+x*side;u=-z*side;
            Quad(key,tint,p-u-y,p+u-y,p+u+y,p-u+y,light*.92f,1.07f);
            p=o+y*side;u=x*side;
            Quad(key,tint,p-u+z,p+u+z,p+u-z,p-u-z,light*(side>0?1:.72f));
        }
    }
    public void Beam(string key,int tint,Vector3 a,Vector3 b,float width,float depth){
        var h=(b-a)*.5f;
        var u=Vector3.Cross(h,Abs(h.normalized.y)<.99f?Y:Z).normalized;
        Oriented(key,tint,(a+b)*.5f,u*(width*.5f),h,Vector3.Cross(u,h).normalized*(depth*.5f));
    }
    public void Stem(string key,int tint,Vector3 a,Vector3 b,float r,float end,int steps=8,bool caps=false,float light=1){
        var f=(b-a).normalized;
        var u=Vector3.Cross(f,Abs(f.y)<.91f?Y:Z).normalized;
        var v=Vector3.Cross(f,u);
        float span=Vector3.Distance(a,b);
        Vector3 Last(float t)=> u*Cos(t)+v*Sin(t);
        var prev=u;
        var lower=Linear(tint)*light;
        var upper=lower*1.09f;
        for(int j=0;j<steps;j++){
            var dir=Last(2*PI*(j+1)/steps);
            Vector3 p=a+prev*r,q=a+dir*r,s=b+dir*end,t=b+prev*end;
            Indices(key,true);
            float x=j/(float)steps,x2=(j+1)/(float)steps;
            Push(p,prev,lower,new Vector2(x,0));Push(q,dir,lower,new Vector2(x2,0));
            Push(s,dir,upper,new Vector2(x2,span*.61f)); Push(t,prev,upper,new Vector2(x,span*.61f));
            if(caps){Triangle(key,tint,b,t,s,light);Triangle(key,tint,a,q,p,light);}
            prev=dir;
        }
    }
    // A tapered blade has a darker base, a bend below the midpoint and a light tip.
    public void Blade(Vector3 root,Vector3 midpoint,Vector3 tip,Vector3 width,int tint,float light,string material="lawnSprigs"){ 
        var color=Linear(tint)*light;
        var n=(Y+(tip-root).normalized*.42f+width.normalized*.243f).normalized;
        Indices(material,true);
        int j=vert.Count;
        Push(root-width,n,color*.472f,new Vector2(0,0));
        Push(root+width,n,color*.472f,new Vector2(1,0));
        Push(midpoint+width*.763f,n,color*.971f,new Vector2(.881f,.53f));
        Push(midpoint-width*.763f,n,color*.971f,new Vector2(.119f,.53f));
        Push(tip,n,color*1.46f,new Vector2(.5f,1));
        var list=sub[material];
        list.Add(j+3);list.Add(j+2);list.Add(j+4);
    }
    // A single cutout spray uses an atlas cell. Soft normals follow the crown, not the card.
    public void Spray(Vector3 center,Vector3 u,Vector3 v,Vector3 normal,int tint,int cell,float gain=1,string key="leaves"){
        Vector2 lo=new Vector2(.003f+.25f*(cell%4),cell>=4?.006f:.506f);
        var c=Linear(tint)*gain;
        Indices(key,true);
        Vector3 a=u.normalized*.33f,b=v.normalized*.38f;
        Push(center-u-v,(normal-a-b).normalized,c*.74f,lo);
        Push(center+u-v,(normal+a-b).normalized,c*.74f,lo+new Vector2(.244f,0));
        Push(center+u+v,(normal+a+b).normalized,c*1.18f,lo+new Vector2(.244f,.488f));
        Push(center-u+v,(normal-a+b).normalized,c*1.18f,lo+new Vector2(0,.488f));
    }
    public static T Persist<T>(string path,T result) where T:UnityEngine.Object {
        var old=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!old){ AssetDatabase.CreateAsset(result,path); return result; }
        EditorUtility.CopySerialized(result,old);
        UnityEngine.Object.DestroyImmediate(result);EditorUtility.SetDirty(old);
        return old;
    }
    public Mesh Save(string id){
        var m=new Mesh { name=id,indexFormat=vert.Count>65534?IndexFormat.UInt32:IndexFormat.UInt16 };
        m.SetVertices(vert);m.SetNormals(norm);m.SetColors(col);m.SetUVs(0,uv);
        m.subMeshCount=sub.Count;
        int j=0;foreach(var list in sub.Values)m.SetTriangles(list,j++,false);
        m.RecalculateBounds();
        return Persist(folder+id+".asset",m);
    }
    // Store survey-built work relative to an existing scene anchor.
    public Mesh SaveRelativeTo(string id,Matrix4x4 local){
        for(int i=0;i<vert.Count;i++){
            vert[i]=local.MultiplyPoint3x4(vert[i]);
            norm[i]=local.MultiplyVector(norm[i]).normalized;
        }
        return Save(id);
    }
    public static Material Mat(string key){
        var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/Campus/Materials/"+key+".mat");
        if(!mat)throw new Exception("Garden material missing "+key);
        return mat;
    }
    public static MeshRenderer Place(Transform t,Mesh mesh,Material[] mats,bool shadows=true){
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterials=mats;
        r.shadowCastingMode=shadows?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
        r.lightProbeUsage=LightProbeUsage.Off;
        r.reflectionProbeUsage=ReflectionProbeUsage.Off;
        return r;
    }
    public (Mesh,Material[]) Asset(string id)=>(Save(id),sub.Keys.Select(Mat).ToArray());
    public MeshRenderer Place(Transform t,string id,bool shadows=true){
        var asset=Asset(id);
        return Place(t,asset.Item1,asset.Item2,shadows);
    }
}
