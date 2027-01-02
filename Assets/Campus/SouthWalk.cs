using UnityEngine;
using static CampusViews;

// Shared stationing in east / south survey coordinates. Leave the original
// central gate square open, and break the east run at the locker forecourt.
public static class SouthWalk {
    public const float West=584.30f, PlazaWest=759.816f, PlazaEast=818.184f, East=1123.31f;
    public const float LockerWest=945.068f, LockerEast=950.932f;
    public const float Width=2f/CampusViews.Scale, EdgeWest=848.09f, EdgeEast=848.29f;
    public const float Level=.100f;
    public static bool OnConcrete(Vector3 point){
        float z=561f-point.z/Scale;
        if(z<841.1f||z>EdgeEast+.3f)return false;
        float x=727f+point.x/Scale;
        return (x>=West&&x<=PlazaWest&&z<=EdgeWest+.3f)||(x>=PlazaEast&&x<=East);
    }
    public static bool Replaces(Vector3 point,float margin=0){
        if(point.z> -257 || point.z< -261)return false;
        float x=727f+point.x/Scale,z=561f-point.z/Scale;
        bool west=x>=West-margin && x<=PlazaWest+margin;
        if(!west&&(x<PlazaEast-margin || x>East+margin))return false;
        float edge=west?EdgeWest:EdgeEast;
        return z>=edge-margin && z<=edge+Width+margin;
    }
}
