# Blender: four semitrailers. Origin = kingpin, z back, coordinates as in truck.py
import sys,os,math; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy,numpy as np
import truck as K
from truck import *
K.BEND[0]=0.
Z0,Z1=-1.50,12.02
def rear(low=False,deck=1.2):
    # bumper with lamp clusters, plates, under-run bar
    box('galv',(0,.86,Z1-.06),(2.48,.22,.10),.02)
    def s_(s):
        prism('black',[(s*.62,.77),(s*.62,.95),(s*1.225,.95),(s*1.225,.77)],Z1-.02,Z1+.045,.02)
        lathe('stop',[(.062,.0001),(.06,.05),(.045,.066)],(s*.72,.86,Z1),(0,0,1),24); lathe('stopring',[(.045,.066),(.055,.070),(.045,.074)],(s*.72,.86,Z1),(0,0,1),24)
        lathe('stop',[(.062,.0001),(.06,.05),(.045,.066)],(s*.88,.86,Z1),(0,0,1),24); lathe('stopring',[(.045,.066),(.055,.070),(.045,.074)],(s*.88,.86,Z1),(0,0,1),24)
        lathe('amberlamp',[(.062,.0001),(.06,.05),(.045,.066)],(s*1.04,.86,Z1),(0,0,1),24); box('reverse',(s*1.17,.86,Z1+.048),(.07,.12,.02),.008)
        for h in (.50,): box('hatch',(s*.86,h,Z1-.02),(.56,.13,.012),.002)
        box('galv',(s*.56,.66,Z1-.12),(.07,.34,.08),.01); box('dark',(s*.93,.42,11.42),(.56,.62,.014),.004)
        tube('rubberarm',[(s*1.2,.92,Z1),(s*1.33,.90,Z1+.05),(s*1.37,.88,Z1+.06)],.014); box('stop2',(s*1.38,.88,Z1+.075),(.05,.05,.02),.01); box('white2',(s*1.38,.88,Z1+.045),(.05,.05,.02),.01)
    both(s_)
    prism('galv',[(-1.20,.42),(-1.20,.57),(1.20,.57),(1.20,.42)],Z1-.09,Z1-.03,.018)
    box('plate',(0,.86,Z1+.0),(.52,.11,.012),.003); both(lambda s:box('black',(s*.30,.93,Z1+.02),(.05,.025,.05),.006))
    both(lambda s:lathe('rubber',[(0,.0001),(.05,.04),(.05,.055),(0,.065)],(s*.98,1.06,Z1+.0),(0,0,1),18))
