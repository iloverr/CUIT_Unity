"""Fit the photographed shoreline to the fixed survey, in x/east, z/south.
Run from the project root with numpy, shapely 2.1+ and scipy installed.
Only reads source meshes. WaterlineBuild imports the resulting data and
keeps the same renderers, materials, planar reflection and swan objects.
"""
from pathlib import Path
import json, struct
import shapely as sh
from scipy.interpolate import CubicSpline
from scipy.spatial import cKDTree
a=Path('Assets/Campus')
out=Path('Assets/Editor/SiteData')
import numpy as np, math,re,functools
raw=json.loads(Path("Tools/Survey/survey.json").read_text(encoding='utf8'))
rows=json.loads((a/'Layout.json').read_text(encoding='utf8'))['rows']
scale=raw["scale"]
@functools.lru_cache(None)
def mf(i):
 return (a/'Meshes'/(rows[i]["id"]+'.asset')).read_text(encoding='utf8')
def vraw(i):return np.frombuffer(bytes.fromhex(mf(i).split('    _typelessdata: ')[1].splitlines()[0]),'<f4').reshape(-1,9)
def verts(i):
 r=rows[i]
 return (vraw(i)[:,:3]+[r['x'],r['y'],r['z']])/[scale,scale,-scale]+[727,0,561]
def parts(i):
 sizes=list(map(int,re.findall(r'    vertexCount: ([0-9]+)',mf(i))))
 p=0; vs=verts(i);cs=vraw(i)[:,6].copy().view('<u4')
 for key,n in zip(rows[i]['keys'],sizes):
  yield key,n,cs[p:p+n],vs[p:p+n]
  p+=n
def span(v):return v.min(0).round(2).tolist(),v.max(0).round(2).tolist()

def loadm(i,suffix,source='Gardens'):
 s=(a/source/(rows[i]["id"]+suffix+".asset")).read_text(encoding="utf8")
 dtype='<u4' if int(re.search(r'm_IndexFormat: (\d+)',s).group(1)) else '<u2'
 ix=np.frombuffer(bytes.fromhex(s.split('  m_IndexBuffer: ')[1].splitlines()[0].rstrip("y")),dtype).reshape(-1,3)
 vs=np.frombuffer(bytes.fromhex(s.split('    _typelessdata: ')[1].splitlines()[0]),'<f4').reshape(-1,9)
 r=rows[i]
 pts=(vs[:,:3]+[r['x'],r['y'],r['z']])/[scale,scale,-scale]+[727,0,561]
 return pts,vs,ix,np.array(list(map(int,re.findall(r'    indexCount: ([0-9]+)',s))))//3
def layouts(i):
 b=(a/'Planting'/('Set_%03d.bytes'%i)).read_bytes()
 d=4
 for j in range(struct.unpack('<I',b[:4])[0]):
  n=struct.unpack('<I',b[d:d+4])[0]
  yield np.frombuffer(b[d+4:d+4+n*64],'<f4').reshape(n,16)
  d+=4+n*64
def spots(i):
 v=np.vstack(list(layouts(i)))
 return v[:,[3,7,11]]/scale+[727,0,561]

def outline():
    v=verts(111)
    edges=v[abs(v[:,1]+.151)<.001][:,[0,2]].reshape(-1,2,2)
    joins=np.flatnonzero(np.linalg.norm(edges[:,1]-np.roll(edges[:,0],-1,0),axis=1)>.001)
    assert len(joins)==2
    return sh.MultiPolygon([sh.Polygon(s[:,0]) for s in np.split(edges,joins[:-1]+1)])

def spline(knots):
    # Chord length avoids sharp changes of speed at the two tight west turns.
    p=np.asarray([*knots,knots[0]])
    arc=np.r_[0,np.linalg.norm(np.diff(p,axis=0),axis=1).cumsum()]
    c=CubicSpline(arc,p,bc_type='periodic')
    xy=c(np.arange(0,arc[-1],.64))
    polygon=sh.Polygon(xy)
    assert polygon.is_valid,sh.is_valid_reason(polygon)
    return sh.orient_polygons(polygon.simplify(.055))
