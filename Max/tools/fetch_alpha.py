import json,os,urllib.request
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__)));UA={'User-Agent':'asset-fetch/1.0'};out=R+'/tmp/claude/raw/alpha/';os.makedirs(out,exist_ok=True)
for m,keys in {'fir_tree_01':['twig_alpha'],'tree_small_02':['leaves_alpha'],'fern_02':['Alpha'],'shrub_02':['Alpha'],'shrub_03':['Alpha'],'shrub_04':['Alpha'],'nettle_plant':['Alpha'],'weed_plant_02':['Alpha'],'grass_medium_01':['Alpha'],'grass_medium_02':['Alpha'],'celandine_01':['Alpha'],'dandelion_01':['Alpha'],'grass_bermuda_01':['Alpha'],'island_tree_02':['leaves_alpha','Alpha']}.items():
    d=json.load(urllib.request.urlopen(urllib.request.Request('https://api.polyhaven.com/files/'+m,headers=UA),timeout=60))
    for k in keys:
        if k not in d:print('no',m,k,[x for x in d if 'lpha' in x or 'ask' in x]);continue
        q=d[k]['2k'];f=q.get('png') or q.get('jpg');b=urllib.request.urlopen(urllib.request.Request(f['url'],headers=UA),timeout=120).read();open(out+m+'.'+f['url'].rsplit('.',1)[1],'wb').write(b)
print(os.listdir(out))
