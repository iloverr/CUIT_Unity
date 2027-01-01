"""Geometry-only extrusion for the community service counter and the I-heart-campus plinth.
Run with the project root as the argument. The runtime loads only native meshes."""
from pathlib import Path
from fontTools.pens.basePen import BasePen
from fontTools.ttLib import TTFont
from shapely import affinity
from shapely.geometry import Polygon,Point,box
import shapely as sh
import math,sys,struct
# Quadratic contours; use the same curve sampling as the boulevard sign.
class Paths(BasePen):
    def _moveTo(self,p): self.q=[p]
    def _lineTo(self,p): self.q.append(p)
    def _qCurveToOne(self,b,c):
        a=self.q[-1]; n=max(2,min(10,round(math.sqrt(math.dist(b,[(x+y)/2 for x,y in zip(a,c)])*.31))))
        for i in range(1,n+1):
            t=i/n
            self.q.append(tuple((1-t)**2*x+2*(1-t)*t*y+t*t*z for x,y,z in zip(a,b,c)))
    def _closePath(self):self.loops.append(self.q)
fonts=[TTFont('C:/Windows/Fonts/msyh'+kind+'.ttc',fontNumber=0) for kind in ('','bd')]
def text(s,bold=1):
    f=fonts[bold];glyphs=f.getGlyphSet();cursor=0;parts=[]
    for ch in s:
        glyph=glyphs[f.getBestCmap()[ord(ch)]]
        pen=Paths(glyphs);pen.loops=[];glyph.draw(pen)
        if len(pen.loops):
            parts.append(affinity.translate(sh.symmetric_difference_all([sh.make_valid(Polygon(r)) for r in pen.loops]),cursor,0))
        cursor+=glyph.width+(.043*f['head'].unitsPerEm if ord(ch)>255 else .018*f['head'].unitsPerEm)
    return sh.union_all(parts)
def fit(g,w,h):
    l,b,r,t=g.bounds
    geom=affinity.translate(g,-(l+r)/2,-b)
    return affinity.scale(geom,w/(r-l),h/(t-b),origin=(0,0)).simplify(min(.00073,h*.0016))
def piece(g,depth,bevel):
    g=sh.orient_polygons(g)
    flat=g.buffer(-bevel,join_style='mitre',mitre_limit=1.85) if bevel else g
    mesh=[]
    for part,mode in ((flat,0),(g-flat,1),(g,2)):
        for tri in sh.get_parts(sh.constrained_delaunay_triangles(part)):
            if tri.area<1e-10:continue
            coords=list(sh.orient_polygons(tri,exterior_cw=mode!=2).exterior.coords)[:3]
            def z(x,y):
                if mode==0:return -depth
                if mode==2:return 0
                return -depth+bevel-min(bevel,g.boundary.distance(Point(x,y)))
            mesh.append((mode,[(x,y,z(x,y)) for x,y in coords]))
    for part in sh.get_parts(g):
        for ring in sh.get_rings(part):
            for (x,y),(u,v) in zip(ring.coords, list(ring.coords)[1:]):
                a=(x,y,-depth+bevel);b=(u,v,-depth+bevel);c=(u,v,0);d=(x,y,0)
                mesh.extend(((3,[a,b,c]),(3,[a,c,d])))
    stream.write(struct.pack('<i',len(mesh)))
    for k,pts in mesh:stream.write(struct.pack('<B9f',k,*sum([list(p) for p in pts],[])))
    return len(mesh)
def pathHeart():
    pts=[]
    def half(a,b,c,d):
        for j in range(16):
            t=j/16
            pts.append(tuple((1-t)**3*i+3*(1-t)**2*t*k+3*(1-t)*t*t*l+t**3*m for i,k,l,m in zip(a,b,c,d)))
    half((0,.822),(.112,1.08),(.441,1.04),(.49,.759))
    half((.49,.759),(.564,.511),(.245,.277),(0,0))
    return Polygon(pts+[(0,0)]+[(-x,y) for x,y in reversed(pts[1:])])
I=sh.union_all([box(-.08,0,.08,1),box(-.212,0,.212,.132),box(-.212,.868,.212,1)])
if __name__=='__main__':
    root=Path(sys.argv[1])
    out=root/'Assets/Editor/SiteData/CommunityLetters.bytes'
    with out.open('wb') as stream:
    
        for t,b,w,h,d in [('一站式学生社区',0,6.37,.578,.046),('服务中心',1,3.845,.701,.061),
                           ('Student Service Center',1,5.72,.388,.04),('线下服务项目',1,.715,.11,.009),
                           ('学生服务中心',1,.773,.12,.009)]:
            print(t,piece(fit(text(t,b),w,h),d,0 if h<.16 else .0023))
        for g,w,h in [(I,.53,1.362),(pathHeart(),1.526,1.356),(text('常'),1.18,1.371),(text('信'),1.186,1.368)]:
            s=fit(g,w,h)
            print('relief',piece(s.buffer(.064,quad_segs=4),.244,.012),piece(s,.037,.006))
        for ch in 'ABCDE':
            piece(fit(text(ch+' 座'),1.22,.463),.049,.003)
