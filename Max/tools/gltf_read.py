import json,os,numpy as np
RAW=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+'/tmp/claude/raw/models/'
T={5120:np.int8,5121:np.uint8,5122:np.int16,5123:np.uint16,5125:np.uint32,5126:np.float32};N={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}
def load(name):
    g=json.load(open(f'{RAW}{name}/{name}.gltf',encoding='utf8'));bufs={}
    def buf(i):
        if i not in bufs:bufs[i]=np.memmap(f"{RAW}{name}/{g['buffers'][i]['uri']}",mode='r')
        return bufs[i]
    def acc(i):
        a=g['accessors'][i];v=g['bufferViews'][a['bufferView']];t=T[a['componentType']];n=N[a['type']];o=v.get('byteOffset',0)+a.get('byteOffset',0);st=v.get('byteStride',0);sz=np.dtype(t).itemsize*n
        b=buf(v['buffer'])
        if st and st!=sz:
            r=np.lib.stride_tricks.as_strided(b[o:],(a['count'],st));return np.ascontiguousarray(r[:,:sz]).view(t).reshape(-1,n)
        return np.frombuffer(b[o:o+a['count']*sz].tobytes(),t).reshape(-1,n)
    out=[]
    for n in g['nodes']:
        if 'mesh' not in n:continue
        t=np.array(n.get('translation',[0,0,0]),np.float32);q=np.array(n.get('rotation',[0,0,0,1]),np.float32);s=np.array(n.get('scale',[1,1,1]),np.float32)
        x,y,z,w=q;R=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]],np.float32)
        for p in g['meshes'][n['mesh']]['primitives']:
            A=p['attributes'];P=acc(A['POSITION']).astype(np.float32)*s@R.T
            out.append(dict(name=n.get('name',''),pos=P,origin=t,nor=acc(A['NORMAL']).astype(np.float32)@R.T,uv=(acc(A[next(k for k in A if k.startswith('TEXCOORD'))]).astype(np.float32) if any(k.startswith('TEXCOORD') for k in A) else np.zeros((len(P),2),np.float32)),idx=acc(p['indices']).astype(np.int64).reshape(-1,3),mat=p.get('material',0)))
    imgs=[i['uri'] for i in g['images']];mats=[]
    for m in g['materials']:
        r=m.get('pbrMetallicRoughness',{});f=lambda t:imgs[g['textures'][t['index']]['source']] if t else None
        mats.append(dict(name=m['name'],diff=f(r.get('baseColorTexture')),arm=f(r.get('metallicRoughnessTexture')),nor=f(m.get('normalTexture'))))
    return out,mats
