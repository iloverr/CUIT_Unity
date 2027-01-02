using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static CampusViews;
using static UnityEngine.Mathf;

// Local +Z faces the reader. All section dimensions are in world metres.
public static class DormDisplays {
    const string Group="公寓 · 连排展示架";
    const string Metal="enamel", Face="DisplayWhite";
    const int Navy=0x10386d;
    const float Top=2.30f, Bottom=.60f, Pitch=1.60f;

    static void Panel(GardenMesh g,float x){
        // Case, rolled edge, face surround and recessed white insert.
        Vector3[] Rim(float inset,float depth){
            float l=x-Pitch*.5f+inset,r=x+Pitch*.5f-inset,b=Bottom+inset,t=Top-inset;
            return new[]{new Vector3(l,b,depth),new Vector3(r,b,depth),
                         new Vector3(r,t,depth),new Vector3(l,t,depth)};
        }
        var last=Rim(.011f,-.079f);
        g.Quad(Metal,Navy,last[3],last[2],last[1],last[0]);
        void Band(float inset,float depth,int color){
            var next=Rim(inset,depth);
            for(int i=0;i<4;i++){
                int j=(i+1)%4;
                g.Quad(Metal,color,last[i],last[j],next[j],next[i]);
            }
            last=next;
        }
        Band(0,-.068f,Navy);
        Band(0,.069f,Navy);
        Band(.012f,.081f,0x174781);
        Band(.087f,.081f,Navy);
        Band(.099f,.069f,0x1e5084);
        Band(.099f,.052f,0x092343);
        g.Quad(Face,0xffffff,last[0],last[1],last[2],last[3]);
    }

    static void Foot(GardenMesh g,float x){
        // Sweep a chamfered rectangular tube down, forward, then back to the shoe.
        var profile=new[]{new Vector2(-.065f,-.045f),new Vector2(.065f,-.045f),
            new Vector2(.075f,-.035f),new Vector2(.075f,.035f),
            new Vector2(.065f,.045f),new Vector2(-.065f,.045f),
            new Vector2(-.075f,.035f),new Vector2(-.075f,-.035f)};
        Vector3[] last=null;
        void Section(float y,float z,float angle){
            var ring=new Vector3[profile.Length];
            for(int i=0;i<ring.Length;i++){
                var p=profile[i];
                ring[i]=new Vector3(x+p.x,y+p.y*Sin(angle),z+p.y*Cos(angle));
            }
            if(last!=null)for(int i=0;i<ring.Length;i++){
                int j=(i+1)%ring.Length;
                g.Quad(Metal,Navy,last[i],last[j],ring[j],ring[i]);
            }
            last=ring;
        }
        Section(Bottom+.01f,0,0);
        for(int i=0;i<=8;i++){
            float a=PI*i/16;
            Section(.43f-.08f*Sin(a),.08f*(1-Cos(a)),a);
        }
        for(int i=0;i<=20;i++){
            float a=PI*i/20;
            Section(.21f+.14f*Cos(a),.08f+.14f*Sin(a),PI*.5f-a);
        }
        Section(.07f,-.105f,-PI*.5f);
        for(int i=1;i<last.Length-1;i++)g.Triangle(Metal,Navy,last[0],last[i],last[i+1]);
        g.Box(Metal,Navy,new Vector3(x,.024f,-.014f),new Vector3(.19f,.048f,.29f));
        g.Box(Metal,Navy,new Vector3(x,Bottom-.018f,0),new Vector3(.19f,.036f,.135f));
    }

