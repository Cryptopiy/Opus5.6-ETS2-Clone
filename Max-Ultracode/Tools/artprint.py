"""Copy the original game illustration into the engine with mipmaps and no resizing."""
import sys, shutil
from PIL import Image
from prepare import dest, mipmap, Path
for name in sys.argv[1:]:
    path=next(Path('Design').glob(name+'-*.png'))
    out=dest/path.name.split('-',1)[1]
    shutil.copyfile(path,out)
    mipmap(out,True)
    if 'A' in Image.open(out).getbands():
        imp=Path(str(out)+'.import')
        content=imp.read_text()
        if 'preserve_alpha_test_coverage' not in content:
            content=content.replace('mipmaps/generate=true','mipmaps/generate=true\nmipmaps/preserve_alpha_test_coverage=true')
        content=content.replace('mipmaps/preserve_alpha_test_coverage=false','mipmaps/preserve_alpha_test_coverage=true')
        imp.write_text(content)
    print(out)
