// Фоновая генерация участка: сетка рельефа, деревья, трава, камни.
import { height, ground, P, Y, px, weights, noise, tunnel, tunnels, bridge, sm, mix, cl, hash } from "./path.js";
const { abs, min, max, sin, cos, floor } = Math;
const near = [0, .7, 1.5, 2.6, 3.8, 5, 6.2, 7.5, 9, 11, 13.5, 16.5, 20, 24, 29, 35, 42, 51, 62, 70, 73.9, 74.7, 80, 90, 105, 124, 146, 172, 204, 242, 290, 350, 425, 520, 640, 790, 980, 1220, 1520, 1900, 2400, 3100];
const farA = near.filter((v, i) => i % 2 == 0 || v > 60);
onmessage = ({ data: { id, t0, len, step, far } }) => {
  let seed = (t0 * 7 + (far ? 3 : 1) * 104729) | 0;
  const R = () => { seed = seed + 0x6D2B79F5 | 0; let t = Math.imul(seed ^ seed >>> 15, 1 | seed); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
  const inside = tunnel(t0 + 1) && !far, As = far ? farA : near, ds = [...As.map(a => -a).reverse(), ...(inside ? [-4.5, 0, 4.5] : []), ...As], nc = ds.length, nr = Math.round(len / step) + 1;
  const pos = new Float32Array(nr * nc * 3), nor = new Float32Array(nr * nc * 3), mx = new Float32Array(nr * nc * 4), half = As.length;
  const fieldAt = (w, a) => w[2] * sm(26, 40, a) + w[3] * sm(38, 60, a), cellAt = (x, t) => hash(floor((x + 40 * noise(t / 300, 3)) / 130), floor(t / 170));
  for (let r = 0; r < nr; r++) {
    const t = t0 + r * step, p = P(t), w = weights(t);
    for (let c = 0; c < nc; c++) {
      let d = ds[c]; const mid = inside && c >= half && c < half + 3; if (!mid) d = c < half ? d - p : d + p;
      const k = r * nc + c, y = height(t, d, inside), x = px(t, d); pos.set([x, y, -t], k * 3);
      const e = max(.6, abs(d) * .03), hx = (height(t, d + e, inside) - height(t, d - e, inside)) / (px(t, d + e) - px(t, d - e));
      const hz = (height(t - 2, d + px(t, d) - px(t - 2, d), inside) - height(t + 2, d + px(t, d) - px(t + 2, d), inside)) / 4, q = 1 / Math.hypot(hx, 1, hz);
      nor.set([-hx * q, q, -hz * q], k * 3);
      const a = abs(d) - p, f = sm(-.12, .18, noise(x / 85, t / 85) + .5 * noise(x / 27, t / 27)) * sm(7, 22, a), fo = w[0] * f * .9 + w[1] * sm(0, .3, noise(x / 60, t / 60) + .35) * sm(8, 20, a) + (w[2] + w[3]) * f * .35 * sm(14, 40, a);
      const field = fieldAt(w, a), cell = cellAt(x, t);
      mx.set([cl(fo * (1 - field * .8)), mix(.25 + .5 * noise(x / 40, t / 40) + w[2] * .1 + w[3] * .1 - w[1] * .3, cell * 1.9 - .6, field), max(w[4], (1 - sm(.7, 1.5, a)) * .9), field * sm(.62, .66, cell)], k * 4);
    }
  }
  const ix = new Uint32Array((nr - 1) * (nc - 1) * 6); let q = 0;
  for (let r = 0; r < nr - 1; r++) for (let c = 0; c < nc - 1; c++) { if (!inside && c == half - 1) continue; const a = r * nc + c; ix.set([a, a + 1, a + nc, a + 1, a + nc + 1, a + nc], q); q += 6; }
  // стенка портала между открытым рельефом и кровлей тоннеля
  let curtain = null;
  for (const [a, b] of tunnels) for (const T of [a, b]) if (!far && (T == a ? t0 == T : t0 + len == T)) {
    const v = [], D = [...As.slice(0, 27).map(a => -a - P(T)).reverse(), ...As.slice(0, 27).map(a => a + P(T))], s = T == a ? 1 : -1;
    // скала вокруг портала: мелкая сетка с выступами, кромка сверху совпадает с рельефом кровли
    const cols = []; for (let i = 0; i < D.length - 1; i++) { const [A, B] = [D[i], D[i + 1]].map(d => [px(T, d), abs(d) <= P(T) + 1 ? Y(T) + 7.2 : min(height(T, d, false), height(T, d, true)) - 2.5, height(T, d, true), abs(d) - P(T)]), n = Math.ceil(abs(B[0] - A[0]) / 2.2); for (let k = 0; k < n; k++) cols.push(A.map((q, j) => mix(q, B[j], k / n))); if (i == D.length - 2) cols.push(B); }
    const K = 14, pt = (c, j) => { const f = j / K, y = mix(c[2], c[1], f), x = c[0], h = max(0, c[2] - c[1]), e = sm(0, .16, f) * sm(10, 19, c[3]); return [x + 1.2 * e * noise(y / 7, x / 9), y, -T + s * (.02 + e * max(0, h * .3 * f + 3.2 + 4.2 * noise(x / 13, y / 17) + 1.6 * noise(x / 4.7, y / 5.3)))]; };
    for (let i = 0; i < cols.length - 1; i++) for (let j = 0; j < K; j++) { const a = pt(cols[i], j), b = pt(cols[i + 1], j), c = pt(cols[i + 1], j + 1), d = pt(cols[i], j + 1), q = s > 0 ? [a, c, b, a, d, c] : [a, b, c, a, c, d]; for (const p of q) v.push(...p); }
    curtain = new Float32Array(v);
  }
  const trees = [...Array(8)].map(() => []), grass = [], rocks = [...Array(5)].map(() => []);
  const M = (arr, x, y, z, s, ry, sy = s, tilt = 0) => { const c = cos(ry), n = sin(ry), ct = cos(tilt), st = sin(tilt); arr.push(c * s, 0, -n * s, 0, n * st * sy, ct * sy, c * st * sy, 0, n * ct * s, -st * s, c * ct * s, 0, x, y, z, 1); };
  const N = Math.round(len * (far ? 9 : 8.5));
  for (let i = 0; i < N; i++) {
    const t = t0 + R() * len, sd = R() < .5 ? -1 : 1, w = weights(t), g = R(); if (w[4] > .5) continue;
    const a = far ? 12 + 1900 * g ** 1.45 : 6.5 + 560 * g ** 1.75, p = P(t); if (tunnel(t) && a < 6) continue; const d = sd * (p + a), x = px(t, d);
    const n = noise(x / 85, t / 85) + .5 * noise(x / 27, t / 27); let ok, kind;
    if (w[0] + w[1] > .5) {
      ok = n > (w[0] > .5 ? -.12 : -.35) - (a < 45 ? .18 : 0) || R() < .05; const br = w[1] > .5 ? .42 : .13; kind = R() < br + (a < 14 ? .25 : 0) ? 3 + floor(R() * 3) : floor(R() * 3);
      if (a < 13 && R() < .65) kind = 6 + floor(R() * 2); if (w[1] > .5 && sd > 0 && a < 800) ok = false;
    } else {
      const field = fieldAt(w, a), row = abs(((x + 40 * noise(t / 300, 3)) / 130 + 999) % 1 - .02) < .035;
      ok = (n > .25 && field < .5) || (n > .33 && R() < .8) || (row && R() < .7) || (w[2] > .5 && a < 24 && R() < .8 && n > -.2); if (w[3] > .5 && a < 36) ok = a > 24 && R() < .3;
      kind = R() < .12 ? floor(R() * 3) : 3 + floor(R() * 3); if (a < 20 && R() < .7) kind = 6 + floor(R() * 2);
    }
    if (!ok) continue; const y = ground(t, d); if (y < 1.5 && w[1] > .3) continue; const sl = abs(ground(t, d + 1.5 * sd) - y) / 1.5; if (sl > 1.15 || y > 560 + 60 * n || (bridge(t) && y < 172)) continue;
    const s = (kind < 3 ? .62 + .75 * R() : kind < 6 ? .65 + .6 * R() : .7 + .9 * R()) * (a < 11 && kind < 6 ? .55 : 1); M(trees[kind], x, y - .12 - .3 * sl, -t, s, R() * 6.28, s * (.9 + .25 * R()));
  }
  if (!far) {
    for (let i = 0; i < len * 72; i++) {
      const t = t0 + R() * len, sd = R() < .5 ? -1 : 1, w = weights(t); if (w[4] > .3 || bridge(t) || tunnel(t)) continue;
      const a = .95 + 33 * R() ** 1.9, d = sd * (P(t) + a); if (sd > 0 && w[1] > .5 && a > 3.2) continue; if (w[3] > .5 && a < 2.9) continue;
      const x = px(t, d), n = noise(x / 9, t / 9), y = ground(t, d), sl = abs(ground(t, d + .6 * sd) - y) / .6; if (sl > .95 || (a < 1.6 && n < .1)) continue;
      let k = n > .35 ? 2 + floor(R() * 2) : R() < .12 ? 5 : R() < .14 ? 4 : R() < .5 ? 0 : R() < .6 ? 1 : 6; if (w[1] > .5 && k == 3) k = 0; if (w[2] > .5 && R() < .2) k = 3;
      const s = (.75 + .75 * R()) * (a < 2 ? .6 : 1), j = grass.length; M(grass, x, y - .04, -t, s, R() * 6.28, s * (.75 + .5 * R())); grass[j + 3] = k;
    }
    for (let t = t0; t < t0 + len; t += 3.4) for (const sd of [-1, 1]) {
      if (tunnel(t) || bridge(t)) continue; const w = weights(t), p = P(t), y0 = ground(t, sd * (p + 5)), f = ground(t, sd * (p + 12.5)) - y0;
      if (w[0] + w[1] > .5 && f > 3.6 && !(w[1] > .5 && sd > 0)) { const d = sd * (p + 8.6 + R()), k = R() < .5 ? 0 : 1, s = (k ? 2.1 : 1.35) * (.8 + .5 * R()); M(rocks[k], px(t, d), y0 + f * .22 * R() - .3, -t, s, -1.57 * sd + (R() - .5) * .7, s * min(1.5, .55 + f * .09)); }
    }
    for (let i = 0; i < 26; i++) { const t = t0 + R() * len, sd = R() < .5 ? -1 : 1, w = weights(t); if (w[0] + w[1] < .5 || tunnel(t) || bridge(t)) continue; const shore = w[1] > .5 && sd > 0, a = shore ? 4 + R() * 14 : 4.5 + 30 * R() ** 2, d = sd * (P(t) + a), s = shore ? .9 + 1.6 * R() : .35 + 1.1 * R() ** 2; M(rocks[2 + floor(R() * 3)], px(t, d), ground(t, d) - .15 * s, -t, s, R() * 6.28, s, R() * .3); }
    if (weights(t0)[1] > .5) for (let i = 0; i < 90; i++) { const t = t0 + R() * len, d = P(t) + 3.4 + R() * 17, s = .5 + 1.3 * R(); if (!bridge(t) && !tunnel(t)) M(rocks[3 + floor(R() * 2)], px(t, d), ground(t, d) - .1, -t, s, R() * 6.28, s, R() * .6); }
  }
  const f = a => new Float32Array(a), out = { id, t0, len, far, pos, nor, mx, ix: ix.slice(0, q), curtain, trees: trees.map(f), grass: f(grass), rocks: rocks.map(f) };
  postMessage(out, [out.pos.buffer, out.nor.buffer, out.mx.buffer, out.ix.buffer, out.grass.buffer, ...out.trees.map(a => a.buffer), ...out.rocks.map(a => a.buffer)]);
};
