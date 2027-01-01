using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
using static UnityEngine.Mathf;
using static CampusViews;
public static partial class CampusBuild {
    public static void TianrunSign(){
        var scene=EditorSceneManager.OpenScene(main);
        var campus=GameObject.Find("常州信息职业技术大学").transform;
        const string group="天润楼 · 第一食堂弧面立体字";
        var old=campus.Find(group);
        if(old)Object.DestroyImmediate(old.gameObject);
        var t=LocalFrame(group,campus,828.53f,753,90);
        // Survey vertices along the five white fascia courses, in campus coordinates.
        float[] south={748.6855f,750.1866f,751.6917f,753.1926f,754.6804f,756.1597f,757.6347f};
        float[] east={828.9343f,828.6805f,828.543f,828.5297f,828.6505f,828.924f,829.3723f};
        Vector3 Bend(Vector3 p){
            float z=753+p.x;
            int j=1;
            while(j<south.Length-1 && south[j]<z)j++;
            p.z+=Lerp(east[j-1],east[j],InverseLerp(south[j-1],south[j],z))-828.53f;
            return p;
        }
        var g=new GardenMesh();
        int[] paints={0xbe361e,0x18579c,0xf6ede4,0xd52055,0xfffaf0,0x03aa95,0xc03237};
        for(int i=0;i<paints.Length;i++)ImportWord(g,i,paints[i],Vector3.zero,source:"Tianrun.bytes",warp:Bend);
        g.Place(t,"TianrunLettering");
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Scene save failed");
        AssetDatabase.SaveAssets();
        TianrunProof();
    }
    public static void TianrunProof(){
        EditorSceneManager.OpenScene(main);
        var mesh=Read<Mesh>("Gardens/TianrunLettering.asset");
        Debug.Log("SIGN COUNT "+mesh.vertexCount);
        var cam=Camera.main;
        var rt=new RenderTexture(1600,900,24){antiAliasing=4};
        var tex=new Texture2D(1600,900,TextureFormat.RGB24,false);
        cam.targetTexture=rt;cam.aspect=16f/9;cam.orthographic=false;
        void View(string file,float x,float z,float y,float target,float angle){
            cam.transform.position=At(x,z,y);cam.transform.LookAt(At(828.6f,753,target));cam.fieldOfView=angle;
            cam.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();
            File.WriteAllBytes("Logs/Tianrun"+file+".jpg",tex.EncodeToJPG(96));
        }
        View("Front",812,753,2,6,45);
        View("Side",819,745,3.2f,8.3f,28);
        cam.targetTexture=null;RenderTexture.active=null;rt.Release();
    }
}