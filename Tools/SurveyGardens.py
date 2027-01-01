"""Prepare removal ranges for the original plant batches from their source survey.
Run only when re-exporting the original meshes. Unity uses the resulting JSON directly."""
from pathlib import Path
import json, numpy as np, math,re,sys
root=Path(sys.argv[1] if len(sys.argv)>1 else Path(__file__).resolve().parent.parent)/'Assets'
data=json.loads((Path(sys.argv[2]) if len(sys.argv)>2 else root.parent/'Tools/Survey/survey.json').read_text(encoding='utf8'))
rows=json.loads((root/'Campus/Layout.json').read_text(encoding='utf8'))['rows']
scale=data['scale']
trees=data['trees']
xy=np.array([v[:2] for v in trees])
cuts=[]
cedars=[]
def record(idx,first,last):
    cuts.append(dict(id=idx,first=int(first),end=int(last)))
homes=[[1074,829,79],[1077,781,62],[1074,735,79],[976,829,84],[969,781,70],[976,735,84],[867,829,98],[728,829,82],[716,787,59],[631,829,84],[626,781,74],[631,735,84]]
def stratum(x,z):
    for k,(u,v,w) in enumerate(homes,1):
        f=-1 if k in (1,4,7,8,10,11) else 1
        if abs(x-u)<w*.5+1.5 and 9.1<(z-v)*f<(16 if k==7 else 17.5): return k
    r=math.hypot(x-681,z-475)
    if x>900 and 352<z<594 and 253<r<262:return -1
    if 914<x<937 and 466<z<526:return -2
    return 0
for idx in [70,72,73,74,75,76,77,78,81,83]:
    row=rows[idx];file=(root/'Campus/Meshes'/(row["id"]+'.asset')).read_text(encoding='utf8')
    vs=np.frombuffer(bytes.fromhex(file.split('    _typelessdata: ')[1].splitlines()[0]),'<f4').reshape(-1,9)
    v=(vs[:,:3]+[row['x'],row['y'],row['z']])/[scale,scale,-scale]+[727,0,561]
    sizes=list(map(int,re.findall(r'    vertexCount: ([0-9]+)',file)))
    removed=[]
    if idx<78:
        k=0;leaves=sizes[0]
        while k<sizes[0]:
            center=v[k:k+32:4].mean(axis=0)
            dist=np.linalg.norm(xy-center[[0,2]],axis=1)
            x,z,r,mode,kind=trees[int(dist.argmin())]
            assert min(dist)<.003,(idx,k,center,min(dist),x,z)
            n={'cedar':0,'osmanthus':5,'bare':8,'willow':9}.get(kind,7)
            count={'cedar':69,'osmanthus':43,'bare':8,'willow':94,'elm':71,'plane':71,'cherry':71}.get(kind,69)
            end=k+(22+11*n)*4
            top=leaves+count*4
            zone=stratum(x,z) if idx>=72 else 0
            if kind=='cedar' and not zone:
                # Retain the survey origin and original radius, soil and walk mask.
                cedars.append(dict(x=x,y=r,z=z))
                record(idx,k,end);record(idx,leaves,top)
            if zone:
                removed.append((zone,x,z))
                record(idx,k,end);record(idx,leaves,top)
            k=end;leaves=top
        assert k==sizes[0] and leaves==len(v),(idx,leaves,len(v))
    elif idx in (78,81):
        assert len(v)%56==0
        for k in range(0,len(v),56):
            x,_,z=v[k:k+4].mean(axis=0)
            zone=stratum(x,z)
            if zone or (idx==81 and math.hypot(x-791,z-479)<65) or (idx==78 and x>900 and 456<z<530):
                record(idx,k,k+56)
                removed.append((zone,x,z))
    else:
        for k in range(0,148,4):
            if v[k,2]>400:record(idx,k,k+4)
        record(idx,148,308)
    print(idx,len(removed),'zones',sorted(set(p[0] for p in removed)))
