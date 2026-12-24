import * as T from "three";
import { RoundedBoxGeometry } from "three/addons/geometries/RoundedBoxGeometry.js";
import { mergeGeometries } from "three/addons/utils/BufferGeometryUtils.js";
export { T, mergeGeometries, RoundedBoxGeometry };
export const V = T.Vector3, pi = Math.PI, sides = [-1, 1];
export const col = c => new T.Color(c);
// ---------- общие параметры шейдеров
export const U = {
  uT: { value: 0 }, uWind: { value: 1 }, uFog: { value: new T.Vector4(.0004, .004, 0, 0) }, uFogCol: { value: col(0xc5d2dd) }, uFogSun: { value: col(0xffffff) },
  uSun: { value: new V(0, 1, 0) }, uSunCol: { value: col(0xffffff) }, uCam: { value: new V() }, uWet: { value: 0 }, uSnow: { value: 0 }, uRain: { value: 0 }, uNight: { value: 0 },
  uCol: { value: null }, uDep: { value: null }, uProj: { value: new T.Matrix4() }, uNF: { value: new T.Vector2(.3, 16000) }, uSSR: { value: 0 }, uIn: { value: 0 }, uRes: { value: new T.Vector2(1, 1) }, uCrack: { value: null }, uNear: { value: 62 }, uGrass: { value: 1 },
};
const C = T.ShaderChunk;
C.fog_pars_vertex = `#ifdef USE_FOG\nvarying vec3 vFogP;\n#endif`;
C.fog_vertex = `#ifdef USE_FOG\nvFogP = mvPosition.xyz * mat3(viewMatrix);\n#endif`;
export const FOG = `uniform vec4 uFog; uniform vec3 uFogCol,uFogSun,uSun;
vec3 applyFog(vec3 c, vec3 P){ float d=length(P); vec3 r=P/max(d,1e-3); float k=uFog.y; float ry=abs(r.y)<1e-3?1e-3:r.y;
 float ho=exp(-max(cameraPosition.y-uFog.z,0.)*k); float od=uFog.x*(ho*(1.-exp(-clamp(ry*d*k,-30.,60.)))/(ry*k)+d*uFog.w);
 float f=1.-exp(-max(od,0.)); float s=max(dot(r,uSun),0.); return mix(c, uFogCol+uFogSun*(pow(s,5.)*.35+pow(s,40.)*.5), f);} `;
