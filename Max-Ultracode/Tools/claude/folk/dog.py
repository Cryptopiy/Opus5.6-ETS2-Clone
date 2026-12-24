"""Собака: короткошёрстная легавая. Метры, морда к -Z, земля Y=0. Кости - те же номера, что у людей."""
from core import *
import atlas,rig
from paint import *
J=dict(hips=(0,.490,.220),spine=(0,.480,.060),chest=(0,.470,-.120),neck=(0,.560,-.235),head=(0,.700,-.385),jaw=(0,.690,-.420),eyeR=(.052,.752,-.408),eyeL=(-.052,.752,-.408),lids=(0,.735,-.45),
  armR=(.062,.455,-.205),foreR=(.080,.318,-.128),handR=(.072,.128,-.158),fingR=(.072,.036,-.182),thighR=(.055,.465,.225),shinR=(.078,.322,.140),footR=(.068,.168,.302),toeR=(.070,.036,.250),elbR=(0,.500,.318),elbL=(0,.440,.420),kneeR=(0,.408,.520))
def bones():
    o=np.zeros((rig.NB,3));o[:]=J['chest']
    for k,v in J.items():o[rig.IX[k]]=v
    for a in('arm','fore','hand','fing','thigh','shin','foot','toe'):o[rig.IX[a+'L']]=np.array(J[a+'R'])*(-1,1,1)
    return o
B=bones();b=lambda n:B[rig.IX[n]]
def legs(Q):
    F=chain(Q,[((.060,.470,-.175),.058),((.076,.390,-.165),.048),((.081,.318,-.130),.031),((.078,.235,-.142),.0215),((.072,.140,-.156),.0175),((.072,.120,-.160),.0180),((.071,.060,-.166),.0150)],.010);F=smin(F,ell(Q,(.071,.026,-.186),(.027,.025,.042)),.012);
    for i,x in enumerate((-.0165,-.0055,.0060,.0170)):F=smin(F,ell(Q,(.071+x,.021,-.212+.006*abs(i-1.5)),(.0078,.0145,.0175)),.005)
    H=chain(Q,[((.050,.470,.215),.074),((.072,.395,.180),.064),((.079,.322,.142),.037),((.076,.255,.210),.028),((.070,.190,.284),.0185),((.068,.166,.303),.0185),((.069,.110,.280),.0145),((.070,.060,.262),.0145)],.010);H=smin(H,ell(Q,(.070,.026,.240),(.026,.024,.040)),.012);H=smin(H,cone(Q,(.068,.168,.304),(.074,.260,.238),.009,.012),.012)
    for i,x in enumerate((-.0160,-.0053,.0055,.0162)):H=smin(H,ell(Q,(.070+x,.020,.214+.006*abs(i-1.5)),(.0076,.014,.017)),.005)
    return F,H
def body(P):
    x,y,z=P;Q=(np.abs(x),y,z);t=ell(P,(0,.445,-.110),(.086,.138,.205),rot((1,0,0),.10));t=smin(t,ell(P,(0,.470,.040),(.076,.098,.165)),.05);t=smin(t,ell(P,(0,.492,.150),(.066,.074,.120)),.05);t=smin(t,ell(P,(0,.480,.245),(.076,.090,.090)),.05);t=smin(t,ell(P,(0,.395,-.195),(.052,.085,.075)),.05)
    n=chain(P,[((0,.520,-.170),.088),((0,.590,-.265),.068),((0,.665,-.345),.056),((0,.715,-.400),.050)],.03);t=smin(t,n,.05);t=smin(t,cone(Q,(.030,.545,-.150),(.040,.470,.250),.045,.045),.04)
    h=ell(P,(0,.738,-.440),(.054,.052,.068));h=smin(h,ell(Q,(.026,.752,-.470),(.024,.020,.030)),.018);m=chain(P,[((0,.722,-.490),.040),((0,.710,-.550),.031),((0,.704,-.600),.0245)],.012);m=smin(m,ell(Q,(.017,.690,-.570),(.017,.021,.046)),.012);m=smin(m,ell(P,(0,.677,-.545),(.024,.013,.062)),.010);h=smin(h,m,.022);h=smin(h,ell(P,(0,.717,-.618),(.0165,.0130,.0125)),.006);h=smax(h,-ell(Q,(.0345,.748,-.497),(.010,.009,.010)),.010);h=smin(h,ell(Q,(.0320,.7475,-.4900),(.0110,.0100,.0110)),.002)
    d=smin(t,h,.030);rib=.0016*np.cos((z+.02+.35*(y-.45))*2*np.pi/.030)*np.exp(-((z+.02)/.10)**2-((y-.42)/.075)**2)*ss(.045,.07,Q[0]);d=d-rib
    F,H=legs(Q);d=smin(d,F,.022);d=smin(d,H,.030);tl=chain(P,[((0,.505,.300),.030),((0,.470,.380),.0190),((0,.425,.450),.0145),((0,.405,.530),.0110),((0,.425,.600),.0070)],.008);d=smin(d,tl,.018)
    return d
