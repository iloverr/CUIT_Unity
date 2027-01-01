using UnityEngine;
using static UnityEngine.Mathf;

public static partial class CampusBuild {
    sealed partial class CafeCourt {
        // Standalone LED array on the north side of the first dining hall forecourt.
        // Local -Z looks across the plaza towards the main pedestrian approach.
        void PlazaDisplay(){
            const float cx=822,cz=714.51f,pitch=.87f,y=7.352f;
            var t=LocalFrame("一食堂广场 · 面向广场的独立信息屏",work.site,cx,cz);
            var g=new GardenMesh();
            const int bezel=0x555c61,frame=0xa09f9b;
            const string metal="screenCase";
            foreach(float x in new[]{-4.181f,4.181f}){
                var basePt=V(x,.087f,0);
                g.Stem("granite",0x928e83,basePt,basePt+Y*.085f,.738f,.703f,28,true);
                g.Stem(metal,0x939696,basePt+Y*.085f,basePt+Y*.186f,.657f,.653f,28,true);
                g.Stem(metal,0xb4b5b2,basePt+Y*.186f,basePt+Y*3.391f,.546f,.546f,36,true);
                g.Stem("alloy",0x858789,basePt+Y*2.976f,basePt+Y*3.092f,.572f,.579f,32,true);
                g.Box(metal,frame,V(x,3.118f,0),V(1.325f,.204f,1.073f));
                for(int i=0;i<10;i++){
                    float angle=i*.2f*PI;
                    var bolt=basePt+V(.607f*Cos(angle),.188f,.607f*Sin(angle));
                    g.Stem("alloy",0x7b848b,bolt,bolt+Y*.053f,.029f,.029f,6,true);
                }
                work.Disc(cx+x,cz,.723f);
            }
            // Dark, idle modules. No invented content on the screen.
            g.Box(metal,bezel,V(0,y,0),V(15.485f,8.248f,.731f));
            for(int i=0;i<16;i++)for(int j=0;j<9;j++){
                var p=V((i-7.5f)*pitch,y+(j-4)*pitch,-.384f);
                var a=X*(pitch*.497f);var b=Y*(pitch*.497f);
                g.Quad("led",0x192733,p-a-b,p-a+b,p+a+b,p+a-b,Rand(.866f,.947f));
            }
            for(int s=-1;s<=1;s+=2){
                g.Box(metal,0xb7b5af,V(0,y+s*4.051f,-.393f),V(15.546f,.259f,.154f));
                g.Box(metal,0xc8c6bf,V(s*7.363f,y,-.402f),V(.796f,7.841f,.155f));
                g.Box("alloy",0x9d9b96,V(0,y+s*4.148f,0),V(15.572f,.099f,1.009f));
                g.Box("alloy",0x797c77,V(s*7.761f,y,0),V(.071f,8.24f,.979f));
                g.Box("alloy",0x898e8e,V(s*7.382f,y-.901f,-.522f),V(.401f,1.493f,.136f));
                g.Box("opal",0xeeeae0,V(s*7.382f,y-.901f,-.613f),V(.283f,1.316f,.091f));
                g.Box(metal,frame,V(0,y+s*2.873f,.522f),V(14.122f,.154f,.144f));
            }
            // Access panels, cooling grilles, fixings and a cable trunk on the back.
            for(int i=-4;i<=4;i++){
                float x=1.552f*i;
                for(int j=-2;j<=2;j++){
                    var b=V(x,y+j*1.55f,.397f);
                    g.Box(metal,0x525d63,b,V(1.529f,1.531f,.078f));
                    foreach(float k in new[]{-.532f,.532f})g.Box("alloy",0x858987,b+V(-.741f,k,.051f),V(.047f,.132f,.042f));
                    g.Box(metal,0x232a2d,b+V(.661f,0,.052f),V(.038f,.143f,.037f));
                    if(j%2!=0)continue;
                    for(int k=0;k<6;k++)g.Box(metal,0x30383b,b+V(0,k*.057f+.177f,.041f),V(.723f,.028f,.023f));
                }
                if(i%2==0)g.Box(metal,frame,V(x+.176f,y,.506f),V(.113f,7.937f,.122f));
            }
            g.Box(metal,0x384145,V(0,y-3.365f,.535f),V(13.988f,.196f,.198f));
            g.Place(t,"Dining_Display");

        }
    }
}
