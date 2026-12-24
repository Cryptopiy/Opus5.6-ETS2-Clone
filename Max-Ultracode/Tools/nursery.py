"""Install the two orthographic tree passes, checking the padded 9 x 6 layout.
Run after Kammweg -- crowns=.../Temp. No external files used here.
"""
import numpy as np
from PIL import Image
from prepare import mipmap,dest,Path
import shutil
root=Path(__file__).resolve().parents[1]
a=None
for src,name in [('arboretum','arboretum'),('heights','canopy_normals')]:
    path=root/'Temp'/(src+'.png')
    image=np.asarray(Image.open(path))
    assert image.shape==(2688,4032,4)
    t=image[:,:,3].reshape(6,448,9,448).transpose(0,2,1,3)
    solid=t>90
    if a is not None:
        assert np.all(a==solid)
    a=solid.copy()
    for i,cell in enumerate(solid.reshape(54,448,448)):
        y,x=np.nonzero(cell)
        guard=min(x.min(),447-x.max(),y.min(),447-y.max())
        assert x.size>1024 and guard>=7,(i,guard,x.size)
    out=dest/(name+'.png')
    shutil.copyfile(path,out)
    mipmap(out,True)
    imp=Path(str(out)+'.import')
    content=imp.read_text()
    if 'preserve_alpha_test_coverage' not in content:
        content=content.replace('mipmaps/generate=true','mipmaps/generate=true\nmipmaps/preserve_alpha_test_coverage=true')
    content=content.replace('mipmaps/preserve_alpha_test_coverage=false','mipmaps/preserve_alpha_test_coverage=true')
    content=content.replace('compress/normal_map=1','compress/normal_map=2')
    content=content.replace('mipmaps/alpha_test_threshold=0.5','mipmaps/alpha_test_threshold=0.36')
    imp.write_text(content)
    print(name,solid.sum(),' pixels')
# Print the conservative trapezoidal cover of each family in normalized metres.
family=[0,3,5,7,9,12,15,18]
bands=[-1.6,1.8,4.7,8.5,12,15.39,18.3]
for k,(j,l) in enumerate(zip(family,family[1:])):
    mask=solid.reshape(18,3,448,448)[j:l].any(axis=(0,1))
    y,x=np.nonzero(mask)
    y=(.5-(y+.5)/448)*20.48+8.39
    x=np.abs(((x+.5)/448-.5)*20.48)
    widths=[]
    for i,s in enumerate(bands):
        lo=bands[max(0,i-1)]
        hi=bands[min(len(bands)-1,i+1)]
        widths.append(round(float(x[(y>lo)&(y<hi)].max(initial=0))+.18,2))
    print(k,widths)
