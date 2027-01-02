using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {
    [Serializable] sealed class Corridor { public int[] cells; }
    static void SetupNavigation(GameObject campus,Camera cam,List<CampusWalk.Patch> revisions=null) {
        var nav=cam.GetComponent<CampusFly>();
        nav.destinations=Read<TextAsset>("Navigation/Locations.json");
        nav.elevations=Read<TextAsset>("Navigation/Walk.bytes");
        var patches=new List<CampusWalk.Patch>();
        void Mark(Vector3 p,float w,float d,float yaw=0,bool round=false,int value=CampusWalk.Closed){
            patches.Add(new CampusWalk.Patch{ center=p, halfSize=new Vector2(w,d), heading=yaw,round=round,mm=value });
        }
        var trunks=JsonUtility.FromJson<ProbeSites>(File.ReadAllText(dataFolder+"FormerTrunks.json"));
        foreach(var stem in trunks.locations){
            float r=stem.y*Scale+.001f;
            int h=stem.z>797 && stem.z<803 && stem.x>686 && stem.x<746 ? 46:-9;
            Mark(At(stem.x,stem.z),r,r,0,true,h);
        }
        var garden=campus.transform.Find(GardenName);
        foreach(var t in garden.GetComponentsInChildren<Transform>()){
            var p=t.position;
            float a=t.eulerAngles.y;
            if(t.name.EndsWith("侧绿化带")){
                var b=t.GetComponent<MeshRenderer>().bounds;
                if(t.parent.name.StartsWith("11")){
                    b.center-=Vector3.forward*.798f;b.extents-=Vector3.forward*.798f;
                }
                Mark(b.center,b.extents.x+.118f,b.extents.z+.123f);
            }else if(t.name.StartsWith("香樟 " ) && t.GetComponent<LODGroup>())Mark(p,.54f,.54f,a,true);
            else if(t.name.StartsWith("蓝色展板 "))Mark(p,.79f,.295f,a);
            else if(t.name.StartsWith("长椅 "))Mark(p,1.17f,.564f,a);
            else if(t.name.StartsWith("太阳能路灯 ")||t.name.StartsWith("草坪灯 "))Mark(p,.337f,.337f,a,true);
            else if(t.name.StartsWith("因为常信"))Mark(p,7.36f,.406f,a);
            else if(t.parent && t.parent.name.StartsWith("红叶石楠、"))Mark(p,t.localScale.x*.47f,t.localScale.z*.47f,a,true);
        }
        SurveyWalk(patches,campus.transform);
        if(revisions!=null)patches.AddRange(revisions);
        nav.landscaping=patches.ToArray();
        nav.removedShrubCells=JsonUtility.FromJson<Corridor>(File.ReadAllText(dataFolder+"FormerShrubs.json")).cells;
        EditorUtility.SetDirty(nav);
        Debug.Log($"CAMPUS_GROUND removed={trunks.locations.Length} new={patches.Count-trunks.locations.Length}");
    }
    static void NavigationAudit(){
        var nav=Camera.main.GetComponent<CampusFly>();
        if(!nav||!nav.destinations||!nav.elevations)throw new Exception("Walk data missing");
        var guide=JsonUtility.FromJson<CampusFly.Guide>(nav.destinations.text);
        if(guide.locations.Length!=125)throw new Exception("Landmark data truncated");
        var floor=new CampusWalk(nav.elevations,nav.landscaping,nav.removedShrubCells);
        int moved=0;float maxDist=0;
        Vector3 Land(float x,float z){
            if(!floor.Land(x,z,out var p)||floor.Height(p.x/Scale+727,561-p.z/Scale)<=-20)throw new Exception("Landing "+x+", "+z);
            return p;
        }
        foreach(var q in guide.locations){
            Vector3 p=Land(q.walkX,q.walkZ);
            var err=p-At(q.walkX,q.walkZ);err.y=0;
            maxDist=Max(err.magnitude,maxDist);
            if(err.magnitude>.01f){
                moved++;
                Debug.Log($"CAMPUS_ADJUST {q.title} at {p.x/Scale+727:F4} {561-p.z/Scale:F4}");
            }
            if(!float.IsFinite(At(q.x,q.z,q.h).sqrMagnitude+q.yaw+q.pitch)||q.fov<20||q.fov>99)throw new Exception("Shot "+q.title);
        }
        void Track(float x,float z,float dx,float dz,float tolerance=.06f) {
            var start=Land(x,z);
            var end=floor.Advance(start,new Vector3(dx,0,-dz)*Scale);
            var delta=end-At(x+dx,z+dz);delta.y=0;
            if(delta.magnitude>tolerance)throw new Exception($"Blocked route {x} {z} offset={delta}");
        }
        foreach(float z in new[]{747.25f,814.75f}){
            Track(566,z,28,0);Track(594,z,-28,0);
        }
        Track(461,847.75f,20,0);Track(481,847.75f,-20,0);
        Track(469.48f,847.75f,0,11);Track(469.48f,858.75f,42.52f,0);
        Track(512,858.75f,0,-13.5f);
        Track(791,745,0,4/Scale);
        Track(689,801.25f,55,0);
        int tracks=11;
        if(GameObject.Find("15 图书馆南岸与侧门")){
            float[] road={681,699,720,745,768,780,802,820,840,860,884,898,921};
            for(int j=1;j<road.Length;j++){
                float a=road[j-1],b=road[j],z=CampusWalk.LibraryRoadZ(a);
                Track(a,z,b-a,CampusWalk.LibraryRoadZ(b)-z);tracks++;
            }
            Track(791,645,0,49);Track(791,694,0,-49);tracks+=2;
            for(float x=604.25f;x<645.2f;x+=.25f)
                if(floor.Height(x,372.25f)>-20)throw new Exception("North courtyard wall gap "+x);
            Track(648,381,0,-24);Track(648,357,0,24);tracks+=2;
            var seats=GameObject.Find("常州信息职业技术大学").GetComponentsInChildren<MeshFilter>()
                .Where(f=>f.transform.parent&&f.transform.parent.name.StartsWith("北岸草坪")&&f.sharedMesh.name=="SlatBench").ToArray();
            if(seats.Length!=12||seats.Any(f=>f.transform.forward.z>-.88f))
                throw new Exception("Library seat count or facing");
            Debug.Log("CAMPUS_LIBRARY paths=14 seats=12 facing=library");
        }
        if(GameObject.Find(SurveyGroup)){
            float landing=ServiceZ+1.25f;
            Track(AlignedServiceX,801.25f,0,landing-801.25f);Track(AlignedServiceX,landing,0,803.5f-landing);
            if(floor.Height(AlignedServiceX,landing)<.56f||floor.Height(AlignedServiceX-2.5f,landing)>-20||
               floor.Height(AlignedServiceX,ServiceZ+.58f)>-20)
                throw new Exception("Community stair levels");
            Track(703.6f,798,17.82f,0);Track(721.42f,798,-17.82f,0);tracks+=2;
            tracks+=2;
            for(int i=0;i<2;i++){
                Track(698,AdditionCenter(i),-5.25f,0);
                if(floor.Height(689,AdditionCenter(i))>-20)throw new Exception("Unblocked training extension");
                tracks++;
            }
            for(int j=0;j<5;j++){
                var w=EastTip(j);
                var axis=Quaternion.Euler(0,w.turn,0)*Vector3.right;
                float across=Approach(j)+5.18f;
                var start=w.pos+axis*across*Scale;
                float dx=Throat(j)+.74f-across;
                Track(start.x/Scale+727,561-start.z/Scale,dx*axis.x,-dx*axis.z,.072f);
                var wall=w.pos+axis*Throat(j)*Scale;
                if(floor.Height(727+wall.x/Scale,561-wall.z/Scale)>-20)throw new Exception("Open rear glass");
                tracks++;
            }
            // Check entire circuits as continuous walks so a bad link cannot be skipped by Land().
            void Route(string description,int parts,Func<float,Vector3> path){
                var prev=path(0);
                var p=Land(727+prev.x,561-prev.z);
                for(int j=1;j<=parts;j++){
                    var target=path(j/(float)parts);
                    p=floor.Advance(p,(target-prev)*Scale);
                    var err=p/Scale-target;err.y=0;
                    if(err.magnitude>.11f)throw new Exception($"{description} blocked near x={727+p.x/Scale:F2}, z={561-p.z/Scale:F2} by {err.magnitude:F2}");
                    prev=target;
                }
                tracks++;
            }
            if(GameObject.Find("运动区 · 网栏、器械区和青教公寓出入口")){
                // Visit both counters from the open plaza, on either side of the sculpture.
                Track(846,708.39f,14.2f,0);Track(860.2f,708.39f,0,1.42f);
                Track(846,715.45f,14.2f,0);Track(860.2f,715.45f,0,1.6f);
                Track(811,717,23,0);
                Track(821.5f,718,-.1f,-6.15f);
                Track(854.86f,725.94f,5.5f,0);
                Track(860.36f,725.94f,-5.5f,0);
                tracks+=8;
                foreach(var p in new[]{new Vector2(817.819f,714.51f),new Vector2(826.181f,714.51f),new Vector2(854.91f,710.43f),
                        new Vector2(854.87f,713.04f),new Vector2(857.22f,717f),new Vector2(861.27f,709.63f)})
                    if(floor.Height(p.x,p.y)>-20)throw new Exception("Missing plaza object "+p);
                // A straight green rail separates the equipment from the lawn.
                // Walk through the former point from the apron, then along its length.
                Track(349,674.5f,13.5f,0);Track(353.5f,684.4f,0,-11.95f);
                tracks+=2;
                for(float x=350.25f;x<360.82f;x+=.25f)
                    if(floor.Height(x,671.5f)>-20)throw new Exception("Broken fitness edge "+x);
                foreach(var p in new[]{new Vector2(352,677),new Vector2(354,675),new Vector2(358,673),new Vector2(352,685)})
                    if(Abs(floor.Height(p.x,p.y)-.005f)>.001f)throw new Exception("Incorrect lawn grade "+p);
                foreach(float z in new[]{696f,798f})Track(461,z,-17,0);
                foreach(float x in new[]{334f,475f})Track(x,644,0,-11);
                Track(382.45f,650,0,7.5f);
                Track(379,654.25f,6,0);tracks++;
                foreach(float x in new[]{380.6f,382.45f,384.3f})
                    if(Abs(floor.Height(x,654.25f)-.029f)>.001f)throw new Exception("Obstructed exercise entry "+x);
                Track(328.28f,707,0,102);
                tracks+=6;
                Track(340,649,0,9);Track(373,649,0,7);tracks+=2;
                Track(461,796.25f,104,0);
                Track(468,800.75f,90,0);
                Track(466.8f,802.42f,92.45f,0);
                for(int i=0;i<3;i++){
                    float x=i==2?640:649,z=492+58*i;
                    Track(x,z+6,0,-5.5f);Track(x-7,z+1,14,0);
                    if(Abs(floor.Height(x,z+1)-.111f)>.002f||floor.Height(x,z-.5f)>-20)
                        throw new Exception("Training south wall "+i);
                    tracks+=2;
                }
                foreach(float z in new[]{509f,567f}){
                    Track(552,z,2.75f,0);
                    if(Abs(floor.Height(554.5f,z)-.138f)>.002f||floor.Height(555.25f,z)>-20)
                        throw new Exception("Link doorway "+z);
                    tracks++;
                }
                Track(1077,762,0,7.75f);Track(744,801.25f,-55,0);tracks+=2;
                for(int i=0;i<12;i++){
                    var(x,z,_,_)=homes[i];
                    if(i==8)x=NineGate;
                    int s=CampusRevision.SouthEntrance(i+1)?1:-1;
                    Track(x,z+15*s,0,-3.75f*s);Track(x,z+11.25f*s,0,3.75f*s);
                    if(Abs(floor.Height(x,z+11.25f*s)-.51f)>.002f||floor.Height(x,z+s*10.5f)>-20)
                        throw new Exception("Entrance direction "+(i+1));
                    if(i is 0 or 1 or 3 or 4 or 5 or 8){
                        float side=i==8?8.48f:i==3?-8.48f:-5.86f;
                        if(floor.Height(x+s*side,z+s*(i is 3 or 8?11.56f:14.86f))>-20)
                            throw new Exception("Missing waste bin collision "+(i+1));
                        if(Abs(floor.Height(x,z-s*12)-.111f)>.002f)
                            throw new Exception("Old dorm step "+(i+1));
                    }
                    tracks+=2;
                }
                foreach(var stretch in new[]{(585f,762f,849.25f),(817f,1122f,849.5f)}){
                    var (l,r,z)=stretch;
                    Route("South walk eastbound",500,f=>At(Lerp(l,r,f),z)/Scale);
                    Route("South walk westbound",500,f=>At(Lerp(r,l,f),z)/Scale);
                    for(float x=l+2;x<=r-3;x+=.5f)for(float off=-.75f;off<=.75f;off+=.25f){
                        if(Abs(floor.Height(x,z+off)-.111f)>.002f)
                            throw new Exception($"Walk grade at {x} {z+off}");
                    }
                }
                // Follow the same walk across both joints and around the existing plaza lamp.
                Vector3 ThroughPlaza(float f){
                    float x=Lerp(585,1122,f);
                    float z=Lerp(849.25f,850.5f,InverseLerp(762,775,x))
                       - InverseLerp(790,805,x);
                    return At(x,z)/Scale;
                }
                Route("South gate through walk eastbound",2200,ThroughPlaza);
                Route("South gate through walk westbound",2200,f=>ThroughPlaza(1-f));
                Track(948,845,0,5.25f);Track(948,866,0,-13.75f);
                Track(1032,642,0,46);Track(1032,688,0,-46);
                Track(644,401,0,-19);Track(644,382,-32,0);
                Track(612,382,32,0);Track(644,382,0,19);
                var entry=Land(676,378);
                var deck=floor.Advance(entry,Vector3.left*(45*Scale));
                var back=floor.Advance(deck,Vector3.right*(45*Scale));
                if(Vector3.Distance(deck,At(631,378,4.32f)+Vector3.up*CampusWalk.Eye)>.08f||
                   Vector3.Distance(back,entry)>.08f || floor.Height(634,382)>.2f)
                    throw new Exception("Administration two-level route "+deck+" "+back);
                if(floor.Height(626,383,true)>1||floor.Height(642,392,true)>1||
                   floor.Height(630,383,true)<4||floor.Height(642,389,true)<4)
                    throw new Exception("Administration curved edges");
                var startDoor=At(629.27f,391,4.32f)+Vector3.up*CampusWalk.Eye;
                var doorMove=At(627.85f,396.85f)-At(629.27f,391);
                var insideDoor=floor.Advance(startDoor,doorMove);
                if(Vector3.Distance(insideDoor,startDoor+doorMove)>.09f ||
                   Vector3.Distance(floor.Advance(insideDoor,-doorMove),startDoor)>.09f)
                    throw new Exception("Court side door "+insideDoor);
                tracks+=2;
                Debug.Log("CAMPUS_COURT upper and lower routes OK");
                tracks+=5;
                Track(1107.25f,803,14.875f,0);
                Track(1122.125f,803,-14.875f,0);
                tracks+=2;
                Track(565,796.25f,7.25f,0);
                Track(566,795.67f,9.289f,0);Track(575.289f,795.67f,-9.289f,0);
                foreach(float z in new[]{809.728f,798.865f,795.035f}){
                    Track(586,z,-4.663f,0);Track(581.337f,z,4.663f,0);
                }
                tracks+=8;
                if(floor.Height(583.25f,803.77f)>-20 || floor.Height(574.5f,798)>-20)
                    throw new Exception("Closed glass door or print counter open");
                Track(857.5f,728.47f,3.25f,0);
                Track(859,728.47f,0,2.56f);Track(859,731.03f,1.75f,0);
                if(floor.Height(861.25f,728.47f)>-20||floor.Height(856,732.5f)>-20)
                    throw new Exception("Unsealed staff dining return");
                tracks+=2;
                tracks+=8;
                foreach(float x in new[]{600,650,728,823,912,948,1013,1051})
                    if(floor.Height(x,851.25f)>-20)throw new Exception("Open retail fence at "+x);
                Track(758,737,-8.67f,0);
                Track(749.33f,737,8.67f,0);
                if(Abs(floor.Height(749.33f,737)-.48f)>.001f)throw new Exception("Dining hall front stairs");
                tracks+=2;
                Track(725,761.75f,5.25f,0);
                if(floor.Height(730,761.75f)<.53f)throw new Exception("Dining landing");
                tracks+=4;
                for(float x=467.25f;x<=558.75f;x+=.5f){
                    for(float z=802;z<=807.5f;z+=.25f)
                        if(x>=474.4f&&x<=519.2f){
                            float h=floor.Height(x,z);
                            if(h<.08f||h>.21f)throw new Exception($"Parking grade at {x}, {z}: {h}");
                        }else if(Abs(floor.Height(x,z)+.009f)>.001f)throw new Exception($"Gym lawn interrupted at {x}, {z}");
                    if(x<=538&&floor.Height(x,GymSouthRoad.WallZ)>-20)throw new Exception("Gap in north wall "+x);
                }
                for(float z=817.25f;z<=866.5f;z+=.5f)
                    if(floor.Height(538,z)>-20)throw new Exception("Gap in apartment rail "+z);
                Track(554,828,7,0);Track(532,806,0,8);Track(325,642,0,-7);
                Track(555.75f,841,0,-29);
                Track(528,818,-46,0);
                for(int j=0;j<3;j++){
                    float x=j==2?660:676.5f,z=461.9f+58*j;
                    foreach(float s in new[]{-1f,1f})
                        if(floor.Height(x+s*5.6f,z+.3f)>-20)throw new Exception("Missing jamb "+j);
                    Track(x,z-2,0,4);Track(x,z+2,0,-4);
                    for(int i=0;i<5;i++){
                        float top=floor.Height(x,z-.977f+.406f*i);
                        if(Abs(top-(.288f+.15f*i))>.002f)throw new Exception($"Step {j} {i} at {top}");
                    }
                }
                Track(334,633,0,-52);
                Track(334,636,12,0);
                Track(490,797,0,9);
                foreach(var p in new[]{new Vector2(322,620),new Vector2(338.5f,570),new Vector2(350,577.5f),new Vector2(327,577.5f)})
                    if(floor.Height(p.x,p.y)>-20)throw new Exception("Court obstruction missing "+p);
                var loop=new Vector2[]{new(322,666),new(322,846.26f),new(323.14f,852),
                    new(326.39f,856.87f),new(331.26f,860.11f),new(337,861.26f),new(450,861.26f),
                    new(457.78f,858.04f),new(461,850.26f),new(461,675),new(470,657),new(476,649),
                    new(339,649),new(332.49f,650.29f),new(326.98f,653.98f),new(323.29f,659.5f),new(322,666)};
                var dist=new float[loop.Length];
                for(int j=1;j<loop.Length;j++)dist[j]=dist[j-1]+Vector2.Distance(loop[j-1],loop[j]);
                Route("Sports ring",3000,f=>{
                    float d=dist[dist.Length-1]*f;int j=1;
                    while(j<dist.Length-1 && dist[j]<d)j++;
                    var pt=Vector2.Lerp(loop[j-1],loop[j],InverseLerp(dist[j-1],dist[j],d));
                    return At(pt.x,pt.y)/Scale;
                });
                foreach(float r in new[]{41.339f,50.848f}){
                    Route("Running lane "+r,220,f=>At(402.9f+r*Cos(PI*f),711-r*Sin(PI*f))/Scale);
                    Route("Running lane "+r,220,f=>At(402.9f-r*Cos(PI*f),805+r*Sin(PI*f))/Scale);
                    Track(402.9f+r,711,0,94);
                    Track(402.9f-r,805,0,-94);
                    tracks+=2;
                }
                foreach(var p in new[]{new Vector2(326.61f,844),new Vector2(329.18f,852.785f),
                        new Vector2(344.225f,856.625f),new Vector2(368.45f,858.355f),new Vector2(381.89f,857.585f),
                        new Vector2(456.575f,753),new Vector2(415,639.35f),new Vector2(314.5f,752),new Vector2(380,866.63f),new Vector2(512.74f,866.63f),new Vector2(467.25f,838),new Vector2(518,GymSouthRoad.WallZ),
                        new Vector2(415,555),new Vector2(350,639.25f),new Vector2(498,614),new Vector2(314.5f,640.25f)})
                    if(floor.Height(p.x,p.y)>-20)throw new Exception("Missing sports boundary "+p);
            }
            var road=SurveyRoad();
            foreach(float offset in new[]{-1.95f,0,1.95f}){
                Route("Wenhui "+offset,415,f=>{
                    var (p,n)=road.Point(road.length*f);
                    return p+n*offset;
                });
            }
            foreach(float r in new[]{29f,65f})Route("Axis ring "+r,192,f=>At(791,479)/Scale+Radial(f*2*PI)*r);
            Track(791,309,0,164);Track(791,473,0,-164);
            Track(798.5f,451,0,79);Track(783.5f,530,0,-79);
            Track(785,415.8f,0,9);Track(797,424.8f,0,-9);
            tracks+=6;
        }
        if(floor.Height(925.15f,493.2f)>-20||floor.Height(611,748)>-20)throw new Exception("Missing planted blockers");
        if(GameObject.Find(LakeGroup))tracks+=AuditRoads(floor);
        Debug.Log($"CAMPUS_NAV landmarks={guide.locations.Length} height_grid={CampusWalk.Width}x{CampusWalk.Depth} adjusted={moved} maxDistance={maxDist:F2}m paths={tracks}");
    }
    [MenuItem("Campus/查看机位/1 北门中轴")] static void ViewOne()=>Frame(0);
    [MenuItem("Campus/查看机位/2 文博楼林荫道")] static void ViewTwo()=>Frame(1);
    [MenuItem("Campus/查看机位/3 因为常信，所以自信")] static void ViewThree()=>Frame(2);
    [MenuItem("Campus/查看机位/4 校园名人展板")] static void ViewFour()=>Frame(3);
    [MenuItem("Campus/查看机位/5 公寓绿化")] static void ViewFive()=>Frame(4);
    [MenuItem("Campus/查看机位/6 公寓入口")] static void ViewSix()=>Frame(5);
    [MenuItem("Campus/查看机位/7 图书馆湖岸")] static void ViewSeven()=>Frame(6);
    [MenuItem("Campus/查看机位/8 艺术长廊")] static void ViewEight()=>Frame(7);
    [MenuItem("Campus/查看机位/9 天健楼与运动场")] static void ViewNine()=>Frame(8);
    [MenuItem("Campus/查看机位/0 音乐广场")] static void ViewTen()=>Frame(9);
    [MenuItem("Campus/实拍细节/9 幢 · 学生社区服务中心",false,101)] static void FrameDesk()=>Frame(10);
    [MenuItem("Campus/实拍细节/学服对面 · I ♥ 常信",false,102)] static void FrameLetters()=>Frame(11);
    [MenuItem("Campus/实拍细节/学服门廊 · 镂空屏与服务台",false,103)] static void FramePorch()=>Frame(12);
    [MenuItem("Campus/实拍细节/学服门前 · 隔街相望",false,104)] static void FrameCurbside()=>Frame(13);
    [MenuItem("Campus/实拍细节/文道楼 · A、B 座东侧方楼",false,105)] static void FrameTrainingEast()=>Frame(14);
    [MenuItem("Campus/实拍细节/文道楼 · B 座东面窗墙",false,106)] static void FrameTrainingDoor()=>Frame(15);
    [MenuItem("Campus/实拍细节/文博楼 · 五座后门",false,107)] static void FrameBackcourt()=>Frame(16);
    [MenuItem("Campus/实拍细节/文博楼 · A 座内凹门廊",false,108)] static void FrameNotch()=>Frame(17);
    [MenuItem("Campus/实拍细节/文博楼 · C 座东门",false,109)] static void FrameRearEntry()=>Frame(18);
    [MenuItem("Campus/实拍细节/文汇路 · 绿带与河岸",false,110)] static void FrameRiverbank()=>Frame(19);
    [MenuItem("Campus/实拍细节/文汇路 · 行道树下",false,111)] static void FrameWenhui()=>Frame(20);
    [MenuItem("Campus/实拍细节/北广场 · 两翼绿化",false,112)] static void FrameParterre()=>Frame(21);
    [MenuItem("Campus/实拍细节/北广场 · 旗台步道",false,113)] static void FrameFlagPath()=>Frame(22);
    [MenuItem("Campus/实拍细节/锻炼区 · 围栏与草坪俯视",false,71)] static void FocusFieldNorth()=>Frame(23);
    [MenuItem("Campus/实拍细节/弯道 · 草坪与直网",false,72)] static void FocusLawnArc()=>Frame(24);
    [MenuItem("Campus/实拍细节/球场 · 外围栏接头",false,73)] static void FocusCourtPoint()=>Frame(25);
    [MenuItem("Campus/实拍细节/运动区 · 球场与田径场",false,74)] static void FocusCourtAxon()=>Frame(26);
    [MenuItem("Campus/实拍细节/篮球场与网球场 · 四面围网",false,75)] static void FocusCourtAerial()=>Frame(27);
    [MenuItem("Campus/实拍细节/篮球场 · 南侧网门",false,76)] static void FocusCourtWalk()=>Frame(28);
    [MenuItem("Campus/实拍细节/田径场 · 围栏总览",false,77)] static void FocusFieldPlan()=>Frame(29);
    [MenuItem("Campus/实拍细节/锻炼区 · 临路入口",false,78)] static void FocusFitnessDoor()=>Frame(30);
    [MenuItem("Campus/实拍细节/田径场 · 弯道记分屏",false,79)] static void FocusFieldGlass()=>Frame(31);
    [MenuItem("Campus/实拍细节/旧足球场 · 草地",false,80)] static void FocusWildPitch()=>Frame(32);
    [MenuItem("Campus/实拍细节/青教公寓 · 单通道门禁",false,81)] static void FocusNewGuard()=>Frame(33);
    [MenuItem("Campus/实拍细节/青教公寓 · 折角白墙",false,82)] static void FocusWhiteWall()=>Frame(34);
    [MenuItem("Campus/实拍细节/一食堂 · 茶饮店与咖啡外摆",false,83)] static void FocusStoreHero()=>Frame(35);
    [MenuItem("Campus/实拍细节/一食堂 · 取餐窗",false,84)] static void FocusStoreCounter()=>Frame(36);
    [MenuItem("Campus/实拍细节/一食堂 · 广场大屏",false,85)] static void FocusDiningLed()=>Frame(37);
    [MenuItem("Campus/实拍细节/艺术长廊 · 南端步道",false,86)] static void FocusSouthArcade()=>Frame(38);
    [MenuItem("Campus/实拍细节/主席台 · 北梯网门",false,87)] static void FocusRearN()=>Frame(39);
    [MenuItem("Campus/实拍细节/主席台 · 南梯网门",false,88)] static void FocusRearS()=>Frame(40);
    [MenuItem("Campus/实拍细节/主席台 · 后廊玻璃",false,89)] static void FocusRearLine()=>Frame(41);
    [MenuItem("Campus/实拍细节/青教公寓 · 车辆道闸",false,90)] static void FocusCar()=>Frame(42);
    [MenuItem("Campus/实拍细节/操场 · 北侧绿网挂字",false,91)] static void FocusTrackWords()=>Frame(43);
    static void Frame(int index){
        Open();
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=main)return;
        EditorApplication.delayCall-=FrameCampus;
        var view=SceneView.lastActiveSceneView??EditorWindow.GetWindow<SceneView>();
        var shot=Points[index];
        var settings=view.cameraSettings;
        settings.fieldOfView=shot.fov;view.cameraSettings=settings;
        float len=Min((shot.target-shot.eye).magnitude,38);
        view.LookAt(shot.eye+shot.rotation*Vector3.forward*len,shot.rotation,len*Sin(shot.fov*Deg2Rad*.5f),false,true);
        view.Repaint();
    }
}
