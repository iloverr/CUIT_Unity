using System;
using static UnityEngine.Mathf;
using static CampusViews;
using UnityEngine;
using UnityEditor;
using Model=System.ValueTuple<UnityEngine.Mesh,UnityEngine.Material[]>;

public static partial class CampusBuild {
    static Model Exhibit(){
        var g=new GardenMesh();
        for(int d=-1;d<=1;d+=2){
            g.Box("paintedSteel",0x213c69,V(d*.524f,.99f,0),V(.052f,1.98f,.064f));
            g.Box("alloy",0x535863,V(d*.524f,.02f,0),V(.18f,.095f,.29f));
            g.Box("enamel",0xb94740,V(d*.524f,1.989f,0),V(.073f,.044f,.077f));
        }
        g.Box("paintedSteel",0x224883,V(0,1.11f,0),V(1.02f,1.72f,.043f));
        // Blank exhibit inserts. No portraits, text or pasted photographs.
        for(int f=-1;f<=1;f+=2){
            g.Box("enamel",0xadbfd3,V(0,1.506f,f*.023f),V(.967f,.729f,.006f));
            g.Box("enamel",0xa83b46,V(0,1.933f,f*.025f),V(1.02f,.079f,.008f));
            g.Box("enamel",0x263d84,V(0,.706f,f*.026f),V(.985f,.818f,.009f));
            g.Box("paintedSteel",0xe7bc66,V(0,1.121f,f*.031f),V(.93f,.012f,.009f));
            for(int i=0;i<3;i++){
                g.Box("enamel",0x8c9fc4,V(0,.977f-i*.141f,f*.033f),V(.863f,.097f,.005f));
                g.Stem("paintedSteel",i==1?0x5eacce:0xdb6159,V((i-1)*.205f,.455f,f*.028f),V((i-1)*.205f,.455f,f*.04f),.051f,.051f,18,true);
            }
            g.Box("paintedSteel",0xb23945,V(0,.278f,f*.024f),V(1.009f,.058f,.01f));
        }
        return g.Asset("BlueExhibit");
    }
    static Model SlatBench(){
        var g=new GardenMesh();
        const int iron=0x383e40;
        for(int i=0;i<5;i++){
            g.Box("timber",i==2?0x996540:0xab7041,V(0,.431f,.176f-i*.098f),V(1.84f,.049f,.084f));
            if(i<4)g.Box("timber",i==1?0xa96d3c:0xba794c,V(0,.543f+i*.097f,.206f+i*.016f),V(1.84f,.082f,.045f));
            for(int d=-1;d<=1;d+=2){
                float x=d*.737f;
                g.Stem("alloy",iron,V(x,.45f,.176f-i*.098f),V(x,.459f,.176f-i*.098f),.011f,.011f,8,true);
            }
        }
        for(int d=-1;d<=1;d+=2){
            float x=d*.737f;
            g.Box("paintedSteel",iron,V(x,.386f,-.02f),V(.056f,.05f,.49f));
            g.Beam("paintedSteel",iron,V(x,.348f,.214f),V(x,.897f,.291f),.049f,.056f);
            foreach(int f in new[]{-1,1}){
                g.Beam("paintedSteel",iron,V(x,.39f,f*.107f),V(x,.008f,f*.207f),.063f,.069f);
                g.Box("paintedSteel",iron,V(x,.01f,.209f*f),V(.095f,.043f,.133f));
            }
            for(int i=0;i<14;i++){
                Vector3 Rail(int k)=>V(x,.405f+Sin(PI*k/14)*.223f,Cos(PI*k/14)*.214f);
                g.Stem("paintedSteel",iron,Rail(i),Rail(i+1),.02f,.02f,7);
            }
        }
        g.Stem("paintedSteel",iron,V(-.75f,.273f,.06f),V(.75f,.273f,.06f),.024f,.024f);
        return g.Asset("SlatBench");
    }
    static Model SolarPost(){
        var g=new GardenMesh();
        const int blue=0x204d8b,white=0xe1e3e3;
        g.Box("alloy",0x858985,V(0,.026f,0),V(.283f,.107f,.298f));
        g.Stem("paintedSteel",blue,V(0,.064f,0),V(0,1.05f,0),.097f,.073f,12);
        g.Stem("paintedSteel",white,V(0,1.05f,0),V(0,4.81f,0),.073f,.052f,12);
        g.Stem("paintedSteel",blue,V(0,4.81f,0),V(0,5.92f,0),.053f,.041f,10);
        g.Stem("paintedSteel",blue,V(0,4.96f,0),V(0,5.57f,-.72f),.042f,.038f);
        g.Stem("paintedSteel",blue,V(0,5.36f,0),V(0,5.46f,-.565f),.026f,.027f);
        g.Box("alloy",0xa2a6a6,V(0,5.56f,-.827f),V(.303f,.116f,.598f));
        g.Box("enamel",0xfff5d4,V(0,5.493f,-.86f),V(.253f,.036f,.493f));
        var a=Quaternion.Euler(-19,0,0);
        g.Oriented("alloy",0x9fa6b1,V(0,5.94f,0),X*.38f,a*Y*.034f,a*Z*.52f);
        g.Oriented("solar",0xeeeeee,V(0,5.94f,0)+a*Y*.036f,X*.364f,a*Y*.007f,a*Z*.496f);
        return g.Asset("SolarPost");
    }
    static Model Bollard(){
        var g=new GardenMesh();
        g.Box("paintedSteel",0x393c39,V(0,.318f,0),V(.105f,.68f,.118f));
        g.Box("paintedSteel",0x383d41,V(0,.025f,0),V(.169f,.078f,.16f));
        g.Box("enamel",0xe4dfc5,V(0,.483f,0),V(.088f,.278f,.126f));
        return g.Asset("GardenBollard");
    }
    static void OnArc(Transform parent,string label,Model model,float radius,float t,float y=0){
        var spot=Spot(label,parent,Ring(radius,t)+Y*y,Rad2Deg*t-90);
        GardenMesh.Place(spot,model.Item1,model.Item2);
    }
    static void Avenue(Transform boulevard){
        var trees=Add("香樟 · 道路内侧",boulevard);
        var posters=Add("校园名人 · 空白展板",boulevard);
        var benches=Add("木条长椅与步道灯",boulevard);
        var shrubs=Add("红叶石楠、海桐与林下地被",boulevard);
        var treeVariants=new (Model,Model)[5];
        for(int i=0;i<treeVariants.Length;i++)treeVariants[i]=Camphor(i);
        var board=Exhibit();var seat=SlatBench();var solar=SolarPost();var light=Bollard();
        random=new System.Random(196736);
        for(int i=0;i<=29;i++){
            float t=-.458f+.032f*i;
            if(Abs(t+.151f)<.018f)continue; // Keep the diagonal plaza path open.
            var stem=Spot("香樟 "+(i+1).ToString("00"),trees,Ring(F(257.65f,258.25f),t),F(0,360));
            float s=F(.928f,1.13f);
            stem.localScale=V(s,F(.93f,1.09f),s);
            var (a,b)=treeVariants[(3*i+i/5)%treeVariants.Length];
            DetailPair(stem,a,b,.121f,.004f);
            float mid=t+.016f;
            if(i==29 || Abs(mid+.15f)<.02f)continue;
            if(i%2==0 && Abs(mid-.062f)>.032f)
                OnArc(posters,"蓝色展板 "+(i+1),board,257.63f,mid);
            if(i%4==2)OnArc(benches,"长椅 "+(i/4+1),seat,259.12f,mid+.008f);
            if(i%4==1)OnArc(benches,"太阳能路灯 "+(i/4+1),solar,261.01f,t+.007f,.028f);
            if(i%2!=0 && Abs(mid-.05f)>.019f)OnArc(benches,"草坪灯 "+i,light,259.24f,mid);
        }
        AvenueBushes(shrubs);
    }
}
