// Nordspur workshop. World units in metres; the main bay is centred on the world origin.
import * as T from 'three'
import {Reflector} from 'three/addons/objects/Reflector.js'
import {RoundedBoxGeometry} from 'three/addons/geometries/RoundedBoxGeometry.js'

const V=T.Vector3,pi=Math.PI,half=pi/2,{sin,cos,min,max,abs}=Math
const paint=0x30475b,steel=0x647783,beam=0x202c34,black=0x14191c,red=0x991e19,rail=0x1d4d70
const yellow=0xf6a321,wood=0x845d39,chrome=0xc6c7bc
const signs=[-1,1]

function floor(scene){
  const concrete=new T.TextureLoader().load('assets/land-concrete.jpg')
  concrete.wrapS=concrete.wrapT=T.RepeatWrapping
  concrete.anisotropy=6
  const p=new Reflector(new T.PlaneGeometry(37,44),{textureWidth:576,textureHeight:324,multisample:0,clipBias:.001})
  p.rotation.x=-half;p.receiveShadow=true
  const {textureMatrix,tDiffuse}=p.material.uniforms
  p.material=new T.MeshStandardMaterial({color:0x3e4143,roughness:.51,metalness:.24})
  p.material.onBeforeCompile=shader=>{
    shader.uniforms.shopReflection=tDiffuse;shader.uniforms.shopMatrix=textureMatrix;shader.uniforms.slab={value:concrete}
    const shared='varying vec4 refPt; varying vec2 uvFloor;\n'
    shader.vertexShader=shared+'uniform mat4 shopMatrix;\n'+shader.vertexShader.replace('#include <begin_vertex>',`
      #include <begin_vertex>
      uvFloor=vec2(position.x,-position.y); refPt=shopMatrix*vec4(position,1.);`)
    shader.fragmentShader=shared+'uniform sampler2D shopReflection, slab;\n'+shader.fragmentShader
      .replace('#include <map_fragment>',`
      vec2 uv=uvFloor;
      float fine=texture2D(slab,uv*.417).r;
      float mottled=texture2D(slab,uv*.084).r;
      float grime=texture2D(slab,uv*.031+vec2(.34,.21)).r;
      float broad=texture2D(slab,uv*vec2(.24,.018)).r;
      float wet=smoothstep(.72,.925,.37*mottled+.23*fine+.4*grime);
      vec2 joint=abs(fract(uv*.2+.5)-.5)*5.;
      float seam=1.-smoothstep(.007,.026,min(joint.x,joint.y));
      float side=abs(uv.x);
      float bend=smoothstep(8.,18.,abs(uv.y));
      float tread=abs(abs(uv.x+bend*bend*2.)-1.026);
      float tracks=(1.-smoothstep(.108,.32,tread))*(.49+.43*sin(tread*131.)+.49*broad);
      float fade=1.-.75*smoothstep(7.,19.,max(side,abs(uv.y)));
      float pit=1.-smoothstep(1.37,2.1,side);
      float shade=1.-.64*pit*(1.-smoothstep(7.8,9.3,abs(uv.y)));
      float grimeMask=clamp(.035+(mottled-.63)*1.53+(fine-.78)*.96+grime*.72,.19,1.48);
      float strip=(1.-smoothstep(.049,.073,abs(side-2.37)))*smoothstep(.53,.71,fine);
      float warning=step(3.35,side)*(1.-step(4.,side))*step(.5,fract(uv.y*1.15+side*.88));
      strip=max(strip,warning*.86*step(8.7,abs(uv.y))*smoothstep(.42,.78,fine));
      diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.462,.227,.029),strip);
      diffuseColor.rgb*=grimeMask*(1.-.64*seam)*(1.-.39*tracks)*fade*shade;
      `)
      .replace('#include <roughnessmap_fragment>','float roughnessFactor=clamp(.62-.33*wet+(fine-.73)*.57,.14,.95);')
      .replace('#include <opaque_fragment>',`
      vec2 uvRefl=refPt.xy/refPt.w;
      uvRefl+=vec2(mottled-.79,fine-.79)*(.064-.027*wet);
      vec3 reflected=texture2D(shopReflection,uvRefl).rgb*.42;
      reflected+=texture2D(shopReflection,uvRefl+vec2(.0017,.008)).rgb*.29;
      reflected+=texture2D(shopReflection,uvRefl-vec2(.0017,.008)).rgb*.29;
      outgoingLight*=mix(.49,.81,shade)*vec3(1.,.928,.844);
      outgoingLight=mix(outgoingLight,min(reflected,vec3(3.2)),(.043+.243*wet)*shade*.936*fade*(1.-.39*seam));
      #include <opaque_fragment>`)
  }
  scene.add(p)
}

