import json,sys
sys.stdout.reconfigure(encoding='utf-8')
d=json.load(open('check/result.json',encoding='utf-8'));print(d['version'],d['resolution'],'ошибки',len(d['errors']),d['errors'][:4],d['notes'],d['wheel_hub_x']);print(d['impact'])
for s in d['scenes']:print('%-20s %6.1f p95 %5.2f p99 %5.2f max %6.2f'%(s['shot'],s['avg_fps'],s['p95_ms'],s['p99_ms'],s['max_ms']))
