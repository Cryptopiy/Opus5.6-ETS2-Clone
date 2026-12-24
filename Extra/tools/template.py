import requests,zipfile,io,pathlib
url='https://godot-releases.nbg1.your-objectstorage.com/4.5.1-stable/Godot_v4.5.1-stable_export_templates.tpz'
class Remote(io.RawIOBase):
 cursor=0
 length=1355592535
 def seekable(self):return True
 def seek(self,offset,whence=0):
  self.cursor=[0,self.cursor,self.length][whence]+offset
  return self.cursor
 def tell(self):return self.cursor
 def read(self,n=-1):
  size=min(self.length-self.cursor,n if n>=0 else self.length)
  if size<=0:return b""
  a=self.cursor
  b=a+size-1
  r=requests.get(url,headers={"Range":f"bytes={a}-{b}"},timeout=80)
  print(a,b,r.status_code,len(r.content),flush=True)
  assert len(r.content)==size
  self.cursor+=size
  return r.content
try:
 z=zipfile.ZipFile(Remote())
 data=z.read("templates/windows_release_x86_64.exe")
except Exception:
 r=requests.get('https://github.com/godotengine/godot/releases/download/4.5.1-stable/Godot_v4.5.1-stable_export_templates.tpz',stream=True,timeout=140)
 r.raise_for_status()
 with open('work/templates.zip','wb') as f:
  for b in r.iter_content(1024*1024):f.write(b)
 data=zipfile.ZipFile('work/templates.zip').read("templates/windows_release_x86_64.exe")
pathlib.Path('tools/windows_release_x86_64.exe').write_bytes(data)
