using UnityEngine;
using System;
using static UnityEngine.Mathf;
using static CampusViews;
using Model=System.ValueTuple<UnityEngine.Mesh,UnityEngine.Material[]>;

public static partial class CampusBuild {
    // Low branching ornamental trees, clipped to an oval envelope. The planted rows lie
    // on the two halves of the original flag court and never replace the walk survey.
    static (Model,Model) ClippedCrown(int variant){
        random=new System.Random(478312+variant*31);
        int tint=new[]{0x754339,0x68423a,0x485a30,0x405837,0x52632f}[variant];
        int young=new[]{0x965145,0x873e36,0x62733d,0x657742,0x757f3a}[variant];
        int baseTone=new[]{0x413829,0x413226,0x283e22,0x2b4427,0x303e26}[variant];
        var near=new GardenMesh();var far=new GardenMesh();
        var centre=Y*1.912f;
        foreach(var g in new[]{near,far}){
            Footing(g,Vector3.zero,.765f,variant);
            g.Stem("bark",0x735641,-Y*.09f,Y*.92f,.114f,.075f,7);
            g.Stem("bark",0x70584a,Y*.814f,centre,.08f,.031f,6);
            for(int i=0;i<7;i++){
                var n=Radial(variant*.75f+2.4f*i);
                var elbow=Y*.923f+n*.429f;
                g.Stem("bark",0x64503c,Y*.487f,elbow,.064f,.046f,5);
                g.Stem("bark",0x634f38,elbow,n*1.133f+Y*1.733f,.045f,.013f,5);
            }
            var phi=F(0,3);
            Vector3 Core(float a,float h){
                float k=1+.041f*Cos(a*4+phi)+.028f*Sin(9*a+h);
                return centre+Radial(a)*Pow(Abs(Cos(h)),.799f)*k*1.595f+Y*Sin(h)*1.197f;
            }
            int segments=g==near?12:8;
            for(int j=0;j<segments;j++){
                float u=j*2*PI/segments,v=(j+1)*2*PI/segments;
                for(int k=0;k<6;k++){
                    float lo=PI*(k/6f-.5f),hi=lo+PI/6;
                    g.Quad("evergreen",k<3?baseTone:tint,Core(u,lo),Core(v,lo),Core(v,hi),Core(u,hi),.483f+.069f*k,1.14f);
                }
            }
        }
        for(int k=0;k<131;k++){
            float a=k*2.39996f+variant;
            float h=Asin(Lerp(-.925f,.999f,(k+.5f)/131));
            var d=Radial(a);var s=Vector3.Cross(d,Y);
            var n=(d*Cos(h)+Y*Sin(h)).normalized;
            var v=Y*Cos(h)-d*Sin(h);
            var p=centre+d*Pow(Cos(h),.81f)*F(1.565f,1.751f)+Y*Sin(h)*F(1.063f,1.25f);
            float gain=.81f+.454f*n.y+F(.026f,.318f);
            int color=k%7==0?young:tint;
            near.Spray(p,s*.46f,v*.426f,n,color,k%3,gain);
            if(k%3==0)far.Spray(p,s*.679f,v*.651f,n,color,k%3,gain*1.073f);
            for(int j=0;j<8;j++){
                var origin=p+s*F(-.248f,.254f)+v*F(-.219f,.204f);
                var delta=n*F(.077f,.189f)+Y*F(-.104f,.112f)+v*F(-.074f,.065f);
                Leaf(near,origin,delta,(s+v*F(-.74f,.81f))*.042f,j%4==0?young:tint,gain*F(.74f,1.41f));
            }
        }
        return (near.Asset("Oval_"+variant+"_Detail"),far.Asset("Oval_"+variant+"_Far"));
    }
    static void PlazaLight(Transform parent,float x,float z){
        var t=Spot("北广场高杆灯",parent,At(x,z)/Scale);
        var g=new GardenMesh();
        const int silver=0xdedfd9;
        g.Stem("granite",0x9a9c91,-Y*.062f,Y*.221f,.384f,.368f,8,true);
        g.Stem("alloy",0x979a99,Y*.18f,Y*.269f,.329f,.329f,10,true);
        g.Stem("paintedSteel",silver,Y*.224f,Y*12.72f,.139f,.061f,10);
        g.Stem("frame",0x606871,Y*12.512f,Y*12.711f,.23f,.227f,12,true);
        g.Stem("paintedSteel",silver,Y*12.68f,Y*13.421f,.052f,.019f,8,true);
        for(int j=0;j<5;j++){
            var d=Radial(j*PI*.4f);
            var right=Vector3.Cross(d,Y);
            var a=Y*12.55f+d*.106f;
            var b=Y*12.681f+d*.579f;
            g.Beam("frame",0x626869,a,b,.065f,.072f);
            g.Oriented("paintedSteel",silver,b,right*.124f,(Y-d*.386f)*.074f,(d+Y*.386f)*.242f);
            g.Oriented("opal",0xeff0e6,b-.091f*Y+X*.006f,right*.104f,(Y-d*.386f)*.017f,(d+Y*.386f)*.206f);
        }
        g.Place(t,"Plaza_Mast");
    }

