# Blender: five original unbranded cars. One skin per car, glazing, lamps and seams come from the shader by position
import sys,os,math,json; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy,bmesh,numpy as np
import truck as K
from truck import *
from scipy.interpolate import PchipInterpolator as P
CARS={
 # z: nose negative, tail positive. roof/hood line, half width line, belt line
 'saloon':dict(line=[(-2.32,.62),(-2.27,.74),(-2.05,.83),(-1.5,.93),(-1.02,1.0),(-.30,1.36),(.10,1.435),(.55,1.42),(1.10,1.26),(1.72,1.03),(2.12,1.00),(2.27,.93),(2.33,.70)],belt=[(-2.3,.60),(-1.0,.90),(.5,.95),(1.7,.99),(2.3,.90)],w=.91,glass=[-1.0,-.28,.62,1.66],side=[-.80,1.30],doors=[-.85,.22,1.18],roofw=.60,arch=[-1.40,1.40]),
 'estate':dict(line=[(-2.34,.62),(-2.29,.75),(-2.05,.85),(-1.5,.95),(-1.05,1.02),(-.34,1.38),(.10,1.46),(1.0,1.46),(1.75,1.40),(2.05,1.24),(2.28,.98),(2.36,.72)],belt=[(-2.3,.60),(-1.0,.91),(.5,.96),(2.0,1.0),(2.36,.92)],w=.915,glass=[-1.02,-.30,1.86,2.24],side=[-.82,1.90],doors=[-.86,.22,1.18],roofw=.61,arch=[-1.42,1.42]),
 'hatch':dict(line=[(-2.05,.62),(-2.0,.76),(-1.8,.87),(-1.35,.98),(-.98,1.05),(-.36,1.40),(.05,1.48),(.8,1.47),(1.42,1.40),(1.72,1.22),(1.94,.98),(2.02,.72)],belt=[(-2.0,.62),(-.9,.94),(.5,.98),(1.7,1.03),(2.02,.92)],w=.895,glass=[-.95,-.32,1.50,1.90],side=[-.76,1.46],doors=[-.80,.26,1.10],roofw=.60,arch=[-1.27,1.29]),
 'suv':dict(line=[(-2.30,.74),(-2.26,.92),(-2.02,1.04),(-1.5,1.12),(-1.02,1.17),(-.42,1.58),(.02,1.69),(1.0,1.70),(1.72,1.63),(1.98,1.45),(2.22,1.14),(2.30,.84)],belt=[(-2.3,.72),(-1.0,1.06),(.5,1.11),(1.9,1.15),(2.3,1.02)],w=.945,glass=[-.98,-.38,1.82,2.18],side=[-.80,1.82],doors=[-.84,.26,1.22],roofw=.66,arch=[-1.40,1.42]),
 'van':dict(line=[(-2.62,.78),(-2.57,.98),(-2.3,1.12),(-1.95,1.24),(-1.70,1.34),(-1.0,1.98),(-.62,2.16),(.2,2.22),(2.6,2.22),(2.80,2.16),(2.86,1.2)],belt=[(-2.6,.74),(-1.6,1.16),(.5,1.22),(2.86,1.22)],w=.99,glass=[-1.66,-.94,9.,9.2],side=[-1.42,-.42],doors=[-1.46,-.36,.95],roofw=.84,arch=[-1.72,1.62]),
}
def build(name,c):
    a=np.array(c['line']); top=P(a[:,0],a[:,1]); b=np.array(c['belt']); belt=P(b[:,0],b[:,1]); z0,z1=a[0,0],a[-1,0]; W=c['w']; low=.21 if name not in('suv',) else .27
    L=z1-z0; zs=np.unique(np.round(np.concatenate([z0+L*(np.linspace(0,1,64)),z0+.10*np.linspace(0,1,8)**1.6,z1-.10*np.linspace(0,1,8)**1.6]),4)); M=30; rows=[]
    for z in zs:
        t=(z-z0)/L; h=float(top(z)); be=min(float(belt(z)),h-.02)
        plan=(1-abs(2*t-1)**5.5*.17)-.15*max(0,1-(z-z0)/.30)**2.2-.10*max(0,1-(z1-z)/.24)**2.2; w=W*plan; up=max(0,h-be-.05); wr=w*.955-(W-c['roofw'])*min(1,up/.42)*.92
        sill=low+.10*max(0,1-(z-z0)/.5)+.12*max(0,1-(z1-z)/.6)
        prof=[(w*.86,sill),(w*.955,sill+.035),(w*.985,.40),(w,.55),(w*.996,.66),(w*.985,be-.06),(w*.955,be)]
        if up>.03: prof+=[(wr+(w*.955-wr)*.55,be+(h-be)*.42),(wr+(w*.955-wr)*.16,be+(h-be)*.80),(wr*.93,h-.030),(wr*.80,h-.006)]
        else: prof+=[(w*.90,h-.012+ .0),(w*.84,h+.0),(w*.74,h+.008),(w*.62,h+.013)]
        prof+=[(wr*.45 if up>.03 else w*.36,h+.012),(0,h+.018)]
        prof=np.array(prof); s=np.concatenate([[0],np.cumsum(np.hypot(*np.diff(prof,axis=0).T))]); s/=s[-1]; nod=np.arange(len(prof))/(len(prof)-1); q=np.linspace(0,1,M); px,py=P(nod,prof[:,0])(q),P(nod,prof[:,1])(q)
        rows.append([(float(x),float(y),float(z)) for x,y in zip(px,py)])
    vs=[];n=M*2-1
    for r in rows: vs+=[(-x,y,z) for x,y,z in r]+[p for p in r[::-1][1:]]
    fs=[(i*n+j,(i+1)*n+j,(i+1)*n+j+1,i*n+j+1) for i in range(len(rows)-1) for j in range(n-1)]
    fs+=[tuple(range(n)),tuple((len(rows)-1)*n+j for j in range(n))[::-1]]
    K.BEND[0]=0; o=mesh(vs,fs,'skin',smooth=48)
    for m in o.modifiers: pass
    box('dark',(0,low+.02,(z0+z1)/2),(W*1.7,.10,L-.35),.03)
    R=.335 if name in('saloon','estate','hatch') else (.372 if name=='suv' else .36)
    for s in (-1,1):
        for z in c['arch']:
            lathe('dark',[(-.25,.0001),(-.25,R*1.13),(.0,R*1.16)],(s*(W-.02),R,z),(s,0,0),28); 
            x=W-.10; lathe('rubber',[(-.10,R*.62),(-.105,R*.80),(-.095,R*.96),(-.06,R),(.06,R),(.095,R*.96),(.105,R*.80),(.10,R*.66)],(s*x,R,z),(s,0,0),32)
            lathe('rim',[(.10,R*.665),(.085,R*.63),(.02,R*.60)],(s*x,R,z),(s,0,0),32); lathe('drum',[(.015,.0001),(.015,R*.6)],(s*x,R,z),(s,0,0),24)
            for i in range(5):
                a=2*math.pi*i/5
                for d in (-.13,.13): 
                    t=a+d; v=[]
                    for rr,hw,xx in ((R*.16,.030,.075),(R*.64,.022,.092)):
                        for g in (-hw,hw): v.append((s*(x+xx),R+rr*math.cos(t)-g*math.sin(t),z+rr*math.sin(t)+g*math.cos(t)))
                    v+=[(p[0]-s*.03,p[1],p[2]) for p in v]; mesh(v,[(0,1,3,2),(4,6,7,5),(0,2,6,4),(1,5,7,3),(0,4,5,1),(2,3,7,6)],'rim',smooth=20)
            lathe('rim',[(.05,R*.2),(.095,R*.18),(.10,.0001)],(s*x,R,z),(s,0,0),18)
        # mirrors, handles
        mz=c['side'][0]+.16; my=float(belt(mz))+.10; box('skinplain',(s*(W+.10),my,mz),(.19,.125,.12),.045,seg=4); box('black',(s*(W+.0),my-.07,mz),(.10,.03,.06),.01); box('mirror',(s*(W+.10),my,mz+.062),(.15,.09,.004),.002)
        for dz in c['doors'][1:]: box('skinplain',(s*(W*.985),float(belt(dz))-.115,dz-.14),(.03,.028,.17),.012)
        if name in('estate','suv'): tube('chromedark',[(s*(c['roofw']-.06),float(top(-.1))-.02,-.1),(s*(c['roofw']-.05),float(top(.5))+.035,.5),(s*(c['roofw']-.05),float(top(1.6))-.0,1.6)],.014)
    fy=.47 if name!='van' else .55
    box('black',(0,fy,z0+.02),(1.04,.15,.07),.02,nx=6); [box('dark',(0,fy-.05+i*.035,z0-.018),(1.0,.008,.012),0) for i in range(4)]
    box('black',(0,(fy+.17),z0+.03),(.72,.07,.06),.02); box('plate',(0,fy+.02,z0-.024),(.52,.11,.008),.003); box('plate',(0,.60 if name!='van' else .78,z1+.006),(.52,.11,.008),.003)
    box('dark',(0,.33,z1-.05),(1.25,.14,.12),.03); tube('chromedark',[(.45,.27,z1-.12),(.45,.27,z1+.0)],.03)
    both(lambda s:tube('black',[(s*.30-.22,float(top(c['glass'][0]))+.02,c['glass'][0]-.02),(s*.30+.26,float(top(c['glass'][0]+.08))+.02,c['glass'][0]+.06)],.007))
    finish(name)
    return dict(glass=c['glass'],side=c['side'],doors=c['doors'],arch=c['arch'],R=R,ends=[z0,z1],w=W,belt=[float(belt(c['side'][0])),float(belt(c['side'][1]))],roof=[float(top(c['side'][0]+.55)),float(top(c['side'][1]-.35))])
info={n:build(n,c) for n,c in CARS.items()}
json.dump(info,open(OUT+'/cars.json','w'))
