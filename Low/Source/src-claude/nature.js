// Рельеф, лес, трава, камни, горы у горизонта, вода и небо.
import { T, V, U, scene, renderer, std, tex, put, group, rep, SSR, FOG, pi, paint, mergeGeometries } from "./core.js";
import { syncPools } from "./pool.js";
import { X, Y, mix, cl, sm, ridge, fbm, noise, tunnel } from "./path.js";
const { sin, cos, min, max, floor, abs } = Math;
export const NOISE = `float h21(vec2 p){p=fract(p*vec2(123.34,456.21));p+=dot(p,p+45.32);return fract(p.x*p.y);} float vn(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h21(i),h21(i+vec2(1,0)),f.x),mix(h21(i+vec2(0,1)),h21(i+vec2(1,1)),f.x),f.y);} float fb(vec2 p){return .5*vn(p)+.25*vn(p*2.03+7.)+.125*vn(p*4.1+3.)+.0625*vn(p*8.3);}\n`;
// ---------- массив фактур земли
const layers = ["grass", "dry", "forest", "moss", "rock", "cliff", "gravel", "snow"], S = 1024;
const arr = k => { const t = new T.DataArrayTexture(new Uint8Array(S * S * 4 * layers.length), S, S, layers.length); t.wrapS = t.wrapT = T.RepeatWrapping; t.minFilter = T.LinearMipmapLinearFilter; t.magFilter = T.LinearFilter; t.generateMipmaps = true; t.anisotropy = 6; if (k == "d") t.colorSpace = T.SRGBColorSpace; return t; };
const aD = arr("d"), aN = arr("n");
export async function loadGround() {
  await Promise.all(layers.flatMap((n, i) => [["d", aD], ["n", aN]].map(async ([k, t]) => { const b = await createImageBitmap(await (await fetch(`a/${n}_${k}.jpg`)).blob()), c = new OffscreenCanvas(S, S).getContext("2d", { willReadFrequently: true }); c.drawImage(b, 0, 0); t.image.data.set(c.getImageData(0, 0, S, S).data, i * S * S * 4); })));
  aD.needsUpdate = aN.needsUpdate = true;
}
const earth = std(0xffffff, 1);
earth.userData.patch = s => {
  s.uniforms.aD = { value: aD }; s.uniforms.aN = { value: aN };
  s.vertexShader = "attribute vec4 mx; varying vec4 vMx; varying vec3 vW,vWN;\n" + s.vertexShader; rep(s, "vertexShader", "#include <begin_vertex>", "#include <begin_vertex>\nvMx=mx; vW=position; vWN=normal;");
  s.fragmentShader = "uniform mediump sampler2DArray aD,aN; uniform float uSnow,uWet; varying vec4 vMx; varying vec3 vW,vWN; vec3 gN; float gR;\n" + NOISE + `
  void lay(inout vec3 c,inout vec3 n,vec2 uv,float l,float w,vec2 g1,vec2 g2){ if(w<.004)return; c+=textureGrad(aD,vec3(uv,l),g1,g2).rgb*w; n+=textureGrad(aN,vec3(uv,l),g1,g2).rgb*w; }
  void both(inout vec3 c,inout vec3 n,vec2 p,float s,float l,float w,float far){ vec2 a=p/s,b=mat2(.8,.6,-.6,.8)*p/(s*5.3); vec2 a1=dFdx(a),a2=dFdy(a),b1=dFdx(b),b2=dFdy(b); lay(c,n,a,l,w*(1.-far*.85),a1,a2); lay(c,n,b,l,w*far*.85,b1,b2); n.b+=w*.15*far*.8; c+=c*0.; }\n` + s.fragmentShader;
  rep(s, "fragmentShader", "#include <map_fragment>", `
   vec3 P=vW, Ng=normalize(vWN); float dist=length(vFogP), far=smoothstep(14.,90.,dist); vec2 p=P.xz; float big=fb(p/38.), mid=vn(p/6.3), slope=1.-Ng.y;
   float rk=smoothstep(.27,.42,slope+(mid-.5)*.12+(big-.45)*.1); float sn=smoothstep(520.,700.,P.y+(big-.4)*300.-slope*260.); sn=max(sn,uSnow*smoothstep(.62,.35,slope+(mid-.5)*.2)*(.72+.28*mid));
   float gv=vMx.z*smoothstep(.2,.55,vMx.z+(mid-.5)*.5), fo=smoothstep(.25,.7,vMx.x+(mid-.5)*.4), dr=smoothstep(.25,.75,vMx.y+(big-.45)*1.1);
   vec3 c=vec3(0.),n=vec3(0.); float g=(1.-rk)*(1.-gv); both(c,n,p,2.6,0.,g*(1.-fo)*(1.-dr),far); both(c,n,p,2.6,1.,g*(1.-fo)*dr,far); both(c,n,p,3.1,2.,g*fo*(1.-mid*.5),far); both(c,n,p,3.3,3.,g*fo*mid*.5,far); both(c,n,p,1.7,6.,gv*(1.-rk),far);
   vec2 q=abs(Ng.x)>abs(Ng.z)?P.zy:P.xy; both(c,n,q,7.,4.,rk*.62,smoothstep(160.,1100.,dist)); both(c,n,q.yx,23.,5.,rk*.38,smoothstep(500.,2600.,dist));
   c*=mix(.72,1.22,big*1.15); c=mix(c,c*vec3(1.12,1.02,.72),dr*.35*(1.-rk)); float can=smoothstep(160.,520.,dist)*fo*(1.-rk*.8)*(1.-gv); float cn=vn(p/5.5)*.6+vn(p/13.)*.4; c=mix(c,mix(vec3(.02,.032,.013),vec3(.075,.105,.042),cn),can); n=mix(n,vec3(.5+(cn-.5)*.8,.5+(vn(p/5.5+31.)-.5)*.8,.9),can);
   c=mix(c,mix(vec3(.12,.085,.045),vec3(.24,.19,.07),vn(vec2(p.x/3.,p.y/90.))),vMx.w*(1.-rk)*.75);
   if(sn>.01){ vec3 cs=textureLod(aD,vec3(p/4.,7.),clamp(log2(dist*.4),0.,9.)).rgb*1.1+.1; c=mix(c,cs,sn); n=mix(n,textureLod(aN,vec3(p/4.,7.),clamp(log2(dist*.4),0.,9.)).rgb,sn*.8); }
   gR=clamp(n.b*1.1,.3,1.); vec2 m=(n.rg*2.-1.); vec3 T1=normalize(abs(Ng.y)>.05?vec3(Ng.y,-Ng.x,0.):cross(vec3(0.,1.,0.),Ng)); vec3 B1=cross(Ng,T1); gN=normalize(Ng+(rk>.5?.9:1.2)*(T1*m.x+B1*m.y)); float rf=smoothstep(.2,.45,slope)*smoothstep(70.,300.,dist)*(1.-sn*.6); if(rf>.01){ vec2 rp=abs(Ng.x)>abs(Ng.z)?P.zy:P.xy; rp+=9.*vec2(vn(rp/31.),vn(rp/27.+9.)); vec2 k=rp/vec2(34.,62.); float a1=fb(k),a2=fb(k+vec2(.07,0.)),a3=fb(k+vec2(0.,.05)),lg=fb(rp/vec2(58.,37.)+5.); vec3 ax=abs(Ng.x)>abs(Ng.z)?vec3(0.,0.,1.):vec3(1.,0.,0.); gN=normalize(gN-rf*(ax*(a2-a1)*9.+vec3(0.,1.,0.)*(a3-a1)*7.)); c*=mix(1.,mix(.5,1.45,smoothstep(.2,.7,a1)),rf); c=mix(c,mix(vec3(.03,.045,.018),vec3(.085,.11,.04),mid),rf*(1.-sn)*smoothstep(.5,.6,lg)*.75); }
   float dmp=uWet*(1.-sn); c*=1.-.42*dmp; gR=mix(gR,gR*.55,dmp*.8);
   diffuseColor.rgb=c;`);
  rep(s, "fragmentShader", "#include <roughnessmap_fragment>", "float roughnessFactor=gR;"); rep(s, "fragmentShader", "#include <normal_fragment_maps>", "normal=normalize((viewMatrix*vec4(gN,0.)).xyz);");
};
const curtainM = std(0xffffff, 1); curtainM.userData.patch = earth.userData.patch; curtainM.side = T.DoubleSide;
export const warmParts = () => { const g = new T.BufferGeometry(); g.setAttribute("position", new T.BufferAttribute(new Float32Array(9), 3)); g.computeVertexNormals(); g.setAttribute("mx", new T.BufferAttribute(new Float32Array(12), 4)); const m = new T.Mesh(g, curtainM); m.castShadow = m.receiveShadow = m.userData.own = true; return m; };
// ---------- деревья
const V3 = (x, y, z) => new V(x, y, z);
function cards(list) { // карта с поперечным изгибом: три столбца вершин, края опущены
  const p = [], n = [], u = [], c = [], ix = [];
  for (const { o, d, s, l, w, r, bend = 0, a0 = .5, a1 = 1, seg = 2, ctr, axis = 0, fold = 0 } of list) {
    const b = p.length / 3, nn = V3().crossVectors(s, d).normalize(); if (nn.y < 0) nn.negate(); const col = fold ? [-.5, 0, .5] : [-.5, .5], m = col.length;
    for (let i = 0; i <= seg; i++) {
      const f = i / seg, q = o.clone().addScaledVector(d, l * f).add(V3(0, -bend * l * f * f, 0)), ao = mix(a0, a1, f);
      for (const k of col) { const v = q.clone().addScaledVector(s, w * k).addScaledVector(nn, -abs(k) * 2 * fold * w * (.35 + .65 * f)); p.push(v.x, v.y, v.z); const N = v.clone().sub(ctr).normalize().multiplyScalar(.75).add(nn.clone().multiplyScalar(.6)).addScaledVector(s, k * fold * 2.4).add(V3(0, .3, 0)).normalize(); n.push(N.x, N.y, N.z); u.push(...(axis ? [mix(r[0], r[2], k + .5), mix(r[1], r[3], f)] : [mix(r[0], r[2], f), mix(r[1], r[3], k + .5)])); const e = ao * (k ? 1 : .9); c.push(e, e, e); }
      if (i) for (let k = 0; k < m - 1; k++) { const j = b + i * m + k; ix.push(j - m, j - m + 1, j, j - m + 1, j + 1, j); }
    }
  }
  const g = new T.BufferGeometry(); for (const [k, a, s] of [["position", p, 3], ["normal", n, 3], ["uv", u, 2], ["color", c, 3]]) g.setAttribute(k, new T.Float32BufferAttribute(a, s)); g.setIndex(ix); return g;
}
let sd = 5; const rnd = () => (sd = (sd * 16807) % 2147483647) / 2147483647, rr = (a, b) => a + (b - a) * rnd();
function limb(pts, r0, r1, seg = 7) {
  const n = pts.length * 2, cv = new T.CatmullRomCurve3(pts), g = new T.TubeGeometry(cv, n, 1, seg), p = g.attributes.position, q = V3(), v = V3();
  for (let i = 0; i <= n; i++) { cv.getPointAt(i / n, q); const r = mix(r0, r1, i / n); for (let j = 0; j <= seg; j++) { const k = i * (seg + 1) + j; v.fromBufferAttribute(p, k).sub(q).multiplyScalar(r).add(q); p.setXYZ(k, v.x, v.y, v.z); } }
  const uv = g.attributes.uv; for (let i = 0; i < uv.count; i++) uv.setXY(i, uv.getY(i) * 2, uv.getX(i) * cv.getLength() * .5); g.setAttribute("color", new T.Float32BufferAttribute(new Float32Array(p.count * 3).fill(.8), 3)); return g;
}
function fir(H, R0, top) {
  const L = [], ctr = V3(0, H * .35, 0); let y = H * top, i = 0;
  while (y < H * .985) {
    const f = (y - H * top) / (H * (1 - top)), len = R0 * (1 - f) ** .72 * rr(.8, 1.12) + .3, a = i * 2.39996 + rr(-.3, .3), pitch = mix(-.42, .75, f ** 1.3) + rr(-.1, .1), d = V3(cos(a) * cos(pitch), sin(pitch), sin(a) * cos(pitch)), s = V3().crossVectors(d, V3(0, 1, 0)).normalize().applyAxisAngle(d, rr(-.35, .35)), v = rnd() < .5 ? 0 : .5;
    L.push({ o: V3(0, y, 0), d, s, l: len, w: len * .54 + .16, r: [.02, v, .99, v + .5], bend: .2 * (1 - f), a0: .4, a1: mix(.95, 1.15, f), ctr, seg: 3, fold: .2 }); if (i % 2 && f < .9) { const q = d.clone().applyAxisAngle(V3(0, 1, 0), rr(-.2, .2)), s2 = V3().crossVectors(q, V3(0, 1, 0)).normalize().applyAxisAngle(q, rr(.9, 1.5) * (rnd() < .5 ? 1 : -1)); L.push({ o: V3(0, y, 0).addScaledVector(q, len * .18), d: q, s: s2, l: len * .74, w: len * .3, r: [.12, .5 - v, .99, 1 - v], bend: .22 * (1 - f), a0: .36, a1: .92, ctr, fold: .12 }); } y += H * mix(.0058, .0105, f); i++;
  }
  for (let k = 0; k < 3; k++) L.push({ o: V3(0, H * .93, 0), d: V3(0, 1, 0), s: V3(cos(k * 1.05), 0, sin(k * 1.05)), l: H * .085, w: H * .035, r: [.3, 0, .98, .5], a0: .8, a1: 1.1, ctr });
  return { leaf: cards(L), wood: limb([V3(0, -.6, 0), V3(.03, H * .4, .02), V3(0, H * .96, 0)], H * .0165, .015), h: H, r: R0 * 1.05, m: 0 };
}
function broad(H, R0, trunk, tile, dens = 1) {
  const L = [], blobs = [], ctr = V3(0, H * .56, 0), W = [limb([V3(0, -.6, 0), V3(rr(-.2, .2), H * trunk * .6, rr(-.2, .2)), V3(rr(-.5, .5), H * .72, rr(-.5, .5))], H * .024, .05)], nb = 10;
  for (let i = 0; i < nb; i++) { const a = i * 2.4 + rr(-.3, .3), f = (i + .5) / nb, y = H * mix(trunk + .08, .86, f), r = R0 * (.35 + .55 * sin(pi * min(1, f * .85 + .22))) * rr(.7, 1), c = V3(cos(a) * r, y, sin(a) * r); blobs.push([c, R0 * rr(.36, .52)]); W.push(limb([V3(0, y - H * .16, 0), c.clone().multiplyScalar(.5).setY(y - H * .06), c], H * .008, .02, 5)); }
  blobs.push([V3(0, H * .84, 0), R0 * .5], [V3(0, H * .6, 0), R0 * .55]);
  for (const [c, r] of blobs) for (let i = 0; i < 36 * dens; i++) { const d = V3(rr(-1, 1), rr(-.75, 1), rr(-1, 1)).normalize(), o = c.clone().addScaledVector(d, r * rr(.1, .72)), s = V3().crossVectors(d, V3(rr(-1, 1), rr(-.4, 1), rr(-1, 1))).normalize(), sz = r * rr(.5, .74), t = tile[floor(rnd() * tile.length)], u = t % 2 * .5, v = .5 - floor(t / 2) * .5; L.push({ o, d, s, l: sz, w: sz * .95, r: [u, v, u + .5, v + .5], axis: 1, a0: .5, a1: mix(.72, 1.12, cl((o.y - H * .3) / (H * .6))), ctr, seg: 2, fold: .22 }); }
  return { leaf: cards(L), wood: mergeGeometries(W), h: H, r: R0 * 1.2, m: 1 };
}
const wind = k => `
 vec3 ip=(modelMatrix*vec4(instanceMatrix[3].xyz,1.)).xyz; float idist=length(ip.xz-uCam.xz); float gust=sin(uT*.9+ip.x*.05+ip.z*.04)*.6+.4*sin(uT*2.3+ip.x*.3); transformed.xz+=vec2(.8,.5)*uWind*${k}*(gust+.35*sin(uT*3.1+position.y*2.+position.x*3.));`;
