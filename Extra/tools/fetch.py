"""Загрузка материалов CC0 Poly Haven и рук Godot XR Tools. Источники пишет в Art/sources_claude.json."""
import json,sys,urllib.request as u,concurrent.futures as cf
from pathlib import Path
root=Path(__file__).resolve().parents[1]
H={'User-Agent':'asset-fetch/1.0'}
def raw(x):return u.urlopen(u.Request(x,headers=H),timeout=120).read()
log=root/'Art/sources_claude.json'
src=json.loads(log.read_text('utf-8')) if log.exists() else {}
def save(url,dst):
    dst=Path(dst);dst.parent.mkdir(parents=True,exist_ok=True)
    if not dst.exists():dst.write_bytes(raw(url))
    return dst
def model(i,res='1k',where='work/src'):
    g=json.loads(raw('https://api.polyhaven.com/files/'+i))['gltf'][res]['gltf']
    d=root/where/i
    jobs=[(g['url'],d/(i+'.gltf'))]+[(v['url'],d/k) for k,v in g['include'].items()]
    with cf.ThreadPoolExecutor(6) as ex:list(ex.map(lambda j:save(*j),jobs))
    src[i]={'page':'https://polyhaven.com/a/'+i,'files':[j[0] for j in jobs],'license':'CC0','kind':'model '+res}
def tex(i,name,res='2k',maps=('Diffuse','nor_gl','arm')):
    f=json.loads(raw('https://api.polyhaven.com/files/'+i));urls=[]
    for m in maps:
        if m not in f:print(i,'no',m,list(f)[:14]);continue
        q=f[m][res]['jpg']['url'];urls.append(q)
        save(q,root/'game/data'/(name+{'Diffuse':'','nor_gl':'_n','arm':'_arm'}[m]+'.jpg'))
    src[i+' texture']={'page':'https://polyhaven.com/a/'+i,'files':urls,'license':'CC0','local':'game/data/'+name}
if __name__=='__main__':
    for i in 'fir_tree_01 fir_sapling_medium tree_small_02 fern_02 rock_moss_set_01 mountainside grass_medium_01 grass_medium_02 dandelion_01 weed_plant_02 shrub_02 shrub_04'.split():
        try:model(i);print('ok',i,flush=True)
        except Exception as e:print('FAIL',i,e)
    for i,n in [('asphalt_04','tarmac'),('gravel_floor_02','grit'),('forest_ground_04','duff'),('leafy_grass','turf'),('rock_boulder_dry','limestone'),('mossy_rock','granite'),('rocky_trail','scree')]:
        try:tex(i,n);print('ok',n,flush=True)
        except Exception as e:print('FAIL',i,e)
    base='https://raw.githubusercontent.com/GodotVR/godot-xr-tools/master/addons/godot-xr-tools/hands/'
    for f in ['License.md','About.md','model/Hand_Nails_L.gltf','model/Hand_Nails_R.gltf','textures/caucasian_realistic_baseColor.png','textures/hands_normal.png','textures/hands_occlusionRoughnessMetallic.png','animations/left/Grip.res','animations/left/Grip Shaft.res','animations/left/AnimationPlayer.tscn']:
        try:save(base+f.replace(' ','%20'),root/'work/src/hands'/f);print('ok',f,flush=True)
        except Exception as e:print('FAIL',f,e)
    src['hands']={'page':'https://github.com/GodotVR/godot-xr-tools/tree/master/addons/godot-xr-tools/hands','license':'see work/src/hands/License.md'}
    log.write_text(json.dumps(src,ensure_ascii=False,indent=1),'utf-8');print('done')