# The road crossing centre lines are at 679, 791, 924 and 1032. Keep the
# bridge abutments fixed. The seats on the library side are surveyed too.
SOUTH=[
    (542.5,655.5),(543.3,650.9),(546.7,647.48),(552,646.1),
    (566,646.9),(581,651.3),(604,650.7),(626,654.3),(652,656.6),
    (670,656.78),(685,657.07),(702,658.16),(719,659.31),(744,661.09),
    (763,661.89),(777,661.61),(805,661.06),(816,659.48),(841,653.8),
    (861,649.36),(872,646.96),(887,648.49),(910,651.85),(923,653.86),
    (939,655.94),(955,657.33),(973,658.85),(990,660.92),(1011,659.56),
    (1026,658.67),(1040,657.97),(1062,654.1),(1079,650.3),(1095,646.4),
    (1105,641.6),(1110,634),(1112,622),(1111,612),(1115,600),
    (1119,588),(1120,575),(1119,566),(1122,551),(1124.1,540),
    (1123.3,523),(1121.6,511),(1122.8,495),(1121,479),(1121.1,459),
    (1119,438),(1116.7,420),(1111,405),(1108.2,389),(1104.7,375),
    (1098,360),(1095.6,347),(1092.6,337.7),(1087.4,326.2),(1081.3,320),(1075.8,306),(1070.4,294),
    (1061,285.8),(1047,281.5),(1030.3,271.3),(1017.5,263.1),
    (998,259.3),(979,259.5),(956,256.2),(933,255.6),(913,257.5),
    (889,262.9),(868,273.6),(855,278.5),(844.3,276.7),(842.2,272.8),
    (845,268.7),(856,262.8),(868,251.9),(884,242.4),(901,235.3),
    (916,230.8),(930,229),(974,228.9),(998,228.7),(1027,228.62),
    (1045,229.9),(1054,232.6),(1065,242.3),(1077,257.9),(1091,266.2),
    (1107.5,273.1),(1119.2,283.8),(1128,298.5),(1134.4,314.6),
    (1139,330.7),(1143,349),(1141.8,372),(1138.3,394.4),
    (1139.8,412),(1142.8,433),(1143,457),(1145,481),(1144,500),
    (1146.6,522),(1147.7,543),(1145.9,563),(1147.4,580),(1145.9,593),
    (1148.3,613),(1146.8,633),(1144.6,648),(1139.8,657.7),
    (1132,663.6),(1115.1,670.12),(1086,673.5),(1068,674.25),
    (1041,678.04),(1024,679.07),(996,680.71),(982,680.96),
    (961,677.79),(936,675.61),(920,673.73),(903,672.1),(882,672.7),
    (864.3,677.2),(851,679.55),(833,678.4),(809.9,680.03),
    (786,680.62),(774,680.32),(756,680.02),(741,679.32),(715,678.62),(684,677.07),
    (658,676.62),(632,676.81),(611,676.47),(591,672.51),
    (573,669.97),(552,666.13),(545.6,663.6)]
# The tributary is separate from the south lake. Leave the two roads, the
# gym corner and the walk to the equipment store in place.
WEST=[
    (315.88,542.91),(317.7,538.46),(320.3,536.36),(334,537.2),
    (350,538.1),(368,535.5),(387.5,532.45),(404,536.1),(417,538.44),
    (437,537.1),(456,534.66),(474,534.4),(492,538.58),(506.2,543.7),
    (514.35,552.65),(519.16,564.3),(520.6,578),(518.9,595),
    (516.8,610.1),(517.56,624.67),(519.3,637.31),(524.42,649.28),
    (524.6,656.78),(521.44,660.1),(516.26,660.4),(508.5,656.45),
    (502,647.43),(499.45,634.8),(500.83,618),(503.27,606.96),
    (505.96,591.2),(506.7,577),(504.3,565),(496.9,555.85),
    (481,552.37),(463,550.13),(441,552.86),(425,552.33),
    (412,551.11),(391.5,552.38),(374.83,551.05),(356.6,551.84),
    (338,550.51),(321.5,549.62),(317.6,547.4)]
