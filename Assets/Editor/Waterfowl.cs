using UnityEngine;
using UnityEditor;
using static CampusViews;
using static UnityEngine.Mathf;

public static partial class CampusBuild {
    static void LakeSwans(Transform parent,CampusWater water){
        var shore=LocalFrame("晋陵桥 · 天鹅湖水面",parent,727,561);
        var positions=new[]{At(807,667,-.335f),At(811,669,-.335f),At(693,668,-.335f)};
        float[] turns={183.25f,198.91f,-15.88f};
        water.swans=new Transform[positions.Length];
        for(int i=0;i<positions.Length;i++){
            var bird=Spot("天鹅 "+(1+i),shore,positions[i]/Scale,turns[i]);
            bird.localScale=Vector3.one*new[]{1.024f,.961f,1.018f}[i];
            var g=new GardenMesh();
            Swan(g,i);
            g.Place(bird,"Lake_Swan_"+i);
            water.swans[i]=bird;
        }
        EditorUtility.SetDirty(water);
    }
    static void Swan(GardenMesh g,int id) {
        const int white=0xf0eee4,pearl=0xe2e3de,mid=0xcdcfce,black=0x18171a;
        void Oval(int tint,Vector3 center,Vector3 size,Quaternion rot,int n=18,string key="plumage"){
            g.Surface(key,tint,n,Max(7,2*n/3),(s,t)=>{
                float h=(t-.5f)*(PI-.0001f);
                return center+rot*Vector3.Scale(size,Radial(s*2*PI)*Cos(h)+Y*Sin(h));
            });
        }
        // Breast, keel and raised tail. All three bodies penetrate the water plane.
        g.Surface("plumage",pearl,32,29,(s,t)=>{
            float a=2*PI*s;
            float t0=(t-.5f)*(PI-.0001f);
            float z=Sin(t0),r=Cos(t0);
            float tail=Pow(Max(0,-z),4);
            return V(.289f*r*Cos(a)*(1-.29f*tail),.086f+.239f*r*Sin(a)+.132f*tail+.084f*z,z*(.594f-.073f*z));
        });
        for(int k=-3;k<=3;k++){
            float a=k*.306f;
            Oval(0xe9e8e1,V(a*.107f,.173f-.024f*Abs(a),-.431f),
                V(.061f,.043f,.261f-.072f*Abs(a)),Quaternion.Euler(13,-a*12,0),11);
        }
        for(int d=-1;d<=1;d+=2){
            // Contour feathers overlap the flight feathers from front to back.
            var wingRot=Quaternion.Euler(9.5f,d*7,-d*14);
            Oval(mid,V(d*.175f,.186f,-.043f),V(.136f,.146f,.447f),wingRot,24);
            for(int row=0;row<3;row++){
                for(int j=0;j<8;j++){
                    float a=j/7f;
                    float y=.112f+.185f*a+.016f*row;
                    float x=.253f-.125f*a+.064f*Sin(PI*a);
                    float z=-.234f+.131f*row-.047f*a+.041f*Cos(4*a+.1f*row);
                    float len=.29f-.085f*row+.038f*Sin(j*1.97f+row);
                    int tint=row==0?0xe0e1df:row==1?0xecebe6:white;
                    Oval(tint,V((x+.002f*row)*d,y,z),V(.043f,.045f,len),
                        Quaternion.Euler(9+7*a-3*row,d*(21-3*row+3*Sin(a*4)),d*27),14);
                }
            }
            Oval(white,V(d*.157f,.199f,.164f),V(.131f,.147f,.25f),
                Quaternion.Euler(12,-d*14,0),22);
        }
        float tilt=id==0?-.112f:id==1?.184f:.066f;
        float high=id==1?.899f:1;
        var head=V(tilt,.913f*high,.558f);
        var profile=new[]{
            V(0,.081f,.258f),V(0,.184f,.337f),V(0,.313f,.411f),
            V(tilt*.114f,.445f*high,.464f),V(tilt*.248f,.623f*high,.39f),
            V(tilt*.52f,.787f*high,.365f),V(tilt*.814f,.895f*high,.421f),head
        };
        float[] width={.164f,.16f,.118f,.074f,.062f,.0615f,.067f,.065f};
        Vector3 Curve(float t){
            float f=Clamp01(t)*(profile.Length-1);
            int j=Min(profile.Length-2,(int)f);
            float b=f-j;
            var p=profile[Max(0,j-1)];var m=profile[j];var n=profile[j+1];var q=profile[Min(j+2,profile.Length-1)];
            return m+.5f*b*(n-p+b*(2*p-5*m+4*n-q+b*(3*(m-n)-p+q)));
        }
        g.Surface("plumage",white,20,49,(s,t)=>{
            var dir=(Curve(t+.002f)-Curve(t-.002f)).normalized;
            var side=Vector3.Cross(dir,X).normalized;
            var across=Vector3.Cross(side,dir);
            float f=t*(width.Length-1);
            int k=Min(width.Length-2,(int)f);
            float r=Lerp(width[k],width[k+1],f-k);
            return Curve(t)+r*(across*Cos(2*PI*s)+side*Sin(2*PI*s));
        });
        var face=Quaternion.Euler(id==1?21:12,id==0?-20:id==1?27:8,0);
        void Head(int tint,float x,float y,float z,float w,float h,float depth,int n=15,string material="plumage")=>
            Oval(tint,head+face*V(x,y,z),V(w,h,depth),face,n,material);
        Head(white,0,0,0,.087f,.093f,.139f,25);
        Head(black,0,.001f,.109f,.065f,.053f,.079f,20);
        Head(0xdc702a,0,-.018f,.177f,.052f,.037f,.106f,20,"enamel");
        Head(0x382a25,0,-.035f,.199f,.049f,.013f,.087f);
        Head(0xdf611d,0,-.023f,.196f,.053f,.018f,.086f,18,"enamel");
        Head(0x261d18,0,-.029f,.27f,.021f,.014f,.016f);
        Head(black,0,.035f,.133f,.045f,.039f,.04f,16,"enamel");
        for(int d=-1;d<=1;d+=2){
            Head(black,d*.058f,.016f,.069f,.022f,.019f,.052f);
            Head(0x362d25,d*.081f,.02f,.051f,.0125f,.0135f,.014f,14,"enamel");
            Head(0x0c1011,d*.087f,.021f,.052f,.009f,.009f,.009f,13,"polished");
            Head(0xdfddbc,d*.094f,.024f,.054f,.0026f,.0026f,.0026f,9,"enamel");
            Head(0x30221b,d*.034f,.009f,.192f,.006f,.003f,.012f);
        }
    }
}
