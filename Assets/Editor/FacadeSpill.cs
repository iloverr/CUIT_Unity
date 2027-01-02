using UnityEngine;
using System;
using System.Linq;
using static UnityEngine.Mathf;

public static partial class CampusBuild {
    // Integrate strips cut through the glazing at two heights. This also handles
    // long curtain walls and leaves dark intervals between individual bays.
    // All contributions are precomputed into the existing campus light field.
    static void FacadeSpill(Transform campus, StreetLightField map, Data data) {
        int windows=0, blocks=0;
        float metres=0;
        var filters=campus.GetComponentsInChildren<MeshFilter>().ToLookup(t=>t.name);
        for(int id=0;id<102;id++){
            var row=data.rows[id];
            int slot=Array.IndexOf(row.keys,"pane");
            if(slot<0)continue;
            var filter=filters[row.name].Single();
            var mesh=filter.sharedMesh;
            var verts=mesh.vertices;
            var ns=mesh.normals;
            var indices=mesh.GetTriangles(slot);
            Matrix4x4 local=filter.transform.localToWorldMatrix;
            bool shop=id==41||id==42||id==47||id==48;
            bool home=(id>=26&&id<=37)||id==40;
            bool dining=id>=43 && id<=57;
            bool entrance=id==5||id==7||id==39||id==59||id==88||id==99;
            float size=shop?7.57f:entrance?8.43f:home?5.45f:dining?7.18f:6.52f;
            float energy=shop?.067f:entrance?.078f:home?.019f:dining?.034f:.0256f;
            float warmth=shop?.735f:home?.673f:entrance?.573f:dining?.62f:.429f;
            int before=windows;
            for(int k=0;k<indices.Length;k+=3){
                int a=indices[k], b=indices[k+1], c=indices[k+2];
                var p=local.MultiplyPoint3x4(verts[a]);
                var q=local.MultiplyPoint3x4(verts[b]);
                var r=local.MultiplyPoint3x4(verts[c]);
                if(p.y>2.57f&&q.y>2.57f&&r.y>2.57f)continue;
                var dir=local.MultiplyVector(ns[a]+ns[b]+ns[c]).normalized;
                if(Abs(dir.y)>.216f)continue;
                dir.y=0;
                // Sort by height, so each scan intersects exactly two edges.
                if(p.y>q.y)(p,q)=(q,p);
                if(q.y>r.y)(q,r)=(r,q);
                if(p.y>q.y)(p,q)=(q,p);
                for(int band=0;band<2;band++){
                    float y=band==0?1.307f:2.566f;
                    if(y<p.y||y>=r.y)continue;
                    Vector3 u=Vector3.Lerp(p,r,(y-p.y)/(r.y-p.y));
                    Vector3 v=y<q.y?Vector3.Lerp(p,q,(y-p.y)/(q.y-p.y)):Vector3.Lerp(q,r,(y-q.y)/(r.y-q.y));
                    float width=Vector3.Distance(u,v);
                    if(width<.018f)continue;
                    int n=CeilToInt(width/1.17f);
                    for(int j=0;j<n;j++){
                        var pos=Vector3.Lerp(u,v,(j+.5f)/n);
                        // The service centre foyer already has its own dedicated lighting.
                        if(id==34 && (pos-CampusViews.At(AlignedServiceX,796,2)).sqrMagnitude<89)continue;
                        float variation=.64f+.706f*PerlinNoise(pos.x*.284f+32.2f,pos.z*.284f+44.68f);
                        float flux=variation*energy*width/n*(band==0?1.02f:.819f);
                        map.Lamp(pos+dir*.174f,size,flux,warmth,0,null,dir);
                        windows++;
                        metres+=width/(2*n);
                    }
                }
            }
            if(before<windows)blocks++;
        }
        if(blocks<42 || metres<500)throw new InvalidOperationException("Glazing samples are incomplete");
        Debug.Log($"CAMPUS_FACADE contributions={windows} blocks={blocks} effectiveLength={metres:F1}m");
    }
}