old=outline()
east=spline(SOUTH)
west=spline(WEST)
wet=sh.MultiPolygon([east,west])
# Fixed survey before the shoreline was cut. Packed grass mask, wall trace
# and original LOD roots remain independent of any later scene saves.
survey=np.load('Tools/Survey/shore-inputs.npz',allow_pickle=False)
walls=sh.LineString(survey['wall'])
cross=sh.union_all([sh.box(x-h,627,x+h,701) for x,h in [(679,6.5),(791,12),(924,7),(1032,6.5)]])

def curve(points):
    p=np.array(points)
    d=np.r_[0,np.linalg.norm(np.diff(p,axis=0),axis=1).cumsum()]
    return sh.LineString(CubicSpline(d,p,axis=0,bc_type="natural")(np.linspace(0,d[-1],int(d[-1]/.7)+2)))
# The retaining wall to the north of the lake was custom-built. The
# northern walk follows it rather than passing through it or the gate.
northPath=curve([(837,295.74),(836.76,282),(836.65,273.7),(838.53,268.1),
                 (846.1,264.22),(854.1,257.96),(864,249.7),(875,242.62),
                 (892,234.05),(909,228.25),(924,225.4),(946,224.94),
                 (971,224.89),(1004,224.67),(1028,224.6),(1040,225.09),
                 (1057,227.86),(1064,232.3),(1064.8,237.23)])
bayPath=curve([(1081.18,341.15),(1084.48,339.09),(1086.2,337.9)])
bendPath=curve([(1088.55,612.46),(1095.02,616.63),(1100.31,623.46),
                (1101,631.91),(1096.6,638.49),(1086.54,642.91),
                (1076.74,642.25),(1070.52,637.66)])
# The east library threshold sits on a narrow tiled strip facing the lawn.
# Curve into the existing paving between the library and Wenbo Road.
eastLibrary=curve([(882.39,605.19),(885.82,604.64),(890.72,604.79),
                   (894.83,606.52),(897.49,609.65),(898.64,613.21)])
# Shallow oval head on the observation bay and a sandstone fan in the
# south-eastern bend. Both are off the existing through carriageway.
walks=[
    northPath.buffer(1.57,quad_segs=10,cap_style='flat').union(
        sh.box(938.6,222.59,1034.66,226.86)).union(sh.box(983,222.14,1005,227.12)),
    bayPath.buffer(1.27,cap_style='flat').union(sh.Point(1086.3,337.88).buffer(3.85,quad_segs=21)),
    bendPath.buffer(1.45,quad_segs=10,cap_style='flat'),
    eastLibrary.buffer(1.74,quad_segs=8,cap_style='flat')]
# These are foot connections between the existing rounded road ends, not
# vehicle cuts through the wooded quadrangles. Fit between surveyed trunks.
nlinks=[[(735.14,320.36),(737.81,316.55),(740.15,311.6),(740.58,305.94)],[(854.43,422.31),(857.46,422.3),(861.6,420.71),(865.3,418.16),(868.42,414.5)]]
walks.extend(curve(p).buffer(1.24,quad_segs=9,cap_style='flat') for p in nlinks)
paths=sh.union_all(walks)

def hardscape(idx):
    v,vs,ix,_=loadm(idx,'_revised')
    polys=sh.polygons(v[ix[v[ix,1].max(1)>-.04]][:,:,[0,2]])
    near=sh.intersects(paths.buffer(4),polys)
    return sh.union_all(sh.make_valid(polys[near]),grid_size=.003)
def trim_walks():
    pavement=hardscape(104).buffer(-.125)
    road=hardscape(103).buffer(.21)
    for i in (1,2,4,5):
        p=walks[i].difference(pavement.union(road))
        w=max(sh.get_parts(p),key=lambda t:t.area)
        walks[i]=w.simplify(.013)
    return sh.union_all(walks)

def pack(f,*n):f.write(struct.pack('<'+'i'*len(n),*n))
def array(f,p,kind='<f4'):
    a=np.asarray(p,dtype=kind,order='C')
    pack(f,len(a))
    f.write(a.tobytes())
