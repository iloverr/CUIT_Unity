using UnityEngine;
using System;
using static CampusViews;
using static UnityEngine.Mathf;

// Quarter-unit samples from the original walk survey, in signed millimetres.
// Keep the base immutable. Small scene-specific edits are applied to a private copy.
public sealed class CampusWalk {
    public const int Width=3421,Depth=2637;
    public const float Eye=1.65f;
    public const int Closed=short.MinValue;
    readonly byte[] floor;
    // The measured grid ended at z=230. Keep its offsets stable for the original
    // shrub indices, with a small, closed-by-default strip for the lake walk.
    const int NorthRows=40;
    readonly byte[] shore=new byte[NorthRows*Width*2];
    [Serializable] public struct Patch {
        public Vector3 center;
        public Vector2 halfSize;
        public float heading;
        public bool round,overwrite;
        public int mm;
    }
    public CampusWalk(TextAsset elevations, Patch[] changes, int[] reopened) {
        if(!elevations)throw new ArgumentNullException(nameof(elevations));
        floor=elevations.bytes;
        for(int i=1;i<shore.Length;i+=2)shore[i]=128;
        if(floor.Length!=Width*Depth*2)throw new InvalidOperationException("Walk grid size");
        for(int k=0;k<floor.Length;k+=2)
            if(floor[k]==30&&floor[k+1]==0)floor[k]=111;
        if(reopened!=null)foreach(var i in reopened){
            if(i<0||i>=Width*Depth)throw new InvalidOperationException("Invalid landscape patch");
            int x=i%Width,z=i/Width;
            int h=(x>=1526&&x<=1763&&z>=2268&&z<=2291)?46:-9;
            floor[i*2]=unchecked((byte)h);floor[i*2+1]=unchecked((byte)(h>>8));
        }
        if(changes!=null)foreach(var patch in changes)Apply(patch);
    }
    static int Column(float x)=>RoundToInt((x-305)*4);
    static int Row(float z)=>RoundToInt((z-230)*4);
    void Apply(Patch patch) {
        var s=patch.halfSize;
        float a=patch.heading*Deg2Rad,cs=Cos(a),sn=Sin(a);
        int u=Column(727+patch.center.x/Scale),v=Row(561-patch.center.z/Scale);
        var uSize=CeilToInt((s.x*Abs(cs)+s.y*Abs(sn))*4/Scale)+1;
        var vSize=CeilToInt((s.y*Abs(cs)+s.x*Abs(sn))*4/Scale)+1;
        for(int j=Max(-NorthRows,v-vSize);j<=Min(Depth-1,v+vSize);j++)
        for(int i=Max(0,u-uSize);i<=Min(Width-1,u+uSize);i++){
            var delta=At(i*.25f+305,j*.25f+230)-patch.center;
            float dx=(delta.x*cs-delta.z*sn)/s.x,dz=(delta.z*cs+delta.x*sn)/s.y;
            if(patch.round ? dx*dx+dz*dz>1 : Abs(dx)>1||Abs(dz)>1)continue;
            var dst=j<0?shore:floor;
            int k=2*((j<0?NorthRows+j:j)*Width+i);
            if(patch.overwrite || patch.mm==Closed || (dst[k]==0 && dst[k+1]==128)){
                dst[k]=unchecked((byte)patch.mm);
                dst[k+1]=unchecked((byte)(patch.mm>>8));
            }
        }
    }
    public static float LibraryRoadZ(float x){
        if(x<791)return 638f+7f*Pow(Clamp01((x-701)/79),1.27f);
        if(x<884)return 645f-18.4f*Pow(Clamp01((x-802)/82),1.4f);
        return 626.6f+1.25f*Clamp01((x-884)/36);
    }
    public static float CourtEdge(float z){
        float t=Clamp((z-383)/10.75f,-1,1);
        return 623.75f+5.48f*Pow(Max(0,1-t*t),.72f);
    }
    public static float CourtSide(float x){
        float u=Clamp01((x-632.6f)/18.4f);
        return 393.75f-2.68f*Sin(PI*u)*(.68f+.65f*u);
    }
    public float Height(float x,float z,bool upper=false){
        int i=Column(x),j=Row(z);
        if(i<0||i>=Width||j< -NorthRows||j>=Depth)return -99;
        if(j<0){
            int idx=2*((NorthRows+j)*Width+i);
            return unchecked((short)(shore[idx]|shore[idx+1]<<8))*.001f;
        }
        // Stay on the level reached from the previous step. The court below has
        // independent ground samples, including the piers and the planting beds.
        if(upper && z>393.23f && x>626.72f && x<630.62f){
            float dx=x-628.42f,dz=z-394.7f;
            float along=.970296f*dx+.241922f*dz,into=.970296f*dz-.241922f*dx;
            if(into<-.49f || (into<2.62f && (into>1.5f?Abs(along)<1.09f:along>-.35f&&along<.18f)))return 4.32f;
        }
        if(upper && x>=CourtEdge(z)+.4f && x<651 && z>=(x>=645.25f?367.92f:372.63f) && z<=CourtSide(x)-.4f)
            return 4.32f;
        if(upper&&Abs(x-791)<22.2f&&z>=587.8f&&z<596)return 4.32f;
        int k=(j*Width+i)*2;
        return unchecked((short)(floor[k]|(floor[k+1]<<8)))*.001f;
    }
    public bool Land(float x,float z,out Vector3 eye){
        x=Clamp(x,308,1156);z=Clamp(z,220,887);
        for(int i=0;i<=188;i++){
            float radius=i*.5f;
            for(int j=0;j<(i==0?1:32);j++){
                float u=x+Sin(j*PI/16)*radius,v=z+Cos(j*PI/16)*radius;
                float h=Height(u,v);
                if(h<=-20)continue;
                eye=At(u,v,h)+Vector3.up*Eye;
                return true;
            }
        }
        eye=Vector3.zero;
        return false;
    }
    bool TryStep(ref Vector3 eye,Vector3 move){
        var p=eye+move;
        float old=(eye.y-Eye)/Scale;
        float h=Height(727+p.x/Scale,561-p.z/Scale,old>3.1f);
        if(h<=-20||Abs(h-old)>=.46f)return false;
        p.y=h*Scale+Eye;eye=p;
        return true;
    }
    public Vector3 Advance(Vector3 eye,Vector3 offset){
        offset.y=0;
        int n=Max(1,CeilToInt(offset.magnitude/.089f));
        var step=offset/n;
        for(int i=0;i<n;i++){
            if(TryStep(ref eye,step))continue;
            if(Abs(step.x)>.000001f)TryStep(ref eye,Vector3.right*step.x);
            if(Abs(step.z)>.000001f)TryStep(ref eye,Vector3.forward*step.z);
        }
        return eye;
    }
}
