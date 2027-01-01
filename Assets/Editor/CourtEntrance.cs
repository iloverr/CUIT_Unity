using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {
    sealed partial class CampusRevision {

        void CourtEntrance(){
            var t=LocalFrame("行政楼 · 内院二层侧门",w.site,628.42f,394.7f,194,4.32f);
            var node=w.Node(14);
            CampusCut.Carve(node,node.sharedMesh,t,w.Id(14),BoxLimits(-.89f,-.035f,-.77f,.89f,2.91f,.96f));
            var g=new GardenMesh();
            Block(g,"slab",0xccc8ba,0,-.081f,1.52f,3.12f,.16f,3.17f);
            Block(g,"renderCoat",0xe7e2d6,0,1.51f,3.06f,3.1f,3.2f,.16f);
            Block(g,"renderCoat",white,0,3.013f,1.52f,3.1f,.18f,3.2f);
            Block(g,"opal",white,0,2.896f,1.48f,.16f,.061f,1.22f);
            foreach(int s in new[]{-1,1}){
                Block(g,"renderCoat",0xe0ddd3,s*1.505f,1.48f,1.52f,.15f,3.03f,3.16f);
                Block(g,"granite",steel,s*1.415f,.069f,1.55f,.036f,.138f,2.91f);
                Block(g,"alloy",0x364754,s*.862f,1.46f,.018f,.148f,2.96f,.568f);
                Block(g,"alloy",0xb6b9b6,s*.862f,1.46f,-.28f,.092f,2.95f,.032f);
            }
            foreach(float h in new[]{2.44f,2.91f})Block(g,"alloy",0x354651,0,h,.015f,1.88f,.109f,.56f);
            Block(g,"pane",0x829da7,0,2.67f,-.085f,1.61f,.386f,.054f);
            Block(g,"granite",0xbfbcb7,0,.013f,-.135f,1.64f,.027f,.405f);
            // Finish the shallow landing with an inner door and a stone skirting.
            Block(g,"granite",steel,0,.075f,2.966f,2.89f,.15f,.05f);
            Block(g,"alloy",steel,-.17f,1.209f,2.92f,1.42f,2.418f,.13f);
            Block(g,"foyerStone",0x6b5142,-.17f,1.186f,2.841f,1.29f,2.363f,.049f);
            Block(g,"alloy",steel,-.17f,1.63f,2.803f,.84f,.862f,.054f);
            Block(g,"pane",0xabc8c8,-.17f,1.63f,2.766f,.78f,.802f,.037f);
            Block(g,"polished",0xbfc0b8,-.585f,1.06f,2.735f,.232f,.043f,.068f);
            Block(g,"polished",0xbfc0b8,-.68f,1.06f,2.765f,.05f,.089f,.116f);
            // Open single leaf with a fixed sidelight and a transom.
            Block(g,"alloy",steel,-.486f,1.204f,-.106f,.067f,2.406f,.116f);
            Block(g,"pane",0x708e9c,-.641f,1.204f,-.106f,.289f,2.406f,.058f);
            float angle=82*Deg2Rad;
            Vector3 u=V(-Cos(angle),0,Sin(angle)),n=V(Sin(angle),0,Cos(angle)),hinge=V(.767f,0,.012f);
            void Leaf(string k,int c,float x,float y,float width,float height,float thick){
                g.Oriented(k,c,hinge+u*x+Y*y,-u*(width*.5f),Y*(height*.5f),n*(thick*.5f));
            }
            Leaf("pane",0x93aeb6,.61f,1.2f,1.16f,2.29f,.042f);
            foreach(float x in new[]{.033f,1.187f})Leaf("alloy",steel,x,1.2f,.069f,2.36f,.093f);
            foreach(float h in new[]{.083f,2.321f})Leaf("alloy",steel,.61f,h,1.22f,.117f,.093f);
            var grip=hinge+1.085f*u+.858f*Y-.124f*n;
            g.Stem("polished",0xd2c2a2,grip,grip+.54f*Y,.022f,.022f,12,true);
            foreach(float h in new[]{.03f,.51f})g.Beam("alloy",steel,grip+h*Y,grip+h*Y+n*.122f,.029f,.031f);
            g.Place(t,"Admin_CourtDoor");
        }
    }
}
