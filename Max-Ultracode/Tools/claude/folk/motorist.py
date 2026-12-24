"""Водители машин потока: голова с прической без карт и туловище с цветом в вершинах."""
from core import *
import headset,hair,persons as ps
from headset import *
WHO=[('fahrer','drivesit',((.20,.24,.30),(.18,.22,.30))),('frau','drivesit',((.42,.15,.18),(.18,.20,.26))),('brille','drivesit',((.46,.33,.17),(.19,.20,.24))),('mann','drivesit',((.27,.30,.22),(.20,.22,.26)))]
def run(H,levels=(1,3)):
    tmp=STAGE/'folk_motorist.part'
    with tmp.open('wb') as f:
        f.write(struct.pack('<ii',len(WHO),len(levels)))
        for n,outfit,(coat,pants) in WHO:
            c=H.cell(n);sc=hair.Scalp(H.A,c['V'],c['NS']);sty,cl=HAIR[n];C,mask=hair.style(sty,sc,len(n));h=puff(H.st,c['V'],c['NS'],C,mask)
            for li,hl in zip(levels,(1,2)):
                L=H.lods[hl];t,b=L['tri'],L['bar'];g=lambda X:(X[t]*b[...,None]).sum(1);nn=nrm(g(c['NS']));X0=g(c['V']);X=weld(L['V'],X0+nn*(h[t]*b).sum(1)[:,None]);X,ok=ps.seat(g(H.A.V),X,*H.st.ball[n],(13.45,13.9)[hl-1],L['T']);FT=L['T'][ok];uvh=H.uv(n,L['uv']/H.A.size)
                # плечи скрыты одеждой, глазные яблоки добавлены к лицу
                gone=X0[:,1]<-184;X,FT,u_=compact(X,FT[~gone[FT].all(1)]);nn,uvh=nn[u_],uvh[u_]
                for q,f_,uu,cc,kk in ps.eyes(H.st,n):fe=f_[:20*(5 if li==1 else 2)];ee,fe,ue=compact(q,fe);FT=np.concatenate([FT,fe+len(X)]);nn=np.concatenate([nn,vnormals(q,f_)[ue]]);uvh=np.concatenate([uvh,H.uv(n,uu[ue])]);X=np.concatenate([X,ee])
                X=X*.001;z=np.load(TMP/f'sit_{outfit}_{1 if li==1 else 3}.npz');keep=(z['V'][z['T']].mean(1)[:,1]>.80);B,F,u=compact(z['V'],z['T'][keep]);col=z['c'][u].copy();tn=np.ones((len(u),3));tn[z['tint'][u]==1]=coat;tn[z['tint'][u]==2]=pants;tn[z['tint'][u]==4]=(.72,.52,.42);rgb=lin2srgb(srgb2lin(col[:,:3])*(1+(srgb2lin(tn)-1)*col[:,3:4])*z['ao'][u]);B=B-z['eye']
                for V,N,uv,rg,T in((X,nn,uvh,np.ones((len(X),3)),FT),(B,z['N'][u],np.zeros((len(B),2)),rgb,F)):
                    f.write(struct.pack('<ii',len(V),len(T)));f.write(np.c_[V,N,uv,rg].astype('<f4').tobytes());f.write(T.astype('<i4').tobytes())
                print(n,li,len(FT),'+',len(F))
    tmp.replace(STAGE/'folk_motorist.dat')                                             # целый файл появляется сразу
if __name__=='__main__':run(Heads())
