using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using System;
using System.Collections.Generic;
using System.Linq;
using static CampusViews;
using static UnityEngine.Mathf;

public static partial class CampusBuild {
    // Red and green represent illuminance from warm and cool fittings. B and A
    // encode the energy-weighted horizontal direction, preserving the response
    // of the stone, leaf and plaster normals without one extra pass per lamp.
    sealed class StreetLightField {
        const int width=2048;
        const float pitch=920f/width;
        readonly Vector4[] energy=new Vector4[width*width];
        readonly List<Vector3> verts=new List<Vector3>(),normals=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<Color32> colors=new List<Color32>();
        readonly List<int> indices=new List<int>();
        public int count;
        public void Lamp(Vector3 source,float radius,float strength,float warmth,float halo,Color? emission=null,Vector3 facing=default){
            if(halo>0){
                var tint=emission??Color.Lerp(new Color(.745f,.872f,.978f),new Color(1,.731f,.412f),warmth);
                int k=verts.Count;
                for(int i=0;i<4;i++){
                    verts.Add(source);colors.Add(tint);normals.Add(Vector3.up*halo);
                    uv.Add(new Vector2(i==0||i==3?-1:1,i<2?-1:1));
                }
                indices.Add(k);indices.Add(k+1);indices.Add(k+2);
                indices.Add(k);indices.Add(k+2);indices.Add(k+3);
            }
            count++;
            float x=source.x/pitch+width*.5f-.5f;
            float y=source.z/pitch+width*.5f-.5f;
            float r=radius/pitch;
            for(int j=Max(0,FloorToInt(y-r));j<=Min(width-1,CeilToInt(y+r));j++)
                for(int i=Max(0,FloorToInt(x-r));i<=Min(width-1,CeilToInt(x+r));i++){
                    float dx=(x-i)*pitch,dz=(y-j)*pitch;
                    float q=(dx*dx+dz*dz)/(radius*radius);
                    if(q>1)continue;
                    float light=strength*(1-q)*(1-q)/(1+5.16f*q);
                    if(facing!=Vector3.zero) {
                        // A window throws light outwards. Reduce it quickly behind the
                        // wall, and at grazing angles on either side of a doorway.
                        float toPavement=-dx*facing.x-dz*facing.z;
                        light*=Clamp01(.74f+toPavement*.93f)
                              *(.33f+.67f*Clamp01((.78f+toPavement)/Sqrt(1+dx*dx+dz*dz)));
                    }
                    float inv=1/Sqrt(dx*dx+dz*dz+Max(.35f,source.y*source.y));
                    energy[i+j*width]+=new Vector4(warmth,1-warmth,dx*inv,dz*inv)*light;
                }
        }
        public void Store(Transform area){
            var tex=new Texture2D(width,width,TextureFormat.RGBA32,true,true){
                name="StreetLights",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp,anisoLevel=4
            };
            var data=tex.GetRawTextureData<Color32>();
            for(int i=0;i<energy.Length;i++){
                var e=energy[i];
                float w=.5f/Max(.0001f,e.x+e.y);
                data[i]=new Color(e.x,e.y,.5f+w*e.z,.5f+w*e.w);
            }
            tex.Apply(true,false);
            var lamps=new Mesh{name="Lamps_Optics"};
            lamps.SetVertices(verts);lamps.SetNormals(normals);lamps.SetColors(colors);lamps.SetUVs(0,uv);lamps.SetTriangles(indices,0);
            var bounds=lamps.bounds;bounds.Expand(8);lamps.bounds=bounds;
            string file=GardenMesh.folder+"Lamps_Optics.mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(file);
            if(!mat){
                mat=new Material(Read<Shader>("Lantern.shader")){name="Lamps_Optics"};
                AssetDatabase.CreateAsset(mat,file);
            }
            var mount=Spot("路灯与庭院灯 · 暮景光晕",area,Vector3.zero);
            mount.position=Vector3.zero;mount.rotation=Quaternion.identity;
            var mesh=GardenMesh.Persist(GardenMesh.folder+lamps.name+".asset",lamps);
            var renderer=GardenMesh.Place(mount,mesh,new[]{mat},false);
            renderer.receiveShadows=false;
            var mood=Camera.main.GetComponent<CampusEvening>();
            if(!mood)mood=Camera.main.gameObject.AddComponent<CampusEvening>();
            mood.lampField=SaveLight(tex);mood.luminaires=renderer;
            mood.desk=area.GetComponentsInChildren<MeshFilter>().Single(f=>f.sharedMesh.name=="Service_Header").transform;
            mood.plinth=area.GetComponentsInChildren<MeshFilter>().Single(f=>f.sharedMesh.name=="Heart_Plinth").transform;
            EditorUtility.SetDirty(mood);
            Debug.Log($"CAMPUS_LIGHTS fittings={verts.Count/4} lightPools={count}");
        }
    }

