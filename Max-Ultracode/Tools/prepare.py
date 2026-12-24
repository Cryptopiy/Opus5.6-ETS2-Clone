"""Game data preparation: normal/roughness channel packing, HDR radiance normalisation, CC0 metadata.
Run in the project root after materials.py. Textures are mipmapped by the Godot importer.
"""
import cv2 as cv
import sys, numpy as np, json, shutil
from pathlib import Path
from PIL import Image,ImageDraw
from scipy.ndimage import gaussian_filter
root=Path('Resources');dest=Path('Source/Textures')
dest.mkdir(parents=True,exist_ok=True)
cv.setNumThreads(2)
# name: source, use packed normal-roughness, desired maximum resolution
maps={
'bitumen':('asphalt_02',True,2048), 'mended':('aerial_asphalt_01',False,2048), 'grit':('worn_asphalt',False,1024),
'meadow':('grass_ground',True,2048), 'drygrass':('withered_grass',False,1024), 'scree':('aerial_grass_rock',False,1536),
'woods':('forest_ground_04',True,1024), 'turf':('sparse_grass',False,1024), 'pebbles':('rocks_ground_03',True,1024),
'granite':('rock_face_03',True,2048), 'quartz':('rock_face_04',True,2048), 'lichen':('mossy_rock',True,1024),
'powder':('snow_02',False,1024),'gravel':('gravel_ground_01',True,1024),'leaves':('leaf_scattered_gravel',False,1024),
'form':('concrete_layers',True,1024),'floor':('concrete_floor_worn_001',True,1024),'slab':('concrete_slab_wall',True,1024),
'pavement':('concrete_pavement_02',True,1024),'stones':('mossy_stone_wall',True,1024),'plaster':('rough_plaster_03',True,1024),
'planks':('dark_planks',True,1024),'siding':('weathered_plank_siding',True,1024),'oak':('oak_wood_planks',True,1024),
'brick':('brick_wall_04',True,1024),'sandstone':('brown_brick_02',True,1024),'brickold':('red_bricks_02',True,1024),
'slate':('grey_roof_tiles',True,1024),'redroof':('clay_roof_tiles_02',True,1024),'shingle':('roof_slates_02',True,1024),
'pine':('pine_bark',True,1024),'bark':('bark_platanus',True,1024),'oxidation':('rusty_metal_04',False,1024),
'metal':('metal_plate_02',True,1024),'rust':('rust_coarse_01',False,768),'hide':('leather_white',True,1024),
}
skies={
'clear': ('kloofendal_43d_clear_puresky',2.05),
'cloud': ('kloofendal_38d_partly_cloudy_puresky',1.72),
'over': ('kloofendal_overcast_puresky',.83),
'sunset': ('qwantani_sunset_puresky',.98),
'dawn': ('qwantani_dawn_puresky',.88),
'night': ('qwantani_night_puresky',.9),
'storm':('snow_field_puresky',1.1),
}
def write(path,a):
 assert cv.imwrite(str(path),a),path
def read(path,size):
 im=cv.imread(str(path))
 if im is None:raise RuntimeError('missing '+str(path))
 return im if im.shape[1]==size else cv.resize(im,(size,size),interpolation=cv.INTER_AREA)
def mipmap(p,high=False,normal=False):
 # A .import sidecar with [params] suffices for first import. Preserve UID on subsequent runs.
 imp=Path(str(p)+'.import')
 if imp.exists():return
 imp.write_text('[remap]\n\nimporter="texture"\ntype="CompressedTexture2D"\n\n[params]\n\ncompress/mode=2\ncompress/high_quality='+str(high).lower()+'\ncompress/hdr_compression=1\ncompress/normal_map=2\ncompress/channel_pack=0\nmipmaps/generate=true\nmipmaps/limit=-1\nprocess/fix_alpha_border=true\ndetect_3d/compress_to=0\n')
def make_maps():
 for name,(key,packed,size) in maps.items():
  folder=root/key;out=dest/(name+'.jpg')
  if not out.exists():
   source=next(folder.glob('color.*'))
   if size==2048 or (size==1024 and cv.imread(str(source)).shape[1]==size):
    shutil.copyfile(source,out)
   else:write(out,read(source,size))
  mipmap(out)
  if not packed:continue
  out=dest/(name+'_nr.png')
  if not out.exists():
   n=read(next(folder.glob('norm.*')),size)
   arm=read(next(folder.glob('arm.*')),size)
   n[:,:,0]=arm[:,:,1];write(out,n)
  mipmap(out,False,True)
def make_hdr():
 for name,(key,exposure) in skies.items():
  out=dest/(name+'.hdr')
  if not out.exists():
   hdr=cv.imread(str(root/key/(key+'.hdr')),cv.IMREAD_UNCHANGED)
   h,w=hdr.shape[:2]
   hdr*=exposure
   # Direct disc is drawn with the light in sky.gdshader, keep indirect light separate.
   hdr=np.clip(hdr,0,24)
   if name in ('night','storm','over'):hdr=cv.resize(hdr,(2048,1024),interpolation=cv.INTER_AREA)
   write(out,hdr)
  mipmap(out,True)
def make_noise():
 size=1024
 rng=np.random.default_rng(42)
 def t(n):
  v=rng.normal(size=(size,size)).astype('float32')
  if n>1:v=gaussian_filter(v,n*.48,mode='wrap')
  return v/v.std()
 x=sum(t(f)*(f**.22) for f in [1,2,4,8,16,32,64,128])
 y=sum(t(f)*(f**.1) for f in [1,2,4,8,16])
 z=t(1)
 out=dest/'noise.png'
 write(out,np.stack([z,y/y.std(),x/x.std()],axis=-1).__mul__(41).clip(-127,127).astype(np.int16).__add__(128).astype('uint8'))
 mipmap(out)
def build_sources():
 all_maps={name:json.loads((root/key/'source.json').read_bytes()) for name,(key,*args) in {**maps,**skies}.items()}
 Path('Resources/selected.json').write_text(json.dumps(all_maps,ensure_ascii=False,indent=2),encoding='utf8')
if __name__=='__main__':
 make_maps();make_hdr();make_noise();build_sources()
 print('Textures:',sum(p.stat().st_size for p in dest.glob('*.*'))//1048576,'MiB')
