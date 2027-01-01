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

    public static void CheckRoadLights()=>RoadLampPhotos("Logs/","rl",1584);
    public static void ProofRoadLights()=>RoadLampPhotos("实机预览/路灯夜景/","",2560);
    static void RoadLampPhotos(string folder,string prefix,int w){
        NightPhotos(folder,prefix,w,false,Photo=>{
            Photo("Wenyuan",At(535,605,9),At(535,493,4),58);
            Photo("Training",At(535,437,2.2f),At(535,478,3),61);
            Photo("Bend",At(544,301,9),At(622,301,3),57);
            Photo("North",At(910,301,4),At(987,301,3),61);
            Photo("Wenjin",At(388,518,4),At(483,518,3),54);
            Photo("Park",At(692,630,16),At(571,633,3),61);
            Photo("Gym",At(565,700,6),At(565,764,3),57);
            Photo("Court",At(467,649,6),At(390,649,2),61);
            Photo("Tianjian",At(461,789,6),At(461,712,2),55);
            Photo("Admin",At(699,553,7),At(701,489,2),58);
            Photo("Bridge",At(679,698,6),At(679,631,3),60);
            Photo("Yuying",At(1026,740,4),At(1026,827,2),60);
            Photo("Tianze",At(679,710,4),At(679,804,2),57);
            Photo("Dorms",At(611,807,4),At(763,807,2),56);
            Photo("Track",At(507,796,2.2f),At(554,796,3),64);
            Photo("Lecture",At(1025,637,6),At(933,631,2),57);
            Photo("Crossing",At(583,658,48),At(529,621,0),66);
            Photo("CampusWest",At(585,879,148),At(551,566,2),58);
            Photo("Plaza",At(852,638,9),At(925,627,2),58);
            Photo("CourtNorth",At(336,364,7),At(471,364,3),57);
            Photo("EastDorm",At(1110,758,6),At(953,758,3),57);
            Photo("Dining",At(692,768,4),At(760,768,3),59);
            Photo("Staff",At(461,798,7),At(554,797,3),55);
            Photo("NorthBridge",At(1032,690,5),At(1032,639,2),56);
            Photo("Forest",At(894,611,54),At(1042,641,0),56);
            Camera.main.GetComponent<CampusEvening>().Show(false);
            Photo("Day",At(535,605,9),At(535,493,4),58);
        });
        Debug.Log("CAMPUS_LAMP_PHOTOS "+prefix);
    }
}