function fixtures(scene){
  let seed=1273
  const rand=()=>((seed=Math.imul(seed,1664525)+1013904223|0)>>>0)/4294967296
  const rough=new T.MeshStandardMaterial({roughness:.77,metalness:.087})
  const metal=new T.MeshStandardMaterial({roughness:.38,metalness:.45})
  const industrial=new T.MeshStandardMaterial({roughness:.47,metalness:.39})
  const rubber=new T.MeshStandardMaterial({roughness:.91,metalness:.03})
  const light=new T.MeshBasicMaterial({color:new T.Color(4.2,3.8,3.17)})
  const day=new T.MeshBasicMaterial({map:new T.TextureLoader().load('assets/land-glass.jpg'),color:new T.Color(2.29,3.04,3.78)})
  const warm=new T.MeshBasicMaterial({color:new T.Color(5.1,2.28,.53)})
  const cube=new T.BoxGeometry(),round=new RoundedBoxGeometry(1,1,1,1,.051)
  const drum=new T.CylinderGeometry(.5,.5,1,22),pipe=new T.CylinderGeometry(.5,.5,1,8)
  const tire=new T.LatheGeometry([[.321,-.155],[.446,-.16],[.492,-.142],[.524,-.102],[.524,.101],[.491,.149],[.443,.161],[.316,.15],[.315,-.155]].map(a=>new T.Vector2(...a)),36)
  const batches=new Map(),obj=new T.Object3D(),up=new V(0,1,0)
  function put(g,m,col){
    const id=g.uuid+m.uuid
    if(!batches.has(id))batches.set(id,{g,m,transforms:[]})
    obj.updateMatrix();batches.get(id).transforms.push([obj.matrix.clone(),new T.Color(col)])
  }
  function box(x,y,z,w,h,d,col,m=metal,ry=0,rx=0,rz=0,g=cube){
    obj.position.set(x,y,z);obj.rotation.set(rx,ry,rz,'YXZ');obj.scale.set(w,h,d);put(g,m,col)
  }
  const cylinder=(x,y,z,diameter,length,col,m=metal,rx=0,rz=0)=>box(x,y,z,diameter,length,diameter,col,m,0,rx,rz,drum)
  function strut(x,y,z,X,Y,Z,width,col=beam,g=cube){
    const a=new V(x,y,z),u=new V(X,Y,Z).sub(a)
    obj.position.copy(a).addScaledVector(u,.5)
    obj.scale.set(width,u.length(),width)
    obj.quaternion.setFromUnitVectors(up,u.normalize());put(g,metal,col)
  }
  function spot(x,y,z,r,color,power){
    const lamp=new T.PointLight(color,power,r,2);lamp.position.set(x,y,z);scene.add(lamp)
  }
  // Insulated steel cladding, clerestories and insulated duct runs.
  for(const s of signs){
    const x=s*18.25,z=s*21.84
    box(x,5.25,0,.24,10.5,44,paint,rough)
    box(0,5.25,z,36.5,10.5,.24,0x40505b,rough)
    box(x-.17*s,.413,0,.19,.826,44,0x646362,rough)
    box(0,.413,z-.17*s,36.6,.826,.19,0x676863,rough)
    for(let i=0;i<151;i++)box(x-.147*s,4.981,i*.29-21.75,.074,9.711,.056,0x233541)
    for(let i=0;i<112;i++)box(i*.319-17.71,5.05,z-.146*s,.059,10.1,.079,0x2d3f49)
    for(const y of [.146,.873,3.71,5.82,8.35,9.93]){
      box(x-.221*s,y,0,.124,.104,44,beam)
      box(0,y,z-.221*s,36.29,.108,.125,beam)
    }
    for(let j=0;j<8;j++){
      const cz=(j-3.5)*5.35
      box(x-.243*s,7.045,cz,.181,2.162,5.048,beam)
      for(let k=-2;k<=2;k++)for(let row=0;row<2;row++){
        const hue=new T.Color(.76,.876,.973).multiplyScalar((.81+rand()*.19)*(row?.99:.74))
        box(x-.341*s,6.551+row*.993,cz+k*.968,.042,.909,.904,hue,day)
      }
    }
    cylinder(x-.773*s,8.676,0,.656,43.25,steel,metal,half)
    for(let i=-9;i<=9;i++)cylinder(x-.773*s,8.676,i*2.15,.693,.065,beam,metal,half)
    for(let i=-4;i<=4;i++){
      const z=5.35*i
      box(x-.423*s,5.1,z,.639,10.2,.212,beam)
      box(x-.738*s,5.1,z,.093,10.2,.427,0x354450)
      box(x-.612*s,1.001,z,.497,2.002,.521,yellow)
      for(let j=0;j<4;j++)box(x-.612*s,.201+.47*j,z,.523,.188,.541,black)
    }
    // Overhead sectional doors and high-visibility protectors.
    for(const k of [-1,0,1]){
      const dx=k*10.08
      box(dx,3.686,z-.366*s,8.912,7.372,.319,black)
      for(let j=0;j<14;j++){
        const y=.272+.497*j
        box(dx,y,z-.523*s,8.261,.436,.131,j===5||j===6?beam:0x677581)
        if(j===5||j===6)for(let q=-3;q<=3;q++){
          box(dx+q*1.121,y,z-.612*s,1.018,.341,.047,new T.Color(.76,.844,.9).multiplyScalar(.73+rand()*.246),day)
        }
        for(const t of signs)box(dx+3.474*t,y,z-.602*s,.063,.479,.03,steel)
      }
      for(const t of signs){
        box(dx+4.226*t,3.659,z-.601*s,.19,7.318,.177,steel)
        const bz=z-1.013*s,bx=dx+4.346*t
        cylinder(bx,.724,bz,.213,1.448,yellow,industrial)
        for(let i=0;i<3;i++)cylinder(bx,.353+i*.41,bz,.222,.168,black)
      }
      box(dx,7.239,z-.746*s,2.928,.062,.161,0xffffff,light)
    }
  }
  // Paired upper and lower chords with alternating diagonal braces.
  box(0,10.59,0,36.89,.198,44,0x43505c,rough)
  for(let i=-27;i<=27;i++)box(i*.657,10.458,0,.21,.08,43.71,beam)
  for(let j=-4;j<=4;j++){
    const z=j*5.35
    for(const y of [8.933,10.176]){
      box(0,y,z,35.853,.198,.16,beam)
      box(0,y-.113,z,35.853,.05,.386,steel)
    }
    for(let i=0;i<18;i++)strut(-17.82+i*1.98,i%2?10.176:8.933,z,-15.84+i*1.98,i%2?8.933:10.176,z,.118)
  }
  for(const x of [-12.1,-5.15,0,5.15,12.1]){
    box(x,8.74,0,.081,.106,42.4,beam)
    for(let j=-3;j<=3;j++){
      let z=j*5.35
      for(const s of signs)box(x,8.448,z+s*1.531,.025,.52,.025,steel)
      box(x,8.121,z,.619,.156,3.78,beam)
      for(const s of signs)box(x+s*.138,8.036,z,.176,.042,3.661,0xffffff,light)
    }
  }

  function trolley(x,z,sign=1){
    const c=sign>0?red:rail
    box(x,.624,z,1.049,.921,.623,c,industrial,0,0,0,round)
    box(x,1.094,z,1.085,.055,.678,black,industrial)
    for(let i=0;i<6;i++){
      const y=.293+.132*i
      box(x,y,z-sign*.316,.939,.121,.026,c,industrial)
      box(x,y+.046,z-sign*.337,.913,.022,.031,chrome,industrial)
    }
    for(const a of signs)for(const b of signs){
      cylinder(x+.406*a,.096,z+.244*b,.192,.076,black,rubber,half)
      cylinder(x+.406*a,.096,z+.244*b,.078,.081,chrome,metal,half)
    }
    for(let i=0;i<4;i++)box(x+(rand()-.5)*.81,1.137,z+(rand()-.5)*.32,.236,.026,.031,steel,metal,rand()*3)
  }
  function rack(x,z,s){
    for(let j=0;j<2;j++)for(const a of signs)
      box(x+s*(j*.984-.492),1.955,z+2.36*a,.117,3.91,.123,rail,industrial)
    box(x+s*.503,1.85,z,.057,3.46,4.611,0x26323b,rough)
    for(const y of [.168,1.091,2.218,3.212,3.911]){
      box(x,y,z,1.079,.099,4.803,rail,industrial)
      box(x,y+.054,z,1.021,.031,4.551,wood,rough)
      if(y===1.091||y>3.9)continue
      for(let j=0;j<6;j++){
        const zz=z+(j-2.5)*.724,h=.347+rand()*.32
        box(x,y+.074+h*.5,zz,.832,h,.601,[0x967555,0x304353,0x53432f,0x282e31][rand()*4|0],rough)
        box(x-.424*s,y+.229,zz,.014,.116,.22,0xcacbc6,rough)
        box(x-.421*s,y+.067+h,zz,.027,.039,.614,0x151d22,rough)
      }
    }
    box(x-.298*s,2.113,z,.117,.092,2.941,0xffffff,warm)
    for(let q=0;q<15;q++){
      const zz=z+(q-7)*.247
      box(x+s*.422,1.614,zz,.081,.639,.109,0x18272b,rough)
      cylinder(x+s*.352,1.681,zz,.034,.382,q%2?steel:yellow,industrial)
      cylinder(x+s*.352,1.883,zz,.098,.067,chrome,industrial,0,half)
      box(x-s*rand()*.342,1.209,zz,.162,.126,.118,q%3?steel:red,industrial)
    }
  }
  function tires(x,z){
    for(let j=0;j<4;j++)box(x,.09,z+(j-1.5)*.284,1.154,.18,.229,wood,rough)
    for(let j=0;j<4;j++)box(x,.35+j*.32,z,1,1,1,black,rubber,0,0,0,tire)
    for(let j=0;j<3;j++){
      const a=x+.471*(j-1)
      box(a,.524,z+1.301,1,1,1,black,rubber,0,0,half,tire)
      for(let t=-1;t<=1;t++)cylinder(a+.074*t,.524,z+1.301,1.053,.017,0x0f1011,rubber,0,half)
    }
  }
  for(const s of signs){
    for(let j=-1;j<=1;j++){
      const z=10.4*j
      rack(s*16.481,z,s)
      tires(s*16.115,z+3.388)
      trolley(s*15.281,z-1.401,s)
      for(let i=-1;i<=1;i++){
        const zz=z-3.675+i*.642
        cylinder(s*16.31,.452,zz,.583,.904,i===0?red:rail,industrial)
        for(let k=0;k<4;k++)cylinder(s*16.31,.029+k*.288,zz,.602,.037,steel)
        cylinder(s*16.31,.934,zz+.182,.081,.024,chrome)
      }
    }
    spot(s*15.529,2.009,0,9.3,0xff983b,25.9)
    trolley(s*4.789,s*1.72,s)
    tires(s*6.267,s*4.379)
    // In-floor service drain with a slotted grating.
    box(s*3.042,.006,0,.291,.012,21.047,black,rough)
    for(let i=-77;i<=77;i++) box(s*3.042,.015,i*.135,.282,.013,.046,steel)
    for(let i=-1;i<=1;i+=2){
      const x=s*5.718,z=i*8.116
      cylinder(x,.414,z,.178,.828,yellow,industrial)
      for(let j=0;j<2;j++)cylinder(x,.204+j*.382,z,.182,.171,black)
      cylinder(x,.033,z,.376,.064,beam,industrial)
    }
  }
  for(const {g,m,transforms} of batches.values()){
    const mesh=new T.InstancedMesh(g,m,transforms.length)
    for(let i=0;i<transforms.length;i++){
      const [matrix,color]=transforms[i]
      mesh.setMatrixAt(i,matrix);mesh.setColorAt(i,color)
    }
    mesh.castShadow=m===industrial||m===rubber
    mesh.receiveShadow=true;scene.add(mesh)
  }
  // Diffuse spill from the workbench, windows, and warm service lights above the hood.
  spot(-4.81,4.423,-8.17,12,0xffc28a,45)
  spot(4.26,4.58,4.608,13,0x97cfff,39)
}