export const fir0 = tex("fir.webp"), leaf0 = tex("leaf.webp"), tuft0 = tex("tuft.webp"); for (const t of [fir0, leaf0, tuft0]) t.wrapS = t.wrapT = T.ClampToEdgeWrapping;
const NEAR = 62, SEEDS = "uniform float uT,uWind,uNear,uGrass; uniform vec3 uCam; varying float vFade; varying vec3 vTint;\n", TINT = "vTint=vec3(1.)+.3*vec3(fract(ip.x*.37)-.55,fract(ip.z*.53)-.5,fract(ip.x*.71)-.65);", IGN = "", nearFade = `(1.-smoothstep(uNear-12.,uNear,idist))`;
const backlight = k => `totalEmissiveRadiance+=diffuseColor.rgb*vec3(1.15,1.2,.6)*uSunCol*${k}*pow(max(dot(normalize(vFogP),uSun),0.),3.);`;
const foliage = (map, leaf, k) => {
  const m = std(0xffffff, .72, 0, { map, vertexColors: true, side: leaf ? T.DoubleSide : T.FrontSide, alphaTest: leaf ? .35 : 0, alphaToCoverage: !!leaf, envMapIntensity: 1.6 }); m.userData.key = k + leaf;
  m.userData.patch = s => {
    s.vertexShader = SEEDS + s.vertexShader; rep(s, "vertexShader", "#include <begin_vertex>", `#include <begin_vertex>\n${wind(k)} vFade=${nearFade}; ${TINT} if(vFade<=0.) transformed*=0.;`);
    s.fragmentShader = "float qlod(vec2 u){vec2 a=dFdx(u)*1448.,b=dFdy(u)*1448.;return .5*log2(max(dot(a,a),dot(b,b))+1e-6);}\nvarying float vFade; varying vec3 vTint; uniform vec3 uSunCol; uniform float uSnow;\n" + s.fragmentShader;
    if (leaf) {
      rep(s, "fragmentShader", "#include <map_fragment>", `vec4 tx=texture2D(map,vMapUv); tx.a*=1.+max(0.,qlod(vMapUv)-1.)*.12; diffuseColor*=tx; diffuseColor.rgb*=vTint; ${IGN}`);
      rep(s, "fragmentShader", "#include <normal_fragment_begin>", "vec3 normal=normalize(vNormal); vec3 nonPerturbedNormal=normal; diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.75,.78,.82),uSnow*(.13+.27*smoothstep(.35,1.,(vec4(normal,0.)*viewMatrix).y)));"); rep(s, "fragmentShader", "#include <emissivemap_fragment>", backlight(".075")); rep(s, "fragmentShader", "#include <alphatest_fragment>", "#include <alphatest_fragment>\ndiffuseColor.a*=vFade;");
    } else rep(s, "fragmentShader", "#include <map_fragment>", "#include <map_fragment>\nif(vFade<.5) discard; diffuseColor.rgb=mix(diffuseColor.rgb*1.35,vec3(.7,.73,.78),uSnow*.3);");
  }; return m;
};
const depthOf = (map, src, side = T.DoubleSide) => { const m = new T.MeshDepthMaterial({ depthPacking: T.RGBADepthPacking, map, alphaTest: map ? .4 : 0, side }); m.userData.key = src; m.userData.patch = s => { s.vertexShader = SEEDS + s.vertexShader; rep(s, "vertexShader", "#include <begin_vertex>", src); }; return m; };
export const kinds = []; const LEAFW = ".012*position.y*(.3+length(position.xz)*.4)";
const leafM = [fir0, leaf0].map(t => foliage(t, 1, LEAFW)), woodM = ["bark.jpg", "bark2.jpg"].map(t => foliage(tex(t), 0, ".004*position.y"));
const nearDepth = [fir0, leaf0].map(t => depthOf(t, `#include <begin_vertex>\n${wind(LEAFW)} if(idist>uNear-4.) transformed*=0.;`));
const woodDepth = depthOf(null, `#include <begin_vertex>\n vec3 ip=(modelMatrix*vec4(instanceMatrix[3].xyz,1.)).xyz; if(length(ip.xz-uCam.xz)>uNear-4.) transformed*=0.;`, T.FrontSide);
export function makeTrees() {
  kinds.push(fir(23, 4.9, .05), fir(27, 5.2, .12), fir(19, 4.7, .03), broad(15, 5.4, .16, [0, 2]), broad(18, 6.2, .24, [0, 2], 1.1), broad(16, 4.2, .2, [1, 3]), broad(2.6, 1.5, .02, [0, 2, 1], .55), broad(1.8, 1.25, .02, [1, 3, 2], .5));
  // импосторы: 8 видов × 8 ракурсов, цвет и нормаль из той же объёмной модели
  const Q = 2048, q = Q / 8, impD = new T.WebGLRenderTarget(Q, Q, { samples: 4, generateMipmaps: true, minFilter: T.LinearMipmapLinearFilter }), impN = impD.clone(); impD.texture.anisotropy = impN.texture.anisotropy = 4;
  const s = new T.Scene(), c = new T.OrthographicCamera(), vs = "attribute vec3 color;varying vec2 u;varying vec3 c,n;void main(){u=uv;c=color;n=normalMatrix*normal;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}";
  const mk = (map, o, leaf) => { const m = new T.ShaderMaterial({ uniforms: { m: { value: map } }, side: 2, vertexShader: vs, fragmentShader: `uniform sampler2D m;varying vec2 u;varying vec3 c,n;void main(){vec4 t=texture2D(m,u);${leaf ? "if(t.a<.3)discard;" : ""} gl_FragColor=vec4(${o ? "normalize(n)*.5+.5" : "sqrt(t.rgb*c)"},1.);}` }); m.onBeforeCompile = () => { }; return m; };
  for (const [rt, o] of [[impD, 0], [impN, 1]]) {
    renderer.setRenderTarget(rt); renderer.setClearColor(0, 0); renderer.clear();
    kinds.forEach((k, i) => {
      s.clear(); s.add(new T.Mesh(k.leaf, mk([fir0, leaf0][k.m], o, 1)), new T.Mesh(k.wood, mk(woodM[k.m].map, o, 0))); const w = k.w = max(k.r, k.h * .5); Object.assign(c, { left: -w, right: w, bottom: -w, top: w, near: -60, far: 60 }); c.updateProjectionMatrix();
      for (let j = 0; j < 8; j++) { const a = j * pi / 4; c.position.set(sin(a), k.h * .5, cos(a)); c.lookAt(0, k.h * .5, 0); rt.viewport.set(j * q, i * q, q, q); rt.scissor.set(j * q, i * q, q, q); rt.scissorTest = true; renderer.setRenderTarget(rt); renderer.render(s, c); }
    }); rt.viewport.set(0, 0, Q, Q); rt.scissorTest = false;
  }
  renderer.setRenderTarget(null); renderer.setClearColor(0, 1);
  const g = new T.PlaneGeometry(2, 2), body = sh => `#include <begin_vertex>
   vec3 ip=(modelMatrix*vec4(instanceMatrix[3].xyz,1.)).xyz; float idist=length(ip.xz-uCam.xz); float hs=length(instanceMatrix[0].xyz), vs=length(instanceMatrix[1].xyz); vec3 to=${sh ? "vec3(viewMatrix[0][2],viewMatrix[1][2],viewMatrix[2][2])" : "cameraPosition-ip"}; to.y=0.; to=normalize(to); vec3 rt=vec3(to.z,0.,-to.x);
   float yaw=atan(to.x,to.z)-atan(instanceMatrix[2].x,instanceMatrix[2].z); float fr=mod(floor(yaw/.7853982+.5),8.); vIU=vec2((position.x*.5+.5+fr)/8.,(position.y*.5+.5+uK.x)/8.); vR=rt; vTo=to;
   vec3 wp=vec3(0.,uK.z*vs,0.)+rt*position.x*uK.y*hs+vec3(0.,position.y*uK.y*vs,0.); wp.xz+=vec2(.8,.5)*uWind*.006*(uK.z+position.y*uK.y)*sin(uT*.9+ip.x*.05+ip.z*.04); vFade=smoothstep(uNear-12.,uNear,idist); if(${sh ? "idist<uNear-4." : "vFade<=0."}) wp*=0.; transformed=wp;`;
  const vary = "uniform vec3 uK; varying vec2 vIU; varying vec3 vR,vTo;\n", noInst = s => { s.vertexShader = s.vertexShader.replace("#include <project_vertex>", "vec4 mvPosition=viewMatrix*(modelMatrix*vec4(instanceMatrix[3].xyz+transformed,1.)); gl_Position=projectionMatrix*mvPosition;").replace("#include <worldpos_vertex>", "vec4 worldPosition=modelMatrix*vec4(instanceMatrix[3].xyz+transformed,1.);"); };
  kinds.forEach((k, i) => {
    k.imp = g; const uK = { value: new V(i, k.w, k.h * .5) }, m = k.mat = std(0xffffff, .8, 0, { alphaToCoverage: true, alphaTest: .3, envMapIntensity: 1.45 }); m.userData.key = "imp";
    m.userData.patch = s => {
      s.uniforms.uK = uK; s.uniforms.iD = { value: impD.texture }; s.uniforms.iN = { value: impN.texture }; s.vertexShader = SEEDS + vary + s.vertexShader; rep(s, "vertexShader", "#include <begin_vertex>", body(0) + TINT); noInst(s);
      s.fragmentShader = "float qlod(vec2 u){vec2 a=dFdx(u)*1448.,b=dFdy(u)*1448.;return .5*log2(max(dot(a,a),dot(b,b))+1e-6);}\nuniform sampler2D iD,iN; varying vec2 vIU; varying vec3 vR,vTo,vTint; varying float vFade; uniform float uSnow; uniform vec3 uSunCol;\n" + s.fragmentShader;
      rep(s, "fragmentShader", "#include <map_fragment>", `vec4 tx=texture2D(iD,vIU); vec3 al=tx.rgb/max(tx.a,.2); diffuseColor.rgb=al*al*vTint; diffuseColor.a=min(1.,tx.a*(1.+max(0.,qlod(vIU)*1.+1.)*.3)); ${IGN}`);
      rep(s, "fragmentShader", "#include <normal_fragment_begin>", "vec4 nt=texture2D(iN,vIU); vec3 nl=nt.rgb/max(nt.a,.2)*2.-1.; vec3 wn=normalize(vR*nl.x+vec3(0.,nl.y+.1,0.)+vTo*nl.z); vec3 normal=normalize((viewMatrix*vec4(wn,0.)).xyz); vec3 nonPerturbedNormal=normal; diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.75,.78,.82),uSnow*(.24+.14*smoothstep(.3,1.,wn.y)));"); rep(s, "fragmentShader", "#include <emissivemap_fragment>", backlight(".05")); rep(s, "fragmentShader", "#include <alphatest_fragment>", "#include <alphatest_fragment>\ndiffuseColor.a*=vFade;");
    };
    const d = k.dep = new T.MeshDepthMaterial({ depthPacking: T.RGBADepthPacking, side: 2 }); d.userData.key = "impd";
    d.userData.patch = s => { s.uniforms.uK = uK; s.uniforms.iD = { value: impD.texture }; s.vertexShader = SEEDS + vary + s.vertexShader; rep(s, "vertexShader", "#include <begin_vertex>", body(1)); noInst(s); s.fragmentShader = "uniform sampler2D iD; varying vec2 vIU;\n" + s.fragmentShader; rep(s, "fragmentShader", "#include <map_fragment>", "if(texture2D(iD,vIU).a<.45) discard;"); };
  });
}
// ---------- трава
const tuftG = (() => { const g = []; for (let i = 0; i < 3; i++) { const p = new T.PlaneGeometry(1.25, .62, 1, 2); p.translate(0, .3, 0); p.rotateY(i * 1.05); const n = p.attributes.normal; for (let j = 0; j < n.count; j++) n.setXYZ(j, p.attributes.position.getX(j) * .25, 1, p.attributes.position.getZ(j) * .25); g.push(p); } return mergeGeometries(g); })();
const tuftM = std(0xffffff, .85, 0, { map: tuft0, side: 2, alphaTest: .3, alphaToCoverage: true, envMapIntensity: .9 });
tuftM.userData.patch = s => {
  s.vertexShader = SEEDS + "varying float vH;\n" + s.vertexShader; rep(s, "vertexShader", "#include <uv_vertex>", "#include <uv_vertex>\nmat4 gim=instanceMatrix; gim[0][3]=0.;");
  rep(s, "vertexShader", "#include <begin_vertex>", `#include <begin_vertex>
  vec3 ip=(modelMatrix*vec4(instanceMatrix[3].xyz,1.)).xyz; float idist=length(ip.xz-uCam.xz); float k=1.-smoothstep(55.*uGrass,115.*uGrass,idist+20.*fract(ip.x*3.7)); transformed*=k; vH=uv.y; transformed.xz+=vec2(.8,.5)*uWind*uv.y*uv.y*.1*(sin(uT*1.7+ip.x*.35+ip.z*.2)+.5*sin(uT*4.3+ip.x)); vFade=1.; vTint=vec3(1.)+.35*vec3(fract(ip.x*.37)-.5,fract(ip.z*.53)-.5,fract(ip.x*.71)-.6);
  float id=instanceMatrix[0][3]; vMapUv=vec2((uv.x+mod(id,2.))*.5,1.-(floor(id*.5)+1.-uv.y)*.25);`);
  rep(s, "vertexShader", "#include <project_vertex>", "vec4 mvPosition=modelViewMatrix*gim*vec4(transformed,1.); gl_Position=projectionMatrix*mvPosition;"); rep(s, "vertexShader", "#include <worldpos_vertex>", "vec4 worldPosition=modelMatrix*gim*vec4(transformed,1.);");
  s.fragmentShader = "float qlod(vec2 u){vec2 a=dFdx(u)*1448.,b=dFdy(u)*1448.;return .5*log2(max(dot(a,a),dot(b,b))+1e-6);}\nvarying float vH; varying vec3 vTint; uniform float uSnow;\n" + s.fragmentShader; rep(s, "fragmentShader", "#include <map_fragment>", "vec4 tx=texture2D(map,vMapUv); tx.a*=1.+max(0.,qlod(vMapUv))*.35; diffuseColor*=tx; diffuseColor.rgb*=vTint*mix(.42,1.15,vH); diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.8),uSnow*vH*.8);"); rep(s, "fragmentShader", "#include <normal_fragment_begin>", "vec3 normal=normalize(vNormal); vec3 nonPerturbedNormal=normal;");
};
// ---------- камни
const rockG = [], rockM = [];
export async function loadRocks() {
  const J = await (await fetch("a/rocks.json")).json();
  for (const [n, { t, nv, ni }] of Object.entries(J)) {
    const b = await (await fetch("a/" + n + ".bin")).arrayBuffer(), g = new T.BufferGeometry(); let o = 0; for (const [k, z] of [["position", 3], ["normal", 3], ["uv", 2]]) { g.setAttribute(k, new T.BufferAttribute(new Float32Array(b, o, nv * z), z)); o += nv * z * 4; } g.setIndex(new T.BufferAttribute(new Uint32Array(b, o, ni), 1)); g.computeBoundingBox(); const q = g.boundingBox.getCenter(V3()); g.translate(-q.x, -g.boundingBox.min.y, -q.z); rockG.push(g); const map = tex(t + "_diff.jpg"), nm = tex(t + "_nor_gl.jpg", false); map.flipY = nm.flipY = false;
    const s = std(rockG.length < 3 ? 0xb9babb : 0xc8c8c4, 1, 0, { map, normalMap: nm }); s.map.anisotropy = 8; rockM.push(s); if (rockG.length > 2) s.color.setRGB(2.3, 2.1, 2);
    s.userData.patch = s => {
      s.fragmentShader = "uniform float uWet,uSnow; varying vec3 vRN;\n" + s.fragmentShader; s.vertexShader = "varying vec3 vRN;\n" + s.vertexShader; rep(s, "vertexShader", "#include <beginnormal_vertex>", "#include <beginnormal_vertex>\n#ifdef USE_INSTANCING\nvRN=normalize(mat3(instanceMatrix)*normal);\n#else\nvRN=normal;\n#endif");
      rep(s, "fragmentShader", "#include <map_fragment>", "#include <map_fragment>\nfloat gy=dot(diffuseColor.rgb,vec3(.33)); diffuseColor.rgb=mix(vec3(gy),diffuseColor.rgb,.45)*(1.-.5*uWet); diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.8,.82,.85),uSnow*smoothstep(.35,.75,vRN.y));"); rep(s, "fragmentShader", "#include <roughnessmap_fragment>", "#include <roughnessmap_fragment>\nroughnessFactor=mix(roughnessFactor,.32,uWet*.8);");
    };
  }
}
export { rockG, rockM };
// ---------- подгрузка участков
const worker = new Worker("worker.js"), waiting = new Set(), queue = []; export const chunks = new Map();
worker.onmessage = e => { waiting.delete(e.data.id); queue.push(e.data); };
const inst = (p, g, m, a, o) => { if (a.length) p.userData.inst.push({ g, m, a, cast: o.cast ?? true, dep: o.dep, lim: o.near == 3 ? 420 : 0, grass: o.near == 2 }); };
function create(d, builder) {
  const p = group(scene), g = new T.BufferGeometry(); p.userData.inst = []; p.userData.pool = !d.far; for (const [k, a, n] of [["position", d.pos, 3], ["normal", d.nor, 3], ["mx", d.mx, 4]]) g.setAttribute(k, new T.BufferAttribute(a, n)); g.setIndex(new T.BufferAttribute(d.ix, 1)); g.computeBoundingSphere();
  const m = put(p, new T.Mesh(g, earth)), sphere = g.boundingSphere; m.receiveShadow = true; m.castShadow = !d.far; m.userData.own = true;
  if (d.curtain) { const c = new T.BufferGeometry(); c.setAttribute("position", new T.BufferAttribute(d.curtain, 3)); c.computeVertexNormals(); c.setAttribute("mx", new T.BufferAttribute(new Float32Array(d.curtain.length / 3 * 4), 4)); const q = put(p, new T.Mesh(c, curtainM)); q.receiveShadow = q.castShadow = true; q.userData.own = true; }
  d.trees.forEach((a, i) => { const k = kinds[i]; inst(p, k.imp, k.mat, a, { sphere, dep: k.dep, cast: !d.far }); }); p.userData.trees = d.far ? null : d.trees;
  if (!d.far) { inst(p, tuftG, tuftM, d.grass, { sphere, near: 2, cast: false }); d.rocks.forEach((a, i) => inst(p, rockG[i], rockM[i], a, { near: 3 })); builder(p, d.t0); }
  Object.assign(p.userData, { t0: d.t0, len: d.len, far: d.far }); chunks.set(d.id, p);
}
export function stream(s, dispose, builder, all) {
  const c = floor(s / 128) * 128, want = new Set(), a0 = c - 256, a1 = c + 896;
  const ask = (t0, len, step, far) => { const id = (far ? "f" : "n") + t0; want.add(id); if (!chunks.has(id) && !waiting.has(id) && !queue.some(q => q.id == id)) { waiting.add(id); worker.postMessage({ id, t0, len, step, far }); } };
  for (const t of [0, 128, 256, -128, 384, 512, 640, -256, 768]) ask(c + t, 128, 4, false);
  for (let t = floor(a1 / 512) * 512; t < c + 4600; t += 512) ask(t, 512, 16, true); for (let t = floor((a0 - 1) / 512) * 512, n = 0; n < 3; n++, t -= 512) ask(t, 512, 16, true);
  for (const [id, p] of chunks) if (!want.has(id)) { dispose(p); chunks.delete(id); }
  for (let i = queue.length; i--;) if (!want.has(queue[i].id)) queue.splice(i, 1);
  if (queue.length) { create(queue.shift(), builder); while (all && queue.length) create(queue.shift(), builder); }
  for (const p of chunks.values()) {
    const u = p.userData, a = u.far ? 0 : max(0, u.t0 - s, s - u.t0 - u.len); for (const o of p.children) if (o.userData.near) o.visible = a < [0, 92, 118 * U.uGrass.value, 420, 300, 105][o.userData.near]; if (!u.far) for (const o of p.children) if (o.userData.cs) o.castShadow = a < 230;
    if (u.far) { const g = p.children[0].geometry, per = g.index.count / 32; if (u.t0 >= a1 || u.t0 + 512 <= a0) g.setDrawRange(0, Infinity); else if (u.t0 + 512 > a1) g.setDrawRange((a1 - u.t0) / 16 * per, Infinity); else g.setDrawRange(0, max(0, a0 - u.t0) / 16 * per); }
  }
  syncPools(chunks, s, U.uGrass.value, all);
  return waiting.size + queue.length;
}
const nearSet = []; let nx = 1e9, nz = 0, nn = 0;
/** Объёмные деревья собираются только вокруг камеры, дальше их сменяют импосторы. */
export function nearTrees(p) {
  if (!nearSet.length) kinds.forEach(k => { const mk = (g, m, d) => { const o = new T.InstancedMesh(g, m, 900); o.count = 0; o.frustumCulled = false; o.castShadow = o.receiveShadow = true; o.customDepthMaterial = d; scene.add(o); return o; }; const a = mk(k.leaf, leafM[k.m], nearDepth[k.m]), b = mk(k.wood, woodM[k.m], woodDepth); b.instanceMatrix = a.instanceMatrix; nearSet.push([a, b]); });
  if (Math.hypot(p.x - nx, p.z - nz) < 3 && nn == chunks.size) return; nx = p.x; nz = p.z; nn = chunks.size; const NR = U.uNear.value + 4, R2 = NR ** 2;
  nearSet.forEach(([a, b], i) => { let n = 0; for (const c of chunks.values()) { const t = c.userData.trees?.[i]; if (!t || abs(-p.z - c.userData.t0 - 64) > 64 + NR) continue; for (let j = 0; j < t.length && n < 900; j += 16) if ((t[j + 12] - p.x) ** 2 + (t[j + 14] - p.z) ** 2 < R2) a.instanceMatrix.array.set(t.subarray(j, j + 16), n++ * 16); } a.count = b.count = n; a.instanceMatrix.needsUpdate = true; });
}
// ---------- горы у горизонта
export const ringU = { uAmp: { value: new T.Vector2(1, 1) } };
export const ring = (() => {
  const n = 420, m = 46, p = [], ix = [], A = [], Bb = [];
  const h = (x, z, lo) => { const r = Math.hypot(x, z) / 1000, e = sm(3.2, 7.5, r) * (1 - .55 * sm(9.5, 14.5, r)); return lo ? e * (60 + 300 * max(0, fbm(x / 2600, z / 2600, 5) + .35)) : e * (250 + 2350 * ridge(x / 3300 + 3, z / 3300 + 8, 8) ** 1.25 * (.75 + .5 * noise(x / 5200, z / 5200))); };
  for (let j = 0; j <= m; j++) for (let i = 0; i <= n; i++) { const r = 2700 * Math.pow(14500 / 2700, j / m), a = i / n * 2 * pi, x = r * cos(a), z = r * sin(a); p.push(x, 0, z); A.push(h(x, z, 0)); Bb.push(h(x, z, 1)); if (i && j) { const k = j * (n + 1) + i; ix.push(k - n - 2, k - 1, k - n - 1, k - 1, k, k - n - 1); } }
  const g = new T.BufferGeometry(); g.setAttribute("position", new T.Float32BufferAttribute(p, 3)); g.setAttribute("ha", new T.Float32BufferAttribute(A, 1)); g.setAttribute("hb", new T.Float32BufferAttribute(Bb, 1)); g.setIndex(ix);
  const nrm = H => { const v = p.slice(); H.forEach((y, i) => v[i * 3 + 1] = y); const t = new T.BufferGeometry(); t.setAttribute("position", new T.Float32BufferAttribute(v, 3)); t.setIndex(ix); t.computeVertexNormals(); const q = t.attributes.normal; for (let i = 0; i < q.count; i++) if (q.getY(i) < 0) q.setXYZ(i, -q.getX(i), -q.getY(i), -q.getZ(i)); return q; }; g.setAttribute("normal", nrm(A)); g.setAttribute("nb", nrm(Bb));
  const mt = std(0xffffff, 1, 0, { side: 2 }); mt.userData.patch = s => {
    Object.assign(s.uniforms, ringU); s.uniforms.aD = { value: aD }; s.vertexShader = "attribute float ha,hb; attribute vec3 nb; uniform vec2 uAmp; varying vec3 vW,vWN;\n" + s.vertexShader; rep(s, "vertexShader", "#include <beginnormal_vertex>", "vec3 objectNormal=normalize(mix(nb,normal,uAmp.x)*vec3(1.,1./max(.2,uAmp.y),1.)); vWN=objectNormal;"); rep(s, "vertexShader", "#include <begin_vertex>", "vec3 transformed=position; transformed.y=mix(hb,ha,uAmp.x)*uAmp.y; vW=transformed;");
    s.fragmentShader = "uniform mediump sampler2DArray aD; uniform float uSnow; varying vec3 vW,vWN;\n" + NOISE + s.fragmentShader; rep(s, "fragmentShader", "#include <map_fragment>", `
   vec3 N=normalize(vWN); float sl=1.-N.y, b=fb(vW.xz/420.), b2=fb(vW.xz/90.); vec3 rock=texture(aD,vec3((abs(N.x)>abs(N.z)?vW.zy:vW.xy)/520.,5.)).rgb*1.1; rock=mix(rock,texture(aD,vec3(vW.xz/900.,4.)).rgb,.4);
   vec3 wood=mix(vec3(.013,.022,.011),vec3(.045,.065,.03),b2*1.3), mead=vec3(.1,.13,.045); vec3 c=mix(wood,mead,smoothstep(.52,.62,b)*(1.-smoothstep(.2,.45,sl))*.8); float tl=smoothstep(900.,1250.,vW.y+(b-.45)*900.); c=mix(c,rock,max(tl,smoothstep(.42,.62,sl+(b2-.45)*.3)*smoothstep(300.,800.,vW.y)));
   float sn=smoothstep(1050.,1550.,vW.y+(b-.45)*900.-sl*900.+(b2-.45)*500.); sn=max(sn,uSnow*smoothstep(.6,.3,sl)); c=mix(c,vec3(.82,.85,.9),sn); diffuseColor.rgb=c;`); rep(s, "fragmentShader", "#include <normal_fragment_begin>", "vec3 normal=normalize((viewMatrix*vec4(normalize(vWN),0.)).xyz); vec3 nonPerturbedNormal=normal;");
  };
  const o = new T.Mesh(g, mt); o.frustumCulled = false; scene.add(o); return o;
})();
// ---------- вода
export const water = (() => {
  const g = new T.PlaneGeometry(9000, 9000, 60, 60); g.rotateX(-pi / 2); const m = std(0x0c1c20, .07); m.userData.patch = s => {
    s.vertexShader = "varying vec3 vW;\n" + s.vertexShader; rep(s, "vertexShader", "#include <begin_vertex>", "#include <begin_vertex>\nvW=(modelMatrix*vec4(position,1.)).xyz;"); s.fragmentShader = "varying vec3 vW; uniform float uT,uRain,uWind; uniform vec3 uCam;\n" + SSR + NOISE + s.fragmentShader;
    rep(s, "fragmentShader", "#include <roughnessmap_fragment>", "float roughnessFactor=.06+.12*smoothstep(40.,700.,length(vFogP));");
    rep(s, "fragmentShader", "#include <normal_fragment_maps>", `float wd=length(vFogP); vec2 wp=vW.xz; vec2 gr=vec2(0.); for(int i=0;i<4;i++){ float f=float(i); float sc=mix(.045,1.9,f/3.); vec2 q=wp*sc*vec2(1.,1.4)+uT*vec2(.35+.3*f,.5-.2*f); float e=.35; float w=.55*exp(-wd*sc*.011); float a=vn(q); gr+=vec2(vn(q+vec2(e,0.))-a,vn(q+vec2(0.,e))-a)*w; } gr+=uRain*.25*(vec2(vn(wp*9.+uT*7.),vn(wp*9.-uT*6.+40.))-.5)*exp(-wd*.09);
     vec2 tc=normalize(uCam.xz-wp+.001); float gs=vn(wp*vec2(.006,.017)+uT*.02)*.6+vn(wp*vec2(.023,.05)-uT*.03)*.4; vec3 wn=normalize(vec3(-gr.x*.55,1.,-gr.y*.55)+vec3(tc.x,0.,tc.y)*smoothstep(12.,220.,wd)*(.05+.26*smoothstep(.25,.75,gs))); normal=normalize((viewMatrix*vec4(wn,0.)).xyz);`);
    rep(s, "fragmentShader", "#include <lights_fragment_maps>", "#include <lights_fragment_maps>\n{ vec3 sn=normalize(mix((viewMatrix*vec4(0.,1.,0.,0.)).xyz,normal,.35)); vec4 r=ssr(-vViewPosition,sn,.5,.02); radiance=mix(radiance,r.rgb,r.a*.9); }");
  };
  const o = new T.Mesh(g, m); o.layers.set(3); o.receiveShadow = true; o.frustumCulled = false; scene.add(o); return o;
})();
// ---------- небо
const skyT = {}; export let info; export async function loadSky() { info = await (await fetch("a/sky.json")).json(); for (const n in info) { const t = tex("sky_" + n + ".jpg", false); t.wrapT = T.ClampToEdgeWrapping; t.generateMipmaps = false; t.minFilter = T.LinearFilter; skyT[n] = t; } }
export const skyU = { a: { value: null }, b: { value: null }, f: { value: 0 }, ra: { value: 0 }, rb: { value: 0 }, dim: { value: 1 }, night: { value: 0 }, tint: { value: V3(1, 1, 1) }, gnd: { value: V3(.12, .13, .09) }, fogK: { value: 0 }, haze: { value: 0 }, star: { value: 1 } };
const skyF = `uniform sampler2D a,b; uniform float star,f,ra,rb,dim,night,fogK,uT,haze; uniform vec3 tint,gnd; varying vec3 vD; ${NOISE} ${FOG}
 vec3 S(sampler2D t,vec3 d,float r){ vec2 u=vec2(fract(atan(d.x,-d.z)/6.2831853+r),1.-acos(clamp(d.y,-1.,1.))/3.14159265/.54); u.y=max(u.y,.002); vec3 c=pow(textureLod(t,u,0.).rgb,vec3(2.2)); return c/max(vec3(1.)-c,vec3(.012)); }
 void main(){ vec3 d=normalize(vD); vec3 q=normalize(vec3(d.x,max(d.y,.012),d.z)); vec3 c=S(a,q,ra); if(f>0.) c=mix(c,S(b,q,rb),f); c*=dim*tint;
  if(night>.01){ vec3 n=mix(vec3(.022,.030,.048),vec3(.006,.010,.022),smoothstep(0.,.6,q.y)); vec2 su=vec2(atan(q.x,q.z)*220.,q.y*260.); float st=h21(floor(su)); st=star*step(.9955,st)*smoothstep(.5,.0,length(fract(su)-.5)); float l=dot(c,vec3(.33)); c=mix(c,n*(.6+l*.7)+st*vec3(.25,.27,.33)*smoothstep(1.3,.4,l),night); }
  #ifdef ENV
  c=min(c,vec3(9.)); c=mix(c,gnd,smoothstep(.02,-.06,d.y));
  #else
  c=mix(c,uFogCol+uFogSun*(pow(max(dot(d,uSun),0.),5.)*.35+pow(max(dot(d,uSun),0.),40.)*.5),clamp(exp(-max(d.y,0.)*mix(26.,2.2,fogK))*mix(.75,1.,fogK)+haze,0.,1.));
  #endif
  gl_FragColor=vec4(c,1.); }`, skyV = "varying vec3 vD;void main(){vD=position;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}";
