using System;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using static CampusViews;
using Model=System.ValueTuple<UnityEngine.Mesh,UnityEngine.Material[]>;

public static partial class CampusBuild {
    static void DetailPair(Transform t,Model detail,Model far,float change=.113f,float vanish=.006f){
        var high=GardenMesh.Place(Add("近景",t),detail.Item1,detail.Item2);
        var low=GardenMesh.Place(Add("远景",t),far.Item1,far.Item2);
        var lod=t.gameObject.AddComponent<LODGroup>();
        lod.SetLODs(new[]{new LOD(change,new Renderer[]{high}),new LOD(vanish,new Renderer[]{low})});
        lod.RecalculateBounds();
    }
    static void Footing(GardenMesh g,Vector3 c,float r,int seed=0) {
        // Soft, uneven transition from leaf mould to grass around the stem.
        float Radius(int j) => r*(.96f+.098f*Cos(j*PI*.5f+seed)+.061f*Sin(j*PI*.375f-seed));
        for(int j=0;j<16;j++){
            float a=j*PI/8,b=(j+1)*PI/8;
            var p=Radial(a)*Radius(j);var q=Radial(b)*Radius(j+1);
            g.Triangle("mulch",0x5e4a33,c+Y*.048f,c+p*.61f+Y*.021f,c+q*.61f+Y*.021f,.8f);
            g.Quad("mulch",0x73603d,c+q*.61f+Y*.021f,c+p*.61f+Y*.021f,c+p-Y*.004f,c+q-Y*.004f,.72f,1.42f);
        }
    }
    static void Leaf(GardenMesh g,Vector3 p,Vector3 delta,Vector3 width,int hue,float brightness) {
        var spine=p+delta*.48f+Y*(delta.magnitude*.116f);
        var tip=p+delta;
        g.Quad("evergreen",hue,p,spine+width,tip,spine,brightness,1.12f);
        g.Quad("evergreen",hue,p,spine,tip,spine-width,brightness*.83f,1.19f);
    }
    static void CrownSprays(GardenMesh g,Vector3 c,float radius,Vector3 outwards,int hue,int n,float gain=1){
        float phase=F(0,6.28f);
        for(int k=0;k<n;k++){
            float a=phase+k*2.39996f;
            var b=Radial(a);
            float y=F(-.34f,.66f);
            var dir=(b+Y*y).normalized;
            var aim=(outwards*.7f+dir+Y*.36f).normalized;
            var across=Vector3.Cross(b,Y);
            float slope=k%6==0?1.41f:F(-.64f,.91f);
            var up=Y*Cos(slope)+b*Sin(slope);
            float s=radius*F(.58f,.88f);
            var centre=c+dir*(k==0?0:radius*F(.24f,.67f));
            g.Spray(centre,across*s,up*(s*F(.84f,1.16f)),aim,hue,random.Next(3),gain*F(.95f,1.33f));
        }
    }
    static (Model,Model) Camphor(int id){
        random=new System.Random(913417+id*100);
        var near=new GardenMesh();var far=new GardenMesh();
        float phase=F(0,6.283f),r=F(.204f,.253f);
        int bark=Pick(0x665b4d,0x645849,0x625543,0x655341);
        int hue=Pick(0x65804b,0x6b8249,0x6b834f,0x687f51,0x627948);
        Vector3 bottom=-Y*.065f,middle=Radial(phase)*.058f+Y*.98f;
        Vector3 elbow=middle+Radial(phase+.22f)*F(.07f,.166f)+Y*F(1.24f,1.51f);
        Vector3 crown=elbow+Radial(phase-.41f)*.285f+Y*F(1.12f,1.65f);
        foreach(var g in new[]{near,far}){
            int steps=g==near?12:6;
            Footing(g,Vector3.zero,.72f,id);
            g.Stem("bark",0xf1efe0,bottom,middle+Y*.015f,r*1.26f,r,steps);
            g.Stem("bark",bark,middle,elbow+Y*.05f,r,r*.94f,steps);
            g.Stem("bark",bark,elbow-Y*.046f,crown,r*.94f,r*.76f,steps);
        }
        for(int j=0;j<8;j++){
            var d=Radial(j*.7854f+phase);
            near.Stem("bark",0xd9d3bf,d*.179f+Y*F(.09f,.168f),d*F(.313f,.453f)-Y*.03f,.078f,.015f,6);
        }
        for(int i=0;i<8;i++){
            float t=phase+2.39996f*i;
            Vector3 dir=Radial(t),side=Vector3.Cross(dir,Y);
            var root=i<2?elbow:i<5?Vector3.Lerp(elbow,crown,.7f):crown;
            float spread=i<5?F(2.03f,2.94f):F(.75f,1.8f);
            var knuckle=root+dir*spread*.31f+side*F(-.34f,.34f)+Y*F(1.05f,1.72f);
            var end=dir*spread+side*F(-.35f,.35f)+Y*(i<5?F(5.8f,7.1f):F(7.99f,8.84f));
            var kink=Vector3.Lerp(knuckle,end,.43f)+dir*.29f+side*F(-.25f,.23f);
            near.Stem("bark",bark,root-Y*.11f,knuckle+Y*.055f,.117f,.078f,8);
            near.Stem("bark",bark,knuckle-Y*.043f,kink+Y*.041f,.084f,.064f,7);
            near.Stem("bark",bark,kink-Y*.042f,end,.063f,.018f,6);
            far.Stem("bark",bark,root-Y*.105f,knuckle+Y*.045f,.122f,.079f,4);
            far.Stem("bark",bark,knuckle-Y*.05f,end,.085f,.023f,4);
            for(int k=0;k<5;k++){
                float sign=(k%2==0?-1:1);
                var basePt=k<2?kink:Vector3.Lerp(kink,end,.61f);
                var tip=end+dir*F(-.92f,.86f)+side*(sign*F(.34f,1.47f))+Y*F(-.55f,1.26f);
                var joint=Vector3.Lerp(basePt,tip,.53f)+side*sign*.17f-dir*.13f;
                near.Stem("bark",bark,basePt,joint,.039f,.022f,5);
                near.Stem("bark",bark,joint,tip,.022f,.008f,4);
                var outer=(tip-Y*6.2f).normalized;
                float lit=.84f+Clamp01((tip.y-4.84f)*.2f)*.43f;
                CrownSprays(near,tip,F(1.1f,1.55f),outer,hue,6,lit);
                for(int offshoot=0;offshoot<3;offshoot++){
                    var tw=tip+side*F(-.78f,.78f)+dir*F(.24f,.89f)+Y*F(-.49f,.56f);
                    near.Stem("bark",bark,tip,tw,.012f,.004f,3);
                    near.Spray(tw,side*.68f,Y*.64f+dir*F(-.5f,.55f),outer,hue,2,lit*1.27f);
                    for(int k2=0;k2<7;k2++){
                        var d=Radial(k2*2.39f+phase);
                        Leaf(near,Vector3.Lerp(tip,tw,.7f+.05f*k2),d*F(.085f,.174f)+Y*F(-.08f,.08f),Vector3.Cross(d,Y)*.032f,hue,lit*F(.78f,1.56f));
                    }
                }
            }
            CrownSprays(far,end,2.12f,dir,hue,7,1.15f);
        }
        CrownSprays(near,Y*7.15f,2.31f,Y,hue,12,1.05f);
        CrownSprays(far,Y*7.37f,2.79f,Y,hue,10,1.13f);
        return (near.Asset("Camphor_"+id+"_Detail"),far.Asset("Camphor_"+id+"_Far"));
    }
}
