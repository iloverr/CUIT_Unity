using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {

    sealed partial class Waterline {
        // A low planted margin along existing pale stone. Probe cross-sections
        // from the bank, stopping at the first path instead of a fixed offset.
        void DryBanks(Vector2[][] rings) {
            var floor=CurrentWalk();
            float H(Vector2 p)=>floor.Height(p.x,p.y);
            bool Clear(Vector2 p,float radius){
                if(Abs(H(p)+.009f)>.001f)return false;
                for(int j=0;j<12;j++){
                    float a=j*PI/6;
                    if(Abs(H(p+new Vector2(Cos(a),Sin(a))*radius)+.009f)>.001f)return false;
                }
                return true;
            }
            var grove=w.campus.Find(GardenName).GetComponentsInChildren<MeshFilter>()
                         .Where(t=>t.sharedMesh&&t.sharedMesh.name.StartsWith("Camphor_")).ToLookup(t=>t.sharedMesh.name);
            (Mesh,Material[]) Existing(string id){
                var m=grove[id].First();
                return (m.sharedMesh,m.GetComponent<MeshRenderer>().sharedMaterials);
            }
            var stems=w.campus.GetComponentsInChildren<LODGroup>()
                  .Where(t=>t.size*t.transform.lossyScale.y>3.6f)
                  .Select(t=>new Vector2(727+t.transform.position.x/Scale,561-t.transform.position.z/Scale)).ToList();
            int trees=0,shrubs=0,patches=0;
            var t=Frame("水岸 · 白砖步道退界绿化");
            var g=new GardenMesh();
            random=new System.Random(24649);
            var margin=new List<Vector2>();
            foreach(var ring in rings){
                for(int i=0;i<ring.Length;i++){
                    var a=ring[i];var b=ring[(i+1)%ring.Length];
                    var p=(a+b)*.5f;
                    if(Bridge(p)||p.y<231||p.x>1151)continue;
                    var along=(b-a).normalized;var outwards=new Vector2(along.y,-along.x);
                    bool western=p.x<532;
                    bool groveSite=western||p.x>1103||p.y>650&&p.y<674&&p.x<1062;
                    if(groveSite && F()<(western?.24f:.13f)){
                        var u=p+outwards*F(3.3f,6.98f);
                        if(Clear(u,1.49f)&&!stems.Any(v=>(u-v).sqrMagnitude<35.8f)){
                            int j=random.Next(5);
                            var crown=Spot("滨水香樟 "+(++trees),t,Plan(u,0),F(0,360));
                            float d=F(.613f,.898f);
                            crown.localScale=V(d,F(.751f,.962f),d*F(.89f,1.06f));
                            DetailPair(crown,Existing("Camphor_"+j+"_Detail"),Existing("Camphor_"+j+"_Far"),.157f,.0047f);
                            Footing(g,Plan(u,0),.707f,trees);
                            w.Disc(u.x,u.y,.523f);
                            stems.Add(u);
                        }
                    }
                    if(i%2!=0||F()>.72f)continue;
                    float off=1.67f;
                    for(;off<10.4f;off+=.22f){
                        float h=H(p+outwards*off);
                        if(Abs(h+.009f)>.001f)break;
                    }
                    float edge=H(p+outwards*off);
                    if(edge<.09f||edge>.145f||off<2.97f||off>=10.4f)continue;
                    var centre=p+outwards*(off-1.04f);
                    if(!Clear(centre,.69f)||margin.Any(v=>(centre-v).sqrMagnitude<7.1f))continue;
                    margin.Add(centre);
                    int color=F()<.17f?3:1;
                    for(int j=-1;j<=1;j++){
                        var u=centre+along*(j*.84f)+outwards*F(-.21f,.16f);
                        if(!Clear(u,.63f)||stems.Any(v=>(u-v).sqrMagnitude<1.69f))continue;
                        float q=F(.78f,1.11f);
                        Shrub(t,color,Plan(u,.003f),V(q,q*F(.311f,.54f),q*.86f),F(0,360));
                        shrubs++;
                        for(int k=0;k<9;k++){
                            var v=u+along*F(-.47f,.47f)+outwards*F(.37f,.66f);
                            if(!Clear(v,.159f))continue;
                            g.Spray(Plan(v,.003f),X*.118f,Z*.113f,Y,Pick(0x566832,0x73843a,0x8c994c),1,.81f);
                            patches++;
                        }
                    }
                }
            }
            g.Place(t,"Shore_Verges",false);
            Debug.Log($"CAMPUS_VERGES trees={trees} shrubs={shrubs} sprays={patches}");
        }
    }
}
