"""Карты листвы с собственными мип-уровнями.  Обычное усреднение превращает дальнюю листву в ровный мазок.
Здесь каждый уровень сохраняет долю покрытия своей плитки, а перепады между листьями усиливаются по мере уменьшения.

python mips.py имя[:столбцы x строки] ...   PNG из karten -> Textures/имя.res (BC7)
Сжатие выполняет сам Godot скриптом bake.gd без окна.
"""
import json, shutil, subprocess as sp, sys
from fl2lib import *
sys.path.insert(0, str(root/'Tools/claude'))
from run import environment
CUT = .42
def cover(a, share):
    """Множитель, при котором порог CUT оставляет долю share."""
    lo, hi = .3, 4.
    for _ in range(18):
        m = (lo+hi)/2
        if (a*m > CUT).mean() < share: lo = m
        else: hi = m
    return (lo+hi)/2
def chain(im, tiles, kind, crisp=.55):
    """Уровни от полного размера до 4 пикселей на плитку, дальше до 1x1 простым усреднением."""
    im = im.astype('float32')/255; n = im.shape[0]//tiles[1]; out = [im]; color = kind == 'color'
    base = lin(im[..., :3]) if color else im[..., :3].copy(); a = im[..., 3:4].copy(); full = a.copy()
    part = np.concatenate([base*a, a], -1) if color else im.copy()
    share = [[float((full[j*n:(j+1)*n, i*n:(i+1)*n] > CUT).mean()) for i in range(tiles[0])] for j in range(tiles[1])]
    while max(part.shape[:2]) > 1:
        h, w = max(1, part.shape[0]//2), max(1, part.shape[1]//2); part = cv.resize(part, (w, h), interpolation=cv.INTER_AREA).reshape(h, w, -1); m = h//tiles[1]; q = part.copy()
        if m >= 4:
            g = .5+.5*min(1, len(out)/2)
            soft = cv.GaussianBlur(part, (0, 0), 1.15, borderType=cv.BORDER_REPLICATE)
            if color:
                c, s = part[..., :3]/np.maximum(part[..., 3:], 1e-4), soft[..., :3]/np.maximum(soft[..., 3:], 1e-4)
                c = np.clip(s*np.clip(c/np.maximum(s, 1e-4), .25, 3)**(1+crisp*g*1.6), 0, 1); q = np.concatenate([c, part[..., 3:]], -1)
                for j in range(tiles[1]):
                    for i in range(tiles[0]):
                        z = q[j*m:(j+1)*m, i*m:(i+1)*m, 3]; k = share[j][i]
                        if .004 < k < .98: z *= cover(z, k*(1.0 if m > 16 else .92))
                q[..., 3] = np.clip(q[..., 3], 0, 1)
            else:
                d = part-soft; q[..., :2] = .5+(part[..., :2]-.5)*(1+.16*len(out)*.5)+d[..., :2]*crisp*g; q[..., 2] = part[..., 2]+d[..., 2]*crisp*1.4*g
        elif color: q = np.concatenate([part[..., :3]/np.maximum(part[..., 3:], 1e-4), part[..., 3:]], -1)
        q = np.clip(q, 0, 1); out.append(np.concatenate([srgb(q[..., :3]), q[..., 3:]], -1) if color else q)
    return out
if __name__ == '__main__':
    work = root/('Temp/claude/flora2_bake'+('_plain' if '--plain' in sys.argv else '')); shutil.rmtree(work, ignore_errors=True); work.mkdir(parents=True); jobs = []
    plain = '--plain' in sys.argv   # без сжатия, быстро и в один поток, только для пробных прогонов
    for arg in [a for a in sys.argv[1:] if a[0] != '-']:
        name, _, t = arg.partition(':'); t = [int(v) for v in (t or '4x4').split('x')]; src = karten/(name+'.png'); im = np.asarray(Image.open(src if src.exists() else tex/(name.replace('fl2_', 'fl_')+'.png')).convert('RGBA')); levels = chain(im, t, 'data' if name.endswith('_d') else 'color')
        (work/(name+'.raw')).write_bytes(b''.join((np.clip(l, 0, 1)*255+.5).astype('uint8').tobytes() for l in levels)); jobs.append(dict(name=name, w=im.shape[1], h=im.shape[0], srgb=not name.endswith('_d')))
        if '--look' in sys.argv or len(sys.argv) == 2: Image.fromarray((np.clip(levels[3], 0, 1)*255).astype('uint8')).save(root/f'Temp/claude/flora2_mip.png')
        print(name, len(levels), 'уровней', flush=True)
    (work/'jobs.json').write_text(json.dumps(dict(jobs=jobs, plain=plain, target=str(tex).replace('\\', '/')))); (work/'project.godot').write_text('config_version=5\n[application]\nconfig/name="bake"\n')
    shutil.copy(Path(__file__).with_name('bake.gd'), work/'bake.gd'); engine = next((root/'Tools').glob('Godot_v4.8*win64/Godot*win64.exe'))
    r = sp.run([str(engine), '--headless', '--path', str(work), '-s', 'res://bake.gd'], env=environment('app'), capture_output=True, text=True, encoding='utf-8', errors='replace'); print('\n'.join(l for l in (r.stdout+r.stderr).splitlines() if 'bake' in l or 'ERROR' in l)); shutil.rmtree(work, ignore_errors=True); sys.exit(r.returncode)