def triangulate(s):
    t=sh.get_parts(sh.constrained_delaunay_triangles(s))
    if len(t)==0:return np.empty((0,3,2))
    p=sh.get_coordinates(t).reshape(-1,4,2)[:,:3].copy()
    d=p[:,1]-p[:,0];e=p[:,2]-p[:,0]
    ar=d[:,0]*e[:,1]-d[:,1]*e[:,0]
    # Survey z grows south, so positive area yields Unity world up.
    p[ar<0]=p[ar<0][:,::-1]
    return p[np.abs(ar)>1e-6]
def ground(f):
    v,vs,ix,_=loadm(102,'_revised')
    ground=v[ix][:,:,[0,2]]
    surface=sh.polygons(ground[v[ix,1].min(axis=1)>-.08])
    channel=wet.buffer(.14)
    # Clip only affected lawn faces; do not union/retessellate distant courts.
    touch=sh.intersects(old.buffer(1.2).union(wet.buffer(.3)),surface)
    fixed=ground[:len(surface)][~touch]
    polygons=sh.union_all(sh.make_valid(surface[touch]),grid_size=.0001)
    adjusted=polygons.union(old.buffer(.659)).difference(channel).simplify(.001)
    result=triangulate(adjusted)
    # Original source winding on some two-sided lawn triangles is reversed.
    array(f,np.vstack([fixed[:,::-1],result]))
    print("lawn",len(fixed),"untouched,",len(result),"refit triangles")
def water(f):
    # Separate iso-depth bands prevent the edge material from flooding the
    # middle of a long reach even when the straight sides have few vertices.
    shells=[wet]+[wet.buffer(-x).simplify(.047) for x in (.42,1.08,2.04,3.45,5.09,7.35,10.1)]
    triangles=np.vstack([triangulate(p.difference(s)) for p,s in zip(shells,shells[1:])]+[triangulate(shells[-1])])
    pts,tri=np.unique(triangles.reshape(-1,2).round(4),axis=0,return_inverse=True)
    depth=sh.distance(wet.boundary,sh.points(pts))
    tri=tri.reshape(-1,3)
    good=(tri[:,0]!=tri[:,1])&(tri[:,1]!=tri[:,2])&(tri[:,0]!=tri[:,2])
    array(f,np.c_[pts,depth])
    array(f,tri[good],'<i4')
    print("lake",len(pts),"vertices",sum(good),"faces",round(wet.area*scale**2,1),"sqm")
    for poly in (east,west):
        # Average headings over at least 1.5 metres. Use a common seam for
        # the retaining wall, the fence and the two sides of every bank.
        ring=poly.exterior
        n=math.ceil(ring.length/1.78)
        samples=sh.get_coordinates(sh.line_interpolate_point(ring,np.arange(n)/n,normalized=True))
        assert sh.Polygon(samples).is_valid
        array(f,samples)
def paving(f):
    # Pale granite edging cut along the arc. A darker setting bed shows
    # only in the joints, including around each clipped perimeter slab.
    pack(f,len(walks))
    for shape in walks:
        shape=sh.set_precision(shape.simplify(.012),.001)
        assert shape.is_valid and shape.geom_type=='Polygon'
        x0,z0,x1,z1=shape.bounds
        array(f,np.array(shape.exterior.coords)[:-1])
        array(f,triangulate(shape))
        edge=shape.buffer(-.231)
        kerb=shape.buffer(-.013).difference(edge)
        array(f,triangulate(kerb))
        gravel=edge.buffer(-.074)
        array(f,triangulate(edge.buffer(-.012).difference(gravel)))
        interior=gravel.buffer(-.011)
        pitch=.66
        x,z=np.meshgrid(np.arange(x0-pitch,x1,pitch),np.arange(z0-pitch,z1,pitch))
        x,z=x.ravel(),z.ravel()
        grid=sh.box(x,z,x+pitch-.009,z+pitch-.009)
        tiles=sh.intersection(interior,grid[sh.intersects(interior,grid)])
        array(f,triangulate(sh.GeometryCollection([g for g in tiles if g.area>.002])))
        print("walk",np.round(shape.bounds,1),round(shape.area,1))