def frame(deck,low=False):
    def s_(s):
        box('chassis',(s*.55,deck-.30,5.3),(.09,.42,13.1),.012); box('chassis',(s*.55,deck-.10,5.3),(.16,.016,13.2),0); box('chassis',(s*.55,deck-.51,6.6),(.16,.016,10.4),0)
        for z in (7.6,8.35,8.95,9.70,10.25,11.0): pass
        for z in (8.14,9.469,10.804):
            box('chassis',(s*.55,.62,z-.36),(.10,.36,.14),.02); lathe('rubber',[(-.12,.09),(-.09,.13),(-.04,.11),(0,.135),(.04,.11),(.09,.13),(.12,.09)],(s*.55,.66,z+.30),(0,1,0),20); box('chassis',(s*.55,.50,z),(.09,.07,.9),.012); cyl('dark',(s*.66,.48,z+.14),(s*.6,.86,z-.1),.03)
        # landing gear, side guards, boxes
        box('chassis',(s*.78,.78,2.45),(.13,.66,.13),.012); box('chassis',(s*.78,.52,2.45),(.10,.42,.10),.008); box('chassis',(s*.78,.32,2.45),(.26,.03,.24),.01)
        for y in (.56,.82): box('alu',(s*1.20,y,4.95),(.035,.12,3.7),.01)
        for z in (3.3,5.0,6.6): box('chassis',(s*1.13,.80,z),(.05,.62,.06),.006)
        # mudguard arcs over three axles
        n=30;vs=[]
        for z0 in (8.14,9.469,10.804):
            k=len(vs); base=[]
            for t in np.linspace(math.radians(38),math.radians(142),12):
                for x in (.80,1.23): base.append((s*x,.50+.585*math.sin(t),z0+.585*math.cos(t)))
            mesh(base,[(2*i,2*i+1,2*i+3,2*i+2) for i in range(11)],'dark',[('SOLIDIFY',dict(thickness=.012))],smooth=50)
        for i in range(9): box('amber',(s*1.249,deck-.03,-.9+i*1.55),(.012,.045,.10),.004)
    both(s_)
    for z in np.arange(-1.2,12.,.62): box('chassis',(0,deck-.13,float(z)),(2.36,.10,.05),0)
    for z in (8.14,9.469,10.804): cyl('chassis',(-1.0,.52,z),(1.0,.52,z),.075)
    prism('dark',[(-1.18,.50),(-1.18,.95),(-.72,.95),(-.72,.50)],5.6,6.9,.03); prism('dark',[(1.18,.46),(1.18,.96),(.70,.96),(.70,.46)],3.5,4.7,.04)
    lathe('dark',[(-.55,.0001),(-.52,.10),(-.46,.14),(.46,.14),(.52,.10),(.55,.0001)],(0,.62,6.9),(1,0,0),24)
    tube('dark',[(.78,.95,2.5),(1.05,.93,2.5),(1.16,.93,2.5)],.012); lathe('steel',[(0,.045),(.12,.045)],(0,deck-.42,0),(0,1,0),16)
def doors(mat_,deck,top,ribs=True,redframe=True,half=1.235):
    y0,y1=deck+.02,top-.03
    box('black',(0,(y0+y1)/2,Z1-.055),(2*half-.02,y1-y0,.02),0)
    def s_(s):
        box(mat_,(s*half/2,(y0+y1)/2,Z1-.03),(half-.05,y1-y0-.05,.035),.006)
        box('gasket',(s*.012,(y0+y1)/2,Z1-.012),(.018,y1-y0-.05,.02),.004)
        for x in (.24,1.02):
            cyl('zinc',(s*x,y0+.02,Z1+.022),(s*x,y1-.02,Z1+.022),.0165,seg=12)
            for y in (y0+.05,y0+.62,(y0+y1)/2+.15,y1-.55,y1-.05): box('zinc',(s*x,y,Z1+.008),(.085,.06,.045),.008)
            for y in (y0+.005,y1-.005): box('zinc',(s*x,y,Z1+.02),(.05,.05,.06),.01)
        for x,y in ((.24,y0+.38),(1.02,y0+.46)):
            box('zinc',(s*(x+.16 if x<.5 else x-.16),y,Z1+.045),(.34,.035,.018),.008); box('zinc',(s*(x+.27 if x<.5 else x-.27),y,Z1+.02),(.05,.075,.035),.01)
        for y in (y0+.16,y0+.80,(y0+y1)/2+.25,y1-.62,y1-.14):
            box('zinc',(s*(half-.045),y,Z1-.005),(.15,.075,.022),.006); cyl('zinc',(s*(half+.012),y-.05,Z1-.012),(s*(half+.012),y+.05,Z1-.012),.018,seg=10)
        if redframe:
            for a,b in (((s*(half-.02),y0+.02),(s*(half-.02),y1)),): 
                n=int((y1-y0)/.30)
                for i in range(n): box('redtape' if i%1==0 else 'white2',(s*(half-.055),y0+.18+i*(y1-y0-.2)/n,Z1-.008),(.045,.26,.006),0)
            for i in range(4): box('redtape',(s*(.13+i*.29),y1-.05,Z1-.008),(.27,.045,.006),0); box('redtape',(s*(.13+i*.29),y0+.055,Z1-.008),(.27,.045,.006),0)
        box('hazard',(s*.93,y0+.33,Z1-.008),(.13,.40,.006),0) if redframe else None
    both(s_)
