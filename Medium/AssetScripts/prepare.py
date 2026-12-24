import urllib.request as u,zipfile,tarfile,os,shutil
from pathlib import Path
def fetch(url,p):
 if not Path(p).exists(): u.urlretrieve(url,p)
fetch('https://registry.npmjs.org/three/-/three-0.170.0.tgz','Temp/three.tgz')
with tarfile.open('Temp/three.tgz') as f:
 for name in ['build/three.module.js','examples/jsm/geometries/RoundedBoxGeometry.js','LICENSE']:
  Path('Src/'+name.split('/')[-1]).write_bytes(f.extractfile('package/'+name).read().replace(b"from 'three'",b"from './three.module.js'"))
fetch('https://github.com/electron/electron/releases/download/v35.7.5/electron-v35.7.5-win32-x64.zip','Temp/e.zip')
zipfile.ZipFile('Temp/e.zip').extractall('Build')
os.replace('Build/electron.exe','Build/Nordline.exe')