# Preserve changed tree meshes rather than reverting the library and dorm
# edits. Each moved tree has an independent trunk range and canopy range.
variants={71:'_south',74:'_infill',75:'_south',76:'_south',77:'_dormApproach',81:'_south',101:'',394:'_dormApproach'}
@functools.lru_cache(None)
def prior(i):
    return loadm(i,variants[i],'Gardens' if variants[i] else 'Meshes')

def originals(idx):
    source=verts(idx)
    actual=prior(idx)[0]
    assert len(source)==len(actual)
    foot=0
    crown=int(re.search(r'    vertexCount: ([0-9]+)',mf(idx)).group(1))
    split=crown
    if idx==101:
        for j in range(24):
            stem=308 if 8<=j<16 else 396
            leaves=172 if stem==308 else 284 if j%8==3 else 276
            q=actual[foot:foot+32:4].mean(0)[[0,2]]
            yield q,'north',[(idx,foot,stem),(idx,crown,leaves)]
            foot+=stem
            crown+=leaves
        assert crown==14608
        return
    tree=cKDTree(np.array([t[:2] for t in raw['trees']]))
    while foot<split:
        point=source[foot:foot+32:4].mean(0)[[0,2]]
        dist,j=tree.query(point)
        assert dist<.003
        kind=raw['trees'][j][4]
        stem=(22+11*{'cedar':0,'osmanthus':5,'bare':8,'willow':9}.get(kind,7))*4
        leaves={'cedar':69,'osmanthus':43,'bare':8,'willow':94,'elm':71,'plane':71,'cherry':71}.get(kind,69)*4
        q=actual[foot:foot+32:4].mean(0)[[0,2]]
        yield q,kind,[(idx,foot,stem),(idx,crown,leaves)]
        foot+=stem
        crown+=leaves
    assert crown==(115988 if idx==71 else len(source)) and foot==split

def shifted_range(f,stems):
    pack(f,len(stems))
    for i,b,k,x,z in stems:
        f.write(struct.pack('<3i2f',i,b,k,x,z))

