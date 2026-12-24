// Список людей по секциям: tools/people.sh (без окна).
import '../src/chunks.js'
import '../src/native.js'
import '../src/crash.js'
import * as T from 'three'
import {landscape} from '../src/nature.js'
const world=landscape(new T.Scene(),null,new T.MeshBasicMaterial())
for(const id of (process.argv[2]||'400,4400,14600,14800,19000,19200,25000').split(',').map(Number)){const it=world.make(id);let q;do{q=it.next()}while(!q.done);for(const p of q.value.land.people)console.log(id,p.type,'s',p.s.toFixed(1),'x',p.x.toFixed(2),'y',(p.y??.14).toFixed(2),p.walk?'идёт '+p.walk.toFixed(0):'стоит '+(p.face??0).toFixed(1),p.talk?'говорит':'')}
process.exit(0)
