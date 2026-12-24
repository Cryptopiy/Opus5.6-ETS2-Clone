import {pos,route} from '../src/path.js'
for(let lane of [()=>0,route]){
 let length=0,previous=pos(0,lane(0)),regions=[]
 for(let m=0;m<5;m++){
 let start=length
 for(let i=1;i<=24000;i++){
 let s=6000*m+i*.25,p=pos(s,lane(s)); length+=p.distanceTo(previous);previous=p
 }
 regions.push(length-start)
 }
 console.log(lane===route?'pilot':'centre',{length,regions})
 if(length<25000||length>35000) throw Error('Distance')
}
