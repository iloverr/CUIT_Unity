using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {
    sealed partial class CampusRevision {

        static void RoundPorch(GardenMesh g,float recess){
            // Chord set back from the curved balcony. Keep the reveal clear of the glazing.
            const float half=5.76f, soffit=4.13f, top=4.99f;
            const int n=48;
            float Front(float x)=>9.39f-Sqrt(121-x*x);
            for(int j=0;j<n;j++){
                float x=half*(2f*j/n-1),u=x+half*2/n;
                Vector3 p=V(x,soffit,Front(x)),q=V(u,soffit,Front(u));
                Vector3 a=V(x,soffit,.225f),b=V(u,soffit,.225f);
                var up=Y*(top-soffit);
                g.Quad("renderCoat",0xf4efdb,p,q,b,a);
                g.Quad("ashlar",0xd5cfc3,p,p+up,q+up,q);
                g.Quad("granite",stone,a+up,b+up,q+up,p+up);
                foreach(float h in new[]{.04f,.42f,.83f})
                    g.Beam("alloy",h==.42f?0x82807a:0xbebbb5,p+Y*h,q+Y*h,.024f,.019f);
                if(j%4==0)g.Beam("joint",0x868783,p,p+up,.013f,.012f);
                if(j%2==0)g.Stem("alloy",steel,p+up+Z*.12f,p+up+Z*.12f+Y*.964f,.032f,.032f,8,true);
                foreach(float h in new[]{.32f,.62f,.95f}){
                    var off=Y*h+up+Z*.12f;
                    g.Beam("alloy",steel,p+off,q+off,.052f,.05f);
                }
            }
            var end=V(half,top+.964f,Front(half)+.12f);
            g.Stem("alloy",steel,end-Y*.964f,end,.032f,.032f,8,true);
            foreach(int s in new[]{-1,1}){
                Block(g,"ashlar",0xc7bfae,s*4.946f,2.423f,.832f,1.65f,3.48f,2.205f);
                for(int j=0;j<5;j++)
                    Block(g,"joint",0x938d83,s*4.946f,1.21f+j*.595f,.828f,1.662f,.014f,2.211f);
                var lamp=V(s*2.49f,4.069f,.16f);
                g.Stem("alloy",black,lamp,lamp+Y*.067f,.18f,.18f,24,true);
                g.Stem("opal",0xfff3cf,lamp-Y*.022f,lamp,.153f,.155f,24,true);
            }
            Block(g,"renderCoat",0xf4efdb,0,4.155f,.922f,8.26f,.05f,1.43f);
            Block(g,"alloy",black,0,4.068f,recess-.034f,8.32f,.126f,.175f);
            for(int j=-6;j<=6;j++){
                float x=j*.66f,edge=Front(x)+.11f;
                Block(g,"joint",0x88857c,x,4.126f,(edge+recess)/2,.011f,.016f,recess-edge);
            }
            foreach(float z in new[]{-1.05f,-.39f,.27f,.93f}){
                float dx=Min(4.12f,Sqrt(121-Pow(9.49f-z,2)));
                Block(g,"joint",0x88857c,0,4.126f,z,dx*2,.016f,.011f);
            }
        }
    }
}
