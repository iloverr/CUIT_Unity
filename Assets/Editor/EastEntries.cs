using UnityEngine;
using System;
using static UnityEngine.Mathf;
using static CampusViews;

// Local +x is the outward normal of each end wall, +z points to the viewer's right.
public static partial class CampusBuild {
    static (Vector3 pos,float turn,float span) EastTip(int j){
        float t=-.40f+.192f*j;
        return (At(681+399*Cos(t),475+399*Sin(t)),(j==4?t-.16f:t)*Rad2Deg,j==4?103.65f:100);
    }
    static float Throat(int j)=>-.075f*EastTip(j).span;
    static float Opening(float f)=>Lerp(4.932f,7.192f,f);
    static float Approach(int j)=>new[]{19.47f,24.09f,29.87f,31.57f,28.61f}[j]-5.18f;
    static readonly int[] WingColours={0x984932,0x145484,0x648440,0x854047,0xa76a14};

    // Slab joints are physical, so the foreground joints and risers stay sharp at eye level.
    static void Apron(GardenMesh g,float start,float end,float width,float y,int cols,int rows){
        float w=width/cols,dx=(end-start)/rows;
        g.Box("joint",0x736e67,V((start+end)*.5f,y-.082f,0),V(end-start,.127f,width));
        for(int i=0;i<rows;i++)for(int j=0;j<cols;j++){
            int color=(j==0||j==cols-1)&&cols>6 ? 0xaaa9a0:0xcec9bf;
            g.Box("slab",color,V(start+dx*(i+.5f),y-.043f,w*(j+.5f-cols*.5f)),V(dx-.009f,.086f,w-.009f),F(.916f,1.026f));
        }
    }

    // Clear glazed double doors within a full-height metal mullion grid.
    static void EastDoor(Transform parent,string id,GardenMesh g,float x,float y,float half,float top,int cells) {
        const int frame=0x43515c, satin=0xbbbeb9;
        var clear=new GardenMesh();
        float span=half*2/cells;
        for(int i=0;i<cells;i++){
            float z=-half+i*span;
            bool leaf=Abs(z+span*.5f)<span;
            float sill=leaf?y:y+.177f;
            if(!leaf)g.Box("granite",0x8f918d,V(x-.014f,y+.084f,z+span*.5f),V(.269f,.231f,span));
            float rail=y+2.546f;
            clear.Pane(leaf?0xbcc9ce:0xb2c0c5,V(x,sill,z),V(x,sill,z+span),V(x,rail,z+span),V(x,rail,z),i);
            clear.Pane(0xcddee1,V(x,rail,z),V(x,rail,z+span),V(x,top,z+span),V(x,top,z),i+1);
        }
        clear.Place(Add("出入口门玻璃 · 双扇及固定亮窗",parent),id);
        for(int i=0;i<=cells;i++)g.Box("frame",frame,V(x+.029f,(y+top)*.5f,-half+span*i),V(.132f,top-y,i*2==cells?.043f:.077f));
        foreach(float h in new[]{y+.052f,y+2.53f,top-.062f})
            g.Box("frame",frame,V(x+.047f,h,0),V(.139f,.111f,2*half+.164f));
        for(int d=-1;d<=1;d+=2){
            g.Stem("polished",satin,V(x+.219f,y+.69f,.155f*d),V(x+.219f,y+1.811f,.155f*d),.027f,.027f,10,true);
            foreach(float h in new[]{.739f,1.749f})g.Stem("polished",satin,V(x+.01f,y+h,.155f*d),V(x+.218f,y+h,.155f*d),.019f,.019f);
            g.Box("frame",0x697678,V(x+.101f,y+.138f,d*span*.5f),V(.021f,.117f,span-.074f));
            g.Box("alloy",0x8b918f,V(x+.131f,y+2.385f,d*span*.773f),V(.093f,.118f,.435f));
        }
        g.Box("alloy",0xabaaa3,V(x+.097f,y+.018f,0),V(.264f,.034f,2*span));
    }

