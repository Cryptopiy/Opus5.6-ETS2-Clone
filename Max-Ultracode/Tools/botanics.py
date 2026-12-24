"""Pass through the original foliage atlases and configure the game importer."""
from pathlib import Path
import shutil
from prepare import mipmap
for key in ('11-fir-limbs','12-leafy','14-spruces','15-grove','16-understory','20-needles'):
 src=Path('Design')/(key+'.png')
 target=Path('Source/Textures')/src.name[3:]
 shutil.copyfile(src,target)
 mipmap(target, True)
 imp=Path(str(target)+'.import')
 s=imp.read_text()
 if 'preserve_alpha_test_coverage' not in s: imp.write_text(s+'mipmaps/preserve_alpha_test_coverage=true\n')
 print(key, target.name)
