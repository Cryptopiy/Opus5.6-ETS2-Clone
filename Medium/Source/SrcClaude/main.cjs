const {app,BrowserWindow,protocol,net,ipcMain}=require('electron'),path=require('path'),fs=require('fs'),{pathToFileURL}=require('url')
const base=path.dirname(process.execPath),arg=n=>{let a=process.argv.find(a=>a.startsWith('--'+n+'='));return a&&a.slice(n.length+3)},qa=arg('qa'),check=arg('check'),mode=qa||check
const home=arg('profile')||path.join(base,'Профиль');fs.mkdirSync(home,{recursive:true});app.setPath('userData',home);app.setPath('crashDumps',path.join(home,'Dumps'))
for(let [k,v] of [['disable-component-update'],['autoplay-policy','no-user-gesture-required'],['force_high_performance_gpu'],['disable-features','CalculateNativeWinOcclusion'],['disable-renderer-backgrounding'],['disable-background-timer-throttling'],['force-device-scale-factor',mode?'1':undefined]])if(k!='force-device-scale-factor'||v)app.commandLine.appendSwitch(k,v)
if(arg('novsync')){app.commandLine.appendSwitch('disable-gpu-vsync');app.commandLine.appendSwitch('disable-frame-rate-limit')}
protocol.registerSchemesAsPrivileged([{scheme:'app',privileges:{standard:true,secure:true,supportFetchAPI:true,stream:true}}])
app.whenReady().then(async()=>{
 protocol.handle('app',r=>{let p=path.normalize(path.join(__dirname,decodeURIComponent(new URL(r.url).pathname)));return p.startsWith(__dirname)?net.fetch(pathToFileURL(p).toString()):new Response('',{status:403})})
 let [w,h]=(arg('size')||check||'1600x900').split('x').map(Number)
 const win=new BrowserWindow({width:w,height:h,useContentSize:true,show:!mode,frame:!mode,backgroundColor:'#0b1015',autoHideMenuBar:true,title:'NORDLINE',enableLargerThanScreen:true,webPreferences:{backgroundThrottling:false}})
 win.removeMenu();if(mode){win.setContentSize(w,h);win.showInactive();win.webContents.setAudioMuted(true);if(qa)win.blur()}else if(!arg('window'))win.maximize()
 win.webContents.on('before-input-event',(e,k)=>{if(k.type==='keyDown'&&k.key==='F11')win.setFullScreen(!win.isFullScreen())})
 let errors=[];win.webContents.on('console-message',(e,l,m,n,s)=>{if(l>=(mode?2:3)&&!/Electron Security/.test(m)){errors.push(m.slice(0,1500));if(mode)console.log('!',m.slice(0,1800))}})
 win.webContents.on('render-process-gone',(e,d)=>{console.log('! render gone',d.reason);if(mode)app.exit(3)})
 await win.loadURL('app://game/index.html'+(mode?'?qa=1':''))
 const run=c=>win.webContents.executeJavaScript(c,true),save=(f,d)=>{fs.mkdirSync(path.dirname(f),{recursive:true});fs.writeFileSync(f,Buffer.from(d.split(',')[1],'base64'))}
 if(!mode)return
 try{
  await run("(async()=>{for(let i=0;i<900&&!window.ready;i++)await new Promise(r=>setTimeout(r,100));if(!window.ready)throw Error('модуль игры не загрузился');await window.ready;return true})()")
  if(qa){let out=arg('out')||'.';for(let s of JSON.parse(fs.readFileSync(qa,'utf8'))){if(s.js){let r=await run(`(async()=>{${s.js}})()`);if(r!==undefined&&r!==null)console.log(JSON.stringify(r))}if(s.wait)await new Promise(r=>setTimeout(r,s.wait));if(s.film){let fr=await run(`test.film(${s.sec||3},${s.fps||30},${s.w||640})`);fr.forEach((d,i)=>save(path.join(out,s.film,String(i).padStart(4,'0')+'.jpg'),d));console.log('film',s.film,fr.length)}if(s.wav)save(path.join(out,s.wav+'.webm'),await run(`(async()=>{${s.pre||''};let p=test.audio(${s.sec});${s.during||''};return await p})()`));if(s.shot)save(path.join(out,s.shot+'.jpg'),await run('test.shot()'))}app.exit(0)}
  else{let out=arg('out')||path.join(base,'check'),fpsLimit=arg('novsync')?0:null,res={game:'Nordline',version:require('./package.json').version,resolution:w+'x'+h,vsync:!arg('novsync'),fps_limit:fpsLimit,gpu:await run('test.gpu()'),started:new Date().toISOString(),errors,scenes:[]},plan=await run('test.plan')
   for(let i=0;i<plan.length;i++){let r=await run(`test.scene(${i})`),n=String(i+1).padStart(2,'0')+'_'+r.id+'.jpg';save(path.join(out,n),r.img);delete r.img;delete r.id;r.shot=n;res.scenes.push(r);console.log(r.region,r.camera,r.weather,r.avg_fps,'fps p95',r.p95_ms,'max',r.max_ms)}
   res.checks=await run('test.checks()');for(let [k,v] of Object.entries(res.checks))if(v===false)errors.push('Проверка не пройдена: '+k)
   res.finished=new Date().toISOString();fs.writeFileSync(path.join(out,'result.json'),JSON.stringify(res,null,2));app.exit(errors.length||res.scenes.some(s=>s.frames<30)?1:0)}
 }catch(e){console.log('!',e);app.exit(2)}
})
app.on('window-all-closed',()=>app.quit())
