"""Схемы движения из headless-трассы краш-теста: вид сверху и сбоку по моментам времени.
python Tools/claude/sledplot.py ИМЯ [--src Work/claude/ws/crash] Удар:км/ч[:Тягач:Прицеп] ...
Запускает sled=trace и рисует Temp/claude/ИМЯ_plot.png."""
import sys,subprocess as sp,math
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent))
from run import root
from PIL import Image,ImageDraw
out=root/'Temp/claude'
argv=sys.argv[1:];src='Work/claude/ws/crash'
if '--src' in argv:
    k=argv.index('--src');src=argv[k+1];del argv[k:k+2]
name=argv[0];cases=argv[1:]
T=dict(Veldra=(3.55,1.44,False,3.97),Rovant=(3.74,1.43,False,3.82),Brannar=(3.98,1.48,True,3.53))
L=dict(Curtain=(8.03,11.98,4.0),Tanker=(7.53,11.38,3.6),Container=(7.83,11.31,3.95),Lowbed=(8.69,12.77,1.9))
times=[0,.1,.2,.4,.8,1.2,2,4]
W,H=560,330;scale=17
board=Image.new('RGB',(W*4,(H*2+150)*len(cases)),(245,245,242));d=ImageDraw.Draw(board)
def rot(x,z,a):return x*math.cos(a)+z*math.sin(a),-x*math.sin(a)+z*math.cos(a)
for row,case in enumerate(cases):
    p=case.split(':');hit,kmh=p[0],p[1];truck=p[2] if len(p)>2 else 'Brannar';trailer=p[3] if len(p)>3 else 'Lowbed'
    csv=out/f'{name}_{row}.csv'
    r=sp.run([sys.executable,str(root/'Tools/claude/run.py'),f'{name}_{row}','--headless','--src',src,'-n','0','--','sled=trace',f'hit={hit}',f'kmh={kmh}',f'truck={truck}',f'trailer={trailer}','time=6',f'out={csv}'],capture_output=True,text=True,encoding='utf-8')
    log=(out/f'{name}_{row}.log').read_text(encoding='utf-8',errors='replace')
    line=[l for l in log.splitlines() if l.startswith('Sled') or 'xception' in l]
    if not csv.exists():print(case,line[:2],r.stdout[-400:]);continue
    print('\n'.join(l[:250] for l in line[:2]))
    rows=[[float(v) for v in l.split(',')] for l in csv.read_text().splitlines()]
    base,tip,tandem,height=T[truck];bogie,tail,top=L[trailer]
    y0=row*(H*2+150)
    d.text((8,y0+4),case+'  '+(line[0][:200] if line else ''),fill=(0,0,0))
    for i,t in enumerate(times):
        q=min(rows,key=lambda v:abs(v[0]-t))
        ox=(i%4)*W;oy=y0+20+(i//4)*(H//2+W//4+20)
        cx=ox+(170 if hit!='Glance' else 90);cz=oy+120
        shift=0 if hit!='Glance' else max(0,-(q[3])*0)
        def P(x,z):
            # forward (-Z) to the right
            f=scale if hit!='Glance' else 9
            return cx+(-(z))*f*-1 if False else (cx+(-z if False else z)*f, cz-(-x)*f)
        def poly(pts,c,f=None):d.polygon([P(*p) for p in pts],outline=c,fill=f)
        def box(px,pz,a,x0,x1,z0,z1,c,f=None):
            pts=[]
            for x,z in((x0,z0),(x1,z0),(x1,z1),(x0,z1)):
                u,v=rot(x,z,a);pts.append((px+u,pz+v))
            poly(pts,c,f)
        # concrete
        if hit=='Full':box(0,0,0,-2.42,2.42,-1.76,0,(90,90,90),(190,190,185))
        if hit=='Offset':box(-2.42,0,0,-2.42,2.42,-1.76,0,(90,90,90),(190,190,185))
        if hit=='Oblique':
            a=math.radians(30);u,v=rot(.83,0,a);box(u,v,a,-2.42,2.42,-1.76,0,(90,90,90),(190,190,185))
        if hit=='Glance':
            a=math.pi/2-math.radians(12);u,v=rot(7.1,0,a);box(-1.27+u,v,a,-13.5,13.5,-.72,0,(90,90,90),(190,190,185))
        rail={'Full':3.89,'Offset':7.53,'Oblique':7.53,'Glance':11.17}[hit]
        d.line([P(rail,-40),P(rail,24)],fill=(120,150,200))
        a=q[4];front=-base-tip
        crush=q[15]
        box(q[1],q[3],a,-1.24,1.24,front+(0 if hit in('Offset','Oblique','Glance') else crush),-base+1.1,(150,30,30),(214,120,110))
        box(q[1],q[3],a,-.45,.45,-base+1.1,1.5 if tandem else 1,(90,90,90))
        b=q[10];box(q[7],q[9],b,-1.25,1.25,-1.55,tail,(40,60,120))
        for k in range((len(q)-19)//6):
            c=q[19+6*k:25+6*k]
            if any(c):d.ellipse([P(c[0],c[2])[0]-3,P(c[0],c[2])[1]-3,P(c[0],c[2])[0]+3,P(c[0],c[2])[1]+3],outline=(0,130,60))
        d.text((ox+6,oy),f't={q[0]:.2f} v={q[13]:.1f}/{q[14]:.1f} D={q[15]:.2f} F={q[16]:.2f} cab={q[17]:.2f}',fill=(20,20,20))
        # side view
        sy=oy+225;f=9
        d.line([(ox,sy),(ox+W-10,sy)],fill=(150,150,150))
        def side(px,py,pz,pit,pts,c):
            s=[]
            for z,y in pts:
                Z=z*math.cos(pit)+y*0;Y=y+z*math.sin(pit)
                s.append((ox+90+(pz+Z+y*-math.sin(pit)*1)*f,sy-(py+Y)*f))
            d.polygon(s,outline=c)
        side(q[1],q[2],q[3],q[5],[(front,.25),(front,height),(-base+1.1,height),(-base+1.1,1),(1,1),(1,.3)],(170,40,40))
        side(q[7],q[8],q[9],q[11],[(-1.55,1.1),(-1.55,top),(tail,top),(tail,1.1)],(40,60,120))
        for k in(-1.3,0,1.3):
            Y=q[8]+(bogie+k)*math.sin(q[11])+.5;Zz=q[9]+(bogie+k)*math.cos(q[11]);d.ellipse([ox+90+(Zz-.5)*f,sy-(Y+.5)*f,ox+90+(Zz+.5)*f,sy-(Y-.5)*f],outline=(40,60,120))
        for k in(-base,0):
            Y=q[2]+k*math.sin(q[5])+.5;Zz=q[3]+k*math.cos(q[5]);d.ellipse([ox+90+(Zz-.5)*f,sy-(Y+.5)*f,ox+90+(Zz+.5)*f,sy-(Y-.5)*f],outline=(170,40,40))
board.save(out/f'{name}_plot.png');print(out/f'{name}_plot.png')
