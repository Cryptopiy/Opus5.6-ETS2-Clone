"""Головные уборы и очки: миллиметры базовой головы, общий лист folk_gear."""
from core import *
import skull,atlas,rig
from garb import blob,zoned
from paint import *
LINES=dict(helmet=(46,-.10),flatcap=(53,-.17),cap=(47,-.20),police=(50,-.17),beanie=(40,-.33),glasses=None)
def headfield(g):return skull.base(g.P,False).astype('f')
def hats(only=None):
    P={};M=.001
    def G(dx,lo=(-122,-60,-150),hi=(122,175,190)):return Grid(lo,hi,dx)
    def keep(name,g,d,draw,budget=1.,dens=1.,tint=0,**k):
        if only and name.split('_')[0] not in only:return
        inner=(lambda c,n:((nrm(c-np.array([0,45.,50.]))*n).sum(1)<-.22)&(c[:,1]<(118 if name=='beanie' else 999))) if name not in('glasses','helmet_strap') else None
        p=blob(d,g,name,draw,None,budget,dens,soft=5.,**{'cav':3.,'ring':6.,'drop':inner,**k});p.tint=tint;P.setdefault(name.split('_')[0],[]).append(p);return p
    # --- каска
    g=G(2.1);x,y,z=g.P;ax=np.abs(x);h=headfield(g);yy=y+.10*(z-50);E=lambda c,r:ell(g.P,c,r)
    sh=E((0,46,58),(94,96,118));ribs=np.maximum(ell(g.P,(0,48,58),(99,103,121)),np.abs(ax-0)-11);sh=smin(sh,ribs,7);sh=smin(sh,np.maximum(ell(g.P,(0,47,58),(97,99.5,120)),np.abs(ax-34)-4.5),4);inn=E((0,43,58),(89.5,90,113));sh=np.maximum(sh,-inn);sh=np.maximum(sh,46-yy)
    ring=(np.hypot(x/101,(z-54)/np.where(z<54,142,122))-1)*104;br=np.maximum(np.maximum(ring,-(np.hypot(x/90,(z-58)/113)-1)*90),np.abs(yy-46+.06*np.maximum(-z-30,0)+.0021*x*x*ss(-4,-60,z)*ss(-2,30,(np.hypot(x/94,(z-58)/118)-1)*100))/np.sqrt(1+(.0055*x)**2)-2.0);d=smin(sh,br,3.5);lamp=box(g.P,(0,60,-66),(9,5,3),1.5)
    def dh(c):
        s=Cloth(c,(.95,.95,.95),.34);p=c['p0'];n=fbm((p[:,0],p[:,1],p[:,2]),.03,3,4);f=fbm((p[:,0],p[:,1],p[:,2]),.35,5,2);s.mul(1+.05*n);scr=np.exp(-(noise((p[:,0]*.3,p[:,1],p[:,2]*.3),(.5,.12,.5),8)/.05)**2)*ss(.3,1.2,n);s.mix(scr*.5,(.55,.52,.46),rough=.6);s.r+=.10*n;s.mul(1-.45*np.clip(-c['cav']/.10,0,1));st=np.maximum(np.abs(p[:,0])-13,np.abs(p[:,1]-70)-9);m=ss(.6,-.6,st)*(p[:,2]<-20);s.mix(m,(.16,.28,.46),rough=.4,tint=0);t=np.maximum(np.abs(p[:,0])-9,np.abs(p[:,1]-70)-1.3);s.mix(ss(.4,-.4,t)*(p[:,2]<-20),(.9,.9,.88),tint=0);inner=ss(-1,-4,ell((p[:,0],p[:,1],p[:,2]),(0,44,58),(92,93,115)));s.mul(1-.72*inner);return s.out()
    keep('helmet',g,d,dh,1.,1.,3)
    s=chain((ax,y,z),[((86,44,40),2.2),((76,-20,46),2.0),((62,-70,30),2.0),((36,-108,-8),2.0),((0,-119,-18),2.6)],2);s2=chain((ax,y,z),[((85,42,86),2.2),((80,-10,74),2.),((66,-62,34),2.)],2);keep('helmet_strap',g2:=Grid((-100,-128,-40),(100,60,110),1.8),np.minimum(chain((np.abs(g2.P[0]),g2.P[1],g2.P[2]),[((88,46,40),2.2),((79,-14,42),2.1),((64,-72,30),2.1),((38,-111,-10),2.1),((0,-126,-24),2.7)],2),chain((np.abs(g2.P[0]),g2.P[1],g2.P[2]),[((87,44,84),2.2),((83,-6,70),2.1),((70,-58,36),2.1)],2)),lambda c:Cloth(c,(.07,.07,.075),.85,0.).out(),.35,.6)
    # --- кепка-восьмиклинка
    g=G(2.0,(-122,-10,-150),(122,165,190));x,y,z=g.P;h=headfield(g);yy=y+.17*(z+25);n=2.2*fbm(g.P,.035,3,3)+1.1*fbm(g.P,.10,6,2);u=np.clip((yy-56)/40,0,1);aw=lerp(86,107,u**.7);cw=lerp(106,125,u**.7);wall=(np.hypot(x/aw,(z-46)/cw)-1)*aw;top=y-.10*(z-46)-(123-.0017*(x**2+(z-62)**2));cr=smax(smax(wall,top,20.),52-yy,3.);cr=smin(cr,ell(g.P,(0,70,-34),(82,24,50),rot((1,0,0),-.32)),24);cr=cr-n;band=np.maximum(h-6.5,np.abs(yy-56)-9);d=smin(cr,band,9);d=np.maximum(d,49-yy);d=np.maximum(d,-np.maximum(h-2.,yy-64))
    pk=np.maximum(np.hypot(x/93,(z-22)/118)*100-100,np.abs(yy-51.+.34*np.maximum(h-6.,0))-2.2);pk=np.maximum(np.maximum(pk,z-2),-(h-1.));d=smin(d,pk,5)
    def tweed(c):
        s=Cloth(c,(.86,.86,.86),.95);u,v=c['uv'].T;p=c['p0'];q=(np.abs(((u/3.4)%2)-1)*1.7+v)/2.2;hb=.5+.5*np.sin(q*np.pi*2);f=noise((u,v,u*0),1.4,5);s.mul(.72+.30*hb+.16*f);l=edge(((p[:,0]+200)%62)-31,1.0,.5)+edge(((p[:,2]+200)%62)-31,1.0,.5);s.mix(np.clip(l,0,1)*.35,(.62,.40,.25));s.h+=.22*hb+.12*f;an=np.arctan2(p[:,0],-(p[:,2]-45));sm=np.abs(((an/(np.pi/4))%1)-.5);r=np.hypot(p[:,0],p[:,2]-45);s.h-=.9*np.exp(-(sm*r*.785/1.1)**2)*(p[:,1]>62);s.mul(1-.35*np.exp(-(sm*r*.785/1.2)**2)*(p[:,1]>62));s.button(*[-999,-999],1.);return s.out()
    keep('flatcap',g,d,tweed,1.,1.,3)
    # --- бейсболка
    g=G(2.0,(-112,-25,-172),(112,150,175));x,y,z=g.P;h=headfield(g);yy=y+.20*(z+25);cr=h-7.5-.9*fbm(g.P,.05,4,3);cr=smin(cr,ell(g.P,(0,62,10),(76,62,48)),18);d=np.maximum(cr,44.5-yy);d=np.maximum(d,-np.maximum(h-2.2,yy-140));op=np.maximum(np.hypot(x/27,(yy-52)/22)-1,-(z-120)/60)*22;d=smax(d,-np.maximum(op,120-z),2.)
    pk=np.maximum(np.hypot(x/77,(z+14)/110)*90-90,np.abs(yy-46.+.0050*x*x*ss(-6,58,h-7.)+.06*np.maximum(-z-45,0))/np.sqrt(1+(.0085*x)**2)-2.1);pk=np.maximum(np.maximum(pk,z+4),-(h-4.));d=smin(d,pk,3);d=smin(d,ell(g.P,(0,117,55),(6,4,6)),2)
    def capd(col,wear=.5,badge=None):
        def f(c):
            s=Cloth(c,col,.9);p=c['p0'];u,v=c['uv'].T;s.mul(1+.10*noise((u,v,u*0),(2.6,.5,1),3)+.10*noise((u,v,u*0),(.5,2.6,1),4)+.10*fbm((p[:,0],p[:,1],p[:,2]),.04,6,3)+wear*.5*np.clip(c['cav']/.12,-.5,1));an=np.arctan2(p[:,0],-(p[:,2]-52));q=((an/(np.pi/3)+.5)%1)-.5;r=np.hypot(p[:,0],p[:,2]-52);dd=np.abs(q)*r*1.047;top=p[:,1]+.20*(p[:,2]+25)>50;s.h-=.7*np.exp(-(dd/.9)**2)*top;s.mul(1-.35*np.exp(-(dd/1.)**2)*top);l,g_=stitch(dd,p[:,1],3.,3.2,.45);s.mul(1+.35*l*top)
            pk=(p[:,2]<-26)&(p[:,1]+.20*(p[:,2]+25)<55);
            for k in range(5):e=np.hypot(p[:,0]/(76-8*k),(p[:,2]+18)/(106-8*k))*90-90;l,g_=stitch(e,p[:,0],-1.5,3.2,.5);s.mul(1+.25*l*pk)
            if badge is not None:q=rbox(p[:,0],p[:,1],0,76,19,10,3);m=ss(.4,-.4,q)*(p[:,2]<-10);s.mix(m,badge,tint=0,h=.6)
            return s.out()
        return f
    keep('cap',g,d,capd((.86,.86,.88)),1.,1.,3)
    # --- фуражка полиции
    g=G(2.2,(-142,0,-165),(142,168,206));x,y,z=g.P;h=headfield(g);yy=y+.17*(z+25);band=np.maximum(h-6.,np.maximum(50-yy,yy-86));u=np.clip((yy-82)/44,0,1);aw=lerp(88,129,u**.75);cw=lerp(108,141,u**.75);wall=(np.hypot(x/aw,(z-47)/cw)-1)*aw;top=y+.13*(z-47)-(133-.0007*(x**2+(z-47)**2));crown=smax(smax(wall,top,9.),80-yy,2.);d=smin(band,crown,4)
    d=np.maximum(d,-np.maximum(h-2.,yy-88))
    pk=np.maximum(np.hypot(x/94,(z-24)/122)*100-100,np.abs(yy-50.5+.62*np.maximum(h-5.,0)-.0016*np.maximum(h-5.,0)**2)-1.8);pk=np.maximum(np.maximum(pk,z+2),-(h-1.));d=smin(d,pk,2.5)
    def pol(c):
        # верх окрашивается (белый у дорожной полиции), околыш, козырёк и кокарда свои
        s=Cloth(c,(.92,.92,.92),.80);p=c['p0'];yq=p[:,1]+.17*(p[:,2]+25);s.mul(1+.05*fbm((p[:,0],p[:,1],p[:,2]),.08,3,3));top=p[:,1]+.13*(p[:,2]-47)-(133-.0007*(p[:,0]**2+(p[:,2]-47)**2));rim=np.exp(-((top+11)/1.6)**2)*(yq>95);s.mix(rim,(.05,.06,.09),tint=0,h=.5)
        s.mix(ss(87,86,yq),(.022,.028,.045),rough=.9,tint=0);s.mix(np.exp(-((yq-86.5)/1.3)**2),(.40,.44,.50),tint=0,rough=.6);cordy=np.exp(-((yq-55)/2.6)**2)*(p[:,2]<8)*(yq<62);s.mix(cordy,(.66,.67,.66),rough=.40,tint=0,h=.8)
        q=np.hypot(p[:,0],(p[:,1]-69)*1.);m=ss(12,11,q*(1+.12*np.cos(np.arctan2(p[:,0],p[:,1]-69)*8)))*(p[:,2]<-30);s.mix(m,(.70,.70,.68),rough=.30,h=1.2,tint=0);s.mix(ss(4.2,3.6,q)*(p[:,2]<-30),(.10,.20,.44),tint=0);s.mix(((p[:,2]<4)&(yq<51.5))*1.,(.012,.012,.014),rough=.20,tint=0);return s.out()
    def parts(c,n):yq=c[:,1]+.17*(c[:,2]+25);tp=c[:,1]+.13*(c[:,2]-47)-(133-.0007*(c[:,0]**2+(c[:,2]-47)**2));return np.where(yq<86.5,np.where((c[:,2]<2)&(np.hypot(c[:,0]/1.,(c[:,2]-50)/1.22)>93)&(yq<52),1,0),np.where(tp>-9,3,2))
    keep('police',g,d,pol,1.,1.,3,**zoned(parts))
    # --- вязаная шапка с помпоном
    g=G(2.0,(-108,-45,-60),(108,185,178));x,y,z=g.P;h=headfield(g);yy=y+.33*(z+25);an=np.arctan2(x,-(z-55));th=np.sin(an*46);cuff=np.maximum(h-10.5-.9*th,np.maximum(40-yy,yy-72));cr=h-8.-.8*th-5*ss(70,125,y)*np.exp(-(np.hypot(x,z-70)/60)**2);cr=np.maximum(cr,64-yy);d=smin(cuff,cr,5);d=np.maximum(d,-np.maximum(h-2.5,yy-150));pm=np.sqrt(x**2+(y-141)**2+(z-74)**2)-23-3.2*noise(g.P,.42,3)-2.2*noise(g.P,.95,5);d=np.minimum(d,pm)
    def bean(c):
        s=Cloth(c,(.88,.88,.88),.95);p=c['p0'];an=np.arctan2(p[:,0],-(p[:,2]-55));r=np.hypot(p[:,0],p[:,2]-55);pom=np.sqrt(p[:,0]**2+(p[:,1]-141)**2+(p[:,2]-74)**2)<33;rb=np.sin(an*46);row=np.sin(p[:,1]*2.1+rb*1.2);s.mul(np.where(pom,.85+.22*noise((p[:,0],p[:,1],p[:,2]),.7,4),.80+.14*rb+.08*row));s.h+=np.where(pom,0,.5*rb+.25*row);yq=p[:,1]+.33*(p[:,2]+25);st=(np.abs(yq-88)<6)&~pom;s.mix(st*1.,(.95,.93,.88),tint=.0);s.mix(pom*1.,(.95,.93,.88),tint=.0);s.mul(1-.3*np.exp(-((yq-73)/2.)**2)*~pom);return s.out()
    keep('beanie',g,d,bean,1.,1.,3)
    # --- очки
    g=Grid((-86,-32,-46),(86,24,102),1.0);ax=np.abs(g.P[0]);y,z=g.P[1],g.P[2];zc=-27.5+.0042*(ax-32)**2*0+.10*np.maximum(ax-30,0);r=np.hypot(np.maximum(np.abs(ax-33.)-15,0),np.maximum(np.abs(y+1.5+.02*(ax-33))-9.5,0))-9.;fr=np.sqrt(r**2+(z-zc)**2)-1.55;fr=np.minimum(fr,cone((ax,y,z),(0,5.5,-29),(10,4.5,-28),1.5,1.6));fr=smin(fr,chain((ax,y,z),[((57,5,-25),2.2),((66,6,-18),1.9),((74,3,30),1.6),((79,0,80),1.6),((78,-13,97),1.7)],1),1.);
    keep('glasses',g,fr,lambda c:Cloth(c,(.055,.035,.028),.28,0.).out(),1.,1.,0)
    return P
