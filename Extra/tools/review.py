"""Cross-check measurements made by verify.ps1 against the expected runtime states."""
from pathlib import Path
import re, json, wave
root = Path(__file__).resolve().parents[1]
logs = root / 'checks'
package = root / 'Nordspur'
stamp = (package/'Nordspur.pck').stat().st_mtime
series = {}
for key in ['scan','long','perf','road','controls','flow']:
    log = logs/f'win-{key}.log'
    text = log.read_text(encoding="utf-8")
    assert log.stat().st_mtime > stamp and 'QA END '+key in text, key
    assert not re.search(r'ERROR|WARNING',text), key
    series[key] = text
    assert 'Vulkan' in text and '(1600, 900)' in text
    print(key,"OK")
for index in range(12):
    for camera in ("inside", "chase"):
        frame=logs/f'scan-{index}-{camera}.jpg'
        assert frame.stat().st_mtime>stamp and frame.stat().st_size>10000
drive,controls = series["long"],series['controls']
assert len(set(re.findall(r"^PAIR (\d \d) 10 wheels 4 mirror lenses",drive,re.M)))==12
assert 'FLASH true' in drive and 'DELIVERY 0.0' in drive and 'BEGIN true 3' in drive
assert 'RECORD ' in drive and 'status=0' in drive
with wave.open(str(logs/'drive-mix.wav'),'rb') as w:
    assert w.getnframes()/w.getframerate()>=30.0
positions=re.findall(r'^CENTER (\d) \(([\d.]+), ([\d.]+)\) steer 0.0',controls,re.M)
assert len(positions)==3 and all(abs(float(x)-800)<.01 for _,x,y in positions)
for pattern in ["^VIEW (\\d) ", "^WEATHER (\\d) "]:
    assert sorted(re.findall(pattern,controls,re.M))==list('01234567')
assert 'PHOTO true speed 1 hidden true swing false motion 0.0' in controls
assert 'Reset 28350.0 hit=-1' in controls and 'IMPACT ' in controls
assert 'BRAKE 0.0' in controls and 'STOP engine=false' in controls and 'HORN engine=true' in controls
assert 'ROUTE s=2999' in series["road"] and 'delivery=0.0' in series["road"] and "bad=0" in series["road"]
assert 'TRAFFIC ROUTE 2999' in series["flow"] and "ONCOMING 1.94 0.0" in series["flow"]
for key,prefix in [('road','CENTERLINE'),('road','ROUTE'),('flow','TRAFFIC ROUTE'),('long','REAL DRIVE'),('controls','IMPACT'),('controls','PHOTO')]:
    print(next(l for l in series[key].splitlines() if l.startswith(prefix)))
print("Seat centers",positions)
measurements=re.findall(r'^PERF (.+?) (\d+) frames avgFPS=([\d.]+) median=([\d.]+) p95=([\d.]+) p99=([\d.]+) worst=([\d.]+)',series['perf'],re.M)
assert len(measurements)==6
for row in measurements: print(' | '.join(row))
print('Samples',sum(int(r[1]) for r in measurements))
for f in ['README.md','РЕСУРСЫ.md','Start.cmd','Nordspur.exe','Nordspur.pck','Licenses/Godot-LICENSE.txt','Licenses/Godot-COPYRIGHT.txt','Licenses/PolyHaven.json']:
    assert (package/f).is_file()
print("Package OK")

