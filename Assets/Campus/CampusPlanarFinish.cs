using UnityEngine;
using static UnityEngine.Mathf;

// The foyer floor and double doors are flat and close to the player. Render their
// surroundings only in the entrance area and only if the surface is visible.
[ExecuteAlways,DisallowMultipleComponent,RequireComponent(typeof(MeshRenderer))]
public sealed class CampusPlanarFinish:MonoBehaviour{
    public bool floor;
    public int renderCount {get;private set;}
    public float strength {get;private set;}
    readonly CampusPlanarTarget game=new CampusPlanarTarget(),editor=new CampusPlanarTarget();
    static readonly int imageId=Shader.PropertyToID("_Mirror"),strengthId=Shader.PropertyToID("_MirrorStrength");
    MeshRenderer surface;
    MaterialPropertyBlock block;
    bool drawing;
    void OnEnable(){
        surface=GetComponent<MeshRenderer>();
        block=new MaterialPropertyBlock();
    }
    void OnDisable(){
        if(surface)surface.SetPropertyBlock(null);
        game.Dispose();editor.Dispose();
    }
    void OnWillRenderObject(){
        var src=Camera.current;
        if(drawing||!surface||!src||(src.cameraType!=CameraType.SceneView&&src.cameraType!=CameraType.Game))return;
        var normal=floor?transform.up:-transform.forward;
        var plane=surface.bounds.center;
        if(floor)plane.y=surface.bounds.max.y;
        var eye=src.transform.position;
        var local=transform.InverseTransformPoint(eye);
        float distance=(eye-plane).magnitude;
        float side=Vector3.Dot(eye-plane,normal);
        strength=SmoothStep(1,0,InverseLerp(floor?7:12,floor?13:19,distance))*SmoothStep(0,1,InverseLerp(.058f,.231f,side));
        // Views above and behind the opaque entrance canopy cannot see the floor.
        if(floor&&(local.y>5.1f||local.z>4.8f||Abs(local.x)>7.5f))strength=0;
        if(src.pixelHeight<16||src.pixelWidth<16)strength=0;
        var target=src.cameraType==CameraType.Game?game:editor;
        if(strength>.001f){
            float ratio=Min(floor?.47f:.61f,(floor?768:1024)/(float)Max(src.pixelWidth,src.pixelHeight));
            target.Resize(Max(16,RoundToInt(src.pixelWidth*ratio)),Max(16,RoundToInt(src.pixelHeight*ratio)));
            drawing=true;
            try {
                // Both surfaces are on TransparentFX, so neither can sample itself
                // or start a second reflection pass from the reflected camera.
                if(target.Capture(src,plane,normal,src.cullingMask&~(1<<gameObject.layer),floor?23:68))
                    renderCount++;
            } finally {drawing=false;}
        }
        surface.GetPropertyBlock(block);block.SetFloat(strengthId,strength);
        if(target.rt)block.SetTexture(imageId,target.rt);
        surface.SetPropertyBlock(block);
    }
}
