using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {
    // Ground plan in the same orientation as the survey. In the annotated
    // view south points up, and the street shared by the two enclosures is on the right.
    sealed partial class SportsYard {
        const float CX=402.9f, CZ=758, Outer=52.5582784f, Buffer=1f/Scale;
        const float BasketHeight=3/Scale, FieldHeight=2.5f/Scale;
        const float West=314.5f, CourtEnd=639.35f, East=467.30f, WhiteZ=GymSouthRoad.WallZ;
        const float ReturnX=326.61f, CornerS=2.577f, MeadowJoin=1.926875f;
        const float ExerciseLine=671.5f, ApronX=CX-Outer-Buffer, ExerciseTurn=1.895f;
        // The straight return of the fitness yard ends at the exact intersection
        // with the northern bend. The old point beyond it belongs to the lawn.
        static readonly float CornerN=PI-AtNorthZ(ExerciseLine);
        static readonly float GrassKnee=Atan2(711-ExerciseLine,ApronX-CX);
        static readonly float SouthKnee=Atan2(Curve(CornerS,1).y-805,ApronX-CX);
        const float ReturnFenceX=538.1f, CourtDivider=339.75f, DividerEnd=634.1f;
        const float GateZ=847.75f,GateShift=GateZ-858.75f;
        readonly SurveyRepairs work;
        readonly Transform zone;
        readonly GardenMesh rails=new GardenMesh(), turf=new GardenMesh(), details=new GardenMesh();
        readonly HashSet<Vector2Int> posts=new HashSet<Vector2Int>();
        readonly List<(Vector2 a,Vector2 b)> collision=new List<(Vector2,Vector2)>();
        int panels;
        public SportsYard(SurveyRepairs repair,Transform existing=null) {
            work=repair;
            zone=existing?existing:LocalFrame("运动区 · 网栏、器械区和青教公寓出入口",work.site,CX,CZ);
        }
        static Vector3 P(float x,float z,float up=0)=>V(x-CX,up,CZ-z);
        static Vector3 P(Vector2 p,float up=0)=>P(p.x,p.y,up);
        static Vector2 Q(float x,float z)=>new Vector2(x,z);
        static Vector2 Edge(float angle,int side,float dr=0){
            float r=Outer+dr;
            return Q(CX+r*Cos(angle),CZ+side*(47+r*Sin(angle)));
        }
        static float Gap(float t) {
            float arc=Sin(2*t);
            return Buffer+4.06f*arc*arc;
        }
        static Vector2 Curve(float t,int side)=>Edge(t,side,Gap(t));
        static float AtNorthZ(float z){
            float lo=0,hi=PI/2;
            for(int k=0;k<26;k++){
                float u=(lo+hi)*.5f;
                if(Curve(u,-1).y>z)lo=u;else hi=u;
            }
            return (lo+hi)*.5f;
        }
        static void Ties(GardenMesh g,Vector3 a,Vector3 b,float h){
            // Welded wire, with small folded bars at both returns.
            const string mat="paintedSteel";
            int n=Max(1,RoundToInt(Vector3.Distance(a,b)/.149f));
            var axis=(b-a).normalized;
            var side=Vector3.Cross(axis,Y);
            var end=b-a;
            for(int j=0;j<=n;j++){
                var p=Vector3.Lerp(a,b,j/(float)n);
                g.Oriented(mat,0x436749,p+Y*(h*.5f+.019f),axis*.0047f,Y*(h*.5f-.094f),side*.0047f);
            }
            int rows=Max(5,RoundToInt((h-.225f)/.171f));
            for(int j=1;j<rows;j++){
                var p=(a+b)*.5f+Y*Lerp(.121f,h-.073f,j/(float)rows)+side*.008f;
                g.Oriented(mat,0x41644a,p,end*.5f,Y*.0042f,side*.0042f);
            }
            foreach(float y in new[]{.112f,h-.075f}){
                g.Oriented(mat,0x284d37,(a+b)*.5f+Y*y,end*.5f,Y*.028f,side*.024f);
            }
        }
        void Upright(GardenMesh g,Vector2 q,float h){
            var key=new Vector2Int(RoundToInt(q.x*200),RoundToInt(q.y*200));
            if(!posts.Add(key))return;
            var p=P(q);
            g.Box("paintedSteel",0x294f38,p+Y*(h*.5f-.021f),V(.084f,h-.024f,.084f));
            g.Box("paintedSteel",0x395e47,p+Y*(h-.017f),V(.105f,.034f,.105f));
            g.Box("paintedSteel",0x344e40,p+Y*.03f,V(.164f,.087f,.164f));
            foreach(float y in new[]{.125f,h-.09f})
                g.Box("paintedSteel",0x507860,p+Y*y,V(.101f,.048f,.101f));
        }
        void MeshLine(GardenMesh g,Vector2 start,Vector2 end,float h){
            int count=Max(1,CeilToInt(Vector2.Distance(start,end)/2.925f));
            panels+=count;
            Upright(g,start,h);
            for(int i=0;i<count;i++){
                Vector2 a=Vector2.Lerp(start,end,i/(float)count);
                Vector2 b=Vector2.Lerp(start,end,(i+1f)/count);
                if(g==rails)Diamond(g,P(a),P(b),h);else Ties(g,P(a),P(b),h);
                Upright(g,b,h);
            }
            collision.Add((start,end));
        }
        void Field(Vector2 a,Vector2 b)=>MeshLine(rails,a,b,FieldHeight);
        void Court(bool refresh=false){
            int from=panels;
            var original=work.Node(100);
            var g=new GardenMesh();
            void Stop(Vector2 a,Vector2 b)=>MeshLine(g,a,b,BasketHeight);
            const float e=498,n=555;
            Stop(Q(West,n),Q(e,n));
            Stop(Q(West,n),Q(West,CourtEnd));
            Stop(Q(e,n),Q(e,CourtEnd));
            // The service yard opens onto the ring road. The west sliding leaf
            // closes the new return to the basketball court, along the divider.
            Stop(Q(CourtDivider,CourtEnd),Q(475-1.82f,CourtEnd));
            Stop(Q(475+1.82f,CourtEnd),Q(e,CourtEnd));
            MeshLine(g,Q(CourtDivider,DividerEnd+3.64f),Q(CourtDivider,CourtEnd),3);
            foreach(int opening in new[]{334,475}){
                bool turn=opening==334;
                var p=turn?P(CourtDivider,DividerEnd+1.82f,.04f):P(opening,CourtEnd);
                var f=refresh ? zone.GetComponentsInChildren<CampusCourtGate>().Single(k=>
                    k.GetComponent<MeshFilter>().sharedMesh.name=="Ball_Gate_"+opening).transform.parent :
                    Spot("球场南侧 · 滑动网门 "+opening,zone,p);
                if(turn){
                    f.name="球场小楼 · 篮球场侧滑动网门";
                    f.localPosition=p;
                    f.localRotation=Quaternion.Euler(0,-90,0);
                    f.localScale=V(1,3/BasketHeight,1);
                    EditorUtility.SetDirty(f);
                }
                if(refresh)continue;
                var leaf=Add("通行门扇",f);
                var net=new GardenMesh();
                Ties(net,V(-1.84f,0,.124f),V(1.84f,0,.124f),BasketHeight);
                foreach(float side in new[]{-1f,0,1f}){
                    net.Box("paintedSteel",0x295237,V(side*1.84f,BasketHeight*.5f,.124f),V(.076f,BasketHeight-.124f,.076f));
                }
                net.Box("alloy",0x485c58,V(0,.05f,.127f),V(3.755f,.065f,.043f));
                net.Box("alloy",0x66887d,V(-1.69f,1.147f,.008f),V(.035f,.438f,.039f));
                foreach(float y in new[]{.93f,1.36f})net.Box("alloy",0x66887d,V(-1.69f,y,.071f),V(.036f,.036f,.126f));
                net.Place(leaf,"Ball_Gate_"+(int)opening);
                var gate=leaf.gameObject.AddComponent<CampusCourtGate>();
                gate.visitor=Camera.main.GetComponent<CampusFly>();
                gate.travel=3.85f;
            }

            original.sharedMesh=g.SaveRelativeTo(work.Id(100),original.transform.worldToLocalMatrix*zone.localToWorldMatrix);
            EditorUtility.SetDirty(original);
            Debug.Log($"CAMPUS_COURT sides=4 panels={panels-from} meshHeight={BasketHeight*Scale:F3}m south={CourtEnd} gates=2");
        }
        static Vector2 NorthEdge(float angle){
            if(angle<=CornerN)return Curve(angle,-1);
            // Past the fence, extend each radial strip only to the straight
            // exercise edge or the apron edge. Do not cover a lane or paint an overlay.
            float radius=Min((711-ExerciseLine)/Max(Sin(angle),.0001f),(ApronX-CX)/Cos(angle));
            return Edge(angle,-1,radius-Outer);
        }
        static Vector2 SouthEdge(float angle){
            if(angle<=CornerS)return Curve(angle,1);
            float radius=Min((Curve(CornerS,1).y-805)/Max(Sin(angle),.0001f),(ApronX-CX)/Cos(angle));
            return Edge(angle,1,radius-Outer);
        }
        void SportsFences(bool refresh=false){
            int from=panels;
            var nw=Curve(CornerN,-1);var sw=Curve(CornerS,1);
            
            // Two independent gates on the gym side and one shared service passage.
            float start=AtNorthZ(698.95f),end=AtNorthZ(693.05f);
            void Bend(int side,float t0,float t1){
                int steps=CeilToInt((t1-t0)*58/2.76f);
                for(int j=0;j<steps;j++)
                    Field(Curve(Lerp(t0,t1,j/(float)steps),side),Curve(Lerp(t0,t1,(j+1f)/steps),side));
            }
            Bend(-1,0,start);Bend(-1,end,ExerciseTurn);Bend(-1,ExerciseTurn,CornerN);
            Bend(1,0,1.08f);Bend(1,1.08f,1.834f);Bend(1,1.834f,MeadowJoin);Bend(1,MeadowJoin,CornerS);
            float sideX=CX+Outer+Buffer;
            Field(Q(sideX,711),Q(sideX,795.05f));Field(Q(sideX,800.95f),Q(sideX,805));
            PitchGate(Curve(start,-1),Curve(end,-1));
            PitchGate(Q(sideX,800.95f),Q(sideX,795.05f));
            // Two short transverse returns enter at the ends of the stand.
            // The steps and the recessed back wall take the place of an inner rail.
            Field(nw,Q(ReturnX,ExerciseLine));
            if(!refresh)NorthLetters(nw);
            Field(Q(ReturnX,659.51f),Q(ReturnX,ExerciseLine));
            Field(Q(ReturnX,ExerciseLine),Q(ReturnX,713.05f));
            Field(Q(ReturnX,802.95f),Q(ReturnX,sw.y));
            Field(Q(ReturnX,sw.y),sw);
            // The disused pitch shares posts with the oval and the stand-side fence.
            // Keep the roadside mesh inside the kerb through the bend.
            var meadow=new[]{Curve(MeadowJoin,1),Q(380.2f,858.24f),Q(356.7f,858.47f),
                Q(331.75f,854.78f),Q(ReturnX,850.79f),Q(ReturnX,sw.y)};
            for(int j=1;j<meadow.Length;j++)Field(meadow[j-1],meadow[j]);
            if(!refresh){StandGate(713.05f,-1);StandGate(802.95f,1);}
            // No mesh across the open edge of the exercise bay.
            // The separate residential gate and its two short wings stay put.
            Field(Q(East,855),Q(East,GateZ+1.013f));
            Field(Q(East,GateZ-1.013f),Q(East,WhiteZ));
            if(refresh)rails.Save("Athletics_Mesh");
            else rails.Place(Add("2.5 米 · 田径场与西侧附场",zone),"Athletics_Mesh");
            Debug.Log($"CAMPUS_TRACK panels={panels-from} meshHeight={FieldHeight*Scale:F3}m laneWidth={(51.5282784f-40.65677f)*Scale/8:F3}m grass={Buffer*Scale:F3}m");
        }
        void PitchGate(Vector2 a,Vector2 b){
            foreach(var p in new[]{a,b}){
                var foot=P(p);
                details.Box("paintedSteel",0x1e462e,foot+Y*(FieldHeight*.5f),V(.139f,FieldHeight,.14f));
                details.Box("enamel",0x568768,foot+Y*(FieldHeight-.031f),V(.18f,.062f,.18f));
                details.Box("granite",0xadaba3,foot+Y*.118f,V(.266f,.26f,.265f));
                var axis=new Vector3(b.x-a.x,0,a.y-b.y).normalized*(p==a?-1:1);
                var start=foot+X*.205f;
                var end=start+axis*2.869f;
                Ties(details,start,end,FieldHeight-.068f);
                foreach(float y in new[]{.43f,FieldHeight-.517f})
                    details.Stem("alloy",0x80908c,foot+Y*y,start+Y*y,.044f,.044f,9,true);
                details.Box("paintedSteel",0x385b45,end+Y*(FieldHeight*.5f),V(.065f,FieldHeight-.092f,.067f));
                details.Beam("paintedSteel",0x355939,start+Y*.139f,end+Y*(FieldHeight-.154f),.036f,.039f);
            }
        }

        static Vector3 Apparatus(Vector3 p){
            // Preserve the actual uprights, rails, footplates and bolt heads. The two
            // rows of high bars now follow the long western arm of the rubber bay.
            if(p.x<358.02f && p.z<679.63f)
                return V(349.3f-(p.z-660),p.y,662+(p.x-354.2f));
            if(p.z>=679.63f){
                if(p.z<683.5f)return p+V(-2.45f,0,-19.58f);
                return p+V(2.48f,0,-23.4f);
            }
            if(p.z>665)return p+V(-3,0,-7);
            if(p.x>373)return p+V(-.8f,0,-1.2f);
            return p+V(0,0,-.62f);
        }
        void RetireOriginals(){
            work.Change(63,(slot,p,tint)=>{
                if(slot==3)return false;     // floodlight bar
                if(slot!=1||tint!=0xd8ebef)return true;
                bool column=(Abs(p.x-347)<.75f||Abs(p.x-455)<.75f)
                    && (Abs(p.z-685)<.75f||Abs(p.z-831)<.75f);
                return p.y<3.1f && !column;
            },p=>{
                // Only the six vertices of the red apron behind the seats change.
                // The complete 322-point oval, measuring line and lane strips stay put.
                if(p.x<=351.38f && p.y<.0205f){
                    if(Abs(p.x-351.37172f)<.01f && (Abs(p.z-657)<.01f || Abs(p.z-859)<.01f))p.x=ApronX;
                    if(Abs(p.z-657)<.01f)p.z=ExerciseLine;
                    if(Abs(p.z-859)<.01f)p.z=Curve(CornerS,1).y;
                }
                return p;
            });
            work.Change(64,(slot,p,tint)=>slot!=4||p.z<849,p=>{
                if(p.z>849)p.z=857.782f+(.32f*(p.z-858.685f));
                return p;
            });
            work.Change(65,(slot,p,tint)=>slot!=0 && (slot!=1||
                tint!=0x1b2411 && tint!=0x253117 && tint!=0x405138),Apparatus,
                (p,n)=>p.x<358.02f&&p.z<679.63f?Quaternion.Euler(0,90,0)*n:n);
            // Retain the single east-facing access-control lane and the fully detailed
            // booth. The wall still turns around the teachers' residence.
            work.Change(99,(slot,p,tint)=>true,p=>p+V(East-456.3f,0,GateShift));
            CutResidenceRail();
            // Rejoin the survey carriageways at the straight tangent sections.
            Bounds Patch(float x,float z,float X1,float Z1)=>BoxLimits(x-CX,-2,CZ-Z1,X1-CX,1,CZ-z);
            var n=Patch(315.6f,643,386,684);
            var s=Patch(315.6f,839,466.15f,866.6f);
            var oldGate=Patch(445.45f,835.9f,455.57f,859.1f);
            var oldPath=Patch(445.45f,853.32f,468.03f,860.22f);
            var verge=Patch(454.6f,705,456.87f,810.5f);
            foreach(int j in new[]{103,105,113})work.Cut(j,zone,n,s);
            work.Cut(109,zone,n,s,Patch(508.31f,884.38f,513.69f,885.47f));
            work.Cut(104,zone,n,s,oldGate,oldPath,verge);
            work.Cut(279,zone,n);work.Cut(285,zone,n);work.Cut(281,zone,s);
            work.Cut(224,zone,oldGate);
            work.Cut(225,zone,oldGate,oldPath);
            work.Cut(289,zone,verge);work.Cut(290,zone,verge,s);
            MoveGymRoad();
            Rect Area(float x,float z,float right,float bottom){
                var lo=At(x,bottom);var hi=At(right,z);
                return Rect.MinMaxRect(lo.x,lo.z,hi.x,hi.z);
            }
            foreach(var batch in work.campus.GetComponentsInChildren<CampusInstances>()){
                var key=batch.prototype.name;
                if(key=="Site_014" || key=="Site_015"){
                    batch.fitGymPaving=true;
                    EditorUtility.SetDirty(batch);
                }
                if(key=="Site_014"){
                    batch.resurfaced=new[]{
                        Area(315.6f,642.76f,386.17f,684.16f),Area(315.6f,838.87f,466.28f,866.72f),
                        Area(445.24f,835.5f,455.8f,859.1f),Area(445.24f,853.26f,468.035f,860.25f),
                        Area(454.6f,705,457.02f,810.5f)
                    };
                }else if(key=="Site_289" || key=="Site_290" || key=="Site_295" || key=="Site_293"){
                    batch.resurfaced=new[]{
                        Area(318.3f,645.8f,385.8f,671.8f),Area(350.6f,671.78f,371,694.96f),
                        Area(456.9f,846.05f,474.81f,849.34f),Area(318.7f,838.89f,465.95f,863.76f),Area(508.3f,857.7f,515.4f,885f),
                        Area(466.1f,792.67f-GymSouthRoad.North-.10f,559.8f,794.5f)
                    };
                }else continue;
                EditorUtility.SetDirty(batch);
            }
        }
        static void Floor(GardenMesh g,string key,int color,Vector2 a,Vector2 b,Vector2 c,Vector2 d,float height,float light=1){
            if(Vector3.Cross(P(b)-P(a),P(c)-P(a)).y<0)(a,b,c,d)=(d,c,b,a);
            g.Quad(key,color,P(a,height),P(b,height),P(c,height),P(d,height),light);
        }
        static void Pad(GardenMesh g,string key,int color,float x,float z,float x1,float z1,float h,float light=1)
            =>Floor(g,key,color,Q(x,z),Q(x1,z),Q(x1,z1),Q(x,z1),h,light);
        void GrassEdges(){
            // Fill only the cut-outs from under the old red strip, asphalt and old
            // access path. Grade the crescent lawns independently of the white lines.
            const int green=0x709843;
            Pad(turf,"lawn",green,315.58f,643,386,684,-.002f);
            Pad(turf,"lawn",green,315.58f,839,466.15f,866.6f,-.002f);
            Pad(turf,"lawn",green,445.4f,835.86f,455.6f,860.225f,-.003f);
            Pad(turf,"lawn",green,455.6f,853.32f,468.03f,860.225f,-.003f);
            Pad(turf,"lawn",green,455.442f,705,456.87f,810.52f,-.002f);
            // One continuous grass surface from the track to the fitness fence.
            // Explicit knot points keep both sides of the new triangle straight.
            void ArcGrass(int side,float start,float stop){
                int count=CeilToInt((stop-start)*96);
                Vector2 Verge(float t)=>side<0?NorthEdge(t):SouthEdge(t);
                for(int i=0;i<count;i++){
                    float u=Lerp(start,stop,i/(float)count),v=Lerp(start,stop,(i+1f)/count);
                    var a=Edge(u,side,-.009f);var b=Edge(v,side,-.009f);
                    var d=Verge(u);var c=Verge(v);
                    float light=.95f+.069f*Sin(u*8.15f);
                    if((b-c).sqrMagnitude<.00001f)
                        turf.Triangle("lawn",0x729943,P(a,.005f),P(b,.005f),P(d,.005f),light);
                    else Floor(turf,"lawn",0x729943,a,b,c,d,.005f,light);
                }
            }
            ArcGrass(-1,0,CornerN);
            ArcGrass(-1,CornerN,GrassKnee);
            ArcGrass(-1,GrassKnee,PI);
            ArcGrass(1,0,CornerS);
            ArcGrass(1,CornerS,SouthKnee);
            ArcGrass(1,SouthKnee,PI);
            Pad(turf,"lawn",0x729943,ApronX,711,CX-Outer+.009f,805,.005f);
            Pad(turf,"lawn",0x729943,CX+Outer-.009f,711,CX+Outer+Buffer+.099f,805,.005f);
            // The resilient surface stops at the straight fence and continues
            // along the curve only on the entrance side of the junction.
            const int blueGreen=0x528b7c;
            float west=Curve(CornerN,-1).x;
            Pad(turf,"epdm",blueGreen,ReturnX,652.02f,west,ExerciseLine,.029f);
            int pieces=36;float end=ExerciseTurn;
            for(int i=0;i<pieces;i++){
                float u=Lerp(CornerN,end,i/(float)pieces),v=Lerp(CornerN,end,(i+1f)/pieces);
                var a=Curve(u,-1);var b=Curve(v,-1);
                const float top=652.02f;
                Floor(turf,"epdm",blueGreen,Q(a.x,top),Q(b.x,top),b,a,.029f);
            }
            // Edge banding and two contrasting seams in the longest exercise bay.
            Pad(turf,"epdm",0x396b61,ReturnX,652.02f,327.32f,671.37f,.031f);
            Pad(turf,"epdm",0x396b61,327.32f,670.71f,west,671.37f,.031f);
            Pad(turf,"epdm",0x396b61,327.32f,652.04f,Curve(ExerciseTurn,-1).x,652.54f,.031f);
            foreach(float x in new[]{338f,350.72f})
                Pad(turf,"epdm",0x477d70,x,654.8f,x+.041f,670.71f,.032f);
            turf.Place(Add("月牙草坪与折形器械场",zone),"Athletics_Ground",false);
        }

        void WildPitch(){
            // West of the south bend: a closed, overgrown patch, with seedheads
            // and broad spreading grasses. There are no goals or new court markings.
            var g=new GardenMesh();var field=new GardenMesh();
            var rng=new System.Random(72461);
            float sample(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
            float y0=Curve(CornerS,1).y;
            float Limit(float z){
                float t=AtNorthZ(1516-z);
                return 2*CX-Curve(t,1).x;
            }
            float Back(float x)=>Min(857.05f,849.53f+(x-ReturnX)*.37f);
            int tufts=0;
            for(float z=y0+.02f;z<857.96f;z+=.69f){
                for(float x=ReturnX+.08f;x<386.6f;x+=.714f){
                    float u=x+sample(0,.678f),v=z+sample(0,.661f);
                    if(v>=Back(u)-.38f||u>Limit(v)-.59f||u<ReturnX+.34f)continue;
                    float noise=PerlinNoise(u*.097f,v*.086f);
                    float height=sample(.16f,.47f)+.392f*(.53f-Cos(noise*3.078f)*.41f);
                    if(sample(0,1)>.72f+noise*.5f)continue;
                    tufts++;
                    var p=P(u,v,-.029f);
                    bool dry=sample(.05f,.983f)<noise-.302f;
                    int shade=dry?0xa9954a:noise<.45f?0x71903e:0x567834;
                    for(int k=0;k<22;k++){
                        Vector3 d=Radial(sample(0,2*PI));
                        var root=p+Radial(k*2.4f)*sample(0,.266f);
                        var h=height*sample(.428f,1.19f);
                        var arc=d*sample(.14f,.48f)+X*.078f;
                        var b=root+Y*(h*.704f)+arc*.343f;
                        var tip=root+arc+Y*(h*(1.05f-.718f*arc.magnitude));
                        g.Blade(root,b,tip,Vector3.Cross(Y,d)*sample(.014f,.034f),
                            k%4==0?(dry?0xc1af62:0x93ab47):shade,sample(.675f,1.193f),"meadow");
                    }
                    if(sample(0,1)>.79f){
                        var stem=p+Y*(height+.095f)+X*.192f;
                        g.Stem("meadow",0x85903d,p,stem,.008f,.005f,4);
                        var ear=(Y*1.4f+X).normalized*.152f;
                        g.Stem("meadow",0xb9a85c,stem,stem+ear,.021f,.004f,5,true);
                    }
                }
            }
            int tint=0x798e45;
            for(int j=0;j<29;j++){
                float z=Lerp(y0,857.05f,j/29f),t=Lerp(y0,857.05f,(j+1)/29f);
                Floor(field,"lawn",tint,Q(Max(ReturnX,ReturnX+(z-849.53f)/.37f),z),Q(Limit(z),z),Q(Limit(t),t),Q(Max(ReturnX,ReturnX+(t-849.53f)/.37f),t),.001f);
            }
            field.Place(Add("原小足球场 · 荒草地",zone),"Meadow_Floor",false);
            var plants=Add("杂草、野麦和穗花",zone);
            var render=g.Place(plants,"Meadow_Tufts",false);
            var lod=plants.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.172f,new Renderer[]{render})});lod.RecalculateBounds();
            Debug.Log($"CAMPUS_MEADOW tufts={tufts} southEdge={y0:F2}");
        }
        void Wall(bool refresh=false){
            var g=new GardenMesh();
            const float h=FieldHeight;
            void Length(Vector2 u,Vector2 v){
                float len=Vector2.Distance(u,v);
                var start=P(u);var axis=(P(v)-start).normalized;
                var ortho=Vector3.Cross(axis,Y);
                int bays=CeilToInt(len/3.674f);
                for(int j=0;j<bays;j++){
                    var m=start+axis*(len*(j+.5f)/bays);
                    var x=axis*(len/(2*bays));
                    g.Oriented("renderCoat",0xf0efea,m+Y*h*.483f,x,Y*h*.483f,ortho*.142f,.991f+.01f*Sin(4.63f*j));
                    g.Oriented("granite",0xaba9a0,m+Y*.117f,x,Y*.12f,ortho*.17f);
                    g.Oriented("enamel",0xe6e5e1,m+Y*(h-.064f),x*.9977f,Y*.064f,ortho*.191f);
                    g.Oriented("zinc",0x888985,m+Y*(h-.14f),x,Y*.012f,ortho*.167f);
                }
                for(int j=0;j<=bays;j++){
                    var p=Vector3.Lerp(start,P(v),j/(float)bays);
                    g.Box("renderCoat",0xe5e4e1,p+Y*(h*.5f-.081f),V(.364f,h-.161f,.364f));
                }
                work.Strip(u,v,.453f);
            }
            Length(Q(East,WhiteZ),Q(ReturnFenceX,WhiteZ));
            if(refresh){g.Save("Faculty_WhiteWall");return;}
            g.Place(Add("青教公寓 · 停车场侧白墙",zone),"Faculty_WhiteWall");
            var path=new GardenMesh();
            for(int i=0;i<14;i++)for(int j=-1;j<=1;j++){
                var p=P(464.872f+i*.765f,GateZ+j*.785f,.061f);
                var x=X*.381f;var z=Z*.39f;
                path.Stone("slab",0xcac5b9,p-x+z,p+x+z,p+x-z,p-x-z,Y,.084f,.0071f,.95f+.047f*Sin(i+j*41));
            }
            for(int i=0;i<12;i++)for(int j=-1;j<=1;j++){
                var p=P(469.48f+j*.968f,849.319f+i*.765f,.058f);
                var x=X*.482f;var z=Z*.38f;
                path.Stone("slab",0xccc7bb,p-x+z,p+x+z,p+x-z,p-x-z,Y,.075f,.0075f,.962f+.04f*Sin(i+j*33));
            }
            work.Rect(468.01f,848.94f,470.95f,858.13f,58);
            path.Place(Add("岗亭东侧 · 单通道路面",zone),"Faculty_Landing");
        }

        void CameraMasts(){
            // The white marks refer to the four former floodlight-height cameras.
            // Lens centres all point inwards. Stand on the verge, clear of lane 8.
            int index=0;
            foreach(var point in new[]{(.837f,1),(1.441f,1),(1.572f,-1),(2.254f,-1)}){
                float t=point.Item1;
                int side=point.Item2;
                Vector2 pos=Edge(t,side,Gap(t)*.52f);
                var node=Spot("高杆摄像头 "+(++index),zone,P(pos));
                node.localRotation=Quaternion.LookRotation(-P(pos),Y);
                var g=new GardenMesh();
                g.Stem("granite",0x888781,-Y*.049f,Y*.169f,.197f,.197f,12,true);
                g.Stem("zinc",0xadb4b6,Y*.14f,Y*22.986f,.172f,.092f,12,true);
                foreach(float y in new[]{.19f,.274f,8f,16f,22.813f}){
                    float r=.218f-.004f*y;
                    g.Stem("alloy",0x647477,Y*y,Y*(y+.085f),r,r,12,true);
                }
                var arm=Y*22.867f;
                g.Stem("zinc",0xb6c0bd,arm,arm+Z*1.847f,.084f,.063f,10,true);
                g.Stem("alloy",0x869190,Y*22.11f,arm+Z*1.38f,.046f,.046f,8,true);
                g.Stem("zinc",0xc1c4bf,arm,arm+Y*1.133f,.027f,.008f,7,true);
                g.Stem("enamel",0xf2eee4,arm+Z*1.673f,arm+Z*1.673f-Y*.24f,.104f,.192f,16,true);
                var cam=arm+Z*1.673f-Y*.296f;
                g.Stem("alloy",0x263844,cam+Y*.075f,cam-Y*.084f,.167f,.148f,16,true);
                g.Surface("polished",0x16232e,18,8,(s,t0)=>cam-Y*(.077f+.144f*Sin(t0*PI*.493f))
                    +Radial(-s*2*PI)*(.148f*Cos(t0*PI*.493f)));
                var f=(Z-Y*.312f).normalized;
                var up=Vector3.Cross(f,X);
                g.Oriented("enamel",0xf5f2e9,arm+Z*.927f+Y*.201f,X*.162f,up*.157f,f*.394f);
                g.Oriented("alloy",0x232e34,arm+Z*.927f+Y*.201f+f*.398f,X*.132f,up*.126f,f*.023f);
                g.Oriented("enamel",0xf4f3ea,arm+Z*.927f+Y*.201f+up*.162f+f*.064f,X*.179f,up*.014f,f*.45f);
                var glass=arm+Z*.927f+Y*.201f+f*.414f;
                g.Stem("polished",0x234455,glass,glass+f*.065f,.093f,.088f,14,true);
                g.Place(node,"Track_Camera_"+index);
                work.Disc(pos.x,pos.y,.285f);
            }
        }
        void InfoScreen(){
            var p=P(332.18f,684.77f);
            details.Box("granite",0xbdbeb8,p+Y*.113f,V(.659f,.223f,2.15f));
            details.Box("alloy",0x384248,p+Y*1.934f,V(.315f,3.547f,1.884f));
            details.Box("enamel",0x14222b,p+Y*2.162f+X*.176f,V(.076f,2.906f,1.795f));
            for(int i=0;i<3;i++)for(int j=0;j<5;j++){
                var q=p+Y*(2.162f+(j-2)*.552f)+X*.219f+Z*((1-i)*.538f);
                var u=Z*.268f;var v=Y*.275f;
                details.Quad("led",0x183243,q+u-v,q-u-v,q-u+v,q+u+v);
            }
            for(int j=0;j<9;j++)details.Box("alloy",0x1e282d,p+Y*(.395f+.117f*j)-X*.166f,V(.039f,.039f,1.202f));
            details.Box("opal",0x9cb7ad,p+Y*.433f+X*.161f,V(.014f,.021f,.129f));
            work.Rect(331.58f,683.33f,332.77f,686.21f);
            // Replace the old generic glass (which reflected fictitious rooms)
            // with an unlit modular sports display below the existing metal letters.
            for(int i=0;i<20;i++)for(int j=0;j<8;j++){
                var mid=P(CX+(i-9.5f)*.575f,857.663f,3.289f+(j+.5f)*.535f);
                var u=X*.2865f;var v=Y*.2665f;
                details.Quad("led",0x132238,mid-u-v,mid+u-v,mid+u+v,mid-u+v,.84f+.07f*Sin(3*i+j*7));
            }
            // Narrow bases also fit between lane 8 and the inside of the south arc.
            foreach(float x in new[]{398.95f,406.85f}){
                details.Box("granite",0xaaa99e,P(x,857.752f,.138f),V(.903f,.306f,.287f));
                work.Disc(x,857.762f,.545f);
            }
        }
        void WalkGrades(){
            // Erase legacy court obstructions first. Restore tree trunks and
            // apparatus after setting the vertical grades of the new surfaces.
            work.Rect(314.65f,653.33f,498.64f,654.79f,-9);
            work.Rect(497.22f,639.52f,498.74f,654.9f,-9);
            work.Rect(455.44f,653.37f,457.15f,860.72f,-9);
            work.Rect(445.27f,836.14f,457.04f,860.79f,-9);
            work.Rect(453.69f,853.67f,467.85f,861.01f,-9);
            work.Rect(314.1f,859.21f,456.76f,860.92f,-9);
            work.Rect(315.1f,653.82f,386.99f,691.03f,-9);
            work.Rect(West,835.14f,354.72f,859.27f,-9);
            work.Rect(ReturnX,652.02f,375.56f,ExerciseLine,29);
            work.Rect(329,ExerciseLine+.01f,ApronX,696.19f,19);
            var entry=Curve(ExerciseTurn,-1);
            work.Rect(ApronX,652.02f,entry.x,entry.y,29);
            work.Rect(ApronX,entry.y,383.89f,664.13f,29);
            work.Rect(345.6f,683.69f,348.28f,686.13f,19);
            work.Rect(345.6f,829.9f,348.28f,832.19f,19);
            work.Rect(453.84f,683.6f,456.21f,686.13f,-9);
            work.Rect(453.84f,829.9f,456.21f,832.19f,-9);
            for(int i=0;i<=152;i++){
                float t=PI*i/152f;
                work.Strip(Edge(t,1,-.13f),SouthEdge(t),.65f,5,.014f);
                Vector2 a=Edge(t,-1,-.18f),b=NorthEdge(t);
                work.Strip(a,b,.63f,5,.014f);
                if(t>1.91f && t<=CornerN && b.y>661)
                    work.Strip(Q(b.x,655),b,.684f,29);
            }
            void SetBack(float x,Vector3 move){
                work.Disc(x,640,1.15f,-9);
                work.Disc(x+move.x,640-move.z,.546f);
            }
            SetBack(317,CedarMove);SetBack(328,CamphorMove);
            foreach(float z in new[]{656f,664f,672f,840f,848f,856f})work.Disc(317,z,.542f);
            foreach(float z in new[]{696f,798f})work.Rect(451.39f,z-2.76f,461.77f,z+2.76f,17);
            work.Rect(473.31f,638.7f,476.69f,640.17f,13);
            work.Rect(West+.41f,638.7f,CourtDivider-.4f,640.1f,13);
            // The strip between the booth and the access reader is the only passage.
            work.Rect(464.88f,GateZ-1.127f,475.26f,GateZ+1.157f,61);
            work.Rect(465.39f,843.183f,469.02f,846.77f);
            work.Rect(466.53f,846.39f,467.99f,847.19f);
            work.Rect(466.53f,848.31f,467.99f,849.13f);
            work.Rect(328.71f,661.746f,349.68f,662.29f);
            work.Rect(336.84f,664.91f,349.68f,665.47f);
            foreach(float x in new[]{352f,356f,360f})work.Rect(x-.69f,660.46f,x+.69f,663.56f);
            foreach(float x in new[]{362f,366f,370f})
                foreach(float d in new[]{-.81f,.81f})
                    foreach(float z in new[]{658.38f,662.38f})work.Disc(x+d,z,.299f);
            work.Rect(372.77f,657.53f,375.65f,658.17f);
            work.Rect(ApronX,711,CX-Outer,805,5);
            work.Rect(CX+Outer,711,CX+Outer+Buffer,805,5);
            GymRoadGrades();
            RingRoad();RearStand();OutsideRail();
            foreach(var (a,b) in collision)work.Strip(a,b,.294f);
        }
        public void Build(){
            RetireOriginals();
            Court();SportsFences();GrassEdges();WalkGrades();
            WildPitch();Wall();CameraMasts();InfoScreen();
            details.Place(Add("田径场 · 转角路缘、出入口与竖屏",zone),"Athletics_Entries");
        }
    }
}
