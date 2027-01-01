using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;

public static partial class CampusBuild {
    // The lower zinc shell supports the newly segmented roof. Only remove the old
    // flat top films and narrow strips on the edited copy, never on the source mesh.
    static void ReplaceRoofSkin(MeshFilter target,Entry row,Transform frame,float span) {
        var mesh=target.sharedMesh;
        var v=mesh.vertices;
        var xf=frame.worldToLocalMatrix*target.transform.localToWorldMatrix;
        foreach(string key in new[]{"renderCoat","enamel"}){
            int slot=Array.IndexOf(row.keys,key);
            var original=mesh.GetTriangles(slot);
            var keep=new List<int>(original.Length);
            for(int k=0;k<original.Length;k+=3){
                var p=xf.MultiplyPoint3x4((v[original[k]]+v[original[k+1]]+v[original[k+2]])/3);
                float above=p.y-26.2f+22.25f*Pow(Clamp01(1+p.x/span),2.48f);
                if(p.x>=-span-.002f && p.x<0 && Abs(p.z)<15 && above>.018f && above<.092f)continue;
                keep.Add(original[k]);keep.Add(original[k+1]);keep.Add(original[k+2]);
            }
            int removed=(original.Length-keep.Count)/3;
            if(Abs(removed-(key=="renderCoat"?720:2880))>80)
                throw new InvalidOperationException("Unexpected glazing count "+row.name+" "+removed);
            mesh.SetTriangles(keep,slot,false);
        }
        EditorUtility.SetDirty(mesh);
    }

    static void WenboGlazing(Transform parent,float span,int wing){
        var deck=new GardenMesh();
        var caps=new GardenMesh();
        float pitch=span/80;
        float Top(float u)=>26.2f-22.25f*Pow(Clamp01(u/80),2.48f);
        Vector3 Pt(int n,float z,float up)=>V((n-80)*pitch,Top(n)+up,z);
        for(int n=0;n<80;n++){
            float inner=n<74?2.28f:Opening((n-74)/6f);
            float next=n<74?2.28f:Opening((n-73)/6f);
            // The centre is a continuous weathered maintenance strip with a seam
            // between pans, flanked by two raised flashings and two narrow gutters.
            if(n<74){
                var p=Pt(n,0,.079f);
                var q=Pt(n+1,0,.079f);
                var longAxis=q-p;
                var normal=Vector3.Cross(Z,longAxis).normalized;
                deck.Oriented("enamel",0x777d83,(p+q)*.5f-normal*.024f,longAxis*.4991f,normal*.024f,Z*2.245f,
                    .89f+.056f*Cos(n*3.173f));
                foreach(int sign in new[]{-1,1}){
                    var edge=Z*(sign*2.22f);
                    deck.Beam("frame",0x51575a,p+edge,q+edge,.207f,.136f);
                    deck.Beam("frame",0x949da2,p+edge+Y*.072f,q+edge+Y*.072f,.141f,.032f);
                    var fold=Z*(sign*1.608f);
                    deck.Beam("alloy",0x687076,p+fold,q+fold,.072f,.054f);
                }
                if(n%9==5){
                    var centre=(p+q)*.5f;
                    deck.Oriented("iron",0x444c51,centre+normal*.066f,longAxis*.362f,normal*.084f,Z*.716f);
                    deck.Oriented("frame",0x989e9f,centre+normal*.162f,longAxis*.395f,normal*.034f,Z*.742f);
                    deck.Oriented("enamel",0xb1b7b6,centre+normal*.201f,longAxis*.324f,normal*.012f,Z*.648f);
                    for(int k=-1;k<=1;k++){
                        var pt=centre+longAxis*(k*.184f)+normal*.215f;
                        caps.Beam("frame",0x7d8485,pt-Z*.543f,pt+Z*.543f,.032f,.011f);
                    }
                }
            }
            for(int d=-1;d<=1;d+=2){
                Vector3 A(float z,float dy)=>Pt(n,d*z,dy);
                Vector3 B(float z,float dy)=>Pt(n+1,d*z,dy);
                var a=A(inner,.052f);var b=A(14.64f,.052f);
                var c=B(14.64f,.052f);var e=B(next,.052f);
                if(d>0)deck.RoofRibbon(a,b,c,e,span,0xa9b6c4);
                else deck.RoofRibbon(b,a,e,c,span,0xa9b6c4);
                deck.Quad("zinc",0x86909a,A(14.64f,.047f),A(14.96f,.047f),B(14.96f,.047f),B(14.64f,.047f));
                deck.Beam("frame",0x687780,A(14.825f,.094f),B(14.825f,.094f),.138f,.116f);
                // Crossbars stop exactly at the angled fascia. The longer ribs are
                // clipped as the opening widens to the east.
                caps.Beam("frame",0x89939f,A(inner,.074f),A(14.64f,.074f),.056f,.04f);
                for(int j=0;j<=8;j++){
                    float z=2.28f+j*1.545f;
                    if(z<inner+.004f)continue;
                    float f=next>z?(z-inner)/(next-inner):1;
                    if(f<.02f)continue;
                    var h=A(z,.071f);
                    var last=Vector3.Lerp(h,B(z,.071f),f);
                    // A trapezoidal aluminium pressure cap seated on a dark gasket.
                    var lip=Y*.022f;var dz=Z*.034f;
                    caps.Quad("frame",0x687179,h-dz-Y*.02f,h-dz*.68f+lip,last-dz*.68f+lip,last-dz-Y*.02f);
                    caps.Quad("frame",0x687179,h+dz-Y*.02f,h+dz*.68f+lip,last+dz*.68f+lip,last+dz-Y*.02f);
                    caps.Quad("frame",0x828e99,h-dz*.68f+lip,h+dz*.68f+lip,last+dz*.68f+lip,last-dz*.68f+lip);
                }
            }
            if(n%20!=19)continue;
            var near=Add("铝合金压条 · "+(n/20+1),parent);
            var ribs=caps.Place(near,"Wenbo_Caps_"+wing+"_"+(n/20),false);
            var lod=near.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.57f,new Renderer[]{ribs})});
            lod.RecalculateBounds();
            caps=new GardenMesh();
        }
        deck.Place(Add("弧形采光顶 · 检修带与天沟",parent),"Wenbo_Skylight_"+wing,false);
    }
}
