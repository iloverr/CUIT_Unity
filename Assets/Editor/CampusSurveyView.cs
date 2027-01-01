using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using static CampusViews;
public static partial class CampusBuild {
    public static void DetailsQA(){
        EditorSceneManager.OpenScene(main);
        DetailPictures();
    }
    static void DetailPictures(){
        var cam=Camera.main;
        var old=(cam.transform.position,cam.transform.rotation,cam.fieldOfView,cam.targetTexture,cam.nearClipPlane);
        var rt=new RenderTexture(1536,864,24){antiAliasing=4};
        var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        var oldTarget=RenderTexture.active;
        float shadow=QualitySettings.shadowDistance;
        cam.targetTexture=rt;
        void Inspect(string name,Vector3 from,Vector3 to,float fov=53) {
            cam.transform.position=from;cam.transform.LookAt(to);
            cam.fieldOfView=fov;cam.nearClipPlane=Mathf.Clamp(from.y*.006f,.06f,2f);
            cam.Render();
            RenderTexture.active=rt;
            image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);image.Apply();
            File.WriteAllBytes("Logs/"+name+".jpg",image.EncodeToJPG(96));
        }
        try {
            QualitySettings.shadowDistance=334;
            for(int k=FirstUpdate;k<Points.Length;k++){
                var view=Points[k];Inspect(view.id,view.eye,view.target,view.fov);
            }
            for(int i=0;i<homes.Length;i++){
                var(x,z,_,_)=homes[i];
                float s=CampusRevision.SouthEntrance(i+1)?1:-1;
                Inspect("home"+(i+1), At(x,z+s*22,3.47f),At(x,z+s*10.6f,2.87f),56);
                Inspect("homeBack"+(i+1),At(x+1,z-s*14.63f,3.71f),At(x,z-s*10,2.9f),65);
            }
            Inspect("passNorth",At(565,747.25f,1.78f),At(577,747.25f,2.05f),51);
            Inspect("passSouth",At(564,814.75f,1.91f),At(574,814.75f,2.06f),53);
            Inspect("laneJoinW",At(768,848.25f,4.49f),At(755,849.5f,.95f),54);
            Inspect("laneJoinE",At(811,849.5f,4.49f),At(825,849.5f,.95f),52);
            Inspect("laneEdge",At(1031,848.8f,1.92f),At(1033,849.65f,.01f),54);
            Inspect("laneBend",At(1070,845.5f,3),At(1081,850,.67f),56);
            Inspect("lockerGap",At(947,859,27),At(948,859,0),54);
            Inspect("shopRear",At(921,839,5),At(945,853,3),59);
            Inspect("shopFence",At(723,819,52),At(760,852),57);
            Inspect("shopWest",At(651,873.1f,3),At(655,866,5),57);
            Inspect("adminPlan",At(623,382.01f,129),At(623,382),47);
            Inspect("bayFront",At(948,438,11),At(967,480,10),54);
            Inspect("bayCenter",At(941,477,14),At(975,471,11),48);
            Inspect("staffCorner",At(851,725,2.1f),At(857,730,2.75f),67);
            for(int j=0;j<5;j++){
                float u=-.4f+.192f*j;
                Vector3 Bay(float r,float y)=>At(681+r*Mathf.Cos(u),475+r*Mathf.Sin(u),y);
                Inspect("bay"+j,Bay(257,57),Bay(299,20),49);
            }
            Inspect("adminCut",At(676,383,42),At(633,383,4),44);
            Inspect("adminDoor",At(631.78f,388.4f,6.22f),At(628.42f,394.7f,5.78f),49);
            Inspect("adminGlass",At(628.45f,389,6.13f),At(628.42f,394.7f,5.91f),52);
            Inspect("square",At(953,456,10.65f),At(968,470,7.74f),51);
            Inspect("returnWall",At(1001,447,24),At(978,453,13),59);
            Inspect("round",At(645,614,2.18f),At(640,607,3.73f),59);
            Inspect("adminUnder",At(646,382,1.94f),At(610,383,1.85f),63);
            Inspect("adminSide",At(644,401,2.12f),At(642,385,2.17f),62);
            Inspect("adminReverse",At(611,382,1.94f),At(635,382,4.1f),63);
            Inspect("adminInside",At(630,383,9),At(607,382,4.3f),64);
            Inspect("riverClose",At(985,666,1.69f),At(987,660,.2f),63);
            Inspect("riverWest",At(475,545,2.5f),At(479,553,.09f),48);
            Inspect("shoreLow",At(983,667,.42f),At(987,660,-.06f),39);
            Inspect("bridgeA",At(1047,643,14),At(1030,661),51);
            Inspect("walkway",At(650,500,1.59f),At(647,500,0),53);
            Inspect("brickEdge",At(791,545,1.9f),At(795,549,.2f),51);
            Inspect("towerB",At(707,543,12),At(692,545,12),79);
            Inspect("riverE",At(1121,444,4.1f),At(1122,496,1.2f),64);
            Inspect("glassAbove",At(774,739,30),At(747,739,11),62);
            Inspect("gymGreen",At(513,800,87),At(513,799.9f),42);
            Inspect("gymWest",At(468,796,24),At(468,795.9f),50);
            Inspect("gymEast",At(552,796,24),At(552,795.9f),50);
            Inspect("gymWalk",At(547,801,1.91f),At(520,804.8f,1.54f),60);
            Inspect("standRoad",At(310,758,9),At(336,758,2.8f),42);
            Inspect("standA",At(322,706,3),At(330,716,1.8f),53);
            Inspect("standB",At(322,810,3),At(330,800,1.8f),53);
            Inspect("standGlass",At(322,766,2),At(334,758,2.1f),55);
            Inspect("sportMap",At(386,755,239),At(386,755.1f,0),57);
            Inspect("sportOuter",At(275,842,32),At(337,855,2.8f),50);
            Inspect("driveGate",At(514,877,3.6f),At(512,847,2.5f),50);
            Inspect("driveOver",At(506,899,48),At(506,862,0),53);
            Inspect("newLawn",At(357.51f,675.91f,53.6f),At(357.51f,676.01f,0),53);
            Inspect("lawnDetail",At(349.12f,678.56f,2.102f),At(357.71f,672f,1.085f),52);
            Inspect("fieldSouth",At(401,832,112),At(401,832.1f,0),46);
            Inspect("fieldAccess",At(461.84f,799,2.13f),At(453,798,1.22f),61);
            Inspect("courtLink",At(303.13f,648.06f,4.27f),At(314.5f,641.28f,1.41f),37);
            Inspect("courtEnd",At(323.06f,646.31f,1.81f),At(314.5f,640.96f,1.64f),41);
            Inspect("courtReturn",At(303.13f,649.56f,11.41f),At(315.22f,647.53f,1.57f),52);
            Inspect("courtStreet",At(303.14f,645.51f,2.1f),At(314.5f,646,1.125f),51);
            Inspect("courtField",At(373.6f,642,108.72f),At(373.6f,641.9f,0),56);
            Inspect("fieldCorner",At(440,876,39),At(420,843,3.51f),53);
            Inspect("fieldGate",At(464.1f,695,2),At(452,695.99f,1.22f),60);
            Inspect("courtNet",At(400,648.07f,7.91f),At(414,629,1.28f),55);
            Inspect("fitness",At(395,646,26),At(354,667,1.89f),53);
            Inspect("cameraLens",At(429,833,24),At(440,842,22.94f),34);
            Inspect("shortArcade",At(980,516,81),At(895,574,.91f),48);
            Inspect("diningSite",At(816,827,70),At(827,730,1),49);
            Inspect("storeHeart",At(850.79f,711.47f,1.71f),At(854.77f,710.72f,1.542f),46);
            Inspect("storeSide",At(848.91f,717.89f,2.19f),At(859.2f,711.84f,2.33f),46);
            Inspect("storeAir",At(844,723,17),At(863.5f,712,1.7f),47);
            Inspect("diningBack",At(812,692,5.44f),At(822,714,4.754f),43);
            Inspect("storeFront",At(845,712,2.57f),At(861,712,2.48f),49);
            Inspect("lakeBirds",At(808.67f,675,1.49f),At(808.53f,667.4f,.05f),36);
            Inspect("lakeBird",At(804.55f,668.02f,.586f),At(807,666.96f,.192f),38);
            Inspect("lakeWest",At(690,664,1.05f),At(693,668,.26f),36);
            Inspect("lakeSteps",At(799.8f,669.3f,2.26f),At(808,667,.12f),38);
            Inspect("cedarBank",At(811,679,2.71f),At(813,655,6.2f),53);
            Inspect("cedarDetail",At(820,660,2.08f),At(813,655,4.6f),64);
            Inspect("cedarWalk",At(302,420,2.4f),At(317,457,5.85f),52);
            Inspect("nearDisplay",At(763,285,2.15f),At(756,309,5.37f),44);
            Inspect("northPlaza",At(791,261,92),At(791,493,1),40);
            Inspect("northGateAxis",At(791,202,65),At(791,440,2),42);
            Inspect("gatePlan",At(791,292,91),At(791,292.08f,0),51);
            Inspect("flagPlan",At(791,402,79),At(791,402.1f,0),47);
            Inspect("gateFloor",At(773,276,1.9f),At(773,308,.16f),55);
            Inspect("flagTurn",At(773.72f,386,2.23f),At(773.27f,409,.17f),60);
            Inspect("plantPlan",At(791,478,161),At(791,478.01f,0),54);
            Inspect("plantEntry",At(791,416,2.12f),At(797,474,3.7f),65);
            Inspect("plantSide",At(744,503,2.23f),At(778,440,1.65f),59);
            Inspect("studentDoor",At(700.5f,809.9f,2.28f),At(700.5f,796,2.47f),56);
            Inspect("serviceAngle",At(703.61f,804.52f,1.87f),At(700.5f,797.28f,2.25f),46);
            Inspect("communityYard",At(697.91f,805.7f,1.822f),At(700.49f,812.22f,1.116f),39);
            Inspect("studentLobby",At(699.5f,802.6f,2.16f),At(700.7f,797,1.98f),59);
            Inspect("studentSign",At(700.5f,804.5f,1.96f),At(700.5f,812.22f,1.06f),47);
            Inspect("studentLane",At(691,807.6f,2.15f),At(707,805,1.7f),65);
            Inspect("studentTop",At(699,803,34),At(699,802.95f,0),49);
            Inspect("trainingA",At(710,498,17),At(681,481,10.5f),55);
            Inspect("trainingB",At(699.36f,544.87f,2.22f),At(687,544.63f,3.48f),55);
            Inspect("trainingTop",At(699,499,108),At(657,524,0),55);
            Inspect("riverPlan",At(1085,470,244),At(1084.9f,470,0),52);
            Inspect("riverSweep",At(1236,472,127),At(929,475,1.3f),49);
            Inspect("curvedRoof",At(1078,478,17),At(1018,471,21),53);
            Inspect("roofClose",At(1041,478,24),At(1030,467,19),61);
            Inspect("schoolPlan",At(1228,470,92),At(974,475,1),50);
            Inspect("classEnd",At(1096,468.5f,2.28f),At(1077,468.5f,2.98f),51);
            Inspect("classClose",At(1082,470.5f,2),At(1074,468.6f,2.14f),58);
            Inspect("classEndA",At(1063,313.59f,15),At(1041,322,2.17f),59);
            Inspect("classEndE",At(1076.9f,623.33f,15),At(1049,618,2.91f),53);
            Inspect("riverWalk",At(1109.8f,469,2.11f),At(1106,431,1.48f),62);
            Inspect("riverStrip",At(1153,537,59),At(1092,493,1),55);
            Inspect("diningFront",At(765.8f,749.42f,2.24f),At(748.82f,739.23f,4.7f),51);
            Inspect("diningClose",At(761f,749f,6.947f),At(751f,740.12f,6.499f),48);
            Inspect("shedNear",At(502,797.52f,1.85f),At(510,803.8f,1.66f),58);
            var dusk=cam.GetComponent<CampusEvening>();
            if(dusk){
                dusk.Show(true);
                foreach(var shot in Points)Inspect(shot.id+"_evening",shot.eye,shot.target,shot.fov);
                Inspect("diningFrontNight",At(765.8f,749.42f,2.24f),At(748.82f,739.23f,4.7f),51);
                Inspect("diningCloseNight",At(761f,749f,6.947f),At(751f,740.12f,6.499f),48);
                Inspect("shedNearNight",At(502,797.52f,1.85f),At(510,803.8f,1.66f),58);
                Inspect("storeDusk",At(848.92f,712.58f,1.87f),At(861,711.6f,2.48f),47);
                Inspect("northNight",At(791,236,2.31f),At(791,261,1.37f),47);
                Inspect("gateInterior",At(791,281,2.31f),At(791,261,1.37f),47);
                Inspect("yardNight",At(697.91f,805.7f,1.822f),At(700.49f,812.22f,1.116f),39);
                Inspect("sideNight",At(703.61f,804.52f,1.87f),At(700.5f,797.28f,2.25f),46);
                Inspect("throughGlass",At(700.34f,798.51f,2.09f),At(700.51f,793.7f,1.27f),63);
                Inspect("stepsNight",At(699.1f,801,2.04f),At(700.5f,795,1.87f),57);
                Inspect("avenueNight",At(791,313,2),At(791,396,3.4f),49);
            }
        }finally {
            var dusk=cam.GetComponent<CampusEvening>();
            if(dusk)dusk.Show(false);
            RenderTexture.active=oldTarget;cam.targetTexture=old.targetTexture;
            cam.transform.SetPositionAndRotation(old.position,old.rotation);
            cam.fieldOfView=old.fieldOfView;cam.nearClipPlane=old.nearClipPlane;
            QualitySettings.shadowDistance=shadow;
            rt.Release();UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(image);
        }
        Debug.Log("CAMPUS_SITE_VIEWS_OK");
    }
}
