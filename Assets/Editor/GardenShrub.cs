using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using static CampusViews;
using Model=System.ValueTuple<UnityEngine.Mesh,UnityEngine.Material[]>;

public static partial class CampusBuild {
    static (Model,Model)[] shrubs;
    static void GreenFinishes(){
        void Type(string id,string detail,float style=0,float gloss=.12f){
            string path=root+"Materials/"+id+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){
                mat=new Material(Read<Shader>("Campus.shader")){name=id};
                mat.SetTexture("_Detail",Read<Texture2D>("Textures/detail_"+detail+".png"));
                mat.SetFloat("_Style",style);mat.SetFloat("_Smooth",gloss);
                mat.enableInstancing=true;
                AssetDatabase.CreateAsset(mat,path);
            }
        }
        Type("evergreen","ceramic",4,.22f);
        Type("gardenSoil","wood",5,.035f);
        Type("gardenKerb","stone",0,.17f);
        Type("palmStem","wood",0,.068f);
        shrubs=new (Model,Model)[6];
        for(int id=0;id<shrubs.Length;id++)shrubs[id]=Topiary(id);
    }
    // Crown centred at half-height. Outer leaf sprays soften an irregular shaded core.
    static (Model,Model) Topiary(int kind){
        random=new System.Random(30495+kind*7);
        var g=new GardenMesh();var low=new GardenMesh();
        int[] hues={0x516732,0x567144,0x823f35,0x92a33f,0x304f35,0xa0a744};
        int[] tips={0x73814b,0x7f9350,0x9c4941,0xc7c76b,0x4d693a,0xc7c767};
        int hue=hues[kind];int rim=tips[kind];
        bool hedge=kind==3||kind==4||kind==5;
        // Underside branches remain visible where the shrubs are lifted.
        for(int j=0;j<10;j++){
            var tip=Radial(j*2.4f)*F(.23f,.41f)+Y*F(.49f,.66f);
            var p=tip*.34f+Y*.089f;
            g.Stem("bark",0x68503b,tip*.16f-Y*.086f,p,.027f,.019f,4);
            g.Stem("bark",0x72563f,p,tip,.019f,.006f,4);
        }
        var o=V(0,.61f,0);
        Vector3 Section(float a,float t){
            float r=hedge?Pow(Clamp01(Cos(t)),.52f):Cos(t);
            var d=Radial(a);
            float k=hedge?1/Max(.791f,Max(Abs(d.x),Abs(d.z))):1;
            return o+d*(r*.481f*k*(1+.048f*Cos(5*a)+.025f*Sin(3*a+t)))+Y*Sin(t)*.34f;
        }
        for(int j=0;j<12;j++){
            float a=j*PI/6,b=a+PI/6;
            for(int s=0;s<5;s++){
                float t=-1.54f+s*.61f;
                var p=Section(a,t);var u=Section(b,t);
                var v=Section(b,t+.61f);var w=Section(a,t+.61f);
                float v1=.24f+.105f*s;
                g.Quad("evergreen",hue,p,u,v,w,v1,1.14f);
                if(s%2==0)low.Quad("evergreen",hue,p,u,Section(b,t+.99f),Section(a,t+.99f),v1,1.33f);
            }
        }
        for(int j=0;j<36;j++){
            float a=2.39996f*j,t=Asin(F(-.91f,1));
            var dir=Radial(a);var across=Vector3.Cross(dir,Y);
            var n=dir*Cos(t)+Y*Sin(t);
            var point=Section(a,t);
            var v=Y*Cos(t)-dir*Sin(t);
            float gain=1.06f+.41f*n.y;
            g.Spray(point,across*F(.248f,.378f),v*F(.217f,.315f),n,hue,j%4,gain*1.14f);
            if(j%3==1)low.Spray(point*.96f,across*.42f,v*.332f,n,hue,3,gain*1.22f);
            for(int k=0;k<5;k++){
                var stem=point+v*F(-.121f,.133f)+across*F(-.135f,.135f);
                var delta=n*F(.046f,.105f)+Y*F(-.033f,.061f)+across*F(-.037f,.054f);
                Leaf(g,stem,delta,(across*.75f+v*F(-.65f,.81f))*.028f,k%3==0?rim:hue,F(.75f,1.26f)*gain);
            }
        }
        CrownSprays(g,Y*.955f,.364f,Y,hue,5,1.31f);
        CrownSprays(low,Y*.904f,.44f,Y,hue,3,1.21f);
        return (g.Asset("Shrub_"+kind+"_Detail"),low.Asset("Shrub_"+kind+"_Far"));
    }
    static void Shrub(Transform parent,int id,Vector3 p,Vector3 size,float angle=0){
        string name=id switch{2=>"红叶石楠",3 or 5=>"金边黄杨",4=>"常绿篱",_=>"海桐球"};
        var t=Spot(name,parent,p,angle);
        t.localScale=size;
        var (near,far)=shrubs[id];
        DetailPair(t,near,far,.071f,.005f);
    }
    static void AvenueBushes(Transform parent){
        // Keep the diagonal footpath and the span behind the lettering as open turf.
        for(int j=0;j<12;j++){
            float angle=new[]{-.434f,-.394f,-.351f,-.307f,-.253f,-.207f,-.068f,-.019f,.231f,.281f,.334f,.391f}[j];
            bool red=j>=8;
            int n=red?6:5;
            for(int k=0;k<n;k++){
                float t=angle+F(-.016f,.016f),r=F(244f,253.1f);
                var p=Ring(r,t);
                Vector3 pos=At(737,503);
                if((p-pos).magnitude<181*Scale || Abs((p-At(925.15f,493.2f)).z)<14.6f)continue;
                if(j==11&& t>.395f)continue;
                float h=F(.76f,1.74f),w=h*F(1.35f,2.1f);
                Shrub(parent,red && k!=0 ? 2:random.Next(2),p,V(w,h,w*F(.73f,1.03f)),F(0,360));
            }
        }
    }
}
