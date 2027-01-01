using UnityEngine;
using static UnityEngine.Mathf;

// The original survey places a second set of stripes only a metre beyond the
// near crossing. Work from the original mesh on every pass, retaining its kerb lines.
public static partial class CampusBuild {
    static void GateApproaches(Transform campus,Transform group,Entry markings){
        var t=LocalFrame("北门 · 进出车道与分流岛",group,791,300);
        CampusCut.Carve(Original(campus,markings),Read<Mesh>("Meshes/"+markings.id+".asset"),t,
            markings.id+"_approach",BoxLimits(-22,-.04f,-17.1f,-14.44f,.2f,-12.91f),
            BoxLimits(14,-.04f,-17.1f,21.56f,.2f,-12.91f));
        var g=new GardenMesh();
        const int ivory=0xf2efde;
        Vector3 Pt(float x,float south)=>V(x-791,.014f,300-south);
        void Stripe(Vector3 p,Vector3 q,float width){
            var w=Vector3.Cross(Y,(q-p).normalized)*(width*.5f);
            g.Quad("paint",ivory,p-w,q-w,q+w,p+w);
        }
        void Direction(float x,float south,float dx,float ds,float bend=0){
            var b=Pt(x,south);
            var along=V(dx,0,-ds); var across=Vector3.Cross(Y,along);
            var end=b+along*2.63f;
            Stripe(b,end,.24f);
            if(bend!=0){
                var take=across*bend;
                var turn=end+along*.117f;
                Stripe(turn,turn+take*.963f,.24f);
                end=turn+take*.963f;
                along=take; across=Vector3.Cross(Y,along);
            }
            var tip=end+along*1.59f;
            g.Triangle("paint",ivory,end-across*.495f,tip,end+across*.495f);
        }
        // The west lane enters through the gates. The east lane carries two
        // departing files, which line up clear of the sliding gates and manholes.
        Direction(773,287.57f,0,1);
        Direction(807.07f,289.08f,0,-1);Direction(810.93f,289.08f,0,-1);
        Stripe(Pt(809,268.04f),Pt(809,282.07f),.157f);
        Stripe(Pt(768.69f,267.28f),Pt(768.69f,275.41f),.146f);
        Stripe(Pt(775.24f,267.28f),Pt(775.24f,275.41f),.146f);
        Stripe(Pt(809,290.73f),Pt(809,293.85f),.157f);
        Stripe(Pt(769.29f,294.01f),Pt(776.71f,294.01f),.249f);
        foreach(float x in new[]{763.78f,818.22f})for(int i=-2;i<=2;i++)
            Stripe(Pt(x-1.81f,301+i*1.278f),Pt(x+1.81f,301+i*1.278f),.606f);
        Direction(773,316.01f,0,1);
        Direction(809,320.31f,0,-1);
        Direction(809,392.99f,0,-1);
        Direction(774.56f,400.91f,0,1,-1);
        Direction(806.25f,411.88f,1,0,-1);
        Direction(752.03f,411.88f,1,0);
        // Hatch the taper next to the left turn. Analytic clipping keeps every
        // band inside the triangle and leaves the narrow blue edge visible.
        Vector3 Island(float u,float v)=>Pt(769.37f+u*3.23f,400.01f+v*7.86f);
        var a=Island(0,0);var b=Island(1,1);var c=Island(0,1);
        Stripe(a,b,.141f);Stripe(b,c,.141f);Stripe(c,a,.141f);
        for(int i=1;i<=10;i++){
            float cut=i*.14f;
            float k=Max(0,(cut-1)*1.92f);
            float stop=cut/1.52f;
            Stripe(Island(k,Min(1,cut)),Island(stop,stop),.237f);
        }
        g.Place(t,"North_Approaches",false);

        var court=LocalFrame("北广场 · 步道石材收边",group,791,420);
        var tiles=new GardenMesh();
        // Both sides follow the existing bevelled edge of the curved path.
        for(int d=-1;d<=1;d+=2){
            float Z(float x)=>2.67f-.168f*Clamp01((x-8.377f)/1.123f);
            Vector3 P(float x,float f)=>V(x*d,.0305f,f*Z(x));
            for(int i=0;i<9;i++)for(int j=0;j<4;j++){
                float lo=2.69f+(i==0?0:.923f+.803f*(i-1))+.004f;
                float hi=2.69f+(i==8?6.81f:.923f+.803f*i)-.004f;
                float x=d==1?lo:hi,xx=d==1?hi:lo;
                float near=.25f*j+.0016f,far=.25f*(j+1)-.0016f;
                tiles.Stone("slab",0xd8d4cc,P(x,far),P(xx,far),P(xx,near),P(x,near),
                    Y,.102f,.0038f,.972f+.046f*Sin(9.64f*i+j*3.41f+d));
            }
        }
        tiles.Place(court,"North_Threshold",false);
    }
}
