using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {

    public static void CheckWenbo()=>NightPhotos("Logs/","wb",1696,true);
    public static void ProofWenbo()=>NightPhotos("实机预览/教学楼长廊夜景/","",2880,true);
    public static void CheckNightWindows()=>NightPhotos("Logs/","win",1696,false);
    public static void ProofNightWindows()=>NightPhotos("实机预览/校园夜景/","",2880,false);

    static void NightPhotos(string folder,string tag,int w,bool gallery,Action<Action<string,Vector3,Vector3,float>> custom=null){
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch mode only");
        EditorSceneManager.OpenScene(main);
        Directory.CreateDirectory(folder);
        var cam=Camera.main;
        var dusk=cam.GetComponent<CampusEvening>();
        var active=RenderTexture.active;
        int h=w*9/16;
        var rt=new RenderTexture(w,h,24){antiAliasing=4};
        var img=new Texture2D(w,h,TextureFormat.RGB24,false);
        void Photo(string name,Vector3 eye,Vector3 subject,float fov){
            cam.transform.position=eye;cam.transform.LookAt(subject);
            cam.nearClipPlane=.052f;cam.farClipPlane=1500;
            cam.fieldOfView=fov;
            cam.Render();
            RenderTexture.active=rt;
            img.ReadPixels(new Rect(0,0,w,h),0,0,false);img.Apply(false);
            File.WriteAllBytes(folder+tag+name+".jpg",img.EncodeToJPG(96));
        }
        try{
            cam.targetTexture=rt;cam.aspect=16f/9;
            dusk.Show(true);
            if(custom!=null){custom(Photo);return;}
            if(gallery){
                Vector3 AtArc(float s,float r,float y)=>At(681+r*Cos(s/300),475+r*Sin(s/300),y);
                Photo("Front",At(948,438,11),At(967,480,10),54);
                Photo("FromRoad",AtArc(11,264.4f,2.06f),AtArc(-6,289.2f,8.74f),56);
                Photo("Overview",AtArc(-6,186,30),AtArc(-3,277,8.4f),78);
                Photo("South",At(919,611,8.5f),At(945,591,9.73f),59);
                Photo("North",AtArc(-128,269,10),AtArc(-85,288,9),57);
                for(int i=0;i<5;i++){
                    float s=-120+57.6f*i;
                    Photo("Block"+(char)('A'+i),AtArc(s,269.15f,9),AtArc(s,290,10),64);
                }
                for(int l=0;l<4;l++){
                    float y=l*4.9f;
                    Photo("Level"+(l+1),AtArc(11,289.36f,y+2.04f),AtArc(24,290.05f,y+2.51f),68);
                }
                Photo("Entry",AtArc(-26,280.7f,2.3f),AtArc(2,289.64f,5.47f),62);
                dusk.Show(false);
                Photo("Day",At(948,438,11),At(967,480,10),54);
                Photo("DayInside",AtArc(11,289.36f,6.94f),AtArc(24,290.05f,7.41f),68);
            }else{
                Photo("Homes",At(941,679,45),At(991,807,10),58);
                Photo("Lake",At(881,712,19),At(786,606,9),54);
                Photo("Campus",At(994,959,136),At(759,570,9),56);
                Photo("Student",At(725,762,13),At(703,797,9),54);
                Photo("Training",At(683,645,22),At(600,576,8),46);
                Photo("Stadium",At(364,685,25),At(524,785,10),43);
                Photo("Hall",At(722,311,26),At(608,391,12),47);
                Photo("Dining",At(857,712,12),At(819,764,9),56);
                Photo("West",At(261,512,47),At(523,418,10),42);
                Photo("East",At(1132,642,60),At(991,438,9),49);
                Photo("Overview",At(808,1032,236),At(749,599,15),56);
                Photo("Close",At(937,764,9),At(984,782,8),56);
                if(tag.Length>0){
                    dusk.ToggleWindowTone();
                    Photo("Warm",At(941,679,45),At(991,807,10),58);
                }
                dusk.Show(false);
                Photo("Day",At(941,679,45),At(991,807,10),58);
            }
        }finally{
            dusk.Show(false);cam.targetTexture=null;RenderTexture.active=active;
            rt.Release();UnityEngine.Object.DestroyImmediate(img);
        }
        Debug.Log((gallery?"CAMPUS_WENBO_PHOTOS ":"CAMPUS_WINDOW_PHOTOS ")+tag);
    }
}
