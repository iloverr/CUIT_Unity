using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using static CampusViews;

// Aerial collision for CampusFly, built from Navigation/Flight.bytes.
// The file is a 3D voxel bitset (FlightField.Build): solid rendered surfaces —
// ground, kerbs, walls, roofs, fences, railings, trunks, furniture — mark the
// voxels they pass through. Soft foliage (leaves / evergreen) is left out, as
// in the walking grid, so a camera gliding under or beside a tree is not caught
// in its canopy or hanging branches. A free-flying camera is a small box
// (Radius horizontally, HalfHeight vertically). It may only occupy positions
// where no voxel of that box is set, so it stops at walls / landings, passes
// under roofs above a road, and is not blocked by a tree that stands beside it.
// Small lips (kerbs, steps) up to MaxStep are climbed automatically.
public sealed class CampusFlight {
    public const float Radius=.25f;
    public const float HalfHeight=.25f;
    public const float MaxStep=.42f;
    public const float SubStep=.2f;

    readonly float x0,z0,step,y0,ystep;
    readonly int nx,ny,nz,layerBytes;
    readonly byte[] bits;
    long occupied;

    public bool ready{
        get{return bits!=null && nx>0 && ny>0 && nz>0 && layerBytes==(nx*ny+7)/8 && bits.Length==layerBytes*nz;}
    }
    public int Width{get{return nx;}}
    public int Height{get{return ny;}}
    public int Layers{get{return nz;}}
    public long Occupied{get{return occupied;}}
    public float Step{get{return step;}}

    public CampusFlight(TextAsset asset){
        if(!asset)return;
        using(var reader=new BinaryReader(new MemoryStream(asset.bytes))){
            nx=reader.ReadInt32();ny=reader.ReadInt32();nz=reader.ReadInt32();
            x0=reader.ReadSingle();z0=reader.ReadSingle();step=reader.ReadSingle();
            y0=reader.ReadSingle();ystep=reader.ReadSingle();
            if(nx<=0||ny<=0||nz<=0||step<=0||ystep<=0||nx>16384||ny>16384||nz>4096)return;
            if(reader.BaseStream.Length-reader.BaseStream.Position!=((nx*ny+7)/8)*(long)nz)return;
            layerBytes=(nx*ny+7)/8;
            bits=reader.ReadBytes(layerBytes*nz);
            if(bits.Length!=layerBytes*nz)return;
            for(int k=0;k<nz;k++){
                int off=k*layerBytes;
                for(int b=0;b<layerBytes;b++){
                    byte v=bits[off+b];
                    while(v!=0){occupied++;v&=(byte)(v-1);}
                }
            }
        }
    }

    // Number of set voxels whose cell centre lies inside the camera box at p
    // (0 = free). Sampling voxel centres keeps a marked surface within half a
    // voxel of the real geometry instead of expanding every thin fence, gate
    // edge or railing out to the far face of its cell, which used to wall off
    // routes that pass close to such objects.
    public int Overlap(Vector3 p){
        if(!ready)return 0;
        float sx=p.x/Scale+727f,sz=561f-p.z/Scale;
        float r=Radius/Scale;
        int i0=Max(0,CeilToInt((sx-r-x0)/step-.5f)),i1=Min(nx-1,FloorToInt((sx+r-x0)/step-.5f));
        int j0=Max(0,CeilToInt((sz-r-z0)/step-.5f)),j1=Min(ny-1,FloorToInt((sz+r-z0)/step-.5f));
        int k0=Max(0,CeilToInt((p.y-HalfHeight-y0)/ystep-.5f)),k1=Min(nz-1,FloorToInt((p.y+HalfHeight-y0)/ystep-.5f));
        if(i0>i1||j0>j1||k0>k1)return 0;
        int count=0;
        for(int k=k0;k<=k1;k++){
            int off=k*layerBytes;
            for(int j=j0;j<=j1;j++){
                int baseIdx=j*nx;
                for(int i=i0;i<=i1;i++){
                    int idx=baseIdx+i;
                    if((bits[off+(idx>>3)]&(1<<(idx&7)))!=0)count++;
                }
            }
        }
        return count;
    }

    // Highest occupied voxel top (world metres) in the column under p; for
    // inspection / diagnostics only. Collision itself is Overlap.
    public float Top(float wx,float wz){
        if(!ready)return float.NegativeInfinity;
        float sx=wx/Scale+727f,sz=561f-wz/Scale;
        int i=FloorToInt((sx-x0)/step),j=FloorToInt((sz-z0)/step);
        if(i<0||j<0||i>=nx||j>=ny)return float.NegativeInfinity;
        int idx=j*nx+i,b=idx>>3;int m=1<<(idx&7);
        for(int k=nz-1;k>=0;k--){
            if((bits[k*layerBytes+b]&m)!=0)return y0+(k+1)*ystep;
        }
        return float.NegativeInfinity;
    }

    // 0 when free; the overlap count (>0.001) when embedded.
    public float Penetration(Vector3 p){return Overlap(p);}
    public bool Fits(Vector3 p){return Overlap(p)==0;}

    Vector3 Sub(Vector3 p,Vector3 d){
        if(d==Vector3.zero)return p;
        var q=p+d;
        int op=Overlap(p);
        if(op>0){
            // Blocked start (inspection preset inside something): allow moves that
            // do not increase the overlap, trying the full move first then axes.
            int oq=Overlap(q);
            if(oq<=op)return q;
            int ob=op;
            if(d.x!=0){var s=p+new Vector3(d.x,0,0);int os=Overlap(s);if(os<=ob){p=s;ob=os;}}
            if(d.z!=0){var s=p+new Vector3(0,0,d.z);int os=Overlap(s);if(os<=ob){p=s;ob=os;}}
            if(d.y!=0){var s=p+new Vector3(0,d.y,0);int os=Overlap(s);if(os<=ob){p=s;ob=os;}}
            return p;
        }
        if(Overlap(q)==0)return q;
        bool horizontal=Abs(d.x)+Abs(d.z)>1e-6f;
        // Slide along one axis: keep the free axis when a diagonal move clips a wall.
        if(horizontal){
            bool fx=false,fz=false;
            Vector3 sx=p,sy=p;
            if(d.x!=0){sx=p+new Vector3(d.x,0,0);fx=Overlap(sx)==0;}
            if(d.z!=0){sy=p+new Vector3(0,0,d.z);fz=Overlap(sy)==0;}
            if(fx&&fz)return Abs(d.x)>=Abs(d.z)?sx:sy;
            if(fx)return sx;
            if(fz)return sy;
        }
        // Lip: raise the camera a little at a time (kerbs, steps, low plinths).
        if(horizontal){
            for(float lift=.06f;lift<=MaxStep+.0001f;lift+=.06f){
                var lifted=p+new Vector3(0,lift,0);
                if(Overlap(lifted)>0)break;
                var full=q+new Vector3(0,lift,0);
                if(Overlap(full)==0)return full;
                if(d.x!=0){var sx=lifted+new Vector3(d.x,0,0);if(Overlap(sx)==0)return sx;}
                if(d.z!=0){var sz=lifted+new Vector3(0,0,d.z);if(Overlap(sz)==0)return sz;}
            }
        }
        return p;
    }

    public Vector3 Advance(Vector3 from,Vector3 delta){
        if(!ready)return from+delta;
        float dist=delta.magnitude;
        if(dist<.00001f)return from;
        int steps=Max(1,CeilToInt(dist/SubStep));
        var d=delta/steps;
        var p=from;
        for(int k=0;k<steps;k++)p=Sub(p,d);
        return p;
    }
}
