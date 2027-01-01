using System.IO;
using UnityEngine;
using static CampusViews;
using static UnityEngine.Mathf;
using Model=System.ValueTuple<UnityEngine.Mesh,UnityEngine.Material[]>;

public static partial class CampusBuild {
    // Both distances use the same leader and the same terminal buds. Older boughs
    // sag at their centre, with short upturned lateral shoots and a lighter tip.
    static (Model,Model) Cedar(int id) {
        random=new System.Random(64786+id*421);
        var near=new GardenMesh();var far=new GardenMesh();
        int bark=Pick(0x604e41,0x615044,0x615746);
        int leaf=Pick(0x4a6a4c,0x43684d,0x4d7152,0x4b6946,0x536d49);
        int bud=Pick(0x749355,0x668751,0x69905c);
        float phase=F(0,6.28f),skew=F(.083f,.39f);
        float lean=phase;
        Vector3 Leader(float h)=>Y*h+Radial(lean+Sin(h*.37f)*.54f)*(h*h*skew/219);
        float Girth(float h)=>.225f*Clamp01(1.026f-h/14.82f);
        foreach(var g in new[]{near,far}){
            int n=g==near?11:5;
            float wash=.98f;
            g.Stem("bark",0xe2dfcc,-Y*.07f,Leader(wash),.28f,Girth(wash),n);
            float start=wash-.018f;
            for(int i=1;i<=5;i++){
                float end=wash+i*2.74f;
                g.Stem("bark",bark,Leader(start),Leader(end),Girth(start),Girth(end),n);
                start=end-.025f;
            }
        }
        for(int i=0;i<7;i++){
            var dir=Radial(phase+i*.8976f);
            near.Stem("bark",0xd7d4c4,dir*.167f+Y*.332f,dir*F(.411f,.565f)-Y*.028f,.109f,.017f,6);
        }
        int layers=random.Next(13,17);
        float startHeight=F(2.41f,3.04f);
        for(int level=0;level<layers;level++){
            float t=(float)level/(layers-1);
            float y=Lerp(startHeight,14.139f,t)+F(-.122f,.163f);
            float radius=(.433f+Pow(1-t,.784f)*3.19f)*F(.9f,1.089f);
            int count=RoundToInt(Lerp(8,5,t))+random.Next(-1,2);
            phase+=2.399963f+F(-.76f,.76f);
            for(int j=0;j<count;j++){
                if(level<layers-2&&F()<.072f)continue;
                var aim=Radial(phase+(j+F(-.207f,.207f))*2*PI/count);
                var side=Vector3.Cross(aim,Y);
                float length=radius*F(.718f,1.089f);
                float span=.356f+length*.164f;
                var origin=Leader(y+F(-.235f,.235f));
                var end=origin+aim*length+Y*(.517f*t+F(-.156f,.594f)-length*F(.026f,.189f))+side*F(-.264f,.26f);
                var elbow=Vector3.Lerp(origin,end,.58f)+side*F(-.19f,.19f)-Y*(length*F(.047f,.132f));
                float twig=.019f+length*.012f;
                near.Stem("bark",bark,origin,elbow,twig,.47f*twig,5);
                near.Stem("bark",bark,elbow,end,twig*.49f,.009f,4);
                var normal=(aim+Y*(.346f+.51f*t)).normalized;
                float light=F(.883f,1.265f)*(.81f+t*.389f);
                // Fronds also span the top of each limb, so the leaf mass is present in aerial views.
                var front=(end-elbow).normalized;
                var fan=Vector3.Lerp(elbow,end,.33f);
                var up=(Y+aim*F(.015f,.55f)).normalized;
                foreach(var g in new[]{near,far}){
                    g.Spray(fan,side*span*(g==far?1.43f:1.14f),up*span*(g==far?1.15f:.98f),normal,leaf,4,light);
                    g.Spray(fan,side*span*1.25f,front*(length*.369f+.223f),normal,leaf,4,light*1.134f);
                }
                for(int b=0;b<4;b++){
                    int hand=b%2==0?-1:1;
                    var baseP=b<2?Vector3.Lerp(origin,elbow,F(.45f,.83f)):Vector3.Lerp(elbow,end,F(.18f,.52f));
                    var shoot=aim*.41f+side*(hand*F(.38f,.76f))+Y*F(.135f,.665f);
                    float extent=span*F(.875f,1.36f);
                    var tip=baseP+shoot*extent;
                    near.Stem("bark",bark,baseP,tip,.018f,.0041f,3);
                    var axis=Vector3.Cross(shoot,Y).normalized;
                    var outward=(normal+shoot*.61f).normalized;
                    near.Spray((baseP+tip)*.5f,axis*extent*.71f,shoot*extent*.963f,outward,leaf,4,light*F(.814f,1.56f));
                    if(b<2)continue;
                    near.Spray(tip,axis*.331f,Y*.374f+shoot*.143f,outward,bud,4,light*.874f);
                    for(int q=0;q<6;q++){
                        var lateral=axis*(q%2==0?1:-1);
                        Leaf(near,tip+shoot*(q*.035f-.162f),lateral*F(.061f,.13f)+shoot*.134f+Y*F(.04f,.116f),axis*.014f,bud,light*F(.661f,1.138f));
                    }
                }
            }
        }
        var top=Leader(14.57f);
        var head=top+Y*.331f+Radial(phase)*.195f;
        near.Stem("bark",bark,top-Y*.12f,head,.013f,.006f,4);
        foreach(var g in new[]{near,far})
            for(int j=0;j<3;j++)g.Spray(top,Radial(j*PI/3)*.376f,head-top+Y*.21f,Y,bud,4,1.056f);
        return (near.Asset("Cedar_"+id+"_Detail"),far.Asset("Cedar_"+id+"_Far"));
    }
    // Keep the tree, its soil disc and its walk obstacle in register. Both
    // trunks previously sat only 65 cm off the new return, with branches through it.
    static readonly Vector3 CedarMove=V(1.23f,0,-2.98f);
    static readonly Vector3 CamphorMove=V(-.32f,0,-2.55f);
    static void SetBackCourtTrees(int id,Mesh mesh,Transform anchor){
        if(id!=74 && id!=394)return;
        var points=mesh.vertices;
        // Whole-specimen vertex ranges in the two source submeshes (see
        // Tools/SurveyGardens.py). Pruning changes indices, not vertex order.
        void Shift(int start,int count,float x,Vector3 move,float radius){
            var key=anchor.InverseTransformPoint(At(x,640));
            var delta=anchor.InverseTransformVector(move*Scale);
            for(int i=start;i<start+count;i++){
                var d=points[i]-key;
                if(d.x*d.x+d.z*d.z>radius*radius)
                    throw new InvalidDataException("Court tree range no longer matches "+mesh.name);
                points[i]+=delta;
            }
        }
        if(id==74){
            Shift(23540,396,328,CamphorMove,3.5f);
            Shift(215264,276,328,CamphorMove,5.6f);
        }else{
            Shift(2181,30,317,CedarMove,1.45f);
            Shift(2211,30,328,CamphorMove,1.45f);
        }
        mesh.vertices=points;
    }
    static void ReplantCedars(Transform group) {
        var site=LocalFrame("校园雪松 · 湖岸、庭院与外围",group,727,561);
        var stems=JsonUtility.FromJson<ProbeSites>(File.ReadAllText(dataFolder+"Cedars.json")).locations;
        var models=new (Model,Model)[6];
        for(int i=0;i<models.Length;i++)models[i]=Cedar(i);
        random=new System.Random(651933);
        int k=0;
        foreach(var point in stems){
            float scale=point.y/3.4f;
            var item=Spot("雪松 "+(++k).ToString("000"),site,At(point.x,point.z)/Scale,F(0,360));
            if(point.x==317 && point.z==640)item.localPosition+=CedarMove;
            item.localScale=V(scale*F(.926f,1.06f),scale*F(.935f,1.046f),scale*F(.884f,1.065f));
            var (detail,far)=models[random.Next(models.Length)];
            DetailPair(item,detail,far,.167f,.004f);
        }
        Debug.Log("CAMPUS_CEDARS retained="+k+" sharedVariants="+models.Length);
    }
}
