import requests,zipfile,io,pathlib
for tag in ['4.5.1','4.4.1','4.6.1']:
 name=f'Godot_v{tag}-stable_win64.exe'
 r=requests.get(f'https://github.com/godotengine/godot/releases/download/{tag}-stable/{name}.zip',timeout=80)
 print(tag,r.status_code)
 if r.ok:
  with zipfile.ZipFile(io.BytesIO(r.content)) as z:z.extractall("tools/Godot")
  pathlib.Path("tools/Godot/_sc_").touch()
  break
