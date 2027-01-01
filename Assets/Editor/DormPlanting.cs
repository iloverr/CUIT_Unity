using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static CampusViews;
using Model=System.ValueTuple<UnityEngine.Mesh,UnityEngine.Material[]>;

public static partial class CampusBuild {
    static (Model,Model) WindmillPalm(int variety){
        random=new System.Random(9512+variety*102);
        var crown=new GardenMesh();var low=new GardenMesh();
        float height=F(1.22f,1.47f);
        var end=Y*height+X*F(-.09f,.079f);
        for(int j=0;j<13;j++){
            var u=Vector3.Lerp(Vector3.zero,end,j/13f);
            var v=Vector3.Lerp(Vector3.zero,end,(j+1)/13f);
            crown.Stem("palmStem",Pick(0x63513d,0x554432,0x66513b),u,v,.123f,.157f,10);
            for(int k=0;k<3;k++){
                var dir=Radial((j+k*2.1f)*2.40f);
                crown.Stem("palmStem",0x736045,v+dir*.119f,v+dir*.224f+Y*.095f,.034f,.012f,4);
            }
        }
        low.Stem("palmStem",0x5a4933,Vector3.zero,end,.129f,.188f,6);
        for(int j=0;j<23;j++){
            float angle=j*2.399963f+F(-.16f,.16f),a=-.58f+1.96f*j/22f;
            var dir=Radial(angle);var side=Vector3.Cross(dir,Y);
            var up=Y*Cos(a)-dir*Sin(a);
            var ray=dir*Cos(a)+Y*Sin(a);
            var basePt=end+Y*((float)j/49-.32f);
            var hub=basePt+ray*F(.63f,.94f)+Y*.079f;
            float blade=F(.721f,1.035f);
            int hue=Pick(0x45663e,0x546f45,0x405c39,0x5b7240);
            int back=j<6?0x455535:hue;
            foreach(var model in new[]{crown,low}){
                bool near=model==crown;
                model.Stem("evergreen",0x786e3f,basePt,hub,.031f,.015f,near?6:3);
                int n=near?29:12;
                Vector3 Fan(float t,float r,float sag=0){
                    float theta=(t/n-.5f)*2.73f;
                    var radial=(ray*Cos(theta)+side*Sin(theta));
                    return hub+radial*r*blade+up*(r*.127f-r*r*.075f)-Y*(r*r*(.14f+sag));
                }
                for(int k=0;k<n;k++){
                    float len=F(.771f,1.045f),arch=F(.009f,.17f);
                    Vector3 ridge=Fan(k+.5f,len*.55f)+up*.022f;
                    Vector3 left=Fan(k,len*.5f),right=Fan(k+1,len*.5f);
                    Vector3 tip=Fan(k+.5f,len,arch);
                    model.Triangle("evergreen",back,hub,left,ridge,.831f);
                    model.Triangle("evergreen",hue,hub,ridge,right,1.12f);
                    model.Triangle("evergreen",hue,left,tip,ridge,.79f);
                    model.Triangle("evergreen",hue,ridge,tip,right,1.22f);
                }
            }
        }
        return (crown.Asset("WindmillPalm_"+variety),low.Asset("WindmillPalm_"+variety+"_Far"));
    }
    static (Model,Model) Hedge(int kind){
        random=new System.Random(71314+kind*713);
        var g=new GardenMesh();var low=new GardenMesh();
        int main=kind==0?0x526239:kind==1?0x657d43:0x7f8835;
        int accent=kind==0?0x658242:kind==1?0x849249:0xb2b350;
        // A continuous line of woody stems and shoots under a clipped but irregular crown.
        for(int j=0;j<25;j++){
            var p=V(F(-1.486f,1.486f),0,F(-.26f,.26f));
            for(int k=0;k<3;k++){
                Vector3 t=p+V(F(-.093f,.093f),F(.426f,.682f),F(-.14f,.14f));
                g.Stem("bark",0x6c553b,p,t,.016f,.008f,4);
                g.Stem("bark",0x745e47,Vector3.Lerp(p,t,.58f),t+V(.05f,.051f,.138f),.009f,.003f,3);
            }
        }
        foreach(var model in new[]{g,low}){
            bool detail=model==g;
            int segments=detail?14:6;
            float step=3f/segments;
            for(int i=0;i<segments;i++){
                var p=X*(step*(i+.5f)-1.5f)+V(0,F(.53f,.57f),F(-.037f,.037f));
                model.Box("evergreen",main,p,V(step+.003f,.345f,.409f),.43f);
                if(i==0 || i==segments-1){
                    int sign=i==0?-1:1;
                    for(int q=0;q<5;q++){
                        var n=X*sign;
                        var centre=p+n*(step*.5f+F(0,.049f))+Z*F(-.092f,.092f);
                        model.Spray(centre,Z*.465f+X*F(-.121f,.115f),Y*.395f-X*F(-.091f,.103f),n+Y*.22f,main,q%3,F(.98f,1.32f));
                    }
                }
                foreach(int side in new[]{-1,1}){
                    var pt=p+Z*side*.287f;
                    model.Spray(pt,X*(step*F(1.18f,1.42f))+Z*F(-.076f,.08f),Y*F(.394f,.464f)+Z*side*.045f,(Z*side+Y*.25f).normalized,main,i%2,1.26f);
                    if(detail)model.Spray(pt+Y*.152f,X*.234f,Y*.268f-Z*side*.135f,(Z*side+Y*.57f).normalized,i%4==0?accent:main,3,1.22f);
                }
                model.Spray(p+Y*.212f,X*step*1.36f+Y*F(-.052f,.054f),Z*.543f+Y*F(-.067f,.073f),Y,i%4==1?accent:main,0,1.25f);
            }
        }
        for(int i=0;i<40;i++){
            int side=i%2==0?-1:1;
            var p=V(side*F(1.43f,1.52f),F(.314f,.77f),F(-.306f,.329f));
            Leaf(g,p,X*F(.05f,.111f)*side+Y*F(-.07f,.11f),Z*.029f,i%4==0?accent:main,F(.8f,1.39f));
        }
        for(int i=0;i<440;i++){
            float x=F(-1.506f,1.506f);
            int side=i%2==0?1:-1;
            var p=V(x,i%3==0?F(.36f,.778f):F(.745f,.801f),i%3==0?.331f*side:F(-.351f,.351f));
            var d=Radial(F(0,2*PI));
            Leaf(g,p,d*F(.036f,.099f)+Y*F(-.013f,.11f),Vector3.Cross(d,Y)*.022f,i%4==0?accent:main,F(.76f,1.43f));
        }
        return (g.Asset("Clipped_"+kind),low.Asset("Clipped_"+kind+"_Far"));
    }
    static readonly (int x,int z,int w,bool north)[] homes={
        (1074,829,79,true),(1077,781,62,false),(1074,735,79,false),
        (976,829,84,true),(969,781,70,false),(976,735,84,false),
        (867,829,98,true),(728,829,82,true),(716,787,59,false),
        (631,829,84,true),(626,781,74,true),(631,735,84,false)
    };
    static void PavedEntrance(Transform parent,List<Rect> clear){
        var g=new GardenMesh();
        float left=686.47f,right=745.63f,back=797.1f,front=802.82f;
        var p=At((left+right)*.5f,(front+back)*.5f);
        float w=(right-left)*Scale,d=(front-back)*Scale;
        var t=Spot("09 幢 · 门前连续铺地",parent,p);
        clear.Add(new Rect(p.x-w/2-.38f,p.z-d/2-.32f,w+.76f,d+.64f));
        g.Box("joint",0x87847d,V(0,.004f,0),V(w,.052f,d));
        int n=RoundToInt(w/.64f);
        for(int i=0;i<n;i++)for(int j=0;j<9;j++){
            int color=i%15==7||j==0?0xb6b6ae:0xcdcbc2;
            var at=V((i+.5f-n*.5f)*w/n,.019f,(j-4)*d/9);
            g.Box("slab",color,at,V(w/n-.005f,.045f,d/9-.005f),F(.916f,1.05f));
        }
        g.Place(t,"Dorm_09_Paving",false);
    }
    static void Residences(Transform parent){
        var strip=Add("公寓入口 · 路缘、绿篱与棕榈",parent);
        var palms=new[]{WindmillPalm(0),WindmillPalm(1)};
        var hedges=new[]{Hedge(0),Hedge(1),Hedge(2)};
        var clear=new List<Rect>();
        random=new System.Random(829377);
        for(int i=0;i<homes.Length;i++){
            var (x,z,w,north)=homes[i];
            int num=i+1;
            if(num==9){PavedEntrance(strip,clear);continue;}
            var home=Spot(num.ToString("00")+" 幢"+(num==7?" · 留学生公寓":""),strip,At(x,z));
            int f=north?-1:1;
            for(int side=-1;side<=1;side+=2){
                float start=num==7?10.23f:6.996f;
                float end=w*.5f-.77f;
                if(num==12&&side<0)end=36.44f;
                if(num==10&&side<0)end=36.62f;
                float back=num==7?12.35f:10.82f;
                float front=num switch{7=>15.44f,11=>17.62f,12=>17.405f,2 or 5=>16.368f,3 or 6=>17.71f,_=>17.81f};
                float width=(end-start)*Scale,depth=(front-back)*Scale;
                var pos=At(x+side*(start+end)*.5f,z+f*(front+back)*.5f);
                var bed=Spot(side==1?"东侧绿化带":"西侧绿化带",home,pos-home.position,north?180:0);
                clear.Add(new Rect(pos.x-width/2-.18f,pos.z-depth/2-.13f,width+.36f,depth+.26f));
                var g=new GardenMesh();
                g.Box("gardenSoil",0x695b43,Y*.027f,V(width-.13f,.092f,depth-.12f));
                void Kerb(Vector3 c,Vector3 dir,float length){
                    int n=CeilToInt(length/.93f);float step=length/n;
                    for(int j=0;j<n;j++){
                        var mid=c+(j+.5f-.5f*n)*dir*step;
                        var sz=dir==X?V(step-.004f,.17f,.14f):V(.14f,.17f,step-.004f);
                        g.Box("gardenKerb",0xbcb9ad,mid+Y*.079f,sz,F(.9f,1.035f));
                        var u=dir*(step*.5f-.002f);var v=Vector3.Cross(Y,dir)*.07f;
                        // Narrow chamfered cap catches the light on the outer edge.
                        foreach(int ss in new[]{-1,1}){
                            g.Quad("gardenKerb",0xc8c5bc,mid-u+v*ss+Y*.164f,mid+u+v*ss+Y*.164f,
                                    mid+u+v*(ss*.83f)+Y*.175f,mid-u+v*(ss*.83f)+Y*.175f);
                        }
                        g.Quad("gardenKerb",0xc9c7bd,mid-u-v*.83f+Y*.175f,mid+u-v*.83f+Y*.175f,mid+u+v*.83f+Y*.175f,mid-u+v*.83f+Y*.175f);
                    }
                }
                for(int d=-1;d<=1;d+=2){
                    Kerb(Z*d*(depth*.5f-.07f),X,width);
                    Kerb(X*d*(width*.5f-.07f),Z,depth-.28f);
                }
                for(int j=0;j<width*5;j++){
                    var origin=V(F(.25f-width*.5f,width*.5f-.25f),.079f,F(-depth*.5f+.26f,-depth*.5f+.79f));
                    var dir=Radial(F(0,PI))*.068f;var across=Vector3.Cross(Y,dir)*.38f;
                    var tint=Pick(0x736037,0x9a7039,0x69522f,0x705536,0x9c914b);
                    g.Quad("gardenSoil",tint,origin-dir,origin+across+Y*.008f,origin+dir,origin-across+Y*.013f);
                }
                if(num==11){
                    int pieces=CeilToInt(width/.71f);
                    for(int j=0;j<pieces;j++)for(int k=0;k<3;k++){
                        float u=(j+.5f-pieces*.5f)*width/pieces;
                        g.Box("slab",0xcac8be,V(u,.011f,-depth*.5f-(k+.5f)*.532f),V(width/pieces-.006f,.061f,.526f),F(.941f,1.053f));
                    }
                    clear.Add(new Rect(pos.x-width*.5f-.23f,pos.z+depth*.5f-.18f,width+.46f,1.98f));
                }
                for(int k=0;k<width*1.7f;k++){
                    var p=V(F(-width*.5f+.34f,width*.5f-.34f),.072f,F(-depth*.5f+.29f,depth*.5f-.34f));
                    g.Spray(p+Y*.04f,X*.262f,Z*.214f,Y,0x686438,1,1.02f);
                    for(int j=0;j<9;j++){
                        var dir=Radial(j*2.39f);
                        var foot=p+dir*.042f;
                        var top=foot+dir*F(.082f,.169f)+Y*F(.105f,.219f);
                        var offset=Vector3.Cross(Y,dir)*.011f;
                        g.Triangle("evergreen",j%3==1?0x7d863e:0x546333,foot-offset,foot+offset,top);
                    }
                }
                g.Place(bed,"Beds_"+num.ToString("00")+(side<0?"W":"E"));
                int count=CeilToInt((width-.81f)/3.1f);
                float run=(width-.81f)/count;
                for(int j=0;j<count;j++){
                    int variety=(j<2&&num%3!=2)||j>=count-2?2:(j+num)%2;
                    var pair=hedges[variety];
                    var t=Spot("修剪绿篱 "+(j+1),bed,V(run*(j+.5f-count*.5f),.071f,.94f-depth*.5f));
                    t.localScale=V(run/3,F(.84f,1.03f),num==7?.98f:1.39f);
                    DetailPair(t,pair.Item1,pair.Item2,.104f,.0055f);
                }
                for(int j=0;j<width/3.8f-1;j++){
                    float t=(j+1)/(Floor(width/3.8f)+1);
                    float offset=(t-.5f)*width;
                    float sz=num==7?F(1.03f,1.27f):F(1.21f,2.19f);
                    if(num!=7)Shrub(bed,j%3==0?0:1,V(offset,.072f,F(-.46f,.18f)),V(sz,F(.78f,1.13f),sz*.84f),F(0,360));
                    if(j%3!=1)Shrub(bed,(j+num)%4==0?2:0,V(offset*.92f,.075f,depth*.5f-(num==7?.918f:1.11f)),V(sz*.93f,sz*.75f,sz*.86f),F(0,360));
                }
                float near=(width*.5f-2.16f)*(-side*f);
                var palm=Spot("棕榈",bed,V(near,.067f,num==7?.25f:.51f),F(0,360));
                float h=F(.89f,1.11f)*(num==7?.78f:1);
                palm.localScale=V(h,h,h);
                var pairPalm=palms[(i+(side+1)/2)%2];
                DetailPair(palm,pairPalm.Item1,pairPalm.Item2,.095f,.0042f);
            }
        }
        var areas=clear.ToArray();
        foreach(var layer in parent.parent.GetComponentsInChildren<CampusInstances>()){
            if(layer.layout.name is "Set_289" or "Set_290" or "Set_293" or "Set_295"){
                layer.plantedAreas=areas;EditorUtility.SetDirty(layer);
            }
        }
    }
}
