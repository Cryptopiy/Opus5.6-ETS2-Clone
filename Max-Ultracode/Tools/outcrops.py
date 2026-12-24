"""Preserve original Poly Haven mesh/model dependencies so Godot can bake its own levels of detail."""
from pathlib import Path
import shutil,json
from prepare import mipmap
credits={}
for key in ('rock_face_01','rock_moss_set_01'):
 src=Path('Resources')/key
 dest=Path('Source/Outcrops')/key
 data=json.loads((src/'source.json').read_bytes())
 credits[key]=data
 for name in data['files']:
  target=dest/name
  target.parent.mkdir(parents=True,exist_ok=True)
  shutil.copyfile(src/name,target)
  if name.endswith(('.jpg','.png')):mipmap(target)
  print(target)
Path('Resources/models_used.json').write_text(json.dumps(credits,ensure_ascii=False,indent=2),encoding='utf8')
