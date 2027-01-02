using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Single-channel planting survey. Build only the clumps visible beside the
// camera, without storing a second campus-wide list of transform matrices.
[ExecuteAlways,DisallowMultipleComponent]
public sealed class CampusSward : MonoBehaviour {
    public Mesh patch;
    public Material blades;
    public Texture2D distribution;
    public int lastCount {get;private set;}
    public const float Step=CampusViews.Scale*.5f;
    public const float Far=15.5f;
    const int Limit=500;
    readonly Matrix4x4[] placements=new Matrix4x4[Limit];
    readonly Vector4[] colors=new Vector4[Limit];
    readonly Plane[] planes=new Plane[6];
    MaterialPropertyBlock props;
    void OnEnable(){Camera.onPreCull+=Draw;}
    void OnDisable(){Camera.onPreCull-=Draw;}
    void Draw(Camera cam){
        if(!cam||cam.cameraType==CameraType.Reflection||cam.cameraType==CameraType.Preview)return;
        lastCount=0;
        if(!distribution||!patch||!blades||(cam.cullingMask & (1<<gameObject.layer))==0)return;
        var world=transform.localToWorldMatrix;
        var eye=transform.InverseTransformPoint(cam.transform.position);
        if(Abs(eye.y)>Far || (cam.orthographic && cam.orthographicSize>35))return;
        var field=distribution.GetRawTextureData<byte>();
        int width=distribution.width,depth=distribution.height;
        int first=Max(0,FloorToInt((eye.x-Far)/Step)),end=Min(width,CeilToInt((eye.x+Far)/Step));
        int low=Max(0,FloorToInt((-eye.z-Far)/Step)),high=Min(depth,CeilToInt((-eye.z+Far)/Step));
        if(first>=end||low>=high)return;
        GeometryUtility.CalculateFrustumPlanes(cam,planes);
        if(props==null)props=new MaterialPropertyBlock();
        var rp=new RenderParams(blades){camera=cam,layer=gameObject.layer,receiveShadows=true,
            lightProbeUsage=LightProbeUsage.Off,shadowCastingMode=ShadowCastingMode.Off,
            worldBounds=new Bounds(cam.transform.position,Vector3.one*((Far+1)*2*Max(transform.lossyScale.x,transform.lossyScale.z))),
            matProps=props};
        int count=0;
        void Submit(){
            props.SetVectorArray("_BatchColor",colors);
            Graphics.RenderMeshInstanced(rp,patch,0,placements,count);
            lastCount+=count;count=0;
        }
        for(int row=low;row<high;row++)for(int col=first;col<end;col++){
            int seed=field[row*width+col];
            if(seed==0)continue;
            var p=new Vector3(col*Step,0,-row*Step);
            if((eye-p).sqrMagnitude>Far*Far)continue;
            var center=world.MultiplyPoint3x4(p);
            if(SouthWalk.OnConcrete(center))continue;
            bool visible=true;
            for(int j=0;j<6;j++)if(planes[j].GetDistanceToPoint(center)<-.485f){visible=false;break;}
            if(!visible)continue;
            float tint=.79f+(seed*37%19)*.022f;
            float size=.874f+(seed*29%13)*.019f;
            float height=.67f+(seed*37%11)*.048f;
            float t=seed*2.39996323f,c=Cos(t)*size,s=Sin(t)*size;
            var m=Matrix4x4.identity;
            m.m00=c;m.m02=s;m.m11=height;m.m20=-s;m.m22=c;
            m.m03=p.x;m.m23=p.z;
            placements[count]=world*m;
            colors[count]=new Vector4(.189f+(seed%5)*.012f,.284f,.086f,1)*tint;
            if(++count==Limit)Submit();
        }
        if(count!=0)Submit();
    }
}
