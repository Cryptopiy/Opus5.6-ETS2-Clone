import * as T from 'three'
const fs=require('fs')
const {sin,cos,abs,atan}=Math
export const clamp=(v,a=0,b=1)=>Math.max(a,Math.min(v,b))
export const mix=(a,b,t)=>a+(b-a)*t
export function sm(a,b,s){let u=clamp((s-a)/(b-a));return u*u*(3-2*u)}
export const band=(s,a,b,w)=>sm(a-w,a,s)*sm(b+w,b,s)
export const wrap=s=>s-30000*Math.floor(s/30000)
export const region=s=>Math.floor(wrap(s)/6000)
export function rand(seed){let n=seed|0;return ()=>((n=(Math.imul(1664525,n)+1013904223)|0)>>>0)/4294967296}
function hash(i,j){let n=Math.imul(i,87253)^Math.imul(j,10619863);n=Math.imul(n^(n>>>16),0x7feb352d);n=Math.imul(n^(n>>>15),0x846ca68b);return ((n^(n>>>16))>>>0)/2147483648-1}
export function noise(x,z){let a=Math.floor(x),b=Math.floor(z),h=sm(0,1,x-a),v=sm(0,1,z-b)
return mix(mix(hash(a,b),hash(a+1,b),h),mix(hash(a,b+1),hash(a+1,b+1),h),v)}
export const highway=s=>band(wrap(s),12000,18000,175)
export const village=s=>band(wrap(s),18200,23800,160)
export const edge=s=>4.5+highway(s)*6-village(s)*.75
export const lane=s=>1.9+highway(s)*4.55-village(s)*.22
export const route=s=>lane(s)-3.75*band(s,14732,14856,115)
export const tunnel=s=>Math.max(band(wrap(s),2070,2410,18),band(wrap(s),9290,9650,18))
export const viaduct=s=>band(s,2950,3620,85)
// The valley under the viaduct runs on to both sides.
const gully=s=>band(s,2990,3580,130)
export const bridge=s=>band(s,7000,7800,40)
export const settlement=s=>band(s,19000,20100,40)+band(s,22000,22600,40)
export const chalets=s=>band(s,400,900,60)+band(s,4200,5500,60)
function center(s){
 s=wrap(s)
 if(s<6000)return band(s,360,5600,350)*(53*sin(s/225)+18*sin(s/111)+37*sin(s/460))
 if(s<12000)return band(s,6320,11620,320)*(1-band(s,7000,7800,350))*(49*sin(s/245)+19*cos(s/130))
 if(s<18000)return band(s,12600,17400,600)*(1-band(s,15350,15750,390))*53*sin(s/395)
 if(s<24000)return band(s,18430,23560,430)*(42*sin(s/224)+13*cos(s/160))
 return band(s,24600,29400,600)*23*sin(s/396)
}
export function height(s){
 s=wrap(s)
 if(s<6000)return band(s,670,5300,660)*(13+7*cos(s/323)+3*sin(s/198))
 if(s<12000)return band(s,8300,11500,480)*4*sin(s/240)
 if(s<18000)return band(s,12500,17500,500)*(1-band(s,15350,15750,350))*4*cos(s/430)
 if(s<24000)return band(s,18400,23600,400)*4.8*sin(s/306)
 return 0
}
export const yaw=s=>-atan((center(s+1)-center(s-1))*.5)
export const pitch=s=>atan((height(s+1)-height(s-1))*.5*cos(yaw(s)))
export function pos(s,x=0,h=0){let a=x?yaw(s):0;return new T.Vector3(center(s)+x*cos(a),height(s)+h,-s-x*sin(a))}
// Sections with a scanned rock wall: [from, to, side, distance from the road edge, height scale]
export const WALLS=[[1180,1420,1,7.5,1.15],[1560,2030,1,6.2,1.35],[2470,2760,-1,6.5,1.3],[4560,4900,1,9,1.1],[6160,6960,-1,4.4,1.45],[7850,9262,-1,4.2,1.5],[9690,11700,-1,4.6,1.4]]
// The valley opens on either side in turn; cuttings keep their slopes.
const rising=(s,side)=>{let k=.08+.92*sm(-.12,.34,noise(s/430+3.1,side*3.7+.4));for(const w of WALLS)if(w[2]===side)k=Math.max(k,band(s,w[0],w[1],110));return Math.max(k,band(s,2040,2440,60),band(s,9260,9680,60))}
// Upper edge of a rock cutting above the road, uneven and running out at both ends.
export const wallTop=(w,s)=>9.2*w[4]*(.66+.42*noise(s*.024,w[0]*.01)+.16*noise(s*.13,w[0]*.02))*sm(w[0],w[0]+22,s)*sm(w[1],w[1]-22,s)+.35
// Heights of the open relief along the road, 40 m apart, relative to sea level of the district.
let strips=null
function relief(set,s,x){
 if(!strips){strips={};try{const m=JSON.parse(fs.readFileSync('assets/claude/relief.json','utf8')),b=fs.readFileSync('assets/claude/relief.bin');for(const [k,v] of Object.entries(m))strips[k]={...v.strip,h:new Int16Array(b.buffer.slice(b.byteOffset+v.strip.at,b.byteOffset+v.strip.at+v.strip.rows*v.strip.cols*2))}}catch(e){if(e.code!=='ENOENT')throw e}}
 const q=strips[set];if(!q)return 0
 const u=clamp((x-q.x0)/q.step,0,q.cols-1.001),v=clamp((s-q.s0)/q.step,0,q.rows-1.001),i=u|0,j=v|0,a=u-i,b=v-j,o=j*q.cols+i;return (mix(mix(q.h[o],q.h[o+1],a),mix(q.h[o+q.cols],q.h[o+q.cols+1],a),b))/8
}
// Noise screens beside the autobahn: from, to, side.
export const SCREENS=[[13220,13780,-1],[13980,14560,1],[15980,16560,-1],[16900,17620,1]]
export const PARAPETS=[[1432,1552],[3652,4176]],parapet=s=>PARAPETS.some(([a,b])=>s>=a-2&&s<=b+2)?1:0
const DISTRICT=['alps','fjord','hills','hills','hills']
export function ground(s,x){
 s=wrap(s);let d=abs(x),w=Math.max(0,d-edge(s)),m=region(s),q=noise(s*.014,x*.025),n=noise(s*.054,x*.07)
 let value=-.045+sm(1,56,w)*(q*3+noise(s/120,x/140)*11)+sm(1,15,w)*(.2+.42*n)
 if(m===0){
 let f=sm(1+chalets(s)*25,34+chalets(s)*16,w)
 let face=noise(s/140,x/120)*.57+.39+.18*q
 value+=f*(w*.47*face*rising(s,x<0?-1:1)+n*1.25)
 value*=1-chalets(s)*sm(34,26,d)
 value=mix(value,-25+6*q,gully(s)*sm(330,60,d));value+=sm(5,16,d)*tunnel(s)*25
 }
 if(m===1){
 // The shore ends on both sides of the bridge and slopes into the water along the road.
 if(x>0)value=mix(-.12-sm(0,25,w)*(18.5+q+n*.5),-24,Math.max(bridge(s),band(s+14*q*sm(2,12,w),7000+w*.4,7800-w*.4,40+w*.5)*sm(.6,4,w)))
 else value=mix(-.06+sm(1,30,w)*(310*(1-Math.exp(-w/310))*(.80+.40*noise(s/138,x/90))+5*n+6*q),-24,Math.max(bridge(s),band(s+22*q,7000+d*.12,7800-d*.12,40+d*.95)))
 }
 // Behind a cutting the ground stands level with its upper edge.
 if(m<2){const side=x<0?-1:1;for(const c of WALLS)if(c[2]===side&&s>c[0]&&s<c[1])value=Math.max(value,wallTop(c,s)*sm(c[3]+1.2,c[3]+4.4,w)*sm(150,55,w))}
 if(m===2){value*=1-band(s,16020,16380,100)*sm(130,100,d);for(const c of SCREENS)if(c[2]===(x<0?-1:1))value=mix(value,-.12,band(s,c[0],c[1],30)*sm(6.5,4.6,w))}
 if(m===3)value*=1-settlement(s)*sm(48,35,d)
 if(m===4)value=d<120?-.05:value*.25
 // Match both shoreline profiles to a continuous verge at each district boundary.
 let offset=s%6000
 if(m===4&&x>45)value=-.054-sm(45,54,x)*12
 value=mix(-.054,value,sm(0,184+Math.max(0,d-40)*1.25,Math.min(offset,6000-offset)))
 // Beyond the verge the near terrain follows the same relief that stands on the horizon.
 const t=m===0?sm(80,400,w):m===1?(x<0?sm(95,420,w):0):m===4?(x<0?sm(170,560,w):0):sm(130,560,w)
 return t>0?mix(value,relief(DISTRICT[m],s,center(s)+x)-height(s)+(m===0?tunnel(s)*30*sm(720,300,d):0),t):value
}
// Fields of the hill country, cells of 190 by 150 metres. The terrain shader runs the same integer hash:
// below .30 stubble with bales, up to .36 ploughed land, green crops above.
export function fieldKind(x,z){let i=Math.floor(x*.0052),j=Math.floor(z*.0068),n=Math.imul(i,374761393)+Math.imul(j,668265263)|0;n=Math.imul(n^(n>>>13),1274126177);return ((n^(n>>>16))>>>0)/4294967296}
export function cropland(s,x){const m=region(s),d=abs(x);if(m!==2&&m!==3)return 0;const a=m===2?54:26+38*settlement(s);return sm(a,a+11,d)*sm(-.40,-.12,noise(s*.0052,(x<0?-1:1)*3.21+x*.004))}
export const api={pos,yaw,edge,lane,ground}
