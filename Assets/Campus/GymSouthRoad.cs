using UnityEngine;
using static CampusViews;

// Survey Z increases towards the south. Both road edges and footways translate
// together. Taper the displacement on the returns, keeping the buildings fixed.
public static class GymSouthRoad {
    public const float North=1.75f;
    public const float WalkEnd=803.33f-North;
    public const float WallZ=817.25f;
    public static float Offset(float x,float z){
        if(x<=463 || x>=563 || z<=789 || z>=812.95f)return 0;
        return North*Mathf.Min(Mathf.InverseLerp(789,792.67f,z),Mathf.InverseLerp(812.95f,803.33f,z));
    }

    // Match each full paver to the cut stones. Only the short return rows
    // change depth, leaving the module and joint width of the long run intact.
    public static void FitPaver(ref Matrix4x4 m){
        float x=727+m.m03/Scale;
        if(x<=463 || x>=563)return;
        float z=561-m.m23/Scale;
        if(z<788.5f || z>813.45f)return;
        float half=m.m22*.5f/Scale;
        float near=Offset(x,z-half),far=Offset(x,z+half);
        m.m23+=(near+far)*.5f*Scale;
        m.m22+=(near-far)*Scale;
    }
}
