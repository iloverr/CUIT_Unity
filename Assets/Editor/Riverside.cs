using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static CampusViews;
using Model=System.ValueTuple<UnityEngine.Mesh,UnityEngine.Material[]>;

public static partial class CampusBuild {
    [Serializable] class PhotoSurvey {
        public Vector3[] trees,east,pond;
        // The Unity parent carries the unit scale. These child positions are metric survey units.
        public static Vector3 Ground(Vector3 src)=>At(src.x,src.z)/Scale;
    }
    class CampusNursery {
        public PhotoSurvey survey;
        public CampusWalk ground;
        public (Model,Model)[] trees=new (Model,Model)[8];
        readonly List<Vector3> used=new List<Vector3>();
        public int count;
        public CampusNursery(Transform campus){
            survey=JsonUtility.FromJson<PhotoSurvey>(File.ReadAllText(dataFolder+"Photographs.json"));
            foreach(var p in survey.trees)used.Add(PhotoSurvey.Ground(p));
            var open=JsonUtility.FromJson<Corridor>(File.ReadAllText(dataFolder+"FormerShrubs.json"));
            ground=new CampusWalk(Read<TextAsset>("Navigation/Walk.bytes"),null,open.cells);
            var avenue=campus.Find(GardenName).GetComponentsInChildren<MeshFilter>();
            Model Existing(string name){
                var f=avenue.First(x=>x.sharedMesh.name==name);
                return (f.sharedMesh,f.GetComponent<MeshRenderer>().sharedMaterials);
            }
            for(int j=0;j<5;j++)trees[j]=(Existing("Camphor_"+j+"_Detail"),Existing("Camphor_"+j+"_Far"));
            for(int j=0;j<3;j++)trees[5+j]=DroopingWillow(j);
        }
        public bool Turf(Vector3 p,float r=.74f){
            for(int i=0;i<=8;i++){
                var q=i==8?p:p+Radial(.785398f*i)*r;
                if(Abs(ground.Height(q.x+727,561-q.z)+.009f)>.001f)return false;
            }
            return true;
        }
        public bool Clear(Vector3 p,float r) {
            foreach(var u in used)if((p-u).sqrMagnitude<r*r)return false;
            return true;
        }
        public bool Plant(Transform parent,Vector3 p,float gap,float width,float h,bool willow=false,float heading=0){
            if(!Turf(p,.68f)||!Clear(p,gap))return false;
            int type=willow?random.Next(5,8):random.Next(5);
            var t=Spot((willow?"河柳 ":"实景乔木 ")+(++count).ToString("000"),parent,p,willow?heading+F(-23,23):F(0,360));
            t.localScale=V(width,h,width*F(.88f,1.06f));
            var (near,far)=trees[type];
            DetailPair(t,near,far,.169f,.005f);
            used.Add(p);
            return true;
        }
    }

