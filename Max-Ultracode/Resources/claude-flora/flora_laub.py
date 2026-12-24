import math,random,numpy as np
from PIL import Image,ImageDraw,ImageFilter,ImageEnhance
T='Work/claude/ws/flora/Textures/'
random.seed(21)
def bleed(im):
    a=np.asarray(im).astype(float);rgb=a[...,:3]*(a[...,3:]/255);w=a[...,3]/255
    R=Image.fromarray(np.uint8(rgb));W=Image.fromarray(np.uint8(w*255));acc=rgb.copy();aw=w.copy()
    for r in(4,16,60):
        rr=np.asarray(R.filter(ImageFilter.GaussianBlur(r))).astype(float);ww=np.asarray(W.filter(ImageFilter.GaussianBlur(r))).astype(float)/255
        k=np.clip(1-aw,0,1);acc+=rr*k[...,None];aw+=ww*k
    return Image.fromarray(np.uint8(np.dstack([np.clip(acc/np.maximum(aw,.004)[...,None],0,255),a[...,3]])),'RGBA')
S=1024
P=Image.new('RGB',(1536,512),(150,170,200))
for q,(src,out,size,fan,stem) in enumerate([('drupe','fl_laub0',310,.62,(86,72,56)),('silverleaf','fl_laub1',330,.85,(92,74,60)),('pseudoplatanus','fl_laub2',310,.62,(88,78,60))]):
    s=Image.open(T+src+'.png').convert('RGBA');h=s.size[0]//2
    tiles=[s.crop((x*h,y*h,x*h+h,y*h+h)) for y in(0,1) for x in(0,1)]
    # drop neighbour bleed at the margins
    A=Image.new('RGBA',(2*S,2*S))
    for c in range(4):
        im=Image.new('RGBA',(S,S));d=ImageDraw.Draw(im)
        items=[];n=7;ox,oy=S*.5,S*.985
        for i in range(n):
            a=(i-(n-1)/2)*.27+random.uniform(-.10,.10);L=S*random.uniform(.62,.98)*(.72+.28*math.cos(a))
            if q==1:L*=.95
            curl=random.uniform(-.35,.35)+(.35*(1 if a>0 else -1) if q==1 else 0)
            path=[(ox,oy)];x,y=ox,oy;m=30
            for k in range(m):
                aa=a*.8+curl*(k/m);x+=math.sin(aa)*L/m;y-=math.cos(aa)*L/m;path.append((x,y))
            tip=random.uniform(165,235);d.line(path[:26],fill=stem+(255,),width=6)
            aa=a*.8+curl
            for f,sc,off in((1.0,1.0,0),(.90,.95,.8),(.82,.95,-.8),(.70,.9,.9),(.60,.9,-.9),(.47,.8,.9*random.choice((-1.,1.)))):
                k=int(m*f);px,py=path[k];ang=(a*.8+curl*f)*fan+off;zz=tip*sc
                px-=math.sin(ang)*zz*(.86 if off==0 else 0);py+=math.cos(ang)*zz*(.86 if off==0 else 0)
                items.append((i,px,py,px,py,ang,zz,random.uniform(.62,1.16)*(.75+.25*f)))
        random.shuffle(items);items.sort(key=lambda z:z[7])
        for i,x,y,ex,ey,a,z,b in items:
            t=random.choice(tiles)
            if random.random()<.5:t=t.transpose(Image.FLIP_LEFT_RIGHT)
            z=int(z);t=t.resize((z,z),Image.LANCZOS)
            t=Image.merge('RGBA',ImageEnhance.Brightness(t.convert('RGB')).enhance(b).split()+(t.getchannel('A'),))
            big=Image.new('RGBA',(2*z,2*z));big.paste(t,(z//2,0))   # stem foot in the middle
            big=big.rotate(-math.degrees(a),Image.BICUBIC)
            lay=Image.new('RGBA',(S,S));lay.paste(big,(int(ex-z),int(ey-z+8)));im.alpha_composite(lay)
        # keep clear of the frame
        al=np.asarray(im.getchannel('A')).copy();al[:5]=0;al[-3:,:400]=0;al[-3:,-400:]=0;al[:,:5]=0;al[:,-5:]=0
        im.putalpha(Image.fromarray(al));print(out,c,round((al>100).mean(),2),end=' ')
        A.paste(im,((c%2)*S,(c//2)*S))
    bleed(A).save(T+out+'.png');k=A.resize((512,512));P.paste(k,(q*512,0),k)
P.save('Temp/claude/flora_tex2.jpg',quality=85)
