// Renders the vector artwork that the Android build draws at runtime with android.graphics.Canvas
// (BiomeArt, WardrobeArt, ArtStore.wing, WorldArt glyphs) into PNG files for the Unity project.
// Usage: node tools/art/render.js tools/art/weather_glyphs.json Assets/Resources/Art   (needs Node.js and Playwright)
// The drawing code below is a line-by-line transliteration of the Java sources; keep the numbers identical.
const fs = require('fs'), path = require('path');
const { chromium } = require('playwright');

function page_main(glyphData) {
  const out = {};
  const col = v => { v = v >>> 0; const a = (v >>> 24) & 255, r = (v >>> 16) & 255, g = (v >>> 8) & 255, b = v & 255; return `rgba(${r},${g},${b},${a / 255})`; };
  const rgb = v => col((v | 0xFF000000) >>> 0);
  function make(w, h, sx, sy) { const cv = document.createElement('canvas'); cv.width = w; cv.height = h; const c = cv.getContext('2d'); c.scale(sx, sy === undefined ? sx : sy); c.miterLimit = 4; c.lineCap = 'butt'; c.lineJoin = 'miter'; c.imageSmoothingQuality = 'high'; return c; }
  const save = (name, c) => { out[name] = c.canvas.toDataURL('image/png'); };
  const pathOf = v => { const q = new Path2D(); q.moveTo(v[0], v[1]); for (let i = 2; i < v.length; i += 2) q.lineTo(v[i], v[i + 1]); return q; };
  const polyPath = v => { const q = pathOf(v); q.closePath(); return q; };
  const ovalPath = (x, y, w, h) => { const q = new Path2D(); q.ellipse(x + w / 2, y + h / 2, w / 2, h / 2, 0, 0, Math.PI * 2); q.closePath(); return q; };
  const lin = (c, x0, y0, x1, y1, colors, pos) => { const g = c.createLinearGradient(x0, y0, x1, y1); colors.forEach((k, i) => g.addColorStop(pos ? pos[i] : i / (colors.length - 1), col(k))); return g; };
  const fillP = (c, q, style) => { c.fillStyle = style; c.fill(q); };
  const strokeP = (c, q, style, width) => { c.strokeStyle = style; c.lineWidth = width; c.stroke(q); };

  // ---------- ObstacleGeometry ----------
  const CAPS = {
    orchard: [0, 48, 0, 12, 5, 5, 20, 1, 40, 0, 60, 1, 75, 5, 80, 12, 80, 48],
    meadow: [0, 48, 3, 16, 10, 5, 31, 0, 53, 3, 72, 8, 78, 20, 80, 48],
    lake: [0, 48, 4, 32, 9, 27, 7, 10, 18, 2, 34, 0, 53, 5, 71, 1, 77, 14, 73, 31, 80, 48],
    rain: [0, 48, 0, 18, 7, 9, 16, 11, 24, 2, 39, 0, 50, 5, 64, 2, 75, 12, 80, 22, 80, 48],
    snow: [0, 48, 2, 17, 9, 8, 19, 6, 29, 1, 40, 0, 52, 4, 63, 3, 74, 13, 78, 27, 80, 48],
    aurora: [0, 48, 0, 30, 10, 9, 22, 19, 37, 0, 51, 17, 62, 6, 80, 31, 80, 48],
    bamboo: [0, 48, 0, 18, 4, 18, 4, 4, 25, 0, 29, 4, 29, 11, 32, 11, 32, 1, 55, 0, 59, 5, 59, 14, 62, 14, 62, 8, 76, 7, 80, 14, 80, 48],
    jungle: [0, 48, 5, 30, 1, 19, 10, 7, 26, 5, 35, 0, 55, 1, 71, 8, 75, 23, 80, 32, 80, 48],
    waterfall: [0, 48, 3, 29, 0, 20, 12, 6, 29, 0, 50, 2, 69, 11, 80, 26, 76, 36, 80, 48],
    canyon: [0, 48, 0, 29, 7, 25, 7, 15, 21, 11, 27, 3, 49, 0, 64, 10, 72, 10, 80, 27, 80, 48],
    mushrooms: [0, 48, 8, 26, 0, 21, 4, 13, 17, 5, 32, 0, 49, 0, 65, 6, 77, 14, 80, 23, 70, 28, 76, 48],
    fireflies: [0, 48, 4, 26, 2, 12, 14, 4, 34, 0, 48, 4, 65, 1, 78, 14, 76, 32, 80, 48],
    islands: [0, 48, 3, 26, 0, 19, 9, 7, 24, 5, 29, 0, 49, 1, 56, 8, 72, 7, 80, 20, 77, 32, 80, 48],
    golden: [0, 48, 2, 22, 12, 11, 23, 6, 32, 0, 52, 2, 60, 8, 73, 11, 80, 27, 80, 48]
  };
  const STD = [0, 0, 3, 30, 1, 57, 5, 86, 2, 110, 0, 128, 80, 128, 77, 98, 79, 65, 75, 37, 80, 0];
  const WATER = [0, 0, 6, 24, 1, 45, 8, 70, 3, 94, 0, 128, 80, 128, 74, 106, 78, 80, 72, 54, 77, 28, 80, 0];
  const BODIES = {
    orchard: [0, 0, 0, 128, 80, 128, 80, 0], meadow: STD, lake: STD, rain: STD, snow: STD,
    aurora: [0, 0, 4, 26, 1, 52, 7, 75, 4, 99, 0, 128, 80, 128, 77, 105, 73, 82, 77, 55, 74, 28, 80, 0],
    bamboo: [0, 0, 3, 18, 0, 23, 3, 28, 3, 84, 0, 89, 3, 94, 0, 128, 80, 128, 77, 104, 80, 99, 77, 94, 77, 40, 80, 35, 77, 30, 80, 0],
    jungle: STD, waterfall: WATER,
    canyon: [0, 0, 4, 17, 2, 32, 7, 56, 3, 73, 6, 96, 2, 114, 0, 128, 80, 128, 77, 112, 74, 92, 78, 72, 73, 51, 77, 29, 75, 14, 80, 0],
    mushrooms: STD, fireflies: STD, islands: WATER, golden: STD
  };
  const capOf = (w, variant) => { const p = CAPS[w] || CAPS.orchard; if (variant % 2 === 0) return p; const o = p.slice(); for (let i = 0; i < o.length; i += 2) o[i] = 80 - o[i]; return o; };

  // ---------- BiomeArt ----------
  const PAL = {
    meadow: [0xA6B2AD, 0xE8ECDC, 0xFFF9DF, 0xB2BDB2], lake: [0x415F4C, 0x77916B, 0xB6BF82, 0x456B53], rain: [0x32493B, 0x5B7353, 0xA0B47C, 0x405443],
    snow: [0x465B6B, 0x7E969C, 0xB6C6BF, 0x4D6570], aurora: [0x316B92, 0x78CFDF, 0xDEFFFF, 0x428FAC], bamboo: [0x235D3B, 0x68AC54, 0xD3E88A, 0x3F834A],
    jungle: [0x3A3E27, 0x70613C, 0xA68A52, 0x414D2F], waterfall: [0x365C65, 0x6B9092, 0xBAD5C8, 0x4D737C], mushrooms: [0x352F58, 0x79648E, 0xD2C1CE, 0x494365],
    fireflies: [0x192F3E, 0x385B62, 0x839C8C, 0x234858], islands: [0x7693AC, 0xBACCDD, 0xF6EFE2, 0x8AACC6], golden: [0x8A572A, 0xC39542, 0xFFE39A, 0xA2732F]
  };
  const DEFAULT_PAL = [0x783F39, 0xD47B4D, 0xF2BB78, 0x9F5140];
  function biome(w, isCap, variant) {
    const S = 4, c = make(80 * S, (isCap ? 48 : 128) * S, S);
    const poly = (color, ...v) => fillP(c, polyPath(v), col(color));
    const line = (color, width, ...v) => strokeP(c, pathOf(v), col(color), width);
    const fill = (color, x, y, ww, h) => { c.fillStyle = col(color); c.fillRect(x, y, ww, h); };
    const oval = (color, x, y, ww, h) => fillP(c, ovalPath(x, y, ww, h), col(color));
    const leaf = (x, y, color, right) => { const d = right ? -1 : 1; poly(color, x, y, x + 12 * d, y - 6, x + 18 * d, y - 1, x + 9 * d, y + 6); line(0xA6DBEDAD, 1, x, y, x + 13 * d, y); };
    const star = (x, y, color) => poly(color, x, y - 4, x + 1, y - 1, x + 4, y, x + 1, y + 1, x, y + 4, x - 1, y + 1, x - 4, y, x - 1, y - 1);
    c.clip(polyPath(isCap ? capOf(w, variant) : BODIES[w]));
    const colors = (PAL[w] || DEFAULT_PAL).map(v => (v | 0xFF000000) >>> 0);
    c.fillStyle = lin(c, 0, 0, 80, 0, colors, [0, .23, .52, 1]); c.fillRect(0, 0, 80, 128);
    if (!isCap) {
      const v = variant;
      if (w === 'bamboo') { for (let i = 0; i < 3; i++) { const x = i === 0 ? 0 : i === 1 ? 29 : 59; fill(0xA6164F35, x, 0, 4, 128); line(0xA6E1EFA2, 2, x + 7, 0, x + 7, 128); for (const y of [22 + i * 17, 88 + i * 17]) { fill(0xFF285E3E, x, y, 27, 5); line(0xFFD5E9A1, 2, x, y, x + 26, y); } } leaf(7, 54, 0xFF2D7046, false); leaf(69, 117, 0xFF2E7244, true); }
      else if (w === 'canyon') { for (let i = 0; i < 5; i++) { const y = i * 28 - 7; poly(0x42703D3B, 2, y, 24, y + 4, 57, y - 2, 79, y + 7, 79, y + 13, 43, y + 7, 16, y + 13, 2, y + 8); line(0x80FFDEA1, 1, 4, y + 1, 24, y + 6, 57, y, 76, y + 8); } const x = v % 2 === 1 ? 48 : 23; line(0x94633932, 1.8, x, 6, x - 8, 24, x + 5, 39, x - 3, 66); }
      else if (w === 'aurora') { poly(0x80EFFFFF, 6, 0, 28, 0, 40, 128, 13, 128); poly(0x402471A0, 52, 0, 77, 0, 63, 128, 42, 128); line(0xC7FFFFFF, 1, 44, 9, 31, 39, 43, 62, 33, 85, 45, 122); star(19, 74, 0xFFFFFFFF); star(62, 24, 0xFFFFFFFF); }
      else if (w === 'waterfall' || w === 'islands') { for (let i = 0; i < 3; i++) { const y = i * 44; poly(0x3BC3DECF, 3, y + 8, 29, y, 72, y + 5, 77, y + 26, 54, y + 42, 7, y + 38); line(0x66385E6D, 2, 4, y + 39, 29, y + 32, 56, y + 42, 77, y + 30); } if (w === 'waterfall') { for (let i = 0; i < 7; i++) oval(0xFF547B4F, 4 + i * 4, 48 + i % 3 * 4, 10, 6); line(0xCCD9F4ED, 1.5, 60, 12, 58, 29, 64, 42, 61, 61); } else for (let i = 0; i < 3; i++) oval(0xC2F4F9F3, 8 + i * 20, 83 - i % 2 * 7, 27, 14); }
      else {
        for (let i = 0; i < 5; i++) { const x = 6 + i * 15; line(w === 'meadow' ? 0x5789968D : 0x57243D32, 1.5, x, 0, x - 3, 21, x + 4, 51, x - 2, 83, x + 3, 111, x, 128); }
        if (w === 'meadow') { for (let i = 0; i < 8; i++) { const y = i * 16 + 4, x = i % 2 === 0 ? 1 : 53; poly(0xD1485B55, x, y, x + 23, y + 2, x + 17, y + 5, x, y + 4); } }
        else if (w === 'jungle' || w === 'lake' || w === 'rain') { const vine = [17, 0, 10, 22, 25, 42, 19, 66, 9, 90, 19, 113, 17, 128]; line(0xFF294C2C, 6, ...vine); line(0xFF94B45B, 2, ...vine); for (let i = 0; i < 4; i++) leaf(i % 2 === 0 ? 16 : 27, 17 + i * 30, w === 'jungle' ? 0xFF4F994B : 0xFF789D58, i % 2 !== 0); if (w === 'jungle') { leaf(62, 54, 0xFF3D8245, true); oval(0xFFEFAC66, 52, 74, 8, 7); oval(0xFFF3CE78, 57, 78, 7, 7); } if (w === 'rain') for (let i = 0; i < 8; i++) oval(0xCC6A8D58, 35 + i % 3 * 9, 48 + i * 5, 15, 9); }
        else if (w === 'snow') { for (const xy of [[4, 23], [43, 83]]) { oval(0xFFE7F9FA, xy[0], xy[1], 32, 10); poly(0xFFBCE4E9, xy[0] + 4, xy[1] + 4, xy[0] + 11, xy[1] + 23, xy[0] + 16, xy[1] + 5); } }
        else if (w === 'mushrooms') { for (const xy of [[6, 37], [51, 91]]) { const x = xy[0], y = xy[1]; poly(0xFFC2C5D5, x + 11, y + 4, x + 14, y + 23, x + 19, y + 23, x + 20, y + 4); oval(0xFF74C6CB, x, y, 29, 13); oval(0xFFF1FFE2, x + 7, y + 2, 4, 3); oval(0xFFF1FFE2, x + 17, y + 4, 5, 3); } }
        else if (w === 'fireflies') { for (let i = 0; i < 4; i++) star(15 + i % 2 * 46, 17 + i * 30, 0xE6E4EE9C); }
        else if (w === 'golden') { for (let i = 0; i < 4; i++) leaf(i % 2 === 0 ? 6 : 72, 17 + i * 30, 0xFFFFD875, i % 2 !== 0); star(45, 64, 0xFFFFF4BF); }
      }
    } else {
      c.save(); if (variant % 2 !== 0) { c.translate(80, 0); c.scale(-1, 1); }
      if (w === 'canyon') { poly(0x99F9CD8B, 7, 25, 27, 3, 49, 0, 37, 21, 23, 48, 0, 48); poly(0x666D3937, 49, 0, 64, 10, 72, 10, 80, 27, 80, 48, 54, 48, 59, 27); line(0xFF8B4935, 1.5, 8, 26, 37, 21, 59, 27, 76, 24); }
      else if (w === 'aurora') { poly(0xB8ECFFFF, 10, 9, 22, 19, 37, 0, 30, 48, 2, 48); poly(0x8C5BBBD4, 37, 0, 51, 17, 62, 6, 52, 48, 30, 48); line(0xD9FFFFFF, 1.5, 37, 2, 30, 46); line(0xCCE3FFFF, 1, 62, 8, 52, 46); }
      else if (w === 'bamboo') { for (const t of [[4, 1, 25], [32, 0, 27], [62, 7, 18]]) { const x = t[0], y = t[1], width = t[2]; oval(0xFFE1E6A4, x, y, width, 10); oval(0xFF385D34, x + 4, y + 2, width - 8, 5); line(0x99E1F2A2, 2, x + 3, y + 10, x + 3, 48); } }
      else if (w === 'waterfall' || w === 'islands') { poly(0x73EEF4DA, 0, 26, 28, 1, 50, 3, 33, 29, 4, 48); poly(0x40345D6F, 50, 3, 79, 25, 64, 48, 33, 29); if (w === 'islands') { for (const x of [2, 24, 47]) oval(0xBFF2F8F7, x, 9, 30, 14); } else for (const x of [3, 13, 23]) oval(0xFF668B55, x, 22, 16, 9); }
      else if (w === 'mushrooms') { oval(0xFF7BC8CD, -2, -1, 85, 29); for (const xy of [[17, 9], [37, 4], [58, 12]]) oval(0xFFDBF5DC, xy[0], xy[1], 9, 6); line(0xFFD9C3E5, 2, 11, 26, 35, 29, 66, 25); }
      else {
        oval(w === 'snow' ? 0xFFEEF9F7 : w === 'fireflies' ? 0xFF8EAB9B : 0xFFDBBA7E, 3, 2, 74, 24);
        strokeP(c, ovalPath(16, 7, 48, 13), col(0x8C7B6649), 1.2); strokeP(c, ovalPath(30, 10, 20, 7), col(0x8C7B6649), 1.2);
        if (w === 'snow') poly(0xFFF4FFFF, 4, 17, 15, 16, 19, 33, 26, 19, 43, 20, 51, 31, 56, 17, 76, 16, 77, 7, 40, -2, 9, 6);
        else if (w === 'jungle' || w === 'rain' || w === 'lake') { leaf(3, 30, 0xFF54894E, false); leaf(74, 27, 0xFF7AA357, true); }
        else if (w === 'golden') leaf(5, 30, 0xFFF4CB66, false);
      }
      c.restore();
    }
    fill(0x2EFFFFFF, 1, 0, 2, 128); fill(0x2E000000, 76, 0, 4, 128);
    save(`tile-${w}-${isCap ? 'cap' : 'body'}-${variant}`, c);
  }
  for (const w of ['meadow', 'lake', 'rain', 'snow', 'aurora', 'bamboo', 'jungle', 'waterfall', 'canyon', 'mushrooms', 'fireflies', 'islands', 'golden']) for (let v = 0; v < 2; v++) { biome(w, false, v); biome(w, true, v); }

  // ---------- ArtStore.wing ----------
  function simpleWing(id) {
    const colors = { 'wings-sunset': [0xFFFFE667, 0xFFFF527F, 0xFF8F355D], 'wings-autumn': [0xFFFFF476, 0xFFFF8B2F, 0xFF864425], 'wings-ice': [0xFFF2FFFF, 0xFF4BCFF4, 0xFF2876B4], 'wings-star': [0xFFF3D6FF, 0xFFA65CF4, 0xFF5D328E], 'wings-gold': [0xFFFFF9C2, 0xFFFFB52E, 0xFF9A5B14] }[id] || [0xFFC2FF5C, 0xFF29B65C, 0xFF23543C];
    const c = make(576, 432, 3);
    for (let mirror = 0; mirror < 2; mirror++) {
      c.save(); if (mirror === 1) { c.translate(192, 0); c.scale(-1, 1); }
      const w = new Path2D(); w.moveTo(83, 91); w.bezierCurveTo(64, 53, 34, 20, 19, 25); w.bezierCurveTo(3, 18, 1, 34, 6, 48); w.bezierCurveTo(9, 63, 16, 73, 27, 78); w.bezierCurveTo(10, 76, 9, 89, 19, 100); w.bezierCurveTo(35, 123, 68, 113, 83, 91); w.closePath();
      c.lineCap = 'butt';
      fillP(c, w, lin(c, 20, 25, 75, 108, [colors[0], colors[1]]));
      strokeP(c, w, col(0xE0FFFFFF), 8); strokeP(c, w, col(colors[2]), 3.8);
      c.lineCap = 'round';
      for (const tip of [[20, 39], [17, 57], [31, 93]]) { const v = new Path2D(); v.moveTo(75, 94); v.quadraticCurveTo(47, tip[1] + 5, tip[0], tip[1]); strokeP(c, v, col(0x9EFFFFFF), 2.7); }
      if (id === 'wings-ice' || id === 'wings-star' || id === 'wings-gold') fillP(c, polyPath([25, 43, 28, 48, 33, 51, 28, 54, 25, 59, 22, 54, 17, 51, 22, 48]), col(0xE6FFFFFF));
      c.restore();
    }
    save(id, c);
  }
  ['wings-leaf', 'wings-sunset', 'wings-autumn', 'wings-ice', 'wings-star', 'wings-gold'].forEach(simpleWing);

  // ---------- WardrobeArt ----------
  function wardrobe(id) {
    const wing = id.startsWith('wings-'), trail = id.startsWith('trail-');
    const c = make((trail ? 64 : wing ? 192 : 128) * 3, (trail ? 64 : 144) * 3, 3); c.lineCap = 'round'; c.lineJoin = 'round';
    const poly = (...v) => polyPath(v);
    const fill = (q, color) => fillP(c, q, col(color));
    const stroke = (q, color, width) => strokeP(c, q, col(color), width);
    const line = (color, width, ...v) => stroke(pathOf(v), color, width);
    const oval = (color, x, y, w, h) => fillP(c, ovalPath(x, y, w, h), col(color));
    const gradient = (q, colors, x, y, ex, ey) => fillP(c, q, lin(c, x, y, ex, ey, colors));
    const opaque = v => (v | 0xFF000000) >>> 0;
    const painted = (q, hi, low, edge) => { gradient(q, [opaque(hi), opaque(low)], 14, 7, 52, 58); stroke(q, 0xF2FFFFFF, 6); stroke(q, opaque(edge), 2.7); };
    const star = (x, y, s) => poly(x, y - s, x + s * .3, y - s * .3, x + s, y, x + s * .3, y + s * .3, x, y + s, x - s * .3, y + s * .3, x - s, y, x - s * .3, y - s * .3);
    const round = (x, y, w, h, r) => { const q = new Path2D(); q.roundRect(x, y, w, h, r); return q; };
    const WHITE = 0xFFFFFFFF;
    if (wing) {
      for (let mirror = 0; mirror < 2; mirror++) {
        c.save(); if (mirror === 1) { c.translate(192, 0); c.scale(-1, 1); }
        const w = new Path2D(); w.moveTo(86, 96);
        if (id === 'wings-dragon') { w.lineTo(29, 15); w.lineTo(8, 23); w.quadraticCurveTo(31, 39, 19, 60); w.quadraticCurveTo(37, 57, 38, 80); w.quadraticCurveTo(56, 78, 61, 109); w.closePath(); gradient(w, [0xFFB7FF70, 0xFF1DD59B, 0xFF197281], 14, 18, 84, 108); stroke(w, 0xFFF0FFE0, 8); stroke(w, 0xFF245D50, 3.8); for (const xy of [[29, 17], [19, 60], [38, 80]]) line(0xCCE2F2B7, 2, 83, 95, xy[0], xy[1]); }
        else if (id === 'wings-butterfly') { w.bezierCurveTo(57, -3, -4, -2, 9, 29); w.bezierCurveTo(8, 58, 20, 66, 36, 67); w.bezierCurveTo(6, 61, 4, 102, 22, 107); w.bezierCurveTo(55, 136, 76, 105, 86, 96); w.closePath(); gradient(w, [0xFFFFB7E1, 0xFFED58B8, 0xFF7645B5], 18, 22, 86, 110); stroke(w, 0xFFFFF3FA, 8); stroke(w, 0xFF57306A, 3.8); oval(0xFFFCECD2, 22, 30, 22, 28); oval(0xFFA26AA3, 28, 37, 10, 14); oval(0xFFF5DBCF, 34, 85, 14, 15); for (let i = 0; i < 4; i++) oval(0xFFFFF0DF, 13 + i * 7, 23 + i * 12, 4, 4); }
        else { w.bezierCurveTo(66, 45, 30, 11, 10, 21); w.bezierCurveTo(2, 53, 11, 66, 28, 72); w.lineTo(16, 95); w.lineTo(36, 87); w.lineTo(37, 113); w.lineTo(59, 100); w.closePath(); gradient(w, [0xFF7DFFD5, 0xFF4ABCF1, 0xFFB377FF], 20, 22, 80, 110); stroke(w, 0xFFE5FFFF, 8); stroke(w, 0xFF4A4B94, 3.8); for (let i = 0; i < 3; i++) line(0xB3E4FFEB, 2, 80, 96, 22 + i * 12, 34 + i * 21); fill(star(25, 43, 7), 0xFFF2FFE7); fill(star(45, 85, 5), 0xFFF0F0FF); }
        c.restore();
      }
    } else if (trail) {
      switch (id) {
        case 'trail-leaf': { const leaf = new Path2D(); leaf.moveTo(10, 52); leaf.bezierCurveTo(0, 17, 31, 5, 54, 9); leaf.bezierCurveTo(62, 42, 31, 63, 10, 52); leaf.closePath(); painted(leaf, 0xF0FC80, 0x25BC63, 0x286648); line(0xFFFFF9B0, 4, 10, 55, 43, 23); line(0xFF438748, 2.3, 24, 42, 22, 27); line(0xFF438748, 2.3, 32, 34, 45, 35); break; }
        case 'trail-bubble': for (const t of [[7, 17, 38], [36, 7, 20], [40, 43, 13]]) { const x = t[0], y = t[1], d = t[2]; painted(ovalPath(x, y, d, d), 0xD7FFFF, 0x4AAFE7, 0x286497); line(0xFFFFFFFF, 3, x + d * .27, y + d * .33, x + d * .38, y + d * .22); } break;
        case 'trail-heart': { const h = new Path2D(); h.moveTo(32, 54); h.bezierCurveTo(4, 39, 3, 29, 8, 18); h.bezierCurveTo(13, 5, 28, 8, 32, 18); h.bezierCurveTo(36, 8, 51, 5, 56, 18); h.bezierCurveTo(63, 29, 59, 39, 32, 54); h.closePath(); painted(h, 0xFF9FC6, 0xF32867, 0x9E2453); line(0xFFFFF4FA, 4, 14, 23, 19, 17, 24, 18); break; }
        case 'trail-snow': for (let i = 0; i < 6; i++) { const a = i * Math.PI / 3, dx = Math.cos(a), dy = Math.sin(a); line(0xFFF4FFFF, 9, 32, 32, 32 + dx * 24, 32 + dy * 24); line(0xFF268EC9, 5, 32, 32, 32 + dx * 24, 32 + dy * 24); line(0xFFB5FFFF, 2.5, 32, 32, 32 + dx * 24, 32 + dy * 24); for (const sign of [-1, 1]) { line(0xFFF1FFFF, 6, 32 + dx * 20, 32 + dy * 20, 32 + dx * 15 - dy * 7 * sign, 32 + dy * 15 + dx * 7 * sign); line(0xFF3AB7DE, 2.5, 32 + dx * 20, 32 + dy * 20, 32 + dx * 15 - dy * 7 * sign, 32 + dy * 15 + dx * 7 * sign); } } painted(star(32, 32, 8), 0xFFFFFF, 0xE1FFFF, 0x3795C9); break;
        case 'trail-comet': painted(poly(5, 12, 49, 22, 58, 42, 38, 48), 0x76FCFF, 0x4089EB, 0x316CA6); line(0xFFD8FFFF, 4, 10, 22, 35, 31); painted(star(43, 36, 17), 0xFFF9CC, 0xFFD248, 0xB57B28); fill(star(43, 36, 8), WHITE); break;
        case 'trail-petals': for (let i = 0; i < 5; i++) { const a = i * Math.PI * 2 / 5 - Math.PI / 2, x = 22 + Math.cos(a) * 15, y = 22 + Math.sin(a) * 15; painted(ovalPath(x, y, 20, 20), 0xFFACDE, 0xF04C94, 0xA8306B); } oval(0xFFFFD13A, 23, 23, 18, 18); oval(WHITE, 27, 26, 5, 5); break;
        case 'trail-prism': for (const m of [[18, 19, 13, 0xFFE2FB, 0xEF4CAA, 0xA52D76], [43, 36, 17, 0xD3FFFF, 0x37CCE6, 0x237EAB], [19, 49, 10, 0xFFF8B4, 0xFFC642, 0xA66C23]]) { painted(star(m[0], m[1], m[2]), m[3], m[4], m[5]); fill(star(m[0], m[1], m[2] * .36), WHITE); } break;
        case 'trail-spark': for (const m of [[40, 24, 19], [17, 44, 12], [15, 15, 8]]) { painted(star(m[0], m[1], m[2]), 0xFFFBD0, 0xFFAE2B, 0xB8521F); fill(star(m[0], m[1], m[2] * .4), WHITE); } break;
        default: painted(star(32, 32, 25), 0xFFF9BD, 0xFFC44C, 0x9D5DD6); fill(star(32, 32, 11), WHITE);
      }
    } else if (id.startsWith('apple-')) {
      line(0xFF69482B, 8, 61, 42, 64, 21, 72, 10);
      const leaf = new Path2D(); leaf.moveTo(65, 30); leaf.bezierCurveTo(74, 12, 93, 8, 110, 15); leaf.bezierCurveTo(105, 39, 83, 44, 65, 30); leaf.closePath(); gradient(leaf, [0xFFC9EE81, 0xFF479353], 80, 13, 94, 39); stroke(leaf, 0xFF3C7750, 2); line(0xFFE6F8BD, 2, 70, 30, 101, 19);
      const body = new Path2D(); body.moveTo(64, 45); body.bezierCurveTo(40, 22, 15, 38, 13, 57); body.bezierCurveTo(4, 80, 17, 114, 34, 126); body.bezierCurveTo(48, 139, 58, 133, 65, 131); body.bezierCurveTo(84, 142, 94, 129, 99, 119); body.bezierCurveTo(112, 104, 121, 82, 116, 65); body.bezierCurveTo(113, 30, 86, 25, 64, 45); body.closePath();
      const jade = id === 'apple-jade', candy = id === 'apple-candy', gold = id === 'apple-gold';
      const colors = jade ? [0xFFC2F08A, 0xFF1EBC8A, 0xFF1C636B] : candy ? [0xFFFFE9EF, 0xFFF45D9C, 0xFFAA387D] : gold ? [0xFFFFF8C4, 0xFFFFC53A, 0xFFD9861F] : [0xFFFFF0A0, 0xFFFF9C32, 0xFFDC485C];
      gradient(body, colors, 27, 39, 101, 131); c.save(); c.clip(body);
      if (jade) { for (let row = 0; row < 5; row++) for (let cl = 0; cl < 4; cl++) { const x = cl * 11 + 17 + row % 2 * 5, y = row * 13 + 47; line(0x80DDF4B2, 1.2, x - 4, y, x, y + 4, x + 4, y); } fill(star(43, 55, 7), 0xFFDDF3B1); }
      else if (candy) { for (let i = -2; i < 6; i++) { const x = i * 24; fill(poly(x, 32, x + 9, 32, x + 54, 138, x + 44, 138), 0x80FFF5DB); } for (let i = 0; i < 5; i++) oval(0xFFF4C75F, 22 + i % 2 * 15, 61 + i * 12, 3, 6); }
      else if (gold) { fill(poly(-10, 70, 60, 30, 78, 30, 8, 70), 0x59FFFFFF); fill(poly(20, 140, 110, 78, 122, 78, 32, 140), 0x40FFFFFF); fill(star(40, 60, 9), 0xFFFFFDF0); fill(star(102, 112, 6), 0xFFFFFDF0); fill(star(28, 104, 4), 0xFFFFFDF0); }
      else { for (let i = 0; i < 6; i++) { const a = i * Math.PI / 3; line(0xFFFFF3CA, 2, 34 + Math.cos(a) * 9, 62 + Math.sin(a) * 9, 34 + Math.cos(a) * 13, 62 + Math.sin(a) * 13); } oval(0xFFFFF2C4, 28, 56, 12, 12); for (let i = 0; i < 3; i++) line(0x80FAD396, 2, 18, 100 + i * 7, 36, 97 + i * 7, 52, 103 + i * 7); }
      c.restore(); stroke(body, jade ? 0xFF317A68 : candy ? 0xFFA44C77 : gold ? 0xFFA86A1C : 0xFFB66F3B, 3.6);
      const shine = new Path2D(); shine.moveTo(21, 65); shine.bezierCurveTo(24, 50, 34, 43, 45, 44); stroke(shine, 0x80FFFFFF, 7);
      for (const x of [73, 94]) { oval(0xFF4B3437, x - 5, 76, 10, 15); oval(0xFFFFFBE9, x - 3, 78, 4, 5); }
      const smile = new Path2D(); smile.moveTo(79, 97); smile.quadraticCurveTo(85, 104, 91, 96); stroke(smile, 0xFF6B3A42, 2.8); oval(0xCCFFC1B3, 61, 94, 9, 5); oval(0xCCFFC1B3, 99, 93, 8, 5);
    } else {
      switch (id) {
        case 'hat-safari': oval(0xFF816540, 13, 36, 102, 18); gradient(round(31, 15, 66, 34, 15), [0xFFFAE3A1, 0xFFC29E59], 42, 14, 83, 49); fill(poly(30, 34, 97, 34, 97, 43, 30, 43), 0xFF6D7850); oval(0xFFE6C57B, 15, 37, 98, 10); oval(0xFF77613D, 68, 27, 3, 3); oval(0xFF77613D, 78, 27, 3, 3); break;
        case 'hat-headphones': case 'hat-earmuffs': { const cold = id === 'hat-earmuffs'; const arch = new Path2D(); arch.moveTo(14, 71); arch.bezierCurveTo(10, 7, 114, 7, 113, 71); stroke(arch, cold ? 0xFFBAA7CE : 0xFF324658, 8); for (const x of [6, 106]) { const pad = round(x, 59, 16, 27, 8); gradient(pad, cold ? [0xFFEDF6FF, 0xFFBED7ED] : [0xFF68D3C8, 0xFF3899A8], x, 59, x + 16, 85); stroke(pad, cold ? 0xFF9FB6CF : 0xFF31566E, 2); if (cold) for (let i = 0; i < 4; i++) oval(0xFFF8FFFF, x - 1, 61 + i * 5, 6, 7); else line(0xFFBAFFF4, 2, x + 5, 65, x + 5, 79); } break; }
        case 'hat-flowers': { const g = new Path2D(); g.moveTo(17, 44); g.quadraticCurveTo(65, 17, 112, 43); stroke(g, 0xFF50864D, 5); const xs = [26, 46, 67, 89, 106]; for (let i = 0; i < xs.length; i++) { const x = xs[i], y = 29 + Math.abs(x - 65) * .19; for (let n = 0; n < 5; n++) { const a = n * Math.PI * 2 / 5; oval(i % 2 === 0 ? 0xFFFF6FAE : 0xFFFFF3A4, x + Math.cos(a) * 6 - 5, y + Math.sin(a) * 6 - 5, 10, 10); } oval(0xFFD18A19, x - 3, y - 3, 6, 6); } break; }
        case 'hat-laurel': { const arc = new Path2D(); arc.moveTo(19, 47); arc.quadraticCurveTo(64, 20, 110, 46); stroke(arc, 0xFF8A6A1E, 3); for (let i = 0; i < 9; i++) { const t = i / 8, x = 19 + 91 * t, y = 47 - 54 * t * (1 - t) - (t - .5) * 1, lean = (t - .5) * 2; c.save(); c.translate(x, y - 5); c.rotate(lean * .9); const leafShape = ovalPath(-5, -9, 10, 18); gradient(leafShape, [0xFFFFF3A8, 0xFFE9B63A], -5, -9, 5, 9); stroke(leafShape, 0xFF9A7420, 1.6); c.restore(); } fill(star(64, 22, 7), 0xFFFFFBE0); break; }
        case 'hat-halo': { const halo = ovalPath(34, 10, 68, 18); stroke(halo, 0x40CDB6EF, 9); stroke(halo, 0xFFFFD83D, 5); fill(star(36, 16, 6), 0xFFFFF2CC); fill(star(93, 13, 5), 0xFFDCD5FF); break; }
      }
    }
    save(id, c);
  }
  ['apple-gold', 'hat-laurel', 'trail-spark', 'apple-jade', 'apple-candy', 'apple-sunset', 'hat-safari', 'hat-headphones', 'hat-flowers', 'hat-earmuffs', 'hat-halo', 'wings-dragon', 'wings-butterfly', 'wings-aurora',
    'trail-leaf', 'trail-bubble', 'trail-heart', 'trail-snow', 'trail-star', 'trail-comet', 'trail-petals', 'trail-prism'].forEach(wardrobe);

  // ---------- WorldArt glyphs, mist and beam ----------
  for (const key of Object.keys(glyphData)) {
    const c = make(96, 96, 1.5); c.lineJoin = 'round'; c.lineCap = 'round';
    for (const s of glyphData[key]) {
      const q = new Path2D(); s.points.forEach((p, j) => j === 0 ? q.moveTo(p[0], p[1]) : q.lineTo(p[0], p[1])); if (s.closed) q.closePath();
      for (const ink of ['fill', 'stroke']) if (s[ink] != null) { const k = s[ink], css = `rgba(${Math.trunc(k[0] * 255)},${Math.trunc(k[1] * 255)},${Math.trunc(k[2] * 255)},${Math.trunc(k[3] * 255) / 255})`; if (ink === 'fill') fillP(c, q, css); else strokeP(c, q, css, s.width); }
    }
    if (key === 'ripple' || key === 'butterfly') { c.setTransform(1, 0, 0, 1, 0, 0); c.globalCompositeOperation = 'source-in'; c.fillStyle = '#fff'; c.fillRect(0, 0, 96, 96); }
    save('glyph-' + key, c);
  }
  { const c = make(256, 64, 4, 1); const g = c.createRadialGradient(32, 32, 0, 32, 32, 32); g.addColorStop(0, 'rgba(255,255,255,1)'); g.addColorStop(.45, col(0xA0FFFFFF)); g.addColorStop(1, 'rgba(255,255,255,0)'); c.fillStyle = g; c.beginPath(); c.arc(32, 32, 32, 0, Math.PI * 2); c.fill(); save('fx-mist', c); }
  { const c = make(32, 192, 1); const g = c.createLinearGradient(0, 0, 0, 192); g.addColorStop(0, 'rgba(255,255,255,0)'); g.addColorStop(.3, 'rgba(255,255,255,1)'); g.addColorStop(1, 'rgba(255,255,255,0)'); fillP(c, polyPath([13, 0, 19, 0, 32, 192, 0, 192]), g); save('fx-beam', c); }

  // Distant bird of the scenery layer: the Android build strokes this path per frame; here it is a white sprite
  // covering x in [-w/2, w/2] and y in [-h, h/2] around the bird position, stretched and tinted at runtime.
  { const c = make(96, 96, 1); c.lineCap = 'round'; c.lineJoin = 'round'; const X = v => 48 + v * 84, Y = v => 6 + (v + 1) / 1.5 * 84; const q = new Path2D(); q.moveTo(X(-.5), Y(-.5)); q.quadraticCurveTo(X(-.25), Y(-1), X(0), Y(.5)); q.quadraticCurveTo(X(.25), Y(-1), X(.5), Y(-.5)); strokeP(c, q, '#fff', 8); save('glyph-bird', c); }

  // ---------- UI icons and shapes (new for the Unity port; white, tinted at runtime) ----------
  function icon(name, draw) { const c = make(96, 96, 4); c.lineCap = 'round'; c.lineJoin = 'round'; c.fillStyle = '#fff'; c.strokeStyle = '#fff'; draw(c); save('icon-' + name, c); }
  icon('play', c => { c.beginPath(); c.moveTo(7, 4.5); c.lineTo(19.5, 12); c.lineTo(7, 19.5); c.closePath(); c.lineWidth = 2; c.fill(); c.stroke(); });
  icon('pause', c => { c.beginPath(); c.roundRect(6, 4.5, 4.2, 15, 1.4); c.roundRect(13.8, 4.5, 4.2, 15, 1.4); c.fill(); });
  icon('close', c => { c.lineWidth = 2.6; c.beginPath(); c.moveTo(6.5, 6.5); c.lineTo(17.5, 17.5); c.moveTo(17.5, 6.5); c.lineTo(6.5, 17.5); c.stroke(); });
  icon('check', c => { c.lineWidth = 2.8; c.beginPath(); c.moveTo(4.5, 12.8); c.lineTo(9.6, 17.6); c.lineTo(19.5, 6.6); c.stroke(); });
  icon('prev', c => { c.lineWidth = 2.8; c.beginPath(); c.moveTo(14.5, 5); c.lineTo(8, 12); c.lineTo(14.5, 19); c.stroke(); });
  icon('next', c => { c.lineWidth = 2.8; c.beginPath(); c.moveTo(9.5, 5); c.lineTo(16, 12); c.lineTo(9.5, 19); c.stroke(); });
  icon('gear', c => { c.translate(12, 12); c.beginPath(); const n = 8; for (let i = 0; i < n; i++) { const a = i * Math.PI * 2 / n, w = .2; c.lineTo(Math.cos(a - w) * 9.4, Math.sin(a - w) * 9.4); c.lineTo(Math.cos(a + w) * 9.4, Math.sin(a + w) * 9.4); c.lineTo(Math.cos(a + Math.PI / n - w * .55) * 7, Math.sin(a + Math.PI / n - w * .55) * 7); c.lineTo(Math.cos(a + Math.PI / n + w * .55) * 7, Math.sin(a + Math.PI / n + w * .55) * 7); } c.closePath(); c.moveTo(3.4, 0); c.arc(0, 0, 3.4, 0, Math.PI * 2, true); c.fill('evenodd'); });
  // Rounded shapes for 9-slicing: a 64px-radius disc and a ring, each with a 2px stretchable centre.
  { const c = make(130, 130, 1); c.fillStyle = '#fff'; c.beginPath(); c.roundRect(0, 0, 130, 130, 64); c.fill(); save('ui-round', c); }
  { const c = make(130, 130, 1); c.strokeStyle = '#fff'; c.lineWidth = 5.4; c.beginPath(); c.roundRect(2.7, 2.7, 124.6, 124.6, 61.3); c.stroke(); save('ui-ring', c); }

  // ---------- UI skin "juicy arcade": 9-slice plates with a dark outline, a thicker dark foot, an inner bottom
  // shade and a top gloss band, plus a soft shadow ----------
  // Geometry shared with Ui.cs: the 130x130 body (64px corners) sits at (24, 20). The outline reaches 10px around
  // it and FOOT px more below; 30px under that are left for the shadow. Borders: left/right 88, top 84,
  // bottom 64 + FOOT + 30.
  const FOOT = 24, OUT = 10;
  function plate(name, o) {
    const W = 178, H = 20 + 130 + FOOT + 30, c = make(W, H, 1), drop = o.flat ? 0 : FOOT - OUT, line = o.outline || '#3A2414';
    const body = dy => { c.beginPath(); c.roundRect(24, 20 + dy, 130, 130, 64); };
    const rim = () => { c.beginPath(); c.roundRect(24 - OUT, 20 - OUT, 130 + 2 * OUT, 130 + 2 * OUT + drop, 64 + OUT); };
    c.save(); c.shadowColor = o.shadow || 'rgba(30,18,8,.34)'; c.shadowBlur = 11; c.shadowOffsetY = 6; c.fillStyle = line; rim(); c.fill(); c.restore();
    c.fillStyle = line; rim(); c.fill();
    c.save(); body(0); c.clip();
    if (o.shade) { c.fillStyle = o.shade; c.fillRect(0, 0, W, H); }
    const g = c.createLinearGradient(0, 20, 0, 150 - (o.shade ? 15 : 0)); g.addColorStop(0, o.top); g.addColorStop(1, o.bottom);
    c.fillStyle = g; body(o.shade ? -15 : 0); c.fill();
    if (o.gloss) { c.globalCompositeOperation = 'source-atop'; c.fillStyle = 'rgba(255,255,255,' + o.gloss + ')'; c.beginPath(); c.roundRect(24, 20, 130, 130, 64); c.roundRect(24, 20 + 11, 130, 130, 64); c.fill('evenodd'); }
    c.restore();
    if (o.inner) { c.strokeStyle = o.inner; c.lineWidth = 7; c.beginPath(); c.roundRect(27.5, 23.5, 123, 123, 60.5); c.stroke(); }
    save(name, c);
  }
  plate('ui-btn-green', { top: '#9FEC42', bottom: '#43BB20', shade: '#2C8E14', gloss: .5 });
  plate('ui-btn-yellow', { top: '#FFE680', bottom: '#FFB730', shade: '#E08A12', gloss: .65 });
  plate('ui-btn-blue', { top: '#74D6FF', bottom: '#2E9EF2', shade: '#1C73C4', gloss: .55 });
  plate('ui-btn-red', { top: '#FF8E70', bottom: '#F0433D', shade: '#B8262A', gloss: .5 });
  plate('ui-btn-cream', { top: '#FFFFFF', bottom: '#FFF0CC', shade: '#E3C88F', gloss: 0 });
  plate('ui-btn-mint', { top: '#F4FCE8', bottom: '#D4EEB8', shade: '#A8D184', gloss: 0 });
  plate('ui-panel', { top: '#FFFAE8', bottom: '#FFEABC', inner: '#FFFFFF' });
  plate('ui-card', { top: '#FFFFFF', bottom: '#FFFDF6', inner: '#F6ECD2', outline: '#5A3A20', shadow: 'rgba(30,18,8,.22)' });
  plate('ui-chip', { top: 'rgba(52,32,16,.80)', bottom: 'rgba(40,24,12,.80)', flat: true, shadow: 'rgba(30,18,8,.25)' });
  // A soft white glow to lift Pip off the painting on the menu.
  { const c = make(256, 256, 1); const g = c.createRadialGradient(128, 128, 0, 128, 128, 128); g.addColorStop(0, 'rgba(255,255,255,.85)'); g.addColorStop(.45, 'rgba(255,255,255,.35)'); g.addColorStop(1, 'rgba(255,255,255,0)'); c.fillStyle = g; c.fillRect(0, 0, 256, 256); save('fx-glow', c); }
  return out;
}

(async () => {
  const [glyphFile, outDir] = process.argv.slice(2);
  const glyphs = JSON.parse(fs.readFileSync(glyphFile, 'utf8'));
  fs.mkdirSync(outDir, { recursive: true });
  const browser = await chromium.launch();
  const page = await browser.newPage();
  const images = await page.evaluate(page_main, glyphs);
  for (const [name, url] of Object.entries(images)) fs.writeFileSync(path.join(outDir, name + '.png'), Buffer.from(url.split(',')[1], 'base64'));
  await browser.close();
  console.log('rendered', Object.keys(images).length, 'images to', outDir);
})();
