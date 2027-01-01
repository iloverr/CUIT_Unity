using System.IO;
using UnityEngine;
using UnityEditor.SceneManagement;
using static CampusViews;

public static partial class CampusBuild {
    public static void ProofFourWords(){
        NightPhotos("实机预览/操场/","",2560,false,Photo=>{
            var t=Points[43];
            var mood=Camera.main.GetComponent<CampusEvening>();
            mood.Show(false);
            Photo("18-北侧绿网挂字",t.eye,t.target,t.fov);
            Photo("19-挂字近景",At(405.66f,664.2f,1.68f),At(405.66f,657.82f,1.29f),41);
            mood.Show(true);
            Photo("20-围网四色夜景",t.eye,t.target,t.fov);
        });
        Debug.Log("CAMPUS_FOUR_WORDS");
    }

    // Save unmarked, full-resolution photos outside the asset database.
    public static void StadiumProof(){
        if(!Application.isBatchMode)throw new System.InvalidOperationException("Batch mode only");
        EditorSceneManager.OpenScene(main);
        string folder="实机预览/操场";
        Directory.CreateDirectory(folder);
        var cam=Camera.main;
        var dusk=cam.GetComponent<CampusEvening>();
        var active=RenderTexture.active;
        float shadows=QualitySettings.shadowDistance;
        void Photo(string name,Vector3 eye,Vector3 subject,float fov,bool vertical=false){
            int w=vertical?2400:2880,h=vertical?3200:1620;
            var rt=new RenderTexture(w,h,24){antiAliasing=4};
            var img=new Texture2D(w,h,TextureFormat.RGB24,false);
            try{
                cam.targetTexture=rt;cam.aspect=w/(float)h;
                cam.transform.position=eye;cam.transform.LookAt(subject);
                cam.nearClipPlane=Mathf.Clamp(eye.y*.006f,.055f,2);
                cam.fieldOfView=fov;
                cam.Render();
                RenderTexture.active=rt;
                img.ReadPixels(new Rect(0,0,w,h),0,0,false);img.Apply(false);
                File.WriteAllBytes(Path.Combine(folder,name+".jpg"),img.EncodeToJPG(96));
            }finally{
                cam.targetTexture=null;RenderTexture.active=active;
                rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(img);
            }
        }
        try{
            QualitySettings.shadowDistance=371;
            Photo("01-环路俯视",At(403,755,263),At(403,755.1f),52,true);
            Photo("02-锻炼区",At(396,641,25),At(355,667,1.3f),51);
            Photo("03-主席台后廊",At(321,699,6.8f),At(330,730,2.6f),44);
            Photo("04-左侧网门",At(327.59f,709.04f,1.92f),At(329.94f,713.89f,1.74f),50);
            Photo("05-右侧网门",At(327.59f,806.96f,1.92f),At(329.94f,802.11f,1.74f),50);
            Photo("06-篮球场与网球场",At(406,601,154),At(406,601.1f),47);
            Photo("07-外围栏接头",At(309.21f,633.64f,2.39f),At(314.5f,639.35f,1.433f),44);
            Photo("08-公寓车闸",At(514,877,3.6f),At(512,847,2.5f),50);
            Photo("09-岗亭与环路",At(483,878,26),At(458,844,1),49);
            Photo("10-月牙草坪",At(440,879,37),At(413,840,1.39f),49);
            Photo("12-废弃足球场围网",At(355,846,52),At(355,846.1f),47);
            Photo("13-锻炼区临路入口",At(384,647,2.4f),At(373,658,1.38f),56);
            Photo("14-旧球场转角",At(323,847,4.8f),At(338,856,1.33f),56);
            Photo("15-天健楼南路与草坪",At(513,800,87),At(513,799.9f),42);
            Photo("16-青教公寓北墙",At(471,799.85f,5.6f),At(501,803.78f,1.1f),52);
            Photo("17-草坪步行视角",At(547,801,1.91f),At(520,804.8f,1.54f),60);
            var track=Points[43];
            Photo("18-北侧绿网挂字",track.eye,track.target,track.fov);
            Photo("19-挂字近景",At(405.66f,664.2f,1.68f),At(405.66f,657.82f,1.29f),41);
            dusk.Show(true);
            Photo("11-网门夜景",At(327.41f,807.16f,1.89f),At(329.86f,801.83f,1.57f),52);
            dusk.Show(false);
            folder="实机预览/大改处";
            Directory.CreateDirectory(folder);
            for(int k=44;k<Points.Length;k++){
                var v=Points[k];
                Photo((k-43).ToString("00")+"-"+v.label,v.eye,v.target,v.fov);
            }
            Photo("一食堂-教工餐厅转角",At(851,725,2.1f),At(857,730,2.75f),67);
            Photo("文博楼-正面长廊",At(948,438,11),At(967,480,10),54);
            for(int j=0;j<5;j++){
                float u=-.4f+.192f*j;
                Vector3 Bay(float r,float y)=>At(681+r*Mathf.Cos(u),475+r*Mathf.Sin(u),y);
                Photo("文博楼-"+(char)('A'+j)+"栋屋顶",Bay(257,57),Bay(299,20),49);
            }
            Photo("文道楼-内凹门厅",At(665,570,2.18f),At(660,578,3.1f),59);
            Photo("文博楼-直角内退",At(953,456,10.65f),At(968,470,7.74f),51);
            Photo("文博楼-后墙",At(1001,447,24),At(978,453,13),59);
            Photo("行政楼-平台小门",At(631.78f,388.4f,6.22f),At(628.42f,394.7f,5.78f),49);
            Photo("行政楼-弧形平台",At(676,383,42),At(633,383,4),44);
            Photo("行政楼-一层架空通道",At(646,382,1.94f),At(610,383,1.85f),63);
            Photo("行政楼-平台下入口",At(644,401,2.12f),At(642,385,2.17f),62);
            Photo("行政楼-平台临空面",At(611,382,1.94f),At(635,382,4.1f),63);
            Photo("南排-沥青路",At(888,849.39f,2.02f),At(916,849.27f,1.09f),58);
            dusk.Show(true);
            Photo("文道楼-门厅夜景",At(664.8f,569,2.24f),At(660,578,2.96f),49);
            Photo("行政楼-夜景",At(697,383,6),At(634,382,6),52);
        }finally{
            dusk.Show(false);
            QualitySettings.shadowDistance=shadows;
        }
        Debug.Log("CAMPUS_STADIUM_OK");
    }
}