    static void EveningLighting(Transform campus,Transform area,Data data) {
        var map=new StreetLightField();
        // The old lamps are grouped with rails and benches. Read the actual diffuser
        // vertices and their exported colours, excluding the pole, bracket and cap.
        void Imported(int index,int r,int g,int b,float lo,float hi,int n,float radius,float strength,float warmth,float halo) {
            var obj=Original(campus,data.rows[index]);
            var model=obj.sharedMesh;
            var vertices=model.vertices;
            var col=model.colors32;
            int count=0;
            Vector3 sum=Vector3.zero;
            for(int k=0;k<vertices.Length;k++){
                var c=col[k];
                if(c.r!=r||c.g!=g||c.b!=b)continue;
                var p=obj.transform.TransformPoint(vertices[k]);
                if(p.y<lo*Scale || p.y>hi*Scale)continue;
                sum+=p;
                if(++count==n){
                    map.Lamp(sum/n,radius,strength,warmth,halo);
                    sum=Vector3.zero;count=0;
                }
            }
            if(count!=0)throw new InvalidOperationException("Partial lamp survey "+index);
        }
        Imported(68,255,226,154,5.46f,7.72f,42,14.6f,.674f,.72f,1.72f);
        foreach(int i in new[]{68,80})Imported(i,239,235,216,7.042f,7.152f,24,15.46f,.724f,.197f,1.26f);
        // The four high masts now support cameras. They no longer illuminate the field.
        map.Lamp(At(467.3f,847.75f,2.8f),6.88f,.634f,.48f,.62f);
        foreach(var f in campus.GetComponentsInChildren<MeshFilter>()){
            var t=f.transform;
            switch(f.sharedMesh.name){
                case "SolarPost":
                case "GardenBollard":
                    // Only the diffuser submesh is enamel on these two fittings.
                    var r=f.GetComponent<MeshRenderer>();
                    var mats=r.sharedMaterials;
                    for(int i=0;i<mats.Length;i++)if(mats[i].name=="enamel")mats[i]=GardenMesh.Mat("opal");
                    r.sharedMaterials=mats;
                    if(f.sharedMesh.name=="SolarPost"){
                        var bulb=t.TransformPoint(V(0,5.456f,-.86f));
                        if(t.parent.name==RoadLightGroup){
                            // White LED head with a forward-throw lens. Keep the
                            // visible source on the diffuser and bias light onto the lane.
                            map.Lamp(bulb,12.76f,.32f,.172f,1.19f,Color.white);
                            map.Lamp(bulb-2.32f*t.forward,18.95f,.562f,.172f,0);
                        }else map.Lamp(bulb,15.34f,.737f,.36f,1.16f);
                    }
                    else map.Lamp(t.TransformPoint(Y*.48f),3.4f,.286f,.91f,.387f);
                    break;
                case "Heart_Column0":case "Heart_Column2":
                    map.Lamp(t.TransformPoint(Y*3.536f),9.85f,.906f,.23f,1.776f);break;
                case "Plaza_Mast":map.Lamp(t.TransformPoint(Y*12.592f),28.9f,.729f,.316f,2.105f);break;
            }
        }
        // Spill from the service counter onto the steps and adjacent paving.
        map.Lamp(At(AlignedServiceX-1.698f,ServiceZ+.972f,1.917f),1.4f,0,0,.653f,new Color(.069f,.205f,.592f));
        foreach(float x in new[]{AlignedServiceX-2.8f,AlignedServiceX,AlignedServiceX+2.8f})
            map.Lamp(At(x,ServiceZ+2.23f,3.18f),5.22f,.457f,.747f,0);
        for(int j=0;j<5;j++){
            var tip=EastTip(j);
            map.Lamp(tip.pos+Quaternion.Euler(0,tip.turn,0)*V(Throat(j)+.891f,3.41f,0)*Scale,7.2f,.55f,.461f,0);
        }
        for(int j=0;j<2;j++)map.Lamp(At(AdditionEnd+.49f,AdditionCenter(j),3.62f),6.92f,.54f,.421f,0);
        // Low indirect light on the two faces of the north gate and the enamel
        // characters in front of the colonnade. No luminous lettering in daylight.
        for(int j=-2;j<=2;j++)
            foreach(float z in new[]{257.79f,264.23f})
                map.Lamp(At(791+3.93f*j,z,3.43f),7.96f,.562f,.522f,0);
        var motto=campus.Find(GardenName).GetComponentsInChildren<MeshFilter>()
            .Single(f=>f.sharedMesh.name=="Motto_0").transform.parent;
        for(int j=-1;j<=1;j++)
            map.Lamp(motto.TransformPoint(V(4.7f*j,2.013f,-1.68f)),7.77f,.784f,.484f,0);
        // West-facing tea and coffee counters, canopy lamps and the apron.
        foreach(float z in new[]{704.58f,707.17f,709.7f,712.44f,715.2f,717.91f,719.24f}){
            map.Lamp(At(860.09f,z,3.04f),7.64f,.32f,.68f,0);
            map.Lamp(At(863.22f,z,3.09f),4.95f,.406f,.693f,0);
        }
        map.Lamp(At(854.06f,710.63f,3.19f),6.372f,.397f,.471f,0);
        foreach(float z in new[]{716.538f,799.462f})map.Lamp(At(330.14f,z,2.88f),6.3f,.49f,.72f,0);
        map.Lamp(At(331.69f,803.31f,2.639f),5.49f,.66f,.73f,0);
        // Use the actual canopy positions for the new entrances and shop windows.
        // No additional real-time lights are required at night.
        for(int j=0;j<3;j++){
            float x=j==2?660:676.5f,z=461.9f+j*58;
            for(int n=-2;n<=2;n++)
                map.Lamp(At(x+2.2f*n,z+.62f,3.87f),5.8f,.42f,.479f,0);
        }
        foreach(float z in new[]{509f,567f})
            map.Lamp(At(554.69f,z,3.16f),4.62f,.46f,.46f,0);
        foreach(float z in new[]{747.25f,796.25f,814.75f})
            map.Lamp(At(572.94f,z,3.18f),6.119f,.56f,z<760?.384f:.51f,0);
        foreach(float z in new[]{796.26f,800.04f,804.08f,808.49f,811.17f}){
            map.Lamp(At(584.44f,z,3.29f),5.95f,.466f,.452f,0);
            map.Lamp(At(1117.11f,z,3.18f),5.65f,.371f,.585f,0);
        }
        foreach(float x in new[]{1043.7f,1051.02f,1058.82f,1063.8f,1070.33f,1077.22f,1080.14f,1092.85f,1101.48f})
            map.Lamp(At(x,709.71f,3.1f),6.114f,.503f,.273f,0);
        map.Lamp(At(948,850.43f,2.28f),4.31f,.794f,.725f,0);
        map.Lamp(At(948,851.89f,2.28f),3.91f,.559f,.706f,0);
        map.Lamp(At(730.01f,761.67f,3.17f),5.619f,.64f,.514f,0);
        map.Lamp(At(858.62f,730.91f,3.36f),5.865f,.69f,.397f,0);
        map.Lamp(At(857f,723.77f,3.57f),6.11f,.556f,.38f,0);
        map.Lamp(At(833.41f,716.63f,2.74f),4.99f,.459f,.531f,0);
        CampusRevision.RailLights(p=>map.Lamp(At(p.x,p.z,p.y),6.37f,.654f,.56f,0,null,Vector3.forward));
        for(int k=-3;k<=3;k++)
            map.Lamp(At(553.73f,829.8f-3.45f*k,2.18f),4.483f,.413f,.32f,0,null,Vector3.right);
        for(int k=-4;k<=4;k++)
            map.Lamp(At(749.21f,737.08f+3.28f*k,3.061f),7.15f,.484f,.734f,0,null,Vector3.right);
        for(int k=-1;k<=1;k++){
            var p=At(938.34f-2.141f*k,614.46f-2.141f*k,4.106f);
            // A single warm pool on the pavement, cool diffusers on upper levels.
            map.Lamp(p,7.22f,.437f,.571f,.394f);
            for(int level=1;level<=3;level++)
                map.Lamp(At(938.35f-2.141f*k,614.55f-2.141f*k,level==3?18.457f:4.121f+4.9f*level),
                         5.337f,.038f,.119f,.609f);
        }
        for(int j=0;j<3;j++)
            map.Lamp(At(666-j*7.5f,380.625f,2.04f+j*1.44f),7.571f,.393f,.41f,0);
        FacadeSpill(campus,map,data);
        map.Store(area);
        var mood=Camera.main.GetComponent<CampusEvening>();
        if(!mood.wenboGallery)InstallWenbo(campus,mood);
    }
}
