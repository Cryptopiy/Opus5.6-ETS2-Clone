"""Fetch only the shortlisted CC0 assets. Cache originals and preserve URLs and credits."""
from pathlib import Path
import json,requests,time,hashlib,concurrent.futures,sys,threading,traceback
lib=Path('Resources')
group={
 '2k': 'worn_asphalt asphalt_02 road_damaged_clean aerial_asphalt_01 road_damaged_2 aerial_grass_rock grass_ground forest_ground_04 rock_face_03 rock_face_04 cliff_side rocks_ground_03 gravel_ground_01 snow_02 leaf_scattered_gravel',
 '1k': 'dark_rock mossy_rock mossy_stone_wall sparse_grass withered_grass brown_mud_leaves_01 concrete_layers concrete_floor_worn_001 concrete_wall_004 concrete_pavement_02 concrete_slab_wall brick_wall_04 brown_brick_02 red_bricks_02 church_bricks_02 rough_plaster_03 grey_roof_tiles clay_roof_tiles_02 roof_slates_02 dark_planks weathered_plank_siding brown_planks_05 oak_wood_planks pine_bark bark_platanus rust_coarse_01 rusty_metal_04 metal_plate_02 rusty_corrugated_iron fabric_leather_01 leather_white',
 'hdr':'kloofendal_38d_partly_cloudy_puresky kloofendal_43d_clear_puresky kloofendal_overcast_puresky qwantani_sunset_puresky qwantani_dawn_puresky qwantani_night_puresky kloofendal_misty_morning_puresky snow_field_puresky',
 'model':'fir_tree_01 fir_sapling_medium pine_tree_01 tree_small_02 grass_medium_01 grass_medium_02 grass_bermuda_01 nettle_plant fern_02 flower_ursinia rock_moss_set_01 rock_face_01 shrub_02 shrub_03 shrub_04 boulder_01 coast_land_rocks_03'
}
lookup={}
for t in ['models','textures','hdris']:lookup.update(json.loads((lib/(t+'.json')).read_bytes()))
headers={'User-Agent':'KammwegStudy/1.0 (local 3d driving game development)'}
local=threading.local()
def get(url,path,md5=None):
 if path.is_file() and (not md5 or hashlib.md5(path.read_bytes()).hexdigest()==md5):return
 if not hasattr(local,'session'):local.session=requests.Session()
 for n in range(4):
  try:
   r=local.session.get(url,headers=headers,timeout=60)
   r.raise_for_status()
   if md5 and hashlib.md5(r.content).hexdigest()!=md5:raise IOError('incomplete file '+str(path))
   path.parent.mkdir(parents=True,exist_ok=True)
   path.write_bytes(r.content)
   return
  except Exception as e:
   if n==3:raise
   time.sleep(2**n)
def fetch(task):
 name,kind=task
 try:
  root=lib/name
  meta=root/'files.json'
  get('https://api.polyhaven.com/files/'+name,meta)
  data=json.loads(meta.read_bytes())
  files={}
  if kind=='hdr':
   files[name+'.hdr']=data['hdri']['4k']['hdr']
  elif kind=='model':
   model=data['gltf']['1k']['gltf']
   files[name+'.gltf']=model
   files.update(model['include'])
  else:
   for category,out in zip(['Diffuse','nor_gl','arm'],['color','norm','arm']):
    if category in data:
     choice=data[category].get(kind,data[category].get('1k'))
     ext='jpg' if 'jpg' in choice else 'png'
     files[out+'.'+ext]=choice[ext]
  for fn,m in files.items():
   path=root/fn
   if not path.resolve().is_relative_to(root.resolve()): raise IOError(fn)
   get(m['url'],path,m.get('md5'))
  info={k:lookup[name].get(k) for k in ['name','authors','dimensions','type']}
  info['url']='https://polyhaven.com/a/'+name
  info['license']='https://polyhaven.com/license (CC0 1.0)'
  info['files']={fn:m['url'] for fn,m in files.items()}
  (root/'source.json').write_text(json.dumps(info,ensure_ascii=False,indent=2),encoding='utf8')
  print(name,len(files),round(sum(m.get('size',0) for m in files.values())/1048576,1),'MB',flush=True)
 except Exception as e: print('ERROR',name,str(e),flush=True)
if __name__=='__main__':
 tasks={n:k for k,items in group.items() for n in items.split()}
 with concurrent.futures.ThreadPoolExecutor(4) as pool:list(pool.map(fetch,[(n,k) for n,k in tasks.items() if not sys.argv[1:] or n in sys.argv[1:]]))
