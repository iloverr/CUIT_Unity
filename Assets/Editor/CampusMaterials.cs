using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
using System;
using System.Collections.Generic;
using static CampusViews;

public static partial class CampusBuild {
    const string surfaces="Assets/Campus/Materials/";
    const string probes="Assets/Campus/Light/";
    static IEnumerable<Material> AllSurfaces(){
        foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{"Assets/Campus/Materials"}))
            yield return AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
    }
    static void SetupDetailFinishes(){
        foreach(string key in new[]{"polished","luminous","led","lobbyWall","lobbyTile","lobbyWood","lobbyStone","plumage","opal","limestone","skylight","lawnSprigs","meadow","resin","shopSign","coffeeStone","chintz","screenCase",
            "foyerWall","foyerTile","foyerStone","retailWall","retailWood","retailTile","retailStone","photoLightbox"}){
            string filename=surfaces+key+".mat";
            if(AssetDatabase.LoadAssetAtPath<Material>(filename))continue;
            var result=new Material(Read<Shader>("Campus.shader")){name=key};
            AssetDatabase.CreateAsset(result,filename);
            SetSurface(result);
        }
    }
    static void SetSurface(Material m){
        string key=m.name.Replace("_GPU","");
        // Positions are measured from the same local origin as the actual ceiling lights.
        // x is the lamp height, y the first row, z the spacing, w the illuminance.
        bool foyer=key.StartsWith("foyer"),retail=key.StartsWith("retail");
        m.SetVector("_RoomLighting",foyer?new Vector4(4.017f,1.15f,1.48f,1.06f):
            retail?new Vector4(3.477f,.91f,1.39f,.806f):Vector4.zero);
        if(foyer||retail)key="lobby"+key.Substring(foyer?5:6);
        if(key.StartsWith("glass_"))key="glass";
        if(key.StartsWith("pane_"))key="pane";
        Vector4 grid=Vector4.zero;
        Vector4 profile=new Vector4(1.37f,.78f,.051f,.52f);
        m.DisableKeyword("CAMPUS_GLASS");
        m.DisableKeyword("CAMPUS_WATER");
        m.DisableKeyword("CAMPUS_INTERIOR");
        m.DisableKeyword("CAMPUS_METAL");
        m.DisableKeyword("CAMPUS_FOLIAGE");
        m.SetFloat("_Cutoff",0);
        m.SetTexture("_Weather",Read<Texture2D>("Textures/detail_weather.png"));
        void Part(int style,string map,float metres,float strength,float metal,float gloss,float variation=.08f,float mix=.5f){
            profile=new Vector4(metres,strength,variation,mix);
            m.SetTexture("_Detail",Read<Texture2D>("Textures/detail_"+map+".png"));
            m.SetFloat("_Style",style);m.SetFloat("_Metal",metal);m.SetFloat("_Smooth",gloss);
        }
        void Tile(float w,float h,float gap,float rise=.31f)=>grid=new Vector4(w,h,gap,rise);
        switch(key){
            case "glass":case "pane":
                Part(1,"weather",1,0,.13f,.856f);
                m.EnableKeyword("CAMPUS_GLASS");
                break;
            case "water":case "lake":
                Part(2,"ripples",6,1,0,.82f);
                m.SetFloat("_Pool",key=="water"?1:0);
                m.EnableKeyword("CAMPUS_WATER");
                break;
            case "leaves":
                m.SetFloat("_Cutoff",.292f);
                Part(3,"turf",1,0,0,.21f);m.EnableKeyword("CAMPUS_FOLIAGE");break;
            case "evergreen":
                Part(4,"ceramic",1,0,0,.26f);m.EnableKeyword("CAMPUS_FOLIAGE");break;
            case "meadow":
                Part(36,"turf",1,0,0,.088f);m.EnableKeyword("CAMPUS_FOLIAGE");break;
            case "lawnSprigs":
                Part(35,"turf",1,0,0,.115f);m.EnableKeyword("CAMPUS_FOLIAGE");
                m.enableInstancing=true;break;
            case "blades":case "sedge":case "litter":
                Part(21,"turf",1,0,0,.13f);m.EnableKeyword("CAMPUS_FOLIAGE");
                m.SetColor("_Tint",key=="blades"?new Color(.98f,.916f,.75f):Color.white);break;
            case "gardenSoil":case "mulch":Part(5,"asphalt",1.14f,1.37f,0,.06f);break;
            case "verge":Part(29,"turf",3.4f,.77f,0,.137f);break;
            case "lawn":Part(6,"turf",2.9f,.84f,0,.087f);break;
            case "pitch":Part(7,"turf",2.1f,.77f,0,.09f);break;
            case "asphalt":case "asphaltMix":Part(8,"asphalt",1.53f,.93f,0,.129f);break;
            case "paint":case "roadPaint":Part(9,"asphalt",1.53f,.71f,0,.286f);break;
            case "pavers":Part(10,"granite",1.24f,.81f,0,.3f,.115f);Tile(.813f,.597f,.009f);break;
            case "granite":Part(10,"granite",1.24f,.94f,.017f,.34f);break;
            case "slab":Part(10,"granite",1.21f,.86f,.01f,.32f);break;
            case "kerb":case "gardenKerb":Part(10,"granite",1.4f,.91f,.006f,.245f);break;
            case "joint":Part(11,"granite",1.2f,.55f,0,.1f);break;
            case "bank":Part(12,"stone",2.23f,1.19f,0,.19f);Tile(1.09f,.44f,.009f);break;
            case "class":case "renderCoat":Part(13,"plaster",1.37f,.82f,0,.125f,.065f);break;
            case "concrete":Part(13,"stone",1.82f,.95f,0,.144f);break;
            case "mosaic":case "dorm":Part(14,"ceramic",.843f,1.05f,.013f,.45f,.083f,.35f);Tile(.236f,.112f,.0044f,.27f);break;
            case "ceramic":Part(14,"ceramic",.843f,1.07f,.02f,.48f,.068f,.4f);Tile(.341f,.171f,.004f);break;
            case "tactile":case "bricktile":Part(14,"ceramic",.841f,.94f,.012f,.318f,.04f,.33f);break;
            case "skylight":Part(34,"ceramic",1.725f,.083f,.115f,.655f,.038f,.112f);break;
            case "polished":Part(15,"brushed",.547f,.238f,.919f,.92f,.031f,.20f);break;
            case "resin":Part(37,"paint",.642f,.113f,.032f,.864f,.012f,.046f);break;
            case "shopSign":Part(38,"paint",1.059f,.246f,.094f,.553f,.03f,.26f);break;
            case "coffeeStone":Part(14,"ceramic",1.65f,.42f,.014f,.447f,.071f,.103f);break;
            case "chintz":Part(27,"rubber",.607f,.583f,0,.138f,.077f,.112f);break;
            case "screenCase":Part(15,"brushed",1.43f,.67f,.67f,.585f,.069f,.45f);break;
            case "luminous":Part(30,"paint",1,.05f,0,.31f);break;
            case "led":Part(31,"paint",1,.03f,0,.19f);break;
            case "lobbyWall":Part(13,"plaster",1.6f,.47f,0,.195f,.028f);break;
            case "lobbyTile":Part(14,"ceramic",.807f,.21f,.015f,.795f,.044f,.16f);Tile(.581f,.581f,.0035f,.145f);break;
            case "lobbyWood":Part(17,"timber",1.115f,.54f,.018f,.46f,.082f);break;
            case "lobbyStone":Part(10,"granite",1.435f,.32f,.02f,.632f,.045f);break;
            case "zinc":Part(15,"brushed",.956f,.78f,.5f,.593f,.038f);Tile(1.43f,2.2f,.007f,.214f);break;
            case "alloy":Part(15,"brushed",.956f,.91f,.696f,.692f);break;
            case "iron":Part(15,"brushed",.713f,.87f,.66f,.41f);break;
            case "frame":Part(15,"brushed",.956f,.68f,.613f,.74f);break;
            case "copper":case "metalType":Part(15,"brushed",.956f,.686f,.715f,.756f);break;
            case "paintedSteel":Part(15,"paint",.94f,.69f,.31f,.65f);break;
            case "enamel":Part(15,"paint",.932f,.682f,.125f,.59f);break;
            case "opal":Part(33,"paint",.57f,.092f,0,.36f,.024f);break;
            case "plumage":Part(32,"paint",.294f,.19f,0,.243f,.026f,.13f);break;
            case "cotton":Part(27,"rubber",.441f,.52f,0,.119f,.067f,.11f);break;
            case "condenser":Part(28,"paint",.729f,.46f,.173f,.488f,.043f,.32f);break;
            case "flatRoof":Part(16,"stone",2.23f,.87f,.02f,.21f,.11f);Tile(2.16f,2.16f,.016f);break;
            case "timber":Part(17,"timber",1.82f,.94f,.013f,.41f,.12f);break;
            case "felt":Part(18,"rubber",.85f,.48f,0,.118f);Tile(1.12f,6,.014f,.14f);break;
            case "bark":case "palmStem":Part(19,"wood",1.74f,1.17f,0,.101f);break;
            case "solar":Part(20,"paint",.934f,.32f,.425f,.774f);break;
            case "photoLightbox":
                m.SetTexture("_MainTex",GardenMesh.Mat("photo").GetTexture("_MainTex"));
                Part(39,"paint",1,.099f,.013f,.33f);break;
            case "sign":case "photo":case "parasol":case "laneNumbers":
                Part(22,"paint",1,.11f,.014f,.29f);
                if(key=="sign")m.SetFloat("_Cutoff",.36f);break;
            case "epdm":case "rubber":case "court":Part(23,"rubber",.85f,.92f,0,.137f);break;
            case "limestone":Part(10,"stone",1.703f,.763f,.009f,.238f,.06f);break;
            case "ashlar":Part(10,"stone",2.23f,.875f,.028f,.32f,.075f);Tile(1.214f,.796f,.009f);break;
            case "masonry":Part(24,"stone",2.23f,1.017f,.01f,.235f,.095f);Tile(.889f,.443f,.0085f);break;
            case "rock":Part(25,"stone",1.9f,1.12f,.01f,.2f);Tile(.36f,.248f,.009f);break;
            case "schist":Part(10,"stone",2.11f,1.1f,0,.193f);break;
            case "perimeterBrick":Part(26,"stone",1.74f,1.29f,0,.13f,.075f);Tile(.25f,.074f,.0078f,.39f);break;
            default:Part(0,"plaster",1.37f,.73f,0,.205f);break;
        }
        if(key.StartsWith("lobby"))m.EnableKeyword("CAMPUS_INTERIOR");
        if(key=="resin" || key=="skylight" || key=="alloy" || key=="frame" || key=="polished" || key=="copper" || key=="metalType" || key=="zinc")
            m.EnableKeyword("CAMPUS_METAL");
        if(m.IsKeywordEnabled("CAMPUS_METAL") || m.IsKeywordEnabled("CAMPUS_GLASS")){
            var lit=AssetDatabase.LoadAssetAtPath<Texture2DArray>(probes+"CourtyardLight.asset");
            if(lit){
                m.SetTexture("_Courts",lit);
                var night=AssetDatabase.LoadAssetAtPath<Texture2DArray>(probes+"EveningLight.asset");
                if(night)m.SetTexture("_EveningCourts",night);
                m.SetTexture("_Places",AssetDatabase.LoadAssetAtPath<Texture2D>(probes+"ProbeSelection.asset"));
                m.SetTexture("_Points",AssetDatabase.LoadAssetAtPath<Texture2D>(probes+"ProbeCentres.asset"));
                m.SetFloat("_UseProbes",1);
            }
        }
        m.SetVector("_Grid",grid);m.SetVector("_Surface",profile);
        var field=AssetDatabase.LoadAssetAtPath<Texture2D>(probes+"CampusShade.asset");
        if(field)m.SetTexture("_ShadeField",field);
        EditorUtility.SetDirty(m);
    }
    static string Family(string name){
        if(name.StartsWith("出入口门玻璃"))return "门厅";
        if(name.Contains("图书馆"))return "图书馆";
        if(name.Contains("公寓"))return "公寓";
        if(name.Contains("天健楼")||name.Contains("行政")||name.Contains("文枢楼"))return "青绿幕墙";
        if(name.Contains("食堂")||name.Contains("天泽")||name.Contains("天润")||name.Contains("商业")||name.Contains("商铺"))return "店面";
        if(name.Contains("门卫")||name.Contains("门禁")||name.Contains("大门")||name.Contains("岗亭"))return "岗亭";
        if(name.Contains("工业"))return "工业楼";
        return "教学区";
    }
    static void Windows(GameObject campus){
        var values=new Dictionary<string,(string,float,float,float,float)>{
            {"图书馆",("#9bb8c6",.469f,.112f,.51f,.139f)},
            {"公寓",("#a7b9bc",.324f,.394f,1,.184f)},
            {"青绿幕墙",("#65aba8",.438f,.079f,0,.141f)},
            {"店面",("#b5ced2",.381f,.084f,0,.128f)},
            {"岗亭",("#91acbd",.326f,0,0,.117f)},
            {"工业楼",("#91acbd",.419f,.193f,.88f,.142f)},
            {"门厅",("#acc9d7",.38f,0,0,.088f)},
            {"教学区",("#a2bdcc",.393f,.238f,1,.159f)}
        };
        var cache=new Dictionary<string,Material>();
        foreach(var r in campus.GetComponentsInChildren<MeshRenderer>()){
            var materials=r.sharedMaterials;bool altered=false;
            for(int j=0;j<materials.Length;j++){
                string baseKey=materials[j].name.Split('_')[0];
                if(baseKey!="pane"&&baseKey!="glass")continue;
                var family=Family(r.name);string key=family=="教学区"?baseKey:baseKey+"_"+family;
                if(!cache.TryGetValue(key,out var m)){
                    var path=surfaces+key+".mat";
                    m=AssetDatabase.LoadAssetAtPath<Material>(path);
                    if(!m){
                        m=new Material(GardenMesh.Mat(baseKey)){name=key};
                        AssetDatabase.CreateAsset(m,path);
                    }
                    var (tint,reflect,blinds,curtains,rough)=values[family];
                    ColorUtility.TryParseHtmlString(tint,out var c);
                    m.SetColor("_GlassFilm",c);
                    m.SetVector("_Glazing",new Vector4(reflect,blinds,curtains,rough));
                    cache.Add(key,m);EditorUtility.SetDirty(m);
                }
                materials[j]=m;altered=true;
            }
            if(altered){r.sharedMaterials=materials;EditorUtility.SetDirty(r);}
        }
        Debug.Log($"CAMPUS_GLAZING {cache.Count} pane and curtain-wall materials across {values.Count} building families");
    }
    public static void Finish(){
        var scene=EditorSceneManager.OpenScene(main);
        var campus=GameObject.Find("常州信息职业技术大学");
        Windows(campus);
        foreach(var m in AllSurfaces())SetSurface(m);
        RenderSettings.sun.transform.rotation=Quaternion.Euler(36.5f,-47f,0);
        RenderSettings.sun.intensity=1.112f;
        RenderSettings.sun.color=new Color(1,.954f,.881f);
        var sky=AssetDatabase.LoadAssetAtPath<Material>(probes+"Daylight.mat");
        if(!sky){
            sky=new Material(Read<Shader>("CampusSky.shader")){name="Daylight"};
            AssetDatabase.CreateAsset(sky,probes+"Daylight.mat");
        }
        sky.SetTexture("_Vapour",Read<Texture2D>("Textures/detail_weather.png"));
        sky.SetVector("_SunDir",-RenderSettings.sun.transform.forward);
        RenderSettings.skybox=sky;
        EditorUtility.SetDirty(sky);
        RenderSettings.sun.shadowNormalBias=.32f;
        RenderSettings.sun.shadowBias=.021f;
        RenderSettings.fogDensity=.000359f;
        RenderSettings.fogColor=new Color(.773f,.827f,.876f);
        var water=campus.GetComponentsInChildren<MeshRenderer>().Single(r=>r.sharedMaterial.name=="lake");
        water.gameObject.layer=4;
        if(!water.TryGetComponent<CampusWater>(out _))water.gameObject.AddComponent<CampusWater>();
        var cam=Camera.main;
        if(!cam.TryGetComponent<CampusLens>(out var lens))lens=cam.gameObject.AddComponent<CampusLens>();
        lens.response=Read<Shader>("CampusLens.shader");
        lens.contactStrength=1.026f;
        cam.allowHDR=true;
        SetupNavigation(campus,cam);
        EditorUtility.SetDirty(lens);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,main))throw new Exception("Surface save failed");
        Audit();
    }
}
