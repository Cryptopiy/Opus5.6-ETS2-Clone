# Рельеф: открытые плитки высот Terrain Tiles (AWS Open Data, terrarium). Альпы и Гейрангер -> 16-битные карты
import math,os,urllib.request,concurrent.futures as F,numpy as np,cv2
def tile(z,x,y):
    p=f'Work/dl/dem/{z}_{x}_{y}.png'
    if not os.path.exists(p):
        os.makedirs('Work/dl/dem',exist_ok=True); open(p,'wb').write(urllib.request.urlopen(urllib.request.Request(f'https://s3.amazonaws.com/elevation-tiles-prod/terrarium/{z}/{x}/{y}.png',headers={'User-Agent':'asset-fetch/1.0'}),timeout=60).read())
    a=cv2.imread(p).astype(np.float64); return a[...,2]*256+a[...,1]+a[...,0]/256-32768
def area(name,lat,lon,z,n,out):
    X=(lon+180)/360*2**z; Y=(1-math.asinh(math.tan(math.radians(lat)))/math.pi)/2*2**z; x0,y0=int(X-n/2),int(Y-n/2)
    with F.ThreadPoolExecutor(8) as ex: T=list(ex.map(lambda k:tile(z,x0+k%n,y0+k//n),range(n*n)))
    A=np.vstack([np.hstack(T[j*n:j*n+n]) for j in range(n)]); m=156543.03*math.cos(math.radians(lat))/2**z
    print(name,A.shape,'м/пикс',round(m,1),'высоты',A.min(),A.max(),'центр в пикселях',(X-x0)*256,(Y-y0)*256); np.save(f'Work/dl/dem/{name}.npy',A.astype(np.float32))
    g=np.gradient(A); s=np.clip(.5+(g[0]*.6+g[1]*.6)/m*-.8,0,1); cv2.imwrite(out,(s*255).astype(np.uint8))
if __name__=='__main__':
    area('alps',46.585,7.985,13,8,'Work/dem_alps.png')       # Юнгфрау, Эйгер, Мёнх
    area('fjord',62.08,7.12,12,6,'Work/dem_fjord.png')       # Гейрангер
    for n,(x,y,w,h) in dict(alps=(260,560,1500,1180),fjord=(0,0,1536,1536)).items():   # вырез и упаковка: R — старший байт, G — младший, шаг 0,1 м
        a=cv2.GaussianBlur(np.load(f'Work/dl/dem/{n}.npy'),(0,0),1.1)[y:y+h,x:x+w]; k=np.clip((a+100)*10,0,65535).astype(np.uint16); cv2.imencode('.png',np.dstack([np.zeros_like(k),k&255,k>>8]).astype(np.uint8))[1].tofile(f'SrcClaude/assets/dem_{n}.png'); print(n,a.shape,a.min(),a.max())