def curtain():
    deck,top=1.20,3.98; frame(deck); rear(); H=1.245
    box('ply',(0,deck+.0,5.26),(2.44,.035,13.5),0); prism('alu',[(-H,deck-.10),(-H,deck+.045),(-1.18,deck+.045),(-1.18,deck-.10)],Z0,Z1,.008); prism('alu',[(H,deck-.10),(H,deck+.045),(1.18,deck+.045),(1.18,deck-.10)],Z0,Z1,.008)
    # roof: rails, tarp stretched over bows
    both(lambda s:prism('alu',[(s*H,top-.13),(s*H,top),(s*1.17,top),(s*1.17,top-.13)],Z0,Z1,.014))
    n=57;m=9;vs=[(-1.2+2.4*j/(m-1),top-.008+.022*math.sin(math.pi*j/(m-1))-.014*abs(math.sin(math.pi*i/4.)),Z0+.05+(Z1-Z0-.1)*i/(n-1)) for i in range(n) for j in range(m)]
    mesh(vs,[(i*m+j,i*m+j+1,(i+1)*m+j+1,(i+1)*m+j) for i in range(n-1) for j in range(m-1)],'roof',smooth=60,out=(0,1,0))
    # curtains with tension waves near straps
    nz=420;ny=22
    for s in (-1,1):
        vs=[];uv=[]
        for i in range(nz):
            z=Z0+.09+(Z1-Z0-.16)*i/(nz-1)
            for j in range(ny):
                v=j/(ny-1); y=deck-.045+(top-.10-deck+.045)*v
                ph=(z-Z0)/.535*2*math.pi; e=.013*math.cos(ph)*math.exp(-v*9)+.005*math.cos(ph*1.0)*math.exp(-(1-v)*14)+.007*math.sin(z*1.9+1.3*s+v*2.2)*math.sin(math.pi*v)+.0035*math.sin(z*5.3+v*7)
                vs.append((s*(H+.012+e),y,z)); 
        o=mesh(vs,[(i*ny+j,i*ny+j+1,(i+1)*ny+j+1,(i+1)*ny+j) for i in range(nz-1) for j in range(ny-1)],'tarp'+('l' if s<0 else 'r'),smooth=70,out=(s,0,0))
        me=o.data; u=me.uv_layers.new(name='UVMap')
        for l in me.loops:
            c=me.vertices[l.vertex_index].co; u.data[l.index].uv=((-c.y-Z0)/(Z1-Z0) if s>0 else 1-(-c.y-Z0)/(Z1-Z0),(c.z-deck)/(top-deck))
        for i in range(25):
            z=Z0+.27+i*.535
            box('strap',(s*(H+.028),deck+.12,z),(.006,.44,.048),.001); box('zinc',(s*(H+.036),deck+.06,z),(.016,.10,.062),.006); box('black',(s*(H+.046),deck+.09,z),(.012,.045,.05),.004); box('zinc',(s*(H+.022),deck-.09,z),(.018,.07,.04),.006)
        prism('alu',[(s*(H+.01),deck-.1),(s*(H+.01),top),(s*1.1,top),(s*1.1,deck-.1)],Z0-.0,Z0+.07,.02); prism('alu',[(s*(H+.005),deck-.1),(s*(H+.005),top),(s*1.17,top),(s*1.17,deck-.1)],Z1-.09,Z1-.02,.015)
    box('panel',(0,(deck+top)/2,Z0+.02),(2.42,top-deck,.05),.02); 
    for i in range(7): box('panel',((i-3)*.34,(deck+top)/2,Z0-.01),(.03,top-deck-.2,.02),.008)
    box('alu',(0,top-.05,Z1-.04),(2.46,.12,.08),.014); doors('panel',deck,top-.10); finish('curtain')
