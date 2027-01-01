using UnityEngine;
using UnityEditor;
using System;
using static CampusViews;
using static UnityEngine.Mathf;

public static partial class CampusBuild {
    static Mesh FallenLamina(){
        var leaf=new GardenMesh();
        const int sections=9;
        Vector3 Fold(float f,float side){
            float y=-.057f+.082f*Pow(Abs(f*2-1),3)+.025f*Sin(PI*f);
            float edge=Pow(Max(0,Sin(f*PI)),.744f)*(1.21f-.439f*f);
            return V(f*.957f-.45f,y+edge*Abs(side)*(.024f-.027f*Sin(f*6+1.89f*side)),
                side*edge*.174f+.012f*Sin(f*6.29f));
        }
        for(int k=0;k<sections;k++){
            float u=k/(float)sections,v=(k+1f)/sections;
            foreach(int d in new[]{-1,1}){
                var i=Fold(u,0);var j=Fold(v,0);
                var p=Fold(u,d);var q=Fold(v,d);
                float brightness=(d==1?1.03f:.942f)+.093f*Sin(k*11.24f+d);
                if(k==0)leaf.Triangle("litter",0xf6eccd,i,j,q,brightness);
                else if(k==sections-1)leaf.Triangle("litter",0xf6e5b3,i,j,p,brightness);
                else leaf.Quad("litter",0xf7edce,i,j,q,p,brightness);
            }
            leaf.Beam("litter",0xfff9e6,Fold(u,0)+Y*.0039f,Fold(v,0)+Y*.0039f,.008f,.004f);
        }
        leaf.Stem("litter",0xceab7e,V(-.572f,.026f,-.015f),Fold(0,0),.014f,.009f,4);
        return leaf.Save("Ground_FallenLeaf");
    }
    static Mesh FineStems() {
        var flower=new GardenMesh();
        for(int k=0;k<4;k++){
            var dir=Radial(2.4f*k);
            var elbow=Y*F(.14f,.27f)+dir*.041f;
            var apex=Y*F(.298f,.474f)+dir*.082f;
            flower.Stem("litter",0x667229,-Y*.016f,elbow,.008f,.006f,4);
            flower.Stem("litter",0x9c8842,elbow,apex,.006f,.004f,4);
            for(int j=0;j<8;j++){
                float t=j/7f;
                var start=apex+Y*(.083f*t);
                var flare=Radial(j*2.4f)*(.013f-.009f*t);
                flower.Stem("litter",0xffefc3,start,start+flare+.029f*Y,.0071f,.002f,4,true);
            }
        }
        return flower.Save("Ground_Seedhead");
    }
    static void Groundcover(Transform campus,Transform group,CampusFly nav) {
        random=new System.Random(41127);
        foreach(var batch in campus.GetComponentsInChildren<CampusInstances>()){
            switch(batch.prototype.name){
                case "Site_293":batch.botanicalShape=FallenLamina();break;
                case "Site_295":batch.botanicalShape=FineStems();break;
                default:continue;
            }
            EditorUtility.SetDirty(batch);
        }
        // The lawn survey has samples spaced at 1/4 units. Occupy a half-unit cell
        // only when its centre and all eight neighbours are on grass. Reuse the
        // updated footpath/carriageway masks and reject the river, steps and walls.
        var heights=new CampusWalk(nav.elevations,nav.landscaping,nav.removedShrubCells);
        int nx=(CampusWalk.Width+1)/2,nz=(CampusWalk.Depth+1)/2;
        var mask=new byte[nx*nz];
        bool Turf(float x,float z){
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                float u=x+.25f*i,v=z+.25f*j;
                float grade=heights.Height(u,v);
                if(Abs(grade+.009f)<.0001f)continue;
                // The mown shoulder of the northern bend is 14 mm above the
                // base terrain. Its blades must stop before the rubber track.
                if(u>349.2f && u<456.6f && v<859 && v>656 && Abs(grade-.005f)<.0001f &&
                   (u-402.9f)*(u-402.9f)+Pow(v-Clamp(v,711,805),2)>52.7f*52.7f)continue;
                return false;
            }
            return true;
        }
        int cells=0;
        for(int y=1;y<nz-1;y++)for(int x=1;x<nx-1;x++){
            float u=305+x*.5f,v=230+y*.5f;
            if(!Turf(u,v))continue;
            mask[y*nx+x]=(byte)random.Next(1,256);
            cells++;
        }
        if(cells<400000||cells>1050000)throw new InvalidOperationException("Unexpected lawn distribution "+cells);
        var map=new Texture2D(nx,nz,TextureFormat.R8,false,true){name="Mown_Lawn",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        map.SetPixelData(mask,0);map.Apply(false,false);
        var grass=new GardenMesh();
        for(int j=0;j<46;j++){
            var joint=Radial(j*2.4f+F(-.25f,.25f))*Sqrt((j+.31f)/46)*.246f;
            float h=F(.022f,.061f),r=F(.013f,.031f);
            int tint=Pick(0xf9f9d9,0xf2ffe6,0xf0eee0,0xffe7af,0xe5f8d9,0xffedcd);
            for(int k=0;k<3;k++){
                var off=Radial(k*2.243f+j*2.21f+F(-.69f,.69f));
                var foot=joint+off*F(.003f,.017f);
                var bend=foot+Y*(h*.495f)+off*r*.214f;
                var tip=foot+Y*(h*F(.81f,1.26f))+off*r+X*.012f;
                grass.Blade(foot-.008f*Y,bend,tip,Vector3.Cross(off,Y)*F(.0024f,.0045f),tint,F(.762f,1.167f));
            }
        }
        var sprouts=Spot("草坪近景 · 短草与枯叶",group,At(305,230,-.009f)).gameObject.AddComponent<CampusSward>();
        sprouts.patch=grass.Save("Ground_Sprigs");
        sprouts.blades=GardenMesh.Mat("lawnSprigs");
        sprouts.distribution=GardenMesh.Persist(GardenMesh.folder+"Mown_Lawn.asset",map);
        Debug.Log($"CAMPUS_LAWN cells={cells} sprigs={sprouts.patch.vertexCount/5} range={CampusSward.Far}m");
    }
}