    // A forked trunk leaning out towards the water. Secondary branches arch up, fine
    // twigs hang vertically. Distant willows share the same branch endpoints and silhouette.
    static (Model,Model) DroopingWillow(int id){
        random=new System.Random(68147+id*153);
        var detail=new GardenMesh();var far=new GardenMesh();
        var a=V(.078f,1.25f,-.073f);
        var b=V(.387f,2.62f,.127f);
        var mid=V(.816f,3.63f,-.02f);
        int bark=Pick(0x675344,0x625746,0x564837),green=Pick(0x7b984e,0x8a9647,0x728f47);
        foreach(var g in new[]{detail,far}){
            Footing(g,Vector3.zero,.869f,id);
            g.Stem("bark",0xd8d3bf,-Y*.107f,a+.067f*Y,.362f,.242f,9);
            g.Stem("bark",bark,a,b+.046f*Y,.245f,.232f,9);
            g.Stem("bark",bark,b-.065f*Y,mid,.233f,.145f,9);
        }
        int branchCount=10;
        for(int i=0;i<branchCount;i++){
            var dir=Radial(i*2.4f+id*1.71f);
            var tangent=Vector3.Cross(dir,Y);
            float radius=i<7?F(3.24f,4.6f):F(1.4f,2.13f);
            var start=i%3==0?b:mid;
            var shoulder=start+dir*(.302f*radius)+tangent*F(-.31f,.51f)+Y*F(1.31f,1.79f);
            var peak=X*1.03f+dir*radius*.77f+Y*(i<7?F(5.18f,6.85f):F(7.23f,8.01f));
            foreach(var g in new[]{detail,far}){
                g.Stem("bark",bark,start-Y*.063f,shoulder+dir*.035f,.132f,.083f,6);
                g.Stem("bark",bark,shoulder-.03f*Y,peak,.084f,.049f,6);
            }
            for(int j=0;j<5;j++){
                var tip=peak+tangent*(j-2)*.59f+dir*F(.713f,1.547f)-Y*F(.557f,1.352f);
                var high=Vector3.Lerp(peak,tip,.414f)+Y*F(.324f,.782f);
                detail.Stem("bark",bark,peak,high,.05f,.029f,5);
                detail.Stem("bark",bark,high,tip,.032f,.009f,4);
                float factor=F(.79f,1.29f);
                var normal=(dir+Y*.83f).normalized;
                detail.Spray(high,tangent*F(.834f,1.31f),Y*.749f+dir*.712f,normal,green,1,factor);
                detail.Spray((peak+high)*.5f,dir*1.186f,tangent*.987f-Y*.23f,normal,green,1,factor*1.15f);
                float drop=Min(F(1.44f,3.721f),tip.y-.766f);
                if(j%2==0){
                    far.Spray(high,tangent*1.6f,Y*1.22f+dir*.56f,normal,green,1,factor*1.23f);
                    far.Spray(tip-Y*drop*.35f,tangent*.966f,Y*(.73f*drop)-dir*.37f,dir,green,5,factor*1.12f);
                }
                for(int k=0;k<4;k++){
                    var hook=Vector3.Lerp(high,tip,(k+1)*.25f);
                    var aim=Radial(i*2.4f+id*1.71f+F(-.88f,.97f));
                    var right=Vector3.Cross(aim,Y);
                    var shift=dir*F(.16f,.49f)+tangent*F(-.33f,.34f);
                    var lower=hook+shift-Y*(drop*F(.67f,1.04f));
                    var knee=Vector3.Lerp(hook,lower,.34f)+dir*.261f;
                    detail.Stem("bark",0x75673d,hook,knee,.009f,.004f,3);
                    detail.Stem("bark",0x726f48,knee,lower,.005f,.001f,3);
                    detail.Spray((hook+lower)*.5f+dir*.097f,right*F(.296f,.571f),(hook-lower)*.61f,aim,
                        k%2==0?0x91a759:green,5,factor);
                    for(int l=1;l<12;l++){
                        var point=Vector3.Lerp(knee,lower,l/11f);
                        var delta=right*((l&1)==0?.055f:-.055f)+dir*.038f-Y*.112f;
                        Leaf(detail,point,delta,(dir+right)*.011f,green,F(.87f,1.46f));
                    }
                }
            }
        }
        return (detail.Asset("RiverWillow_"+id+"_Detail"),far.Asset("RiverWillow_"+id+"_Far"));
    }

    static float DistLine(Vector3 p,Vector3 a,Vector3 b){
        Vector3 axis=b-a;
        return (p-a-axis*Clamp01(Vector3.Dot(p-a,axis)/Max(.00001f,axis.sqrMagnitude))).magnitude;
    }
    static float DistPath(Vector3 p,Vector3[] chain){
        float d=1e6f;
        for(int i=1;i<chain.Length;i++)d=Min(d,DistLine(p,chain[i-1],chain[i]));
        return d;
    }
    static float DoorPathDistance(Vector3 p){
        float best=1e6f;
        for(int k=0;k<5;k++){
            var w=EastTip(k);var v=Quaternion.Euler(0,w.turn,0)*X;
            best=Min(best,DistLine(p,w.pos/Scale,w.pos/Scale+v*(Approach(k)+8)));
        }
        return best;
    }