const dome = (defines, sz) => { const m = new T.ShaderMaterial({ uniforms: { ...skyU, uFog: U.uFog, uFogCol: U.uFogCol, uFogSun: U.uFogSun, uSun: U.uSun, uT: U.uT }, defines, vertexShader: skyV, fragmentShader: skyF, side: 2, depthWrite: false }); m.onBeforeCompile = () => { }; const o = new T.Mesh(new T.SphereGeometry(sz, 32, 24), m); o.frustumCulled = false; return o; };
export const sky = dome({}, 15000); sky.renderOrder = 5; scene.add(sky); const envS = new T.Scene(); envS.add(dome({ ENV: 1 }, 50)); const pm = new T.PMREMGenerator(renderer); let envRT;
export const pending = () => waiting.size + queue.length;
export function rebuildEnv() { const o = envRT; envRT = pm.fromScene(envS, 0, .1, 100); scene.environment = envRT.texture; o?.dispose(); return envRT.texture; }
export function setSky(n) { skyU.b.value = skyU.a.value || skyT[n]; skyU.rb.value = skyU.ra.value; skyU.a.value = skyT[n]; skyU.f.value = skyU.b.value != skyU.a.value ? 1 : 0; }
// ---------- клочья тумана на склонах
export const puffT = paint(256, 256, c => { const d = c.createImageData(256, 256); for (let i = 0; i < 65536; i++) { const x = i % 256 / 128 - 1, y = floor(i / 256) / 128 - 1, r = 1 - Math.hypot(x, y * 1.15), n = fbm(x * 2.2 + 4, y * 3.2 + 9, 5) + .5; d.data.set([255, 255, 255, 255 * cl(r * 1.3) ** 1.4 * cl(n * 1.35 - .1)], i * 4); } c.putImageData(d, 0, 0); });
export const puffs = group(scene); const puffM = new T.SpriteMaterial({ map: puffT, transparent: true, depthWrite: false, opacity: .5, fog: false });
for (let i = 0; i < 46; i++) { const o = new T.Sprite(puffM); o.layers.set(4); o.userData = { u: (i * 211) % 3400, d: (i % 2 ? 1 : -1) * (190 + (i * 137) % 640), h: 70 + (i * 53) % 170, w: 220 + (i * 71) % 260 }; puffs.add(o); }
export function movePuffs(s, time, amount, color) { puffs.visible = amount > .02 && !tunnel(s); if (!puffs.visible) return; puffM.opacity = amount; puffM.color.copy(color); for (const o of puffs.children) { const u = o.userData, t = s - 200 + ((u.u - s % 3400) + 6800) % 3400; o.position.set(X(t) + u.d + sin(time * .01 + u.u) * 30, Y(min(t, 30000)) + u.h + sin(u.u) * 25, -t); o.scale.set(u.w * 1.7, u.w * .52, 1); } }
