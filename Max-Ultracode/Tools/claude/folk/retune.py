"""Пересчёт размеров для походки в готовых folk_*.dat: насколько опускаются руки. python retune.py [имена]"""
from core import *
import rig
from posed import readkit
def hang(J,L):
    s=L[0]['body'];V=s['V'].astype(float);w=np.zeros((len(V),rig.NB));np.put_along_axis(w,s['b'].astype(int),s['w'],1);I=rig.IX;arm=w[:,[I['armR'],I['elbR'],I['foreR'],I['twR']]].sum(1);tor=w[:,[I['hips'],I['spine'],I['chest']]].sum(1);c=J[I['armR']];el=J[I['foreR']];k=abs(c[1]-el[1])/.262
    sl=V[(arm>.8)&(V[:,1]<c[1]-.17*k)&(V[:,1]>.93*k)];b=(tor>.85)&(V[:,0]>.05);N=s['N'][b];B=V[b];t=cKDTree(B);out=0
    for a in range(1,14):
        h=np.radians(-a);R=np.array([[np.cos(h),-np.sin(h),0],[np.sin(h),np.cos(h),0],[0,0,1]]);X=(sl-c)@R.T+c;d,i=t.query(X);e=((X-B[i])*N[i]).sum(1)
        if (e<-.006).mean()>.03:break
        out=a
    return out
def write(n,J,m,L,base):
    """Запись набора обратно в формат FOLK"""
    with(base/f'folk_{n}.dat').open('wb') as f:
        f.write(b'FOLK');f.write(struct.pack('<iii',1,len(J),len(L)));f.write(np.asarray(J,'<f4').tobytes());j=json.dumps(m).encode();f.write(struct.pack('<i',len(j)));f.write(j)
        for l in L:
            f.write(struct.pack('<i',len(l)))
            for k,s in l.items():
                q=k.encode();f.write(struct.pack('<i',len(q)));f.write(q);f.write(struct.pack('<ii',len(s['V']),len(s['F'])))
                for a in('V','N','T','uv'):f.write(np.ascontiguousarray(s[a],'<f4').tobytes())
                f.write(np.ascontiguousarray(s['col'],'u1').tobytes());f.write(np.ascontiguousarray(s['b'],'u1').tobytes());f.write(np.ascontiguousarray(np.round(s['w']*255),'u1').tobytes());f.write(np.ascontiguousarray(s['F'],'<i4').tobytes())
def bust(n,base=OUT):
    """Низ шеи глубоко внутри одежды не нужен"""
    J,m,L=readkit(n,base);cut=0
    for l in L:
        s=l['skin'];V=s['V']*1000.;F=s['F'];eye=s['col'][:,1]>128;gone=(V[:,1]<-186)&~eye;k=~gone[F].all(1);cut+=int((~k).sum());F=F[k];u,i=np.unique(F,return_inverse=True)
        for a in('V','N','T','uv','col','b','w'):s[a]=s[a][u]
        s['F']=i.reshape(-1,3)
    write(n,J,m,L,base);return cut
def tune(n,base=OUT):
    """Угол опускания рук пишется в заголовок файла"""
    f=base/f'folk_{n}.dat';J,m,L=readkit(n,base)
    if m.get('seated') or 'leg' not in m:return
    a=max(hang(J,L),5 if n in('parka','kid','rain') else 7);m['hang']=round(float(np.radians(a)),4);r=f.read_bytes();at=16+rig.NB*12;q=struct.unpack_from('<i',r,at)[0];j=json.dumps(m).encode();f.write_bytes(r[:at]+struct.pack('<i',len(j))+j+r[at+4+q:]);print(n,'руки опускаются на',a,'градусов',{x:m[x] for x in('leg','pocket')})
if __name__=='__main__':
    for n in sys.argv[1:] or [f.stem[5:] for f in OUT.glob('folk_*.dat') if 'head' not in f.name and f.stem[5:] not in('dog','motorist')]:tune(n)