C.fog_pars_fragment = `#ifdef USE_FOG\nvarying vec3 vFogP;\n${FOG}\n#endif`;
C.fog_fragment = `#ifdef USE_FOG\ngl_FragColor.rgb=applyFog(gl_FragColor.rgb,vFogP);\n#endif`;
// каскадные тени: первый каскад, накрывающий точку, выигрывает
const LB = C.lights_fragment_begin, i0 = LB.indexOf("#if ( NUM_DIR_LIGHTS > 0 ) && defined( RE_Direct )"), i1 = LB.indexOf("#if ( NUM_RECT_AREA_LIGHTS > 0 )");
C.lights_fragment_begin = LB.slice(0, i0) + `
#if ( NUM_DIR_LIGHTS > 0 ) && defined( RE_Direct )
 getDirectionalLightInfo( directionalLights[0], directLight );
 #if defined( USE_SHADOWMAP ) && NUM_DIR_LIGHT_SHADOWS > 2
 if(receiveShadow){ float sh=1.; vec3 q0=vDirectionalShadowCoord[0].xyz,q1=vDirectionalShadowCoord[1].xyz,q2=vDirectionalShadowCoord[2].xyz;
  #define EDGE(q) max(max(abs(q.x-.5),abs(q.y-.5)),q.z-.5)
  float e0=EDGE(q0),e1=EDGE(q1),e2=EDGE(q2);
  #define SH(i) getShadow(directionalShadowMap[i],directionalLightShadows[i].shadowMapSize,1.,directionalLightShadows[i].shadowBias,directionalLightShadows[i].shadowRadius,vDirectionalShadowCoord[i])
  if(e0<.49){ sh=SH(0); if(e0>.44) sh=mix(sh,SH(1),(e0-.44)*20.); }
  else if(e1<.49){ sh=SH(1); if(e1>.44) sh=mix(sh,SH(2),(e1-.44)*20.); }
  else if(e2<.49) sh=mix(SH(2),1.,smoothstep(.4,.49,e2));
  directLight.color*=sh; }
 #endif
 RE_Direct( directLight, geometryPosition, geometryNormal, geometryViewDir, geometryClearcoatNormal, material, reflectedLight );
#endif
` + LB.slice(i1);
export const SSR = `uniform sampler2D uCol,uDep; uniform mat4 uProj; uniform vec2 uNF,uRes; uniform float uSSR;
float linZ(vec2 u){ float z=texture2D(uDep,u).r*2.-1.; return 2.*uNF.x*uNF.y/(uNF.y+uNF.x-z*(uNF.y-uNF.x)); }
vec4 ssr(vec3 vp, vec3 n, float jit, float blur){ if(uSSR<.5) return vec4(0.); vec3 r=reflect(normalize(vp),n); if(r.z>.35) return vec4(0.); float t=.12*(1.+.25*jit),pt=0.; 
 for(int i=0;i<30;i++){ vec3 p=vp+r*t; if(p.z>-uNF.x) break; vec4 q=uProj*vec4(p,1.); vec2 u=q.xy/q.w*.5+.5; if(u.x<0.||u.x>1.||u.y<0.||u.y>1.) break;
  float z=linZ(u), dz=-p.z-z; if(dz>0.&&dz<.5+(t-pt)*1.5&&z<uNF.y*.9){ float a=pt,b=t; for(int j=0;j<5;j++){ float m=(a+b)*.5; vec3 p2=vp+r*m; vec4 q2=uProj*vec4(p2,1.); vec2 u2=q2.xy/q2.w*.5+.5; if(-p2.z>linZ(u2)) b=m; else a=m; u=u2; }
   vec2 e=smoothstep(vec2(0.),vec2(.09),u)*smoothstep(vec2(0.),vec2(.09),1.-u); vec2 o=vec2(1.,2.5)*blur*b/max(-vp.z+b,1.); 
   vec3 c=texture2D(uCol,u).rgb*.34+texture2D(uCol,u+o*vec2(1.,1.)).rgb*.165+texture2D(uCol,u-o).rgb*.165+texture2D(uCol,u+o*vec2(-1.,1.)).rgb*.165+texture2D(uCol,u+o*vec2(1.,-1.)).rgb*.165; return vec4(min(c,vec3(12.)),e.x*e.y*smoothstep(.35,.1,r.z)); }
  pt=t; t*=1.27; }
 return vec4(0.); }`;