    sealed class Bend {
        public Vector3[] edge,norm;
        public float[] s;
        public float length=>s[s.Length-1];
        public Bend(Vector3[] points){
            edge=points;norm=new Vector3[points.Length];s=new float[points.Length];
            Vector3 Normal(Vector3 v)=>Vector3.Cross(v.normalized,Y);
            for(int i=0;i<points.Length;i++){
                var a=i==0?points[1]-points[0]:points[i]-points[i-1];
                var b=i==points.Length-1?a:points[i+1]-points[i];
                Vector3 n=(Normal(a)+Normal(b)).normalized;
                norm[i]=n/Max(.862f,Vector3.Dot(n,Normal(a)));
                s[i]=i==0?0:s[i-1]+a.magnitude;
            }
        }
        public (Vector3 p,Vector3 n) Point(float distance){
            int i=1;
            while(i<edge.Length-1 && s[i]<distance)i++;
            float f=InverseLerp(s[i-1],s[i],distance);
            return (Vector3.Lerp(edge[i-1],edge[i],f),Vector3.Lerp(norm[i-1],norm[i],f));
        }
    }
    static float InnerEdge(float d,float total)=>Lerp(3.753f,2.707f,SmoothStep(0,1,Clamp01(Min(d,total-d)/12.8f)));
    static Bend SurveyRoad(){
        var survey=JsonUtility.FromJson<PhotoSurvey>(File.ReadAllText(dataFolder+"Photographs.json"));
        return new Bend(survey.east.Select(PhotoSurvey.Ground).ToArray());
    }
    static float ShoulderLevel(Vector3 p,float at,float total){
        float fade=Clamp01(Min(at,total-at)/8);
        return Lerp(.044f,.139f,fade*SmoothStep(0,1,InverseLerp(2.18f,3.824f,DoorPathDistance(p))));
    }
    static void Shoulder(Transform parent,Bend road) {
        var kerbs=new GardenMesh();
        var grass=new GardenMesh();
        var drain=new GardenMesh();
        float total=road.length;
        int number=CeilToInt(total/.972f);
        float spacing=total/number;
        for(int i=0;i<number;i++){
            float u=i*spacing,v=(i+1)*spacing;
            var (pt,f)=road.Point(u);
            var (next,g)=road.Point(v);
            float w=InnerEdge(u,total),end=InnerEdge(v,total);
            float transition=Clamp01(Min(u,total-v)/8);
            for(int d=-1;d<=1;d+=2){
                Vector3 L(float offset,float level)=>pt+f*(offset*d)+Y*level;
                Vector3 R(float offset,float level)=>next+g*(offset*d)+Y*level;
                float distance=DoorPathDistance((L(w,0)+R(end,0))*.5f);
                float baseHeight=ShoulderLevel(L(w,0),u,total),nextHeight=ShoulderLevel(R(end,0),v,total);
                float line=Min(.202f,(3.795f-w)*.92f),line2=Min(.202f,(3.795f-end)*.92f);
                var a=L(w,baseHeight);var b=R(end,nextHeight);
                var c=R(end+line2,nextHeight);var e=L(w+line,baseHeight);
                Vector3 along=(b-a).normalized;
                float k=F(.889f,1.039f);
                var t=along*.004f;
                kerbs.Quad("joint",0x605f56,L(w+.027f,-.025f),R(end+.027f,-.025f),
                    R(end+.027f,nextHeight-.011f),L(w+.027f,baseHeight-.011f));
                kerbs.Quad("kerb",0xb2b0a4,L(w,-.023f)+t,R(end,-.023f)-t,b-t-Y*.017f,a+t-Y*.017f,k*.75f,1.26f);
                kerbs.Quad("kerb",0xc6c4b8,a+t-.017f*Y,b-t-.017f*Y,b-t+g*d*.014f,a+t+f*d*.014f,k);
                kerbs.Quad("kerb",0xc9c7bb,a+t+f*d*.014f,b-t+g*d*.014f,c-t,e+t,k);
                kerbs.Quad("kerb",0xa6a79d,e+t,c-t,c-t-Y*.106f,e+t-Y*.106f,k);
                if(distance<3.54f || transition<.999f){
                    float height=Min(.105f,baseHeight-.006f),height2=Min(.105f,nextHeight-.006f);
                    kerbs.Quad("slab",0xb6b6ab,L(w+line,height),R(end+line2,height2),R(3.808f,height2),L(3.808f,height),k);
                    foreach(bool start in new[]{true,false}){
                        var near=start?L(w,height):R(end,height2);
                        var far=start?L(3.802f,height):R(3.802f,height2);
                        var back=along*(start?.003f:-.003f);
                        kerbs.Quad("kerb",0x948e82,near+back,far+back,far+back-Y*.123f,near+back-Y*.123f);
                    }
                }else{
                    kerbs.Quad("lawn",0x6c813f,L(w+line-.004f,.105f),R(end+line2-.004f,.105f),
                            R(3.791f,.105f),L(3.791f,.105f),F(.946f,1.082f));
                    for(int j=0;j<7;j++){
                        var hub=Vector3.Lerp(L(3.336f,.111f),R(3.336f,.111f),F(.045f,.925f))+f*F(-.261f,.261f);
                        var lateral=Radial(F(0,6.283f));
                        float ht=F(.048f,.106f);
                        var side=Vector3.Cross(lateral,Y);
                        int green=Pick(0x869454,0x749148,0x869549);
                        grass.Spray(hub,lateral*.143f,Y*ht+side*.039f,Y,green,7,F(.93f,1.36f));
                        for(int blade=0;blade<3;blade++){
                            var basePt=hub+side*F(-.094f,.094f);
                            grass.Triangle("evergreen",green,basePt-.009f*lateral-.01f*Y,basePt+.009f*lateral-.01f*Y,basePt+Y*ht+side*F(-.084f,.084f),F(.85f,1.19f));
                        }
                    }
                }
                if((i+(d==1?0:13))%26==0 && distance>5 && transition>.99f){
                    var n=(f+g).normalized*d;
                    var p=(a+b)*.5f-Y*(baseHeight-.009f)-n*.226f;
                    drain.Oriented("iron",0x333c3f,p,n*.188f,Y*.007f,along*.336f);
                    for(int m=-6;m<=6;m++)drain.Oriented("iron",0x737474,p+along*(m*.052f)+Y*.011f,n*.18f,Y*.004f,along*.009f);
                    for(int m=-1;m<=1;m++)drain.Oriented("iron",0x646665,p+n*(m*.168f)+Y*.011f,n*.011f,Y*.004f,along*.335f);
                }
            }
        }
        kerbs.Place(Add("文汇路 · 圆弯路牙与下凹坡口",parent),"Wenhui_Edges");
        drain.Place(Add("人行过街处与排水雨篦",parent),"Wenhui_Drain",false);
        grass.Place(Add("路缘草丛",parent),"Wenhui_Verge",false);
    }

