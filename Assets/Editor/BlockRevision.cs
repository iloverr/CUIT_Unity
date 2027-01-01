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


    sealed partial class CampusRevision {
        void RoundReturns(){
            for(int j=0;j<3;j++){
                float x=j==2?660:676.5f,z=461.9f+58*j;
                var frame=Frame("实训楼 "+(char)('A'+j)+" · 门厅两侧石墙",x,z,180);
                var g=new GardenMesh();
                // At the outer edge of each jamb the balcony chord is at -0.592.
                // Stop inside that chord and meet the original recessed jamb at 2.245.
                foreach(int s in new[]{-1,1}){
                    Block(g,"ashlar",0xd1ccbf,s*5.69f,2.02f,.922f,1.28f,4.09f,2.646f);
                    w.Rect(x+s*5.04f,z-.4f,x+s*6.35f,z+2.4f);
                }
                g.Place(frame,"Entry_Returns_"+(9+j));
            }

            var sign=Frame("蜜雪冰城 · 侧墙转角店招",865.86f,703.16f,180);
            var panel=new GardenMesh();
            Block(panel,"shopSign",0xc31325,0,4.657f,0,10.706f,1.995f,.278f);
            Block(panel,"shopSign",0xc31325,5.231f,4.657f,.42f,.243f,1.995f,.58f);
            ImportWord(panel,0,0xfff9f3,V(0,3.981f,-.163f),0,1,"ShopLetters.bytes","shopSign");
            Block(panel,"polished",0xbababa,0,5.71f,.014f,10.73f,.102f,.37f);
            Block(panel,"alloy",0xd8d6d2,0,3.643f,-.024f,10.72f,.042f,.299f);
            panel.Place(sign,"Cafe_ReturnSign");
        }

        void PrintFront(){
            var shop=w.campus.GetComponentsInChildren<MeshFilter>().Single(f=>f.sharedMesh&&
                (f.sharedMesh.name=="West_Shop_Rear"||f.sharedMesh.name=="West_Shop_Rear_Arc"));
            CampusCut.ShopCurve(w.Node(42),Prior(42),shop.transform,SouthId(42),false);
            CampusCut.ShopCurve(shop,Read<Mesh>("Gardens/West_Shop_Rear.asset"),shop.transform,"West_Shop_Rear_Arc",true);
            var g=new GardenMesh();
            var frame=Frame("文印店 · 外挑弧廊底板与挑梁",572.9f,796.25f,90);
            const float step=5.1875f;
            for(int i=0;i<64;i++){
                float x=-56.75f+step*i/4,b=x+step/4;
                var p=V(x,3.956f,-.912f-CampusCut.Projection(x));
                var q=V(b,3.956f,-.912f-CampusCut.Projection(b));
                g.Quad("renderCoat",0xe2ded1,p,q,V(b,3.956f,1.19f),V(x,3.956f,1.19f));
                if(i%4!=0)continue;
                float length=1.59f+CampusCut.Projection(x);
                Block(g,"renderCoat",0xd6d1c5,x,3.846f,.76f-length/2,.248f,.23f,length);
            }
            g.Place(frame,"Print_Soffit");
        }

        void FacultyBlock(Transform room){
            // Keep the entrance, rooftop equipment and signs on the same facade as the windows.
            // Retain the south entrance depth while bringing the north face away from the gym.
            w.Change(40,(slot,p,c)=>true,p=>V(505.1f+(p.x-512)*.737f,p.y,
                p.z+.287f*Max(0,841.43f-p.z)),(p,n)=>V(n.x/.737f,n.y,n.z/(p.z<841.43f?.713f:1)).normalized);
            w.Rect(469.51f,812.78f,554.47f,844.72f,111);
            w.Rect(474.44f,822.16f,535.72f,841.65f);
            w.Rect(497.71f,841.55f,512.46f,842.93f);
            w.Rect(536.87f,812.83f,554.4f,843.36f,111);
            w.Disc(554.91f,843.63f,.37f);
            var bed=Frame("青教公寓 · 北侧退距草坪",504.64f,816.42f);
            var g=new GardenMesh();
            Block(g,"lawn",0x8ba65e,0,.054f,0,70.2f,.172f,7.23f);
            foreach(int s in new[]{-1,1})
                Block(g,"kerb",stone,0,.061f,s*3.61f,70.24f,.212f,.114f);
            g.Place(bed,"Faculty_Green",false);
            w.Rect(469.56f,812.81f,539.73f,820.02f,140);
            w.Rect(494.8f,803.34f,525.94f,807.61f,-9);
            room.position=At(553.5f,829.8f);
            room.rotation=Quaternion.Euler(0,-90,0);
            foreach(var tree in room.GetComponentsInChildren<LODGroup>()){
                if(!tree.name.StartsWith("香樟"))continue;
                bool north=tree.transform.localPosition.x>0;
                float tx=north?536.7f:471.85f;
                tree.transform.position=At(tx,816.12f,.138f);
                w.Disc(tx,816.12f,.42f);
                EditorUtility.SetDirty(tree.transform);
            }
            EditorUtility.SetDirty(room);
            var t=Frame("体育部 · 休息室后部与临体育馆低跨",553.5f,829.8f,-90);
            g=new GardenMesh();
            // Adjoining roofs, one continuous building. The original lockers and glass frontage are retained.
            void Volume(float x,float width,float start,float end,float h){
                float depth=end-start,z=(start+end)/2;
                Block(g,"ashlar",0xd7d6cc,x,h/2,z,width,h,depth);
                Block(g,"granite",0x979990,x,.213f,z,width+.03f,.42f,depth+.034f);
                Block(g,"flatRoof",0x737978,x,h+.058f,z,width+.166f,.116f,depth+.067f);
                foreach(int s in new[]{-1,1})
                    Block(g,"zinc",0xa5a7a4,x+s*width/2,h+.123f,z,.123f,.206f,depth+.12f);
                Block(g,"zinc",0xa5a7a4,x,h+.123f,end,width+.065f,.206f,.122f);
            }
            Volume(0,25,4.015f,13.56f,4.05f);
            Volume(16.475f,7.95f,.32f,13.56f,3.28f);
            Block(g,"renderCoat",white,16.475f,3.09f,.18f,7.95f,.4f,.393f);
            Glazing(g,14.1f,.147f,.282f,1.85f,2.62f,2,true);
            Glazing(g,17.84f,.72f,.282f,3.92f,2.04f,4);
            Block(g,"granite",stone,14.1f,.086f,-.11f,2.27f,.15f,.92f);
            Block(g,"granite",stone,17.84f,.65f,.211f,4.08f,.129f,.35f);
            for(int j=0;j<8;j++){
                float x=-10.81f+3.04f*j;
                Block(g,"pane",0x8eacb6,x,1.856f,13.581f,2.31f,1.935f,.069f);
                for(int k=-1;k<=1;k++)
                    Block(g,"alloy",steel,x+k*1.15f,1.856f,13.613f,.064f,1.975f,.053f);
                Block(g,"granite",stone,x,.831f,13.638f,2.44f,.136f,.31f);
            }
            g.Place(t,"Rest_Wing");
            w.Rect(539.84f,809.29f,553.54f,842.41f);
            w.Rect(553.46f,810.11f,556.69f,843.05f,122);
            var path=Frame("休息室 · 入口铺装",555.08f,826.58f);
            g=new GardenMesh();
            Block(g,"slab",0xbab8b1,0,.056f,0,3.2f,.136f,32.92f);
            g.Place(path,"Rest_Entry",false);
        }
    }
}
