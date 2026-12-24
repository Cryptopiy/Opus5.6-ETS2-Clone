// Ось дороги, профиль высоты, поперечный уклон, рельеф. Модуль общий для игры и фонового потока.
const { sin, cos, abs, min, max, sqrt, floor, atan, PI } = Math;
export const cl = (a, l = 0, h = 1) => max(l, min(h, a)), mix = (a, b, t) => a + (b - a) * t;
export const sm = (a, b, x) => { x = cl((x - a) / (b - a)); return x * x * (3 - 2 * x); };
export const X = t => 42 * sin(t / 173) + 21 * sin(t / 79) + 86 * sin(t / 479);
export const dX = t => 42 / 173 * cos(t / 173) + 21 / 79 * cos(t / 79) + 86 / 479 * cos(t / 479);
const ddX = t => -42 / 29929 * sin(t / 173) - 21 / 6241 * sin(t / 79) - 86 / 229441 * sin(t / 479);
export const angle = t => -atan(dX(t));
export const kappa = t => { const d = dX(t); return ddX(t) / Math.pow(1 + d * d, 1.5); }; // >0: поворот вправо
const pts = [[-900, 212], [0, 214], [360, 215], [700, 226], [1100, 236], [1600, 240], [2000, 232], [2400, 216], [2688, 208], [3072, 196], [3500, 176], [4200, 136], [4900, 96], [5500, 56], [5900, 30], [6144, 19], [6656, 18], [7200, 12], [8000, 20], [8800, 12], [9800, 24], [10600, 13], [11400, 26], [12000, 48], [12670, 60], [13400, 52], [14375, 57], [15300, 47], [16300, 52], [16750, 52], [17400, 60], [18000, 55], [18510, 52], [19300, 58], [20200, 47], [21200, 53], [22400, 38], [23400, 14], [24000, 5], [24520, 4], [33000, 4]];
const tan = pts.map((p, i) => i && i < pts.length - 1 ? (pts[i + 1][1] - pts[i - 1][1]) / (pts[i + 1][0] - pts[i - 1][0]) : 0);
export function Y(t) {
  let a = 0, b = pts.length - 1; if (t <= pts[0][0]) return pts[0][1]; if (t >= pts[b][0]) return pts[b][1];
  while (b - a > 1) { const m = (a + b) >> 1; pts[m][0] <= t ? a = m : b = m; }
  const h = pts[b][0] - pts[a][0], u = (t - pts[a][0]) / h, u2 = u * u, u3 = u2 * u;
  return (2 * u3 - 3 * u2 + 1) * pts[a][1] + (u3 - 2 * u2 + u) * h * tan[a] + (3 * u2 - 2 * u3) * pts[b][1] + (u3 - u2) * h * tan[b];
}
export const grade = t => (Y(t + 2) - Y(t - 2)) / 4;
export const region = t => cl(floor(t / 6000), 0, 4);
export const wide = t => region(t) == 0 || region(t) == 2;
export const wideMix = t => max(1 - sm(5900, 6100, t), sm(11900, 12100, t) * (1 - sm(17850, 18050, t)));
export const port = t => sm(23850, 24100, t);
export const L = t => mix(4.2, 8.1, wideMix(t));                       // край полос
export const P = t => L(t) + mix(.75, mix(1.3, 2.7, sm(11900, 12100, t)), wideMix(t)) + .8 * port(t);  // край асфальта
export const bank = t => -cl(kappa(t) * 9, -.045, .045) * (1 - port(t)) * (1 - .6 * sm(17900, 18100, t));
export const tunnels = [[1152, 1536], [9088, 9472]];
export const tunnel = t => tunnels.some(([a, b]) => t >= a && t < b);
export const bridge = t => (t >= 6144 && t < 6656) || (t >= 2688 && t < 3072);
export const sec = t => sqrt(1 + dX(t) ** 2);
export const px = (t, d) => X(t) + d * (1 + (sec(t) - 1) / (1 + (d / 70) ** 2));
export const roadY = (t, d) => Y(t) + bank(t) * cl(d, -13, 13);
// --- шум
const rnd = (x, y) => { let h = Math.imul(x, 374761393) + Math.imul(y, 668265263) | 0; h = Math.imul(h ^ h >>> 13, 1274126177); return ((h ^ h >>> 16) >>> 0) / 4294967296; };
export const hash = rnd;
export function noise(x, y) {
  const i = floor(x), j = floor(y), u = x - i, v = y - j, a = u * u * u * (u * (u * 6 - 15) + 10), b = v * v * v * (v * (v * 6 - 15) + 10);
  return mix(mix(rnd(i, j), rnd(i + 1, j), a), mix(rnd(i, j + 1), rnd(i + 1, j + 1), a), b) * 2 - 1;
}
export const fbm = (x, y, n = 4) => { let s = 0, a = .5; for (let i = 0; i < n; i++) { s += a * noise(x, y); x = x * 2.03 + 17.1; y = y * 2.03 - 9.7; a *= .5; } return s; };
export const ridge = (x, y, n = 5) => { let s = 0, a = .55, w = 1; for (let i = 0; i < n; i++) { let v = 1 - abs(noise(x, y)); v *= v; s += a * v * w; w = cl(v * 1.6); x = x * 2.07 + 5.3; y = y * 2.07 + 11.9; a *= .5; } return s; };
// --- рельеф: d - боковой сдвиг от оси (м), вправо положительный
export function weights(t) { const w = [1 - sm(5850, 6050, t), 0, 0, 0, port(t)]; w[2] = sm(11750, 12150, t) * (1 - sm(17800, 18150, t)); w[3] = sm(17800, 18150, t) * (1 - w[4]); w[1] = max(0, 1 - w[0] - w[2] - w[3] - w[4]); return w; }
export function height(t, d, inside = false) {
  const p = P(t), a = abs(d) - p, side = d < 0 ? -1 : 1, base = Y(t), edge = base + bank(t) * side * min(p, 13);
  if (a < 0 && !inside) return roadY(t, d) - .35;
  const x = px(t, d), z = -t, w = weights(t); let h = 0;
  const b0 = cl(a, 0, 1e9);
  const near = -.05 - .10 * sm(0, .9, b0) - .32 * sm(.9, 2.4, b0) + .3 * sm(2.8, 4.6, b0);
  const small = (.12 * noise(x * .45, z * .45) + .3 * noise(x * .13, z * .13)) * sm(3, 9, b0);
  if (w[0] > 0) {
    const up = sm(-.35, .3, noise(t / 330 + side * 7.7, side * 3.1) + (side > 0 ? .12 : .02)), k = max(0, b0 - 5 - 5 * noise(t / 60, side));
    const cut = up * (7 + 5 * noise(t / 47, 5 + side)) * sm(0, 6.5, k) * sm(-.1, .25, noise(t / 105, 11 * side));
    const slope = mix(-.14, .34, up) * k * sm(0, 30, k) + mix(0, .22, sm(120, 400, b0)) * max(0, b0 - 120);
    const m = sm(260, 1500, b0), r = ridge(x / 900, z / 900, 6);
    h += w[0] * (cut + slope + fbm(x / 95, z / 95, 4) * 26 * sm(14, 120, b0) + m * (r * 760 - 150) + (k > 300 ? 0 : 0));
  }
  if (w[1] > 0) {
    if (side > 0) {
      const sh = b0 < 2.5 ? 0 : -(b0 - 2.5) * (.62 + .25 * noise(t / 21, 3)), far = sm(820, 1500, b0) * (170 + ridge(x / 700, z / 700, 5) * 640), isl = 60 * sm(.35, .8, noise(x / 260, z / 260)) * sm(150, 260, b0) * (1 - sm(500, 760, b0));
      h += w[1] * (max(sh, -base - 9) + far + isl * (.4 + 1.6 * ridge(x / 210, z / 210, 5)));
    } else {
      const k = max(0, b0 - 4.5 - 2.5 * noise(t / 33, 9)), c = sm(-.5, .2, noise(t / 170, 23));
      h += w[1] * (c * (9 + 6 * noise(t / 38, 31)) * sm(0, 5, k) + k * .42 * sm(0, 26, k) + fbm(x / 80, z / 80, 4) * 30 * sm(12, 90, b0) + sm(180, 900, b0) * (ridge(x / 640, z / 640, 6) * 520 - 60));
    }
  }
  if (w[2] > 0) h += w[2] * ((side < 0 ? 1.6 : 3.4) * sm(4, 16, b0) * (.6 + .6 * noise(t / 140, side)) + fbm(x / 210, z / 210, 4) * 22 * sm(18, 160, b0) + sm(300, 2400, b0) * (60 + 95 * fbm(x / 900, z / 900, 3)));
  if (w[3] > 0) h += w[3] * (.35 * sm(1, 6, b0) + fbm(x / 240, z / 240, 4) * 20 * sm(45, 230, b0) + sm(300, 2400, b0) * (55 + 100 * fbm(x / 800, z / 800, 3)));
  if (w[4] > 0) h += w[4] * (side > 0 ? -12 * sm(74, 74.6, b0) : 25 * sm(420, 1200, b0) * (1 + fbm(x / 500, z / 500, 3)));
  h += (near + small) * (1 - w[4]) * (1 - (side > 0 ? w[1] * sm(2, 4, b0) : 0)) - .06 * w[4];
  let y = edge + h;
  // долина под виадуком и вода под фьордовым мостом
  const v1 = sm(2660, 2790, t) * (1 - sm(2960, 3110, t)); if (v1 > 0) { const u = sm(2700, 2870, t) * (1 - sm(2890, 3070, t)); y = mix(y, 178 - 24 * u + 14 * fbm(x / 60, z / 60, 3) * (1 - u) + max(0, b0 - 200) * .25 * (1 - u), v1); }
  const e2 = min(900, max(0, b0 - 12)) * 1.3, v2 = side < 0 ? sm(6120 - e2, 6190, t) * (1 - sm(6610, 6680 + e2, t)) : sm(6120, 6190, t) * (1 - sm(6610, 6680, t)); if (v2 > 0) y = mix(y, -14 + (side < 0 ? sm(500, 1100, b0) * (120 + 500 * ridge(x / 640, z / 640, 5)) : max(0, h)), v2) + (side < 0 ? 4 * v2 * (1 - v2) * sm(20, 90, b0) * (34 * fbm(x / 46, z / 46, 4) + 30 * (ridge(x / 90, z / 90, 4) - .5)) : 0);
  for (const [a0, a1] of tunnels) {
    const hill = sm(a0 - 190, a0, t) * (1 - sm(a1, a1 + 190, t)); if (hill <= 0) continue;
    const crest = 24 + 9 * noise(t / 50, 77) + 8 * fbm(x / 40, z / 40, 3) + 14 * (ridge(x / 46, z / 46, 4) - .5) * sm(9, 34, b0);
    if (inside) y = max(y * sm(20, 80, b0) + (1 - sm(20, 80, b0)) * edge, edge) + mix(crest * .55 + 6.5, crest, sm(0, 30, b0));
    else if (side < 0 || w[1] < .5) y += hill * crest * sm(5, 26, b0);
    else y += 0;
    if (inside && w[1] > .5 && side > 0) { const u = 14 * noise(x / 17, z / 17); y = mix(y, -10, sm(16 + u * .5, 74 + u, b0)); }
  }
  return y;
}
export const ground = (t, d) => height(t, d, tunnel(t));
export function place(o, t, d = 0, y = null, a = angle(t)) { o.position.set(px(t, d), y === null ? (abs(d) < P(t) ? roadY(t, d) : ground(t, d)) : y, -t); o.rotation.y = a; return o; }