    // Place the same solar fitting as on the front avenue, inside the raised
    // strip. Move along the curve to avoid the five crossings and mature crowns.
    static int WenhuiLights(Transform site,Bend road,CampusNursery plants){
        var lights=Add("文汇路 · 临水侧路灯",site);
        var source=site.root.GetComponentsInChildren<MeshFilter>().First(m=>m.sharedMesh.name=="SolarPost");
        var mats=source.GetComponent<MeshRenderer>().sharedMaterials;
        int count=0;
        int bays=RoundToInt(road.length/29.4f);
        for(int i=0;i<bays;i++){
            float station=(i+.5f)*road.length/bays;
            float best=float.NegativeInfinity,chosen=0;
            for(int j=-12;j<=12;j++){
                float dist=station+j*.72f;
                if(dist<12.72f||dist>road.length-12.72f)continue;
                var (p,n)=road.Point(dist);
                var foot=p+n*3.338f;
                if(DoorPathDistance(foot)<5.32f||!plants.Clear(foot,2.2f))continue;
                float score=-Abs(j)*.142f;
                if(plants.Clear(foot,3.72f))score+=.72f;
                if(plants.Clear(foot,4.53f))score+=.65f;
                if(score>best){best=score;chosen=dist;}
            }
            if(chosen==0)continue;
            var (pt,dir)=road.Point(chosen);
            var t=Spot("临水侧太阳能路灯",lights,pt+dir*3.338f+Y*.102f,Atan2(dir.x,dir.z)*Rad2Deg);
            GardenMesh.Place(t,source.sharedMesh,mats);
            count++;
        }
        return count;
    }
    static void Wenhui(Transform group,CampusNursery plants){
        random=new System.Random(1200209);
        var site=LocalFrame("文汇路 · 绿带和东河",group,727,561);
        var riverbed=Add("东岸 · 垂柳与香樟",site);
        var roadbed=Add("行道树与教学楼东侧林缘",site);
        var shrubbery=Add("河岸地被",site);
        var pond=plants.survey.pond.Select(PhotoSurvey.Ground).ToArray();
        var road=new Bend(plants.survey.east.Select(PhotoSurvey.Ground).ToArray());
        Shoulder(site,road);
        int wet=0,shade=0,bushes=0;
        // Leave a shallow clear strip on the stone revetment, with breaks in the canopy
        // at intervals. Growth is governed by the surveyed bank, not an idealised ellipse.
        for(float s=16;s<road.length-15;s+=F(9.1f,14.63f)){
            var (c,n)=road.Point(s);
            var right=n.normalized;
            float max=6.1f;
            for(float k=7.06f;k<23.4f;k+=.364f){
                if(DistPath(c+right*k,pond)<11.92f)break;
                max=k;
            }
            if(max<8.05f || Sin(s*.092f+.5f)<-.808f)continue;
            float angle=Atan2(-right.z,right.x)*Rad2Deg;
            var p=c+right*max;
            if(plants.Plant(riverbed,p,4.129f,F(.832f,1.164f),F(.89f,1.217f),true,angle))wet++;
        }
        for(float s=6.2f;s<road.length-5;s+=F(5.88f,8.03f)){
            var (c,n)=road.Point(s);
            for(int d=-1;d<=1;d+=2){
                var u=n*d;
                var p=c+u*F(7.01f,8.362f);
                float door=DoorPathDistance(p);
                if(door>5.773f && DistPath(p,pond)>11.96f){
                    if(plants.Plant(roadbed,p,4.12f,F(.798f,1.081f),F(.833f,1.11f)))shade++;
                }
            }
        }
        for(float s=6.15f;s<road.length-6;s+=F(4.85f,9.241f)){
            var (c,n)=road.Point(s);
            int d=F()<.784f?1:-1;
            float w=F(6.875f,10.461f);
            int size=random.Next(2,6);
            for(int j=0;j<size;j++){
                var (p,vec)=road.Point(s+F(-2.881f,2.804f));
                var q=p+vec*d*(w+F(-.489f,.845f));
                if(!plants.Clear(q,1.125f)||!plants.Turf(q,.58f)||DistPath(q,pond)<10.97f||DoorPathDistance(q)<3.038f)continue;
                float width=F(1.248f,2.38f);
                float height=F(.692f,1.48f);
                int type=(j==0&&F()<.213f)?2:random.Next(2);
                Shrub(shrubbery,type,q,V(width,height,width*.93f),F(0,360));bushes++;
            }
        }
        int lamps=WenhuiLights(site,road,plants);
        Debug.Log($"CAMPUS_WENHUI solar={lamps} length={road.length*Scale:F1}m width={5.414f*Scale:F2}m willow={wet} shade={shade} shrubs={bushes}");
    }
}