    static void NorthPlanting(Transform group,CampusNursery nursery){
        var site=LocalFrame("北广场 · 实拍绿化",group,727,561);
        var avenue=Add("校门内侧常绿乔木",site);
        var rows=Add("两翼成行绿植",site);
        var edge=Add("弧形花境",site);
        var around=Add("图书馆前绿带",site);
        var shaped=new (Model,Model)[5];
        for(int i=0;i<5;i++)shaped[i]=ClippedCrown(i);
        random=new System.Random(97144);
        int canopy=nursery.count,oval=0,seam=0;
        var centre=At(791,479)/Scale;
        var masts=new[]{At(759,430)/Scale,At(823,430)/Scale};
        foreach(var point in masts)PlazaLight(site,727+point.x,561-point.z);
        bool BesideMast(Vector3 p)=>Min((p-masts[0]).magnitude,(p-masts[1]).magnitude)<2.04f;
        // The plan is north up. The gate photo is taken looking south.
        for(int d=-1;d<=1;d+=2){
            for(int lane=0;lane<3;lane++)for(float z=308.41f+lane*2.4f;z<407;z+=F(5.915f,7.395f)){
                float x=791+d*(27.607f+lane*6.27f+F(-.811f,.942f));
                if(x>812&&x<839&&z<313 || x<761&&z<312)continue;
                // Keep the LED face clear from the northern approach.
                bool behindScreen=x>=760&&x<767&&z<311;
                var p=At(x,behindScreen?312.62f:z)/Scale;
                nursery.Plant(avenue,p,behindScreen?3.66f:4.48f,F(.935f,1.21f)*(behindScreen?.72f:1),F(.855f,1.262f));
            }
            for(float z=311.78f;z<406;z+=F(2.414f,4.764f)){
                var p=At(791+d*F(25.112f,29.768f),z)/Scale;
                if(!nursery.Turf(p,1.203f)||!nursery.Clear(p,1.36f))continue;
                float size=F(1.67f,3.314f);
                Shrub(avenue,random.Next(2),p,V(size,F(1.042f,1.845f),size),F(0,360));seam++;
            }
            // Parallel lines of burgundy foliage south of the crossing. The two circular
            // paths, central paving and the diagonal path cut these rows into wedges.
            for(int band=0;band<10;band++){
                for(int step=0;step<14;step++){
                    float distance=13.43f+band*4.704f;
                    float north=56.08f-step*4.074f-(band%2)*1.143f;
                    float fan=1+(.038f+band*.0009f)*(north/56f);
                    var p=centre+V(d*(distance*fan+F(-.167f,.167f)),0,north+F(-.224f,.224f));
                    float r=(p-centre).magnitude;
                    if(r<33.19f||r>59.6f||Abs(p.x-centre.x)<12.1f)continue;
                    if(!nursery.Turf(p,1.808f)||!nursery.Clear(p,3.608f)||BesideMast(p))continue;
                    if(d==1 && north<distance*.289f+6.932f || d==-1 && north<6.4f && band<6)continue;
                    int kind=band<4 ? (band+(d==1?0:1))%2 : (band+1)%3+2;
                    if(band==3&&step>8)kind=2;
                    float width=F(.98f,1.106f);
                    var stem=Spot((kind<2?"紫叶灌木 ":"常绿灌木 ")+(++oval).ToString("000"),rows,p,F(0,360));
                    stem.localScale=V(width,F(.89f,1.136f),width*F(.94f,1.052f));
                    var (a,b)=shaped[kind];
                    DetailPair(stem,a,b,.102f,.004f);
                }
            }
            // Low arcs frame the ring without blanketing the crossing.
            for(float angle=.26f;angle<1.509f;angle+=.0392f){
                var v=V(d*Sin(angle),0,Cos(angle));
                var p=centre+v*60.974f;
                if(!nursery.Turf(p,.884f)||!nursery.Clear(p,1.892f)||BesideMast(p))continue;
                Shrub(edge,angle<.671f?1:0,p,V(F(1.938f,2.208f),F(1.167f,1.69f),F(1.596f,1.868f)),angle*Rad2Deg*d);
                seam++;
            }
            // Between the inner ring and library retain an open lawn in front of the stage.
            for(int j=0;j<10;j++){
                float x=16+7.3f*(j%3)+F(-1.96f,1.62f),back=33.8f+(j/3)*6.95f;
                var p=centre+V(x*d,0,-back);
                if((p-centre).magnitude>59.4f)continue;
                nursery.Plant(around,p,4.9f,F(.864f,1.081f),F(.916f,1.279f));
            }
            for(float angle=2.03f;angle<2.921f;angle+=.0501f){
                var v=V(d*Sin(angle),0,Cos(angle));
                var p=centre+v*F(57.2f,59.8f);
                if(!nursery.Turf(p,1.337f)||!nursery.Clear(p,1.842f))continue;
                float width=F(1.891f,3.12f);
                Shrub(around,F()<.213f?2:random.Next(2),p,V(width,F(1.29f,1.947f),width),F(0,360));seam++;
            }
            for(float angle=.427f;angle<1.669f;angle+=.0957f){
                var p=centre+V(d*Sin(angle),0,Cos(angle))*F(69.93f,73.487f);
                if(561-p.z<418.6f)continue;
                if(d>0 && 561-p.z>436)continue;
                if(d<0 && 561-p.z>462)continue;
                nursery.Plant(avenue,p,4.69f,F(.918f,1.246f),F(.832f,1.288f));
            }
        }
        // The taller canopy begins beyond the diagonal footways and leaves the
        // entrances of the stage, flag platform and library open.
        random=new System.Random(9877);
        for(int d=-1;d<=1;d+=2){
            for(int j=0;j<21;j++){
                float angle=1.79f+(j/3)*.128f;
                float r=41.06f+(j%3)*7.94f+F(-1.08f,1.13f);
                var p=centre+V(d*Sin(angle)*r+F(-1.1f,1.14f),0,Cos(angle)*r+F(-1.16f,1.19f));
                if(d==1&&p.x>centre.x+42.78f&&p.z>centre.z-22.11f)continue;
                if(!nursery.Turf(p,2.16f))continue;
                nursery.Plant(around,p,5.17f,F(.73f,.981f),F(.813f,1.067f));
            }
        }
        Debug.Log($"CAMPUS_AXIS canopy={nursery.count-canopy} clipped={oval} border={seam} lamps=2");
    }
}
