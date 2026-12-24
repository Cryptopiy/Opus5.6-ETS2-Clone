# CC0 downloads from polyhaven.com. Records source, author and size in assets/sources.json
import json,sys,urllib.request,os,concurrent.futures as cf
ROOT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','assets')
def get(u):
    r=urllib.request.Request(u,headers={'User-Agent':'asset-fetch/1.0'})
    return urllib.request.urlopen(r,timeout=300).read()
info={**json.loads(get('https://api.polyhaven.com/assets?t=models')),**json.loads(get('https://api.polyhaven.com/assets?t=textures')),**json.loads(get('https://api.polyhaven.com/assets?t=hdris'))}
db=os.path.join(ROOT,'sources.json')
src=json.load(open(db,encoding='utf8')) if os.path.exists(db) else {}
def save(u,p):
    if os.path.exists(p) and os.path.getsize(p)>0:return 0
    os.makedirs(os.path.dirname(p),exist_ok=True)
    b=get(u); open(p,'wb').write(b); return len(b)
def job(spec):
    kind,name,res=spec.split(':')
    f=json.loads(get('https://api.polyhaven.com/files/'+name)); n=0
    if kind=='t':
        for m,key in {'Diffuse':'diff','nor_gl':'nor','arm':'arm','Displacement':'disp'}.items():
            if m in f and (key!='disp' or 'd' in res):
                r=res.replace('d',''); n+=save(f[m][r]['jpg' if 'jpg' in f[m][r] else 'png']['url'],f'{ROOT}/tex/{name}_{key}.jpg')
    elif kind=='h': n+=save(f['hdri'][res]['hdr']['url'],f'{ROOT}/sky/{name}.hdr')
    else:
        g=f['gltf'][res]['gltf'] if kind=='g' else f['blend'][res]['blend']
        n+=save(g['url'],f'{ROOT}/mod/{name}/{name}.'+('gltf' if kind=='g' else 'blend'))
        for p,i in g['include'].items(): n+=save(i['url'],f'{ROOT}/mod/{name}/{p}')
    a=info.get(name,{}); src[name]={'url':'https://polyhaven.com/a/'+name,'authors':list(a.get('authors',{})),'license':'CC0 1.0','kind':kind,'res':res}
    return name,n
with cf.ThreadPoolExecutor(6) as ex:
    for x in [ex.submit(job,s) for s in sys.argv[1:]]:
        try: name,n=x.result(); print(name,n//1000000,'MB')
        except Exception as e: print('FAIL',e)
json.dump(src,open(db,'w',encoding='utf8'),indent=1)
