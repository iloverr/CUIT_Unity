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

    public static void SportUpdate(){
        var scene=EditorSceneManager.OpenScene(main);
        var campus=GameObject.Find("常州信息职业技术大学").transform;
        const string group="16 天健楼与球场";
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
        random=new System.Random(40193);
        var work=new CampusRevision(w,null);
        work.GymVerge();
        InitShrubs();
        work.CourtCorner();
        var mood=Camera.main.GetComponent<CampusEvening>();
        if(mood&&mood.luminaires)UnityEngine.Object.DestroyImmediate(mood.luminaires.gameObject);
        EveningLighting(campus,campus.Find(SurveyGroup),w.data);
        fly.landscaping=fly.landscaping.Take(original).Concat(w.patches).ToArray();
        EditorUtility.SetDirty(fly);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,main))throw new Exception(main);
        AssetDatabase.SaveAssets();
        BlockBefore();
    }

    sealed partial class CampusRevision {
        public void GymVerge(){
            var room=w.campus.GetComponentsInChildren<MeshFilter>().Single(f=>f.sharedMesh&&f.sharedMesh.name=="Sports_Rest").transform;
            FacultyBlock(room);
            RoundReturns();
            PrintFront();

            var g=new GardenMesh();
            var t=Frame("天健楼 · 南侧草坪",505.125f,786.54f);
            Block(g,"lawn",0x8ca75e,0,.05f,0,66.25f,.19f,12.16f);
            foreach(int s in new[]{-1,1}){
                Block(g,"kerb",0xb8b7ac,s*33.095f,.07f,0,.14f,.19f,12.2f);
                Block(g,"kerb",0xb8b7ac,0,.07f,s*6.05f,66.05f,.19f,.14f);
            }
            g.Place(t,"Gym_SouthGrass",false);
            w.Rect(472.01f,780.46f,538.24f,792.62f,145);
            w.Disc(478.418f,789.048f,.36f);
            w.Disc(481.699f,790.298f,.43f);
            Parking();
        }

        void Parking(){
            const float left=474.4f,right=519.2f,pitch=2.8f,back=807.61f;
            var g=new GardenMesh();
            var t=Frame("青教北墙 · 透水车位与截水沟",500,800);
            Vector3 P(float x,float z,float h)=>V(x-500,h,800-z);
            float Grade(float z)=>.117f+(z-802)*.012f;
            void Flat(string key,int tint,float x0,float x1,float a,float b,float h,float h2){
                g.Quad(key,tint,P(x0,a,h),P(x1,a,h),P(x1,b,h2),P(x0,b,h2));
            }
            void Paint(string key,int tint,float x0,float x1,float a,float b,float lift)
                =>Flat(key,tint,x0,x1,a,b,Grade(a)+lift,Grade(b)+lift);
            Flat("asphalt",0x696b6e,left,right,799.27f,799.74f,.012f,.148f);
            Flat("asphalt",0x696b6e,left,right,799.74f,801.74f,.148f,.12f);
            Block(g,"iron",0x293139,-3.2f,.049f,-1.88f,right-left,.14f,.3f);
            foreach(float z in new[]{801.74f,802.02f})
                Block(g,"alloy",0x85898a,-3.2f,.119f,800-z,right-left,.018f,.028f);
            for(int k=0;k<640;k++)
                Block(g,"iron",0x8c9193,left-500+.035f+.07f*k,.119f,-1.88f,.025f,.016f,.245f);
            Paint("granite",0xb2b3a8,left,right,802,back,0);
            Block(g,"kerb",stone,-3.2f,.071f,800-back,right-left,.26f,.14f);
            foreach(float x in new[]{left,right})
                Block(g,"kerb",stone,x-500,.057f,-4.81f,.11f,.255f,5.7f);
            for(int i=0;i<=16;i++){
                float x=left+pitch*i;
                Paint("roadPaint",white,x-.068f,x+.068f,802.05f,807.53f,.006f);
                if(i==16)break;
                for(int j=0;j<16;j++){
                    float z=802.05f+j*.34f;
                    for(int k=0;k<6;k++){
                        float u=x+.24f+k*.46f;
                        Paint("lawn",((k+5*j+i)%3==0)?0x788457:0x69734b,u-.158f,u+.158f,z+.044f,z+.255f,.002f);
                    }
                }
                Paint("roadPaint",white,x,x+.39f,802.05f,802.15f,.006f);
                Paint("roadPaint",white,x+2.41f,x+pitch,802.05f,802.15f,.006f);
                foreach(float dx in new[]{.62f,2.18f}){
                    float u=x+dx;
                    Block(g,"rubber",0x383939,u-500,.239f,-6.59f,.72f,.145f,.16f);
                    foreach(float offset in new[]{-.21f,.21f})
                        Block(g,"enamel",0xf8c04b,u-500+offset,.253f,-6.59f,.14f,.125f,.168f);
                }
            }
            w.Rect(left,799.36f,right,799.72f,78);
            w.Rect(left,799.72f,right,801.99f,134);
            for(int i=0;i<12;i++){
                float z=802+i*.5f;
                w.Rect(left,z-.04f,right,Min(z+.46f,back),RoundToInt(1000*Grade(z+.2f)));
            }
            g.Place(t,"Gym_Parking");
        }

        public void CourtCorner(){
            // Replace the two former tennis slabs and the nearest northern basketball bay.
            bool Replace(Vector3 p)=>p.z<640 && (p.x<340 || p.x<361.8f && p.z<598.4f);
            w.Change(66,(slot,p,c)=>!Replace(p));
            w.Change(108,(slot,p,c)=>!Replace(p));
            w.Change(106,(slot,p,c)=>p.y<.016f||!Replace(p));
            var t=Frame("球场西端 · 双网球场与小楼前院",338,598);
            var g=new GardenMesh();
            Vector3 P(float x,float z,float h=.042f)=>V(x-338,h,598-z);
            void Surface(string key,int tint,float x0,float x1,float z0,float z1,float h){
                g.Quad(key,tint,P(x0,z0,h),P(x1,z0,h),P(x1,z1,h),P(x0,z1,h));
            }
            Surface("court",0x4d9d88,314.5f,362,555,598.4f,.042f);
            Surface("slab",0xc2bfb7,314.5f,339.75f,598.4f,639.34f,.072f);
            for(float x=317;x<339.7f;x+=3.24f)
                Surface("joint",0x918d85,x,x+.023f,598.4f,639.34f,.074f);
            for(float z=600;z<639;z+=3.24f)
                Surface("joint",0x918d85,314.5f,339.75f,z,z+.023f,.074f);
            w.Rect(314.84f,555.34f,361.95f,598.4f,42);
            w.Rect(314.84f,598.4f,339.75f,638.93f,72);
            // Finish the paving around the existing deciduous tree by the perimeter.
            var trunk=P(316.768f,634.892f,.073f);
            g.Box("kerb",stone,trunk+Y*.05f,V(2.3f,.12f,2.3f));
            g.Box("gardenSoil",0x775836,trunk+Y*.065f,V(2.01f,.114f,2.01f));
            w.Disc(316.768f,634.892f,.44f);
            foreach(float x in new[]{327f,350f}){
                const float z=577.4f;
                Surface("court",0x4689b6,x-7.05f,x+7.05f,z-14.55f,z+14.55f,.046f);
                foreach(float dx in new[]{-7,-5.25f,0,5.25f,7}){
                    float depth=dx==0?7.82f:14.53f;
                    Surface("paint",white,x+dx-.049f,x+dx+.049f,z-depth,z+depth,.051f);
                }
                foreach(float dz in new[]{-14.5f,-7.82f,7.82f,14.5f}){
                    float span=Abs(dz)>8?7:5.25f;
                    Surface("paint",white,x-span,x+span,z+dz-.046f,z+dz+.046f,.052f);
                }
                foreach(float dx in new[]{-8.3f,8.3f}){
                    var p=P(x+dx,z);
                    g.Box("paintedSteel",0x235583,p+Y*.124f,V(.51f,.246f,.5f));
                    g.Stem("paintedSteel",0x2a6792,p,p+Y*1.37f,.073f,.073f,12,true);
                }
                SportsYard.SportNet(g,P(x-8.3f,z),P(x+8.3f,z),1.2f);
                g.Beam("enamel",white,P(x-8.3f,z,1.23f),P(x+8.3f,z,1.23f),.051f,.079f);
                w.Strip(new Vector2(x-8.35f,z),new Vector2(x+8.35f,z),.19f);
            }
            g.Place(t,"Courts_WestEnd");
            g=new GardenMesh();
            void Fence(float x,float z,float x2,float z2){
                var a=P(x,z);var b=P(x2,z2);
                int n=CeilToInt(Vector3.Distance(a,b)/2.95f);
                SportsYard.SportNet(g,a,b,3);
                for(int i=0;i<=n;i++){
                    var p=Vector3.Lerp(a,b,(float)i/n);
                    g.Stem("paintedSteel",0x22563e,p,p+Y*3.035f,.053f,.053f,8,true);
                    g.Box("paintedSteel",0x254f3e,p+Y*.063f,V(.2f,.158f,.2f));
                }
                w.Strip(new Vector2(x,z),new Vector2(x2,z2),.21f);
            }
            Fence(338.5f,555,338.5f,598.4f);
            Fence(362,555,362,598.4f);
            Fence(314.5f,598.4f,332.35f,598.4f);
            Fence(335.4f,598.4f,353.35f,598.4f);
            Fence(356.4f,598.4f,362,598.4f);
            Fence(339.75f,598.4f,339.75f,634.1f);
            g.Place(Frame("网球场 · 分隔围网与进出口",338,598),"Courts_Dividers");

            var plants=Frame("球场小楼 · 院侧树带",324,601.8f);
            g=new GardenMesh();
            Block(g,"kerb",stone,0,.138f,0,15,.176f,5.32f);
            Block(g,"lawn",0x849b55,0,.157f,0,14.73f,.16f,5.06f);
            g.Place(plants,"Courts_SidePlanting");
            var src=w.campus.GetComponentsInChildren<MeshFilter>().First(f=>f.sharedMesh&&f.sharedMesh.name=="Camphor_1_Detail").transform.parent;
            foreach(float x in new[]{-4.65f,.2f,4.91f}){
                var tree=UnityEngine.Object.Instantiate(src,plants,false);
                tree.name="小楼侧 · 香樟 "+x;
                tree.localPosition=V(x,.214f,0);
                tree.localRotation=Quaternion.Euler(0,70*x,0);
                tree.localScale=V(.54f,.67f,.52f);
            }
            for(int i=-6;i<=6;i++)Plant(plants,i*1.08f,-1.81f,1.39f,.87f,1.28f,i%4==0?3:1,.21f);
            w.Rect(316.45f,599.1f,331.55f,604.51f);
            CourtHouse();
        }

        void CourtHouse(){
            var t=Frame("球场西南角 · 器材小楼",322,620,-90);
            var g=new GardenMesh();
            void Wing(float x,float width,float depth,float h){
                Block(g,"ashlar",0xe0dacc,x,h*.5f,0,width,h,depth);
                Block(g,"granite",0x9f9c92,x,.223f,0,width+.05f,.35f,depth+.06f);
                Block(g,"renderCoat",white,x,h,0,width+.28f,.21f,depth+.28f);
                Block(g,"flatRoof",0x6a6871,x,h+.105f,0,width+.1f,.082f,depth+.1f);
                foreach(int s in new[]{-1,1}){
                    Block(g,"zinc",0x979699,x+s*(width*.5f+.047f),h+.201f,0,.123f,.221f,depth+.22f);
                    Block(g,"zinc",0x979699,x,h+.201f,s*(depth*.5f+.047f),width,.221f,.123f);
                    var p=V(x,h+.128f,s*depth*.283f);
                    g.Stem("zinc",0xbfbfbd,p,p+Y*.32f,.122f,.122f,12,true);
                    g.Stem("alloy",0xd4d3d1,p+Y*.26f,p+Y*.362f,.221f,.153f,12,true);
                }
            }
            Wing(0,8.48f,10,4.91f);
            foreach(int s in new[]{-1,1}){
                Wing(s*6.12f,3.76f,8.03f,3.69f);
                Glazing(g,s*6.16f,1.09f,-4.04f,1.94f,1.69f,3);
                Glazing(g,s*2.61f,1.09f,-5.025f,2.13f,1.86f,3);
                foreach(float z in new[]{-1.88f,1.88f}){
                    Block(g,"pane",0x8eaebb,s*8.024f,1.92f,z,.062f,1.67f,2.21f);
                    for(int j=-1;j<=1;j++)
                        Block(g,"alloy",steel,s*8.069f,1.92f,z+j*1.09f,.084f,1.702f,.071f);
                    foreach(float y in new[]{1.09f,2.32f,2.76f})
                        Block(g,"alloy",steel,s*8.07f,y,z,.085f,.076f,2.23f);
                }
                Block(g,"alloy",0xbcbdb8,s*3.99f,2.445f,-5.086f,.103f,4.87f,.12f);
            }
            Glazing(g,0,.35f,-5.034f,1.96f,2.74f,2,true);
            Block(g,"granite",stone,0,.142f,-5.78f,3.32f,.16f,1.62f);
            Block(g,"granite",0xc6c2b8,0,.274f,-5.6f,3.02f,.152f,1.24f);
            Block(g,"zinc",0x919191,0,3.27f,-5.725f,3.32f,.13f,1.54f);
            Block(g,"opal",0xffefd8,0,3.181f,-5.53f,1.19f,.06f,.21f);
            // Stacks along two faces, leaving the entrance and the route from the gate clear.
            for(int j=0;j<2;j++)for(int i=0;i<10;i++){
                float x=j==0?i*.62f-3.04f:8.55f;
                float z=j==0?-5.64f:i*.654f-2.86f;
                if(j==0&&Abs(x)<1.92f)continue;
                for(int k=0;k<1+(i*5+j)%3;k++){
                    int c=(i+j*2)%7==0?0x9e4038:((i+k)%3==0?0x20518a:0x286cba);
                    Block(g,"enamel",c,x,.241f+.36f*k,z,.57f,.336f,.56f);
                    Block(g,"enamel",c,x,.405f+.36f*k,z,.598f,.051f,.594f);
                    Block(g,"rubber",black,x,.317f+.36f*k,z-.284f,.213f,.059f,.012f);
                }
            }
            g.Place(t,"Courts_CornerHouse");
            w.Rect(316.96f,615.7f,327.11f,624.3f);
            w.Rect(317.91f,611.94f,326.09f,628.06f);
            w.Rect(327.12f,618.38f,328.62f,621.62f,216);
            w.Rect(327.12f,618.48f,328.22f,621.52f,350);
            w.Rect(318.8f,611.1f,325.2f,611.83f);
            foreach(int s in new[]{-1,1})w.Rect(327.2f,620+s*1.83f,328,620+s*3.56f);
        }
    }
    sealed partial class SportsYard {
        public static void SportNet(GardenMesh g,Vector3 a,Vector3 b,float h)=>Ties(g,a,b,h);
    }
}
