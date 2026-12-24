"""Preview local resources for material selection and QA. No source file is modified."""
from pathlib import Path
import cv2 as cv
import numpy as np
from PIL import Image,ImageDraw,ImageFont
import json,sys,math
root=Path('Resources')
font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',size=14)
def sheet(rows,path,w,h,cols):
 out=Image.new('RGB',(cols*w,math.ceil(len(rows)/cols)*(h+21)),(27,30,34))
 for i,(name,source) in enumerate(rows):
  pic=Image.open(source) if isinstance(source,Path) else source
  pic.thumbnail((w-2,h-2),Image.Resampling.LANCZOS)
  x=(i%cols)*w;y=(i//cols)*(h+21)
  out.paste(pic,(x+(w-pic.width)//2,y+(h-pic.height)//2))
  ImageDraw.Draw(out).text((x+4,y+h),name,fill='white',font=font)
 out.save(path,quality=94)
if __name__=='__main__':
 maps=[(p.parent.name,p) for p in sorted(root.glob('*/color.*'))]
 sheet(maps,'Temp/maps.jpg',182,166,8)
 sky=[]
 for p in sorted(root.glob('*/*.hdr')):
  img=cv.imread(str(p),cv.IMREAD_UNCHANGED)[:,:,::-1]
  scale=np.mean(img[:(imgs:=img.shape[0]//2)].clip(0,20))
  pixel=img.max(axis=2)
  y,x=np.unravel_index(pixel.argmax(),pixel.shape)
  lum=np.percentile(img[:imgs],[40,80,95,99,99.9])
  print(p.stem, img.shape,'light vector UV',round(float(x/img.shape[1]),4),round(float(y/img.shape[0]),4),'peak',round(float(pixel[y,x]),2),'quantiles',np.round(lum,3))
  f=img/np.maximum(lum[1],.001)
  sky.append((p.stem,Image.fromarray(((f/(1+f))**.45*255).astype('uint8'))))
 sheet(sky,'Temp/skies.jpg',540,270,2)
 foliage=[]
 for p in sorted(root.glob('*/textures/*diff*')):
  if any(k in p.name for k in ('_trunk','_bark','_branch')):continue
  foliage.append((p.stem.replace('_diff_1k',''),p))
 sheet(foliage,'Temp/plants.jpg',214,200,6)
