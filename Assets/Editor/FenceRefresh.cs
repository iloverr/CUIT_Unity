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

    public static void FenceRefresh(){
        var scene=EditorSceneManager.OpenScene(main);
        var campus=GameObject.Find("常州信息职业技术大学").transform;
        const string group="17 围界与实训楼门阶";
        var old=campus.Find(group);
        var fly=Camera.main.GetComponent<CampusFly>();
        int original=fly.landscaping.Length;
        if(old){
            original=int.Parse(old.GetChild(0).name.Split(' ').Last());
            UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        var site=Add(group,campus);
        Add("原有漫游分区 "+original,site);
        var w=new SurveyRepairs(campus,site,JsonUtility.FromJson<Data>(File.ReadAllText(root+"Layout.json")));
        var zone=campus.GetComponentsInChildren<MeshFilter>().Single(f=>f.sharedMesh&&f.sharedMesh.name=="Faculty_WhiteWall").transform.parent;
        new SportsYard(w,zone).RefreshFences();
        new CampusRevision(w,null).DoorStairs();
        fly.landscaping=fly.landscaping.Take(original).Concat(w.patches).ToArray();
        EditorUtility.SetDirty(fly);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,main))throw new Exception(main);
        AssetDatabase.SaveAssets();
        FenceBefore();
    }
    sealed partial class SportsYard {
        void CutResidenceRail(){
            work.Cut(98,zone,BoxLimits(440-CX,-1,CZ-863,558.48f-CX,4,CZ-803.7f),
                BoxLimits(558.46f-CX,-1,CZ-859.86f,558.94f-CX,4,CZ-803.7f),
                BoxLimits(598-CX,-1,CZ-861,1052-CX,4,CZ-859));
        }
        public void RefreshFences(){
            Court(true);
            SportsFences(true);
            CutResidenceRail();
            work.Rect(West+.41f,638.7f,CourtDivider-.4f,640.1f,13);
            work.Strip(Q(CourtDivider,DividerEnd+3.64f),Q(CourtDivider,CourtEnd),.26f);
            work.Rect(CourtDivider-.38f,634.43f,CourtDivider+.38f,637.4f,72);
            // Release the previous wall and fence before applying the new perimeter.
            work.Rect(466.74f,807.62f,559.31f,808.65f,-9);
            work.Rect(466.83f,807.7f,467.83f,WhiteZ-.2f,-9);
            work.Rect(558.08f,807.65f,559.32f,859.55f,-9);
            Wall(true);
            OutsideRail(true);
        }
    }
    sealed partial class CampusRevision {
        const float StepRise=.15f;
        public void DoorStairs(){
            for(int j=0;j<3;j++){
                float x=j==2?660:676.5f,z=461.9f+58*j;
                DiscFront(null,9+j);
                var frame=Frame("实训楼 "+(char)('A'+j)+" · 五级台阶与平台",x,z,180);
                var g=new GardenMesh();
                const float front=-1.18f,run=.406f,width=10.1f,cap=.047f;
                for(int i=0;i<5;i++){
                    float start=front+i*run,end=i==4?2.38f:front+(i+1)*run;
                    float h=.138f+(i+1)*StepRise,mid=(start+end)*.5f;
                    Block(g,"granite",0xb5b1aa,0,(h+.10f-cap)*.5f,mid,width,h-.1f-cap,end-start);
                    Block(g,"slab",0xd2cec6,0,h-cap*.5f,mid-.011f,width,cap,end-start+.022f);
                    Block(g,"joint",0x7a746e,0,h-cap-.007f,start-.002f,width,.013f,.008f);
                    foreach(float d in new[]{.045f,.071f})
                        Block(g,"granite",0x787773,0,h+.0005f,start+d,width-.08f,.002f,.014f);
                    for(int n=-4;n<=4;n++)
                        Block(g,"joint",0x9e9a94,n*width/9,h+.0003f,mid,.009f,.002f,end-start);
                    if(i==4)for(int n=1;n<3;n++)
                        Block(g,"joint",0x9e9a94,0,h+.0003f,Lerp(start,end,n/3f),width,.002f,.009f);
                    w.Rect(x-5.03f,z+start-.022f,x+5.03f,z+Min(2.30f,end+.003f),RoundToInt(1000*h));
                }
                g.Place(frame,"Training_Steps_"+(j+9));
            }
        }
    }
}
