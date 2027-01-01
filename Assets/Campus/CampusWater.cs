using UnityEngine;
using static UnityEngine.Mathf;
using static CampusViews;

// A single shared water plane covers the south and east banks as well as the west creek.
[ExecuteAlways,DisallowMultipleComponent,RequireComponent(typeof(MeshRenderer))]
public sealed class CampusWater : MonoBehaviour {
    [Range(.25f,1)] public float resolution=.66f;
    [Range(512,2048)] public int limit=1280;
    public int renderCount {get;private set;}
    public float lastStrength {get;private set;}
    public Transform[] swans;
    static readonly int[] wakeIds={Shader.PropertyToID("_Wake0"),Shader.PropertyToID("_Wake1"),Shader.PropertyToID("_Wake2")};
    MeshRenderer river;
    MaterialPropertyBlock block;
    bool drawing;
    readonly Plane[] planes=new Plane[6];
    readonly CampusPlanarTarget game=new CampusPlanarTarget(),editor=new CampusPlanarTarget();
    static readonly int imageId=Shader.PropertyToID("_Mirror"),strengthId=Shader.PropertyToID("_MirrorStrength");
    static Vector3 P(float x,float z)=>At(x,z,-.335f);
    readonly Vector3[] lake={
        P(552,656),P(614,666),P(683,667),P(758,672),P(810,671),P(872,657),P(931,665),P(988,671),P(1040,668),
        P(1094,660),P(1127,641),P(1130,603),P(1135,548),P(1132,437),P(1121,362),
        P(1103,306),P(1053,258),P(1016,245),P(934,242),P(893,250),P(844,274)};
    readonly Vector3[] stream={P(320,543),P(397,546),P(470,545),P(504,551),P(513,568),P(509,627),P(520,655)};

    public void Refresh(){game.frame=editor.frame=-1;}
    void OnEnable(){
        river=GetComponent<MeshRenderer>();
        block=new MaterialPropertyBlock();
    }
    void OnDisable(){
        if(river)river.SetPropertyBlock(null);
        game.Dispose();editor.Dispose();
    }
    float Distance(Vector3[] path,Vector3 eye,float halfWidth) {
        float min=1e6f;
        for(int k=1;k<path.Length;k++){
            var a=path[k-1];var b=path[k];var ab=b-a;
            var size=new Vector3(Abs(ab.x)+2*halfWidth,2,Abs(ab.z)+2*halfWidth);
            if(!GeometryUtility.TestPlanesAABB(planes,new Bounds((a+b)*.5f,size)))continue;
            var delta=eye-a;delta.y=0;
            var nearest=delta-ab*Clamp01(Vector3.Dot(delta,ab)/ab.sqrMagnitude);
            min=Min(min,nearest.sqrMagnitude);
        }
        return Sqrt(min);
    }
    void OnWillRenderObject(){
        var src=Camera.current;
        if(drawing||!river||!src||(src.cameraType!=CameraType.SceneView&&src.cameraType!=CameraType.Game))return;
        var eye=src.transform.position;
        float level=river.bounds.center.y;
        float weight=0;
        if(eye.y>level+.06f&&eye.y<138&&src.pixelHeight>2&&src.pixelWidth>2) {
            GeometryUtility.CalculateFrustumPlanes(src,planes);
            float dist=Min(Distance(lake,eye,27),Distance(stream,eye,12));
            weight=SmoothStep(1,0,InverseLerp(65,120,dist))*SmoothStep(1,0,InverseLerp(74,138,eye.y));
        }
        var target=src.cameraType==CameraType.Game?game:editor;
        if(weight>.001f){
            float ratio=Min(resolution,limit/(float)Max(src.pixelWidth,src.pixelHeight));
            target.Resize(Max(16,RoundToInt(src.pixelWidth*ratio)),Max(16,RoundToInt(src.pixelHeight*ratio)));
            drawing=true;
            try {
                if(target.Capture(src,Vector3.up*level,Vector3.up,src.cullingMask&~(1<<gameObject.layer)))
                    renderCount++;
            } finally {drawing=false;}
        }
        lastStrength=weight;
        river.GetPropertyBlock(block);
        block.SetFloat(strengthId,weight);
        for(int i=0;i<wakeIds.Length;i++){
            var bird=swans!=null&&swans.Length>i?swans[i]:null;
            var wake=Vector4.zero;
            if(bird&&bird.gameObject.activeInHierarchy)wake=new Vector4(bird.position.x,bird.position.z,bird.forward.x,bird.forward.z);
            block.SetVector(wakeIds[i],wake);
        }
        if(target.rt)block.SetTexture(imageId,target.rt);
        river.SetPropertyBlock(block);
    }
}
