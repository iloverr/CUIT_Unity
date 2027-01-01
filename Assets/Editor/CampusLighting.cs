using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using static CampusViews;

public static partial class CampusBuild {
    [Serializable] public sealed class ProbeSites { public Vector3[] locations; }
    const int FaceSize=512;
    const int ShadeSize=4096;

    // Both captures use the live meshes and alpha-tested foliage in this scene.
    // Keep the arrays inside Assets so an independent copy needs no bake step.
    public static void Bake(){
        EditorSceneManager.OpenScene(main);
        BakeHere(true);
        Audit();
    }
    public static void Shadows(){
        EditorSceneManager.OpenScene(main);
        BakeHere(false);
        Audit();
    }
    [MenuItem("Campus/更新校园环境遮蔽与玻璃倒影")]
    static void UpdateLighting(){
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=main || Application.isPlaying)
            throw new InvalidOperationException("请在编辑模式下打开 Campus 场景");
        BakeHere(true);
        UnityEditor.SceneView.RepaintAll();
    }
    static void BakeHere(bool withWindows){
        var obj=new GameObject("Campus capture camera"){hideFlags=HideFlags.HideAndDontSave};
        var cam=obj.AddComponent<Camera>();
        cam.enabled=false;
        cam.cameraType=CameraType.Reflection;
        cam.allowHDR=false;cam.allowMSAA=false;
        cam.stereoTargetEye=StereoTargetEyeMask.None;
        float dist=QualitySettings.shadowDistance,lod=QualitySettings.lodBias;
        var prior=RenderTexture.active;
        var oldMode=Shader.GetGlobalFloat("_CampusCapture");
        try {
            Shader.SetGlobalFloat("_CampusCapture",1);
            QualitySettings.lodBias=4;
            QualitySettings.shadowDistance=0;
            PaintShade(cam);
            if(withWindows) {
                QualitySettings.lodBias=.86f;
                QualitySettings.shadowDistance=90;
                ReflectScene(cam,false);
                var dusk=Camera.main.GetComponent<CampusEvening>();
                if(dusk){
                    bool wasDusk=dusk.active;
                    try {dusk.Show(true);ReflectScene(cam,true);}
                    finally{dusk.Show(wasDusk);}
                }
            }
            AssetDatabase.SaveAssets();
        } finally {
            QualitySettings.lodBias=lod;QualitySettings.shadowDistance=dist;
            Shader.SetGlobalFloat("_CampusCapture",oldMode);
            RenderTexture.active=prior;
            cam.targetTexture=null;
            UnityEngine.Object.DestroyImmediate(obj);
            if(!Application.isBatchMode)EditorUtility.ClearProgressBar();
        }
    }
    static T SaveLight<T>(T texture) where T:Texture =>
        GardenMesh.Persist(probes+texture.name+".asset",texture);
    static void PaintShade(Camera cam){
        var height=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Editor/CanopyHeight.shader");
        var filter=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Editor/ShadeField.shader");
        if(!height || !filter || !height.isSupported || !filter.isSupported)throw new Exception("Canopy shaders missing");
        var mat=new Material(filter);
        var rt=new RenderTexture(ShadeSize,ShadeSize,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear) {
            useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp };
        var result=RenderTexture.GetTemporary(ShadeSize,ShadeSize,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
        try {
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=Color.clear;
            cam.orthographic=true;cam.orthographicSize=460;cam.aspect=1;
            cam.transform.SetPositionAndRotation(new Vector3(0,120,0),Quaternion.Euler(90,0,0));
            cam.nearClipPlane=.2f;cam.farClipPlane=130;
            cam.targetTexture=rt;
            // Built-in forward renderer only. Replacement pass is used exclusively during this editor bake.
            #pragma warning disable CS0618
            cam.RenderWithShader(height,"");
            #pragma warning restore CS0618
            cam.targetTexture=null;
            Graphics.Blit(rt,result,mat);
            RenderTexture.active=result;
            var field=new Texture2D(ShadeSize,ShadeSize,TextureFormat.RGBA32,true,true){
                name="CampusShade",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4 };
            field.ReadPixels(new Rect(0,0,ShadeSize,ShadeSize),0,0,false);
            field.Apply(true,false);
            var avg=field.GetPixel(0,0,12);
            if(avg.g>=.999f || avg.g<.6f || ShaderUtil.ShaderHasError(filter)||ShaderUtil.ShaderHasError(height))
                throw new Exception("Shade coverage "+avg);
            File.WriteAllBytes("Logs/shade.png",field.EncodeToPNG());
            EditorUtility.CompressTexture(field,TextureFormat.DXT5,UnityEditor.TextureCompressionQuality.Normal);
            field=SaveLight(field);
            foreach(var m in AllSurfaces()) {
                m.SetTexture("_ShadeField",field);EditorUtility.SetDirty(m);
            }
            Debug.Log("CAMPUS_SHADE 4096x4096 contact and ambient "+avg);
        }finally{
            cam.targetTexture=null;RenderTexture.active=null;
            RenderTexture.ReleaseTemporary(result);
            rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(mat);
        }
    }
    static void ReflectScene(Camera cam,bool evening){
        int faceResolution=evening?FaceSize/2:FaceSize;
        var sites=JsonUtility.FromJson<ProbeSites>(File.ReadAllText(dataFolder+"ProbeLocations.json")).locations;
        var points=new Texture2D(sites.Length,1,TextureFormat.RGBAFloat,false,true){name="ProbeCentres",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        var lookup=new Texture2D(512,512,TextureFormat.RGBA32,false,true){name="ProbeSelection",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        var zones=File.ReadAllBytes(dataFolder+"ProbeLookup.bytes");
        for(int i=0;i<zones.Length;i+=4)if(zones[i]>=sites.Length || zones[i+1]>=sites.Length)throw new InvalidDataException("Invalid reflection zone");
        lookup.LoadRawTextureData(zones);lookup.Apply(false);
        var array=new Texture2DArray(faceResolution,faceResolution,sites.Length*6,TextureFormat.DXT1,true,false){
            name=evening?"EveningLight":"CourtyardLight",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp,anisoLevel=1 };
        Vector3[] rays={Z,X,-Z,-X,Y,-Y};
        var rt=RenderTexture.GetTemporary(faceResolution,faceResolution,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        cam.orthographic=false;cam.aspect=1;cam.fieldOfView=90;
        cam.nearClipPlane=.08f;cam.farClipPlane=1240;
        cam.clearFlags=CameraClearFlags.Skybox;
        cam.backgroundColor=RenderSettings.fogColor;
        cam.targetTexture=rt;
        var check=new Texture2D(6*32,sites.Length*32,TextureFormat.RGB24,false);
        try {
            int black=0;
            for(int j=0;j<sites.Length;j++){
                if(!Application.isBatchMode)EditorUtility.DisplayProgressBar("校园反射采样", $"第 {j+1} / {sites.Length} 处",j/(float)sites.Length);
                var v=sites[j];var p=At(v.x,v.z,v.y);
                points.SetPixel(j,0,new Color(p.x,p.y,p.z,1));
                cam.transform.position=p;
                for(int side=0;side<6;side++){
                    cam.transform.rotation=Quaternion.LookRotation(rays[side],side==4?-Z:side==5?Z:Y);
                    cam.Render();
                    RenderTexture.active=rt;
                    var image=new Texture2D(faceResolution,faceResolution,TextureFormat.RGB24,true,false);
                    image.ReadPixels(new Rect(0,0,faceResolution,faceResolution),0,0,false);
                    image.Apply(true,false);
                    check.SetPixels(side*32,(sites.Length-1-j)*32,32,32,image.GetPixels(image.mipmapCount-6));
                    if(image.GetPixel(0,0,image.mipmapCount-1).maxColorComponent<.008f)black++;
                    EditorUtility.CompressTexture(image,TextureFormat.DXT1,UnityEditor.TextureCompressionQuality.Normal);
                    for(int level=0;level<array.mipmapCount;level++)
                        array.SetPixelData(image.GetPixelData<byte>(level),level,j*6+side);
                    UnityEngine.Object.DestroyImmediate(image);
                }
                if(j%12==11)Debug.Log($"CAMPUS_PROBE_PROGRESS {j+1}/{sites.Length}");
            }
            check.Apply();File.WriteAllBytes(evening?"Logs/reflections-dusk.png":"Logs/reflections.png",check.EncodeToPNG());
            if(black>0)throw new Exception($"Black reflection faces {black}");
            points.Apply(false);array.Apply(false,false);
            points=SaveLight(points);lookup=SaveLight(lookup);array=SaveLight(array);
            int assigned=0;
            var consumers=AllSurfaces().Where(m=>m.IsKeywordEnabled("CAMPUS_GLASS")||m.IsKeywordEnabled("CAMPUS_METAL"));
            var door=AssetDatabase.LoadAssetAtPath<Material>(GardenMesh.folder+"EntranceGlass.mat");
            if(door)consumers=consumers.Append(door);
            foreach(var m in consumers){
                m.SetTexture(evening?"_EveningCourts":"_Courts",array);m.SetTexture("_Places",lookup);
                m.SetTexture("_Points",points);m.SetFloat("_UseProbes",1);
                EditorUtility.SetDirty(m);assigned++;
            }
            Debug.Log($"CAMPUS_PROBES size={faceResolution} dusk={evening} sites={sites.Length} faces={array.depth} surfaces={assigned} empty={black}");
        }finally{
            RenderTexture.active=null;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(check);
        }
    }
}
