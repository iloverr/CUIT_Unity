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
    public const float SubStep=.6f;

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

    // Work in cell coordinates (+Z points south). Expand each occupied cell
    // by the camera box, then clip the whole movement segment against it.
    Vector3 Grid(Vector3 p)=>new Vector3((727f+p.x/Scale-x0)/step,
        (p.y-y0)/ystep,(561f-p.z/Scale-z0)/step);
    Vector3 Extents=>new Vector3(Radius/(step*Scale),HalfHeight/ystep,Radius/(step*Scale));

    static bool Slab(float p,float d,float lo,float hi,int axis,
                     ref float enter,ref float exit,ref int hit){
        if(d==0)return p>=lo&&p<=hi;
        float a=(lo-p)/d,b=(hi-p)/d;
        if(d<0){float tmp=a;a=b;b=tmp;}
        if(a>enter){enter=a;hit=axis;}
        exit=Min(exit,b);
        return enter<=exit;
    }

    int Query(Vector3 start,Vector3 end,out float fraction,out int axis){
        fraction=1;axis=-1;
        if(!ready)return 0;
        var a=Grid(start);var b=Grid(end);var d=b-a;var r=Extents;
        var lo=Vector3.Min(a,b)-r;var hi=Vector3.Max(a,b)+r;
        int i0=Max(0,FloorToInt(lo.x)),i1=Min(nx-1,FloorToInt(hi.x));
        int j0=Max(0,FloorToInt(lo.z)),j1=Min(ny-1,FloorToInt(hi.z));
        int k0=Max(0,FloorToInt(lo.y)),k1=Min(nz-1,FloorToInt(hi.y));
        int count=0;
        for(int k=k0;k<=k1;k++)for(int j=j0;j<=j1;j++)for(int i=i0;i<=i1;i++){
            int idx=j*nx+i;
            if((bits[k*layerBytes+(idx>>3)]&(1<<(idx&7)))==0)continue;
            float enter=float.NegativeInfinity,exit=fraction;
            int hit=-1;
            if(!Slab(a.x,d.x,i-r.x,i+1+r.x,0,ref enter,ref exit,ref hit)||
               !Slab(a.y,d.y,k-r.y,k+1+r.y,1,ref enter,ref exit,ref hit)||
               !Slab(a.z,d.z,j-r.z,j+1+r.z,2,ref enter,ref exit,ref hit)||exit<0)continue;
            count++;
            fraction=Max(0,enter);axis=hit;
        }
        return count;
    }

    public int Overlap(Vector3 p)=>Query(p,p,out _,out _);
    bool Clear(Vector3 p,Vector3 q)=>Query(p,q,out _,out _)==0;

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

    // Only presets / mode switches can start embedded. Recover once instead
    // of allowing successive moves through cells with equal overlap counts.
    public Vector3 SafeStart(Vector3 p){
        if(Fits(p))return p;
        for(int ring=1;ring<=16;ring++){
            for(int y=1;y>=-1;y--)for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++){
                if(x==0&&y==0&&z==0)continue;
                var q=p+new Vector3(x,y,z).normalized*(ring*.125f);
                if(Fits(q))return q;
            }
        }
        // Deep in a solid preset, search vertically as far as the field ceiling.
        for(float h=p.y+2;h<y0+nz*ystep+HalfHeight;h+=ystep){
            var q=new Vector3(p.x,h,p.z);
            if(Fits(q))return q;
        }
        return new Vector3(p.x,y0+nz*ystep+HalfHeight+.01f,p.z);
    }

    Vector3 Slide(Vector3 p,Vector3 d){
        for(int n=0;n<3;n++){
            if(Query(p,p+d,out float t,out int axis)==0)return p+d;
            if(axis<0)return p;
            // Stop just outside contact. Preserve all motion parallel to it,
            // including ascent/descent against a facade.
            float travel=Max(0,t-.001f/Max(.001f,Abs(d[axis])));
            p+=d*travel;
            d*=1-travel;
            if(axis!=1&&d.y==0&&!Clear(p,p-Vector3.up*MaxStep)){
                var up=p+Vector3.up*MaxStep;
                if(Clear(p,up)&&Clear(up,up+d)){
                    var q=up+d;
                    Query(q,q-Vector3.up*MaxStep,out float drop,out _);
                    return q-Vector3.up*Max(0,MaxStep*drop-.001f);
                }
            }
            d[axis]=0;
            if(d.sqrMagnitude<1e-10f)break;
        }
        return p;
    }

    public Vector3 Advance(Vector3 from,Vector3 delta){
        if(!ready)return from+delta;
        var p=SafeStart(from);
        int steps=Max(1,CeilToInt(delta.magnitude/SubStep));
        var d=delta/steps;
        for(int k=0;k<steps;k++){
            var q=Slide(p,d);
            if(!Fits(q)||q==p)break;
            p=q;
        }
        return p;
    }
}
