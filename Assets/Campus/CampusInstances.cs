using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.IO;

[ExecuteAlways]
public sealed class CampusInstances : MonoBehaviour {
    public Mesh prototype;
    [Tooltip("Optional single-face LOD for distant stone and clay paving.")] public Mesh distantTop;
    [Tooltip("Optional detailed leaf or seedhead retaining the original surveyed placement.")] public Mesh botanicalShape;
    public Material surface;
    public TextAsset layout;
    [Tooltip("Optional packed exclusion flags for the planted banks, one bit per surveyed instance.")]
    public TextAsset bankExclusions;
    public float range;
    [Tooltip("Kerb-height stone with the original bevel retained.")] public Mesh raisedStone;
    public bool fitGymPaving, southLane, avenueJoins;
    public int laneTiles {get; private set;}
    public int mosaicTiles {get; private set;}
    public int count;
    public int closeCount {get;private set;}
    public int distantCount {get;private set;}
    public Rect[] plantedAreas=System.Array.Empty<Rect>();
    public Rect[] resurfaced=System.Array.Empty<Rect>();
    public int hiddenCount { get;private set; }
    bool Covered(Vector3 center){
        if(avenueJoins && center.z < -126 && center.x > 170){
            float x=727+center.x/CampusViews.Scale,z=561-center.z/CampusViews.Scale;
            if(z>702.375f&&z<721.25f && ((x>918.54f&&x<931.84f)||(x>1021.15f&&x<1036.49f)))return true;
        }
        if(resurfaced!=null && resurfaced.Length>0 && center.x<-145 && center.z<-68){
            var point=new Vector2(center.x,center.z);
            foreach(var box in resurfaced)if(box.Contains(point))return true;
        }
        if(plantedAreas==null||plantedAreas.Length==0 || center.z > -130 || center.x < -140) return false;
        var p=new Vector2(center.x,center.z);
        foreach(var rect in plantedAreas)if(rect.Contains(p))return true;
        return false;
    }
    sealed class Batch {
        public Matrix4x4[] transforms;
        public Vector4[] colors;
        public MaterialPropertyBlock properties;
        public Bounds bounds;
    }
    readonly List<Batch> batches=new List<Batch>();
    Matrix4x4 previous;
    readonly Plane[] planes=new Plane[6];
    void OnEnable() { Camera.onPreCull += Draw; }
    void OnDisable() { Camera.onPreCull -= Draw; batches.Clear(); }
    void OnValidate() { batches.Clear(); }
    // Keep the measured boundary slabs. Split the interior of the canteen
    // square into individual ceramic units on the same construction grid.
    sealed class SquareTiles {
        public readonly List<Matrix4x4> matrices=new();
        public readonly List<Vector4> tints=new();
        public void Lay(Matrix4x4 m,int x,int z,float shade){
            float dx=m.m00+.00718f,dz=m.m22+.00718f;
            m.m00=dx/3-.0038f;m.m22=dz/3-.0038f;
            float left=m.m03,front=m.m23;
            for(int u=-1;u<=1;u++)for(int v=-1;v<=1;v++){
                int col=x*3+u+1,row=z*3+v+1;
                bool band=(col%24)<3||(row%24)<3;
                bool path=row>=113&&row<120;
                var c=path?new Vector4(.188f,.194f,.196f,1):
                      band?new Vector4(.199f,.327f,.436f,1):new Vector4(.667f,.625f,.529f,1);
                float fine=shade*(.94f+((col*47+row*13+col*row*11)&31)*.0036f);
                m.m03=left+u*dx/3;m.m23=front-v*dz/3;
                matrices.Add(m);tints.Add(new Vector4(c.x*fine,c.y*fine,c.z*fine,1));
            }
        }
        public void Emit(List<Batch> output){
            for(int start=0;start<matrices.Count;start+=500){
                int len=Mathf.Min(matrices.Count-start,500);
                var b=new Batch { transforms=new Matrix4x4[len],colors=new Vector4[len],properties=new MaterialPropertyBlock() };
                matrices.CopyTo(start,b.transforms,0,len);tints.CopyTo(start,b.colors,0,len);
                var bounds=new Bounds(b.transforms[0].GetColumn(3),Vector3.zero);
                for(int k=1;k<len;k++)bounds.Encapsulate((Vector3)b.transforms[k].GetColumn(3));
                bounds.Expand(1.2f);b.bounds=bounds;
                b.properties.SetVectorArray("_BatchColor",b.colors);output.Add(b);
            }
        }
    }
    public int Prepare() {
        if (!layout || !prototype || !surface) return 0;
        if (batches.Count!=0 && previous==transform.localToWorldMatrix) return count;
        previous=transform.localToWorldMatrix;
        batches.Clear();
        count=hiddenCount=0;
        bool tactile=surface.name=="tactile_GPU";
        bool ceramic=surface.name=="bricktile_GPU";
        bool undergrowth=prototype.name is "Site_289" or "Site_290" or "Site_293" or "Site_295";
        var square=surface.name=="slab_GPU"&&fitGymPaving?new SquareTiles():null;
        mosaicTiles=laneTiles=0;
        var omit=bankExclusions?bankExclusions.bytes:null;
        int ordinal=0;
        using(var r=new BinaryReader(new MemoryStream(layout.bytes))) {
            int groups=r.ReadInt32();
            for(int g=0;g<groups;g++) {
                int left=r.ReadInt32();
                while(left>0) {
                    int n=Mathf.Min(left,500);
                    var b=new Batch {transforms=new Matrix4x4[n],colors=new Vector4[n],properties=new MaterialPropertyBlock()};
                    int kept=0;
                    for(int i=0;i<n;i++) {
                        var m=Matrix4x4.identity;
                        for(int j=0;j<3;j++)
                            for(int k=0;k<4;k++)
                                m[j,k]=r.ReadSingle()*((j==2)^(k==2)?-1:1);
                        var c=new Vector4(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                        int entry=ordinal++;
                        if(omit!=null&&(omit[entry>>3]&(1<<(entry&7)))!=0){hiddenCount++;continue;}
                        if((southLane||undergrowth) && SouthWalk.Replaces(m.GetColumn(3),undergrowth?.21f:0)){hiddenCount++;continue;}
                        m=previous*m;
                        if(fitGymPaving){
                            GymSouthRoad.FitPaver(ref m);
                            // Top is at prototype y=0. Extend the lower faces to the bedding.
                            m.m13+=.073f;m.m11+=.073f;
                        }
                        else if(tactile)m.m13+=.073f;
                        var center=m.MultiplyPoint3x4(prototype.bounds.center);
                        if(undergrowth){
                            float east=727f+center.x/CampusViews.Scale,south=561f-center.z/CampusViews.Scale;
                            if((east>474.15f && east<519.45f && south>799.35f && south<807.8f) ||
                               (east>314.6f && east<362 && south>555.15f && south<(east<340?639:598.5f))){
                                hiddenCount++;continue;
                            }
                            if(east>682.3f && east<920.8f && south>622 && south<649 &&
                               Mathf.Abs(south-CampusWalk.LibraryRoadZ(east))<3.02f){
                                hiddenCount++;continue;
                            }
                            if(east>623.52f && east<674.2f && south>367.2f && south<394.06f){
                                hiddenCount++;continue;
                            }
                        }
                        if(Covered(center)){hiddenCount++; continue;}
                        if(square!=null&&Mathf.Abs(m.m00-.502745f)<.0002f&&Mathf.Abs(m.m22-.502745f)<.0002f){
                            const float unit=CampusViews.Scale;
                            int col=Mathf.RoundToInt((m.m03/unit+727-797.468f)/.568f);
                            int row=Mathf.RoundToInt((561-m.m23/unit-705.732f)/.568f);
                            if(col>=19 && col<=97 && row>=0 && row<63){
                                square.Lay(m,col,row,Mathf.Clamp(.64f+.55f*c.x,.909f,1.057f));
                                continue;
                            }
                        }
                        if(ceramic){
                            float pitch=(m.m00+.00628f);
                            int col=Mathf.FloorToInt(Mathf.Abs(m.m03)/pitch+.036f);
                            int row=Mathf.FloorToInt(Mathf.Abs(m.m23)/pitch+.036f);
                            if(col%9<2&&row%9<2)c=new Vector4(c.x*.35f,c.y*.548f,c.z*.843f,1);
                        }
                        b.transforms[kept]=m;
                        b.colors[kept]=c;
                        if(kept++==0)b.bounds=new Bounds(center,Vector3.zero);
                        else b.bounds.Encapsulate(center);
                    }
                    count+=n;left-=n;
                    if(kept==0)continue;
                    if(kept!=n){System.Array.Resize(ref b.transforms,kept);System.Array.Resize(ref b.colors,kept);}
                    b.bounds.Expand(4*transform.lossyScale.magnitude);
                    b.properties.SetVectorArray("_BatchColor",b.colors);
                    batches.Add(b);
                }
            }
            if(square!=null){
                square.Emit(batches);mosaicTiles=square.matrices.Count;
            }
            if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException(layout.name);
        }
        return count;
    }
    void Draw(Camera cam) {
        if(!cam || cam.cameraType==CameraType.Reflection || cam.cameraType==CameraType.Preview || (cam.cullingMask & (1<<gameObject.layer))==0 || Prepare()==0)return;
        GeometryUtility.CalculateFrustumPlanes(cam,planes);
        var rp=new RenderParams(surface) { camera=cam, layer=gameObject.layer, shadowCastingMode=ShadowCastingMode.Off, receiveShadows=true, lightProbeUsage=LightProbeUsage.Off };
        // A seven-millimetre bevel needs the 3D prototype within reach of a single
        // pixel. Farther away retain the actual joints, footprint, normals and tint.
        var cameraPosition=cam.transform.position;
        float focal=.5f*cam.pixelHeight*Mathf.Abs(cam.projectionMatrix.m11);
        float threshold=cam.orthographic?(focal*.007f>.34f?float.PositiveInfinity:0):Mathf.Clamp(focal*.035f,32,112);
        float maxRange=distantTop && range>0 ? Mathf.Max(range,316) : range;
        closeCount=distantCount=0;
        foreach(var b in batches) {
            float sq=b.bounds.SqrDistance(cameraPosition);
            if(maxRange>0 && sq>maxRange*maxRange)continue;
            if(!GeometryUtility.TestPlanesAABB(planes,b.bounds))continue;
            rp.matProps=b.properties;
            rp.worldBounds=b.bounds;
            bool compact=distantTop && sq>threshold*threshold;
            if(compact)distantCount+=b.transforms.Length;
            else closeCount+=b.transforms.Length;
            Mesh mesh=compact?distantTop:raisedStone?raisedStone:botanicalShape?botanicalShape:prototype;
            Graphics.RenderMeshInstanced(rp,mesh,0,b.transforms,b.transforms.Length);
        }
    }
}
