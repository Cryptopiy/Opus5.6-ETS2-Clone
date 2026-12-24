from pathlib import Path
import requests,json,time,concurrent.futures
data=Path('game/data')
data.mkdir(exist_ok=True)
def get(t):
 name,id,*opts=t.split()
 hdr=name.startswith("sky")
 file=data/(name+(".hdr" if hdr else ".jpg"))
 for i in range(3):
  try:
   headers={"User-Agent":"NordspurArt/1.0 (independent driving game, material importer)"}
   res=requests.get('https://api.polyhaven.com/files/'+id,headers=headers,timeout=25).json()
   url=res["hdri" if hdr else "nor_gl" if name.endswith("_n") else "Diffuse"][opts[0] if opts else '1k']['hdr' if hdr else 'jpg']['url']
   if not file.exists():
    f=requests.get(url,headers=headers,timeout=60)
    f.raise_for_status()
    file.write_bytes(f.content)
   print(name,file.stat().st_size,flush=True)
   return name,dict(asset=id,source='https://polyhaven.com/a/'+id,url=url)
  except Exception as e: print(t,e,flush=True);time.sleep(2)
 return name,None
items="""asphalt worn_asphalt 2k
asphalt_n worn_asphalt
base asphalt_02 2k
gravel leaf_scattered_gravel
grass aerial_grass_rock 2k
field grass_ground
rock rock_face_03 2k
boulder mossy_rock
brick red_brick_03
slate roof_slates_03
concrete concrete_wall_004
leather brown_leather
steel rusty_metal_02
dock concrete_floor_worn_02
sky1 kloofendal_48d_partly_cloudy_puresky 2k
sky2 overcast_soil_puresky 2k
sky3 kloppenheim_06_puresky 2k""".splitlines()
with concurrent.futures.ThreadPoolExecutor(4) as pool:
 Path('Art/PolyHaven.json').write_text(json.dumps(dict(pool.map(get,items)),indent=2))
