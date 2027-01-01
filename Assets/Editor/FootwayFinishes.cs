using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {

    // The glass sits at local +Z. Walk out toward local -Z, taking account
    // of the survey's positive-south z axis when converting Unity yaw.
    static void Threshold(SurveyRepairs w,Vector2 origin,float yaw,float width,float depth){
        var outside=new Vector2(-Sin(yaw*Deg2Rad),Cos(yaw*Deg2Rad));
        w.Strip(origin+outside*.061f,origin+outside*(depth-.46f),width*.5f-.17f,138,.018f);
    }

    sealed partial class Waterline {
        void BridgeReturns(){
            // The central bridge fans out above the two shore walks. Keep the
            // original stone at the outside and match the graded deck inboard.
            var g=new GardenMesh();
            for(int s=-1;s<=1;s+=2){
                float outer=791+s*12.23f,inner=791+s*11.014f;
                const float low=686.75f,high=689.34f;
                Vector3 Edge(float z,bool onBridge,float dy=0){
                    float y=onBridge?.566f-.10556f*(z-686f):.118f;
                    return Plan(new(onBridge?inner:outer,z),y+dy);
                }
                for(int i=0;i<6;i++){
                    float a=Lerp(low,high,i/6f),b=Lerp(low,high,(i+1)/6f);
                    var p=Edge(a,false);var q=Edge(a,true);var r=Edge(b,true);var t=Edge(b,false);
                    if(s>0)(p,q,r,t)=(q,p,t,r);
                    g.Stone("granite",i%2==0?0xbcbdb3:0xb6b8af,p,q,r,t,Y,.427f,.005f,1f);
                }
                for(int j=0;j<5;j++){
                    float u=1-j*.25f;
                    float x=791+s*(11+j*.25f);
                    for(float z=low;z<high;z+=.25f){
                        int mm=RoundToInt(1000*Lerp(.118f,.566f-.10556f*(z-686f),u));
                        w.Rect(x-.11f,z-.11f,x+.11f,z+.11f,mm);
                    }
                }
            }
            g.Place(Frame("图书馆南桥 · 两侧斜坡接缝"),"Approach_Bridge",false);
        }

        CampusWalk CurrentWalk(){
            var nav=Camera.main.GetComponent<CampusFly>();
            int end=int.Parse(w.site.GetChild(0).name.Split(' ').Last());
            return new CampusWalk(nav.elevations,nav.landscaping.Take(end).Concat(w.patches).ToArray(),nav.removedShrubCells);
        }

        void Arcade(){
            // The high planters are solid. Use the two clear aisles of the
            // stone colonnade. Both are part of the same annular platform.
            w.Rect(898.78f,469,901.69f,496);
            w.Rect(898.78f,518,901.69f,545);
            var floor=CurrentWalk();
            for(float z=399.5f;z<=576.25f;z+=.25f){
                float start=-1;
                for(float x=875.25f;x<=915.5f;x+=.25f){
                    var delta=new Vector2(x-737,z-503);
                    float angle=Atan2(delta.y,delta.x);
                    bool paved=angle>=-.62f&&angle<=.4244f&&delta.magnitude>=170&&delta.magnitude<=178;
                    if(paved&&floor.Height(x,z)>-1){
                        if(start<0)start=x;
                    }else if(start>0){
                        w.Rect(start-.11f,z-.11f,x-.14f,z+.11f,178);
                        start=-1;
                    }
                }
            }
            Apron("艺术长廊 · 北端接校友林","GalleryNorth",new(877.12f,405.02f),new(866.68f,408.64f),2.74f,15,4,.182f);
            Apron("艺术长廊 · 南端接图书馆","GallerySouth",new(893.68f,575.43f),new(889.19f,576.79f),2.16f,7,3,.182f);
        }

        partial void FinishApproaches(){
            AvenueJoins();
            BridgeReturns();
            Arcade();
            // Small remnants of the original sports field verge under the asphalt.
            w.Rect(319.42f,684.09f,324.58f,691.25f,0);
            w.Rect(319.42f,835f,324.58f,839f,0);
            w.Strip(new(484.2f,653.2f),new(486.06f,655.06f),2.42f,0);
            w.Strip(new(471.12f,653.16f),new(470.6f,655.16f),2.42f,0);
            // The long garden paths stop at turf strips before the entrance aprons.
            void Link(string id,string label,Vector2 a,Vector2 b,float width){
                Apron(label,id,a,b,width,RoundToInt((b-a).magnitude/.72f),RoundToInt((width-.36f)/.65f),.119f);
            }
            Link("SouthTraining","实训楼南 · 文源路接道",new(540.49f,615),new(543.44f,615),3.06f);
            Link("StageNorth","看台 · 北端步道转角",new(901.15f,467.94f),new(902.73f,467.94f),1.95f);
            w.Rect(558.14f,842.45f,559.34f,849.62f,111);
            Link("Administration","行政楼 · 西广场步道",new(540.49f,383),new(549.13f,383),4.36f);
            for(int i=0;i<3;i++){
                float x=i==2?660f:676.5f,z=461.9f+i*58;
                Link("Rotunda"+i,"实训楼 "+(char)('A'+i)+" · 圆厅入口步道",
                     new(x,i==0?445.19f:i==1?502.96f:563.01f),new(x,z-10.21f),3.62f);
                // Match the existing stone and the 22 mm stair nosing in the saved scene.
                w.Rect(x-5.03f,z-2.83f,x+5.03f,z-1.208f,111);
                w.Rect(x-5.03f,z-.425f,x+5.03f,z-.365f,588);
            }
            Link("TrainingAB","实训楼 · 北庭东口",new(689.57f,500.55f),new(694.02f,500.55f),2.37f);
            Link("TrainingBC","实训楼 · 南庭东口",new(688.39f,559.03f),new(693.64f,559.03f),2.18f);
            // Replace the old (reversed) saved strip in the three vestibules.
            void Door(Vector2 p,float yaw,float width,float depth){
                var old=new Vector2(Sin(yaw*Deg2Rad),Cos(yaw*Deg2Rad));
                w.Strip(p,p+old*(depth-.5f),width*.5f);
                Threshold(w,p,yaw,width,depth);
            }
            Door(new(841.6f,774.92f),90,2.57f,1.33f);
            Door(new(702.61f,605.69f),99.57f,7.02f,3.04f);
            Door(new(879.39f,605.69f),-99.57f,7.02f,3.04f);

            // The straight library wall cuts obliquely across the existing
            // sidewalk. Span the widest part of the taper at the west door.
            var outward=new Vector2(-Sin(99.57f*Deg2Rad),Cos(99.57f*Deg2Rad));
            var west=new Vector2(702.61f,605.69f);
            Apron("图书馆 · 西门收口","LibraryWest",west+outward*2.55f,west+outward*3.705f,7.02f,2,10);
            var east=new Vector2(879.39f,605.69f);
            var d=new Vector2(-outward.x,outward.y);
            w.Strip(east+d*2.59f,east+d*3.03f,3.51f,111,.021f);
            w.Rect(881.9f,602.38f,882.11f,602.88f,111);
            w.Rect(882.15f,602.63f,882.36f,603.36f,111);
            w.Disc(883.25f,603.25f,.105f,-9);
            // Surveyed quarter-unit cell centres on the bevels of the curved
            // road kerbs in front of the library and five Wenbo wings.
            foreach(var p in new Vector2[]{
                new(697.5f,605.25f),new(1062.75f,313.25f),new(1091,387.5f),new(1091.25f,388.5f),
                new(1091.75f,390.25f),new(1106,468.25f),new(1101.5f,548.25f),new(1101,550.5f),
                new(1100.75f,551.5f),new(1078,622.5f),new(1077.75f,622.75f),new(1076.5f,624.25f),
                new(1076.25f,624.5f)})
                w.Disc(p.x,p.y,.115f,127);
            for(int j=0;j<2;j++){
                float z=509+58*j;
                Link("West"+j,"实训楼 · 连廊至文源路 "+(j+1),new(540.49f,z),new(546.48f,z),2.72f);
                Apron("文道楼 · "+(j==0?"AB":"BC")+" 西门铺地","Corridor_"+j,
                      new(553.77f,z),new(549.618f,z),3.57f,6,5);
            }
        }

        void Apron(string label,string id,Vector2 a,Vector2 b,float width,int rows,int columns,float startHeight=.133f){
            var g=new GardenMesh();
            float run=(b-a).magnitude,half=width*.5f;
            var along=(b-a)/run;
            var across=new Vector2(-along.y,along.x);
            // The threshold is at 138 mm and old stone at 110–112 mm.
            // Shallow fall toward the path, narrow bevels, no coplanar overlay.
            float Top(float s)=>Lerp(startHeight,.119f,s/run);
            Vector3 Corner(float s,float u,float offset=0)=>Plan(a+along*s+across*u,Top(s)+offset);
            g.Quad("joint",0x87857c,Corner(0,-half,-.016f),Corner(run,-half,-.016f),
                   Corner(run,half,-.016f),Corner(0,half,-.016f));
            for(int i=0;i<rows;i++){
                float start=i*run/rows,end=(i+1)*run/rows;
                w.Strip(a+along*start,a+along*end,half,RoundToInt(1000*Top((start+end)*.5f)),.003f);
                void Tile(float left,float right,bool accent){
                    float x=start+.004f,y=end-.004f,l=left+.004f,r=right-.004f;
                    g.Stone(accent?"granite":"slab",accent?0xa9aba6:0xcccac3,
                            Corner(x,l),Corner(y,l),Corner(y,r),Corner(x,r),Y,.186f,.006f,F(.953f,1.021f));
                }
                float interior=half-.18f;
                Tile(-half,-interior,true);
                for(int j=0;j<columns;j++)
                    Tile(Lerp(-interior,interior,(float)j/columns),Lerp(-interior,interior,(float)(j+1)/columns),false);
                Tile(interior,half,true);
            }
            g.Place(Frame(label),"Approach_"+id,false);
        }
    }
}