def container(alone=False):
    deck=1.17 if not alone else -.04; top=deck+.04+2.90;
    if not alone: frame(deck); rear()
    H=1.219; y0=deck+.04
    # skeletal twistlocks
    for z in () if alone else (Z0+.18,Z1-.25,5.0): both(lambda s:box('chassis',(s*1.1,deck-.05,z),(.30,.16,.24),.02)); 
    for z in () if alone else (Z0+.18,Z1-.25,5.0): box('chassis',(0,deck-.12,z),(2.3,.16,.18),.01)
    # corrugated walls: trapezoid profile
    def corr(s,axis):
        p=.278; prof=[(0,0),(.072,0),(.140,.036),(.212,.036)]; pts=[]
        L=(Z1-.12)-(Z0+.12) if axis=='z' else 2*H-.24; k=int(L/p); st=L/k
        for i in range(k): pts+=[(i*st+a*st/p,d) for a,d in prof]
        pts.append((L,0)); vs=[]
        for a,d in pts:
            for y in (y0+.15,y0+2.78): vs.append((s*(H-.012-d),y,Z0+.12+a) if axis=='z' else (-H+.12+a,y,Z0+.03+d))
        mesh(vs,[(2*i,2*i+1,2*i+3,2*i+2) for i in range(len(pts)-1)],'steelpaint',smooth=10,out=(s,0,0) if axis=='z' else (0,0,-1))
    corr(1,'z'); corr(-1,'z'); corr(1,'x')
    def s_(s):
        box('steelpaint',(s*(H-.05),y0+.08,(Z0+Z1)/2),(.10,.16,Z1-Z0-.1),.008); box('steelpaint',(s*(H-.04),y0+2.83,(Z0+Z1)/2),(.08,.10,Z1-Z0-.1),.008)
        for z in (Z0+.06,Z1-.07): box('steelpaint',(s*(H-.05),y0+1.45,z),(.10,2.8,.10),.01)
        for z in (Z0+.09,Z1-.10):
            for y in (y0+.06,y0+2.84): box('steelpaint',(s*(H-.075),y,z),(.17,.125,.18),.014); box('black',(s*(H+.0105),y,z),(.004,.055,.10),.002)
        box('black',(s*(H-.075),y0+.06,Z1-.008),(.08,.055,.004),0); box('black',(s*(H-.075),y0+2.84,Z1-.008),(.08,.055,.004),0)
    both(s_)
    n=48; vs=[]
    for i in range(n+1):
        z=Z0+.1+(Z1-Z0-.2)*i/n; d=.0 if (i%2) else .02
        for x in (-H+.05,H-.05): vs.append((x,y0+2.86-d,z))
    mesh(vs,[(2*i,2*i+1,2*i+3,2*i+2) for i in range(n)],'steelpaint',smooth=10,out=(0,1,0))
    box('steelpaint',(0,y0+2.83,Z1-.06),(2.3,.13,.10),.01); box('steelpaint',(0,y0+.07,Z1-.06),(2.3,.14,.10),.01)
    # doors with three recessed bands each
    def d_(s):
        for i in range(3): 
            box('steelpaint',(s*.60,y0+.62+i*.84,Z1-.055),(1.10,.62,.03),.012); box('steelpaint',(s*.60,y0+.62+i*.84,Z1-.036),(1.0,.30,.016),.012)
        box('steelpaint',(s*.60,y0+1.45,Z1-.07),(1.14,2.58,.02),0)
        for x in (.22,.90):
            cyl('zinc',(s*x,y0+.10,Z1+.0),(s*x,y0+2.80,Z1+.0),.0175,seg=12)
            for y in (.17,.72,1.45,2.2,2.72): box('zinc',(s*x,y0+y,Z1-.014),(.09,.07,.045),.008)
            box('zinc',(s*(x+.13),y0+.92,Z1+.022),(.34,.034,.016),.007); box('zinc',(s*(x+.27),y0+.92,Z1-.005),(.06,.09,.03),.008)
        for y in (.30,1.02,1.86,2.56): box('zinc',(s*(H-.10),y0+y,Z1-.02),(.14,.10,.03),.008)
        for y in (.0,): box('gasket',(s*.03,y0+1.45,Z1-.05),(.05,2.58,.02),.004)
    both(d_); finish('box' if not alone else ('cargobox' if cyl.__name__=='cyl' else 'cargolow'))
