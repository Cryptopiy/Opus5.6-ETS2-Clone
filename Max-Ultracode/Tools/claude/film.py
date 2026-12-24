"""Короткий проезд кадр за кадром: ролик, лист каждого пятого кадра и поиск скачков.

python Tools/claude/film.py ИМЯ --src Source --at 7710 --view follow --sky 4 --hour 2 [--n 48] [--gap 2] [--v 19] [--truck Rovant --trailer Tanker]
Скачок: доля кадра, где картинка на один кадр отходит от среднего соседей и тут же возвращается (мерцание),
или меняется и остаётся (подмена детали). Камера идёт плавно, поэтому такие плитки видны в сравнении с соседями по времени.
"""
import argparse,subprocess as sp,sys
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw
root=Path(__file__).resolve().parents[2];tmp=root/'Temp/claude'
def main():
    p=argparse.ArgumentParser();p.add_argument('name');p.add_argument('--src',default='Source');p.add_argument('--exe')
    for k,d in (('at','7710'),('view','follow'),('sky','4'),('hour','2'),('n','48'),('gap','2'),('v','19'),('truck','Veldra'),('trailer','Curtain'),('traffic','2'),('size','1280x720'),('extra','')):p.add_argument('--'+k,default=d)
    p.add_argument('--keep',action='store_true');a=p.parse_args();n=int(a.n);gap=int(a.gap)
    where=['--exe',a.exe] if a.exe else ['--src',a.src]
    for f in tmp.glob(a.name+'*.png'):f.unlink()
    r=sp.run([sys.executable,str(root/'Tools/claude/run.py'),a.name,*where,'-r',a.size,'-m','60','-n',str(n*gap+200),'--','drive','film','auto','continuous',
        f'traffic={a.traffic}',f'truck={a.truck}',f'trailer={a.trailer}',f'points={a.at}','views='+','.join([a.view]*n),f'skies={a.sky}',f'hours={a.hour}',f'v={a.v}',f'frames={gap}','fixed=60',*a.extra.split()],capture_output=True,text=True,encoding='utf-8')
    print('\n'.join(l for l in r.stdout.splitlines() if not l.startswith('[gpu')))
    files=sorted((f for f in tmp.glob(a.name+'*.png') if '.' not in f.stem),key=lambda f:int(f.stem[len(a.name)+1:] or 0))
    if len(files)<8:print('мало кадров',len(files));return 1
    small=[];lum=[]
    for f in files:
        im=Image.open(f).convert('RGB');small.append(im.resize((480,270),Image.LANCZOS))
        lum.append(np.asarray(im.convert('L').resize((640,360),Image.BOX)).astype(np.float32))
    # первые кадры после появления не смотрим: там ещё сходится сглаживание
    F=np.stack(lum)[6:];T=16
    d2=np.abs(F[1:-1]-.5*(F[:-2]+F[2:]));h,w=F.shape[1]//T,F.shape[2]//T
    tile=d2[:,:h*T,:w*T].reshape(len(d2),h,T,w,T).mean((2,4))
    base=np.median(tile,0)+1.2;z=tile/base
    bad=[(float(z[t,y,x]),t+7,x,y,float(tile[t,y,x])) for t,y,x in zip(*np.where((z>3.4)&(tile>5)))];bad.sort(reverse=True)
    print(f'{a.name}: кадров {len(files)}, подозрительных плиток {len(bad)} из {z.size}')
    for s,t,x,y,m in bad[:12]:print(f'   кадр {t}, плитка {x*T/640:.2f};{y*T/360:.2f}, в {s:.1f} раза сильнее обычного, {m:.0f} ед.')
    cols=6;pick=small[::max(1,len(small)//18)][:18];s=Image.new('RGB',(cols*480,-(-len(pick)//cols)*270))
    for i,im in enumerate(pick):s.paste(im,(i%cols*480,i//cols*270))
    s.save(tmp/f'{a.name}_лист.jpg',quality=86)
    if bad:
        t,x,y=bad[0][1:4];c=Image.new('RGB',(5*380,380))
        for k in range(-2,3):
            j=min(len(files)-1,max(0,t+k));im=Image.open(files[j]).convert('RGB');W,H=im.size;cx=int((x+.5)*T/640*W);cy=int((y+.5)*T/360*H)
            q=im.crop((cx-95,cy-95,cx+95,cy+95)).resize((380,380),Image.LANCZOS);c.paste(q,((k+2)*380,0))
        c.save(tmp/f'{a.name}_скачок.jpg',quality=90)
    sp.run(['ffmpeg','-y','-hide_banner','-loglevel','error','-framerate','30','-i',str(tmp/f'{a.name}-%d.png'),'-c:v','libx264','-crf','18','-pix_fmt','yuv420p',str(tmp/f'{a.name}.mp4')],creationflags=0x08000000)
    if not a.keep:
        for f in files:f.unlink()
if __name__=='__main__':sys.exit(main())
