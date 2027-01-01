from pathlib import Path
import numpy as np,sys,json,struct,zlib,uuid,math,re,io
from PIL import Image
O=Path(sys.argv[1])
G=O/'Campus-Godot'
U=O/'Campus-Unity'
A=U/'Assets'
C=A/'Campus'
D=C/'Meshes'
def guid(path):return uuid.uuid5(uuid.NAMESPACE_URL,"campus-unity/"+Path(path).relative_to(A).as_posix()).hex
def text(p,s):p.write_text(s,encoding='utf8')
def meta(p,kind='DefaultImporter',body=''):
    text(Path(str(p)+'.meta'),f"fileFormatVersion: 2\nguid: {guid(p)}\n{kind}:\n  externalObjects: {{}}\n{body}  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
def ref(p,n,t=2):return '{fileID: %s, guid: %s, type: %s}'%(n,guid(p),t)
head='%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'
base='  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n'
def xyz(v):return '{x: %.9g, y: %.9g, z: %.9g}'%tuple(v)
def bounds(v,sp):
    lo=v.min(0);hi=v.max(0)
    return f"{sp}m_Center: {xyz((hi+lo)*.5)}\n{sp}m_Extent: {xyz((hi-lo)*.5)}\n"
counts=[0,0,0,0]
def mesh(tag,name,prims,pivot=True):
    path=D/(tag+'.asset')
    rows=[];indices=[];vs=[];subs='';n=j=0
    for pos,nor,col,uv,ix,key in prims:
        assert len(pos)==len(nor)==len(uv)==len(col) and len(ix)%3==0 and ix.max()<len(pos) and ix.min()>=0
        assert all(np.isfinite(x).all() for x in (pos,nor,col,uv))
        v=np.empty((len(pos),9),'<f4')
        v[:,:3]=pos;v[:,3:6]=nor;v[:,[2,5]]*=-1
        v[:,6:7].view('u1')[:]=col if col.dtype==np.uint8 else np.clip(col*255+.5,0,255).astype('u1')
        v[:,7:]=uv;v[:,8]=1-v[:,8]
        vs.append(v)
        indices.append(ix.astype('<u4')+n)
        rows.append((j,len(ix),n,len(pos)))
        n+=len(pos);j+=len(ix)
    verts=np.vstack(vs);v=verts[:,:3]
    ctr=((v.min(0)+v.max(0))*.5).round(3) if pivot else np.zeros(3)
    v-=ctr
    for offset,num,start,size in rows:
        subs+=f'  - serializedVersion: 2\n    firstByte: {offset*4}\n    indexCount: {num}\n    topology: 0\n    baseVertex: 0\n    firstVertex: {start}\n    vertexCount: {size}\n    localAABB:\n'+bounds(v[start:start+size],'      ')
    channels=''.join(f'    - stream: 0\n      offset: {o}\n      format: {f}\n      dimension: {k}\n' for o,f,k in [(0,0,3),(12,0,3),(0,0,0),(24,2,4),(28,0,2)]+[(0,0,0)]*9)
    with path.open('w',encoding='utf8') as file:
        file.write(head+'--- !u!43 &4300000\nMesh:\n'+base+f'  m_Name: {json.dumps(name,ensure_ascii=False)}\n  serializedVersion: 10\n  m_SubMeshes:\n'+subs)
        file.write('  m_Shapes:\n    vertices: []\n    shapes: []\n    channels: []\n    fullWeights: []\n  m_BindPose: []\n  m_BoneNameHashes: \n  m_RootBoneNameHash: 0\n  m_BonesAABB: []\n  m_VariableBoneCountWeights:\n    m_Data: \n  m_MeshCompression: 0\n  m_IsReadable: 1\n  m_KeepVertices: 0\n  m_KeepIndices: 0\n  m_IndexFormat: 1\n  m_IndexBuffer: ')
        file.write(np.concatenate(indices).tobytes().hex())
        file.write(f'\n  m_VertexData:\n    serializedVersion: 3\n    m_VertexCount: {n}\n    m_Channels:\n'+channels+f'    m_DataSize: {verts.nbytes}\n    _typelessdata: ')
        file.write(verts.tobytes().hex())
        file.write('\n  m_CompressedMesh:\n')
        for k in ['Vertices','UV','Normals','Tangents','Weights','NormalSigns','TangentSigns','FloatColors','BoneIndices','Triangles']:
            file.write('    m_'+k+':\n      m_NumItems: 0\n'+('      m_Range: 0\n      m_Start: 0\n' if k in ['Vertices','UV','Normals','Tangents','FloatColors'] else '')+'      m_Data: \n      m_BitSize: 0\n')
        file.write('    m_UVInfo: 0\n  m_LocalAABB:\n'+bounds(v,'    ')+'  m_MeshUsageFlags: 0\n  m_BakedConvexCollisionMesh: \n  m_BakedTriangleCollisionMesh: \n  m_MeshOptimizationFlags: 1\n  m_StreamData:\n    offset: 0\n    size: 0\n    path: \n')
    meta(path,'NativeFormatImporter','  mainObjectFileID: 4300000\n')
    counts[0]+=1;counts[1]+=n;counts[2]+=j//3
    return ref(path,4300000),ctr.tolist()
def chunk(f):
    n,sz=struct.unpack('<II',f.read(8));b=zlib.decompress(f.read(n));assert len(b)==sz;return b
def tex(key,b,linear=False):
    p=C/'Textures'/(key+'.png')
    p.write_bytes(b)
    meta(p,'TextureImporter','  serializedVersion: 13\n  mipmaps:\n    mipMapMode: 0\n    enableMipMap: 1\n    sRGBTexture: %d\n  alphaIsTransparency: %d\n  maxTextureSize: 4096\n  textureType: 0\n  textureShape: 1\n  textureSettings:\n    serializedVersion: 2\n    filterMode: 2\n    aniso: 8\n    mipBias: 0\n    wrapU: 0\n    wrapV: 0\n    wrapW: 0\n'%(not linear,key in ['sign','leaves']))
assets=[]
with open(G/'finishes.bin','rb') as f:
    assert f.read(4)==b'CZS1'
    for key,n,scale in json.loads((G/'finishes.json').read_text()):
        image=Image.frombytes('RGBA',(n,n),chunk(f));buf=io.BytesIO();image.save(buf,'PNG');tex('detail_'+key,buf.getvalue(),True)
b=(G/'Campus.glb').read_bytes()
length=struct.unpack_from('<I',b,12)[0]
g=json.loads(b[20:20+length]);data=memoryview(b)[28+length:]
def buf(i):
    q=g['bufferViews'][i];j=q.get('byteOffset',0);return data[j:j+q['byteLength']]
def attr(i):
    a=g['accessors'][i]
    return np.frombuffer(buf(a['bufferView']),dtype={5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']])
for im in g['images']:tex(im['name'],buf(im['bufferView']))
for k,m in enumerate(g['meshes']):
    prims=[]
    for p in m['primitives']:
        a=p['attributes'];v=attr(a['POSITION']).reshape(-1,3);f=g['materials'][p['material']]['name']
        uv=attr(a['TEXCOORD_0']).reshape(-1,2) if 'TEXCOORD_0' in a else np.zeros((len(v),2))
        prims.append((v,attr(a['NORMAL']).reshape(-1,3),attr(a['COLOR_0']).reshape(-1,4),uv,attr(p['indices']),f))
    assets.append([m['name'],*mesh('Building_%03d'%k,m['name'],prims),[p[-1] for p in prims],0,0])
print('GLB',counts,flush=True)
info=json.loads((G/'landscape.json').read_text(encoding='utf8'))
batches={}
with open(G/'landscape.bin','rb') as f:
    assert f.read(4)==b'CZM1'
    for k,(name,key,dist,proto,shade,n,l,lod) in enumerate(info['meshes']):
        v,nor,col,uv=[np.frombuffer(chunk(f),'<f4').reshape(n,d) for d in [3,3,4,2]]
        ix=np.frombuffer(chunk(f),'<u4').reshape(-1,3)[:,::-1].ravel()
        if lod:chunk(f)
        assert len(ix)==l
        assets.append([name,*mesh('Site_%03d'%k,name,[(v,nor,col,uv,ix,key)],not proto),[key],1 if not proto else 2,k])
    for index,n in info['groups']:
        raw=chunk(f);assert len(raw)==n*64
        batches.setdefault(index,[]).append(struct.pack('<I',n)+raw)
        counts[3]+=n
    assert not f.read(1)
for i,items in batches.items():
    p=C/'Planting'/('Set_%03d.bytes'%i)
    p.write_bytes(struct.pack('<I',len(items))+b''.join(items));meta(p,'TextScriptImporter')
print('TOTAL',counts)
assert counts[3]==778797
text(Path(__file__).with_name('unity.json'),json.dumps([assets,g['materials']],ensure_ascii=False))