def loose(): container(True)
def looselow():
    # distant stacks: same corrugation, no door gear
    import truck
    global box,cyl
    b0,c0=box,cyl
    box=lambda n,c,s,b=0,r=(0,0,0),seg=1,**k: b0(n,c,s,0,r,1) if n=='steelpaint' else None
    cyl=lambda *a,**k:None
    container(True); box,cyl=b0,c0
def tank():
    deck=1.10; frame(deck); rear(); yc=2.50; ax,ay=1.20,1.16
    def body(n,z0,z1,g=0.,seg=72): 
        vs=[((ax+g)*math.cos(t),yc+(ay+g)*math.sin(t),z) for z in (z0,z1) for t in np.linspace(0,2*math.pi,seg,False)]; return mesh(vs,[(i,(i+1)%seg,seg+(i+1)%seg,seg+i) for i in range(seg)],n,smooth=50)
    def head(z,d,n='inox',seg=72):
        vs=[];R=14
        for k in range(R): a=math.pi/2*k/(R-1); vs+=[(ax*max(0.,math.cos(a))**.72*math.cos(t),yc+ay*max(0.,math.cos(a))**.72*math.sin(t),z+d*.40*math.sin(a)) for t in np.linspace(0,2*math.pi,seg,False)]
        mesh(vs,[(k*seg+i,k*seg+(i+1)%seg,(k+1)*seg+(i+1)%seg,(k+1)*seg+i) for k in range(R-1) for i in range(seg)],n,smooth=60)
    body('inox',Z0+.46,Z1-.62); head(Z0+.46,-1.); head(Z1-.62,1.)
    for i in range(10): 
        z=Z0+.46+(Z1-Z0-1.08)*i/9; body('inoxband',z-.03,z+.03,.012)
    both(lambda s:(prism('dark',[(s*.62,1.02),(s*.62,1.55),(s*.95,1.62),(s*.70,1.02)],Z0+.5,Z1-.8,.01),cyl('inox',(s*1.12,1.36,Z0+.7),(s*1.12,1.36,Z1-1.0),.105),lathe('steel',[(0,.115),(.03,.125),(.06,.115),(.06,.0001)],(s*1.12,1.36,Z1-1.0),(0,0,1),20),box('alu',(s*1.2,1.16,5.2),(.04,.1,12.6),.01)))
    # walkway, rails, manlids
    box('checker',(.48,3.70,5.2),(.42,.03,11.0),.004); box('checker',(-.48,3.70,5.2),(.42,.03,11.0),.004)
    for z in np.linspace(.0,10.6,9): cyl('alu',(.74,3.66,z),(.74,4.02,z),.014,seg=8); cyl('alu',(-.74,3.66,z),(-.74,4.02,z),.014,seg=8)
    for s in (-1,1): tube('alu',[(s*.74,4.02,-.1),(s*.74,4.02,10.7)],.017)
    for z in (1.4,4.2,7.0,9.6): lathe('inox',[(0,.26),(.10,.26),(.12,.28),(.14,.28),(.16,.24),(.19,.12),(.20,.0001)],(0,3.63,z),(0,1,0),32); lathe('steel',[(.13,.05),(.24,.05),(.25,.0001)],(.34,3.60,z),(0,1,0),14)
    # rear: ladder, valve cabinet, reflective circle, placards
    for s in (-1,1): tube('alu',[(.62+s*.19,1.12,Z1-.18),(.62+s*.19,3.2,Z1-.10),(.62+s*.19,3.72,Z1-.5),(.62+s*.19,3.95,Z1-.8)],.019)
    for i in range(9): cyl('alu',(.43,1.3+i*.27,Z1-.16+.009*i),(.81,1.3+i*.27,Z1-.16+.009*i),.013,seg=8)
    for i in range(44):
        t=2*math.pi*i/44
        if .15<math.cos(t)*.95/1. *1. and False: continue
        x,y=1.04*math.cos(t),yc+1.0*math.sin(t); box('redtape',(x,y,Z1-.545),(.115,.05,.006),0,r=(0,0,t+math.pi/2))
    box('placardo',(-.42,1.78,Z1-.215),(.42,.30,.012),.004); box('placardw',(-.42,2.32,Z1-.225),(.30,.30,.012),.004,r=(0,0,math.pi/4)); 
    prism('dark',[(-.7,1.02),(-.7,1.36),(.3,1.36),(.3,1.02)],Z1-.5,Z1-.12,.02); 
    for x in (-.5,-.2,.1): lathe('steel',[(0,.055),(.06,.055),(.07,.068),(.10,.068),(.10,.0001)],(x,1.19,Z1-.12),(0,0,1),18)
    both(lambda s:box('hazard',(s*.98,1.10,Z1-.02),(.46,.12,.01),.002)); box('galv',(0,1.02,Z1-.06),(2.48,.10,.1),.01); finish('tank')
