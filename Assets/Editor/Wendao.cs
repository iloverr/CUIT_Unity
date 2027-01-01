using UnityEngine;
using static UnityEngine.Mathf;
using static CampusViews;
public static partial class CampusBuild {
    // The south edges line up with the main building. Its north-east stair tower stays exposed.
    const float AdditionEnd=692f, AdditionHalf=5f;
    static float AdditionCenter(int j)=>487+58*j;
    static void TrainingAddition(Transform group,int j) {
        float z=AdditionCenter(j);
        var t=LocalFrame("文道楼 "+(char)('A'+j)+" 座 · 东侧方楼",group,AdditionEnd,z);
        var g=new GardenMesh();
        var trim=new GardenMesh();
        const int white=0xf8f6ed,body=0xeae8e0,band=0xe7e4d8,glass=0xbacecf,alum=0x62717a;
        const float half=AdditionHalf;
        const float length=8.53f;
        // Native dimensions of the original Wen Dao floor plates.
        const float floor=4.55f,cap=22.75f;
        float bottom=4.08f,mid=(bottom+cap)/2;
        g.Box("class",body,V(-(length+1.026f)*.5f,mid,0),V(length-1.026f,cap-bottom,half*2));
        g.Box("class",0xc7cbc8,V(-.523f,mid,0),V(1.046f,cap-bottom,5.36f));
        g.Box("ashlar",0xb4a28c,V(-(length+.702f)*.5f,bottom*.5f,0),V(length-.702f,bottom,2*half));
        for(int d=-1;d<=1;d+=2){
            g.Box("class",body,V(-.357f,11.675f,d*4.861f),V(1.312f,23.35f,.281f));
            g.Box("flatRoof",0x81888c,V(-length*.5f,23.251f,d*4.611f),V(length,.016f,.147f));
            g.Box("renderCoat",white,V(-length*.5f,23.53f,d*(half-.2f)),V(length,.64f,.32f));
        }
        for(int level=1;level<5;level++)
            g.Box("renderCoat",band,V(-length*.5f+.135f,level*floor-.09f,0),V(length+.27f,.36f,half*2+.50f));
        g.Box("renderCoat",white,V(-length*.5f+.222f,cap+.105f,0),V(length+.45f,.77f,half*2+.9f));
        g.Box("flatRoof",0x969ca0,V(-length*.5f,cap+.499f,0),V(length-.102f,.022f,half*2-.668f));
        g.Box("renderCoat",white,V(-.203f,23.53f,0),V(.324f,.64f,half*2));
        // Recessed frames and operable upper lights. Use the same pane and coat as the source.
        void Bay(Vector3 origin,Vector3 outDir,float width){
            var right=Vector3.Cross(outDir,Y);
            Vector3 P(float u,float h,float e)=>origin+right*u+Y*h+outDir*e;
            void Bar(int tint,float x,float y,float depth,float w,float h,float k){
                trim.Oriented("frame",tint,P(x,y,depth),right*(w*.5f),Y*(h*.5f),outDir*(k*.5f));
            }
            float hw=width*.5f;
            float sill=1.047f,head=3.622f;
            g.Pane(glass,P(-hw,sill,.021f),P(hw,sill,.021f),P(hw,head,.021f),P(-hw,head,.021f),0, width>2?4:2);
            Bar(0xb9bfbb,0,.979f,.076f,width+.163f,.145f,.192f);
            Bar(alum,0,3.666f,.06f,width+.112f,.092f,.119f);
            for(int i=-2;i<=2;i++){
                bool main=Abs(i)==2;
                float u=hw*(i*.5f);
                Bar(alum,u,2.327f,.063f,main?.074f:.054f,2.619f,main?.116f:.077f);
                if(main)Bar(0x9da7ab,u,2.327f,.131f,.029f,2.618f,.014f);
            }
            Bar(alum,0,3.121f,.066f,width,.055f,.088f);
            foreach(int d in new[]{-1,1}){
                Bar(0x939ca0,d*hw*.742f,3.187f,.123f,hw*.468f,.029f,.036f);
                Bar(0x8b979c,d*hw*.742f,2.031f,.127f,.033f,.214f,.032f);
            }
        }
        for(int l=0;l<5;l++)for(int d=-1;d<=1;d+=2){
            if(l>0){
                Bay(V(-1.026f,l*floor,3.68f*d),X,1.42f);
                float h=l*floor;
                for(int bar=0;bar<=4;bar++)
                    trim.Box("paintedSteel",0x434c4e,V(.067f,h+.153f+.227f*bar,3.667f*d),V(.056f,.039f,2.112f));
                for(int bar=-1;bar<=1;bar++)
                    trim.Box("alloy",alum,V(.084f,h+.588f,3.667f*d+bar*.971f),V(.062f,1.154f,.063f));
                g.Box("renderCoat",0xdadad0,V(.012f,h+.188f,0),V(.122f,.361f,5.38f));
                if(d>0)Bay(V(.032f,h,0),X,2.68f);
            }
            for(int k=0;k<2;k++)Bay(V(-2.379f-4*k,l*floor,half*d),Z*d,3.554f);
        }
        var baseWall=new GardenMesh();
        // A grille at sill height across each side recess distinguishes it
        // from an entrance. The central lights sit in a stone-clad base.
        baseWall.Box("ashlar",0xaa9077,V(-.322f,2,0),V(.705f,4.07f,5.31f));
        for(int s=-1;s<=1;s+=2){
            Bay(V(.039f,0,.827f*s),X,1.26f);
            Bay(V(-.699f,0,3.67f*s),X,1.42f);
            for(int k=0;k<5;k++)trim.Box("paintedSteel",0x43494b,V(.123f,.38f+k*.19f,3.67f*s),V(.042f,.035f,2.112f));
        }
        baseWall.Box("granite",0x867969,V(.068f,.198f,0),V(.171f,.396f,10));
        baseWall.Box("granite",0xbcae9d,V(.07f,4.103f,0),V(.28f,.223f,10));
        for(int h=1;h<8;h++)
            baseWall.Box("granite",0x857462,V(.041f,h*.502f,0),V(.014f,.019f,5.27f));
        baseWall.Box("renderCoat",0xf1f1e9,V(.056f,20.432f,2.073f),V(.102f,2.154f,1.257f));
        ImportWord(baseWall,4+j,0x1b3768,V(.122f,19.86f,2.073f),-90,1.185f,"BigLabels.bytes");
        baseWall.Place(Add("东侧石墙与楼号",t),"Wendao_EastWindows_"+j);
        g.Place(Add("文道楼 · 东面窗墙",t),"Wendao_Addition_"+j);
        trim.Place(Add("东楼铝合金窗框",t),"Wendao_WindowTrim_"+j);
    }
}