    static void LectureEnd(Transform campus,Transform area,Entry row,int wing) {
        var info=EastTip(wing);
        var t=Spot("文博楼 "+(char)('A'+wing)+" 座 · 东门",area,info.pos,info.turn);
        t.localScale=Vector3.one*Scale;
        float span=info.span,rise=span/80,door=Throat(wing);
        const float edge=14.96f;
        float Top(float x)=>26.2f-22.25f*Pow(1+x/span,2.48f);
        CampusCut.Carve(Original(campus,row),Read<Mesh>("Meshes/"+row.id+".asset"),t,row.id+"_entry",
            BoxLimits(-8*rise+.00023f,-1,-16,3,14,16));
        ReplaceRoofSkin(Original(campus,row),row,t,span);
        WenboGlazing(t,span,wing);
        var metal=new GardenMesh();
        var wall=new GardenMesh();
        var forecourt=new GardenMesh();

        // The final eight panels use the existing continuous roof curve. The central strip
        // terminates at the lintel. Both flanks then splay out towards the road.
        for(int n=-8;n<0;n++){
            float a=n*rise,b=(n+1)*rise,y=Top(a),h=Top(b);
            float l=n<-6?0:Opening((n+6)/6f),r=n<-6?0:Opening((n+7)/6f);
            for(int d=-1;d<=1;d+=2){
                Vector3 A(float z,float offset)=>V(a,y+offset,z*d);
                Vector3 B(float z,float offset)=>V(b,h+offset,z*d);
                void Roof(float low,float high,float dy,int tint){
                    if(l>=high)return;
                    float p=Max(low,l),q=Max(low,r);
                    if(r<=high)metal.Quad("enamel",tint,A(p,dy),A(high,dy),B(high,dy),B(q,dy));
                    else {
                        float k=(high-l)/(r-l);
                        var end=Vector3.Lerp(A(high,dy),B(high,dy),k);
                        metal.Triangle("enamel",tint,A(p,dy),A(high,dy),end);
                        if(low>l)metal.Triangle("enamel",tint,A(p,dy),end,Vector3.Lerp(A(low,dy),B(low,dy),(low-l)/(r-l)));
                    }
                }
                void Edge(float p,float q,float u,float v,int tint){
                    metal.Quad("zinc",tint,A(p,u),B(q,u),B(q,v),A(p,v));
                }
                void Fold(float p,float q,float dir){
                    Edge(p,q,-1.04f,-.84f,0x48535f);
                    Edge(p,q,-.84f,-.13f,(n&1)==1?0x95a2ad:0x9eabb4);
                    Edge(p,q,-.13f,.05f,0xd4dadd);
                    metal.Beam("frame",0x748793,A(p,.059f),B(q,.059f),.21f,.097f);
                    metal.Beam("frame",0x64727d,A(p+dir*.009f,-.84f),A(p+dir*.009f,-.09f),.036f,.027f);
                }
                Roof(0,edge,0,0xc2cace);
                metal.Quad("alloy",0x6d777b,A(l,-1.04f),B(r,-1.04f),B(edge,-1.04f),A(edge,-1.04f));
                Fold(edge,edge,1);
                if(l>0){
                    Fold(l,r,-1);
                    // Stepped limestone skirting and fine reveals run the full depth of the recess.
                    wall.Quad("class",0xeadfce,A(l+.19f,-y-.06f),B(r+.19f,-h-.06f),B(r+.19f,-.86f),A(l+.19f,-.86f));
                    for(int j=0;j<6;j++){
                        float k=j*.416f;
                        var low=A(l+.156f,k-y);
                        var high=B(r+.156f,k-h);
                        var side=(high-low).normalized;
                        var normal=-d*Vector3.Cross(side,Y);
                        low+=side*.005f;high-=side*.005f;
                        wall.Stone("limestone",0xd1c5b4,low,high,high+Y*.405f,low+Y*.405f,
                            normal,.047f,.006f,F(.928f,1.017f));
                    }
                    wall.Beam("granite",0x777a76,A(l+.13f,-y+.13f),B(r+.13f,-h+.13f),.123f,.26f);
                    wall.Beam("alloy",0xbab3a8,A(l+.14f,2.517f-y),B(r+.14f,2.517f-h),.1f,.055f);
                    wall.Beam("granite",0xded7c9,A(l+.165f,2.53f-y),A(l+.165f,-1.04f),.043f,.042f);
                }
                wall.Quad("class",0xf8f6ed,V(a,-.05f,14*d),V(b,-.05f,14*d),B(14,-.8f),A(14,-.8f));
                for(int j=0;j<2;j++){
                    float sill=j*4.52f+1.22f;
                    float sa=Min(sill+2.33f,y-1.19f),sb=Min(sill+2.33f,h-1.19f);
                    if(sa<=sill+.025f)continue;
                    float m=sb<sill?Lerp(a,b,(sa-sill)/(sa-sb)):b;
                    sb=Max(sill+.009f,sb);
                    var p=V(a,sill,14.049f*d);var q=V(m,sill,14.049f*d);
                    var u=V(a,sa,14.049f*d);var v=V(m,sb,14.049f*d);
                    wall.Pane(0xcdd5d6,p,q,v,u,n+8);
                    wall.Beam("frame",0x556166,p,u,.094f,.168f);
                    wall.Beam("frame",0x6b7274,u,v,.145f,.081f);
                    wall.Beam("granite",0xa7a9a6,p-.13f*Y,q-.13f*Y,.321f,.157f);
                    if(sb>sill+1.72f)wall.Beam("frame",0x758996,p+1.65f*Y,q+1.65f*Y,.11f,.049f);
                }
            }
        }

        float lintel=Top(door);
        float half=Opening(0);
        metal.Box("zinc",0x8e9aa5,V(door-.046f,lintel-.5f,0),V(.174f,1.08f,half*2+.164f));
        metal.Box("frame",0x55616c,V(door+.032f,lintel-.965f,0),V(.185f,.183f,2*half+.07f));
        metal.Box("frame",0xd4dadd,V(door+.032f,lintel,0),V(.195f,.154f,2*half+.23f));
        for(int j=-4;j<=4;j++)if(j!=0)
            metal.Box("frame",0x59606a,V(door+.047f,lintel-.454f,j*1.122f),V(.026f,.861f,.028f));
        wall.Box("enamel",WingColours[wing],V(door+.101f,lintel-.462f,0),V(.07f,.741f,1.682f));
        ImportWord(wall,13+wing,0xfcfaef,V(door+.139f,lintel-.687f,0),-90);
        float face=door-.16f;
        EastDoor(t,"Wenbo_EntryGlass_"+wing,wall,face,.122f,4.22f,3.585f,8);
        wall.Box("class",0xeee6d5,V(face-.02f,3.905f,0),V(.31f,.694f,9.952f));
        wall.Box("alloy",0x788189,V(face+.102f,3.684f,0),V(.424f,.129f,8.686f));
        wall.Box("alloy",0x77838a,V(door+.395f,3.54f,0),V(1.192f,.129f,8.725f));
        wall.Box("enamel",0xd6dbd7,V(door+.983f,3.562f,0),V(.117f,.179f,8.836f));
        float baseY=4.23f,chim=lintel-1.095f;
        for(int i=-4;i<4;i++){
            float z=i*1.046f;
            wall.Pane(0xb8c4cb,V(face,baseY,z),V(face,baseY,z+1.046f),V(face,chim,z+1.046f),V(face,chim,z),i+4);
            wall.Box("frame",0x566169,V(face+.028f,(baseY+chim)*.5f,z),V(.152f,chim-baseY,.084f));
        }
        foreach(float h in new[]{baseY,chim-.598f,chim})
            wall.Box("frame",0x58626a,V(face+.027f,h,0),V(.16f,.093f,8.51f));
        for(int d=-1;d<=1;d+=2){
            wall.Box("class",0xddd4c8,V(door-.068f,(chim+.152f)*.5f,d*4.633f),V(.684f,chim+.252f,.923f));
            wall.Box("frame",0x61676a,V(face+.012f,chim*.5f,d*4.21f),V(.188f,chim,.123f));
            wall.Box("renderCoat",0xe9e3d4,V(-.191f,1.532f,d*10.682f),V(.388f,3.19f,6.956f));
            for(int k=0;k<6;k++){
                float z=d*(7.254f+1.149f*(k+.5f));
                for(int j=0;j<6;j++){
                    var p=V(.047f,.0065f+j*.416f,z-.568f);
                    var q=p+Z*1.136f;
                    wall.Stone("limestone",0xd3c7b4,p,q,q+Y*.405f,p+Y*.405f,X,.066f,.006f,F(.91f,1.009f));
                }
                wall.Box("granite",0x7b7e7a,V(.03f,.09f,z),V(.142f,.269f,1.147f));
            }
            wall.Box("granite",0xbab3a8,V(.024f,2.518f,d*10.686f),V(.114f,.066f,6.94f));
            float mid=d*(edge+Opening(1))*.5f,len=edge-Opening(1);
            metal.Box("zinc",0x9ba8b3,V(-.03f,3.435f,mid),V(.167f,1.071f,len));
            metal.Box("frame",0x626f79,V(.032f,2.976f,mid),V(.172f,.175f,len));
            metal.Box("frame",0xcbd1d5,V(.032f,3.963f,mid),V(.203f,.144f,len+.128f));
            for(int i=0;i<=7;i++)
                metal.Box("frame",0x626e79,V(.062f,3.481f,mid+len*(i/7f-.5f)),V(.023f,.882f,.024f));
        }
        // The splayed apron is tessellated into courses to align with the angled reveals.
        const int courses=10;
        for(int i=0;i<courses;i++){
            float a=Lerp(door-.126f,0,i/(float)courses),b=Lerp(door-.126f,0,(i+1f)/courses);
            float w=Opening(i/(float)courses)+.17f,v=Opening((i+1f)/courses)+.17f;
            forecourt.Quad("joint",0x87837b,V(a,.10f,-w),V(a,.10f,w),V(b,.10f,v),V(b,.10f,-v));
            for(int j=-7;j<7;j++){
                float l=j/7f,r=(j+1)/7f;
                forecourt.Stone("slab",Abs(j+.5f)>5.9f?0xa7a69f:0xcdc9be,
                    V(a+.006f,.12f,l*w+.007f),V(a+.006f,.12f,r*w-.007f),V(b-.006f,.12f,r*v-.007f),
                    V(b-.006f,.12f,l*v+.007f),Y,.025f,.0038f,F(.917f,1.03f));
            }
        }
        Apron(forecourt,0,2.72f,14.64f,.119f,18,4);
        for(int d=-1;d<=1;d+=2){
            var from=V(door+.35f,.123f,d*(Opening(0)-.049f));
            var to=V(-.041f,.123f,d*(Opening(1)-.165f));
            forecourt.Beam("iron",0x303432,from,to,.189f,.013f);
            for(int k=0;k<=74;k++){
                Vector3 p=Vector3.Lerp(from,to,k/74f)+.009f*Y;
                forecourt.Beam("iron",0x788086,p-V(.025f,0,-d*.081f),p+V(.025f,0,-d*.081f),.037f,.009f);
            }
        }
        float road=Approach(wing);
        Apron(forecourt,2.72f,road,4.8f,.086f,6,RoundToInt((road-2.72f)/.821f));
        wall.Place(Add("教学区 · 内退玻璃门和石材端墙",t),"Wenbo_Front_"+wing);
        metal.Place(Add("分叉弧顶与斜向收边",t),"Wenbo_Roof_"+wing);
        forecourt.Place(Add("内凹门前铺装与文汇路引道",t),"Wenbo_Path_"+wing);
    }
    static void EastEntries(Transform campus,Transform parent,Data data){
        random=new System.Random(241228);
        var wings=Add("文博楼 · 五座东侧门廊",parent);
        for(int j=0;j<5;j++)LectureEnd(campus,wings,data.rows[18+j],j);
        var training=Add("文道楼 · 东侧方楼",parent);
        for(int j=0;j<2;j++)TrainingAddition(training,j);
        Debug.Log("CAMPUS_EAST_WINGS 5 inset entrances with connecting walks");
    }
}