def plant_fit(f,paths):
    lawn=np.unpackbits(survey['lawn'],axis=1,count=3421).view(bool)
    def land(x,z):
        return lawn[np.rint((z-230)*4).astype(int).clip(0,2636),
                    np.rint((x-305)*4).astype(int).clip(0,3420)]
    pickup=wet.buffer(1.68).union(paths.buffer(1.42))
    leave=wet.buffer(1.92).union(paths.buffer(1.24)).union(walls.buffer(1.12))
    sh.prepare(pickup)
    sh.prepare(leave)
    records=[]
    for idx in (71,74,75,76,77,101):
        for p,k,r in originals(idx):
            if k!='cedar':records.append((p,k,r,''))
    # The 190 conifers in the original canopy atlas were replaced by LOD
    # pairs. The same holds for the separate riverside willow row.
    for x,z,kind,name in survey['plants']:
        records.append((np.array([float(x),float(z)]),kind,[],str(name)))
    hedge=prior(81)[0]
    for j in range(0,len(hedge),56):
        records.append((hedge[j:j+4].mean(0)[[0,2]],'bush',[(81,j,56)],''))
    stay=np.array([p for p,k,_,_ in records if not sh.contains_xy(pickup,*p) and k!='bush'])
    keep=cKDTree(stay)
    moved=[]; shifts=[]; free=[]; marks=[]; soil=[]
    dirs=np.arange(0,2*math.pi,math.pi/27)
    candidates=(np.c_[np.cos(dirs),np.sin(dirs)]*np.arange(.75,46,.61)[:,None,None]).reshape(-1,2)
    for p,k,r,name in records:
        if not sh.contains_xy(pickup,*p):continue
        x,z=p
        q=p+candidates
        u,v=q.T
        ok=(u>313)&(u<1156)&(v>230.25)&(v<687)&land(u,v)
        for dx,dz in ((.63,0),(-.63,0),(0,.63),(0,-.63)):ok&=land(u+dx,v+dz)
        ok&=~sh.contains_xy(leave,u,v)
        q=q[ok]
        ease=keep.query(q)[0]
        if moved:ease=np.minimum(ease,cKDTree(moved).query(q)[0])
        spacing=1.25 if k=='bush' else 3.42
        cost=np.linalg.norm(q-p,axis=1)+np.maximum(0,spacing-ease)*4.87
        # Preserve both lines of trees along the northern boundary. Leave a
        # buffer between their roots and the edge of the new granite walk.
        if name.startswith('北围') and x>908 and z<234:
            dest=np.array([x,np.interp(x,*np.asarray(walls.coords).T)+1.06])
        elif k=='north' and z<260 and x>840:
            dest=np.array([x,np.interp(x,*np.asarray(walls.coords).T)-(2.26 if z>256 else 5.78)])
        else:
            assert len(q)
            dest=q[cost.argmin()]
        assert not wet.buffer(1.02).contains(sh.Point(dest)),(p,dest)
        assert not paths.buffer(.26).contains(sh.Point(dest)),(p,dest)
        if k!='bush':moved.append(dest)
        for idx,start,count in r:shifts.append((idx,start,count,*(dest-p)))
        if name:free.append((name,p,dest))
        if k!='bush':
            marks.append([*p,*dest])
            soil.append((p,dest-p))
    # Two tight rows of clipped hedge formerly followed a straight wall.
    bushes=prior(101)[0]
    for b in range(14608,len(bushes),56):
        q=bushes[b:b+56].mean(0)[[0,2]]
        if q[0]>835:
            newz=np.interp(q[0],*np.asarray(walls.coords).T)-(1.45 if b<16792 else 2.85)
            shifts.append((101,b,56,0,newz-q[1]))
    # Move the associated root patches, including their irregular edges.
    centroids=prior(394)[0].reshape(-1,3,3).mean(1)[:,[0,2]]
    ds,ii=cKDTree([x for x,_ in soil]).query(centroids)
    inside=sh.contains_xy(wet.buffer(.63).union(paths.buffer(.1)),*centroids.T)
    for j in np.flatnonzero((ds<1.63)|inside):
        if ds[j]<2.1:shifts.append((394,int(j)*3,3,*soil[ii[j]][1]))
        else:raise RuntimeError(('unassigned root',centroids[j],ds[j]))
    shifted_range(f,shifts)
    pack(f,len(free))
    for name,p,dest in free:
        data=name.encode()
        pack(f,len(data))
        f.write(data)
        f.write(struct.pack('<4f',*p,*dest))
    array(f,marks)
    from collections import Counter
    print("plants",len(moved),"trees",len(free),"LOD moves",Counter(s[0] for s in shifts))
    return np.array(marks)

