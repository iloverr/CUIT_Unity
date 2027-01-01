using UnityEngine;
using static UnityEngine.Mathf;
using static CampusViews;
public static partial class CampusBuild {
    sealed partial class SportsYard {
        // Opposing wire runs clipped to each panel, including the narrow gate returns.
        static void Diamond(GardenMesh g,Vector3 a,Vector3 b,float h){
            var d=b-a;
            float w=d.magnitude,lo=.106f,hi=h-.076f;
            var axis=d/w;var side=Vector3.Cross(axis,Y);
            const string key="paintedSteel";
            foreach(float y in new[]{lo,hi})g.Oriented(key,0x244633,(a+b)*.5f+Y*y,d*.5f,Y*.028f,side*.024f);
            for(int j=0;j<2;j++){
                var root=j==0?a:b;
                var u=axis*(j==0?1:-1);
                const float slope=1.36f;
                for(float x=-1.934f;x<w;x+=.134f){
                    float left=Max(0,x),right=Min(w,x+(hi-lo)/slope);
                    if(right-left<.002f)continue;
                    Vector3 Wire(float t)=>root+u*t+Y*(lo+(t-x)*slope)+side*(j==0?.004f:-.004f);
                    g.Beam(key,0x355f42,Wire(left),Wire(right),.0074f,.0074f);
                }
            }
        }
        void StandGate(float z,int side){
            var g=new GardenMesh();
            const int frame=0x214335;
            const string key="paintedSteel";
            const float jamb=330.10f;
            var outer=P(ReturnX,z);var inner=P(jamb,z);
            foreach(var p in new[]{outer,inner}){
                g.Stem(key,frame,p,p+FieldHeight*Y,.083f,.078f,12,true);
                g.Stem("iron",0x36423b,p,p+.21f*Y,.123f,.1f,12,true);
            }
            var end=P(331.21f,z);
            Diamond(g,inner,end,FieldHeight);
            g.Box(key,frame,end+Y*FieldHeight*.5f,V(.077f,FieldHeight,.084f));
            g.Beam(key,frame,outer+Y*(FieldHeight-.056f),end+Y*(FieldHeight-.056f),.097f,.099f);
            var offset=Z*(side*1.653f);
            foreach(float x in new[]{ReturnX,jamb}){
                var p=P(x,z)+X*(x==jamb?.113f:-.114f);
                var t=p+offset;
                Diamond(g,p,t,FieldHeight-.178f);
                foreach(var pt in new[]{p,t})
                    g.Box(key,frame,pt+Y*(FieldHeight*.5f-.066f),V(.059f,FieldHeight-.211f,.059f));
                foreach(float y in new[]{.29f,2.14f})g.Stem("alloy",0x566556,P(x,z,y),p+Y*y,.041f,.041f,8,true);
                g.Box("alloy",0x626b6b,t+Y*1.19f,V(.085f,.214f,.146f));
                work.Strip(Q(x,z),Q(x,z-side*1.653f),.174f);
            }
            var pole=outer-X*.321f+Z*.417f*side;
            g.Stem("enamel",0xd0cec5,pole,pole+Y*3.38f,.067f,.052f,10,true);
            g.Box("enamel",0xd7d5ca,pole+Y*2.927f,V(.29f,.514f,.361f));
            g.Box("granite",0x7d807b,pole+Y*.096f,V(.376f,.214f,.372f));
            g.Box("iron",0x374240,pole+Y*2.839f-X*.15f,V(.018f,.106f,.19f));
            var threshold=Q((ReturnX+jamb)*.5f,z);
            g.Box("granite",0xa5a092,P(threshold,.033f),V(jamb-ReturnX,.072f,.404f));
            work.Rect(ReturnX+.1f,z-3.47f,jamb-.1f,z+3.47f,49);
            work.Strip(Q(jamb,z),Q(331.25f,z),.217f);
            work.Disc(ReturnX-.321f,z-side*.417f,.285f);
            g.Place(Add(side<0?"主席台后场 · 左门":"主席台后场 · 右门",zone),side<0?"Stand_Left":"Stand_Right");
        }
        void RearStand(){
            var g=new GardenMesh();
            const int mullion=0x344649;
            const string key="paintedSteel";
            void Box(string mat,int tint,float x,float y,float z,float w,float h,float d){
                g.Box(mat,tint,P(x,z,y),V(w,h,d));
            }
            // Porcelain piers, sill returns and individual reflective lights.
            Box("mosaic",0xcdbfa9,331.079f,2.945f,758,.264f,5.892f,87.23f);
            Box("granite",0x776f62,330.916f,.327f,758,.106f,.619f,87.29f);
            Box("granite",0xb7ad9d,330.98f,5.761f,758,.546f,.283f,87.43f);
            void Glass(float z,float w,float y,float h,int cols,bool door){
                Box(key,mullion,330.908f,y,z,.094f,h+.119f,w+.121f);
                float step=w/cols;
                for(int j=0;j<cols;j++){
                    float m=z-w*.5f+step*(j+.5f);
                    var p=P(330.85f,m,y);
                    var u=Z*(step*.5f-.023f);var v=Y*(h*.5f-.031f);
                    g.Quad("pane",0xa7c2c6,p+u-v,p+u+v,p-u+v,p-u-v);
                    Box("alloy",0x6d7576,330.853f,y,m+step*.5f,.069f,h,.039f);
                }
                Box("alloy",0x667274,330.829f,y+h*.246f,z,.052f,.048f,w);
                if(!door)Box("granite",0xd5c9b5,330.825f,y-.5f*h-.063f,z,.259f,.107f,w+.246f);
                else{
                    foreach(float side in new[]{-1f,1f}){
                        float zz=z+side*.113f;
                        g.Stem("polished",0xb9b9b6,P(330.692f,zz,.892f),P(330.692f,zz,1.644f),.017f,.017f,9,true);
                        foreach(float t in new[]{.962f,1.58f})Box("polished",0xb9b9b6,330.752f,t,zz,.135f,.027f,.026f);
                    }
                    Box("granite",0xb0aba2,330.476f,.095f,z,1.106f,.159f,2.091f);
                    Box("alloy",0x6a747a,330.465f,3.088f,z,1.227f,.119f,2.333f);
                    Box("opal",0xffe2b7,330.251f,3.019f,z,.231f,.027f,.79f);
                }
            }
            for(int i=0;i<18;i++){
                float z=758+(i-8.5f)*4.29f;
                Glass(z,3.693f,2.12f,2.313f,4,false);
                Glass(z,3.693f,4.481f,1.438f,4,false);
                Box("renderCoat",0xdbd4c2,330.916f,2.954f,z-2.145f,.287f,5.467f,.318f);
            }
            foreach(int s in new[]{-1,1}){
                float end=758+s*43.59f,door=758+s*41.462f;
                Glass(door,1.802f,1.518f,2.708f,2,true);
                Glass(door,2.162f,4.418f,1.583f,2,false);
                Box("mosaic",0xc9bba4,331.73f,2.956f,end+s*.746f,1.902f,5.864f,1.49f);
                if(s<0){
                    Box("alloy",mullion,331.723f,2.148f,end-1.505f,1.527f,1.749f,.074f);
                    for(int i=0;i<2;i++)Box("pane",0xb8c9be,331.338f+.772f*i,2.151f,end-1.55f,.676f,1.603f,.028f);
                    Box("granite",0xc7baab,331.72f,1.219f,end-1.54f,1.625f,.097f,.243f);
                }else{
                    float edge=end+1.55f;
                    Box("alloy",mullion,331.69f,1.481f,edge,1.568f,2.841f,.11f);
                    Box("pane",0xcbe1da,331.69f,1.299f,edge+.065f,1.406f,2.298f,.036f);
                    Box("opal",0xf4e2c7,331.69f,2.668f,edge+.065f,1.406f,.334f,.034f);
                    Box("granite",0xb2aba3,331.69f,.058f,edge+.262f,1.657f,.136f,.564f);
                    Box("polished",0xb0b5b1,331.147f,1.143f,edge+.152f,.039f,.589f,.044f);
                    foreach(float y in new[]{.901f,1.386f})Box("polished",0xa9b1aa,331.147f,y,edge+.112f,.041f,.043f,.105f);
                }
                g.Stem("paintedSteel",0x635f55,P(330.731f,end),P(330.731f,end,5.716f),.069f,.069f,9,true);
                work.Rect(330.7f,Min(end,758+s*45.05f),332.76f,Max(end,758+s*45.05f));
                
            }
            for(int i=0;i<90;i++){
                float z=713.5f+i;
                Box("slab",0xaba598,328.608f,.015f,z,4.577f,.085f,.993f);
                Box("iron",0x606864,326.37f,.062f,z,.103f,.019f,.97f);
            }
            work.Rect(326.32f,713,330.77f,803,58);
            work.Rect(330.71f,714.36f,331.22f,801.64f);
            foreach(float door in new[]{716.538f,799.462f})
                work.Rect(329.9f,door-.98f,330.65f,door+.98f,166);
            g.Place(Add("主席台背立面 · 排窗、边门、门灯与排水",zone),"Stand_Windows");
        }
    }
}
