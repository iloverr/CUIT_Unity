using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {
    sealed partial class CampusRevision {

        void RecessFront(int bay){
            float angle=-.4f+.192f*bay;
            const float radius=286.15f,half=5.32f,depth=1.76f;
            var t=Frame("文博楼 "+(char)('A'+bay)+" · 直角退台",
                        681+radius*Cos(angle),475+radius*Sin(angle),angle*Rad2Deg);
            Vector2 Plan(float x,float z)=>new Vector2(681+(radius+x)*Cos(angle)+z*Sin(angle),
                                                       475+(radius+x)*Sin(angle)-z*Cos(angle));
            CampusCut.Setback(w.Node(16),t,w.Id(16),BoxLimits(-3,-.22f,-half,5.05f,18.58f,half),depth);
            // The projecting block identifier is part of the wing mesh.
            var node=w.Node(18+bay);
            var mesh=node.sharedMesh;
            var map=t.worldToLocalMatrix*node.transform.localToWorldMatrix;
            var delta=map.inverse.MultiplyVector(X*(depth+1.24f));
            var vs=mesh.vertices;
            for(int i=0;i<vs.Length;i++){
                var p=map.MultiplyPoint3x4(vs[i]);
                if(p.x<0 && p.y<10 && Abs(p.z)<half)vs[i]+=delta;
            }
            mesh.vertices=vs;mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
            var g=new GardenMesh();
            for(int j=0;j<3;j++){
                float x=-1.51f+.49f*j, h=.134f+.122f*j;
                w.Strip(Plan(x+.245f,half),Plan(x+.245f,-half),.25f,0);
                w.Strip(Plan(x+depth+.245f,half),Plan(x+depth+.245f,-half),.25f,RoundToInt(h*1000));
            }
            foreach(int side in new[]{-1,1}){
                var a=Plan(1.53f,side*4.61f);var b=Plan(1.53f+depth,side*4.61f);
                w.Disc(a.x,a.y,.72f,378);w.Disc(b.x,b.y,.74f);
                float z=side*half;
                for(int j=0;j<3;j++){
                    float h=4.9f*j;
                    Block(g,"granite",0xbfb9ad,-.635f+.49f*j,.073f+j*.122f,z,depth+.02f,.122f,.036f);
                    Block(g,"renderCoat",0xd8d2be,.815f,h+4.72f,z,depth+.025f,.92f,.046f);
                    foreach(float y in new[]{4.33f,5.201f})
                        Block(g,"granite",0xbdb9af,.973f,h+y,z,depth+.32f,.056f,.067f);
                    foreach(float dx in new[]{.414f,depth+.414f})
                        Block(g,"alloy",0x465159,dx,h+5.768f,z,.066f,1.154f,.071f);
                    foreach(float y in new[]{5.36f,5.664f,5.965f,6.294f})
                        Block(g,"alloy",0x465159,.414f+depth/2,h+y,z,depth+.068f,y>6?.092f:.043f,.066f);
                }
            }
            g.Place(t,"Wenbo_Square_"+bay);
        }
        void GalleryReturns(){
            for(int bay=1;bay<=3;bay++)RecessFront(bay);
            var node=w.Node(16);
            for(int j=0;j<5;j++)foreach(int dir in new[]{-1,1}){
                // Wing E turns away from the regular grid. Use its surveyed roof corners.
                float edge=j==4?(dir<0?110.9f:141.7f):-120+57.6f*j+15*dir;
                float half=2.12f,theta=(edge+dir*half)/300;
                var t=Frame("文博楼 "+(char)('A'+j)+" · 屋面凹口 "+dir,
                            681+302.25f*Cos(theta),475+302.25f*Sin(theta),theta*Rad2Deg);
                const float lip=-6.38f;
                CampusCut.Carve(node,node.sharedMesh,t,w.Id(16),BoxLimits(lip,-.25f,-half,3,22,half));
                var g=new GardenMesh();
                // Return the full envelope at precisely the same cut as the roof.
                Block(g,"renderCoat",0xd8d3c9,lip-.10f,9.57f,0,.2f,19.14f,2*half);
                Vector2 Foot(float x,float z)=>new Vector2(681+(302.25f+x)*Cos(theta)+z*Sin(theta),
                                                          475+(302.25f+x)*Sin(theta)-z*Cos(theta));
                w.Strip(Foot(lip+.4f,0),Foot(.5f,0),half-.29f,-9);
                w.Strip(Foot(lip,half),Foot(lip,-half),.29f);
                for(int floor=0;floor<4;floor++){
                    float y=1.05f+floor*4.9f;
                    Block(g,"pane",0x899fa7,lip+.025f,y+1.39f,0,.05f,2.78f,3.42f);
                    for(int k=-2;k<=2;k++)Block(g,"alloy",steel,lip+.064f,y+1.39f,.855f*k,.072f,2.78f,.055f);
                    foreach(float h in new[]{0,2.17f,2.78f})Block(g,"alloy",steel,lip+.064f,y+h,0,.078f,.069f,3.47f);
                    Block(g,"granite",stone,lip+.067f,y-.06f,0,.19f,.098f,3.61f);
                }
                foreach(int side in new[]{-1,1}){
                    Block(g,"renderCoat",0xdad6cb,lip*.5f,9.57f,side*(half+.065f),-lip,19.14f,.162f);
                    Block(g,"renderCoat",0xd5d2cb,lip*.5f,19.91f,side*half,-lip,1.60f,.118f);
                    Block(g,"alloy",0x979b9e,lip*.5f,20.755f,side*half,-lip+.12f,.124f,.154f);
                }
                Block(g,"renderCoat",0xd5d2cb,lip,19.91f,0,.114f,1.60f,half*2);
                Block(g,"alloy",0x979b9e,lip,20.755f,0,.153f,.124f,half*2);
                g.Place(t,"Wenbo_Return_"+j+"_"+dir);
            }
        }
    }
}