def ears(P):
    Q=(np.abs(P[0]),P[1],P[2]);R=rot((0,0,1),.20)@rot((1,0,0),-.12);c=(.0635,.705,-.408);x,y,z=loc(Q,c,R);w=.036*np.sqrt(np.clip(1-((y+.004)/.072)**2,0,1))*(.75+.25*ss(.05,-.03,y));e=np.maximum(np.abs(x-.10*np.maximum(-y,0)*0-.6*z*z*6)-.0036,np.abs(z)-w);e=np.maximum(e,np.abs(y+.004)-.072);return smin(e,cone(Q,(.046,.762,-.410),(.058,.752,-.408),.010,.007),.012)
def weights(V):
    x,y,z=np.abs(V[:,0]),V[:,1],V[:,2];w=np.zeros((len(V),rig.NB),'f');I=rig.IX;Q=[x,y,z];F,H=legs(Q);P3=[V[:,0],y,z]
    s=z;hp=ss(.10,.24,s);ch=ss(.06,-.09,s);sp_=np.maximum(1-hp-ch,0);nk=ss(-.18,-.30,z-.45*(y-.56))*(y>.42);hd=ss(-.345,-.425,z-.35*(y-.70));jaw=ss(.694,.684,y+.05*(z+.55))*ss(-.44,-.50,z)
    core=np.stack([hp,sp_,ch],1);w[:,I['hips']]=hp;w[:,I['spine']]=sp_;w[:,I['chest']]=ch;w=w*(1-nk)[:,None];w[:,I['neck']]=nk*(1-hd);w[:,I['head']]=nk*hd*(1-jaw);w[:,I['jaw']]=nk*hd*jaw
    e=ears([V[:,0],y,z]);ear=ss(.004,.0005,e)*ss(.752,.735,y)*(z>-.46)*(z<-.355);
    for sd,m in(('R',V[:,0]>0),('L',V[:,0]<=0)):q=ear*m;w*=(1-q)[:,None];w[:,I['eye'+sd]]+=q
    tl=ss(.30,.345,z)*(x<.045)*(y>.33);t1=ss(.38,.44,z);t2=ss(.48,.54,z);w*=(1-tl)[:,None];w[:,I['elbR']]+=tl*(1-t1);w[:,I['elbL']]+=tl*t1*(1-t2);w[:,I['kneeR']]+=tl*t2
    for sd,m in(('R',V[:,0]>0),('L',V[:,0]<=0)):
        a=m*(z<.03)*ss(.475,.395,y)*ss(.022,.004,F);el=ss(.345,.290,y);ca=ss(.150,.110,y);pw=ss(.062,.040,y);w*=(1-a)[:,None];w[:,I['arm'+sd]]+=a*(1-el);w[:,I['fore'+sd]]+=a*el*(1-ca);w[:,I['hand'+sd]]+=a*el*ca*(1-pw);w[:,I['fing'+sd]]+=a*el*ca*pw
        a=m*(z>.06)*ss(.500,.405,y)*ss(.026,.004,H);kn=ss(.355,.290,y);ho=ss(.190,.148,y);pw=ss(.062,.040,y);w*=(1-a)[:,None];w[:,I['thigh'+sd]]+=a*(1-kn);w[:,I['shin'+sd]]+=a*kn*(1-ho);w[:,I['foot'+sd]]+=a*kn*ho*(1-pw);w[:,I['toe'+sd]]+=a*kn*ho*pw
    return rig.norm(w)
