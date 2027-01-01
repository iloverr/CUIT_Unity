using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {
    sealed partial class CampusRevision {

        static float Bow(float z)=>2.9f*Max(0,1-Pow((z-740)/18.76f,2));
        static Vector3 BowPanel(Vector3 p){
            p.x+=Bow(p.z)*Clamp01((p.x-747.64f)/1.61f)*Clamp01((p.y-4.7f)/.59f);
            return p;
        }
        void DiningGallery(){
            // Re-use the surveyed corners so each pane meets the raked mullions,
            // including the three narrow returns at either end of the arc.
            var t=LocalFrame("天泽楼 · 二层临窗餐区",w.site,753.5f,740,-90,5.39f);
            var mesh=w.Source(53);var vertices=mesh.vertices;
            var origin=w.Node(53).transform.position;
            var panes=new GardenMesh();
            var slot=mesh.GetSubMesh(6);
            Vector3 Survey(int i){
                var p=(origin+vertices[i])/Scale;
                return BowPanel(V(727+p.x,p.y,561-p.z));
            }
            Vector3 ToLocal(Vector3 p)=>V(740-p.z,p.y-5.39f,753.5f-p.x);
            int count=0;
            for(int i=slot.firstVertex;i<slot.firstVertex+slot.vertexCount;i+=4){
                var a=ToLocal(Survey(i));var b=ToLocal(Survey(i+1));
                var c=ToLocal(Survey(i+2));var d=ToLocal(Survey(i+3));
                if((a.y+b.y+c.y+d.y)*.25f>=3.48f)continue;
                panes.Pane(0xbcd4d6,a,d,c,b,0,4);count++;
            }
            if(count!=93)throw new Exception("Second floor glazing "+count);
            PorchGlass(t,panes,"Tianze_DiningGlass");
            var g=new GardenMesh();
            // The window face shifts out at every transom. The floor, ceiling
            // and guardrail follow their respective sections rather than a chord.
            float Face(float x,float h)=>2.93f-h*.1839f-Bow(740-x);
            const int ash=0xf0e9d8,alum=0x878986,metal=0x63666a;
            Vector3 Rim(int i,float h,float inset=0){
                float x=Lerp(-18.01f-.079f*h,18.31f+.034f*h,i/25f);
                return V(x,h,Face(x,h)+inset);
            }
            for(int i=0;i<25;i++){
                var a=Rim(i,.031f);var b=Rim(i+1,.031f);
                var c=Rim(i,3.407f);var d=Rim(i+1,3.407f);
                g.Quad("retailTile",0xd1c6b4,a,V(a.x,a.y,5.88f),V(b.x,b.y,5.88f),b);
                g.Quad("retailWall",ash,c,d,V(d.x,d.y,5.88f),V(c.x,c.y,5.88f));
                g.Beam("retailStone",0xc4baa2,c+Y*.013f,d+Y*.013f,.172f,.138f);
                g.Beam("alloy",alum,a+Z*.148f,Rim(i,1.037f,.337f),.033f,.032f);
                foreach(float h in new[]{.335f,.595f,.836f,1.035f})
                    g.Stem("alloy",alum,Rim(i,h,.148f+h*.182f),Rim(i+1,h,.148f+h*.182f),.018f,.018f,7);
                var led=(c+d)*.5f+Z*.318f;
                g.Stem("opal",0xfff3d4,led-Y*.061f,led,.065f,.065f,12,true);
            }
            // White strip lights are set into three recessed ceiling tracks.
            for(int row=0;row<3;row++){
                float z=.91f+row*1.39f,wid=row==0?24.2f:35.32f;
                Block(g,"retailStone",0x858785,0,3.382f,z,wid,.075f,.351f);
                int cells=row==0?6:9;
                for(int n=0;n<cells;n++)
                    Block(g,"opal",0xf9faff,(n-(cells-1)*.5f)*wid/cells,3.343f,z,wid/cells-.058f,.027f,.268f);
            }
            Block(g,"retailWall",ash,.12f,1.75f,5.831f,36.66f,3.51f,.172f);
            Block(g,"retailWood",0xba8c57,.12f,.64f,5.719f,36.66f,1.24f,.115f);
            for(int j=-3;j<=3;j++){
                float x=j*5.56f;
                Block(g,"retailStone",0x79766b,x,1.517f,5.679f,3.634f,2.511f,.13f);
                Block(g,"retailWall",0xe9e6d5,x,1.547f,5.602f,3.451f,2.244f,.029f);
                Block(g,"retailStone",0xceb78d,x,1.106f,5.414f,3.836f,.103f,.581f);
                for(int k=-1;k<=1;k++){
                    Block(g,"retailWood",0x754833,x+k*1.086f,2.25f,5.547f,.99f,.525f,.06f);
                    Block(g,"opal",0xf8dec2,x+k*1.086f,2.25f,5.509f,.936f,.474f,.028f);
                }
            }
            for(int j=0;j<12;j++){
                float x=(j-5.5f)*2.787f;
                float z=Face(x,0)+1.536f;
                if(j%3==0){
                    float cx=x-1.272f;
                    var foot=V(cx,.037f,Face(cx,0)+.88f);
                    g.Stem("retailWall",0xe3dfd0,foot,foot+Y*3.38f,.202f,.202f,16);
                }
                Block(g,"retailWood",0xd7b284,x,.801f,z,.857f,.066f,1.356f);
                Block(g,"retailStone",0xbcb8ae,x,.757f,z,.73f,.057f,1.249f);
                foreach(int sign in new[]{-1,1}){
                    float sx=x+sign*.69f;
                    foreach(float k in new[]{-.446f,.446f}){
                        Block(g,"alloy",metal,x+.328f*sign,.394f,z+k,.056f,.736f,.058f);
                        Block(g,"alloy",metal,sx,.239f,z+k,.061f,.416f,.061f);
                        Block(g,"alloy",alum,sx,.063f,z+k,.386f,.056f,.066f);
                    }
                    Block(g,"retailWood",j%3==0?0xad8250:0xb99863,sx,.47f,z,.348f,.072f,1.25f);
                }
            }
            g.Place(t,"Tianze_Dining");
        }

        void DiningEntry(){
            // Retain the stone portal, lettering, metal divisions, bronze pulls
            // and surveyed three-step flight. Cut the backing behind the glass only.
            var t=Frame("第二食堂 · 门厅和两侧落地窗",748.89f,737.08f,-90);
            w.Cut(49,t,BoxLimits(-14.94f,.29f,.93f,14.94f,4.395f,5.47f));
            w.Change(52,(slot,p,c)=>slot!=0||p.y>5);
            var front=w.Node(52);
            CampusCut.Carve(front,front.sharedMesh,t,w.Id(52),BoxLimits(-5.912f,.49f,.081f,5.912f,3.616f,1.39f));
            var g=new GardenMesh();var glass=new GardenMesh();
            // View from the plaza. Glazing in the two restaurant bays is inset
            // 36 cm on either side of the main entrance.
            foreach(int side in new[]{-1,0,1}){
                float x=side*11.572f,floor=side==0?.49f:.28f,top=side==0?3.63f:4.42f;
                float face=side==0?0:.36f,bay=side==0?5.94f:3.495f;
                glass.Pane(0xc2c7b9,V(x-bay,floor,face),V(x-bay,top,face),V(x+bay,top,face),V(x+bay,floor,face),0,4);
                Block(g,"retailWall",0xe9dfc8,x,(top+floor)*.5f,5.98f,2*bay+.1f,top-floor,.194f);
                Block(g,"retailTile",0xe5d3a8,x,floor-.044f,2.973f,2*bay,.092f,5.92f-face);
                Block(g,"retailWall",0xf1eddd,x,top+.036f,2.97f,2*bay,.103f,5.91f-face);
                for(int j=-1;j<=1;j+=2){
                    Block(g,"retailWall",0xe0d5c3,x+j*bay,(top+floor)*.5f,2.99f,.136f,top-floor,5.88f-face);
                    float light=x+j*bay*.487f;
                    if(side==0){
                        Block(g,"opal",0xffefc7,light,3.58f,3.38f,4.99f,.068f,.17f);
                        Block(g,"retailWood",0x926443,light,1.934f,5.767f,5.637f,2.87f,.152f);
                        for(int i=0;i<4;i++)Block(g,"retailWall",0xebd5b3,light+(i-1.5f)*1.26f,2.02f,5.637f,1.16f,2.21f,.211f);
                    }else{
                        // Suspended round fittings visible below the curved curtain wall.
                        var p=V(light,3.472f,2.41f);
                        g.Stem("alloy",steel,p,p+Y*.947f,.018f,.018f);
                        g.Stem("opal",0xffeacf,p-Y*.125f,p+Y*.115f,.179f,.187f,14,true);
                        for(int segment=0;segment<26;segment++){
                            Vector3 Ring(int k)=>p+Y*.668f+Radial(k*(PI/13))*1.218f;
                            g.Beam("opal",0xffebbc,Ring(segment),Ring(segment+1),.11f,.096f);
                        }
                    }
                }
                if(side==0)continue;
                Block(g,"retailWood",0xb09164,x,.954f,3.94f,6.573f,1.313f,.886f);
                Block(g,"retailStone",0xeee8dc,x,1.621f,3.938f,6.671f,.101f,1.046f);
                for(int i=0;i<6;i++){
                    float bx=x+(i-2.5f)*1.02f;
                    Block(g,"retailStone",0x805941,bx,2.91f,4.31f,.98f,1.056f,.165f);
                    Block(g,"retailWall",i%3==1?0xe9cd9f:0xb45635,bx,2.91f,4.21f,.886f,.962f,.066f);
                    Block(g,"retailWall",0xf5dcac,bx,3.158f,4.166f,.658f,.096f,.048f);
                    foreach(int k in new[]{0,1,2})
                        g.Stem("retailWood",0x956849,bx*X+V(0,1.691f,.36f*k+3.616f),
                             bx*X+V(0,1.747f,.36f*k+3.616f),.122f,.153f,10,true);
                }
            }
            // Thin cantilevered canopy above the lettering. Each glass bay has
            // a slight fall to the outer lip so it can be seen from the steps.
            for(int j=0;j<=12;j++){
                float a=(j-6)*1.006f;
                var start=V(a,4.681f,-1.798f);
                var end=V(a,4.611f,-5.389f);
                g.Beam("paintedSteel",0x58848a,start,end,.087f,.141f);
                if(j==12)continue;
                var step=X*1.006f;
                glass.Pane(0xb1d7dc,start+Y*.024f,end+Y*.024f,end+step+Y*.024f,start+step+Y*.024f,0,4);
            }
            Block(g,"alloy",0x749c99,0,4.595f,-5.169f,12.29f,.113f,.126f);
            Block(g,"alloy",0x59898a,0,4.668f,-2.905f,12.18f,.153f,.124f);
            var pot=V(7.803f,.113f,-2.925f);
            g.Stem("granite",0x646454,pot,pot+Y*.663f,.372f,.527f,18,true);
            g.Stem("gardenSoil",0x665041,pot+Y*.663f,pot+Y*.698f,.489f,.489f,18,true);
            VergeTree(t,pot+Y*.693f,0,.321f,.318f);
            w.Disc(748.89f-pot.z,737.08f-pot.x,.513f);
            PorchGlass(t,glass,"Tianze_LobbyGlass");
            // Flanking handrails with a return over each nosing and stone anti-slip strips.
            foreach(int side in new[]{-1,1}){
                float x=side*6.314f;
                Vector3 prev=default;
                for(int j=0;j<4;j++){
                    float y=j<2?.48f:j==2?.32f:.16f;
                    var b=V(x,y,new[]{-.384f,-1.589f,-1.918f,-2.341f}[j]);
                    var p=b+Y*(j==1?.875f:.95f);
                    g.Stem("polished",steel,b,p,.034f,.034f,10,true);
                    g.Stem("polished",0x979692,b,b+Y*.07f,.077f,.069f,10,true);
                    if(j>0)foreach(float dh in new[]{0f,-.365f,-.593f}){
                        float r=dh==0?.045f:.017f;
                        g.Stem("polished",0xacb1ad,prev+Y*dh,p+Y*dh,r,r,10,true);
                    }
                    prev=p;
                }
                w.Rect(749.26f,737.08f-x-.124f,751.31f,737.08f-x+.124f);
            }
            for(int k=0;k<3;k++){
                float depth=1.69f+.4f*k,level=.48f-.16f*k;
                for(int i=1;i<=3;i++)Block(g,"iron",0x605951,0,level+.001f,-depth+i*.032f,12.271f,.005f,.015f);
                w.Rect(748.89f+(k==0?.132f:depth-.399f),731.05f,748.89f+depth,743.11f,RoundToInt(level*1000));
            }
            w.Rect(748.79f,731,749.06f,743.16f);
            g.Place(t,"Tianze_Lobby");
        }
    }
}
