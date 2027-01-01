"""Rebuild just the eight metal glyph shapes, in metres in the sign's local frame."""
from fontTools.pens.basePen import BasePen
from fontTools.ttLib import TTFont
import shapely as sh
from shapely.geometry import Polygon,Point
from pathlib import Path
import struct, math, sys
out=Path(sys.argv[1])/'Assets/Editor/SiteData/Letters.bytes'
class Paths(BasePen):
    def _moveTo(self,p): self.q=[p]
    def _lineTo(self,p): self.q.append(p)
    def _qCurveToOne(self,b,c):
        a=self.q[-1]
        n=max(2,min(12,round(math.sqrt(math.dist(b,[(x+y)/2 for x,y in zip(a,c)])*.46))))
        for i in range(1,n+1):
            t=i/n
            self.q.append(tuple((1-t)**2*x+2*(1-t)*t*y+t*t*z for x,y,z in zip(a,b,c)))
    def _closePath(self):self.loops.append(self.q)
font=TTFont('C:/Windows/Fonts/msyhbd.ttc',fontNumber=0)
glyphs=font.getGlyphSet()
with out.open('wb') as stream:
    for ch in '因为常信所以自信':
        pen=Paths(glyphs);pen.loops=[]
        glyphs[font.getBestCmap()[ord(ch)]].draw(pen)
        base=sh.symmetric_difference_all([sh.make_valid(Polygon(r)) for r in pen.loops])
        l,b,r,t=base.bounds
        g=sh.affinity.translate(base,-(l+r)/2,-b)
        s=1.31/max(t-b,r-l)
        g=sh.affinity.scale(g,xfact=s,yfact=s,origin=(0,0)).simplify(.00075)
        g=sh.orient_polygons(g.buffer(.002,quad_segs=2))
        bevel=.009
        flat=g.buffer(-bevel,join_style='mitre',mitre_limit=2.1)
        triangles=[]
        for part,mode in ((flat,0),(g-flat,1),(g,2)):
            for t in sh.get_parts(sh.constrained_delaunay_triangles(part)):
                if t.area<1e-10:continue
                pts=list(sh.orient_polygons(t,exterior_cw=mode!=2).exterior.coords)[:3]
                def z(x,y):
                    if mode==0:return -.09
                    if mode==2:return .09
                    return -.09+bevel-min(bevel,g.boundary.distance(Point(x,y)))
                triangles.append((mode,[(x,y,z(x,y)) for x,y in pts]))
        for p in sh.get_parts(g):
            for ring in sh.get_rings(p):
                coords=ring.coords
                for (x,y),(u,v) in zip(coords,coords[1:]):
                    a=(x,y,-.09+bevel);b=(u,v,-.09+bevel);c=(u,v,.09);d=(x,y,.09)
                    triangles.extend([(3,[a,b,c]),(3,[a,c,d])])
        print(ch, len(triangles),len(sh.get_parts(g)))
        stream.write(struct.pack('<i',len(triangles)))
        for mode,pts in triangles:
            stream.write(struct.pack('<B9f',mode,*sum([list(p) for p in pts],[])))
