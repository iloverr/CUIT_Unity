using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;

// Batch-only audit. Load the on-disk scene in a clean editor and inspect every reference.
public static partial class CampusBuild {
    public static void Audit(){
        var scene=EditorSceneManager.OpenScene(main);
        var rootObject=GameObject.Find("常州信息职业技术大学");
        var source=JsonUtility.FromJson<Data>(File.ReadAllText(root+"Layout.json"));
        if(source.rows.Length!=398)throw new InvalidDataException("Unexpected source asset count");
        var meshes=rootObject.GetComponentsInChildren<MeshFilter>(true);
        var batches=rootObject.GetComponentsInChildren<CampusInstances>(true);
        int glazedBuildings=0;
        long instances=0,triangles=0;
        foreach(var m in source.rows){
            var original=Read<Mesh>("Meshes/"+m.id+".asset");
            var node=rootObject.GetComponentsInChildren<Transform>(true).Single(t=>t.name==m.name);
            if(!node.gameObject.activeInHierarchy || (node.position-new Vector3(m.x,m.y,m.z)).sqrMagnitude>.00001f)
                throw new Exception("Scene anchor changed "+m.name);
            if(m.kind==2){
                var batch=node.GetComponent<CampusInstances>();
                if(!batch||batch.prototype!=original||!batch.layout||!batch.surface||!batch.enabled||!batch.surface.enableInstancing)
                    throw new Exception("Lost instance group "+m.name);
                instances+=batch.Prepare();
                continue;
            }
            var filter=node.GetComponent<MeshFilter>();
            var r=node.GetComponent<MeshRenderer>();
            var mesh=filter.sharedMesh;
            int pane=Array.IndexOf(m.keys,"pane");
            if(pane>=0 && mesh.GetIndexCount(pane)>0){
                if(!r.sharedMaterials[pane].IsKeywordEnabled("CAMPUS_GLASS"))
                    throw new InvalidDataException("Window shader missing on "+m.name);
                glazedBuildings++;
            }
            bool dormVariant=mesh.name==m.id+"_clearEntry" && source.rows.Skip(26).Take(12).Contains(m);
            bool detailVariant=(m.id=="Building_034"&&mesh.name=="Extended_Building_034_clearEntry")||
                (m.id=="Building_081"&&mesh.name=="Nine_VergeShrubs")||
                (m.id=="Site_003" && mesh.name=="Site_003_approach")||
                (m.id=="Building_034"&&mesh.name==m.id+"_service")||
                (source.rows.Skip(18).Take(5).Contains(m)&&mesh.name==m.id+"_entry");
            bool south=mesh.name==m.id+"_south" && new[]{4,9,10,11,42,45,68,71,73,75,76,81,394}.Contains(Array.IndexOf(source.rows,m));
            bool adjustment=mesh.name==m.id+"_revised" &&
                new[]{3,9,10,11,12,13,14,15,16,26,30,31,39,40,41,42,43,44,45,47,48,49,51,52,53,94,110,63,64,65,66,68,98,99,100,102,103,104,105,106,108,109,113,120,122,224,225,279,281,285,289,290,297}.Contains(Array.IndexOf(source.rows,m));
            bool raised=mesh.name==m.id+"_raised" && Array.IndexOf(source.rows,m) is >=119 and <390;
            bool waterline=mesh.name==m.id+"_waterline"&&new[]{71,74,75,76,77,81,101,102,111,112,394}.Contains(Array.IndexOf(source.rows,m));
            bool cleaned=(mesh.name==m.id+"_dormApproach"&&(m.id=="Building_077"||m.id=="Site_292"))||
                (m.id=="Building_068" && (mesh.name=="Building_068_revised_noTileBenches"||mesh.name=="Building_068_south_noPlazaBenches")) ||
                (m.id=="Building_080" && (mesh.name=="Building_080_noBenches"||mesh.name=="Building_080_noPlanterShrubs")) ||
                (m.id=="Building_002" && mesh.name=="Building_002_noPlanters") ||
                (m.id=="Building_096" && mesh.name=="Building_096_northMoat") ||
                (m.id=="Building_008" && mesh.name=="Building_008_noBlocks");
            bool join=mesh.name==m.id+"_junction"&&JunctionMeshes.Contains(Array.IndexOf(source.rows,m));
            if(mesh!=original && !join && !waterline && !raised && mesh.name!=m.id+"_infill" && !dormVariant && !detailVariant && !adjustment && !cleaned && !south)throw new Exception("Unexpected variant "+m.name);
            if(!r.enabled||r.sharedMaterials.Length!=m.keys.Length)throw new Exception("Missing surfaces "+m.name);
            for(int j=0;j<mesh.subMeshCount;j++){
                if(!r.sharedMaterials[j] || (r.sharedMaterials[j].name!=m.keys[j] &&
                    !(m.id=="Building_042" && m.keys[j]=="photo" && r.sharedMaterials[j].name=="photoLightbox") &&
                    !(m.id=="Building_069" && m.keys[j]=="建筑与植被" && r.sharedMaterials[j].name=="verge") &&
                    !((m.keys[j]=="glass"||m.keys[j]=="pane") && r.sharedMaterials[j].name==m.keys[j]+"_"+Family(r.name))))throw new Exception("Material "+m.name+" #"+j);
                triangles+=mesh.GetIndexCount(j)/3;
            }
        }
        foreach(var go in scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true))){
            if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go.gameObject)>0)
                throw new Exception("Missing script "+go.name);
        }
        var paths=AssetDatabase.GetDependencies(main,true);
        foreach(string path in paths){
            if(path.StartsWith("Resources/")||path.StartsWith("Library/"))continue;
            if(!path.StartsWith("Assets/")&&!path.StartsWith("Packages/"))throw new Exception("External dependency "+path);
            if(!AssetDatabase.LoadMainAssetAtPath(path))throw new Exception("Broken asset "+path);
        }
        var cover=rootObject.GetComponentInChildren<CampusSward>();
        if(!cover||!cover.patch||!cover.blades||!cover.blades.enableInstancing||!cover.distribution||
            cover.distribution.format!=TextureFormat.R8||!cover.distribution.isReadable||
            cover.distribution.width!=(CampusWalk.Width+1)/2 ||cover.distribution.height!=(CampusWalk.Depth+1)/2||
            batches.Count(b=>b.botanicalShape&&b.botanicalShape.vertexCount>80)!=2)
            throw new InvalidDataException("Missing close-range vegetation");
        var mats=meshes.SelectMany(m=>m.GetComponent<Renderer>().sharedMaterials).Concat(batches.Select(b=>b.surface))
            .Append(cover.blades).Distinct().ToArray();
        foreach(var mat in mats){
            if(!mat||!mat.shader||ShaderUtil.ShaderHasError(mat.shader))throw new Exception("Invalid material");
            foreach(string prop in mat.GetTexturePropertyNames()){
                var texture=mat.GetTexture(prop);
                if(texture && !(texture is RenderTexture) && !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(texture))
                    && AssetDatabase.GetAssetPath(texture).StartsWith("Assets/") && texture.width==0)
                    throw new Exception("Invalid texture "+mat.name+" "+prop);
            }
        }
        DetailAudit(rootObject.transform,meshes,mats,batches);
        Debug.Log($"CAMPUS_AUDIT glazedBuildings={glazedBuildings} sources={source.rows.Length} buildings={source.rows.Count(t=>t.kind==0)} site={source.rows.Count(t=>t.kind==1)} prototypes={batches.Length} instances={instances} visibleBaseTriangles={triangles} materials={mats.Length} dependencies={paths.Length} missing=0");
        NavigationAudit();
        Check();
    }

    static void DetailAudit(Transform campus,MeshFilter[] shapes,Material[] materials,CampusInstances[] batches){
        if(!campus.Find(GardenName)||!campus.Find(BalconyRoot)||!campus.Find(SurveyGroup))
            throw new InvalidDataException("Missing campus refinements");
        var byId=shapes.Where(m=>m.gameObject.activeInHierarchy&&m.sharedMesh&&m.GetComponent<MeshRenderer>().enabled)
            .ToLookup(m=>m.sharedMesh.name);
        void Require(string id){
            if(byId[id].Count()!=1 || byId[id].First().sharedMesh.vertexCount<3)
                throw new InvalidDataException("Missing or repeated detail "+id);
        }
        foreach(var name in new[]{"Rest_EndWindows","Wendao_Link_0","Wendao_Link_1","Recessed_Glass_Link_0","Recessed_Glass_Link_1","Service_Glass","Service_Hall","Service_Header","Service_Screens",
                "Heart_Plinth","Heart_Verge","Wenhui_Edges","Wenhui_Verge","Wenhui_Drain","North_Display",campus.Find(LakeGroup)?"Site_003_junction":"Site_003_revised","North_Approaches","North_Threshold",
                "Cafe_Fascia","Cafe_Figure","Cafe_Glass","Cafe_Counter","Cafe_Paving","Cafe_Flowers","Dining_Display",
                "Building_047_revised","Building_068_south","South_Asphalt","Rotunda_9","Rotunda_10","Rotunda_11","Training_Steps_9","Training_Steps_10","Training_Steps_11","SideDoor_Tower","SideDoor_East","SideDoor_West","Atrium_Infill","Atrium_North_Infill","Arcade_End","Athletics_Mesh","Athletics_Ground","Athletics_Entries","Meadow_Tufts","Meadow_Floor","Faculty_WhiteWall",
                "Track_Camera_1","Track_Camera_2","Track_Camera_3","Track_Camera_4","Faculty_Landing","Ball_Gate_334","Stand_Left","Stand_Right","Stand_Windows","Athletics_Circuit","Athletics_Outer","Faculty_Barrier","Ball_Gate_475",
                "Gym_SouthGrass","Gym_Parking","Courts_CornerHouse","Courts_WestEnd","Courts_Dividers","Courts_SidePlanting",
                "Building_066_revised","Site_004_revised","Site_006_revised"})Require(name);
        if(campus.Find(LakeGroup)){
            foreach(var id in new[]{"Service_Reveals","Service_WestScreen","Approach_Bridge","Approach_Administration",
                "Approach_Rotunda0","Approach_Rotunda1","Approach_Rotunda2","Approach_TrainingAB","Approach_TrainingBC",
                "Approach_GalleryNorth","Approach_GallerySouth","Shore_Verges"})Require(id);
        }
        // Inspect the meshes in the reloaded scene, including the faces hidden from
        // an aerial tour (locker street face, service entrance, and dorm returns).
        foreach(string key in new[]{"Tianze_BackSteps","Tianze_Bow","Tianze_Dining","Tianze_DiningGlass","Tianze_Lobby","Tianze_LobbyGlass","Staff_Dining","Dining_Green","Sports_Rest","Sports_RestGlass",
                "Library_Hedges","Admin_Atrium","Admin_Spiral","Admin_CourtDoor","Wenbo_Joints","Parcel_Case","Parcel_Doors_Inside",
                "Parcel_Doors_Street","Street_Rail_West","Street_Rail_Middle","Street_Rail_East",
                "West_Shop_Rear_Arc","Print_Soffit","Rest_Wing","Faculty_Green","Cafe_ReturnSign","Entry_Returns_9","Entry_Returns_10","Entry_Returns_11","West_Shops","East_Shops","North_ServiceRow","East_Bridge","Bridge_Banner",
                "South_Walk","South_WalkLights","Market_Glass","West_ShopGlass","Print_Glass","North_DeliveryGlass"})Require(key);
        for(int j=0;j<3;j++){
            Require("Wenbo_Square_"+(j+1));
            if(byId["Wendao_Doors_"+j].Any()||byId["Wendao_South_"+j].Any())
                throw new InvalidDataException("Obsolete south entrance "+j);
            Require("Recessed_Glass_Disc_"+(9+j));
            Require("Street_Third_"+(j+1));
        }
        if(byId["Parcel_Doors_Inside"].Single().transform.forward.z>-.999f ||
           byId["Parcel_Doors_Street"].Single().transform.forward.z<.999f)
            throw new InvalidDataException("Locker delivery and collection faces");
        if(SouthWalk.Width*CampusViews.Scale<1.99f || SouthWalk.Width*CampusViews.Scale>2.01f)
            throw new InvalidDataException("Unexpected footway width");
        for(int j=1;j<=12;j++){
            string name=$"Home_Bins_{j:D2}";Require(name);
            Require(j==9?"Extended_Building_034_clearEntry":$"Building_{j+25:D3}_clearEntry");
            var group=byId[name].Single();
            int sign=j is 9 or 11 or 12?1:-1;
            bool south=j is 3 or 4 or 5 or 6 or 9 or 12;
            var points=group.sharedMesh.vertices.Where(v=>v.y>1.05f).ToArray();
            if(points.Length==0 || points.Any(v=>v.x*sign<4.43f) ||
               group.transform.forward.z*(south?1:-1)<.999f)
                throw new InvalidDataException("Dorm entrance / bins "+j);
        }
        Require("DormNine_Verge");Require("Extended_Residence_09_Hardware");Require("Extended_Residence_09_Linens");
        float Front(string id)=>byId[id].Single().GetComponent<MeshRenderer>().bounds.max.x;
        float Gate(int number)=>byId[$"Home_Bins_{number:D2}"].Single().transform.position.x;
        float Board(int number)=>campus.Find($"公寓 · 连排展示架/{number} 号公寓 · 东山墙").position.x;
        if(Mathf.Abs(Front("Building_033_clearEntry")-Front("Extended_Building_034_clearEntry"))>.001f ||
           Mathf.Abs(Gate(8)-Gate(9))>.001f || Mathf.Abs(Board(8)-Board(9))>.001f)
            throw new InvalidDataException("Dorm 8/9 alignment");
        var order=CampusViews.MenuOrder;
        if(order.Distinct().Count()!=CampusViews.Points.Length ||
           CampusViews.Points[order[0]].id!="laneEast" || CampusViews.Points.Any(v=>(v.eye-v.target).sqrMagnitude<1))
            throw new InvalidDataException("Invalid inspection views");
        Debug.Log($"CAMPUS_STREET width={SouthWalk.Width*CampusViews.Scale:F2}m dorms=12 faces=2 stores=3");
        const string trackText="更快更高更强更团结";
        float previousX=float.NegativeInfinity;
        for(int j=0;j<trackText.Length;j++){
            string id="Track_Letter_"+j;
            Require(id);
            var letter=byId[id].Single();
            int ink=j<2?0x194bc8:j<4?0xe2273b:j<6?TrackOrange:0x00a669;
            Color32 face=((Color)new Color32((byte)(ink>>16),(byte)(ink>>8),(byte)ink,255)).linear;
            if(!letter.sharedMesh.colors32.Any(c=>c.Equals(face)))throw new InvalidDataException("Track lettering colour "+id);
            var box=letter.GetComponent<MeshRenderer>().bounds;
            if(letter.name!=trackText[j].ToString() || box.min.x<=previousX || box.max.y>=2.5f ||
                Vector3.Dot(letter.transform.forward,Vector3.forward)<.95f ||
                box.center.z<CampusViews.At(402.9f,658.35f).z || box.center.z>CampusViews.At(402.9f,657.15f).z ||
                box.center.x<CampusViews.At(389f,639.35f).x || box.center.x>CampusViews.At(417f,639.35f).x)
                throw new InvalidDataException("Track fence lettering "+id);
            previousX=box.max.x;
        }
        for(int j=0;j<4;j++)Require("Heart_Letter"+j);
        for(int j=0;j<5;j++){
            Require($"Building_{18+j:D3}_entry");
            foreach(int dir in new[]{-1,1}){
                string ret=$"Wenbo_Return_{j}_{dir}";
                Require(ret);
                var bounds=byId[ret].Single().sharedMesh.bounds;
                if(bounds.min.y>.05f || bounds.max.y<20 || bounds.min.x>-6)
                    throw new InvalidDataException("Wenbo full-height return "+ret);
            }
            for(int n=0;n<4;n++)Require($"Wenbo_Caps_{j}_{n}");
            foreach(string id in new[]{"Wenbo_Front_","Wenbo_Path_","Wenbo_Roof_","Wenbo_EntryGlass_","Wenbo_Skylight_"})Require(id+j);
        }
        for(int j=0;j<2;j++)
            foreach(string id in new[]{"Wendao_Addition_","Wendao_EastWindows_","Wendao_WindowTrim_"})Require(id+j);
        if(byId.Contains("Athletics_Kiosk"))throw new InvalidDataException("Unexpected exercise pavilion");
        var track=byId["Building_063_revised"].Single().sharedMesh;
        var ovalPosts=byId["Athletics_Mesh"].Single().GetComponent<MeshRenderer>();
        var ballPosts=byId["Building_100_revised"].Single().GetComponent<MeshRenderer>();
        if(track.bounds.size.y>3 || Mathf.Abs(ovalPosts.bounds.max.y-2.5f)>.007f ||
            Mathf.Abs(ballPosts.bounds.max.y-3f)>.007f || campus.GetComponentsInChildren<CampusCourtGate>().Length!=2)
            throw new InvalidDataException("Court heights, moving gates or previous floodlights");
        // Both welded rails must actually end at the tall corner post. Checking
        // bounds alone would miss a small break between the two fence runs.
        var root=CampusViews.At(314.5f,639.35f);
        bool Corner(MeshRenderer mesh,float y){
            var at=mesh.transform.worldToLocalMatrix;
            var point=at.MultiplyPoint3x4(root+Vector3.up*y);
            return mesh.GetComponent<MeshFilter>().sharedMesh.vertices.Any(p=>(p-point).sqrMagnitude<.0081f);
        }
        var outer=byId["Athletics_Outer"].Single().GetComponent<MeshRenderer>();
        if(!Corner(ballPosts,3f)||!Corner(outer,1.91f)||!Corner(outer,.50f))
            throw new InvalidDataException("Court and perimeter do not share the corner post");
        var originalTrack=Read<Mesh>("Meshes/Building_063.asset");
        var ov=originalTrack.vertices;var nv=track.vertices;
        for(int k=0;k<2;k++){
            var baseline=originalTrack.GetTriangles(k);var active=track.GetTriangles(k);
            if(k==0 && baseline.Length!=active.Length)throw new InvalidDataException("Changed rubber footprint");
            if(k==0)for(int i=6;i<active.Length;i++)
                if(ov[baseline[i]]!=nv[active[i]])throw new InvalidDataException("Changed running lane");
        }
        var cedars=campus.Find(SurveyGroup).GetComponentsInChildren<LODGroup>()
            .Where(t=>t.name.StartsWith("雪松 ")).ToArray();
        if(cedars.Length!=190||cedars.Any(t=>t.lodCount!=2||t.GetLODs().Any(lod=>lod.renderers.Length!=1||!lod.renderers[0])))
            throw new InvalidDataException("Incomplete cedar grove");
        Require("Lamps_Optics");Require("Service_Floor");
        var lobby=campus.GetComponentsInChildren<CampusPlanarFinish>();
        if(lobby.Length!=2||lobby.Count(x=>x.floor)!=1||lobby.Any(x=>!x.enabled||x.gameObject.layer!=LayerMask.NameToLayer("TransparentFX")))
            throw new InvalidDataException("Entrance reflection surfaces");
        var posts=shapes.Where(f=>f.name=="临水侧太阳能路灯").ToArray();
        if(posts.Length!=14||posts.Any(f=>!f.GetComponent<MeshRenderer>().sharedMaterials.Any(m=>m.name=="opal")))
            throw new InvalidDataException("Riverside lighting");
        var road=SurveyRoad();
        foreach(var item in posts){
            var p=item.transform.position/CampusViews.Scale;
            var dir=item.transform.forward;
            if(DoorPathDistance(p)<5||DistPath(p-dir*.86f,road.edge)>=DistPath(p,road.edge))
                throw new InvalidDataException("Riverside lamp orientation");
        }
        var dusk=Camera.main.GetComponent<CampusEvening>();
        if(!dusk||!dusk.plinth||!dusk.desk||!dusk.lampField||dusk.lampField.width!=2048||!dusk.luminaires||
            dusk.luminaires.GetComponent<MeshFilter>().sharedMesh.vertexCount<400)throw new InvalidDataException("Evening lights");
        AuditRoadLights(campus,dusk);
        var tubes=byId["Wenbo_TubeRow"].OrderBy(m=>m.transform.position.y).ToArray();
        if(!dusk.wenboGallery||tubes.Length!=4)throw new InvalidDataException("Wenbo gallery lights");
        for(int k=0;k<tubes.Length;k++){
            var row=tubes[k];
            if(row.transform.parent.parent!=dusk.wenboGallery && row.transform.parent!=dusk.wenboGallery)
                throw new InvalidDataException("Unlinked gallery fixture row "+k);
            var y=dusk.wenboGallery.InverseTransformPoint(row.transform.position).y;
            if(Mathf.Abs(y-k*CampusEvening.Storey)>.003f||row.sharedMesh!=tubes[0].sharedMesh)
                throw new InvalidDataException("Misaligned gallery level "+k);
        }
        Debug.Log($"CAMPUS_NIGHT galleryRows={tubes.Length} fixtures={tubes.Length*CampusEvening.WenboBays}");
        var flock=campus.GetComponentInChildren<CampusWater>().swans;
        if(flock==null||flock.Length!=3||flock.Any(t=>!t||!t.GetComponent<MeshRenderer>()))throw new InvalidDataException("Missing wake target");
        for(int n=0;n<3;n++)Require("Lake_Swan_"+n);
        var line=byId["Heart_Plinth"].Single().transform;
        var facade=byId["Service_Header"].Single().transform;
        var between=line.position-facade.position;
        // Keep the sculpture on its original verge across the lane.
        // The two fronts now face each other with a lateral offset.
        if(Vector3.Dot(line.forward,facade.forward)>-.999f ||
           Vector3.Dot(line.forward,between)<0 ||
           Mathf.Abs(line.position.x-CampusViews.At(700.5f,812).x)>.01f ||
           Mathf.Abs(facade.position.x-CampusViews.At(AlignedServiceX,796).x)>.01f)
            throw new InvalidDataException("Check the service counter and sculpture anchors");
        if(batches.Count(b=>b.distantTop && b.distantTop.vertexCount==4)!=2)
            throw new InvalidDataException("Inactive paving LOD");
        var blocks=batches.Single(b=>b.surface.name=="slab_GPU");
        if(blocks.laneTiles!=0||blocks.mosaicTiles<22000)
            throw new InvalidDataException($"Paving count {blocks.laneTiles} {blocks.mosaicTiles}");
        Debug.Log($"CAMPUS_TILE lane={blocks.laneTiles} plaza={blocks.mosaicTiles}");
        int probesUsed=0;
        foreach(var m in materials){
            if(m.shader.name=="Campus/Exterior" && (!m.GetTexture("_ShadeField") || !m.GetTexture("_Detail") || !m.GetTexture("_Weather")))
                throw new InvalidDataException("Surface maps "+m.name);
            if(!m.IsKeywordEnabled("CAMPUS_GLASS")&&!m.IsKeywordEnabled("CAMPUS_METAL")&&m.name!="EntranceGlass")continue;
            var cube=m.GetTexture("_Courts") as Texture2DArray;
            var night=m.GetTexture("_EveningCourts") as Texture2DArray;
            if(!night||night.width!=256||night.depth!=432)throw new InvalidDataException("Evening reflections "+m.name);
            var points=m.GetTexture("_Points");var lookup=m.GetTexture("_Places");
            if(!cube||!points||!lookup||cube.width!=512||points.width<72||cube.depth!=6*points.width||
                lookup.width!=512||m.GetFloat("_UseProbes")<.5f)
                throw new InvalidDataException("Reflection binding missing "+m.name);
            probesUsed++;
        }
        var views=CampusViews.Points;
        if(views.Length<CampusViews.ShortcutCount || views.Select(v=>v.id).Distinct().Count()!=views.Length ||
            views.Any(v=>!float.IsFinite(v.eye.sqrMagnitude+v.target.sqrMagnitude+v.fov)||(v.eye-v.target).sqrMagnitude<.001f))
            throw new InvalidDataException("Invalid camera or duplicate preview ID");
        Debug.Log($"CAMPUS_DETAILS five_wings=5 square_additions=2 cedars={cedars.Length} signFacing=ok closeups={views.Length} reflectiveMaterials={probesUsed}");
    }
}