def draw(c):
    # дойч курцхаар: шоколадная голова и пятна, корпус в мелкую крапину
    s=Cloth(c,(.205,.125,.085),.74,0.);p=c['p0'];x,y,z=np.abs(p[:,0]),p[:,1],p[:,2];P=(p[:,0],y,z);n=fbm(P,9,3,3);h=noise((p[:,0],y,z),(900,620,150),5)*.6+noise((p[:,0],y,z),(1500,1100,260),8)*.4;h2=noise((p[:,0],y,z),(900,150,900),6)*.6+noise((p[:,0],y,z),(1500,260,1500),9)*.4;leg=ss(.40,.33,y);hr=lerp(h,h2,leg)
    saddle=ss(.15,.45,fbm(P,(6.5,6.5,5.),21,2)-.10+1.6*ss(.60,.52,np.hypot((z-.02)/.20,(y-.55)/.10)));headm=ss(-.235,-.285,z-.55*(y-.60));tail=ss(.29,.33,z)*(1-ss(.46,.52,z));solid=np.clip(np.maximum.reduce([saddle*(1-leg),headm,tail]),0,1)
    tick=ss(.05,.75,noise(P,150,31)*.75+noise(P,310,33)*.55+.25*fbm(P,12,35,2)+.15);roan=np.array([.60,.565,.52])*(1-tick[:,None]*.80)+np.array([.205,.125,.085])*tick[:,None]*.80;s.col=np.asarray(s.col)*solid[:,None]+roan*(1-solid[:,None])
    s.mul(1+.06*n+.10*hr);s.h+=.00030*hr;s.mul(1-.10*np.exp(-((y-.57)/.03)**2)*(z>-.2))
    e=ears([p[:,0],y,z]);s.mul(1-.22*ss(.004,.0,e));mz=ss(-.560,-.600,z);s.mul(1-.10*mz);nose=np.hypot(np.hypot(x/.0175,(y-.717)/.0140),(z+.620)/.0150);nm=ss(1.10,.98,nose);s.mix(nm,(.16,.085,.07),rough=.34);s.mul(1-.7*np.exp(-(np.hypot((x-.0085)/.0035,(y-.716)/.0040))**2)*(z<-.615))
    eye=np.sqrt((x-.0320)**2+(y-.7475)**2+(z+.4900)**2);em=ss(.0122,.0112,eye)*(z<-.488);s.mix(em,(.20,.095,.03),rough=.08);d=np.hypot((x-.0345)/1.,(y-.7480)/1.);s.mix(em*ss(.0042,.0036,d),(.01,.008,.007));s.mul(1-.55*ss(.0165,.0125,eye)*(1-em)*(z<-.47));mouth=np.exp(-((y-(.6885+.05*np.maximum(-.56-z,0)))/.0016)**2)*(z<-.505)*(x>.004);s.mul(1-.65*mouth);claw=ss(.0205,.0165,y)*((z<-.219)|((z<.206)&(z>.15)));s.mix(claw*.8,(.13,.09,.07));s.mul(1-.18*ss(.03,.0,y));return s.out()
