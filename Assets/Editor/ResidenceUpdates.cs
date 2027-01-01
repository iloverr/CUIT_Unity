using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {
    sealed partial class CampusRevision {
        public static bool SouthEntrance(int num)=>num is 3 or 4 or 5 or 6 or 9 or 12;
        // Right and left are seen from the footpath, looking towards the lobby.
        public static float BinSide(int num)=>num is 9 or 11 or 12?1:-1;
        static void Bin(GardenMesh g,Vector3 foot,float yaw,int shade){
            var q=Quaternion.Euler(0,yaw,0);
            var u=q*X;var v=q*Z;
            Vector3 P(float x,float y,float z)=>foot+u*x+Y*y+v*z;
            void Rail(float x,float y,float z,float a,float h,float b,int color){
                g.Oriented("paintedSteel",color,P(x,y,z),u*(a*.5f),Y*(h*.5f),v*(b*.5f));
            }
            for(int j=0;j<4;j++){
                Vector3 Corner(int k,float width,float depth,float height)=>
                    P((k%4 is 0 or 3?-1:1)*width,height,(k%4<2?-1:1)*depth);
                var a=Corner(j,.272f,.274f,.139f);var b=Corner(j+1,.272f,.274f,.139f);
                var c=Corner(j+1,.325f,.344f,1.023f);var d=Corner(j,.325f,.344f,1.023f);
                g.Quad("resin",shade,b,a,d,c,.78f,1.1f);
            }
            Rail(0,.14f,0,.532f,.065f,.55f,0x25292a);
            Rail(0,1.007f,0,.691f,.059f,.739f,0x202625);
            Rail(0,1.066f,-.01f,.712f,.058f,.751f,0x363b3d);
            Rail(0,1.11f,.008f,.59f,.052f,.594f,0x30363a);
            Rail(0,1.092f,-.375f,.225f,.04f,.077f,0x151b1e);
            g.Stem("resin",0x191d20,P(-.296f,1.127f,.394f),P(.296f,1.127f,.394f),.027f,.027f,9,true);
            for(int k=-1;k<=1;k+=2){
                Rail(k*.215f,1.099f,.36f,.077f,.097f,.117f,shade);
                Rail(k*.199f,1.144f,.037f,.041f,.017f,.491f,0x434949);
                var ax=P(k*.235f,.115f,.233f);
                g.Stem("rubber",black,ax-u*.049f,ax+u*.049f,.114f,.114f,12,true);
                g.Stem("alloy",0x797d7a,ax,ax+k*u*.059f,.042f,.042f,8,true);
                g.Beam("resin",0x34393b,P(k*.217f,.212f,-.284f),P(k*.238f,.978f,-.344f),.021f,.012f);
            }
        }
        void Residences(){
            for(int j=0;j<homes.Length;j++)Residence(j);
        }
        void Residence(int j){
            var (x,z,_,wasNorth)=homes[j];
            int number=j+1,index=j+26;
            bool south=SouthEntrance(number);
            int s=south?1:-1;
            var t=Frame(number+" 幢 · "+(south?"南":"北")+"门与两列垃圾桶",x,z,south?0:180);
            var node=w.Node(index);
            var src=Prior(index,"_balcony");
            var unit=w.campus.Find(BalconyRoot).Find(w.data.rows[index].name+" · 晾台");
            // Always start from the surveyed facade. Only turn the central bays.
            bool turn=south==wasNorth;
            if(turn)CampusCut.TurnCore(node,src,t,w.Id(index),6.89f);
            else node.sharedMesh=src;
            foreach(var detail in unit.GetComponentsInChildren<MeshFilter>()){
                string baseName=detail.sharedMesh.name.Replace("_turned","");
                var raw=Read<Mesh>("Gardens/"+baseName+".asset");
                if(turn)CampusCut.TurnCore(detail,raw,t,baseName+"_turned",6.89f);
                else detail.sharedMesh=raw;
                EditorUtility.SetDirty(detail);
            }
            EditorUtility.SetDirty(node);
            if(turn){
                w.Rect(x-6.87f,z-s*12.99f,x+6.87f,z-s*10.63f,111);
                w.Rect(x-2.34f,z-s*10.26f,x+2.34f,z-s*11.32f);
            }
            var g=new GardenMesh();
            float side=BinSide(number);
            // The southern lane at 4 and the separate cabin at 7 leave less than two
            // metres in front of the entrance. Keep the two ranks beside the returns.
            // At 9 the service centre shares the same approach. Keep its frontage clear.
            bool compact=number is 4 or 7 or 9;
            float px=side*(compact?8.48f:5.86f);
            float d=compact?11.556f:14.86f;
            int n=number==9?3:4;
            float frontage=(compact?n:2)*.763f+.18f,depth=(compact?2:n)*.82f+.156f;
            Block(g,"granite",0xafaba0,px,.067f,-d,frontage,.114f,depth);
            for(int r=0;r<2;r++)for(int i=0;i<n;i++){
                float a=(i-(n-1)*.5f),b=r-.5f;
                var p=V(px+(compact?a:b)*.762f,.126f,-d+(compact?b:a)*.804f);
                Bin(g,p,F(-2.8f,2.8f),i%2==0?0x282e31:0x242a2d);
            }
            if(number==2){
                // Link the north steps to the existing east-west footpath.
                const float start=11.48f,end=17.97f;
                Block(g,"joint",0x737573,0,.032f,-(end+start)/2,13.78f,.105f,end-start);
                for(int u=0;u<22;u++)for(int r=0;r<10;r++){
                    float pitch=(end-start)/10;
                    int tint=(u%9<2&&r%8<2)?0x929799:0xd3d1c7;
                    g.Box("slab",tint,V((u-10.5f)*(13.78f/22),.086f,-start-(r+.5f)*pitch),V(13.78f/22-.008f,.05f,pitch-.009f),F(.94f,1.03f));
                }
                w.Rect(x-6.86f,z-end,x+6.86f,z-start,111);
            }
            // Three cut-stone steps between the apron and the glass doors.
            for(int k=0;k<3;k++){
                w.Rect(x-3.85f,z+s*(k==0?11.03f:11.6f+(k-1)*.59f),
                       x+3.85f,z+s*(11.61f+k*.59f),510-170*k);
            }
            foreach(int a in new[]{-1,1})w.Rect(x+a*5.44f,z+s*10,x+a*6.94f,z+s*12.73f);
            w.Rect(x-4.31f,z+s*10.3f,x+4.31f,z+s*11);
            w.Rect(x+s*px-frontage/2,z+s*d-depth/2,x+s*px+frontage/2,z+s*d+depth/2);
            g.Place(t,"Home_Bins_"+number.ToString("D2"));
        }
    }
}
