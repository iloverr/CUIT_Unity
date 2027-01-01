using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {
    sealed partial class CampusRevision {

        const float fenceZ=851.15f;
        public static void RailLights(System.Action<Vector3> add){
            // Fix small downward lights to existing piers, never add poles on the footway.
            foreach(var (lo,hi) in new[]{(598f,755.29f),(816.94f,945.96f),(950.04f,1052f)}){
                int n=CeilToInt((hi-lo)/2.72f);
                for(int i=2;i<n;i+=4)add(V(Lerp(lo,hi,i/(float)n),2.088f,fenceZ-.245f));
            }
        }
        public static void SetBackWalkShrubs(Mesh mesh,Transform anchor){
            // Move both complete crowns in the original infill mesh onto the outer verge.
            var v=mesh.vertices;
            foreach(var (first,dx) in new[]{(3752,1.82f),(33376,.66f)}){
                var move=anchor.InverseTransformVector(-Z*(dx*Scale));
                for(int i=first;i<first+56;i++){
                    Vector3 p=anchor.TransformPoint(v[i])/Scale;
                    if(Abs(727+p.x-1075)>8 || Abs(561-p.z-851.5f)>3)
                        throw new Exception("East verge shrubs no longer match "+mesh.name);
                    v[i]+=move;
                }
            }
            mesh.vertices=v;
        }
        void LaySouthWalk(){
            // Remove both categories of old edge slabs before laying the new bed.
            // Site 195 also has a bend at the gym. Preserve its revised return.
            var t=Frame("南排宿舍 · 栏内人行小路",800,845);
            var g=new GardenMesh();
            // Remove superseded asphalt, curb returns and paint from the already
            // corrected campus road meshes. Preserve the gate square and side roads.
            foreach(int i in new[]{103,105,109}){
                var node=w.Node(i);
                CampusCut.Carve(node,node.sharedMesh,t,w.Id(i),
                    BoxLimits(SouthWalk.West-800,-.23f,-5.25f,SouthWalk.PlazaWest-800,.2f,3.58f),
                    BoxLimits(SouthWalk.PlazaEast-800,-.23f,-5.49f,SouthWalk.East-800,.2f,3.58f));
            }
            void Run(float left,float right,float edge,int[] ids){
                float d=SouthWalk.Width;
                var footprint=BoxLimits(left-800,-.5f,845-edge-d,right-800,.5f,845-edge);
                foreach(int i in ids){
                    var target=w.Node(i);
                    Mesh src=i==297?target.sharedMesh:w.Source(i);
                    CampusCut.Carve(target,src,t,w.Id(i),footprint);
                }
                // Keep a single two-metre asphalt ribbon on the fence side.
                float mid=(right+left)*.5f-800;
                Block(g,"asphalt",0x53595e,mid,.051f,845-edge-d*.5f,right-left,.120f,d);
                foreach(float z in new[]{edge-.061f,edge+d+.061f})
                    Block(g,"granite",0xaaa9a1,mid,.065f,845-z,right-left,.158f,.122f);
                float north=841.41f;
                float prev=left;
                foreach(float x in new[]{630f,680f,728f,867f,925f,948f,976f,1026f,1077f,right+1.1f}){
                    if(x<left||x>right+1.11f)continue;
                    float end=x-1.1f;
                    Block(g,"lawn",0x849f58,(prev+end)*.5f-800,.057f,845-(north+edge)*.5f,
                          end-prev,.168f,edge-north);
                    if(x<right)Block(g,"asphalt",0x555b61,x-800,.066f,845-(north+edge)*.5f,
                          2.2f,.15f,edge-north);
                    prev=x+1.1f;
                }
            }
            Run(SouthWalk.West,SouthWalk.PlazaWest,SouthWalk.EdgeWest,new[]{297,302,311,159});
            Run(SouthWalk.PlazaEast,SouthWalk.East,SouthWalk.EdgeEast,new[]{161,316,323,328,336});
            foreach(var batch in w.campus.GetComponentsInChildren<CampusInstances>()){
                if(!batch.fitGymPaving)continue;
                batch.southLane=true;EditorUtility.SetDirty(batch);
            }
            g.Place(t,"South_Walk",false);
            var lights=new GardenMesh();
            RailLights(p=>{
                var pt=V(p.x-800,p.y,845-p.z);
                lights.Box("paintedSteel",black,pt+V(0,.068f,-.088f),V(.311f,.091f,.431f));
                lights.Box("opal",0xf8efdf,pt,V(.242f,.064f,.181f));
                lights.Box("alloy",black,pt+V(0,-.023f,-.221f),V(.094f,.205f,.083f));
            });
            lights.Place(Add("栏柱下照灯",t),"South_WalkLights");
        }
        void SouthStreet(){
            // Keep the original window divisions, fascias and planted equipment.
            // The roof slab, its parapet and all the ducts translate together.
            w.Change(41,(slot,p,c)=>true,p=>{
                p.z+=3;
                if(p.y>7.35f||Abs(p.y-6.92f)<.007f)p.y+=3.6f;
                return p;
            });
            int row=0;
            foreach(var strip in new[]{(601.5f,754.5f,36),(818f,946f,30),(950f,1050f,24)}){
                var (lo,hi,n)=strip;
                float width=hi-lo,dx=width/n;
                var t=Frame("南门外街 · 三层商铺 "+(++row),.5f*(lo+hi),860);
                var g=new GardenMesh();
                // Third-storey spandrels are inset behind the eaves. A projecting
                // drip at the existing second-floor transom unifies the three runs.
                Block(g,"renderCoat",0xe4e0d6,0,8.962f,0,width,3.614f,14);
                Block(g,"granite",0xada9a1,0,7.29f,0,width+.424f,.22f,14.36f);
                Block(g,"enamel",white,0,7.48f,0,width+.394f,.167f,14.298f);
                for(int j=0;j<n;j++){
                    float x=(j+.5f)*dx-width*.5f;
                    Glazing(g,x,7.922f,-7.041f,dx-.58f,2.309f,4);
                    Block(g,"granite",stone,x,7.857f,-7.102f,dx-.457f,.144f,.259f);
                    Block(g,"alloy",0x6e7373,x,10.318f,-7.081f,dx-.497f,.148f,.218f);
                    Block(g,"mosaic",j%2==0?0xcac8bc:0xe0ded2,x-dx*.5f+.161f,9.088f,-7.043f,.319f,3.022f,.168f);
                    for(int level=0;level<3;level++){
                        float y=.98f+level*3.536f;
                        Block(g,"pane",j%4==1?0x98b2bd:0x849fac,x,y+1.056f,7.045f,2.574f,2.104f,.059f);
                        foreach(float sx in new[]{-1.29f,-.43f,.43f,1.29f})
                            Block(g,"alloy",steel,x+sx,y+1.061f,7.088f,.053f,2.14f,.081f);
                        foreach(float sy in new[]{0,1.61f,2.12f})
                            Block(g,"alloy",steel,x,y+sy,7.089f,2.643f,.056f,.083f);
                        Block(g,"granite",stone,x,y-.082f,7.11f,2.81f,.118f,.301f);
                        if(level==0)for(int k=-7;k<=7;k++)
                            Block(g,"paintedSteel",steel,x+k*.162f,y+1.056f,7.179f,.019f,2.084f,.018f);
                    }
                    if(j%4==0){
                        var pipe=V(x-dx*.47f,.11f,7.107f);
                        g.Stem("enamel",0xccccbf,pipe,pipe+Y*10.49f,.069f,.069f,12,true);
                        for(int k=0;k<6;k++)g.Box("alloy",steel,pipe+Y*(1+k*1.72f),V(.168f,.036f,.218f));
                    }
                }
                Block(g,"granite",0xb5aca3,0,.032f,-8.35f,width+.196f,.115f,2.71f);
                for(int j=0;j<n*4;j++){
                    float x=dx*((j+.5f)*.25f-n*.5f);
                    for(int k=0;k<3;k++)
                        Block(g,"slab",k==2?0xa8a79d:0xcac6ba,x,.083f,-7.45f-k*.9f,dx*.25f-.008f,.058f,.89f);
                }
                g.Place(t,"Street_Third_"+row);
                w.Rect(lo-.17f,849.6f,hi+.17f,853,-9);
                w.Rect(lo-.14f,852.95f,hi+.14f,867.15f);
                w.Rect(lo-.03f,867.17f,hi+.03f,869.69f,111);
            }
            w.Rect(SouthWalk.West,841.41f,SouthWalk.PlazaWest,SouthWalk.EdgeWest,141);
            w.Rect(SouthWalk.PlazaEast,841.41f,SouthWalk.East,SouthWalk.EdgeEast,141);
            // Restore the narrow walks where the earlier wall crossed the gaps.
            foreach(var (x1,x2) in new[]{(598f,601.3f),(754.7f,756f),(816f,817.8f),(946.18f,949.82f),(1050.2f,1052f)})
                w.Rect(x1,858.99f,x2,860.94f,-9);
            void Fence(string name,params Vector2[] path){
                var t=Frame("南商铺背面 · "+name,path[0].x,path[0].y);
                var g=new GardenMesh();
                Vector3 Pt(Vector2 pt)=>V(pt.x-path[0].x,0,path[0].y-pt.y);
                for(int i=1;i<path.Length;i++){
                    PerimeterSection(g,Pt(path[i-1]),Pt(path[i]));
                    w.Strip(path[i-1],path[i],.32f);
                }
                g.Place(t,"Street_Rail_"+name);
            }
            Fence("West",new Vector2(598,860),new Vector2(598,fenceZ),new Vector2(755.29f,fenceZ),new Vector2(755.29f,861));
            Fence("Middle",new Vector2(816.94f,861),new Vector2(816.94f,fenceZ),new Vector2(945.96f,fenceZ));
            Fence("East",new Vector2(950.04f,fenceZ),new Vector2(1052,fenceZ),new Vector2(1052,860));
            // Keep the whole inside pavement continuous right up to the plaza.
            w.Rect(SouthWalk.West,SouthWalk.EdgeWest,SouthWalk.PlazaWest,SouthWalk.EdgeWest+SouthWalk.Width,111);
            w.Rect(816,SouthWalk.EdgeEast,SouthWalk.East,SouthWalk.EdgeEast+SouthWalk.Width,111);
            Takeaway();
        }
        void Takeaway(){
            const int yellow=0xefa927,cream=0xf4f0e7;
            var t=Frame("南门东侧 · 外卖架与取餐步道",948,fenceZ);
            var shell=new GardenMesh();
            Block(shell,"paintedSteel",yellow,0,1.247f,0,4.1f,2.112f,.75f);
            Block(shell,"enamel",0xf6c44a,0,2.382f,0,4.46f,.18f,1.73f);
            Block(shell,"alloy",0x645c48,0,2.493f,0,4.508f,.043f,1.771f);
            for(int i=-2;i<=2;i++){
                float x=i*.991f;
                Block(shell,"paintedSteel",yellow,x,.206f,0,.074f,.27f,.633f);
                foreach(float z in new[]{-.285f,.285f})
                    Block(shell,"iron",steel,x,.124f,z,.139f,.056f,.149f);
                Block(shell,"enamel",yellow,x,2.286f,0,.041f,.044f,1.682f);
            }
            for(int side=-1;side<=1;side+=2){
                var f=Spot(side==1?"取餐面":"配送面",t,Vector3.zero,side==1?180:0);
                var g=new GardenMesh();
                Block(g,"opal",0xffe7ac,0,2.278f,-.692f,3.88f,.028f,.035f);
                Block(g,"enamel",0xf7bf40,0,2.109f,-.392f,4.061f,.345f,.075f);
                Label(g,19,0x453522,0,1.984f,-.438f,"enamel",.53f);
                for(int i=0;i<12;i++)for(int j=0;j<6;j++){
                    int number=6*(side==1?i:11-i)+j+1;
                    float x=(i-5.5f)*.332f,y=1.788f-j*.278f;
                    bool lit=(number*19%13)<5;
                    Block(g,"enamel",cream,x,y,-.392f,.322f,.267f,.052f);
                    Block(g,"alloy",0xbda675,x,y,-.421f,.178f,.143f,.019f);
                    Block(g,lit?"opal":"pane",lit?0xffc534:0xafa583,x,y,-.433f,.165f,.128f,.009f);
                    Block(g,"alloy",steel,x-.128f,y-.023f,-.421f,.018f,.06f,.013f);
                    if(number>9)Label(g,30+number/10,black,x-.029f,y-.032f,-.439f,"enamel",.73f);
                    Label(g,30+number%10,black,x+(number>9?.029f:0),y-.032f,-.439f,"enamel",.73f);
                }
                g.Place(f,"Parcel_Doors_"+(side==1?"Inside":"Street"));
            }
            // A level pickup apron inside the fence, with a narrow walk to the street.
            for(int j=0;j<30;j++){
                int count=j<4?8:5;
                for(int i=0;i<count;i++){
                    float x=(i-(count-1)*.5f)*.733f;
                    Block(shell,"slab",(i+j)%3==0?0xbdb7ab:0xd0c9bd,x,.048f,2.293f-.702f*j,.726f,.124f,.696f);
                }
            }
            shell.Place(t,"Parcel_Case");
            w.Rect(945.13f,848.52f,950.87f,851.44f,111);
            w.Rect(946.19f,851.42f,949.81f,869.56f,111);
            w.Rect(945.94f,850.69f,950.06f,851.61f);
        }
    }
}
