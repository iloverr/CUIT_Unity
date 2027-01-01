using UnityEngine;
using static UnityEngine.Mathf;
using static CampusViews;
using System.Collections.Generic;

public static partial class CampusBuild {
    static void ServiceGrades(List<CampusWalk.Patch> marks){
        var repair=new SurveyRepairs(null,null,null);
        void Zone(float near,float far,float half,int grade)
            =>repair.Rect(ServiceX-half,ServiceZ+near,ServiceX+half,ServiceZ+far,grade);
        // The original landing projected onto the footway. Restore exactly
        // that footprint, including the strip previously covered by the mat.
        repair.Rect(691.366f,797.10f,709.634f,802.64f,111);
        repair.Rect(691.368f,ServiceZ-.32f,709.632f,ServiceZ+3.53f);
        Zone(2.913f,3.705f,2.369f,234);
        Zone(2.612f,3.293f,2.369f,403);
        Zone(2.471f,2.91f,2.369f,572);
        Zone(.96f,2.704f,1.478f,564);
        // The woven runner sits on the stone landing and each stair nosing.
        Zone(.96f,2.65f,.789f,602);
        Zone(2.65f,2.915f,.789f,598);
        Zone(2.915f,3.305f,.789f,428);
        Zone(3.305f,3.707f,.789f,260);
        marks.AddRange(repair.patches);
    }
    static void SurveyWalk(List<CampusWalk.Patch> marks,Transform campus){
        var site=campus.Find(SurveyGroup);
        if(!site)return;
        void Rect(Vector3 p,float heading,float a,float b,float z,float w,int mm){
            marks.Add(new CampusWalk.Patch{
                center=p+Quaternion.Euler(0,heading,0)*V((a+b)*.5f,0,z)*Scale,
                halfSize=new Vector2((b-a)*.5f,w)*Scale, heading=heading,mm=mm,overwrite=true
            });
        }
        // Follow the same offset curves and dropped kerbs as the Wenhui mesh. Keep a
        // separate height for the narrow stone lip and the grass beside the asphalt.
        var road=SurveyRoad();
        int pieces=CeilToInt(road.length/1.22f);
        float ds=road.length/pieces;
        for(int j=0;j<pieces;j++){
            float a=ds*j,b=ds*(j+1);
            var (u,n)=road.Point(a);var (v,m)=road.Point(b);
            float left=InnerEdge(a,road.length),right=InnerEdge(b,road.length);
            for(int side=-1;side<=1;side+=2){
                var p=u+n*(side*left);var q=v+m*(side*right);
                float value=ShoulderLevel((p+q)*.5f,(a+b)*.5f,road.length);
                void Strip(float start,float end,int mm){
                    var x=p+n*(side*start);var y=q+m*(side*end);
                    var axis=y-x;
                    float half=axis.magnitude*.5f+.036f;
                    Rect((x+y)*(.5f*Scale),Atan2(-axis.z,axis.x)*Rad2Deg,-half,half,0,(start+end)*.5f+.022f,mm);
                }
                Strip((3.796f-left)*.5f,(3.796f-right)*.5f,RoundToInt(1000*Min(value-.006f,.105f)));
                Strip(Min(.101f,(3.796f-left)*.5f),Min(.101f,(3.796f-right)*.5f),RoundToInt(1000*value));
            }
        }
        foreach(int d in new[]{-1,1})Rect(At(791+d*6.095f,418.665f),0,-3.405f,3.405f,0,1.335f,30);
        ServiceGrades(marks);
        for(int j=0;j<2;j++){
            var p=At(AdditionEnd,AdditionCenter(j));
            Rect(p,0,-8.723f,.454f,0,5.368f,CampusWalk.Closed);
            
        }
        for(int j=0;j<5;j++){
            var tip=EastTip(j);float start=Throat(j)+.390f;
            for(int i=0;i<10;i++)
                Rect(tip.pos,tip.turn,Lerp(start,.417f,i*.1f),Lerp(start,.417f,(i+1)*.1f)+.003f,0,Opening(.1f*i)-.329f,120);
            Rect(tip.pos,tip.turn,.414f,2.72f,0,7.313f,119);
            Rect(tip.pos,tip.turn,2.718f,Approach(j),0,2.391f,86);
        }
        foreach(var lod in site.GetComponentsInChildren<LODGroup>()){
            var t=lod.transform;
            bool tree=t.name.StartsWith("实景乔木 ")||t.name.StartsWith("河柳 ");
            bool formal=t.parent.name=="两翼成行绿植";
            if(!tree && !formal && t.parent.name!="门前灌木" && t.parent.name!="河岸地被"&&t.parent.name!="弧形花境"&&
                t.parent.name!="校门内侧常绿乔木"&&t.parent.name!="图书馆前绿带")continue;
            float radius=tree?.545f:(formal?1.527f:.407f)*t.lossyScale.x;
            marks.Add(new CampusWalk.Patch{center=t.position,halfSize=new Vector2(radius,radius),round=true,mm=CampusWalk.Closed});
        }
        foreach(var node in site.GetComponentsInChildren<Transform>())
            if(node.name=="北广场高杆灯"||node.name=="临水侧太阳能路灯")
                marks.Add(new CampusWalk.Patch{center=node.position,halfSize=Vector2.one*(node.name=="北广场高杆灯"?.493f:.334f),round=true,mm=CampusWalk.Closed});
    }
}