T.Material.prototype.onBeforeCompile = function (s) { Object.assign(s.uniforms, U); this.userData.patch?.(s); if (this.normalMap && this.normalMap.userData.packed) unpack(s); };
T.Material.prototype.customProgramCacheKey = function () { return (this.userData.patch ? this.userData.patch.toString() + (this.userData.key || "") : "") + (this.normalMap?.userData.packed ? "p" : ""); };
function unpack(s) {
  s.fragmentShader = s.fragmentShader.replace("#include <normal_fragment_maps>", C.normal_fragment_maps.replace("vec3 mapN = texture2D( normalMap, vNormalMapUv ).xyz * 2.0 - 1.0;", "vec3 mapN; mapN.xy = texture2D( normalMap, vNormalMapUv ).xy * 2.0 - 1.0; mapN.z = sqrt(max(.05,1.-dot(mapN.xy,mapN.xy)));"))
    .replace("#include <roughnessmap_fragment>", "float roughnessFactor = roughness;\n#ifdef USE_NORMALMAP\nroughnessFactor = clamp(roughness*texture2D(normalMap,vNormalMapUv).b*1.35,.05,1.);\n#endif");
}
export const rep = (s, k, a, b) => { if (!s[k].includes(a)) console.error("patch miss", a); s[k] = s[k].replace(a, b); };
// ---------- рендерер
export const renderer = new T.WebGLRenderer({ canvas: screen3, antialias: false, powerPreference: "high-performance", stencil: false });
renderer.shadowMap.enabled = true; renderer.shadowMap.type = T.PCFShadowMap; renderer.toneMapping = T.NoToneMapping; renderer.autoClear = false; renderer.info.autoReset = false;
export const scene = new T.Scene(), camera = new T.PerspectiveCamera(60, 1, .3, 16000);
scene.fog = new T.FogExp2(0xffffff, .001);
export const suns = [[17, 2048], [75, 2048], [420, 2048]].map(([r, n], i) => {
  const l = new T.DirectionalLight(0xffffff, 1); l.castShadow = true; l.shadow.mapSize.set(n, n); Object.assign(l.shadow.camera, { left: -r, right: r, top: r, bottom: -r, near: 1, far: 1400 });
  l.shadow.normalBias = [.018, .07, .35][i]; l.shadow.bias = [-.0001, -.0001, -.0003][i]; l.shadow.radius = 1.4; l.userData.r = r; l.shadow.autoUpdate = false; l.layers.enableAll(); scene.add(l, l.target); return l;
});
const sm = new T.Matrix4(), sv = new V(), sq = new T.Quaternion();
export function aimSun(dir, focus, fwd, frame, near = 1) {
  sm.lookAt(dir, new V(), new V(0, 1, 0)); sq.setFromRotationMatrix(sm); const inv = sq.clone().invert();
  suns.forEach((l, i) => {
    if (i == 2 && frame % 3 && frame > 9) return; if (i == 1 && frame % 2 && frame > 9) return;
    const r = l.userData.r * (i ? 1 : near), px = 2 * r / l.shadow.mapSize.x; if (l.shadow.camera.right != r) { Object.assign(l.shadow.camera, { left: -r, right: r, top: r, bottom: -r }); l.shadow.camera.updateProjectionMatrix(); }
    sv.copy(fwd).multiplyScalar(i ? r * .72 : r * .35).add(focus).applyQuaternion(inv); sv.x = Math.round(sv.x / px) * px; sv.y = Math.round(sv.y / px) * px; sv.applyQuaternion(sq);
    l.target.position.copy(sv); l.position.copy(sv).addScaledVector(dir, 700); l.shadow.needsUpdate = true;
  });
}
// ---------- текстуры и материалы
const loading = []; export const ready = () => Promise.all(loading);
export function tex(f, srgb = true, rx = 1, ry = rx) {
  let r; loading.push(new Promise(o => r = o)); const t = new T.TextureLoader().load("a/" + f, r, undefined, () => { console.error("нет файла", f); r(); });
  if (srgb) t.colorSpace = T.SRGBColorSpace; t.wrapS = t.wrapT = T.RepeatWrapping; t.repeat.set(rx, ry); t.anisotropy = 8; return t;
}
const cache = {};
export const base = (n, k) => cache[n + k] ??= Object.assign(tex(n + "_" + k + ".jpg", k == "d"), k == "n" ? { userData: { packed: true } } : {});
U.uCrack.value = tex("crack.jpg", false);
export const std = (color, roughness = .6, metalness = 0, o = {}) => new T.MeshStandardMaterial({ color, roughness, metalness, ...o });
/** Материал с фактурой в мировом масштабе: s - метров на повтор. */
export function world(n, s, color = 0xffffff, rough = 1, metal = 0, o = {}) {
  const m = std(color, rough, metal, { map: base(n, "d"), normalMap: base(n, "n"), ...o }); m.userData.s = s; return m;
}
export const lit = (c, k = 1) => new T.MeshBasicMaterial({ color: col(c).multiplyScalar(k) });
const mats = {}; export const mat = c => c.isMaterial ? c : mats[c] ??= std(c, .62);
export const metal = std(0xb4b8bc, .38, .9), chrome = std(0xe2e4e6, .12, 1), dark = std(0x16181b, .62), rubber = std(0x111213, .86), black = std(0x07080a, .5), galv = std(0xa3a8ab, .5, .75), grey = std(0x5b5f63, .6), rust = std(0x5e3f2c, .85, .2);
export const glass = std(0x0b1014, .05, .1, { transparent: true, opacity: .62, envMapIntensity: 1.25 }), glassD = std(0x07090c, .05, .3, { envMapIntensity: 1.3 });
export function paint(w, h, draw, srgb = true) { const c = document.createElement("canvas"); c.width = w; c.height = h; draw(c.getContext("2d"), w, h); const t = new T.CanvasTexture(c); if (srgb) t.colorSpace = T.SRGBColorSpace; t.anisotropy = 8; return t; }
// ---------- геометрия
export const G = { box: new T.BoxGeometry(), round: new RoundedBoxGeometry(1, 1, 1, 3, .1), plate: new T.PlaneGeometry(), cyl: new T.CylinderGeometry(.5, .5, 1, 24), cyl8: new T.CylinderGeometry(.5, .5, 1, 8), ball: new T.SphereGeometry(.5, 24, 16), cone: new T.ConeGeometry(.5, 1, 16) };
export function put(p, o, x = 0, y = 0, z = 0) { p.add(o); o.position.set(x, y, z); return o; }
export const group = (p, x, y, z) => put(p, new T.Group(), x, y, z);
export function B(p, m, x, y, z, w, h, d, g = G.box) { const o = put(p, new T.Mesh(g, mat(m)), x, y, z); o.scale.set(w, h, d); o.castShadow = o.receiveShadow = true; return o; }
const rb = {};
/** Скруглённый параллелепипед с радиусом в метрах, без искажения фасок. */
export function R(p, m, x, y, z, w, h, d, r = .02) { r = Math.min(r, w / 2.01, h / 2.01, d / 2.01); const k = [w, h, d, r].map(v => v.toFixed(4)).join(); const o = put(p, new T.Mesh(rb[k] ??= new RoundedBoxGeometry(w, h, d, 3, r), mat(m)), x, y, z); o.castShadow = o.receiveShadow = true; return o; }
export const Cy = (p, m, x, y, z, r, h, ax = "y", g = G.cyl) => { const o = B(p, m, x, y, z, r * 2, h, r * 2, g); if (ax == "x") o.rotation.z = pi / 2; if (ax == "z") o.rotation.x = pi / 2; return o; };
export function beam(p, m, a, b, w, g = G.box, w2 = w) { const u = new V(...a), v = new V(...b), o = B(p, m, ...u.clone().lerp(v, .5).toArray(), w, u.distanceTo(v), w2, g); o.quaternion.setFromUnitVectors(new V(0, 1, 0), v.sub(u).normalize()); return o; }
export function tube(p, m, pts, r, n = 32, k = 8) { const o = put(p, new T.Mesh(new T.TubeGeometry(new T.CatmullRomCurve3(pts.map(q => new V(...q))), n, r, k), mat(m))); o.castShadow = o.receiveShadow = true; o.userData.own = true; return o; }
/** Повторяющуюся геометрию превращает в InstancedMesh, уникальную сливает по материалу. */
export function batch(p, keep = o => false) {
  p.updateWorldMatrix(true, true); const inv = p.matrixWorld.clone().invert(), bins = new Map(), kept = [];
  (function walk(o) { for (const c of [...o.children]) { if (keep(c) || c.isLight || c.isSprite || c.isInstancedMesh || c.userData.live || c.geometry?.attributes.rm) { kept.push(c); continue; } if (c.isMesh) { const k = c.geometry.id + "|" + c.material.id + "|" + c.castShadow; (bins.get(k) || bins.set(k, []).get(k)).push(c); } walk(c); } })(p);
  const poses = kept.map(c => new T.Matrix4().multiplyMatrices(inv, c.matrixWorld)); p.clear(); const single = new Map();
  for (const l of bins.values()) {
    const a = l[0];
    if (l.length < 3) { const k = a.material.id + "|" + a.castShadow; (single.get(k) || single.set(k, []).get(k)).push(...l); continue; }
    const o = new T.InstancedMesh(a.geometry, a.material, l.length); l.forEach((v, i) => o.setMatrixAt(i, new T.Matrix4().multiplyMatrices(inv, v.matrixWorld))); o.castShadow = a.castShadow; o.receiveShadow = true; o.userData.own = a.userData.own; p.add(o);
  }
  for (const l of single.values()) {
    const gs = l.map(v => { let g = v.geometry.index ? v.geometry.toNonIndexed() : v.geometry.clone(); for (const k of Object.keys(g.attributes)) if (!["position", "normal", "uv"].includes(k)) g.deleteAttribute(k); if (!g.attributes.uv) g.setAttribute("uv", new T.BufferAttribute(new Float32Array(g.attributes.position.count * 2), 2)); const m = new T.Matrix4().multiplyMatrices(inv, v.matrixWorld); g.applyMatrix4(m); if (m.determinant() < 0) for (const n in g.attributes) { const at = g.attributes[n], s = at.itemSize, r = at.array; for (let i = 0; i < at.count; i += 3) for (let j = 0; j < s; j++) { const q = r[(i + 1) * s + j]; r[(i + 1) * s + j] = r[(i + 2) * s + j]; r[(i + 2) * s + j] = q; } } return g; });
    const o = new T.Mesh(mergeGeometries(gs), l[0].material); gs.forEach(g => g.dispose()); o.castShadow = l[0].castShadow; o.receiveShadow = true; o.userData.own = true; p.add(o);
  }
  kept.forEach((c, i) => { p.add(c); poses[i].decompose(c.position, c.quaternion, c.scale); }); return p;
}
export function dispose(p) { p.removeFromParent(); p.traverse(o => { if (o.isInstancedMesh) o.dispose(); if (o.userData.own) o.geometry?.dispose(); if (o.userData.ownMat) o.material.dispose(); }); }
/** UV по мировым метрам для стен: s метров на повтор. */
export function boxUV(g, s) { const p = g.attributes.position, n = g.attributes.normal, u = new Float32Array(p.count * 2); for (let i = 0; i < p.count; i++) { const ax = Math.abs(n.getX(i)), ay = Math.abs(n.getY(i)), az = Math.abs(n.getZ(i)); u[i * 2] = (ax > az && ax > ay ? p.getZ(i) : p.getX(i)) / s; u[i * 2 + 1] = (ay > ax && ay > az ? p.getZ(i) : p.getY(i)) / s; } g.setAttribute("uv", new T.BufferAttribute(u, 2)); return g; }
const wb = {}; export function W(p, m, x, y, z, w, h, d) { const s = m.userData.s || 2, k = [w, h, d, s].join(); const o = put(p, new T.Mesh(wb[k] ??= boxUV(new T.BoxGeometry(w, h, d), s), m), x, y, z); o.castShadow = o.receiveShadow = true; return o; }
const signs = {};
export function label(p, str, x, y, z, w, h, bg = "#114578", fg = "#fff", rot = 0, border = true, glow = 0) {
  const k = str + bg + fg + (w / h).toFixed(1) + border; signs[k] ??= (() => { const t = paint(Math.min(1024, Math.round(256 * w / h)), 256, (c, W, H) => { c.fillStyle = bg; c.fillRect(0, 0, W, H); if (border) { c.strokeStyle = fg; c.lineWidth = 7; c.beginPath(); c.roundRect(9, 9, W - 18, H - 18, 18); c.stroke(); } c.fillStyle = fg; c.textAlign = "center"; c.textBaseline = "middle"; const ls = str.split("\n"), f = H * (ls.length > 1 ? .72 / ls.length : .56); ls.forEach((q, i) => { c.font = `600 ${f}px "Bahnschrift","Arial Narrow",Arial`; c.fillText(q, W / 2, H * .52 + (i - (ls.length - 1) / 2) * f * 1.12, W * .88); }); }); return std(0xffffff, .45, 0, { map: t, emissiveMap: t, emissive: 0xffffff, emissiveIntensity: .04 }); })();
  const o = B(p, signs[k], x, y, z, w, h, 1, G.plate); o.rotation.y = rot; o.castShadow = false; return o;
}
const glowT = paint(128, 128, c => { const g = c.createRadialGradient(64, 64, 0, 64, 64, 64); g.addColorStop(0, "#fff"); g.addColorStop(.06, "#ffffff90"); g.addColorStop(.18, "#ffffff2a"); g.addColorStop(.45, "#ffffff0a"); g.addColorStop(1, "#ffffff00"); c.fillStyle = g; c.fillRect(0, 0, 128, 128); }), glowM = {};
export function halo(p, x, y, z, c, s, k = 1) { const m = glowM[c + "_" + k] ??= new T.SpriteMaterial({ map: glowT, color: col(c).multiplyScalar(k), transparent: true, depthWrite: false, blending: T.AdditiveBlending }); const o = put(p, new T.Sprite(m), x, y, z); o.scale.setScalar(s); o.layers.set(4); return o; }
export { glowT };
// ---------- постобработка
const quadG = new T.PlaneGeometry(2, 2), quadC = new T.OrthographicCamera(-1, 1, 1, -1, 0, 1), quadS = new T.Scene(), quad = new T.Mesh(quadG); quad.frustumCulled = false; quadS.add(quad);
const pass = (frag, u) => { const m = new T.ShaderMaterial({ uniforms: u, vertexShader: "varying vec2 v;void main(){v=uv;gl_Position=vec4(position.xy,0.,1.);}", fragmentShader: "varying vec2 v;\n" + frag, depthTest: false, depthWrite: false }); m.onBeforeCompile = () => { }; return m; };
export function blit(m, target) { quad.material = m; renderer.setRenderTarget(target); renderer.render(quadS, quadC); }
const HF = { type: T.HalfFloatType, depthBuffer: false };
export const main = new T.WebGLRenderTarget(4, 4, { type: T.HalfFloatType, samples: 4 }); main.depthTexture = new T.DepthTexture(4, 4, T.FloatType);
const aoA = new T.WebGLRenderTarget(4, 4, { ...HF, type: T.UnsignedByteType }), aoB = aoA.clone(), aoC = aoA.clone(), bl = [...Array(6)].map(() => new T.WebGLRenderTarget(4, 4, HF)), bu = bl.map(b => b.clone());
U.uCol.value = main.texture; U.uDep.value = main.depthTexture;
const aoM = pass(`uniform sampler2D d; uniform vec2 nf,px; uniform vec4 pr; uniform float rad;
float L(vec2 u){ float z=texture2D(d,u).r*2.-1.; return 2.*nf.x*nf.y/(nf.y+nf.x-z*(nf.y-nf.x)); } vec3 P(vec2 u){ float z=L(u); return vec3((u*2.-1.+pr.zw)/pr.xy*z,-z); }
void main(){ float raw=texture2D(d,v).r; if(raw>=1.){ gl_FragColor=vec4(1.); return; } vec3 p=P(v); if(-p.z>220.){ gl_FragColor=vec4(1.); return; }
 vec3 l=p-P(v-vec2(px.x,0.)),r=P(v+vec2(px.x,0.))-p,b=p-P(v-vec2(0.,px.y)),t=P(v+vec2(0.,px.y))-p; vec3 n=normalize(cross(abs(l.z)<abs(r.z)?l:r,abs(b.z)<abs(t.z)?b:t));
 float a=fract(52.9829189*fract(dot(gl_FragCoord.xy,vec2(.06711056,.00583715))))*6.283,o=0.; float R=min(rad*pr.y*.5/-p.z,.12); 
 for(int i=0;i<14;i++){ float f=(float(i)+.6)/14.; float q=a+float(i)*2.3999; vec2 u=v+vec2(cos(q),sin(q)*px.y/px.x)*R*f*vec2(px.x/px.y,px.x/px.y); vec3 w=P(u)-p; float dd=dot(w,w); o+=max(0.,dot(w,n)-.012-.0016*-p.z)/(sqrt(dd)+.02)*max(0.,1.-dd/(rad*rad*1.6)); }
 gl_FragColor=vec4(pow(clamp(1.-o/14.*2.1,0.,1.),1.25)); }`, { d: { value: main.depthTexture }, nf: { value: new T.Vector2() }, px: { value: new T.Vector2() }, pr: { value: new T.Vector4() }, rad: { value: 1.6 } });
