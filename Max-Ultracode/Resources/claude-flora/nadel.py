"""Карты хвои.  Рисунок ветвей остаётся прежним (picea, needles, larix, needle-tips), к нему выводятся
наклон веточек, затенение между ними и номера пучков, а запечённая тень из цвета убирается.

python nadel.py   ->  Textures/fl2_picea, fl2_needles, fl2_larix, fl2_tips (.png и _d.png), дальше mips.py
"""
from fl2lib import *
from scipy.ndimage import distance_transform_edt
SHEETS = {'picea': ('picea', (2, 3), (.030, .052, .021), 1.00), 'needles': ('needles', (2, 2), (.029, .050, .021), 1.0),
          'malus': ('malus', (2, 2), (.060, .096, .030), .55),   # яблоня, тот же вывод рельефа из готового рисунка
          'tips': ('needle-tips', (2, 2), (.031, .049, .024), 1.0), 'larix': ('larix', (2, 3), (.058, .088, .030), .8)}
def sheet(out, src, tiles, tone, body):
    im = np.asarray(Image.open(tex/(src+'.png')).convert('RGBA')).astype('float32')/255; h0, w0 = im.shape[:2]
    # Плитка кратна степени двойки, чтобы уровни делились без остатка.
    n = 640 if tiles[1] == 3 else 512*2; W, H = tiles[0]*(1024 if tiles[1] == 3 else n), tiles[1]*(n if tiles[1] == 3 else n)
    pre = np.concatenate([lin(im[..., :3])*im[..., 3:], im[..., 3:]], -1); pre = cv.resize(pre, (W, H), interpolation=cv.INTER_LINEAR if W > w0 else cv.INTER_AREA)
    a = pre[..., 3]; c = pre[..., :3]/np.maximum(a[..., None], 1e-3); m = (a > .40).astype('float32')
    L = (c*np.array([.25, .65, .10], 'float32')).sum(-1); w1 = lambda x, s: cv.GaussianBlur(x*m, (0, 0), s)/np.maximum(cv.GaussianBlur(m, (0, 0), s), 1e-3)
    wide, fine = w1(L, 26), w1(L, 3.2)
    ao = np.clip((fine/np.maximum(wide*1.12, 1e-4))**.72, .30, 1); ao = np.where(m > 0, ao, .5)
    # Хвоя круглая вокруг побега: высота растёт от края к середине.
    d = np.minimum(distance_transform_edt(m > 0), 9*W/1254)/(9*W/1254); z = np.sqrt(np.clip(1-(1-d)**2, 0, 1))*7*body+np.clip(L/np.maximum(fine, 1e-4), .3, 2.)*1.5+ao*6; z = cv.GaussianBlur(z.astype('float32'), (0, 0), 1.1)
    gx, gy = cv.Sobel(z, cv.CV_32F, 1, 0, ksize=3)/8, cv.Sobel(z, cv.CV_32F, 0, 1, ksize=3)/8; nn = unit(np.stack([-gx*1.5, gy*1.5, np.ones_like(gx)], -1))
    r = np.random.default_rng(len(out)*7); pts = r.uniform(0, 1, (W*H//(24*24), 2))*[W, H]; from scipy.spatial import cKDTree
    yy, xx = np.mgrid[0:H, 0:W]; own = r.random(len(pts))[cKDTree(pts).query(np.stack([xx.ravel()+cv.GaussianBlur(r.normal(size=(H, W)).astype('float32'), (0, 0), 5).ravel()*60, yy.ravel()], 1))[1]].reshape(H, W)
    # Цвет без запечённой тени: зелень приводится к альбедо хвои, древесина и шишки сохраняют свой тон.
    flat = c/np.maximum(ao, .3)[..., None]**.75; green = smooth(.0, .25, (flat[..., 1]-flat[..., 0]*.96)/np.maximum(L, 1e-3)); mean = (flat*(m*green)[..., None]).sum((0, 1))/max(1, (m*green).sum())
    k = np.array(tone, 'float32')/mean; dyed = flat*k*(np.maximum(flat.sum(-1, keepdims=True), 1e-4)/mean.sum())**.12; wood = flat*np.array([.62, .60, .66], 'float32')
    rgb = np.where(green[..., None] > 0, wood+(dyed-wood)*green[..., None], wood)
    q = []
    for j in range(tiles[1]):
        for i in range(tiles[0]):
            s = np.s_[j*H//tiles[1]:(j+1)*H//tiles[1], i*W//tiles[0]:(i+1)*W//tiles[0]]; q.append(dict(rgb=rgb[s], a=a[s], n=nn[s], ao=ao[s], id=own[s]))
    pack(q, tiles[0], 'fl2_'+out); print(out, (W, H), 'среднее', mean.round(4), flush=True)
if __name__ == '__main__':
    import sys
    for out, v in SHEETS.items():
        if len(sys.argv) < 2 or out in sys.argv[1:]: sheet(out, *v)