export function createShop(envTexture){
  const scene=new T.Scene(),camera=new T.PerspectiveCamera(43,16/9,.06,99)
  scene.background=new T.Color(0x263445)
  scene.environment=envTexture;scene.environmentIntensity=.43
  scene.fog=new T.FogExp2(0x46525b,.0089)
  const key=new T.DirectionalLight(0xffefd7,2.937)
  key.position.set(-6.017,11.38,-9.41)
  key.castShadow=true;key.shadow.mapSize.set(2048,2048)
  Object.assign(key.shadow.camera,{left:-14,right:14,top:15,bottom:-15,near:.1,far:41})
  key.shadow.camera.updateProjectionMatrix();key.shadow.bias=-.00013;key.shadow.normalBias=.012
  const rim=new T.DirectionalLight(0x9acaee,1.49)
  rim.position.set(6,5,8)
  scene.add(key,key.target,rim,new T.HemisphereLight(0xdce9fd,0x735e4e,1.9))
  fixtures(scene);floor(scene)
  const probe=new V()
  function place(rig,angle=0,elev=0,zoom=1,time=0){
    const {tractor,trailer}=rig
    if(tractor.parent!==scene)scene.add(tractor)
    if(trailer.parent!==scene)scene.add(trailer)
    tractor.visible=trailer.visible=true
    tractor.position.set(0,0,-7.16);trailer.position.set(0,0,-3.51)
    tractor.rotation.set(0,0,0);trailer.rotation.set(0,0,0)
    rig.update({time,night:.169,lights:true,brake:false,steer:0,crash:-1,impact:0},0)
    const phi=-.497+angle,radius=14.721
    camera.position.set(radius*sin(phi),max(.48,min(7.71,2.583-elev*8.68)),-radius*cos(phi))
    camera.lookAt(0,1.952,0);camera.updateMatrixWorld()
    // Fit the full assembly into the right-hand 64% by sliding the perspective frustum.
    let x0=1e3,x1=-1e3,y0=1e3,y1=-1e3
    for(const a of signs)for(const b of signs)for(const h of [0,4.33]){
      probe.set(1.47*a,h,8.802*b).applyMatrix4(camera.matrixWorldInverse)
      const x=-probe.x/(probe.z*camera.aspect),y=-probe.y/probe.z
      x0=min(x0,x);x1=max(x1,x);y0=min(y0,y);y1=max(y1,y)
    }
    const fit=max((x1-x0)/1.108,(y1-y0)/1.519),f=fit*zoom
    camera.fov=2*Math.atan(f)*180/pi;camera.updateProjectionMatrix()
    const midX=(x0+x1)*.5,midY=(y0+y1)*.5
    probe.set(0,1.827,cos(phi)>0?-7:7).applyMatrix4(camera.matrixWorldInverse)
    const detail=min(1,max(0,(1-zoom)*1.577))
    camera.projectionMatrix.elements[8]=(midX*(1-detail)-detail*probe.x/(probe.z*camera.aspect))/f-.365
    camera.projectionMatrix.elements[9]=(midY*(1-detail)-detail*probe.y/probe.z)/f+.052
    camera.projectionMatrixInverse.copy(camera.projectionMatrix).invert()
  }
  return {scene,camera,place}
}
