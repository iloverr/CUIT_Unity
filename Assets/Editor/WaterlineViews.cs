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

    public static void ShoreReview()=>WaterlinePictures("Logs/","wl",1696);
    public static void FootwayReview()=>WaterlinePictures("Logs/","gf",1568);
    public static void RoadReview()=>WaterlinePictures("Logs/","rd",1440);
    public static void ShoreProof()=>WaterlinePictures("实机预览/学服中心与水岸/","",2880);
    static void WaterlinePictures(string folder,string prefix,int width){
        EditorSceneManager.OpenScene(main);
        var cam=Camera.main;
        Directory.CreateDirectory(folder);
        int height=width*9/16;
        var rt=new RenderTexture(width,height,24){antiAliasing=4};
        var tex=new Texture2D(width,height,TextureFormat.RGB24,false);
        cam.targetTexture=rt;cam.aspect=16f/9;QualitySettings.shadowDistance=230;
        bool fog=RenderSettings.fog;
        var keep=new HashSet<string>{
            "Service","SameSide","Front","NewBay","Desk","Area","EastJoin","YuyingJoin","JoinStreet","AvenueEast","YuyingBike",
            "WestReturn","EastReturn","RotundaLane","RotundaB","RotundaC","NorthLane","SouthTrainingLane","WestGarden",
            "WestAdmin","WestApproach","Gallery","GalleryNorth","GallerySouth","NorthGate","NorthHub","Arena",
            "NorthLook","NorthBay","WestBrook","WestReeds","Basin","WenboBay","EastLake","Curve","Willow","Bridge",
            "EastLink","LinksAB","LinksBC","LibraryWest","LibraryEast","SouthWalk","WenboEntry","Teach","EastSpan"};
        void Shot(string name,Vector3 eye,Vector3 target,float angle){
            if(prefix==""&&!keep.Contains(name))return;
            cam.transform.position=eye;cam.orthographic=angle<0;
            if(angle<0){RenderSettings.fog=false;cam.transform.rotation=Quaternion.Euler(90,0,0);cam.orthographicSize=-angle*Scale;}
            else{RenderSettings.fog=fog;cam.transform.LookAt(target);cam.fieldOfView=angle;}
            cam.nearClipPlane=.08f;cam.farClipPlane=1500;cam.Render();
            RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,width,height),0,0,false);tex.Apply();
            File.WriteAllBytes(folder+prefix+name+".jpg",tex.EncodeToJPG(95));RenderTexture.active=null;
        }
        void Plan(string name,float x,float z,float d)=>Shot(name,At(x,z,180),At(x,z),-d);
        if(prefix=="rd"||prefix==""){
        Shot("WestApproach",At(535,507,3.1f),At(553,509,1.21f),51);
        Shot("NorthLane",At(697,497.8f,4.2f),At(684,501,.29f),53);
        Shot("SouthTrainingLane",At(697,557,3.8f),At(685,560,.29f),58);
        Shot("RotundaLane",At(672.7f,441.89f,3.3f),At(676.5f,461,1.6f),56);
        Shot("RotundaB",At(680,502.45f,2.0f),At(676.5f,519.3f,1.8f),59);
        Shot("RotundaC",At(661.5f,560,2.9f),At(660,578,1.95f),54);
        Shot("WestAdmin",At(535,382,2.3f),At(552,383,1.3f),59);
        Shot("WestReturn",At(777,691.5f,2.82f),At(780,687.8f,.21f),51);
        Shot("EastReturn",At(804,691.4f,2.5f),At(802,687.5f,.21f),51);
        Shot("StageNorth",At(900.35f,474,2.2f),At(902,465,.8f),59);
        Shot("WestGarden",At(535,613,2.3f),At(547,615,.5f),59);
        Shot("GalleryNorth",At(864,411.6f,3.26f),At(877.5f,404.6f,1.14f),55);
        Shot("GallerySouth",At(884.6f,580.3f,3.57f),At(894.5f,574.6f,1),56);
        Shot("Gallery",At(908.2f,483,1.99f),At(909.5f,498,1.26f),65);
        Plan("EastJoin",1030,705,25);
        Plan("YuyingJoin",925,705,25);
        Shot("JoinStreet",At(1026,725,3.1f),At(1030,704,.7f),54);
        Shot("AvenueEast",At(1032,689.34f,3.1f),At(1031.4f,705.3f,.91f),58);
        Shot("Yuying",At(924,690.54f,3.51f),At(924.1f,705.3f,.91f),58);
        Shot("YuyingBike",At(927,729,2.16f),At(926.3f,710,.91f),58);
        Plan("NorthHub",793,354,110);
        Plan("WestPark",421,446,101);
        Plan("WestWall",317,442,100);
        Plan("Ring",439,736,130);
        Plan("SW",531,836,60);
        Plan("Shops",842,834,103);
        Plan("HallFront",688,368,65);
        Plan("NorthRoad",810,323,54);
        Plan("Turn",870,423,43);
        Plan("NorthRoad2",730,316,52);
        Plan("Corridor",420,479,40);
        Plan("Corner",481,655,36);
        Plan("Drive",748,642,64);
        Plan("CafeRoad",588,753,42);
        Plan("ShortLane",586,717,32);
        Plan("EastSpan",1022,657,62);
        Plan("SouthwestEnd",610,844,52);
        Shot("WesternEnd",At(351,518,4),At(318,518,1.1f),46);
        Shot("PoolRoad",At(420,440,3.4f),At(420,481,1),53);
        Shot("NorthCorner",At(697,329,6),At(729,326,1),59);
        Shot("NorthLawn",At(836,415,4),At(854,422,1),56);
        Shot("AdminCircle",At(654,368,10),At(674,382,.2f),70);
        Shot("NorthGate",At(776,280,5),At(792,265,.1f),65);
        Shot("Avenue",At(550,695,4.7f),At(627,696,1),58);
        Shot("Pedestrian",At(924,620,6.9f),At(924,648,1),56);
        Shot("EastCross",At(1032,625,7),At(1032,655,1),54);
        Shot("TurnEast",At(1090,361,5),At(1078,337,.1f),56);
        Shot("SouthLane",At(921,844,4.4f),At(866,845,1),58);
        Shot("Arena",At(532,680,4.2f),At(498,662,.4f),63);
        Shot("ShortWalk",At(571,717.7f,2.54f),At(594,718,.54f),59);
        Shot("Guard",At(622,757,2.7f),At(585,757,1.2f),51);
        }
        if(prefix=="wl"||prefix==""){
        Shot("Service",At(684.3f,812.1f,12.86f),At(700.59f,796.9f,3.73f),43);
        Shot("SameSide",At(708.25f,814.6f,3.7f),At(708.25f,796,2.34f),64);
        Shot("WestEnd",At(687,800.65f,2.42f),At(695.9f,796.9f,2.32f),53);
        Shot("EastEnd",At(708.4f,801.14f,2.24f),At(706.27f,796.48f,2.32f),69);
        Shot("Desk",At(ServiceX-.08f,799.1f,2.16f),At(ServiceX+.02f,794.38f,1.92f),69);
        Shot("Front",At(ServiceX,807.4f,2.05f),At(ServiceX,796,2.35f),49);
        Shot("NewBay",At(692.9f,805.48f,3.4f),At(695.43f,797.1f,2.27f),60);
        Plan("North",968,289,117);
        Plan("East",1062,492,192);
        Plan("South",833,636,189);
        Plan("West",523,546,157);
        Plan("Area",726,546,350);
        Plan("Wenbo",1117,551,54);
        Plan("Wenjin",459,551,56);
        Plan("Wenyuan",536,644,64);
        Plan("Teach",631,536,105);
        Plan("Library",791,643,75);
        Shot("WestBrook",At(510,611,9.36f),At(510.7f,568,0),54);
        Shot("WestBend",At(514,565,6),At(486,548,.55f),57);
        Shot("EastLake",At(1131,406,12),At(1101,332,0),54);
        Shot("NorthBay",At(925,244,9),At(995,232.5f,0),52);
        Shot("NorthWalk",At(976,224.7f,2.11f),At(1004,226.6f,1.12f),66);
        Shot("NorthLook",At(987,240,5.8f),At(997,224,.72f),58);
        Shot("WestReeds",At(479,543,3.52f),At(501.5f,553,0),59);
        Shot("Basin",At(1082.8f,293,18),At(1123,355,.03f),58);
        Shot("WenboBay",At(1109,339,12),At(1086,338,.2f),48);
        Shot("BayLook",At(1086.2f,337.8f,2.1f),At(1117,364,-.3f),66);
        Shot("Curve",At(1124.6f,644.8f,18),At(1094,630,.22f),52);
        Shot("Marsh",At(1127.3f,618.6f,6.4f),At(1131,655,.13f),50);
        Shot("NorthTurn",At(868.7f,262.4f,7.8f),At(835,270,.12f),63);
        Shot("Willow",At(936,679,2),At(972,664,0),63);
        Shot("Bridge",At(793,678,5.1f),At(831,665,0),63);
        Shot("Crossing",At(684,648,5.3f),At(676,658,0),59);
        }
        if(prefix=="gf"||prefix==""){
        Plan("LibraryEastPlan",897,608,33);
        Plan("LibraryWestPlan",687,608,31);
        Plan("Links",545,539,56);
        Plan("Canteen",833,766,38);
        Plan("Canteen2",746,734,35);
        Plan("Admin",635,383,69);
        Plan("Lawns",793,354,77);
        Shot("LinksAB",At(541,509,3.2f),At(554,509,.75f),58);
        Shot("LinksBC",At(541,567,3.2f),At(554,567,.75f),58);
        Shot("LibraryWest",At(690,603.4f,3.4f),At(701,605,1.15f),62);
        Shot("LibraryEast",At(891,603.4f,3.42f),At(880,605,1.15f),62);
        Shot("LibraryBank",At(780,647,4.65f),At(752,650,.8f),55);
        Shot("Tower",At(831.6f,773,2.63f),At(841.6f,775,1.02f),56);
        Shot("CanteenMain",At(798,776,3.25f),At(819,762,1.07f),59);
        Shot("Tianze",At(758,737,2.24f),At(749,737,1.29f),61);
        Shot("Seventh",At(866,808,3.71f),At(867,818,1.32f),77);
        Shot("RoundEntry",At(680,450.7f,3),At(676,461,.85f),60);
        Shot("WenboEntry",At(1098,469,2.61f),At(1081,468,.97f),57);
        Shot("WenboJoin",At(1106,472,2.31f),At(1103.2f,468,.12f),58);
        Shot("WenboPath",At(1092,462,3.9f),At(1106.7f,467,.02f),64);
        Shot("WalkJoin",At(837,299.2f,2.52f),At(837,290,1.29f),56);
        Shot("Steps",At(ServiceX+.29f,800,1.66f),At(ServiceX-.5f,795.5f,.51f),58);
        Shot("EastLink",At(902.1f,614.3f,7.3f),At(888.53f,605.21f,.9f),47);
        Shot("EastPath",At(882.26f,605.14f,2.12f),At(893.4f,605.55f,1.01f),68);
        Shot("WestStep",At(700.27f,596.53f,2.01f),At(699.72f,605.39f,.316f),63);
        Shot("WestGrasses",At(376.2f,544.34f,4.16f),At(401.26f,556.26f,.7f),54);
        Shot("SouthTiles",At(1079.23f,684.26f,3.58f),At(1061.38f,681.34f,1.24f),61);
        Shot("CourtTrees",At(477,575,6.3f),At(504,562,.81f),63);
        Shot("LookEast",At(1108,628,16),At(1094,630,.22f),56);
        Shot("SouthWalk",At(1005,683,2),At(971,683,1.6f),58);
        }
        cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(tex);
        Debug.Log("CAMPUS_SHORE_SHOTS");
    }
}
