# Poly Haven: размеры и загрузка CC0-ресурсов в Work/dl/<id>/
import json,sys,os,urllib.request,concurrent.futures as F
UA={'User-Agent':'asset-fetch/1.0'}
def get(u): return urllib.request.urlopen(urllib.request.Request(u,headers=UA),timeout=60).read()
def files(i):
    p=f'Work/api/f_{i}.json'
    if not os.path.exists(p): open(p,'wb').write(get('https://api.polyhaven.com/files/'+i))
    return json.load(open(p,encoding='utf8'))
def fetch(url,dst):
    if os.path.exists(dst): return
    os.makedirs(os.path.dirname(dst),exist_ok=True); open(dst,'wb').write(get(url))
if __name__=='__main__':
    mode,ids=sys.argv[1],sys.argv[2:]
    M=json.load(open('Work/api/models.json',encoding='utf8'))
    def info(i):
        g=files(i).get('gltf',{}); r=[]
        for res in ('1k','2k'):
            if res in g:
                x=g[res]['gltf']; r.append((res,round((x['size']+sum(v['size'] for v in x['include'].values()))/1e6,1),round(sum(v['size'] for k,v in x['include'].items() if k.endswith('.bin'))/1e6,1)))
        return i,M[i].get('polycount'),M[i].get('dimensions'),r
    if mode=='info':
        with F.ThreadPoolExecutor(8) as ex:
            for r in ex.map(info,ids): print(*r)
    if mode=='model':            # полный glTF 1k
        for i in ids:
            i,res=(i.split('@')+['1k'])[:2]; x=files(i)['gltf'][res]['gltf']; d=f'Work/dl/{i}/'
            jobs=[(x['url'],d+i+'.gltf')]+[(v['url'],d+k) for k,v in x['include'].items()]
            with F.ThreadPoolExecutor(6) as ex: list(ex.map(lambda a:fetch(*a),jobs))
            print(i,'ok')
    if mode=='modeltex':         # только текстуры модели
        for i in ids:
            i,res=(i.split('@')+['1k'])[:2]; x=files(i)['gltf'][res]['gltf']; d=f'Work/dl/{i}/'
            jobs=[(x['url'],d+i+'.gltf')]+[(v['url'],d+k) for k,v in x['include'].items() if not k.endswith('.bin')]
            with F.ThreadPoolExecutor(6) as ex: list(ex.map(lambda a:fetch(*a),jobs))
            print(i,[j[1].split('/')[-1] for j in jobs])
    if mode=='tex':              # diff / nor_gl / arm jpg
        def one(s):
            i,res=(s.split('@')+['1k'])[:2]; g=files(i); r=[i]
            for key,n in (('Diffuse','diff'),('nor_gl','nor'),('arm','arm')):
                if key in g and res in g[key]: fetch(g[key][res]['jpg']['url'],f'Work/dl/{i}/{n}.jpg'); r.append(n)
            return r
        with F.ThreadPoolExecutor(6) as ex:
            for r in ex.map(one,ids): print(*r)
    if mode=='hdr':
        for s in ids:
            i,res=(s.split('@')+['2k'])[:2]; fetch(files(i)['hdri'][res]['hdr']['url'],f'Work/dl/hdr/{i}_{res}.hdr'); print(i)
