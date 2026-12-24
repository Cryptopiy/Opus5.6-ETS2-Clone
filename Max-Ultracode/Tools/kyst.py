"""Height samples for the outer wall of the fictitious Solvik inlet.
Contains data under the Norwegian licence for Open Government data (NLOD) 2.0
distributed by Kartverket. © Kartverket. No aerial photographs are used.
https://data.norge.no/nlod/en/2.0
https://nedlasting.geonorge.no/geonorge/ATOM/hoydedata/Hoydedata_ServiceFeed.atom
"""
from pathlib import Path
import numpy as np
from PIL import Image
import requests,sys,io,time,struct,json
from xml.etree import ElementTree as ET
import cv2 as cv
base=Path("Resources/kyst")
base.mkdir(exist_ok=True)
feeds="https://nedlasting.geonorge.no/geonorge/ATOM/hoydedata/datasett"
http=requests.Session()
http.headers.update({"User-Agent":"KammwegStudy/1.0 (terrain for local driving game)"})
cv.setNumThreads(2)

def locate(grid,kind):
 index=base/f'{kind.lower()}.atom'
 if not index.exists():
  r=http.get(f'{feeds}/{kind}.atom',timeout=40)
  r.raise_for_status()
  index.write_bytes(r.content)
 root=ET.parse(index)
 for e in root.findall('{*}entry'):
  if e.find('{*}title').text.endswith(grid):
   link=e.find('{*}link').get("href")
   assert link.startswith('https://nedlasting.geonorge.no/hoydedata/')
   return link
 raise ValueError(f'No entry for {kind} {grid}')

def get(url,start,end):
 for n in range(4):
  try:
   with http.get(url,headers={'Range':f'bytes={start}-{end-1}'},stream=True,timeout=60) as r:
    if r.status_code!=206 or not r.headers.get('Content-Range','').startswith(f'bytes {start}-{end-1}/'):
     raise ValueError(f'Unexpected response {r.status_code} {r.headers.get("Content-Range")}')
    data=r.content
    if len(data)!=end-start:raise ValueError("truncation")
    return data
  except Exception:
   if n==3:raise
   time.sleep(2**n)

def sizes(head):
 assert head[:4]==b'II*\0'
 levels=[]
 pos=struct.unpack_from('<I',head,4)[0]
 while pos:
  e=struct.unpack_from('<H',head,pos)[0]
  tags={k:(typ,n,value) for k,typ,n,value in [struct.unpack_from('<HHII',head,pos+2+12*i) for i in range(e)]}
  def vec(k):
   t,n,v=tags[k]
   if n==1:return (v,)
   return struct.unpack_from('<%d%s'%(n,{3:'H',4:'I'}[t]),head,v)
  assert vec(256)[0]<=15010
  levels.append((vec(256)[0],vec(257)[0],max(a+b for a,b in zip(vec(324),vec(325)))))
  pos=struct.unpack_from('<I',head,pos+2+12*e)[0]
 return levels

def obtain(grid="33-110-120",kind="DTM1",level=3):
 cache=base/f'{kind}_{grid}.partial.tif'
 url=locate(grid,kind)
 if not cache.is_file() or cache.stat().st_size<65536:cache.write_bytes(get(url,0,65536))
 with cache.open("rb") as file:headers=file.read(65536)
 levels=sizes(headers)
 end=levels[level][2]
 print(kind,grid,level,levels[level],flush=True)
 start=cache.stat().st_size
 while start<end:
  now=min(start+(1<<23),end)
  piece=get(url,start,now)
  with cache.open("ab")as file:file.write(piece)
  start=now
 Image.MAX_IMAGE_PIXELS=15010*15010
 with Image.open(cache) as image:
  image.seek(level)
  h=np.array(image,dtype=np.float32,copy=True)
 print('field',h.shape,float(h.min()),float(h.max()),'valid',round((h>-4).mean(),4),flush=True)
 return h

def plot(h,key):
 s=h.shape[0]
 bad=h<-11
 q=h.copy()
 q[bad]=0
 dz,dx=np.gradient(q,15010/s)
 shade=(.74+dx*.33+dz*.37)/np.sqrt(1+dz**2+dx**2)
 rgb=np.dstack([.31+q/1210,.53+q/1887,.34+q/1295])*shade[:,:,None]
 rgb[q<1]=(.41,.19,.075)
 rgb[bad]=(.038,.03,.033)
 cv.imwrite('Temp/'+key+'.jpg',cv.resize(np.uint8(np.clip(rgb,0,1)*255),(975,975),interpolation=cv.INTER_AREA),[cv.IMWRITE_JPEG_QUALITY,96])

if __name__=="__main__":
 for arg in sys.argv[1:]:
  k,grid,level=arg.split(':')
  h=obtain('33-'+grid,k,int(level))
  plot(h,k+'-'+grid)