const aoBl = pass(`uniform sampler2D a,d; uniform vec2 px,nf; float L(vec2 u){ float z=texture2D(d,u).r*2.-1.; return 2.*nf.x*nf.y/(nf.y+nf.x-z*(nf.y-nf.x)); }
void main(){ float z=L(v),s=0.,w=0.; for(int x=-2;x<=2;x++)for(int y=-2;y<=2;y++){ vec2 u=v+vec2(x,y)*px; float k=max(0.,1.-abs(L(u)-z)/(.04*z+.05))+1e-3; s+=texture2D(a,u).r*k; w+=k; } gl_FragColor=vec4(s/w); }`, { a: { value: aoA.texture }, d: { value: main.depthTexture }, px: { value: new T.Vector2() }, nf: { value: new T.Vector2() } });
const down = pass(`uniform sampler2D t; uniform vec2 px; uniform float th; void main(){ vec3 c=vec3(0.); for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){ vec3 q=min(texture2D(t,v+vec2(x,y)*px).rgb,vec3(60.)); c+=q/(1.+th*max(q.r,max(q.g,q.b))); } gl_FragColor=vec4(max(c/9.,0.),1.); }`, { t: { value: null }, px: { value: new T.Vector2() }, th: { value: 0 } });
const up = pass(`uniform sampler2D t,o; uniform vec2 px; void main(){ vec3 c=vec3(0.); for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++) c+=texture2D(t,v+vec2(x,y)*px).rgb*(x==0?2.:1.)*(y==0?2.:1.); gl_FragColor=vec4(mix(texture2D(o,v).rgb,c/16.,.62),1.); }`, { t: { value: null }, o: { value: null }, px: { value: new T.Vector2() } });
export const grade = { exposure: { value: .7 }, bloom: { value: .07 }, blur: { value: 0 }, vel: { value: new T.Vector4(.5, .5, 0, 0) }, sat: { value: 1 }, nite: { value: 0 }, tint: { value: new V(1, 1, 1) }, flash: { value: 0 }, cab: { value: 0 }, vig: { value: .22 } };
const final = pass(`uniform sampler2D t,b,a,ac,d; uniform float nite,exposure,bloom,uT,sat,flash,cab,vig; uniform vec4 vel; uniform vec3 tint; uniform vec2 ss; vec3 px(vec2 u){ if(ss.x<=0.) return texture2D(t,u).rgb; vec3 c=vec3(0.); for(int i=0;i<4;i++){ vec3 q=texture2D(t,u+ss*vec2(i==0||i==3?-1.:1.,i<2?-1.:1.)).rgb; c+=q/(1.+max(q.r,max(q.g,q.b))); } c*=.25; return c/max(1e-4,1.-max(c.r,max(c.g,c.b))); }
vec3 aces(vec3 c){ c=mat3(.59719,.076,.0284,.35458,.90834,.13383,.04823,.01566,.83777)*c; c=(c*(c+.0245786)-.000090537)/(c*(.983729*c+.4329510)+.238081); return clamp(mat3(1.60475,-.10208,-.00327,-.53108,1.10813,-.07276,-.07367,-.00605,1.07602)*c,0.,1.); }
void main(){ float z=texture2D(d,v).r; bool inCab=cab>.5&&z<1.; vec3 c=vec3(0.); vec2 dir=(v-vel.xy)*vel.z; dir*=smoothstep(.05,.5,length(v-vel.xy)); float n=fract(52.9829189*fract(dot(gl_FragCoord.xy,vec2(.06711056,.00583715))));
 if(vel.z>1e-4&&!inCab){ float w=0.; for(int i=0;i<7;i++){ vec2 u=v+dir*((float(i)+n)/7.-.5); float k=cab>.5&&texture2D(d,u).r<1.?0.:1.; c+=texture2D(t,u).rgb*k; w+=k; } c/=max(w,1.); if(w<.5)c=px(v); } else c=px(v);
 float ao=inCab?texture2D(ac,v).r:texture2D(a,v).r; float lum=dot(c,vec3(.3,.6,.1)); c*=mix(ao,1.,clamp(lum*exposure*.32,0.,.75));
 c=mix(c,texture2D(b,v).rgb,bloom); c*=exposure*tint*(1.+flash); c*=1.-vig*dot(v-.5,v-.5)*2.; c/=1.+nite*max(c.r,max(c.g,c.b)); c=aces(c); c=mix(vec3(dot(c,vec3(.3,.59,.11))),c,sat); c=pow(c,vec3(1./2.2)); c+=(fract(sin(dot(gl_FragCoord.xy+uT,vec2(12.98,78.23)))*43758.5)-.5)/200.; gl_FragColor=vec4(c,1.); }`,
  { t: { value: main.texture }, b: { value: bu[0].texture }, a: { value: aoB.texture }, ac: { value: aoC.texture }, d: { value: main.depthTexture }, uT: U.uT, ss: { value: new T.Vector2() }, ...grade });
