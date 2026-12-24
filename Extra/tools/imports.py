"""Параметры импорта текстур: BC7, мип-уровни. Запуск после добавления файлов, затем sh tools/import.sh"""
import re
from pathlib import Path
d=Path(__file__).resolve().parents[1]/'game/data'
for f in d.rglob('*.import'):
    if f.name.startswith(('sky',)) or not re.search(r'\.(jpg|png)\.import$',f.name):continue
    s=f.read_text('utf-8');o=s
    for k,v in {'compress/mode':'2','compress/high_quality':'true','mipmaps/generate':'true','detect_3d/compress_to':'0'}.items():
        s=re.sub(rf'^{re.escape(k)}=.*$',f'{k}={v}',s,flags=re.M)
    if s!=o:f.write_text(s,'utf-8',newline='\n');print(f.name)
