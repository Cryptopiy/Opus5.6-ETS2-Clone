import urllib.request as u,concurrent.futures as cf,pathlib
def get(n):
 sky=n.startswith('@')
 n=n.strip('@')
 suffix='HDRIs/extra/Tonemapped JPG/'+n+'_4k.jpg' if sky else f'Textures/jpg/1k/{n}/{n}_diff_1k.jpg'
 url='https://dl.polyhaven.org/file/ph-assets/'+suffix.replace(' ','%20')
 try:
  path=pathlib.Path('Src/'+n+'.jpg')
  if not path.exists(): u.urlretrieve(url,path)
  print(n,path.stat().st_size)
 except Exception as e: print(n,e)
with cf.ThreadPoolExecutor(5) as pool:list(pool.map(get,'aerial_asphalt_01 rocky_terrain_02 grass_path_2 dry_riverbed_rock grass_meadow rocky_terrain_03 red_brick_03 rough_concrete_02 brown_leather @kloppenheim_06_puresky @kloofendal_48d_partly_cloudy_puresky @overcast_soil_puresky @qwantani_dusk_2_puresky'.split()))