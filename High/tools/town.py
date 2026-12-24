# Blender: village houses with real openings, church, chalet, port cranes, warehouse, ship, wind turbine
import sys,os,math; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy,numpy as np
import truck as K
from truck import *
from truck import mesh as M_
K.BEND[0]=0.
rs=np.random.default_rng(8)
def quadsheet(n,vs,fs,out=None,smooth=20): return M_(vs,fs,n,smooth=smooth,out=out)
def facade(o,u,W,H,ops,mat_,n,gable=0.,style='sash',sill='stonetrim',depth=.16,band=None):
    """wall in the plane o + u*x + up*y with outward normal n and openings (x0,x1,y0,y1,kind)"""
    o,u,n=map(lambda a:np.array(a,float),(o,u,n)); P=lambda x,y,d=0.:tuple(o+u*x+np.array([0,y,0])-n*d)
    xs=sorted({0,W,*[a for q in ops for a in q[:2]]}); ys=sorted({0,H,*([band] if band else []),*[a for q in ops for a in q[2:4]]}); cells={}
    for i in range(len(xs)-1):
        for j in range(len(ys)-1):
            cx,cy=(xs[i]+xs[i+1])/2,(ys[j]+ys[j+1])/2
            if any(a<cx<b and c<cy<d for a,b,c,d,*_ in ops): continue
            m=mat_ if not band or cy<band else 'timberwall'; cells.setdefault(m,[]).append([P(xs[i],ys[j]),P(xs[i+1],ys[j]),P(xs[i+1],ys[j+1]),P(xs[i],ys[j+1])])
    for m,c in cells.items(): quadsheet(m,[p for q in c for p in q],[(4*i,4*i+1,4*i+2,4*i+3) for i in range(len(c))],out=tuple(n))
    if gable: quadsheet(mat_ if not band else 'timberwall',[P(0,H),P(W,H),P(W/2,H+gable)],[(0,1,2)],out=tuple(n))
    def bx(m,x,y,w,h,d0,d1,b=.006):
        c=o+u*x+np.array([0,y,0])-n*(d0+d1)/2; s=[abs(u[0])*w+abs(n[0])*abs(d1-d0),h,abs(u[2])*w+abs(n[2])*abs(d1-d0)]; box(m,tuple(c),tuple(s),b,seg=1)
    for a,b,c,d,kind,*_ in ops:
        q=[P(a,c),P(b,c),P(b,d),P(a,d),P(a,c,depth),P(b,c,depth),P(b,d,depth),P(a,d,depth)]
        M_(q,[(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],mat_ if mat_ in('plaster','timberwall') else 'stonetrim',smooth=10)
        w,h=b-a,d-c; x,y=(a+b)/2,(c+d)/2
        if kind=='door':
            bx('doorpaint',x,y,w-.1,h-.06,depth-.02,depth+.05,.01); [bx('doorpaint',x+dx*(w*.22),y+dy,w*.32,h*.30,depth-.045,depth,.012) for dx in (-1,1) for dy in (-h*.24,h*.14)]; bx('white',x,d-.04,w,.10,depth-.06,depth+.02); [bx('white',xx,y,.08,h,depth-.06,depth+.02) for xx in (a+.04,b-.04)]; bx('brass',b-.2,c+h*.46,.03,.12,depth-.08,depth-.04); bx('stonetrim',x,c-.06,w+.5,.14,-.42,.05,.02); continue
        if kind=='gate':
            bx('oldwood',x,y,w,h,depth-.02,depth+.06,.0); [bx('oldwood',a+w*(k+.5)/9,y,w/9-.012,h,depth-.05,depth,.006) for k in range(9)]; [bx('iron',x,yy,w*.9,.06,depth-.07,depth-.04) for yy in (c+h*.2,c+h*.8)]; continue
        g='glasslit' if rs.random()<.42 else 'glassdark'; quadsheet(g,[P(a,c,depth*.8),P(b,c,depth*.8),P(b,d,depth*.8),P(a,d,depth*.8)],[(0,1,2,3)],out=tuple(n))
        e=.065; [bx('white',xx,y,e,h,depth*.45,depth*.95) for xx in (a+e/2,b-e/2)]; [bx('white',x,yy,w,e,depth*.45,depth*.95) for yy in (c+e/2,d-e/2)]
        bx('white',x,y,.045 if style=='casement' else .032,h,depth*.55,depth*.85); bx('white',x,y+(h*.02 if style=='sash' else h*.16),w,.05,depth*.42,depth*.9)
        if style=='sash': [bx('white',x,yy,w,.022,depth*.6,depth*.82) for yy in (c+h*.26,c+h*.76)]
        bx(sill,x,c-.05,w+.22,.09,-.07,depth*.6,.012); 
        if kind!='plain' : bx(sill,x,d+.09,w+.30,.18,-.025,.02,.006)
        if kind=='shutter': [bx('shutter',xx,y,.40,h+.04,-.05,-.01,.01) for xx in (a-.22,b+.22)]; [bx('shutter',xx,c+h*(k+.5)/9,.31,.04,-.065,-.03,0) for xx in (a-.22,b+.22) for k in range(9)]
        if kind=='box' : bx('oldwood',x,c-.02,w+.1,.20,-.30,-.06,.01); [bx('flower%d'%rs.integers(0,3),a+w*(k+.5)/8,c+.15+rs.uniform(-.03,.05),.15,.16,-.30-rs.uniform(-.03,.05),-.10,.05) for k in range(8)]
def roof(W,D,H,rise,mat_,over=.38,eave=.34,z0=None,thick=.13,x0=0.,ridge=True,bargeboard='white'):
    hw=D/2; sl=math.hypot(hw,rise); L=W+2*over
    for s in (-1,1):
        nx=(0,hw/sl,s*rise/sl); e=(hw+eave); y=lambda z:H+rise*(1-abs(z)/hw)
        # courses give the roof a stepped silhouette
        n=int((sl+eave)/.30); vs=[];fs=[]
        for k in range(n):
            z_a,z_b=s*e*(1-k/n),s*e*(1-(k+1)/n); up=.035
            i=len(vs); vs+=[(x0-L/2,y(z_a)+up+.02,z_a),(x0+L/2,y(z_a)+up+.02,z_a),(x0+L/2,y(z_b)+.02,z_b),(x0-L/2,y(z_b)+.02,z_b),(x0-L/2,y(z_a)+.0,z_a),(x0+L/2,y(z_a)+.0,z_a)]; fs+=[(i,i+1,i+2,i+3),(i+4,i+5,i+1,i)]
        quadsheet(mat_,vs,fs,out=(0,1,s*.5),smooth=5)
        quadsheet('white2',[(x0-L/2,y(e)-thick,s*e),(x0+L/2,y(e)-thick,s*e),(x0+L/2,y(0)-thick,0),(x0-L/2,y(0)-thick,0)],[(0,1,2,3)],out=(0,-1,0))
        for xx in (x0-L/2,x0+L/2):
            quadsheet(bargeboard,[(xx,y(e)-thick-.05,s*e),(xx,y(e)+.06,s*e),(xx,y(0)+.05,0),(xx,y(0)-thick-.05,0)],[(0,1,2,3)],out=(math.copysign(1,xx-x0),0,0)); 
        tube('gutter',[(x0-L/2,y(e)-.02,s*(e+.05)),(x0+L/2,y(e)-.02,s*(e+.05))],.055,8); tube('gutter',[(x0+W/2-.15,y(e)-.05,s*(e+.03)),(x0+W/2-.12,H-.45,s*(hw+.08)),(x0+W/2-.12,.1,s*(hw+.08))],.04,8)
    if ridge: 
        for k in range(int(L/.42)): box('ridge',(x0-L/2+.21+k*.42,H+rise+.05,0),(.41,.10,.26),.045,seg=2)
def chimney(x,z,y0,y1,w=.72,d=.72,pots=2,mat_='brick'):
    box(mat_,(x,(y0+y1)/2,z),(w,y1-y0,d),0); box(mat_,(x,y1-.18,z),(w+.12,.13,d+.12),0); box('stonetrim',(x,y1+.03,z),(w+.16,.08,d+.16),.01)
    for i in range(pots): lathe('claypot',[(0,.13),(.05,.14),(.08,.115),(.40,.10),(.44,.125),(.48,.12),(.48,.08)],(x+(i-(pots-1)/2)*.32,y1+.06,z),(0,1,0),16)
def body(W,D,H,mat_,front,back,left,right,rise,**k):
    facade((-W/2,0,D/2),(1,0,0),W,H,front,mat_,(0,0,1),**k); facade((W/2,0,-D/2),(-1,0,0),W,H,back,mat_,(0,0,-1),**k)
    facade((W/2,0,D/2),(0,0,-1),D,H,right,mat_,(1,0,0),gable=rise,**k); facade((-W/2,0,-D/2),(0,0,1),D,H,left,mat_,(-1,0,0),gable=rise,**k)
win=lambda x,y,w=.95,h=1.35,k='win':(x-w/2,x+w/2,y,y+h,k)
def row(xs,ys,**k): return [win(x,y,**k) for x in xs for y in ys]
def cottage():
    W,D,H,r=9.6,6.4,5.1,2.9; f=row([1.6,4.8,8.0],[3.05])+[win(1.6,.85),win(8.0,.85),(4.25,5.35,0,2.15,'door')]
    body(W,D,H,'stone',f,row([2,7.6],[.85,3.05]),row([3.2],[3.05]),row([3.2],[.85,3.05]),r); roof(W,D,H,r,'slate'); chimney(-W/2+.45,0,H,H+r+1.2,.9,.8); chimney(W/2-.45,0,H,H+r+1.2,.9,.8)
    # porch
    for s in (-1,1): box('stone',(s*.95,1.1,D/2+.5),(.28,2.2,1.0),0); quadsheet('slate',[(0,3.15,D/2),(0,3.15,D/2+1.25),(s*1.35,2.15,D/2+1.25),(s*1.35,2.15,D/2)],[(0,1,2,3)],out=(s,1,0))
    quadsheet('white',[(-1.2,2.2,D/2+1.05),(1.2,2.2,D/2+1.05),(0,3.05,D/2+1.05)],[(0,1,2)],out=(0,0,1)); box('stone',(-W/2-2.2,1.2,-.6),(4.4,2.4,4.6),0); quadsheet('slate',[(-W/2-4.6,2.3,2.0),(-W/2,2.3,2.0),(-W/2,3.7,-.6),(-W/2-4.6,3.7,-.6)],[(0,1,2,3)],out=(0,1,.5)); quadsheet('slate',[(-W/2-4.6,2.3,-3.2),(-W/2,2.3,-3.2),(-W/2,3.7,-.6),(-W/2-4.6,3.7,-.6)],[(0,1,2,3)],out=(0,1,-.5)); box('oldwood',(-W/2-2.4,1.0,1.74),(1.1,2.0,.08),.01)
    finish('house0')
def brick():
    W,D,H,r=10.4,7.0,5.5,3.5; f=row([1.5,3.9,6.5,8.9],[3.35],w=1.05,h=1.5)+[win(1.5,.9,1.05,1.55,'box'),win(3.9,.9,1.05,1.55,'box'),win(8.9,.9,1.05,1.55,'box'),(6.0,7.05,0,2.25,'door')]
    body(W,D,H,'brick',f,row([2,8.4],[.9,3.35]),row([1.8,5.2],[.9,3.35]),row([1.8,5.2],[.9,3.35]),r,style='casement'); roof(W,D,H,r,'claytile'); chimney(-2.6,.8,H+1.4,H+r+1.35,.95,.7,3); box('stonetrim',(0,.22,0),(W+.10,.44,D+.10),.01); box('stonetrim',(0,2.86,0),(W+.06,.12,D+.06),.01)
    for x in (-2.6,2.6):
        z=1.9; y=H+1.15; box('white',(x,y+.62,z+.65),(1.5,1.25,1.3),.01); quadsheet('glasslit' if x<0 else 'glassdark',[(x-.52,y+.18,z+1.31),(x+.52,y+.18,z+1.31),(x+.52,y+1.1,z+1.31),(x-.52,y+1.1,z+1.31)],[(0,1,2,3)],out=(0,0,1)); box('white',(x,y+.64,z+1.33),(.05,.95,.04),0); [quadsheet('claytile',[(x,y+1.95,z-1.2),(x,y+1.95,z+1.55),(x+s*1.0,y+1.15,z+1.55),(x+s*1.0,y+1.15,z-1.2)],[(0,1,2,3)],out=(s,1,0)) for s in (-1,1)]; quadsheet('white',[(x-.75,y+1.25,z+1.3),(x+.75,y+1.25,z+1.3),(x,y+1.85,z+1.3)],[(0,1,2)],out=(0,0,1))
    finish('house1')
def terrace():
    W,D,H,r=17.4,6.8,5.3,3.1; f=[]
    for u in range(3): f+=[win(u*5.8+1.4,.85,1.1,1.45),win(u*5.8+1.4,3.25,1.0,1.4),win(u*5.8+4.2,3.25,1.0,1.4),(u*5.8+3.7,u*5.8+4.7,0,2.2,'door')]
    body(W,D,H,'brick2',f,row([2,6,11,15],[.85,3.25]),row([3.4],[3.25]),row([3.4],[.85,3.25]),r); roof(W,D,H,r,'slate')
    for x in (-W/2+.5,-W/2+5.8,W/2-5.8,W/2-.5): chimney(x,.0,H+r-.8,H+r+1.25,.8,1.1,3)
    box('stonetrim',(0,2.78,0),(W+.05,.14,D+.05),.01); finish('house2')
def plaster():
    W,D,H,r=9.0,7.6,3.2,4.3; f=[win(1.5,.9,1.1,1.35,'shutter'),win(7.5,.9,1.1,1.35,'shutter'),(3.95,5.05,0,2.2,'door')]
    body(W,D,H,'plaster',f,row([2,7],[.9]),[win(2.2,.9,1.,1.3,'shutter'),win(5.4,.9,1.,1.3,'shutter')],[win(2.2,.9,1.,1.3,'shutter'),win(5.4,.9,1.,1.3,'shutter')],r,style='casement'); roof(W,D,H,r,'claytile',over=.5); chimney(1.8,-.9,H+2.6,H+r+.9,.7,.6,1,'plaster'); box('stone',(0,.3,0),(W+.08,.6,D+.08),0)
    for s in (-1,1):
        X=s*(W/2+.005)
        for z in (-1.0,1.0): 
            quadsheet('glasslit' if z*s>0 else 'glassdark',[(X+s*.02,H+.7,z-.42),(X+s*.02,H+.7,z+.42),(X+s*.02,H+1.9,z+.42),(X+s*.02,H+1.9,z-.42)],[(0,1,2,3)],out=(s,0,0)); [box('white',(X+s*.03,H+1.3,z+d),(.06,1.28,.07),0) for d in (-.45,0,.45)]; [box('white',(X+s*.03,H+y,z),(.06,.07,.97),0) for y in (.68,1.45,1.92)]
    finish('house3')
def barn():
    W,D,H,r=13.5,8.2,3.9,3.6; body(W,D,H,'brick2',[(4.6,8.4,0,3.3,'gate'),win(2,1.6,.8,.8,'plain'),win(11.4,1.6,.8,.8,'plain')],[win(3,1.6,.8,.8,'plain'),win(10,1.6,.8,.8,'plain')],[win(4.1,1.5,1.,.9,'plain')],[win(4.1,1.5,1.,.9,'plain')],r); roof(W,D,H,r,'claytile',over=.25); finish('house4')
def chalet():
    W,D,H,r=11.5,9.5,5.2,2.3; f=row([1.6,4.1,7.4,9.9],[3.1],w=.9,h=1.15,k='box')+[win(1.6,.95,1.,1.1,'shutter'),win(9.9,.95,1.,1.1,'shutter'),win(4.1,.95,1.,1.1,'shutter'),(6.9,7.9,0,2.1,'door')]
    # the ridge runs to the front: build turned by 90 degrees
    body(D,W,H,'plaster',row([2.5,7],[.95,3.1],w=.9,h=1.1),row([2.5,7],[.95,3.1],w=.9,h=1.1),f[::1],f[::1],r,style='casement',band=2.75); roof(D,W,H,r,'shingle',over=1.6,eave=1.25,bargeboard='timberwall')
    for s in (-1,1):
        X=s*(D/2+.62); box('timberwall',(X,2.78,0),(1.25,.12,W-.4),.01); box('timberwall',(X+s*.6,3.75,0),(.08,.12,W-.4),.01); [box('timberwall',(X+s*.6,3.27,-W/2+.35+k*.24),(.03,.86,.17),0) for k in range(int((W-.6)/.24))]
        [box('timberwall',(X+s*.56,1.95 if abs(z)>1 else 2.4,z),(.14,1.75 if abs(z)>1 else .7,.14),.01,r=(0,0,s*-.55)) for z in (-W/2+.4,W/2-.4)]; [box('flower%d'%(k%3),(X+s*.72,3.72+.03*(k%2),-W/2+.6+k*.42),(.24,.22,.36),.08) for k in range(int((W-1)/.42))]
    chimney(0,-1.4,H+1.4,H+r+1.0,.8,.8,1,'plaster'); finish('chalet')
def church():
    W,D,H,r=17,8.4,6.4,4.8; f=[win(3+k*3.6,1.5,1.0,3.2,'plain') for k in range(4)]; body(W,D,H,'stone',f,f,[],[],r,style='casement',depth=.3); roof(W,D,H,r,'slate',over=.15,eave=.25,bargeboard='stonetrim')
    for k in range(5):
        for s in (-1,1): box('stone',(-W/2+1.2+k*3.6,2.4,s*(D/2+.45)),(.75,4.8,.9),0); quadsheet('stonetrim',[(-W/2+.8+k*3.6,5.9,s*D/2),(-W/2+1.6+k*3.6,5.9,s*D/2),(-W/2+1.6+k*3.6,4.75,s*(D/2+.95)),(-W/2+.8+k*3.6,4.75,s*(D/2+.95))],[(0,1,2,3)],out=(0,1,s))
    X=-W/2-2.6; T=5.4; Ht=15.5
    for n,o,u in (((0,0,1),(X-T/2,0,T/2),(1,0,0)),((0,0,-1),(X+T/2,0,-T/2),(-1,0,0)),((1,0,0),(X+T/2,0,T/2),(0,0,-1)),((-1,0,0),(X-T/2,0,-T/2),(0,0,1))):
        ops=[(1.75,2.55,11.0,13.8,'louvre'),(2.85,3.65,11.0,13.8,'louvre'),(2.35,3.05,6.3,7.9,'plain')]+([(1.95,3.45,0,2.9,'door')] if n[0]<0 else []); facade(o,u,T,Ht,ops,'stone',n,depth=.3)
    for s in (-1,1):
        for t in (-1,1): box('stone',(X+s*T/2,7.0,t*T/2),(.95,14,.95),0); lathe('stonetrim',[(0,.45),(.3,.45),(1.9,.02)],(X+s*T/2,Ht+.55,t*T/2),(0,1,0),8,sm=10)
    box('stonetrim',(X,Ht+.12,0),(T+.5,.3,T+.5),.02); [box('stonetrim',(X+dx*(T/2),Ht+.6,dz*(T/2)),(T if dz else .3,.7,.3 if dz else T),.01) for dx,dz in ((1,0),(-1,0),(0,1),(0,-1))]
    lathe('slate',[(0,T*.50),(.6,T*.44),(13.5,.05),(13.6,.0001)],(X,Ht+.3,0),(0,1,0),8,sm=8); cyl('brass',(X,Ht+13.7,0),(X,Ht+15.4,0),.04); box('brass',(X,Ht+14.8,0),(.8,.07,.07),0); lathe('brass',[(-.18,.0001),(0,.18),(.18,.0001)],(X,Ht+14.0,0),(0,1,0),12)
    for n,p in (((0,0,1),(X,9.5,T/2+.03)),((-1,0,0),(X-T/2-.03,9.5,0))): lathe('white',[(0,.0001),(.05,.95),(0,1.05)],p,n,40); lathe('iron',[(.03,.95),(.06,1.05),(.0,1.08)],p,n,40); q=np.array(p)+np.array(n)*.08; box('iron',tuple(q+np.array([0,.3,0])),(.07,.62,.07),0); box('iron',tuple(q+np.array([.2*abs(n[2]),0,.2*abs(n[0])])),(.45 if n[2] else .05,.07,.45 if n[0] else .05),0)
    finish('church')
def beam(n,a,b,w,h): 
    a,b=np.array(a,float),np.array(b,float); d=b-a; L=np.linalg.norm(d); d/=L; up=np.array([0,1,0]) if abs(d[1])<.95 else np.array([1,0,0]); r=np.cross(d,up); r/=np.linalg.norm(r); u=np.cross(r,d); vs=[tuple(p+r*sx*w/2+u*sy*h/2) for p in (a,b) for sx,sy in ((-1,-1),(1,-1),(1,1),(-1,1))]; return M_(vs,[(0,1,2,3),(4,5,6,7)]+[(i,(i+1)%4,4+(i+1)%4,4+i) for i in range(4)],n,smooth=5)
def lattice(n,a,b,h,k,w=.12):
    a,b=np.array(a,float),np.array(b,float)
    beam(n,a,b,w*2,w*2); beam(n,a+[0,h,0],b+[0,h,0],w*2,w*2)
    for i in range(k): p,q=a+(b-a)*i/k,a+(b-a)*(i+1)/k; beam(n,p,q+[0,h,0],w,w) if i%2 else beam(n,p+[0,h,0],q,w,w); beam(n,q,q+[0,h,0],w,w)
def sts():
    m='craneblue'
    for z in (-9,9):
        beam(m,(-9,1.8,z),(-9,38,z),1.5,1.3); beam(m,(9,1.8,z),(9,38,z),1.5,1.3); beam(m,(-9,12,z),(9,12,z),1.2,1.5); beam(m,(-9,36.5,z),(9,36.5,z),1.2,1.6); beam(m,(-9,13,z),(9,35,z),.7,.7); beam(m,(-2,38,z*.55),(-9,38,z),.8,1.); beam(m,(-9,38,z),(-7,61,z*.35),.9,.9); beam(m,(9,38,z),(-7,61,z*.35),.7,.7)
        for x in (-9,9): 
            beam('dark',(x,1.0,z-3.2),(x,1.0,z+3.2),.9,1.0); [cyl('steel',(x-.35,.42,z+d),(x+.35,.42,z+d),.40,seg=14) for d in (-2.7,-1.3,1.3,2.7)]
    for x in (-9,9): beam(m,(x,14,-9),(x,14,9),1.1,1.5); beam(m,(x,37.4,-9),(x,37.4,9),1.1,1.5)
    for z in (-3.1,3.1): lattice(m,(-58,39,z),(26,39,z),2.6,34,.17); beam('galv',(-58,41.9,z*1.35),(26,41.9,z*1.35),.05,.05); beam('galv',(-58,41.4,z*1.35),(26,41.4,z*1.35),.05,.05)
    for i in range(29): x=-58+3*i; beam(m,(x,39,-3.1),(x,39,3.1),.18,.18)
    for z in (-3.15,3.15): [beam('steel',(-7,61,z),(x,41.6,z),.16,.16) for x in (-54,-32,20)]
    beam(m,(-7,61,-3.4),(-7,61,3.4),.8,.8); box('white',(17,44.2,0),(12,4.4,7.4),.1); [box('glassdark',(17,44.8,s*3.72),(9,.9,.04),0) for s in (-1,1)]
    for y in range(3,37,5): [box('galv',(10.6,y,-9+2.4*(k%2)),(1.6,.08,2.4),0) for k in (0,1)]; beam('galv',(10.9,y,-9.8),(10.9,y+5,-6),.7,.08); beam('galv',(11.3,y+1,-9.8),(11.3,y+6,-6),.04,.04)
    finish('sts')
def rtg():
    m='craneyellow'
    for z in (-3.4,3.4):
        for x in (-11.8,11.8): beam(m,(x,1.5,z),(x,20.5,z),.8,.9)
        beam(m,(-13.2,21,z),(13.2,21,z),1.0,1.5); beam('galv',(-13,22.9,z*1.2),(13,22.9,z*1.2),.05,.05)
    for x in (-11.8,11.8): 
        beam(m,(x,1.5,-4.6),(x,1.5,4.6),.9,.9); beam(m,(x,2.0,-3.4),(x,12,3.4),.3,.3); [lathe('rubber',[(-.28,.5),(-.3,.72),(-.24,.80),(.24,.80),(.3,.72),(.28,.5)],(x,.8,z),(1,0,0),22) for z in (-4.0,-2.6,2.6,4.0)]; box('white',(x*1.09,3.0,0),(1.3,2.2,3.4),.05)
    box('white',(-3,21.2,0),(3.8,2.2,5.4),.05); box('glassdark',(-6.4,18.6,0),(1.8,2.1,1.7),.06); box('dark',(-3,17.2,0),(2.4,.5,6.),.05); [beam('steel',(-3+dx,17.4,dz),(-3+dx,20.5,dz),.05,.05) for dx in (-.9,.9) for dz in (-2,2)]; finish('rtg')
def cargobox():
    import trailer as Q
    d=1.17; K.BEND[0]=0
    top=0
    Q.container_only()
def shed():
    W,D,H=62,44,10.5  # front towards -x
    for s,n in ((-1,(0,0,-1)),(1,(0,0,1))): quadsheet('cladding',[(-D/2,0,s*W/2),(D/2,0,s*W/2),(D/2,H,s*W/2),(0,H+2.2,s*W/2),(-D/2,H,s*W/2)],[(0,1,2,3,4)],out=n)
    # cladding ribs, plinth, dock doors with shelters and bumpers, canopy, gutter
    for x,o in ((-D/2,(-1,0,0)),(D/2,(1,0,0))): quadsheet('cladding',[(x,0,-W/2),(x,0,W/2),(x,H,W/2),(x,H,-W/2)],[(0,1,2,3)],out=o)
    [quadsheet('roofsheet',[(s*(D/2+.5),H-.02,-W/2-.4),(s*(D/2+.5),H-.02,W/2+.4),(0,H+2.25,W/2+.4),(0,H+2.25,-W/2-.4)],[(0,1,2,3)],out=(s*.1,1,0)) for s in (-1,1)]
    X=-D/2; box('concrete',(X-.1,.6,0),(.4,1.25,W+.2),.01); box('trimblue',(X-.12,H-.5,0),(.35,1.1,W+.3),.01); box('trimblue',(X-.1,5.6,0),(.25,.5,W+.1),.01)
    for k in range(11):
        z=-W/2+4.2+k*5.35; box('shutterdoor',(X-.06,2.85,z),(.10,3.1,2.9),0); [box('dark',(X-.10,1.42+j*.31,z),(.05,.02,2.9),0) for j in range(10)]; [box('rubber',(X-.42,2.95,z+s*1.68),(.72,3.5,.42),.03) for s in (-1,1)]; box('rubber',(X-.42,4.75,z),(.72,.5,3.78),.03); [box('rubber',(X-.38,1.05,z+s*1.0),(.25,.5,.28),.03) for s in (-1,1)]; box('white',(X-.2,5.05,z),(.05,.42,.42),0); box('lampbox',(X-.45,5.25,z+1.9),(.4,.16,.3),.02); [box('hatch',(X-.30,.45,z+s*2.3),(.16,.9,.16),.01) for s in (-1,1)]
    for k in range(20): box('glassdark',(X-.14,7.6,-W/2+2.3+k*3.02),(.06,1.2,2.6),0)
    for k in range(6): lathe('galv',[(0,.55),(.7,.55),(.75,.75),(1.0,.72),(1.15,.0001)],(3.5,H+1.7,-W/2+6+k*10),(0,1,0),18); box('galv',(-8,H+1.7,-W/2+9+k*9.5),(2.6,1.3,2.2),.04)
    [tube('gutter',[(X-.2,H-.3,z),(X-.2,.2,z)],.07,8) for z in (-W/2+1,-W/2+14.8,W/2-14.8,W/2-1)]; finish('shed')
def ship():
    L=150; w=23; n=60; m=12; P=[]
    for i in range(n+1):
        t=i/n; z=-L/2+L*t; bw=w/2*(1-max(0,(t-.78)/.22)**2.2)*(1-.35*max(0,(.06-t)/.06)); r=[]
        for j in range(m+1): v=j/m; y=-3+15.5*v+4.5*max(0,(t-.86)/.14)**2*v; f=bw*(1-(1-min(1,v*3.2))**3*.75)*(1-.55*max(0,(t-.72)/.28)*(1-v)); r.append((f,y,z+(5*v if t>.9 else 0)*(t-.9)*10))
        P.append(r)
    for s in (-1,1):
        a=len(P);b=len(P[0]); vs=[(s*p[0],p[1],p[2]) for r in P for p in r]; red=[];hull=[]
        for i in range(a-1):
            for j in range(b-1): (red if P[i][j][1]<1.0 else hull).append((i*b+j,i*b+j+1,(i+1)*b+j+1,(i+1)*b+j))
        quadsheet('hullred',vs,red,out=(s,0,0),smooth=50); quadsheet('hull',vs,hull,out=(s,0,0),smooth=50)
    quadsheet('deck',[(sx*w*.49,12.2,z) for sx,z in ((-1,-L/2),(1,-L/2),(1,L*.36),(.4,L*.47),(-.4,L*.47),(-1,L*.36))],[(0,1,2,3,4,5)],out=(0,1,0)); quadsheet('hull',[(sx*w*.33,y,-L/2) for sx,y in ((-1,-2),(1,-2),(1,12.4),(-1,12.4))],[(0,1,2,3)],out=(0,0,-1))
    for k in range(7): box('white',(0,14+k*2.9,-L*.36),(w*(.86 if k<6 else 1.05),2.85,13-.5*k),.08); [box('glassdark',(-w*.4+j*1.9,14.4+k*2.9,-L*.36+6.55-.25*k),(1.1,1.1 if k<6 else 1.7,.06),0) for j in range(11)]
    box('hullred',(0,37,-L*.42),(6,9,6),.6); [tube('white',[(sx*2,34.5,-L*.33),(0,44,-L*.33)],.2) for sx in (-1,1)]; [tube('white',[(s*w*.485,13.3,-L/2+4),(s*w*.485,13.3,L*.35)],.05,6) for s in (-1,1)]; finish('ship')
def turbine():
    lathe('white',[(0,2.2),(.4,2.15),(40,1.75),(78,1.25)],(0,0,0),(0,1,0),32); prism('white',[(-1.8,77.6),(-1.8,81.2),(1.8,81.2),(1.8,77.6)],-2.6,8.2,.7,seg=5); box('dark',(0,1.3,2.14),(1.1,2.2,.1),.02); finish('mast')
    def bl(a):
        rows=[];c,s=math.cos(a),math.sin(a)
        for t in np.linspace(0,1,16):
            r=1.6+38*t; ch=(1.5+2.0*math.sin(min(1,t/.22)*math.pi/2))*(1-t)**.75+.25; th=.95*(1-t)**1.4+.08; tw=.35*(1-t); ring=[]
            for q in np.linspace(0,2*math.pi,14,False): x=ch*.5*math.cos(q)+ch*.18; z=th*.5*math.sin(q)*(1-.5*math.cos(q)); X=x*math.cos(tw)-z*math.sin(tw); Z=x*math.sin(tw)+z*math.cos(tw); ring.append((X*c-r*s,X*s+r*c,Z-3.6))
            rows.append(ring)
        vs=[p for r in rows for p in r]; quadsheet('white',vs,[(i*14+j,i*14+(j+1)%14,(i+1)*14+(j+1)%14,(i+1)*14+j) for i in range(15) for j in range(14)],smooth=60)
    [bl(k*2*math.pi/3) for k in range(3)]; lathe('white',[(-5.6,.0001),(-5.3,.8),(-4.6,1.5),(-3.4,1.85),(-2.4,1.85)],(0,0,0),(0,0,1),28); finish('rotor')
w=os.environ.get('WHAT','cottage brick terrace plaster barn chalet church sts rtg shed ship turbine').split()
for f in w: globals()[f]()
