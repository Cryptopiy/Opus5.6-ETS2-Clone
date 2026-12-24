# Clothes, hair and skins for the pedestrians, 1K, with import settings
import cv2,numpy as np,os,sys
sys.path.insert(0,'tools'); X='work/claude/assets/mhpack/x/'; O='game/people/'; os.makedirs(O,exist_ok=True)
src=open('tools/textures.py',encoding='utf8').read(); exec(src[src.index('IMP='):src.index('names=')].replace("rd=","rd_="))
rd=lambda p:cv2.imdecode(np.fromfile(p,'u1'),-1)
def put(p,n,s,nor=0,ao=None):
    a=rd(p); a=(a>>8).astype('u1') if a.dtype=='uint16' else a; a=cv2.cvtColor(a,cv2.COLOR_GRAY2BGR) if a.ndim==2 else a; al=a.shape[2]==4 and n.startswith('hair'); a=a if al else a[...,:3]; a=cv2.resize(a,(s,s),interpolation=cv2.INTER_AREA)
    if ao: b=rd(ao); b=b if b.ndim==2 else b[...,0]; b=(b>>8).astype('u1') if b.dtype=='uint16' else b; a=(a*(cv2.resize(b,(s,s),interpolation=cv2.INTER_AREA)[...,None]/255.)**.8).astype('u1')
    f=O+n+('.png' if al else '.jpg'); cv2.imwrite(f,a,[] if al else [1,93]); imp(f,nor)
for s in ['male_casualsuit02','male_casualsuit04','male_casualsuit06','female_casualsuit01','female_casualsuit02','male_worksuit01']:
    d=X+f'clothes/{s}/{s}'; put(d+'_diffuse.png',s,1024,0,d+'_ao.png' if os.path.exists(d+'_ao.png') else None); put(d+'_normal.png',s+'_n',1024,1)
for s in ['shoes01','shoes02','shoes04','shoes05','shoes06']: put(X+f'clothes/{s}/{s}_diffuse.png',s,512)
for h in ['short01','short02','short03','short04','bob01','ponytail01']: put(X+f'hair/{h}/{h}_diffuse.png','hair_'+h,1024)
put(X+'eyes/materials/brown_eye.png','eye',256)
for n,p in {'skin_p0':'young_caucasian_male/young_lightskinned_male_diffuse','skin_p1':'old_caucasian_male/old_lightskinned_male_diffuse','skin_p2':'middleage_caucasian_male/middleage_lightskinned_male_diffuse','skin_p3':'young_caucasian_female/young_lightskinned_female_diffuse','skin_p4':'middleage_caucasian_female/middleage_lightskinned_female_diffuse'}.items(): put(X+f'skins/{p}.png',n,1024)
a=X+'skins/mindfront_aksel_skin/Aksel_Skin_'
for n,k,nor in (('diffuse.png','hand',0),('NRM.png','hand_n',1)):
    q=rd(a+n)[...,:3]; h,w=q.shape[:2]; q=cv2.resize(q[int(.78*h):,int(.34*w):int(.78*w)],(2048,1024),interpolation=cv2.INTER_LANCZOS4); cv2.imwrite(O+k+'.jpg',q,[1,94]); imp(O+k+'.jpg',nor)
    q=rd(a+n)[...,:3]; q=cv2.resize(q[int(.12*h):int(.26*h),:int(.78*w)],(2048,512),interpolation=cv2.INTER_LANCZOS4); cv2.imwrite(O+k+'_arm.jpg',q,[1,93]); imp(O+k+'_arm.jpg',nor)
# only faces and hands are ever visible: the rest of the body map is replaced by a flat tone
for i in range(5):
    f=O+f'skin_p{i}.jpg'; q=cv2.imread(f); h,w=q.shape[:2]; m=np.zeros((h,w),'u1'); m[int(.15*h):int(.88*h),int(.63*w):]=1; m[int(.78*h):,int(.34*w):int(.78*w)]=1; q[m==0]=q[int(.12*h):int(.16*h),int(.5*w):int(.55*w)].reshape(-1,3).mean(0); cv2.imwrite(f,q,[1,93])
