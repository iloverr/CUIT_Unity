using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using static CampusViews;
using Debug=UnityEngine.Debug;

public static partial class CampusBuild {
    // Moving viewpoints supplement the fixed landmark audit. Average the rendering
    // and submission time across a set of frames, with a GPU readback at each end.
    public static void Traverse(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch only");
        EditorSceneManager.OpenScene(main);
        var cam=Camera.main;
        var dusk=cam.GetComponent<CampusEvening>();
        var target=new RenderTexture(1920,1080,24){antiAliasing=4};
        var pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);
        var old=RenderTexture.active;
        cam.targetTexture=target;
        int total=0;
        void Sync(){
            RenderTexture.active=target;
            pixels.ReadPixels(new Rect(0,0,2,2),0,0,false);
        }
        void Track(string label,Vector3 a,Vector3 b,Vector3 aim,float fov=56,int shots=44){
            cam.fieldOfView=fov;
            QualitySettings.shadowDistance=Mathf.Clamp(210+Mathf.Max(0,a.y-10)*1.42f,210,990);
            void Draw(float mix){
                var p=Vector3.Lerp(a,b,mix);
                cam.transform.position=p;cam.transform.LookAt(aim);
                cam.nearClipPlane=Mathf.Clamp(p.y*.0054f,.06f,2.8f);
                cam.Render();
            }
            Draw(0);Draw(.003f);Sync();
            var clock=Stopwatch.StartNew();
            for(int i=0;i<shots;i++)Draw(i/(shots-1f));
            Sync();clock.Stop();total+=shots;
            Debug.Log($"CAMPUS_TRAVERSE {label} frames={shots} ms={clock.Elapsed.TotalMilliseconds/shots:F2}");
            pixels.ReadPixels(new Rect(0,0,1920,1080),0,0,false);pixels.Apply();
            File.WriteAllBytes("Logs/test"+label+".jpg",pixels.EncodeToJPG(97));
        }
        try {
            Track("Lawn",At(943.4f,482.25f,2.12f),At(938,485.5f,1.76f),At(923,493,1.28f),54);
            Track("Leaf",At(938,485.5f,1.76f),At(936.52f,484.93f,.59f),At(934.31f,486.73f,.02f),51);
            Track("Paving",At(791,425,2.3f),At(790.2f,457.33f,1.86f),At(791,610,2),63);
            Track("River",At(1109.8f,469,2.11f),At(1110.48f,462,1.83f),At(1135,438,1.71f));
            Track("Glass",At(703.61f,804.52f,1.87f),At(699.26f,800.68f,1.83f),At(700.5f,796.4f,1.985f),58);
            Track("Roof",At(1095,484,41),At(1228,470,92),At(985,470,5),51);
            Track("Wedge",At(346.1f,685.43f,2.19f),At(358.94f,673.84f,1.82f),At(362.4f,667.5f,1.25f),63);
            Track("CourtFence",At(423,646.23f,2.15f),At(414.7f,643.67f,1.82f),At(414.5f,636,1.14f),62);
            Track("Kiosk",At(472.03f,854,3),At(470,847.89f,2),At(466,847,1.57f),58);
            Track("Tea",At(843.77f,717.19f,2.17f),At(850.71f,710.64f,1.743f),At(855,710.98f,1.61f),53);
            dusk.Show(true);
            Track("Coffee",At(847,706,2.11f),At(849.41f,712.93f,2.08f),At(860,711.8f,2.04f),49);
            Track("Lantern",At(703.6f,804,1.86f),At(696.94f,805,1.9f),At(700.51f,812,1.26f),45);
            Track("Evening",At(741.42f,679.83f,2.08f),At(766.32f,680,1.76f),At(791,614,10),52);
        }finally{
            dusk.Show(false);
            cam.targetTexture=null;RenderTexture.active=old;target.Release();
            UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(pixels);
        }
        Debug.Log($"CAMPUS_TRAVERSE_OK frames={total} resolution=1920x1080 MSAA=4");
    }
}