export let W0 = 4, H0 = 4;
export const rs = { k: 1 };
export function size(w, h) {
  renderer.setPixelRatio(1); renderer.setSize(w, h, false); final.uniforms.ss.value.set(rs.k > 1.05 ? .25 / w : 0, rs.k > 1.05 ? .25 / h : 0); w = Math.round(w * rs.k); h = Math.round(h * rs.k); W0 = w; H0 = h; main.setSize(w, h); U.uRes.value.set(w, h); for (const a of [aoA, aoB, aoC]) a.setSize(w >> 1, h >> 1); let a = w, b = h; bl.forEach((r, i) => { a = Math.max(2, a >> 1); b = Math.max(2, b >> 1); r.setSize(a, b); bu[i].setSize(a, b); }); camera.aspect = w / h;
}
export function ao(cam, out, rad) {
  const e = cam.projectionMatrix.elements, u = aoM.uniforms; u.nf.value.set(cam.near, cam.far); u.px.value.set(2 / W0, 2 / H0); u.pr.value.set(e[0], e[5], e[8], e[9]); u.rad.value = rad; blit(aoM, aoA); aoBl.uniforms.px.value.set(2 / W0, 2 / H0); aoBl.uniforms.nf.value.set(cam.near, cam.far); blit(aoBl, out == "cab" ? aoC : aoB);
}
export function post() {
  let src = main; bl.forEach((r, i) => { down.uniforms.t.value = src.texture; down.uniforms.px.value.set(1 / src.width, 1 / src.height); down.uniforms.th.value = i ? 0 : .06; blit(down, r); src = r; });
  let prev = bl[5]; for (let i = 4; i >= 0; i--) { up.uniforms.t.value = prev.texture; up.uniforms.o.value = bl[i].texture; up.uniforms.px.value.set(1 / prev.width, 1 / prev.height); blit(up, bu[i]); prev = bu[i]; }
  blit(final, null);
}