assert len(cedars)==190
(root/'Editor/SiteData/Cedars.json').write_text(json.dumps(dict(locations=cedars),separators=(',',':'))+'\n',encoding='utf8')
# The sign of Jinling Bridge stays. Its second and third material slots
# were used exclusively for the coarse bird models and rigid wake rings.
bridge=(root/'Campus/Meshes/Building_082.asset').read_text(encoding='utf8')
parts=list(map(int,re.findall(r'    vertexCount: ([0-9]+)',bridge)))
assert parts==[4,6852,144]
record(82,parts[0],sum(parts))
# The original tree-base patches are separate unindexed triangles. Remove only
# the patches associated with removed trees so no brown disks remain on the lawn.
row=next(r for r in rows if r["id"]=="Site_292")
file=(root/'Campus/Meshes/Site_292.asset').read_text(encoding='utf8')
vs=np.frombuffer(bytes.fromhex(file.split('    _typelessdata: ')[1].splitlines()[0]),'<f4').reshape(-1,9)
v=(vs[:,:3]+[row['x'],row['y'],row['z']])/[scale,scale,-scale]+[727,0,561]
remove=np.zeros(len(v)//3,dtype=bool)
ctr=v[:,[0,2]].reshape(-1,3,2).mean(axis=1)
for x,z,r,m,kind in trees:
    if stratum(x,z):
        remove |= np.sum((ctr-[x,z])**2,axis=1)<(min(r,2.55)*.57)**2
for i in np.where(remove)[0]: record(rows.index(row),3*i,3*i+3)
merged=[]
for c in sorted(cuts,key=lambda x:(x['id'],x['first'])):
    if merged and merged[-1]['id']==c['id'] and c['first']==merged[-1]['end']:merged[-1]['end']=c['end']
    else:merged.append(c)
(root/'Editor/SiteData/Infill.json').write_text(json.dumps(dict(cuts=merged),indent=1),encoding='utf8')
print(len(merged),'whole plant ranges')

# Use the same removed trunks for walkability as for the visual update.
stems={(round(x,3),round(z,3)) for x,z,r,mode,kind in trees if stratum(x,z)}
removed=[dict(x=x,y=width+.48,z=z) for x,z,width,depth,c,s,h in data["blocks"]
    if not depth and h>1.15 and (round(x,3),round(z,3)) in stems]
(root/'Editor/SiteData/FormerTrunks.json').write_text(json.dumps(dict(locations=removed),indent=1),encoding='utf8')
print('Trunk holes to reopen',len(removed))

# Reopen detached shrub masks only. Leave long connected components such as the
# building footprint, steps, water edge and colonnade walls alone.
source=np.fromfile(root/'Campus/Navigation/Walk.bytes','<i2').reshape(2637,3421)
cells=set()
for idx in (78,81):
    row=rows[idx];file=(root/'Campus/Meshes'/(row["id"]+'.asset')).read_text(encoding='utf8')
    vs=np.frombuffer(bytes.fromhex(file.split('    _typelessdata: ')[1].splitlines()[0]),'<f4').reshape(-1,9)
    for cut in [c for c in merged if c['id']==idx]:
        for start in range(cut['first'],cut['end'],56):
            x,y,z=vs[start:start+4,:3].mean(0)+[row['x'],row['y'],row['z']]
            i,j=round((x/scale+422)*4),round((331-z/scale)*4)
            todo=[(i,j)];island=set()
            while todo and len(island)<360:
                u,v=todo.pop()
                if (u,v) in island or source[v,u]!=-32768:continue
                island.add((u,v))
                todo.extend(((u-1,v),(u+1,v),(u,v-1),(u,v+1)))
            if island and len(island)<360 and max((u-i)**2+(v-j)**2 for u,v in island)<11**2:
                cells.update(island)
(root/'Editor/SiteData/FormerShrubs.json').write_text(json.dumps(dict(cells=sorted(j*3421+i for i,j in cells))),encoding='utf8')
print('Isolated shrub cells',len(cells))
