"""Legend-less cartographic symbols for the playable ring. Coordinates in metres."""
import numpy as np
from math import cos,sin,pi
import cv2

def holdings(land,amount,height):
    rng=np.random.default_rng(855)
    n=land.shape[0]
    net=np.zeros_like(amount,dtype='f')
    def blanket(z):
        field=rng.normal(size=(z,z)).astype('f')
        return cv2.resize(field,(n,n),interpolation=cv2.INTER_CUBIC)
    for k in range(3):
        long,short=210-8*k,112+8*k
        zz,xx=np.ogrid[0:n,0:n]
        u=(xx*cos(k+.31)-zz*sin(k+.31)).astype('f')+blanket(29)*9+3000
        v=(xx*sin(k+.31)+zz*cos(k+.31)).astype('f')+blanket(51)*3+3000
        u/=long*.2
        v/=short*.2
        bands=blanket(15)
        density=(bands>-.32+.2*k)*amount*.814
        density*=np.clip((height-2.2)/2,0,1)
        h=rng.uniform(-1,1,(512,512)).astype('f')[v.astype('i')%512,u.astype('i')%512]
        cut=np.minimum(np.abs(u-np.rint(u))*long,np.abs(v-np.rint(v))*short)
        shadow=(1-clamp(cut,1.3,6.1))
        detail=(np.sin(v*53)+.6*np.cos(v*37))*4.2
        for c,(m,delta) in enumerate([(145,50),(145,26),(76,17)]):
            tint=(m+delta*h+detail)*(1-shadow*.48)
            land[:,:,c]+=density*(tint-land[:,:,c])
        net+=density
    return net

def clamp(u,a,b):
    return np.clip((u-a)/(b-a),0,1)

