using UnityEngine;
using static UnityEngine.Mathf;

// One cached target per viewing camera. The lake and the entrance glass use
// the same oblique clipping convention, with independent size and range limits.
internal sealed class CampusPlanarTarget {
    public Camera cam;
    public RenderTexture rt;
    public Matrix4x4 lastVP;
    public int frame=-1;
    public float stamp=-1;
    public void Resize(int w,int h) {
        if(!cam){
            var go=new GameObject("Campus / Reflection camera"){hideFlags=HideFlags.HideAndDontSave};
            cam=go.AddComponent<Camera>();
            cam.enabled=false;cam.cameraType=CameraType.Reflection;
        }
        if(rt&&rt.width==w&&rt.height==h&&rt.IsCreated())return;
        if(rt) {cam.targetTexture=null;rt.Release();Drop(rt);}
        rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){
            name="Campus / Local reflection",hideFlags=HideFlags.HideAndDontSave,
            filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
        rt.Create();frame=-1;stamp=-1;
    }
    public void Dispose(){
        if(cam){cam.targetTexture=null;Drop(cam.gameObject);cam=null;}
        if(rt){rt.Release();Drop(rt);rt=null;}
    }
    static void Drop(Object o){if(Application.isPlaying)Object.Destroy(o);else Object.DestroyImmediate(o);}

    bool lastEvening;
    float lastWindowTone;
    Vector3 lastNormal,lastPlane;
    public bool Capture(Camera src,Vector3 origin,Vector3 normal,int mask,float farLimit=0){
        var vp=src.projectionMatrix*src.worldToCameraMatrix;
        bool evening=Shader.GetGlobalFloat("_CampusEvening")>.5f;
        float tone=Shader.GetGlobalFloat(CampusEvening.WindowToneId);
        if(frame>=0 && lastWindowTone==tone && lastEvening==evening && lastNormal==normal && lastPlane==origin && lastVP==vp
            && (frame==Time.frameCount||Time.realtimeSinceStartup-stamp<=.25f))return false;
        var flip=GL.invertCulling;
        try {
            cam.CopyFrom(src);cam.enabled=false;
            cam.cameraType=CameraType.Reflection;
            cam.targetTexture=rt;
            cam.allowHDR=false;cam.allowMSAA=false;
            cam.stereoTargetEye=StereoTargetEyeMask.None;
            cam.cullingMask=mask;
            if(farLimit>0)cam.farClipPlane=Min(cam.farClipPlane,farLimit);
            var mirror=Matrix4x4.identity;
            float height=Vector3.Dot(origin,normal);
            for(int row=0;row<3;row++){
                for(int col=0;col<3;col++)mirror[row,col]-=2*normal[row]*normal[col];
                mirror[row,3]=2*normal[row]*height;
            }
            var t=src.transform;
            cam.transform.SetPositionAndRotation(mirror.MultiplyPoint3x4(t.position),
                Quaternion.LookRotation(mirror.MultiplyVector(t.forward),mirror.MultiplyVector(t.up)));
            var view=src.worldToCameraMatrix*mirror;
            cam.worldToCameraMatrix=view;
            var p=view.MultiplyPoint3x4(origin+normal*.019f);
            var n=view.MultiplyVector(normal).normalized;
            cam.projectionMatrix=cam.CalculateObliqueMatrix(new Vector4(n.x,n.y,n.z,-Vector3.Dot(n,p)));
            cam.ResetCullingMatrix();
            GL.invertCulling=!flip;
            cam.Render();
            lastVP=vp;lastNormal=normal;lastPlane=origin;lastEvening=evening;lastWindowTone=tone;
            frame=Time.frameCount;stamp=Time.realtimeSinceStartup;
            return true;
        } finally { GL.invertCulling=flip; }
    }
}
