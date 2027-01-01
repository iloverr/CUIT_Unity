using UnityEngine;

// Main game camera only. Reflection cameras never apply the colour response a second time.
[ExecuteAlways,RequireComponent(typeof(Camera)),DisallowMultipleComponent,ImageEffectAllowedInSceneView]
public sealed class CampusLens : MonoBehaviour {
    public Shader response;
    [Range(0,2)]public float contactStrength=1.16f;
    [Range(.35f,2)]public float radiusMetres=1.21f;
    [Range(.5f,1.6f)]public float exposure=1.0f;
    [Range(0,1)]public float gradation=.78f;
    Material material;
    void OnEnable(){GetComponent<Camera>().depthTextureMode|=DepthTextureMode.Depth;}
    void OnDisable(){
        if(!material)return;
        if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);
    }
    void OnRenderImage(RenderTexture source,RenderTexture destination) {
        var cam=Camera.current?Camera.current:GetComponent<Camera>();
        if(!response || !response.isSupported || !cam || cam.cameraType==CameraType.Reflection) {
            Graphics.Blit(source,destination);return;
        }
        if(!material)material=new Material(response){hideFlags=HideFlags.HideAndDontSave};
        if(Application.isMobilePlatform || material.passCount<4){
            Composite(cam,source,destination);return;
        }
        var graded=RenderTexture.GetTemporary(source.width,source.height,0,source.format);
        try{
            graded.filterMode=FilterMode.Bilinear;
            graded.wrapMode=TextureWrapMode.Clamp;
            Composite(cam,source,graded);
            Graphics.Blit(graded,destination,material,3);
        }finally{RenderTexture.ReleaseTemporary(graded);}
    }
    void Composite(Camera cam,RenderTexture source,RenderTexture destination){
        var p=cam.projectionMatrix;
        material.SetVector("_Focal",new Vector4(1/p.m00,1/p.m11,source.height*p.m11*.5f,0));
        material.SetVector("_Response",new Vector4(contactStrength,radiusMetres,exposure,gradation));
        if(cam.orthographic || cam.transform.position.y>175 || contactStrength<.01f){
            Graphics.Blit(source,destination,material,2);return;
        }
        var mask=RenderTexture.GetTemporary((source.width+1)/2,(source.height+1)/2,0,RenderTextureFormat.RGHalf,RenderTextureReadWrite.Linear);
        try {
            mask.filterMode=FilterMode.Point;
            mask.wrapMode=TextureWrapMode.Clamp;
            Graphics.Blit(source,mask,material,0);
            material.SetTexture("_Contact",mask);
            Graphics.Blit(source,destination,material,1);
        }finally{RenderTexture.ReleaseTemporary(mask);}
    }
}