def accent(img,src,scale):
    rng=np.random.default_rng(345)
    data=np.genfromtxt(src/'path.csv',delimiter=',',names=True)
    mid=img.shape[0]/2
    def basis(s):
        i=round(s/10)%len(data)
        a=data[i]
        p=np.array((mid+a['x']*scale,mid+(a['z']-max(0,a['y'])*.62)*scale))
        f=np.array((a['fx'],a['fz']))
        r=np.array((-a['fz'],a['fx']))
        return p,r,f
    def point(p):return tuple(np.rint(p).astype('i'))
    Y=np.array((0,-1.))
    X=np.array((1.,0.))
    def line(p,q,c,w=1):
        cv2.line(img,point(p),point(q),c,w,cv2.LINE_AA)
    def poly(pts,c):
        cv2.fillConvexPoly(img,np.int32(np.rint(pts)),c,cv2.LINE_AA)
    def ellipse(p,s,c):
        cv2.ellipse(img,point(p),s,0,0,360,c,-1,cv2.LINE_AA)
    def house(p,a,b,sz=1,steeple=False,slate=False):
        a,b=a*sz,b*sz
        high=14 if steeple else 6
        e=Y*high*sz
        simple=(153,153,140) if slate else (188,103,63)
        light=(212,214,209) if slate else (240,177,119)
        poly([p-7*a-5*b,p-7*a+4*b,p+7*a+4*b+4*X,p+7*a-6*b+4*X],(41,58,50))
        for sign in [-1,1]:
            corner=p+a*sign*6
            poly([corner-b*4,corner+b*4,corner+b*4+e,corner-b*4+e],(158,147,122))
            poly([corner-b*4+e,corner+b*4+e,corner+e+Y*4*sz],(205,194,163))
            if b[1]*sign<0:continue
            u=p+sign*4*b
            poly([u-6*a,u+6*a,u+6*a+e,u-6*a+e],(227,214,173))
            for t in [-4,-2,2,4]:line(u+a*t+Y*1.1,u+a*t+e*.72,(96,92,81))
        if steeple:
            g=p+e
            poly([g-a*6-b*4,g+a*6-b*4,g+a*6+b*4,g-a*6+b*4],(193,186,174))
            poly([g-a*6,g+a*6,g+Y*17*sz],(43,51,51))
            line(g+Y*17*sz,g+Y*23*sz,(225,184,100))
        else:
            g=p+e
            for sign in [1,-1]:
                wall=g+sign*b*4.25
                h=g+Y*3.35*sz
                poly([h-a*6.7,h+a*6.7,wall+a*6.7,wall-a*6.7],light if (b[0]+b[1])*sign<0 else simple)
            line(g-a*6.7+Y*3.35*sz,g+a*6.7+Y*3.35*sz,light)
    def row(a,b,side,size):
        base=rng.uniform(18,39)
        for s in np.arange(a,b,66):
            p,r,f=basis(s)
            for i in range(size):
                if rng.random()<.30:continue
                q=p+r*side*(base+rng.uniform(-6,6)+16*i)+f*rng.uniform(-6,6)
                if a==7600:
                    q=p+r*(8+i*12)+4*f
                    line(p,q,(178,168,132),4)
                    line(q-f*6,q+f*7,(185,164,132),6)
                house(q,r,f,rng.uniform(.51,.89),False,rng.random()<.44)
    for s,e,side,sz in [(3750,4220,-1,3),(3920,4180,1,1),(7600,8040,1,1),(24800,25750,-1,2),(25520,25740,1,2),(26600,26970,-1,2),(26600,26970,1,1),(21460,21830,1,2),(16940,17170,-1,1),(840,1240,1,1)]:
        row(s,e,side,sz)
    for s in (4040,25370,26880):
        p,r,f=basis(s);house(p-r*26,r,f,.97,True,True)
    # Miniature berths. Mark bents, the crane's orange spreader and the apron.
    for s in range(13000,15520,312):
        p,r,f=basis(s)
        a=p+r*28
        poly([p+r*8-f*23,a-f*23,a+f*22,p+r*10+f*22],(129,132,121))
        house(p-r*24,r,f,1.82,False,True)
        for j in range(6):
            o=p+r*(13+5*(j%3))+f*(14-j*6)
            line(o,o+r*7,[(90,137,156),(150,68,55),(188,150,106),(125,148,147)][j%4],3)
        for k in [-1,1]:
            line(a+k*f*6,a+Y*22+k*f*3,(59,82,92),3)
            line(a+k*f*6,a+Y*22+k*f*3,(155,175,177))
        line(a+Y*22-r*9,a+Y*22+r*26,(230,179,93),2)
        line(a+Y*22,a+Y*35,(184,194,203),2)
        line(a+Y*35,a+Y*22+r*25,(192,204,212))
        line(a+Y*35,a+Y*22-r*8,(192,204,212))
    # Turbine marks by the A82.
    for s in (16510,17140,17960,19820,20640,22380,22810):
        p,r,f=basis(s)
        base=p+r*rng.choice([-1,1])*rng.uniform(41,72)
        top=base+Y*21
        line(base,top,(226,224,210),2)
        rot=rng.uniform(0,2*pi)
        for k in range(3):
            phi=rot+2*pi*k/3
            line(top,top+np.array((cos(phi),sin(phi)))*13,(248,244,227),1)
    for a,b in [(1600,1970),(4430,4720),(8770,9500),(11740,11940)]:
        for s in range(a,b,60):
            p,r,f=basis(s)
            line(p,p-13*Y,(83,101,103),3)
            line(p,p-11*Y,(205,202,183),2)
        for s in range(a,b,10):
            p,r,f=basis(s);q,_,_=basis(s+10)
            line(p,q,(141,146,148),6)
            if a==8770 and s in (8920,9340):
                for i in [-1,1]:
                    top=p+Y*38+i*r*5
                    line(p+r*5*i,top,(211,209,196),3)
                    for t in (-135,-84,84,135):
                        target,_,_=basis(s+t)
                        line(target,top,(187,197,197))
                line(p+Y*38-r*5,p+Y*38+r*5,(232,233,238),2)
    return img
