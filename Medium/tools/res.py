import json,sys
r=json.load(open(sys.argv[1] if len(sys.argv)>1 else 'check/result.json',encoding='utf8'));print(r['errors'][:5],r['gpu'],r['resolution']);print(json.dumps(r['checks'],ensure_ascii=False))
for s in r['scenes']:print(s['shot'],s['avg_fps'],s['p95_ms'],s['p99_ms'],s['max_ms'],s['draw_calls'],s['triangles'])
