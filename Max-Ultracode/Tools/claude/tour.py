"""Обход кольца: кадры каждые N метров с чередованием вида, погоды и времени.
python Tools/claude/tour.py МЕТКА --src ... [--start 500] [--step 1000] [--count 15] [--set 0]  → Temp/claude/tour_МЕТКА_*.jpg по четыре кадра"""
import argparse,subprocess as sp,sys
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
root=Path(__file__).resolve().parents[2];tmp=root/'Temp/claude'
W=['ясно','переменная','пасмурно','туман','морось','гроза','снег','рассвет после дождя'];H=['05:50','08:20','12:45','16:10','19:40','20:35','23:10']
SETS=[[('follow',1,3),('seat',0,1),('follow',4,2),('seat',2,3),('follow',0,4),('seat',6,2),('follow',3,1)],
      [('seat',1,3),('follow',6,3),('seat',4,3),('follow',1,1),('seat',1,4),('follow',5,3),('seat',7,0),('follow',2,2)],
      [('follow',1,6),('seat',3,3),('follow',7,0),('seat',5,2),('follow',1,5),('seat',0,3),('lead',1,3),('follow',0,2)]]
T=['Veldra','Rovant','Brannar'];L=['Curtain','Tanker','Container','Lowbed']
def main():
    p=argparse.ArgumentParser();p.add_argument('tag');p.add_argument('--src',default='Source');p.add_argument('--exe')
    for k,d in (('start',500),('step',1000),('count',15),('set',0)):p.add_argument('--'+k,type=int,default=d)
    a=p.parse_args();c=[SETS[a.set%3][i%len(SETS[a.set%3])] for i in range(a.count)];s=[(a.start+i*a.step)%30008 for i in range(a.count)]
    name='tour_'+a.tag;where=['--exe',a.exe] if a.exe else ['--src',a.src];j=lambda v:','.join(map(str,v))
    r=sp.run([sys.executable,str(root/'Tools/claude/run.py'),name,*where,'-r','1600x900','-m','60','-n',str(a.count*70+150),'--','drive','film','auto','traffic=2',
        f'truck={T[a.set%3]}',f'trailer={L[(a.set+a.start//250)%4]}','points='+j(s),'views='+j(x[0] for x in c),'skies='+j(x[1] for x in c),'hours='+j(x[2] for x in c),'v=19','frames=70','fixed=60'],capture_output=True,text=True,encoding='utf-8')
    print('\n'.join(l for l in r.stdout.splitlines() if 'код' in l and '[gpu' not in l or 'ERROR' in l))
    font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',17)
    for q in range(0,a.count,4):
        b=Image.new('RGB',(1900,1070))
        for k in range(q,min(a.count,q+4)):
            f=tmp/(name+(f'-{k}' if k else '')+'.png')
            if not f.exists():continue
            im=Image.open(f).convert('RGB').resize((950,534),Image.LANCZOS)
            ImageDraw.Draw(im).text((8,6),f'{s[k]} м, {W[c[k][1]]}, {H[c[k][2]]}',font=font,fill='white',stroke_width=2,stroke_fill='black')
            b.paste(im,((k-q)%2*950,(k-q)//2*535))
        b.save(tmp/f'{name}_лист{q//4+1}.jpg',quality=90)
if __name__=='__main__':sys.exit(main())
