"""Загрузка CC0-материалов Poly Haven в tmp/claude/raw. Список источников пишется в art/claude/sources.json."""
import json,os,sys,urllib.request,concurrent.futures as cf
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__)));RAW=ROOT+'/tmp/claude/raw';UA={'User-Agent':'asset-fetch/1.0'}
MODELS={'fir_tree_01':'2k','tree_small_02':'2k','fir_sapling_medium':'2k','boulder_01':'2k','rock_07':'2k','rock_09':'2k','rock_face_01':'2k','rock_face_02':'2k','rock_moss_set_01':'2k','rock_moss_set_02':'2k','mountainside':'2k','coastal_cliff_01':'2k','fern_02':'2k','nettle_plant':'1k','weed_plant_02':'1k','shrub_02':'2k','shrub_03':'2k','shrub_04':'2k','grass_medium_01':'2k','grass_medium_02':'2k','grass_bermuda_01':'2k','dandelion_01':'1k','celandine_01':'1k','island_tree_02':'2k'}
TEX='asphalt_02 aerial_asphalt_01 road_damaged_2 cliff_side rock_face_03 mossy_rock aerial_rocks_02 leafy_grass sparse_grass aerial_grass_rock forest_ground_04 forrest_ground_01 brown_mud_leaves_01 rocks_ground_02 red_brick_03 brick_wall_006 stone_wall_04 stone_brick_wall_001 white_plaster_02 grey_roof_tiles_02 clay_roof_tiles_02 roof_slates_02 brown_planks_03 weathered_brown_planks fabric_leather_02 brown_leather bark_brown_02 pine_bark concrete_wall_008 rusty_metal_02 container_side denim_fabric_06'.split()
SKY={'kloofendal_43d_clear_puresky':'8k','kloofendal_48d_partly_cloudy_puresky':'8k','overcast_soil_puresky':'8k','kloofendal_overcast_puresky':'8k','belfast_sunset_puresky':'8k','qwantani_sunset_puresky':'8k','kloofendal_misty_morning_puresky':'8k','qwantani_dawn_puresky':'8k','qwantani_night_puresky':'4k'}
def js(u): return json.load(urllib.request.urlopen(urllib.request.Request(u,headers=UA),timeout=90))
def grab(url,dst,size=None):
    if os.path.exists(dst) and (not size or os.path.getsize(dst)==size): return
    os.makedirs(os.path.dirname(dst),exist_ok=True)
    for k in range(4):
        try:
            with urllib.request.urlopen(urllib.request.Request(url,headers=UA),timeout=180) as r,open(dst+'.part','wb') as f:
                while (b:=r.read(1<<20)): f.write(b)
            os.replace(dst+'.part',dst);return
        except Exception as e: err=e
    print('FAIL',url,err,flush=True)
info={}
for t in ('models','textures','hdris'): info.update(json.load(open(f'{ROOT}/tmp/claude/{t}.json',encoding='utf8')))
jobs=[];src={}
def note(i,kind): src[i]={'kind':kind,'url':'https://polyhaven.com/a/'+i,'authors':list(info[i].get('authors',{}).keys()),'license':'CC0 1.0'}
def plan(i,kind):
    try:d=js('https://api.polyhaven.com/files/'+i)
    except Exception as e: print('MISSING',i,e,flush=True);return []
    out=[];note(i,kind)
    if kind=='model':
        f=d['gltf'][MODELS[i]]['gltf'];out.append((f['url'],f'{RAW}/models/{i}/{i}.gltf',f['size']))
        for k,v in f['include'].items(): out.append((v['url'],f'{RAW}/models/{i}/{k}',v['size']))
    elif kind=='texture':
        for m,n in (('Diffuse','diff'),('nor_gl','nor'),('arm','arm'),('Displacement','disp')):
            if m in d:
                f=d[m]['2k'].get('jpg') or d[m]['2k'].get('png');out.append((f['url'],f'{RAW}/tex/{i}_{n}.'+f['url'].rsplit('.',1)[1],f['size']))
    else:
        f=d['hdri'][SKY[i]]['hdr'];out.append((f['url'],f'{RAW}/sky/{i}.hdr',f['size']))
    return out
todo=[(i,'texture') for i in TEX if i in info]+[(i,'model') for i in MODELS if i!='fir_tree_01']+[(i,'hdri') for i in SKY if i in info]+[('fir_tree_01','model')]
print('unknown:',[i for i in TEX+list(SKY)+list(MODELS) if i not in info],flush=True)
with cf.ThreadPoolExecutor(8) as ex: plans=list(ex.map(lambda a:plan(*a),todo))
json.dump(src,open(ROOT+'/art/claude/sources.json','w',encoding='utf8'),ensure_ascii=False,indent=1)
flat=[x for p in plans for x in p];print('files',len(flat),'MB',round(sum(x[2] or 0 for x in flat)/1e6),flush=True)
with cf.ThreadPoolExecutor(10) as ex: list(ex.map(lambda a:grab(*a),flat))
print('DONE',flush=True)
