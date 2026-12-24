// Общие InstancedMesh на всю видимую трассу: одна деталь - один вызов отрисовки.
import { T, scene } from "./core.js";
const pools = new Map(), todo = [];
/** d: g, m, cast, a (матрицы), lim (дальность показа, м), dep. Класс A рядом и отбрасывает тени, B впереди, F дальний план. */
export function syncPools(chunks, s, grass, all) {
  const sig = new Map();
  for (const [id, p] of chunks) { const u = p.userData, l = u.inst; if (!l) continue; const a = u.far ? 0 : Math.max(0, u.t0 - s, s - u.t0 - u.len), cls = u.far ? "F" : u.t0 - s > 230 ? "B" : "A"; for (const d of l) { if (a >= (d.grass ? 118 * grass : d.lim || 1e9)) continue; const k = d.g.id + "|" + d.m.id + "|" + cls; let q = sig.get(k); q || sig.set(k, q = { d, cls, list: [], s: "" }); q.list.push(d); q.s += id + ","; } }
  for (const [k, p] of pools) if (!sig.has(k) && p.s) { p.s = ""; p.o.count = 0; p.o.visible = false; }
  for (const [k, q] of sig) { const p = pools.get(k); if (!p || p.s != q.s) { const i = todo.findIndex(x => x[0] == k); if (i < 0) todo.push([k, q]); else todo[i][1] = q; } }
  for (let n = all ? 1e9 : 5; n-- && todo.length;) {
    const [k, q] = todo.shift(); let c = 0; for (const d of q.list) c += d.a.length; let p = pools.get(k);
    if (!p || p.o.instanceMatrix.array.length < c) { if (p) { p.o.removeFromParent(); p.o.dispose(); } const o = new T.InstancedMesh(q.d.g, q.d.m, 1); o.instanceMatrix = new T.InstancedBufferAttribute(new Float32Array(Math.ceil(c / 16 * 1.35 + 4) * 16), 16); o.frustumCulled = false; o.castShadow = q.cls == "A" && q.d.cast; o.receiveShadow = true; o.matrixAutoUpdate = false; if (q.d.dep) o.customDepthMaterial = q.d.dep; o.userData.ahead = q.cls != "A"; scene.add(o); pools.set(k, p = { o }); }
    const A = p.o.instanceMatrix.array; let i = 0; for (const d of q.list) { A.set(d.a, i); i += d.a.length; } p.o.count = i / 16; p.o.visible = i > 0; p.o.instanceMatrix.clearUpdateRanges(); p.o.instanceMatrix.addUpdateRange(0, i); p.o.instanceMatrix.needsUpdate = true; p.s = q.s;
  }
}
export const aheadPools = f => { for (const p of pools.values()) if (p.o.userData.ahead) f(p.o); };
