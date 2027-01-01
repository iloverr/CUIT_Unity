using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {
    sealed partial class CampusRevision {
        void RecyclingBooth(Transform t,GardenMesh g){
            const int pine=0x226b3b,leaf=0x32834b,green=0x327246,lime=0xc0cf77;
            // Fluted sheet siding. The front opening keeps its steel jambs and transom.
            Block(g,"granite",0xa59f93,0,.145f,0,5.36f,.258f,3.72f);
            Block(g,"paintedSteel",pine,0,1.675f,0,5.18f,2.913f,3.42f);
            for(int j=0;j<20;j++)
                Block(g,"paintedSteel",leaf,-.35f+.15f*j,1.691f,-1.747f,.074f,2.931f,.083f);
            for(int s=-1;s<=1;s+=2){
                for(int j=-11;j<=11;j++)
                    Block(g,"paintedSteel",leaf,2.611f*s,1.69f,.147f*j,.074f,2.918f,.072f);
                Block(g,"enamel",green,2.628f*s,1.692f,-1.726f,.124f,2.945f,.135f);
                Block(g,"enamel",green,2.593f*s,3.353f,0,.091f,.521f,3.537f);
                for(int j=0;j<3;j++){
                    var p=V(s*2.661f,3.393f,-1.36f+.707f*j);
                    g.Stem("enamel",white,p,p+X*(s*.08f),.296f,.296f,32,true);
                    var q=p+X*(s*.086f);
                    for(int k=0;k<3;k++){
                        Vector3 Vertex(int l)=>q+Y*(.174f*Cos(l*2*PI/3))+Z*(.174f*Sin(l*2*PI/3));
                        var a=Vertex(k);var b=Vertex(k+1);
                        g.Beam("paintedSteel",green,a,Vector3.Lerp(a,b,.856f),.042f,.051f);
                    }
                }
            }
            Block(g,"enamel",green,0,3.13f,0,5.514f,.13f,3.715f);
            Block(g,"alloy",steel,0,3.22f,.018f,5.276f,.091f,3.44f);
            for(int i=-3;i<=3;i++)
                Block(g,"paintedSteel",green,.858f*i,3.407f,-1.745f,.042f,.541f,.079f);
            for(int i=0;i<4;i++)Block(g,"enamel",leaf,0,3.207f+.152f*i,-1.813f,5.457f,.062f,.066f);
            Label(g,69,white,0,3.209f,-1.865f,"shopSign");
            Block(g,"enamel",0x255d49,-1.516f,1.684f,-1.74f,2.149f,2.874f,.09f);
            Glazing(g,-1.511f,.251f,-1.817f,1.949f,2.534f,2,true);
            Block(g,"granite",0xa69f97,-1.511f,.148f,-2.033f,2.032f,.173f,.483f);
            foreach(float x in new[]{-1.997f,-1.021f}){
                Block(g,"resin",0x263738,x,1.955f,-1.876f,.662f,.923f,.028f);
                for(int k=0;k<5;k++)
                    Block(g,"enamel",k==1?0xdeb45e:white,x,2.292f-.161f*k,-1.898f,.474f+.035f*(k%2),.064f,.02f);
                for(int k=0;k<4;k++)Block(g,"enamel",white,x,1.443f-.038f*k,-1.896f,.576f,.016f,.017f);
            }
            Label(g,70,white,.993f,1.946f,-1.806f,"enamel");
            Label(g,71,white,1.441f,1.569f,-1.806f,"enamel");
            // Striped canvas awning with individual scalloped hems, in front of the shutter.
            foreach(int s in new[]{-1,1}){
                var basePt=V(s*2.525f,2.765f,-1.811f);
                g.Beam("alloy",steel,basePt,basePt+V(0,.083f,-.868f),.041f,.042f);
            }
            Block(g,"alloy",0xcbd1c1,0,3.026f,-1.897f,5.487f,.141f,.169f);
            Block(g,"alloy",white,0,2.856f,-2.661f,5.427f,.056f,.048f);
            const int n=37;
            for(int j=0;j<n;j++){
                float a=(j-n*.5f)*5.39f/n,b=a+5.39f/n;
                int col=(j%2==0)?lime:green;
                var u=V(a,3.049f,-1.928f);var v=V(b,u.y,u.z);
                var m=V(b,2.872f,-2.711f);var p=V(a,m.y,m.z);
                g.Quad("chintz",col,u,v,m,p);
                g.Quad("chintz",col,p,m,v,u,.718f);
                Vector3 Knot(int i)=>Vector3.Lerp(p,m,i/4f);
                Vector3 Hem(int i)=>Knot(i)-Y*(.182f+.047f*Sin(i*.25f*PI));
                for(int k=0;k<4;k++){
                    g.Quad("chintz",col,Knot(k),Knot(k+1),Hem(k+1),Hem(k));
                    g.Quad("chintz",col,Hem(k),Hem(k+1),Knot(k+1),Knot(k),.819f);
                }
            }
            Block(g,"opal",0xfff2cc,0,2.934f,-2.126f,4.943f,.033f,.048f);
            foreach(float x in new[]{2.27f,3.63f}){
                var p=V(x,.115f,-2.925f);
                g.Stem("polished",0xcba869,p,p+Y*.085f,.153f,.105f,16,true);
                g.Stem("polished",0xd6ad63,p+Y*.085f,p+Y*.825f,.028f,.029f,12,true);
                g.Stem("resin",0x323e39,p+Y*.818f,p+Y*.918f,.048f,.047f,12,true);
                w.Disc(834.8f+x,717.355f,.167f);
            }
            Block(g,"chintz",0x43413a,2.95f,.975f,-2.925f,1.329f,.066f,.019f);
            w.Strip(new Vector2(837.07f,717.355f),new Vector2(838.43f,717.355f),.104f);
            w.Rect(832,712.58f,837.56f,716.46f);
        }
    }
}
