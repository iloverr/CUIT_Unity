using UnityEngine;
using UnityEditor.SceneManagement;
using System.IO;
using static CampusViews;
public static partial class CampusBuild {
    public static void LensQA(){
        EditorSceneManager.OpenScene(main);
        var cam=Camera.main;
        var rt=new RenderTexture(1536,864,24){antiAliasing=4};
        var im=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        var s=RenderSettings.sun;
        var lens=cam.GetComponent<CampusLens>();
        float contact=lens.contactStrength;
        var shade=s.shadows;
        cam.targetTexture=rt;cam.nearClipPlane=.06f;
        QualitySettings.shadowDistance=334;
        void Frame(string label,Vector3 from,Vector3 to,float fov,bool useLens,bool useLight){
            lens.contactStrength=useLens?contact:0;
            s.shadows=useLight?shade:LightShadows.None;
            cam.transform.position=from;cam.transform.LookAt(to);cam.fieldOfView=fov;
            cam.Render();
            RenderTexture.active=rt;
            im.ReadPixels(new Rect(0,0,im.width,im.height),0,0,false);im.Apply();
            File.WriteAllBytes("Logs/"+label+".jpg",im.EncodeToJPG(98));
        }
        for(int i=0;i<3;i++){
            Frame("optic"+i,At(1109.8f,469,2.11f),At(1106,431,1.48f),62,i!=1,i!=2);
            Frame("opticGlass"+i,At(699.36f,544.87f,2.22f),At(687,544.63f,3.48f),55,i!=1,i!=2);
        }
        for(int j=0;j<3;j++){
            if(j==2)foreach(var b in UnityEngine.Object.FindObjectsByType<CampusInstances>())b.enabled=false;
            cam.nearClipPlane=.55f;
            Frame("opticStone"+j,At(791,261,92),At(791,493,1),40,j==0,j==0);
        }
        RenderTexture.active=null;cam.targetTexture=null;
        rt.Release();UnityEngine.Object.DestroyImmediate(im);UnityEngine.Object.DestroyImmediate(rt);
        Debug.Log("CAMPUS_OPTIC_COMPARISON");
    }
}