def band(c):s=Cloth(c,(.42,.07,.05),.5,0.);leather(s,5,.5);s.hem(np.abs(c['p0'][:,2]*0+c['e']),s.u,.004);return s.out()
def build():
    t=time.time();g=Grid((-.152,-.004,-.655),(.152,.835,.625),.0044);d=body(g.P).astype('f');d=np.minimum(d,ears(g.P));V,Q=nets(d,g.lo,g.dx);V=smooth(V,Q,2,.5);T=quads2tris(V,Q);k=components(len(V),T);V,T,_=compact(V,T[k[T[:,0]]==np.bincount(k).argmax()]);nf=nrm(np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]));N=smooth(vnormals(V,T),T,16,.8);nf=nrm(N[T].mean(1));c=V[T].mean(1);sd=c[:,0]>0;leg=(c[:,1]<.36)&(np.abs(c[:,2])>.06);out=nf[:,0]*np.sign(c[:,0])>-.02;lab=np.where(leg,np.where(c[:,2]<0,2,6)+np.where(sd,0,2)+np.where(out,0,1),np.where(sd,0,1))
    for _ in range(8):
        for l in np.unique(lab):
            m=lab==l;cc=components(len(V),T[m]);w=cc[T[m][:,0]];bad=np.nonzero(m)[0][w!=np.bincount(w).argmax()]
            if len(bad):_,i=cKDTree(c[~m]).query(c[bad]);lab[bad]=lab[~m][i]
    L=lambda v:np.c_[-v[:,2],v[:,1]];R=lambda v:np.c_[v[:,2],v[:,1]];flat={0:L,1:R,2:L,3:R,4:R,5:L,6:L,7:R,8:R,9:L};p=atlas.Part('dog',V,T,lab,flat,draw,None,V,budget=1,soft=.010,ring=.014,extra=dict(cav=.004));p.skin=weights(V);p.tint=0
    A=np.linspace(0,2*np.pi,49);ax=nrm(np.array([0,.590-.665,-.265+.345]));cn=np.array([0,.612,-.288]);u=np.array([1.,0,0]);v=np.cross(ax,u);S=scene(V.astype('f'),T);G=[]
    for q in A:dr=u*np.cos(q)+v*np.sin(q);h=S.run(np.array([cn+dr*.3],'f'),np.array([-dr],'f'),output=True)['tfar'][0];G.append([cn+dr*(.3-h+.004)+ax*o for o in(-.011,-.004,.004,.011)])
    import tailor;G=np.array(G);l=np.arange(49)*.0085;U=np.stack([np.repeat(l[:,None],4,1),np.repeat(np.array([[-.011,-.004,.004,.011]]),49,0)],-1);NN=vnormals(G.reshape(-1,3),quads2tris(G.reshape(-1,3),tailor.gridfaces(49,4)))
    if (NN*(G.reshape(-1,3)-cn)).sum()<0:G=G[:,::-1]
    col=tailor.ribbon_part(G,U,'band',lambda c:(lambda s:(leather(s,5,.5),s.hem(c['edge'],s.u,.003),s.out())[2])(Cloth(c,(.42,.07,.05),.5,0.)),th=.003,budget=.25);col.skin=rig.solid(len(col.V),neck=1.);col.tint=0;P=[p,col]
    for q in P:q.prepare()
    atlas.occlude(P,reach=(.03,.25));Z=1024;atlas.place(P,Z,.9);a,bb,m=atlas.bake(P,Z);rig.save_maps('dog',a,bb);[rig.importer(f'folk_dog_{q}.png') for q in 'ab'];o=rig.Out(B,kind='D',height=.6,eyes=[cn.tolist(),cn.tolist()]);v=None
    for li,(n,m_) in enumerate(((7000,500),(2600,160),(760,48),(220,0))):
        o.level()
        for q,k in zip(P,(n,m_)):
            if not k:continue
            Lq=atlas.lod(q,k);w=rig.lodfield(q,Lq,q.skin);o.put('body',Lq['V'],Lq['N'],Lq['tan'],Lq['uv']/Z,Lq['T'],w,(0,0,128,255))
            if li==0:
                v=v or View();v.add(Lq['V'],Lq['T'],Lq['N'],(1,1,1),Lq['uv']/Z,Lq['tan'],dict(albedo=srgb2lin(a[...,:3]),normal=bb[...,:2],ao=bb[...,2],rough=bb[...,3]))
    o.save('dog');sheet([v.shoot((1.8,.75,-.9),(0,.42,-.03),27,(1100,760),aa=2,power=3.4),v.shoot((.7,.80,-1.5),(0,.50,-.25),24,(900,760),aa=2,power=3.4),v.shoot((-1.2,.8,1.3),(0,.42,0),27,(900,760),aa=2,power=3.4,sun=(-.6,.7,.3))],TMP/'t_dog.jpg');print('собака',round(time.time()-t,1))
if __name__=='__main__':build()
