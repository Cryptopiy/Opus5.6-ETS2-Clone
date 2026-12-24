// What the forge makes: sections, baking options and preview cameras of every model.
import {orbit} from './peek.mjs'
import {CARS} from './cars.mjs'
import {COCKPIT} from './cockpit.mjs'
const T=k=>({file:'forge',sections:[['cabin.mjs','cabin',k],['cabin.mjs','trimmings',k],['bumper.mjs','bumper',k],['chassis.mjs','chassis',k],['cabin.mjs','inside',k]],bake:{ground:0,neat:g=>['chassis','inside','deflectors','mirrorR','mirrorL','lamps','beacon','bar'].includes(g)},
 view:{axles:[['wheelF',1.045,0],['wheelR',1.10,3.8]],paint:[[.045,.16,.27],[.30,.055,.045],[.55,.55,.52]][k],skip:['lamps','beacon','bar'],cams:[orbit([0,1.75,1],-.75,.10,11.5,30),orbit([0,1.75,-1],0,.03,10,28),orbit([0,1.75,1.6],-1.5708,.03,12,32),orbit([0,1.8,1.6],-2.5,.22,12,32),orbit([.55,1.0,-1.3],-.42,.10,3.6,30),orbit([1.1,2.3,-.9],-.95,.08,4.2,32)]}})
const R=k=>({file:'forge',sections:[['trailer.mjs','frame',k],['trailer.mjs','load',k]],bake:{ground:0},view:{axles:[6.99,8.30,9.61].map(z=>['wheelT',1.05,z]),cams:[orbit([0,1.9,5.3],2.45,.14,19,34),orbit([0,1.6,11],3.05,.05,9,34),orbit([0,1.9,5.3],-1.5708,.03,21,34),orbit([0,1.9,3],-.8,.12,17,34)]}})
const K=(n,paint)=>{const c=CARS[n],h=n==='van'?1.2:.75;return {file:'cars',sections:[['cars.mjs','car',n]],bake:{ground:0,cells:.3,reach:.5,neat:g=>g==='cabin'},view:{wheel:'alloy',axles:[['alloy',c.W-.115,c.za,c.R],['alloy',c.W-.115,c.zr,c.R]],paint,cams:[orbit([0,h,0],-.70,.12,n==='van'?9.5:7.2,32),orbit([0,h,0],2.45,.14,n==='van'?9.5:7.2,32),orbit([0,h,0],-1.5708,.04,n==='van'?10:7.6,32)],cols:3,w:640,h:440}}}
// Cockpits: seen from the driver's eye, with the field of view of the game.
const E=(k,yaw=0,pitch=-.11,fov=62)=>{const e=COCKPIT[k].eye;return {eye:e,at:[e[0]+Math.sin(yaw)*Math.cos(pitch),e[1]+Math.sin(pitch),e[2]-Math.cos(yaw)*Math.cos(pitch)],fov}}
const C=k=>({file:'cockpit',sections:['lining','dash','controls','wheel','extras','furniture'].map(s=>['cockpit.mjs',s,k]),bake:{ground:null,reach:.32,alone:['wheel'],hide:false,cells:.12,power:1.05,neat:()=>false},view:{wheelAt:k,cams:[E(k),E(k,-.75,-.15),E(k,.75,-.2),E(k,.35,-.45,50)],w:960,h:540}})
export const MODELS={
 alloy:{file:'cars',sections:[['cars.mjs','carWheel']],bake:{ground:null,reach:.2,cells:0},view:{cams:[orbit([0,0,0],-1.2,.1,1.5,30)]}},
 hatch:K('hatch',[.30,.31,.32]),estate:K('estate',[.02,.045,.11]),sedan:K('sedan',[.05,.055,.06]),suv:K('suv',[.33,.03,.02]),mpv:K('mpv',[.45,.45,.44]),van:K('van',[.62,.62,.60]),police:{...K('estate',[.55,.56,.57]),sections:[['cars.mjs','car','estate'],['cars.mjs','livery','estate']]},
 wheels:{file:'forge',sections:[['wheels.mjs','wheels']],bake:{ground:null,alone:['wheelF','wheelR','wheelT'],reach:.35,hide:true},view:{cams:[orbit([0,0,0],-1.2,.1,2.4,30)]}},
 driver:{file:'cockpit',sections:[['hand.mjs','hand'],['hand.mjs','sleeve'],['hand.mjs','watch']],bake:{ground:null,reach:.03,alone:['sleeve','watch'],hide:false,cells:0,neat:()=>false},after:m=>{m.parts=m.parts.filter(p=>p.group!=='dummy')},view:{skip:['sleeve','watch'],cams:[orbit([.005,-.03,.02],Math.PI-.75,.45,.55,28),orbit([.005,-.03,.02],Math.PI-.2,.7,.55,28),orbit([.005,-.03,.02],Math.PI+.9,.2,.55,28)],cols:3,w:640,h:560}},
 ...Object.fromEntries(['man','woman','worker','officer'].map(k=>['p_'+k,{file:'people',sections:[['people.mjs','person',k],['people.mjs','person',k,1]],bake:{ground:0,reach:.22,hide:false,cells:0,neat:()=>false},view:{cams:[orbit([0,.92,0],-.55,.06,3.4,34),orbit([0,.92,0],Math.PI-.5,.06,3.4,34),orbit([0,k==='woman'?1.54:1.64,0],-.45,.05,.85,34)],cols:3,w:520,h:720,skip:['topF','legsF','shoesF','skinF','hairF']}}])),
 cab0:C(0),cab1:C(1),cab2:C(2),
 sern:T(0),varde:T(1),elan:T(2),curtain:R(0),tanker:R(1),box:R(2),deck:R(3),
 rigid:{file:'forge',sections:[['trailer.mjs','rigid']],bake:{ground:0},view:{axles:[['wheelF',1.045,0],['wheelR',1.10,5]],cams:[orbit([0,1.7,3],2.4,.12,14,34),orbit([0,1.7,3],-.8,.12,14,34)]}}
}
// Traffic copies: which groups survive, near and far error, smallest part kept far away.
export const TRAFFIC={
 hatch:{},estate:{},police:{},sedan:{},suv:{},mpv:{},van:{},
 sern:{skip:['lamps','bar','beacon'],near:.0065,far:.040},varde:{skip:['lamps','bar','beacon'],near:.0065,far:.040},elan:{skip:['lamps','bar','beacon'],near:.0065,far:.040},
 curtain:{near:.004,far:.055},box:{near:.004,far:.030},tanker:{near:.004,far:.030},rigid:{near:.004,far:.030},vcab:{of:'varde',skip:['lamps','bar','beacon','chassis','deflectors'],near:.0065,far:.040}
}