def fitmat(Vb,V):
    """Убор переносится с базовой головы на человека по габаритам свода"""
    m=(Vb[:,1]>38)&(Vb[:,1]<92);a,b=Vb[m],V[m];sx=np.ptp(b[:,0])/np.ptp(a[:,0]);sz=np.ptp(b[:,2])/np.ptp(a[:,2]);top=(Vb[:,1]>100);sy=(b[:,1].mean())/(a[:,1].mean());ty=V[top,1].mean()-Vb[top,1].mean()*1.;s=np.array([sx,.5*(sx+sz),sz]);t=np.array([b[:,0].mean()-a[:,0].mean()*sx,V[top,1].mean()-Vb[top,1].mean()*s[1],b[:,2].mean()-a[:,2].mean()*sz]);return s,t
COUNTS=dict(helmet=(1500,560,170,60),helmet_strap=(420,140,0,0),flatcap=(1500,560,170,60),cap=(1500,560,170,60),police=(1700,620,190,64),beanie=(1700,560,170,60),glasses=(1100,420,90,0))
class Gear:
    def __init__(s,size=2048):
        t=time.time();s.H=hats();s.size=size;s.parts=[p for q in s.H.values() for p in q]
        for p in s.parts:p.dens*=1.;p.prepare()
        atlas.occlude(s.parts,reach=(6.,60.));k=[p.dens for p in s.parts]
        for p in s.parts:p.dens=.001*(1.6 if p.name=='glasses' else 1.)
        s.mm=atlas.place(s.parts,size,.7);s.A,s.B,m=atlas.bake(s.parts,size);rig.save_maps('gear',s.A,s.B);[rig.importer(f'folk_gear_{q}.png') for q in 'ab'];s.lod={}
        for p in s.parts:s.lod[p.name]=[atlas.lod(p,c) if c else None for c in COUNTS[p.name]]
        print('уборы',round(time.time()-t,1),'с')
    def __call__(s,heads,n,V,NS):
        kinds=s.want;out=dict(lods=[[] for _ in range(4)],cover=None);sc,t=fitmat(heads.A.V,V);lines=[LINES[k] for k in kinds if LINES[k]]
        for k in kinds:
            for p in s.H[k]:
                for i in range(4):
                    L=s.lod[p.name][i]
                    if L is None:continue
                    X=L['V']*sc+t
                    if k=='glasses':X=L['V']*np.array([sc[0],1,1])+np.array([0,s.eye[1]*.4,s.nose])
                    if p.name=='helmet_strap':                                                     # ремешок лежит на коже: не тонет в щеке и не висит под подбородком
                        tr=getattr(s,'_tree',None)
                        if tr is None or tr[0] is not V:s._tree=tr=(V,cKDTree(V))
                        low=ss(34,16,X[:,1])
                        for _ in range(4):
                            _,q=tr[1].query(X);h=((X-V[q])*NS[q]).sum(1);X=X+NS[q]*(np.clip(h,1.2,5.)-h)[:,None]*(low[:,None]*.9)
                    n_=nrm(L['N']/sc);tg=nrm(L['tan']*sc);tg=nrm(tg-n_*(tg*n_).sum(1,keepdims=True));c=(p.tint*40,0,128,255);out['lods'][i].append((c,dict(V=X,T=L['T'],N=n_,tan=tg,uv=L['uv']/s.size),None))
        if lines:
            a,b=lines[0]
            def cover(X):Y=(X-t)/sc;return Y[:,1]-(a+b*(Y[:,2]+25)+2.)
            out['cover']=cover
        return out
if __name__=='__main__':
    G=Gear(1024);v=View();i=0
    for k,q in G.H.items():
        for p in q:
            L=G.lod[p.name][0];tint=srgb2lin(np.array([(.85,.7,.1),(.35,.33,.3),(.12,.14,.2),(1,1,1),(.7,.15,.12),(1,1,1)][list(G.H).index(k)],'f')) if p.tint else np.ones(3);alb=srgb2lin(G.A[...,:3])*(1+(tint-1)*G.A[...,3:4]);v.add(L['V']*.001+np.array([(i%4)*.30,-(i//4)*.30,0]),L['T'],L['N'],(1,1,1),L['uv']/G.size,L['tan'],dict(albedo=alb,normal=G.B[...,:2],ao=G.B[...,2],rough=G.B[...,3]))
        i+=1
    sheet([v.shoot((.45-1.1,.25,-2.2),(.45,-.10,.05),19,(1400,760),ground=False,aa=2),v.shoot((.45+1.9,.25,1.3),(.45,-.10,.05),19,(1400,760),ground=False,aa=2,sun=(.6,.7,.3))],TMP/'t_gear.jpg',1)
