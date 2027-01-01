using UnityEngine;
using static CampusViews;
using static UnityEngine.Mathf;

public static partial class CampusBuild {
    // Photo of the five east ends: low clipped hedges alongside the aprons,
    // and small rounded trees at the sides of the central entrance.
    static void EntryGardens(Transform parent,CampusNursery nursery) {
        var lawn=LocalFrame("文博楼 · 东侧门前绿化",parent,727,561);
        var borders=Add("门前灌木",lawn);
        var trees=Add("东侧庭院乔木",lawn);
        random=new System.Random(42733);
        int count=nursery.count,shrubsAdded=0;
        for(int j=0;j<5;j++){
            var tip=EastTip(j);
            var turn=Quaternion.Euler(0,tip.turn,0);
            foreach(int side in new[]{-1,1}){
                Vector3 AtEnd(float x,float z)=>tip.pos/Scale+turn*V(x,0,z*side);
                bool Space(Vector3 center,float radius) => nursery.Turf(center,radius)&&nursery.Clear(center,radius+.6f);
                int type=j==2?2:(j==4||j==1?0:1);
                // Leave a view of the coloured building plaques along the path axis.
                if(j!=2){
                    var origin=AtEnd(Min(Approach(j)*.45f,8.9f),F(10.6f,13.23f));
                    nursery.Plant(trees,origin,4.32f,F(.9f,1.058f),F(.83f,1.042f));
                }
                for(int k=0;k<8;k++){
                    var point=AtEnd(1.624f+.041f*Sin(k*1.62f),8.018f+k*.779f);
                    if(!Space(point,.539f))continue;
                    Shrub(borders,k<2&&type==2?2:4,point,V(1.313f,F(.818f,1.039f),1.279f),tip.turn+F(-6,6));
                    shrubsAdded++;
                }
                for(int k=0;k<6;k++){
                    var point=AtEnd(3.728f+F(-.08f,.078f),3.789f+k*.768f);
                    if(!Space(point,.502f))continue;
                    var size=F(1.24f,1.477f);
                    Shrub(borders,k<4&&j==2?2:0,point,V(1.336f,.738f+.123f*Sin(k*1.58f),size),F(0,360));
                    shrubsAdded++;
                }
                for(int k=0;k<4;k++){
                    var center=AtEnd(k<2?F(5.55f,6.15f):F(7.12f,7.49f),k%2==0?5.207f:7.073f);
                    if(!Space(center,1.025f))continue;
                    bool main=k==1;
                    float width=main?F(2.209f,2.544f):F(1.38f,1.72f);
                    float h=main?F(1.485f,2.231f):F(.721f,1.063f);
                    Shrub(borders,k==2?type:k%2,center,V(width,h,width*F(.89f,1.034f)),F(0,360));
                    shrubsAdded++;
                }
            }
        }
        Debug.Log($"CAMPUS_EAST_GARDENS trees={nursery.count-count} shrubs={shrubsAdded}");
    }
}