    public static void Build(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Run in batch mode");
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Campus.unity");
        var campus=GameObject.Find("常州信息职业技术大学").transform;
        var fly=Camera.main.GetComponent<CampusFly>();
        var marks=fly.landscaping.ToList();
        var old=campus.Find(Group);
        if(old){
            foreach(Transform row in old){
                int i=marks.FindLastIndex(p=>!p.round && p.mm==CampusWalk.Closed &&
                    p.halfSize.y==.34f && (p.center-row.position).sqrMagnitude<.00001f);
                if(i<0)throw new InvalidDataException(row.name);
                marks.RemoveAt(i);
            }
            UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        var white=new Material(GardenMesh.Mat("sign")){name=Face,mainTexture=null};
        GardenMesh.Persist("Assets/Campus/Materials/"+Face+".mat",white);
        var g=new GardenMesh();
        foreach(int s in new[]{-1,1}){
            Panel(g,s*Pitch*.5f);
            Foot(g,s*(Pitch-.15f));
        }
        var pair=g.Asset("DormDisplayPair");
        var root=new GameObject(Group).transform;
        root.SetParent(campus,true);
        void Row(string label,Vector3 anchor,float yaw,int pairs,float width){
            var row=new GameObject(label).transform;
            row.SetParent(root,false);
            row.SetPositionAndRotation(anchor+Vector3.down*.008f,Quaternion.Euler(0,yaw,0));
            for(int i=0;i<pairs;i++){
                var t=new GameObject($"双联展示框 {i+1:00}").transform;
                t.SetParent(row,false);
                t.localPosition=Vector3.right*((2*i+1-pairs)*width);
                t.localScale=new Vector3(width/Pitch,1,1);
                GardenMesh.Place(t,pair.Item1,pair.Item2);
            }
            marks.Add(new CampusWalk.Patch{center=row.position,heading=yaw,
                halfSize=new Vector2(pairs*width+.2f,.34f),mm=CampusWalk.Closed});
        }
        Row("8 号公寓 · 东山墙",At(769,829)+Vector3.right*2,90,6,1.50f);
        Row("9 号公寓 · 东山墙",At(745.5f,787)+Vector3.right*2,90,5,1.60f);
        // Fence at 813, raised footway ends at 811.23. Leave gate apron clear.
        Row("留学生公寓 · 门卫室东侧",At(897,812.25f),0,11,1.60f);
        Row("留学生公寓 · 门禁西侧",At(838.4f,812.25f),0,12,1.55f);
        fly.landscaping=marks.ToArray();
        EditorUtility.SetDirty(fly);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path);
        FlightField.Build();
        Check();
    }

    [MenuItem("Campus/检查公寓展示架")]
    public static void Check(){
        var root=GameObject.Find(Group).transform;
        var fly=Camera.main.GetComponent<CampusFly>();
        var air=new CampusFlight(fly.flightField);
        var walk=new CampusWalk(fly.elevations,fly.landscaping,fly.removedShrubCells);
        if(root.childCount!=4)throw new InvalidDataException(Group);
        foreach(Transform row in root){
            float edge=0;
            foreach(Transform pair in row){
                var bounds=pair.GetComponent<MeshRenderer>().bounds;
                float half=pair.localScale.x*Pitch;
                if(Abs(bounds.size.y-Top)>.001f || Abs(bounds.min.y-row.position.y)>.001f ||
                   (pair.GetSiblingIndex()>0 && Abs(pair.localPosition.x-half-edge)>.001f))
                    throw new InvalidDataException("Display alignment "+row.name);
                edge=pair.localPosition.x+half;
            }
            // Check the inserts and the joints continuously across the run.
            for(float x=-edge+.05f;x<edge;x+=.10f){
                var p=row.position+row.right*x+Vector3.up*CampusWalk.Eye;
                var start=p+row.forward*1.2f;
                var stop=air.Advance(start,-row.forward*2.4f);
                if(walk.Height(727+p.x/Scale,561-p.z/Scale)>-20 || air.Fits(p) ||
                   Vector3.Dot(stop-p,row.forward)<=0 || !air.Fits(stop))
                    throw new InvalidDataException("Display collision "+row.name+" "+p);
            }
            Debug.Log($"DISPLAY_OK {row.name} panels={row.childCount*2} width={edge*2:F2}");
        }
    }
}
