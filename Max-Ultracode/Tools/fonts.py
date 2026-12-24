"""Font assets under the SIL OFL 1.1. Original files, original family names."""
from pathlib import Path
import requests
for key,files in [('golostext',['GolosText[wght].ttf']),('barlowcondensed',['BarlowCondensed-SemiBold.ttf','BarlowCondensed-Bold.ttf'])]:
 for name in ['OFL.txt']+files:
  path=Path('Resources/Fonts')/(key+'-OFL.txt') if name.endswith('.txt') else Path('Source/Fonts')/name.replace('[wght]','')
  path.parent.mkdir(parents=True,exist_ok=True)
  if path.exists(): continue
  url=f'https://raw.githubusercontent.com/google/fonts/main/ofl/{key}/{name}'
  r=requests.get(url,timeout=30);r.raise_for_status()
  path.write_bytes(r.content)
  print(path,len(r.content))
