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

    static readonly int[] JunctionMeshes={103,104,105,109,113,209,211,256,259,322,327};
    sealed partial class Waterline {
        // Tie the two north-south drives to the bridge axes at Chuangye Ave.
        // The bellmouth and the first 19 m change. Keep the old dorm streets,
        // access to the store, existing bridge decks and cross-campus markings.
        void AvenueJoins(){
            var frame=Frame("创业大道 · 两座东桥对岸的支路接坡");
            const float a=702.375f,b=721.25f;
            var joins=new[]{(924f,927f,918.54f,931.84f),(1032f,1026f,1021.15f,1036.49f)};
            var cuts=joins.Select(j=>BoxLimits(j.Item3-730,-.41f,500-b,j.Item4-730,.34f,500-a)).ToArray();
            foreach(int id in JunctionMeshes){
                var src=Read<Mesh>("Gardens/"+w.data.rows[id].id+(id<119?"_revised":"_raised")+".asset");
                CampusCut.Carve(w.Node(id),src,frame,w.data.rows[id].id+"_junction",cuts);
            }
            foreach(var batch in w.campus.GetComponentsInChildren<CampusInstances>()){
                if(!batch.fitGymPaving&&batch.surface.name!="tactile_GPU")continue;
                batch.avenueJoins=true;EditorUtility.SetDirty(batch);
            }
            var lawn=w.campus.GetComponentInChildren<CampusSward>().distribution;
            var buffer=lawn.GetRawTextureData<byte>();
            foreach(var (bridge,street,left,right) in joins){
                var g=new GardenMesh();
                float Xc(float z)=>SmoothStep(bridge,street,InverseLerp(704.05f,b,z));
                float Radius(float z){
                    float t=Clamp(704.07f-z,0,1.57f);
                    return 4.87f-Sqrt(Max(0,1.57f*1.57f-t*t));
                }
                float Walk(float z,int side){
                    float x=Xc(z)+side*4.78f;
                    if(side==1&&bridge>1000&&right-x<.68f)return right;
                    return Clamp(x,left,right);
                }
                // White stone runs through at the avenue and the east-west
                // footway. Lower each return at the pedestrian crossing.
                float Kerb(float z)=>.032f+.10f*SmoothStep(0,1,Clamp01((Abs(z-717)-1.33f)/.92f));
                Vector3 P(float x,float z,float h)=>Plan(new(x,z),h);
                void Band(string key,int col,float l,float r,float s,float L,float R,float e,float y,float h,float tint=1){
                    g.Quad(key,col,P(l,s,y),P(r,s,y),P(R,e,h),P(L,e,h),tint);
                }
                void Section(float z,float end){
                    int n=CeilToInt((end-z)/.56f);
                    for(int i=0;i<n;i++){
                        float s=Lerp(z,end,(float)i/n),t=Lerp(z,end,(i+1f)/n),m=(s+t)*.5f;
                        float u=Xc(s),v=Xc(t),r=Radius(s),q=Radius(t);
                        Band("asphalt",0x494f54,u-r,u+r,s,v-q,v+q,t,0,0);
                        if(m>715.31f&&m<718.69f){
                            for(int k=-2;k<=2;k++){
                                float x=1.259f*k;
                                float Line(float z)=>Lerp(Xc(715.31f),Xc(718.69f),InverseLerp(715.31f,718.69f,z));
                                Band("roadPaint",0xeceadf,Line(s)+x-.289f,Line(s)+x+.289f,s,Line(t)+x-.289f,Line(t)+x+.289f,t,.012f,.012f);
                            }
                        }
                        foreach(int sign in new[]{-1,1}){
                            float x=u+sign*r,y=v+sign*q;
                            bool open=m<705 || m>715.31f&&m<718.69f;
                            float outer=open?(sign<0?left:right):Walk(s,sign);
                            float far=open?(sign<0?left:right):Walk(t,sign);
                            if(m<702.5f){
                                Band("asphalt",0x494f54,Min(x,outer),Max(x,outer),s,Min(y,far),Max(y,far),t,0,0);
                                continue;
                            }
                            float outside=sign<0?left:right;
                            if(Abs(outer-outside)+Abs(far-outside)>.001f)
                                Band("lawn",0x839953,Min(outer,outside),Max(outer,outside),s,Min(far,outside),Max(far,outside),t,-.004f,-.004f);
                            float h=Kerb(s),k=Kerb(t);
                            if(m>704.08f && (m<715.31f||m>718.69f))
                                Band("roadPaint",0x88c1d5,x-sign*.31f-.06f,x-sign*.31f+.06f,s,
                                     y-sign*.31f-.06f,y-sign*.31f+.06f,t,.012f,.012f);
                            g.Beam("kerb",0xbebeb6,P(x+sign*.062f,s,h-.102f),P(y+sign*.062f,t,k-.102f),.165f,.204f);
                            float edge=x+sign*.128f,edge2=y+sign*.128f;
                            float w0=Abs(outer-edge),w1=Abs(far-edge2);
                            int count=Max(1,RoundToInt((w0+w1)/1.24f));
                            float Ramp(float p,float edge0,float bottom)=>Lerp(bottom,.115f,Clamp01(Abs(p-edge0)/1.29f));
                            float height=Min(.115f,h-.005f),height2=Min(.115f,k-.005f);
                            Band("joint",0x888982,Min(edge,outer),Max(edge,outer),s,Min(edge2,far),Max(edge2,far),t,height-.017f,height2-.017f);
                            for(int j=0;j<count;j++){
                                float lo=j/(float)count,hi=(j+1f)/count;
                                float x0=Lerp(edge,outer,lo),x1=Lerp(edge,outer,hi);
                                float y0=Lerp(edge2,far,lo),y1=Lerp(edge2,far,hi);
                                float l=Min(x0,x1)+.004f,R=Max(x0,x1)-.004f,L=Min(y0,y1)+.004f,r2=Max(y0,y1)-.004f;
                                g.Stone("slab",0xd0cec6,P(l,s+.004f,Ramp(l,edge,height)),P(R,s+.004f,Ramp(R,edge,height)),
                                        P(r2,t-.004f,Ramp(r2,edge2,height2)),P(L,t-.004f,Ramp(L,edge2,height2)),Y,.19f,.005f,F(.93f,1.02f));
                            }
                            // Force the ends of the transverse kerb to join the radius.
                            if(s==702.5f)g.Beam("kerb",0xbebeb6,P(x,s+.066f,.03f),P(outer,s+.066f,.03f),.146f,.204f);
                        }
                    }
                }

                float[] stations={a,702.5f,702.54f,702.69f,702.91f,703.24f,703.64f,704.07f,705,715.31f,718.69f,b};
                for(int j=1;j<stations.Length;j++)Section(stations[j-1],stations[j]);
                for(float z=702.5f;z<=b;z+=.25f){
                    float x=Xc(z),r=Radius(z);
                    void Mark(float lo,float hi,int value){
                        if(hi-lo>.002f)w.Rect(lo,z-.12f,hi,z+.12f,value);
                    }
                    Mark(left,right,-9);
                    bool full=z<=705f||z>=715.31f&&z<=718.69f;
                    Mark(full?left:Walk(z,-1),full?right:Walk(z,1),115);
                    if(Kerb(z)<.117f){
                        Mark(x-r-1.14f,x+r+1.14f,RoundToInt(54+Kerb(z)*500));
                        Mark(x-r-.57f,x+r+.57f,RoundToInt(12+Kerb(z)*900));
                    }
                    Mark(x-r+.008f,x+r-.008f,0);
                    if(z*2==Floor(z*2))
                        for(float p=Floor(left*2)/2;p<=right+.5f;p+=.5f)
                            buffer[RoundToInt((z-230)*2)*lawn.width+RoundToInt((p-305)*2)]=0;
                }
                // Match the neighbouring sidewalk survey up to the outside seam.
                if(bridge<1000)w.Rect(918.35f,706.2f,918.53f,b,111);
                else w.Rect(1036.491f,702.5f,1036.78f,b,111);
                g.Place(Add("接桥 "+bridge,frame),"Avenue_Join_"+bridge,false);
            }
            lawn.Apply(false,false);EditorUtility.SetDirty(lawn);
        }
    }
}
