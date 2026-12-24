"""Fetch only published CC0 previews. No account or authentication required."""
import html,json,re,time,requests,sys
from pathlib import Path
src=Path('Resources/Field')
src.mkdir(parents=True,exist_ok=True)
def cache(author,key):
 url=f'https://freesound.org/people/{author}/sounds/{key}/'
 meta=src/f'{key}.json'; out=src/f'{key}.mp3'
 if meta.exists() and out.exists():return
 response=requests.get(url,timeout=22)
 response.raise_for_status()
 page=response.text
 licence=re.search(r'title="Go to the full license text" href="(https?://creativecommons.org/publicdomain/zero/1.0/)"',page)
 if not licence:
  print('Not using',url,flush=True)
  return
 title=html.unescape(re.search(r'<title>\s*(.*?)\s*</title>',page,re.DOTALL)[1])
 title=' '.join(title.split()).removeprefix('Freesound - ').removesuffix(' by '+author)
 prop=re.search(r'data-static-file-url="(https://cdn.freesound.org/previews/\d+/'+str(key)+r'_\d+-hq.mp3)"',page)
 if not prop: prop=re.search(r'data-mp3="(https://cdn.freesound.org/previews/\d+/'+str(key)+r'_\d+-lq.mp3)"',page)
 data=requests.get(prop[1],timeout=45)
 data.raise_for_status()
 if 'audio/' not in data.headers.get('Content-Type',''):raise ValueError(data.headers.get('Content-Type'))
 meta.write_text(json.dumps(dict(author=author,title=title,key=key,source=url,licence=licence[1],url=prop[1]),ensure_ascii=False,indent=2),encoding='utf-8')
 out.write_bytes(data.content)
 print(key,title,len(data.content),flush=True)
if __name__=='__main__':
 for req in sys.argv[1:]:
  try:cache(*req.split('/'))
  except Exception as e:print(e)
  time.sleep(.28)
