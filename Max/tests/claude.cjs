// Сценарии проверки сборки Claude: node tests/claude.cjs features|operator|loop|garage|borders|portals|scenic|tour
// Запуск идёт через общую очередь на видеокарту. Кадры и журнал пишутся в tmp/claude/tests/<режим>/.
const fs=require('node:fs'),path=require('node:path'),{spawnSync}=require('node:child_process')
const mode=process.argv[2]||'features',root=path.dirname(__dirname),dir=path.join(root,'Claude'),out=path.join(root,'tmp','claude','tests',mode)
fs.mkdirSync(out,{recursive:true})
const queue=path.join(path.dirname(root),'Coordinator','gpu.py')
const run=spawnSync('python',[queue,'NordspurThree','shot','--max-min',mode==='loop'?'14':'9','--wait-min','60','--',path.join(dir,'Nordspur.exe'),'--verify='+mode,'--out='+out,...process.argv.slice(3)],{cwd:dir,windowsHide:true,encoding:'utf8'})
if(run.error)throw run.error
const log=fs.readFileSync(path.join(dir,'engine','run.log'),'utf8');fs.writeFileSync(path.join(out,'run.log'),log)
const lines=log.trim().split('\n');console.log(lines.filter(l=>/^(loop done|Streaming|All frames|road |collision|operator ok|DONE|center\d)/.test(l)).map(l=>l.slice(0,260)).join('\n'))
const bad=lines.filter(l=>/^ERROR/.test(l)||/"err":[1-9]/.test(l))
if(run.status!==0||bad.length||!log.trim().endsWith('DONE')){console.error('ПРОВАЛ',run.status,bad.slice(0,3),lines.slice(-6).join('\n'));process.exit(1)}
if(mode==='loop'&&!/loop done .*"job":0,"errors":0/.test(log)){console.error('Круг не закончен');process.exit(1)}
if(mode==='features'){const c=lines.filter(l=>/^center[0-2] /.test(l));if(c.length!==3||c.some(l=>Math.abs(JSON.parse(l.slice(8)).hub)>1e-6)){console.error('Ступица смещена');process.exit(1)}}
console.log('УСПЕХ',mode)