def flat():
    deck=1.16; frame(deck,True); rear(True); H=1.245
    rs=np.random.default_rng(3)
    for i in range(18):
        x=-1.16+2.32*(i+.5)/18; box('deckwood',(x,deck+.012,5.26),(.122,.045,13.36),.004)
    both(lambda s:prism('trailerblue',[(s*H,deck-.17),(s*H,deck+.045),(s*1.17,deck+.045),(s*1.17,deck-.17)],Z0,Z1,.01)); box('trailerblue',(0,deck-.06,Z1-.03),(2.46,.21,.07),.012); both(lambda s:box('hazard',(s*.93,deck-.06,Z1+.008),(.5,.13,.006),0))
    box('trailerblue',(0,deck+.75,Z0+.03),(2.46,1.5,.06),.012); 
    for i in range(8): box('trailerblue',((i-3.5)*.31,deck+.75,Z0+.075),(.04,1.42,.04),.008)
    both(lambda s:[box('zinc',(s*1.255,deck-.10,Z0+.6+i*.95),(.02,.05,.10),.008) for i in range(14)])
    finish('flat')
    for g in range(3):  # each bundle separately, so it can shift and break loose
        zc=.95+g*4.1; L=3.86; rows,cols=11,8; tw,th=.146,.105
        for r in range(rows):
            y=.05+.07+th*(r+.5)+(.05 if r>=6 else 0)
            for c in range(cols*2):
                x=-1.10+2.2*(c+.5)/(cols*2); e=float(rs.normal(0,.012)); box('timber%d'%rs.integers(0,3),(x,y,e),(2.2/(cols*2)-.004,th-.006,L+e),.003,seg=1)
        for z in (-1.4,0,1.4):
            for x in (0,): box('timber0',(x,.055,z),(2.2,.09,.09),.004); box('timber1',(x,.05+.07+th*6+.022,z),(2.2,.04,.08),.003)
        h=.05+.07+th*rows+.05
        for z in (-1.15,1.15):
            box('strapband',(0,h+.006,z),(2.24,.006,.05),0)
            both(lambda s:(box('strapband',(s*1.118,h/2-.05,z),(.006,h+.1,.05),0),box('zinc',(s*1.13,.02,z),(.03,.16,.06),.008))); 
            both(lambda s:box('black',(s*1.10,h-.01,z),(.06,.06,.14),.012))
        finish('timber%d'%g)
for f in [globals()[n] for n in os.environ.get("WHAT","curtain container loose looselow tank flat").split()]: f()