def grade_bands(f,paths):
    # Pack runs of grid cells. Keep all four original bridge height profiles.
    def hits(p):
        sh.prepare(p)
        a,b,c,d=p.bounds
        x=np.arange(max(305,math.floor(a)),min(1160,math.ceil(c))+.01,.25)
        z=np.arange(max(220,math.floor(b)),min(889,math.ceil(d))+.01,.25)
        m=sh.contains_xy(p,x[None,:],z[:,None])
        k,j=np.nonzero(m!=np.c_[np.zeros(len(z),bool),m[:,:-1]])
        assert len(k)%2==0
        array(f,np.c_[x[j[::2]],x[j[1::2]]-.25,z[k[::2]]])
        print("walk cells",m.sum(),"runs",len(k)//2)
    exclude=cross.buffer(.035)
    hits(old.buffer(1.09).difference(wet.buffer(.81)).difference(exclude))
    hits(wet.buffer(1.045).difference(exclude))
    hits(paths.buffer(.02))
    array(f,np.array(walls.coords)[::3])
def instanced(paths):
    # Byte-packed exclusions preserve the original grouping, random variation
    # and LOD. No duplicate 25 MB grass layout is saved.
    # Inclined stone aprons made in FootwayFinishes use real bevels at
    # the threshold. Exclude grass from their entire on-ground footprints.
    aprons=[sh.box(549.6,z-1.785,553.79,z+1.785) for z in (509,567)]
    aprons.append(sh.LineString([(700.09,605.265),(698.95,605.073)]).buffer(3.51,cap_style='flat'))
    aprons.extend((sh.box(918.54,702.375,931.84,721.25),sh.box(1021.15,702.375,1036.49,721.25)))
    aprons.extend(sh.box(540.49,z-1.36,546.48,z+1.36) for z in (509,567))
    aprons.extend(sh.box(x-1.81,p,x+1.81,q) for x,p,q in
                  [(676.5,445.19,451.69),(676.5,502.96,509.69),(660,563.01,567.69)])
    aprons.extend((sh.box(540.49,380.82,549.13,385.18),sh.box(689.57,499.36,694.02,501.74),
                   sh.box(688.39,557.94,693.64,560.12)))
    aprons.extend((sh.box(540.49,613.47,543.44,616.53),sh.box(901.15,466.96,902.73,468.92),
                   sh.box(778.77,686.75,780,689.34),sh.box(802,686.75,803.23,689.34)))
    aprons.extend((sh.LineString([(877.12,405.02),(866.68,408.64)]).buffer(1.37,cap_style='flat'),
                   sh.LineString([(893.68,575.43),(889.19,576.79)]).buffer(1.08,cap_style='flat')))
    mask=wet.buffer(.46).union(sh.union_all([paths,*aprons]).buffer(.32))
    sh.prepare(mask)
    for i in (289,290,293,294,295):
        cut=sh.contains_xy(mask,*spots(i)[:,[0,2]].T)
        (a/'Planting'/('Edge_%03d.bytes'%i)).write_bytes(np.packbits(cut,bitorder='little').tobytes())
        print("occluded",i,cut.sum())
    rng=np.random.default_rng(262031)
    orig=np.vstack(list(layouts(291)))
    mats=[]
    # Replant submerged iris in irregular colonies. Keep bridge faces and
    # the paved lookouts open. Avoid a uniform ring of planting around the lake.
    for j,body in enumerate((east,west)):
        line=body.exterior
        for k in np.arange(0,line.length,2.29):
            x,z=line.interpolate(k).coords[0]
            if cross.buffer(2).contains(sh.Point(x,z)):continue
            thick=j or x>1103 or z<267 or (x<662 and z>600)
            public=paths.distance(sh.Point(x,z))<2.6 or 705<x<905
            freq=.78 if thick else .49
            if rng.random()>freq*(.31 if public else 1):continue
            w=rng.uniform(1.1,4.3) if thick else rng.uniform(.9,2.45)
            count=rng.integers(6,16) if thick else rng.integers(3,8)
            q=(k+rng.uniform(-w/2,w/2,count))%line.length
            u=sh.get_coordinates(sh.line_interpolate_point(line,q))
            tangent=sh.get_coordinates(sh.line_interpolate_point(line,(q+.3)%line.length))-u
            normal=tangent[:,::-1]*[-1,1]/np.linalg.norm(tangent,axis=1)[:,None]
            inward=rng.uniform(.69,1.37 if thick else .94,count)
            pos=u+normal*inward[:,None]
            m=orig[rng.integers(len(orig),size=count)].copy()
            m[:,[3,11]]=(pos-[727,561])*scale
            m[:,7]=-np.interp(inward,[.69,.98,1.37],[.415,.55,.64])*scale
            m[:,5]*=rng.uniform(.69,1.1)
            m[:,12:15]*=rng.uniform(.82,1.05)
            mats.append(m)
    m=np.vstack(mats).astype('<f4')
    key=np.floor(m[:,3]/31)*100+np.floor(m[:,11]/31)
    with (a/'Planting'/'WaterIris.bytes').open('wb') as f:
        pack(f,len(np.unique(key)))
        for keygroup in np.unique(key):array(f,m[key==keygroup])
    print("iris",len(m))
    # A second clip for the close-up short grass distribution.
    x,z=np.arange(1711)*.5+305,np.arange(1319)*.5+230
    mask=sh.contains_xy(mask,x[None,:],z[:,None])
    return np.flatnonzero(mask)
if __name__=='__main__':
    paths=trim_walks()
    assert paths.distance(wet)>1.36 and walls.distance(wet)>6.9
    import io
    f=io.BytesIO()
    pack(f,20261231)
    ground(f)
    water(f)
    paving(f)
    plant_fit(f,sh.union_all(walks[:4]))
    grade_bands(f,paths)
    array(f,instanced(paths),'<i4')
    (out/'Waterline.bytes').write_bytes(f.getvalue())
