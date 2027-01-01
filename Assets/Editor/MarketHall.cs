using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {
    sealed partial class CampusRevision {

        // Glass and fittings face west, directly below the surveyed lightbox.
        void Market(Transform t,GardenMesh g){
            w.Cut(94,t,BoxLimits(-2.271f,-.14f,1.001f,2.272f,3.782f,2.324f));
            const int blue=0x2a67a5, rust=0xd64732;
            var glass=new GardenMesh();
            FitOut(g,-9.789f,-5.258f,1.963f,6.706f,.13f,3.594f,0x8daec5);
            FitOut(g,-5.258f,9.79f,1.963f,6.706f,.13f,3.594f,0xe2d9bc);
            Block(g,"retailStone",white,0,3.573f,1.127f,19.73f,.104f,2.214f);
            for(int j=-1;j<=1;j++)
                Block(g,"opal",0xfff6da,j*5.69f,3.501f,1.244f,4.934f,.027f,.127f);
            DisplayWindow(g,glass,-7.514f,.146f,2.079f,4.361f,3.551f,4,true);
            DisplayWindow(g,glass,-3.695f,.14f,2.075f,2.996f,3.548f,3);
            DisplayWindow(g,glass,6.006f,.14f,2.075f,7.427f,3.548f,6);
            DisplayWindow(g,glass,.026f,.145f,2.041f,4.336f,3.555f,4,true,true);
            foreach(int s in new[]{-1,1}){
                float x=.027f+s*1.629f;
                Block(g,"shopSign",rust,x,1.266f,1.966f,1.076f,.103f,.013f);
                Block(g,"shopSign",white,x,1.184f,1.966f,1.076f,.028f,.012f);
                Block(g,"enamel",0xb5b5a6,x+s*.537f,1.899f,2.088f,.146f,3.469f,.271f);
                Block(g,"paintedSteel",steel,x+s*.494f,3.073f,2.02f,.073f,.787f,.116f);
                Block(g,"granite",0x887e6f,x+s*.551f,.356f,2.06f,.187f,.477f,.344f);
            }
            Block(g,"rubber",0x73504a,.026f,.141f,2.894f,2.09f,.023f,1.568f);
            Block(g,"enamel",0xdee4dd,.026f,2.879f,1.963f,4.34f,.218f,.168f);
            Block(g,"resin",0x172027,.024f,2.87f,1.861f,.243f,.096f,.066f);
            // Counter with an illuminated blue information band and two desktop terminals.
            Block(g,"retailStone",blue,-7.49f,.663f,4.42f,3.469f,1.067f,.664f);
            Block(g,"retailTile",white,-7.49f,1.201f,4.423f,3.543f,.113f,.749f);
            Block(g,"retailStone",blue,-7.496f,2.228f,6.56f,3.961f,1.172f,.073f);
            Label(g,12,white,-7.481f,1.972f,6.481f,"shopSign",.783f);
            foreach(float x in new[]{-8.39f,-6.686f}){
                Block(g,"retailStone",black,x,1.417f,4.529f,.111f,.407f,.073f);
                Block(g,"retailStone",steel,x,1.653f,4.497f,.668f,.424f,.092f);
                Block(g,"enamel",blue,x,1.252f,2.006f,.609f,.181f,.025f);
            }
            // Merchandise is geometry, seen both through the entrance and obliquely
            // through the glazing. Preserve a clear approach between the display ends.
            int[] goods={0xd94b31,0x7ba576,0xe6b33d,0x75afc0,0xd37552,0xeee0be,0x6185af,0xa93d23};
            void Display(float x,float z,float width,int columns,int levels,bool drinks){
                float top=levels*.395f+.621f;
                Block(g,"retailWall",0xd0cbc2,x,.14f+top*.5f,z+.341f,width,top,.074f);
                foreach(int side in new[]{-1,1})
                    Block(g,"retailStone",drinks?steel:0x938a74,x+side*width*.5f,.14f+top*.5f,z,.075f,top,.767f);
                Block(g,"retailStone",drinks?blue:rust,x,top-.014f,z,width,.304f,.715f);
                Block(g,"opal",drinks?0xc9e3ef:0xffdda2,x,top-.195f,z-.321f,width-.123f,.043f,.058f);
                for(int k=0;k<levels;k++){
                    float h=.336f+k*.395f;
                    Block(g,"retailStone",white,x,h,z,width,.044f,.702f);
                    Block(g,"retailWood",0xb29351,x,h-.009f,z-.356f,width,.067f,.015f);
                    for(int j=0;j<columns;j++){
                        float stride=(width-.125f)/columns;
                        float u=x+(j+.5f-columns*.5f)*stride;
                        int tint=goods[(j/3+k*5+columns)%goods.Length];
                        float ht=.206f+((k*3+j/2+columns)%5)*.021f;
                        Block(g,"retailWall",white,u,h-.007f,z-.366f,stride*.542f,.039f,.013f);
                        if(drinks){
                            var p=V(u,h+.022f,z-.226f);
                            g.Stem("retailStone",tint,p,p+Y*ht,.078f,.078f,8,true);
                            g.Stem("retailStone",white,p+Y*ht,p+Y*(ht+.049f),.073f,.04f,8,true);
                            g.Stem("retailStone",blue,p+Y*(ht+.049f),p+Y*(ht+.071f),.042f,.042f,8,true);
                        }else{
                            Block(g,"retailStone",tint,u,h+.025f+ht*.5f,z-.135f,stride*.887f,ht,.274f);
                            Block(g,"retailWall",0xfff4e2,u,h+.051f+ht*.64f,z-.275f,stride*.754f,.038f,.01f);
                        }
                    }
                }
            }
            Display(-3.603f,5.663f,2.924f,13,5,true);
            Display(.245f,6.042f,4.295f,19,5,false);
            Display(4.663f,6.042f,4.119f,19,5,false);
            Display(8.199f,6.037f,2.634f,12,5,true);
            Display(5.313f,3.925f,2.668f,12,3,false);
            Display(8.318f,3.922f,2.62f,12,3,false);
            Block(g,"retailWood",0xdb9a42,-3.69f,.671f,3.75f,2.416f,1.063f,.814f);
            Block(g,"retailTile",white,-3.69f,1.211f,3.75f,2.489f,.093f,.871f);
            Block(g,"alloy",black,-3.184f,1.46f,3.788f,.548f,.468f,.171f);
            Block(g,"shopSign",0x607f8d,-3.184f,1.464f,3.689f,.489f,.395f,.028f);
            PorchGlass(t,glass,"Market_Glass");
            // Both sides of the automatic opening have physical side panes.
            w.Rect(1119.34f,793.25f,1120.34f,812.75f);
            w.Rect(1118.431f,805.56f,1119.29f,806.83f);
            w.Rect(1118.45f,802.06f,1122.58f,803.94f,132);
        }
    }
}
