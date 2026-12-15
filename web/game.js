// Crystal Rush 3D - three.js port of the Unity game (CrystalRushGame.BuildWorld, CRPlayer, CROrbitCamera, CRDrone, CRSpinner, CRPad, CRCrystal).
// Game logic runs in Unity's coordinates; U(x,y,z) converts to three.js (z flipped) so the image matches Unity's left-handed view.
(() => {
const canvas = document.getElementById('game'), stage = document.getElementById('stage');
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true });
renderer.setPixelRatio(Math.min(2, window.devicePixelRatio || 1)); renderer.outputEncoding = THREE.sRGBEncoding; renderer.shadowMap.enabled = true; renderer.shadowMap.type = THREE.PCFSoftShadowMap;
const scene = new THREE.Scene();
const SKY = new THREE.Color(0.68, 0.82, 0.95).convertSRGBToLinear();
scene.background = SKY; scene.fog = new THREE.Fog(SKY, 60, 220);
const camera = new THREE.PerspectiveCamera(60, 16 / 9, .1, 400);
function resize() { const r = stage.getBoundingClientRect(); renderer.setSize(r.width, r.height, false); camera.aspect = r.width / r.height; camera.updateProjectionMatrix(); }
new ResizeObserver(resize).observe(stage); resize();
scene.add(new THREE.HemisphereLight(new THREE.Color(.62, .74, .92).convertSRGBToLinear(), new THREE.Color(.30, .32, .28).convertSRGBToLinear(), 1.1));
const sun = new THREE.DirectionalLight(new THREE.Color(1, .95, .86).convertSRGBToLinear(), 1.6);
{ const p = 48 * Math.PI / 180, y = -35 * Math.PI / 180; const d = [Math.sin(y) * Math.cos(p), -Math.sin(p), Math.cos(y) * Math.cos(p)]; sun.position.set(-d[0] * 80, -d[1] * 80, d[2] * 80); }
sun.castShadow = true; sun.shadow.mapSize.set(2048, 2048); Object.assign(sun.shadow.camera, { left: -50, right: 50, top: 50, bottom: -50, near: 1, far: 200 }); sun.shadow.bias = -.0008;
scene.add(sun); scene.add(sun.target);
const U = (x, y, z) => new THREE.Vector3(x, y, -z);

// ------------------------------------------------------------------ HUD overlay
const hud = document.createElement('div');
hud.style.cssText = 'position:absolute;inset:0;pointer-events:none;font:600 clamp(12px,1.6vw,20px)/1.3 system-ui,sans-serif;color:#fff;text-shadow:0 2px 4px rgba(0,0,0,.6)';
hud.innerHTML = `<div style="position:absolute;left:2%;top:3%" id="crH1"></div><div style="position:absolute;right:2%;top:3%;text-align:right" id="crH2"></div>
<div id="crToast" style="position:absolute;left:50%;top:16%;transform:translateX(-50%);text-align:center;font-size:clamp(13px,1.8vw,22px)"></div>
<div id="crHint" style="position:absolute;left:50%;bottom:4%;transform:translateX(-50%);opacity:.85;font-size:clamp(11px,1.3vw,16px);white-space:nowrap"></div>
<div id="crCenter" style="position:absolute;inset:0;display:flex;align-items:center;justify-content:center;background:rgba(5,10,25,.55);text-align:center"><div style="max-width:80%"><div id="crTitle" style="font-size:clamp(26px,5vw,60px);font-weight:800;letter-spacing:.02em"></div><div id="crBody" style="white-space:pre-line;margin-top:12px;font-weight:500"></div></div></div>`;
stage.appendChild(hud); document.getElementById('hint').style.display = 'none';
const $ = id => document.getElementById(id);
function center(t, b) { $('crCenter').style.display = 'flex'; $('crTitle').textContent = t; $('crBody').textContent = b; }
function hideCenter() { $('crCenter').style.display = 'none'; }
let toastUntil = 0; function toast(t) { $('crToast').textContent = t; toastUntil = performance.now() + 2600; }

// ------------------------------------------------------------------ input (keyboard, mouse look with pointer lock)
const keys = new Set(), pressed = new Set(); let mdx = 0, mdy = 0, scroll = 0, clicked = false, dragging = false, lx = 0, ly = 0;
canvas.addEventListener('keydown', e => { const k = e.key.toLowerCase(); if (!keys.has(k)) pressed.add(k); keys.add(k); if ([' ', 'arrowup', 'arrowdown'].includes(k)) e.preventDefault(); });
canvas.addEventListener('keyup', e => keys.delete(e.key.toLowerCase()));
canvas.addEventListener('mousedown', e => { clicked = true; dragging = true; lx = e.clientX; ly = e.clientY; canvas.focus(); if (state === 'play' && canvas.requestPointerLock) canvas.requestPointerLock(); });
window.addEventListener('mouseup', () => dragging = false);
window.addEventListener('mousemove', e => { if (document.pointerLockElement === canvas) { mdx += e.movementX; mdy += e.movementY; } else if (dragging) { mdx += e.clientX - lx; mdy += e.clientY - ly; lx = e.clientX; ly = e.clientY; } });
canvas.addEventListener('wheel', e => { scroll += -Math.sign(e.deltaY); e.preventDefault(); }, { passive: false });
const held = (...k) => k.some(x => keys.has(x)), down = (...k) => k.some(x => pressed.has(x));

// ------------------------------------------------------------------ audio
let ac = null; function au() { try { ac = ac || new (window.AudioContext || window.webkitAudioContext)(); } catch (e) {} return ac; }
function tone(f, d, type = 'sine', vol = .1, slide = 0, delay = 0) { const a = au(); if (!a) return; const o = a.createOscillator(), g = a.createGain(), t = a.currentTime + delay; o.type = type; o.frequency.setValueAtTime(f, t); if (slide) o.frequency.exponentialRampToValueAtTime(slide, t + d); g.gain.setValueAtTime(vol, t); g.gain.exponentialRampToValueAtTime(.001, t + d); o.connect(g).connect(a.destination); o.start(t); o.stop(t + d + .02); }
const Sfx = { jump: () => tone(380, .14, 'triangle', .1, 760), pickup: () => { tone(1046, .08, 'sine', .12); tone(1568, .18, 'sine', .1, 0, .06); }, gold: () => [784, 988, 1175, 1568].forEach((f, i) => tone(f, .14, 'triangle', .12, 0, i * .07)), bounce: () => tone(200, .35, 'sine', .18, 900), hurt: () => tone(220, .3, 'sawtooth', .12, 80), win: () => [523, 659, 784, 1047, 1319].forEach((f, i) => tone(f, .25, 'triangle', .12, 0, i * .12)), lose: () => [392, 311, 262, 196].forEach((f, i) => tone(f, .3, 'triangle', .12, 0, i * .2)), start: () => [523, 784].forEach((f, i) => tone(f, .15, 'triangle', .1, 0, i * .1)) };

// ------------------------------------------------------------------ .NET System.Random(2026) so the island layout matches the Unity build
function DotNetRandom(seed) {
  const MBIG = 2147483647, MSEED = 161803398, a = new Array(56).fill(0);
  let mj = MSEED - Math.abs(seed | 0); mj = ((mj % MBIG) + MBIG) % MBIG; a[55] = mj; let mk = 1;
  for (let i = 1; i < 55; i++) { const ii = (21 * i) % 55; a[ii] = mk; mk = mj - mk; if (mk < 0) mk += MBIG; mj = a[ii]; }
  for (let k = 1; k < 5; k++) for (let i = 1; i < 56; i++) { a[i] -= a[1 + (i + 30) % 55]; if (a[i] < 0) a[i] += MBIG; }
  let inext = 0, inextp = 21;
  return () => { if (++inext >= 56) inext = 1; if (++inextp >= 56) inextp = 1; let r = a[inext] - a[inextp]; if (r === MBIG) r--; if (r < 0) r += MBIG; a[inext] = r; return r * (1 / MBIG); };
}

// ------------------------------------------------------------------ art (CRArt colours)
const C = { Grass: [.36, .68, .33], GrassDark: [.27, .52, .27], Dirt: [.55, .40, .27], Stone: [.62, .64, .70], StoneDark: [.42, .44, .52], Wood: [.47, .32, .20], Leaf: [.22, .58, .36], Hero: [.20, .55, 1], HeroAccent: [1, .85, .25], Crystal: [.30, .95, 1], CrystalGold: [1, .80, .20], Enemy: [.90, .20, .25], Pad: [1, .75, .10], Water: [.20, .45, .75] };
const matCache = {};
function mat(c, opts = {}) { const k = c.join() + JSON.stringify(opts); if (!matCache[k]) matCache[k] = new THREE.MeshStandardMaterial(Object.assign({ color: new THREE.Color(...c).convertSRGBToLinear(), roughness: 1 - (opts.smooth ?? .3), metalness: opts.metal || 0 }, opts.emissive ? { emissive: new THREE.Color(...opts.emissive).convertSRGBToLinear() } : {}, opts.opacity ? { transparent: true, opacity: opts.opacity } : {})); return matCache[k]; }
const GEO = { box: new THREE.BoxGeometry(1, 1, 1), cyl: new THREE.CylinderGeometry(.5, .5, 2, 40), sph: new THREE.SphereGeometry(.5, 24, 16), cap: new THREE.CapsuleGeometry ? new THREE.CapsuleGeometry(.5, 1, 6, 16) : new THREE.CylinderGeometry(.5, .5, 2, 16) };
let world, solids, crystals, drones, spinners, pads, bursts;
// Unity PrimitiveType.Shape(): sizes follow Unity primitives (cube 1, sphere d=1, cylinder h=2 r=0.5)
function shape(kind, parent, pos, scale, m, collide, yawDeg = 0, cast = true) {
  const mesh = new THREE.Mesh(GEO[kind], m); mesh.position.copy(U(...pos)); mesh.scale.set(...scale); mesh.rotation.y = -yawDeg * Math.PI / 180;
  mesh.castShadow = cast; mesh.receiveShadow = true; parent.add(mesh);
  if (collide) {
    if (kind === 'box') solids.push({ type: 'box', x: pos[0], z: pos[2], hx: scale[0] / 2, hz: scale[2] / 2, bot: pos[1] - scale[1] / 2, top: pos[1] + scale[1] / 2, yaw: yawDeg * Math.PI / 180 });
    else if (kind === 'cyl') solids.push({ type: 'cyl', x: pos[0], z: pos[2], r: Math.max(scale[0], scale[2]) / 2, bot: pos[1] - scale[1], top: pos[1] + scale[1] });
    else solids.push({ type: 'cyl', x: pos[0], z: pos[2], r: Math.min(scale[0], scale[2]) / 2 * .9, bot: pos[1] - scale[1] / 2, top: pos[1] + scale[1] / 2 * .8 });
  }
  return mesh;
}

// ------------------------------------------------------------------ world (CrystalRushGame.BuildWorld)
const IslandRadius = 38, SPAWN = [0, .2, -30], TimeLimit = 180, GoldBonus = 10, StartLives = 3;
function buildWorld() {
  if (world) scene.remove(world);
  world = new THREE.Group(); scene.add(world); solids = []; crystals = []; drones = []; spinners = []; pads = []; bursts = [];
  const rng = DotNetRandom(2026), R = (a, b) => a + rng() * (b - a);
  const sea = shape('cyl', world, [0, -3, 0], [400, .05, 400], mat(C.Water, { smooth: .92, metal: .1, opacity: .92 }), false, 0, false); sea.castShadow = false;
  shape('cyl', world, [0, -2.23, 0], [IslandRadius * 2 + 1.5, 2.2, IslandRadius * 2 + 1.5], mat(C.Dirt, { smooth: .15 }), true);
  shape('cyl', world, [0, -.5, 0], [IslandRadius * 2, .5, IslandRadius * 2], mat(C.Grass, { smooth: .2 }), true);
  for (let i = 0; i < 18; i++) { const a = R(0, Math.PI * 2), r = R(6, IslandRadius - 6), s = R(4, 9); shape('cyl', world, [Math.cos(a) * r, .02, Math.sin(a) * r], [s, .01, s], mat(C.GrassDark, { smooth: .2 }), false, 0, false); }
  shape('cyl', world, [SPAWN[0], .1, SPAWN[2]], [4, .1, 4], mat(C.Stone, { smooth: .35 }), true);
  const stone = mat(C.Stone, { smooth: .3 }), stoneDark = mat(C.StoneDark, { smooth: .3 });
  for (let i = 0; i < 10; i++) {
    const a = (-90 + i * 36) * Math.PI / 180, h = 1.1 + i * 1.15, p = [Math.cos(a) * 6.5, h / 2, Math.sin(a) * 6.5];
    shape('box', world, p, [3, h, 3], i % 2 === 0 ? stone : stoneDark, true, -i * 36);
    if (i % 2 === 1) addCrystal([p[0], h + 1, p[2]], false);
  }
  const towerTop = 13;
  shape('box', world, [0, towerTop / 2, 0], [4.5, towerTop, 4.5], stoneDark, true);
  shape('box', world, [0, towerTop + .15, 0], [5.2, .3, 5.2], stone, true);
  addCrystal([0, towerTop + 1.4, 0], true); addCrystal([1.6, towerTop + 1, 1.6], false); addCrystal([-1.6, towerTop + 1, -1.6], false);
  for (let q = 0; q < 4; q++) {
    const a = (45 + q * 90) * Math.PI / 180, dir = [Math.cos(a), 0, Math.sin(a)];
    makePad([dir[0] * 23, 0, dir[2] * 23]);
    const plat = [dir[0] * 18.5, 8, dir[2] * 18.5];
    shape('box', world, plat, [4.5, .6, 4.5], mat(C.Wood, { smooth: .25 }), true);
    shape('box', world, [plat[0], plat[1] + .32, plat[2]], [4.3, .06, 4.3], mat(C.Grass, { smooth: .2 }), false);
    addCrystal([plat[0], plat[1] + 1.4, plat[2]], true); addCrystal([plat[0] + 1.3, plat[1] + 1, plat[2]], false); addCrystal([plat[0] - 1.3, plat[1] + 1, plat[2]], false);
  }
  for (let i = 0; i < 6; i++) { const a = (i * 60 + 30) * Math.PI / 180; addCrystal([Math.cos(a) * 13.5, 1, Math.sin(a) * 13.5], false); }
  for (let i = 0; i < 9; i++) { const a = (i * 40 + 10) * Math.PI / 180; addCrystal([Math.cos(a) * 30, 1, Math.sin(a) * 30], false); }
  for (let i = 0; i < 3; i++) {
    const a = (100 + i * 120) * Math.PI / 180, c = [Math.cos(a) * 33, 0, Math.sin(a) * 33];
    const yaw = Math.atan2(Math.cos(a), Math.sin(a)) * 180 / Math.PI;          // LookRotation(dir) yaw in Unity degrees
    const local = (lx, ly, lz) => { const y = yaw * Math.PI / 180; return [c[0] + lx * Math.cos(y) + lz * Math.sin(y), ly, c[2] - lx * Math.sin(y) + lz * Math.cos(y)]; };
    shape('box', world, local(-2.2, 2, 0), [1.2, 4, 1.2], stoneDark, true, yaw);
    shape('box', world, local(2.2, 2, 0), [1.2, 4, 1.2], stoneDark, true, yaw);
    shape('box', world, local(0, 4.4, 0), [5.8, .9, 1.4], stone, true, yaw);
    addCrystal([c[0], 1, c[2]], false);
  }
  const trunk = mat(C.Wood, { smooth: .2 }), leaf = mat(C.Leaf, { smooth: .25 }), leaf2 = mat(C.GrassDark, { smooth: .25 });
  let trees = 0, guard = 0;
  while (trees < 26 && guard++ < 500) {
    const a = R(0, Math.PI * 2), r = R(10, IslandRadius - 3), p = [Math.cos(a) * r, 0, Math.sin(a) * r];
    if (blocked(p, 3.2)) continue;
    const s = R(.8, 1.4);
    shape('cyl', world, [p[0], 1.4 * s, p[2]], [.5 * s, 1.4 * s, .5 * s], trunk, true);
    shape('sph', world, [p[0], 3.4 * s, p[2]], [2.6 * s, 2.2 * s, 2.6 * s], trees % 2 === 0 ? leaf : leaf2, false);
    shape('sph', world, [p[0] + .5 * s, 4.4 * s, p[2] + .2 * s], [1.6 * s, 1.4 * s, 1.6 * s], leaf, false);
    trees++;
  }
  const rock = mat(C.Stone, { smooth: .15 }); let rocks = 0; guard = 0;
  while (rocks < 14 && guard++ < 400) {
    const a = R(0, Math.PI * 2), r = R(9, IslandRadius - 2), p = [Math.cos(a) * r, .2, Math.sin(a) * r];
    if (blocked(p, 2.5)) continue;
    const sc = [R(1.2, 2.4), R(.8, 1.5), R(1.2, 2.2)];
    shape('sph', world, p, sc, rock, true, R(0, 360)); rocks++;
  }
  makeSpinner([13.5, 0, -8], 4.5, 75); makeSpinner([-13.5, 0, 8], 4.5, -65);
  makeDrone([0, 1.3, 0], 13.5, 0); makeDrone([0, 1.3, 0], 13.5, Math.PI); makeDrone([18, 1.3, 18], 6, 1); makeDrone([-20, 1.3, -16], 6, 2); makeDrone([0, 1.3, 0], 29, 1.5);
  makePlayer();
  total = crystals.length;
}
function blocked(p, clear) {
  const m = Math.hypot(p[0], p[2]);
  if (m < 10) return true;
  if (Math.hypot(p[0] - SPAWN[0], p[2] - SPAWN[2]) < 5) return true;
  for (const c of crystals) if (Math.hypot(c.base[0] - p[0], c.base[2] - p[2]) < clear) return true;
  for (const d of pads) if (Math.hypot(d.pos[0] - p[0], d.pos[2] - p[2]) < clear + 2.5) return true;
  if (Math.abs(m - 13.5) < 2.2) return true;
  if (Math.abs(m - 33) < 3) return true;
  return false;
}
function addCrystal(p, gold) {
  const c = gold ? C.CrystalGold : C.Crystal, s = gold ? 1.25 : .85;
  const g = new THREE.Group(); g.position.copy(U(...p));
  const gem = new THREE.Mesh(new THREE.OctahedronGeometry(.5), mat(c, { smooth: .9, metal: .2, emissive: c.map(v => v * (gold ? .55 : .4)) }));
  gem.scale.set(.75 * s, 1.15 * s, .75 * s); gem.castShadow = true; g.add(gem); world.add(g);
  crystals.push({ g, gold, base: p.slice(), phase: Math.random() * 10 });
}
function makePad(pos) {
  shape('cyl', world, [pos[0], .15, pos[2]], [2.6, .15, 2.6], mat(C.StoneDark, { smooth: .3 }), true);
  const top = shape('cyl', world, [pos[0], .36, pos[2]], [2, .06, 2], mat(C.Pad, { smooth: .5, emissive: C.Pad.map(v => v * .5) }), false);
  shape('box', world, [pos[0], .45, pos[2]], [.3, .05, 1.2], mat([1, 1, 1], { smooth: .5, emissive: [.5, .5, .5] }), false, 45);
  pads.push({ pos, top, pulse: 0 });
}
function makeSpinner(pos, half, speed) {
  const stone = mat(C.StoneDark, { smooth: .3 }), stripe = mat(C.Enemy, { smooth: .4, emissive: C.Enemy.map(v => v * .3) });
  shape('cyl', world, [pos[0], .5, pos[2]], [1.2, .5, 1.2], stone, true);
  const bar = new THREE.Group(); bar.position.copy(U(pos[0], .75, pos[2])); world.add(bar);
  const beam = new THREE.Mesh(GEO.box, stripe); beam.scale.set(half * 2, .45, .45); beam.castShadow = true; bar.add(beam);
  for (const sgn of [1, -1]) { const t = new THREE.Mesh(GEO.sph, stripe); t.scale.setScalar(.8); t.position.x = sgn * half; t.castShadow = true; bar.add(t); }
  spinners.push({ pos, half, speed, angle: 0, bar });
}
function makeDrone(post, radius, start) {
  const g = new THREE.Group(); world.add(g);
  const core = new THREE.Mesh(GEO.sph, mat(C.Enemy, { smooth: .6, metal: .3, emissive: C.Enemy.map(v => v * .25) })); core.scale.setScalar(1.1); core.castShadow = true; g.add(core);
  const dark = mat([.15, .15, .18], { smooth: .6, metal: .5 });
  for (let i = 0; i < 6; i++) { const sp = new THREE.Mesh(GEO.box, dark); sp.scale.set(.18, .18, 1.7); if (i < 2) sp.rotation.x = i * Math.PI / 2; else sp.rotation.y = (45 + 90 * (i - 2)) * Math.PI / 180; g.add(sp); }
  const eye = new THREE.Mesh(GEO.sph, mat([1, 1, 1], { smooth: .9, emissive: [1, .9, .6] })); eye.position.set(0, .1, -.48); eye.scale.set(.45, .45, .2); g.add(eye);
  const d = { post, radius, angle: start, g, eye, pos: [post[0] + Math.cos(start) * radius, post[1], post[2] + Math.sin(start) * radius], yaw: 0 };
  drones.push(d);
}

// ------------------------------------------------------------------ player (CRPlayer)
let player;
function makePlayer() {
  const g = new THREE.Group(), model = new THREE.Group(); g.add(model); world.add(g);
  const body = new THREE.Mesh(GEO.cap, mat(C.Hero, { smooth: .55 })); body.position.y = 1; body.scale.set(.9, GEO.cap.type === 'CapsuleGeometry' ? 1 : 1, .9); body.castShadow = true; model.add(body);
  const visor = new THREE.Mesh(GEO.box, mat([.08, .1, .16], { smooth: .95, emissive: [.1, .5, .9] })); visor.position.set(0, 1.45, -.36); visor.scale.set(.62, .26, .2); model.add(visor);
  const pack = new THREE.Mesh(GEO.box, mat(C.HeroAccent, { smooth: .4 })); pack.position.set(0, 1.05, .43); pack.scale.set(.55, .65, .25); pack.castShadow = true; model.add(pack);
  const ant = new THREE.Mesh(GEO.sph, mat(C.HeroAccent, { smooth: .4, emissive: C.HeroAccent })); ant.position.set(.22, 2.15, 0); ant.scale.setScalar(.16); model.add(ant);
  player = { g, model, p: SPAWN.slice(), planar: [0, 0], yVel: 0, lastGrounded: -10, lastJump: -10, usedDouble: false, playerJump: false, inv: 0, knock: [0, 0], grounded: false, wasGrounded: false, yaw: 0, sq: 1, controls: false };
}
const R_ = .45, STEP = .45;
function groundAt(x, z, feet) {  // highest walkable top under (x,z) not above feet+step
  let best = -Infinity;
  for (const s of solids) {
    if (s.top > feet + STEP) continue;
    if (inside(s, x, z, R_ * .6)) best = Math.max(best, s.top);
  }
  return best;
}
function inside(s, x, z, pad) {
  if (s.type === 'cyl') return Math.hypot(x - s.x, z - s.z) < s.r + pad;
  const dx = x - s.x, dz = z - s.z, c = Math.cos(s.yaw), sn = Math.sin(s.yaw);
  const lx = dx * c - dz * sn, lz = dx * sn + dz * c;   // into box local (Unity yaw)
  return Math.abs(lx) < s.hx + pad && Math.abs(lz) < s.hz + pad;
}
function pushOut(px, pz, feet) {   // horizontal collision against solids at body height
  for (const s of solids) {
    if (s.top <= feet + STEP || s.bot >= feet + 2) continue;
    if (s.type === 'cyl') {
      if (s.r > 30) continue;
      const dx = px - s.x, dz = pz - s.z, d = Math.hypot(dx, dz), min = s.r + R_;
      if (d < min && d > 1e-4) { px = s.x + dx / d * min; pz = s.z + dz / d * min; }
    } else {
      const dx = px - s.x, dz = pz - s.z, c = Math.cos(s.yaw), sn = Math.sin(s.yaw);
      let lx = dx * c - dz * sn, lz = dx * sn + dz * c; const ex = s.hx + R_, ez = s.hz + R_;
      if (Math.abs(lx) < ex && Math.abs(lz) < ez) {
        if (ex - Math.abs(lx) < ez - Math.abs(lz)) lx = Math.sign(lx || 1) * ex; else lz = Math.sign(lz || 1) * ez;
        px = s.x + lx * c + lz * sn; pz = s.z - lx * sn + lz * c;
      }
    }
  }
  return [px, pz];
}
function ceilingAt(x, z, head) { let best = Infinity; for (const s of solids) if (s.bot >= head - .3 && inside(s, x, z, 0)) best = Math.min(best, s.bot); return best; }
function updatePlayer(dt) {
  const P = player, t = now;
  if (P.grounded) { P.lastGrounded = t; P.usedDouble = false; }
  let ix = 0, iy = 0;
  if (P.controls) { ix = (held('d', 'arrowright') ? 1 : 0) - (held('a', 'arrowleft') ? 1 : 0); iy = (held('w', 'arrowup') ? 1 : 0) - (held('s', 'arrowdown') ? 1 : 0); const l = Math.hypot(ix, iy); if (l > 1) { ix /= l; iy /= l; } }
  const fwd = [Math.sin(cam.yaw), Math.cos(cam.yaw)], right = [Math.cos(cam.yaw), -Math.sin(cam.yaw)];
  const sprint = P.controls && held('shift');
  const tgt = [(fwd[0] * iy + right[0] * ix) * (sprint ? 10.5 : 7), (fwd[1] * iy + right[1] * ix) * (sprint ? 10.5 : 7)];
  const acc = 40 * (P.grounded ? 1 : .55) * dt, dv = [tgt[0] - P.planar[0], tgt[1] - P.planar[1]], dl = Math.hypot(...dv);
  if (dl <= acc) P.planar = tgt; else { P.planar[0] += dv[0] / dl * acc; P.planar[1] += dv[1] / dl * acc; }
  if (P.controls && down(' ')) P.lastJump = t;
  if (t - P.lastJump <= .12) {
    if (t - P.lastGrounded <= .12 && P.yVel <= .1) { P.yVel = 10.5; P.lastJump = -10; P.lastGrounded = -10; P.playerJump = true; Sfx.jump(); P.sq = 1.25; }
    else if (!P.grounded && !P.usedDouble && t - P.lastGrounded > .12) { P.yVel = 9; P.usedDouble = true; P.lastJump = -10; P.playerJump = true; Sfx.jump(); P.sq = 1.2; burst([P.p[0], P.p[1] + .3, P.p[2]], C.HeroAccent, 6, 3); }
  }
  if (P.playerJump && P.yVel > 3 && !held(' ')) P.yVel = Math.max(3, P.yVel - 60 * dt);
  if (P.yVel <= 0) P.playerJump = false;
  if (P.grounded && P.yVel < 0) P.yVel = -2;
  P.yVel = Math.max(-40, P.yVel - 26 * dt);
  const kl = Math.hypot(...P.knock); if (kl > 0) { const k = Math.max(0, kl - 18 * dt) / kl; P.knock = [P.knock[0] * k, P.knock[1] * k]; }
  // move
  let nx = P.p[0] + (P.planar[0] + P.knock[0]) * dt, nz = P.p[2] + (P.planar[1] + P.knock[1]) * dt;
  [nx, nz] = pushOut(nx, nz, P.p[1]);
  let ny = P.p[1] + P.yVel * dt;
  const g = groundAt(nx, nz, P.p[1]);
  P.grounded = false;
  if (ny <= g + .001 && P.yVel <= 0) { ny = g; P.grounded = true; }
  else if (P.grounded === false && P.yVel <= 0 && g > -Infinity && P.p[1] - g < .08 && P.p[1] >= g) { ny = g; P.grounded = true; }
  if (P.yVel > 0) { const c = ceilingAt(nx, nz, P.p[1] + 2); if (ny + 2 > c) { ny = c - 2; P.yVel = 0; } }
  P.p = [nx, ny, nz];
  if (!P.wasGrounded && P.grounded && P.yVel < -1) P.sq = .75;
  P.wasGrounded = P.grounded;
  if (Math.hypot(...P.planar) > .45) P.yaw = lerpAngle(P.yaw, Math.atan2(P.planar[0], P.planar[1]), Math.min(1, 14 * dt));
  P.sq += (1 - P.sq) * Math.min(1, 12 * dt);
  P.g.position.copy(U(...P.p)); P.model.rotation.y = -P.yaw; P.model.scale.set(1 / Math.sqrt(P.sq), P.sq, 1 / Math.sqrt(P.sq));
  P.g.visible = !(P.inv > t && (t * 12) % 1 < .5);
}
const lerpAngle = (a, b, k) => { let d = ((b - a + Math.PI) % (Math.PI * 2) + Math.PI * 2) % (Math.PI * 2) - Math.PI; return a + d * k; };
const centerOf = () => [player.p[0], player.p[1] + 1, player.p[2]];

// ------------------------------------------------------------------ camera (CROrbitCamera)
const cam = { yaw: 0, pitch: 18, dist: 9, focus: new THREE.Vector3(), shake: 0, attract: true, ang: 0 };
function updateCamera(dt) {
  if (cam.attract) {
    cam.ang += 8 * dt; const r = cam.ang * Math.PI / 180, p = 28 * Math.PI / 180;
    const pos = [-Math.sin(r) * Math.cos(p) * 55, 6 + Math.sin(p) * 55, -Math.cos(r) * Math.cos(p) * 55];
    camera.position.copy(U(...pos)); camera.lookAt(U(0, 6, 0)); return;
  }
  if (state === 'play') {
    cam.yaw += mdx * .12 * Math.PI / 180; cam.pitch = Math.max(-15, Math.min(65, cam.pitch - mdy * .12));
    if (held('q')) cam.yaw -= 120 * dt * Math.PI / 180; if (held('e')) cam.yaw += 120 * dt * Math.PI / 180;
    cam.dist = Math.max(4, Math.min(15, cam.dist - scroll * 1.2));
  }
  const want = [player.p[0], player.p[1] + 1.6, player.p[2]];
  const k = 1 - Math.exp(-12 * dt);
  cam.focus.x += (want[0] - cam.focus.x) * k; cam.focus.y += (want[1] - cam.focus.y) * k; cam.focus.z += (want[2] - cam.focus.z) * k;
  const p = cam.pitch * Math.PI / 180, dir = [-Math.sin(cam.yaw) * Math.cos(p), Math.sin(p), -Math.cos(cam.yaw) * Math.cos(p)];
  let dist = cam.dist;
  for (let d = .5; d < cam.dist; d += .25) { const q = [cam.focus.x + dir[0] * d, cam.focus.y + dir[1] * d, cam.focus.z + dir[2] * d]; if (solids.some(s => s.r !== undefined && s.r > 30 ? q[1] < s.top - .2 && inside(s, q[0], q[2], 0) : q[1] < s.top && q[1] > s.bot && inside(s, q[0], q[2], .3))) { dist = Math.max(1.2, d - .3); break; } }
  const pos = [cam.focus.x + dir[0] * dist, cam.focus.y + dir[1] * dist, cam.focus.z + dir[2] * dist];
  if (cam.shake > 0) { for (let i = 0; i < 3; i++) pos[i] += (Math.random() * 2 - 1) * cam.shake * .35; cam.shake = Math.max(0, cam.shake - 2.5 * dt); }
  camera.position.copy(U(...pos)); camera.lookAt(U(cam.focus.x, cam.focus.y, cam.focus.z));
}

// ------------------------------------------------------------------ FX
function burst(p, c, n, speed) { for (let i = 0; i < n; i++) { const m = new THREE.Mesh(GEO.box, mat(c, { emissive: c.map(v => v * .5) })); m.scale.setScalar(.18); m.position.copy(U(...p)); world.add(m); const v = new THREE.Vector3(Math.random() * 2 - 1, Math.random() * 1.2 + .2, Math.random() * 2 - 1).normalize().multiplyScalar(speed * (.5 + Math.random() * .5)); bursts.push({ m, v, t: 0 }); } }

// ------------------------------------------------------------------ game flow
let state = 'title', total = 0, collected = 0, lives = 3, score = 0, timeLeft = TimeLimit, playTime = 0, checkpoint = SPAWN.slice(), now = 0, best = 0;
try { best = +localStorage.getItem('CrystalRush.Best') || 0; } catch (e) {}
function showTitle() { state = 'title'; cam.attract = true; player.controls = false; center('CRYSTAL RUSH 3D', `Collect all ${total} crystals on the island before time runs out.\nGold crystals give +10 seconds. Avoid the red drones and spinning bars.\n\nWASD move · Mouse look · Space jump (again in the air to double-jump)\nShift sprint · Q/E turn camera · Scroll zoom · Esc pause\n\n${best ? 'Best score: ' + best + '\n\n' : ''}Click or press Enter to start`); $('crHint').textContent = ''; }
function startGame() {
  state = 'play'; collected = 0; score = 0; lives = StartLives; timeLeft = TimeLimit; playTime = 0;
  cam.attract = false; teleport(SPAWN); cam.yaw = 0; cam.pitch = 18; cam.focus.set(SPAWN[0], SPAWN[1] + 1.6, SPAWN[2]);
  player.controls = true; player.inv = now + 1.5; hideCenter(); Sfx.start();
  toast('Find every crystal! The tower top and the sky platforms hide gold ones.'); $('crHint').textContent = 'Yellow pads launch you up to the sky platforms';
  if (canvas.requestPointerLock) canvas.requestPointerLock();
}
function restart() { buildWorld(); startGame(); }
function teleport(p) { player.p = p.slice(); player.planar = [0, 0]; player.yVel = 0; player.knock = [0, 0]; }
function hurt(from, msg) {
  const P = player; let ax = P.p[0] - from[0], az = P.p[2] - from[2]; const l = Math.hypot(ax, az) || 1;
  P.knock = [ax / l * 11, az / l * 11]; P.yVel = 7; P.playerJump = false; P.inv = now + 1.6;
  cam.shake = Math.max(cam.shake, .8); burst(centerOf(), C.Enemy, 10, 5); loseLife(msg);
}
function loseLife(msg) { lives--; Sfx.hurt(); if (lives <= 0) return lose(msg + '\nNo lives left.'); toast(`${msg}  ${lives} ${lives === 1 ? 'life' : 'lives'} left.`); }
function win() {
  state = 'won'; player.controls = false; document.exitPointerLock && document.exitPointerLock();
  const tb = Math.ceil(timeLeft) * 20, lb = lives * 1000; score += tb + lb; const rec = score > best; if (rec) { best = score; try { localStorage.setItem('CrystalRush.Best', best); } catch (e) {} }
  Sfx.win(); center('ISLAND CLEARED!', `All ${total} crystals in ${fmt(playTime)}\n\nCrystals ${score - tb - lb}  +  Time bonus ${tb}  +  Lives bonus ${lb}\nSCORE  ${score}${rec ? '   NEW BEST!' : '   (best ' + best + ')'}\n\nPress Enter or R to play again`);
}
function lose(why) { state = 'lost'; player.controls = false; document.exitPointerLock && document.exitPointerLock(); Sfx.lose(); center('GAME OVER', `${why}\n\nCrystals: ${collected} / ${total}   ·   Score: ${score}\n\nPress Enter or R to try again`); }
const fmt = s => `${Math.floor(s / 60)}:${String(Math.floor(s % 60)).padStart(2, '0')}`;

function tick(dt) {
  now += dt;
  if (state === 'title') { if (down('enter', ' ') || clicked) startGame(); }
  else if (state === 'paused') { if (down('escape') || clicked) { state = 'play'; hideCenter(); canvas.requestPointerLock && canvas.requestPointerLock(); } else if (down('r')) restart(); }
  else if (state === 'won' || state === 'lost') { if (down('enter', 'r')) restart(); }
  else if (state === 'play') {
    if (down('escape', 'p')) { state = 'paused'; center('PAUSED', 'Click or Esc to resume · R to restart'); }
    else {
      timeLeft -= dt; playTime += dt;
      if (timeLeft <= 0) { timeLeft = 0; lose("Time's up!"); }
      updatePlayer(dt);
      const pc = centerOf();
      for (let i = crystals.length - 1; i >= 0 && state === 'play'; i--) {
        const c = crystals[i], cp = [c.base[0], c.base[1], c.base[2]];
        if (Math.hypot(pc[0] - cp[0], pc[1] - cp[1], pc[2] - cp[2]) < (c.gold ? 1.6 : 1.35)) {
          collected++; score += c.gold ? 500 : 100;
          if (c.gold) { timeLeft += GoldBonus; Sfx.gold(); toast('+10 seconds!'); } else Sfx.pickup();
          burst(cp, c.gold ? C.CrystalGold : C.Crystal, c.gold ? 16 : 9, c.gold ? 7 : 5);
          world.remove(c.g); crystals.splice(i, 1);
          if (collected === Math.floor(total / 2)) toast('Halfway there!');
          if (!crystals.length) win();
        }
      }
      for (const d of pads) { const dx = player.p[0] - d.pos[0], dz = player.p[2] - d.pos[2], dy = player.p[1] - d.pos[1]; if (Math.hypot(dx, dz) < 1.3 && dy > -.2 && dy < .9 && player.yVel <= .5) { player.yVel = 22; player.usedDouble = false; player.playerJump = false; player.sq = 1.35; d.pulse = 1; Sfx.bounce(); cam.shake = Math.max(cam.shake, .3); } }
      for (const d of drones) { droneTick(d, dt); if (player.inv <= now && Math.hypot(pc[0] - d.pos[0], pc[1] - d.pos[1], pc[2] - d.pos[2]) < 1.45 && state === 'play') hurt(d.pos, 'Zapped by a drone!'); }
      for (const s of spinners) if (player.inv <= now && spinnerTouches(s) && state === 'play') hurt(s.pos, 'Watch the spinner!');
      if (player.grounded && player.p[1] > -.5) checkpoint = player.p.slice();
      if (player.p[1] < -4 && state === 'play') {
        burst([player.p[0], -3, player.p[2]], [.7, .85, 1], 14, 6); loseLife('Splash! You fell in the sea.');
        if (state === 'play') { let back = checkpoint.slice(); const m = Math.hypot(back[0], back[2]); if (m > IslandRadius - 3) back = [back[0] / m * (IslandRadius - 4), .2, back[2] / m * (IslandRadius - 4)]; teleport([back[0], back[1] + .5, back[2]]); player.inv = now + 1.5; }
      }
    }
  }
  if (state !== 'play') { for (const d of drones) droneTick(d, dt, true); if (state !== 'title') updatePlayerVisual(); }
  // world animation
  for (const c of crystals) { c.g.rotation.y -= (c.gold ? 140 : 90) * Math.PI / 180 * dt; c.g.position.y = c.base[1] + Math.sin(now * 2.2 + c.phase) * .22; }
  for (const s of spinners) { s.angle += s.speed * dt; s.bar.rotation.y = -s.angle * Math.PI / 180; }
  for (const d of pads) { d.pulse = Math.max(0, d.pulse - 3 * dt); d.top.scale.set(2 + d.pulse * .6, .06, 2 + d.pulse * .6); }
  for (const b of bursts) { b.t += dt; b.v.y -= 12 * dt; b.m.position.addScaledVector(b.v, dt); b.m.rotation.x += dt * 6; b.m.scale.setScalar(.18 * (1 - b.t / .9)); if (b.t > .9) world.remove(b.m); }
  bursts = bursts.filter(b => b.t <= .9);
  updateCamera(dt);
  sun.target.position.copy(U(player.p[0], 0, player.p[2])); sun.position.copy(sun.target.position).add(new THREE.Vector3(-Math.sin(-35 * Math.PI / 180) * 50, 60, -Math.cos(-35 * Math.PI / 180) * 50 * -1));
  // HUD
  if (state !== 'title') {
    $('crH1').innerHTML = `💎 ${collected} / ${total}<br>Score ${score}`;
    const tl = Math.ceil(timeLeft); $('crH2').innerHTML = `<span style="color:${tl <= 20 ? '#ff6b6b' : '#fff'}">⏱ ${fmt(tl)}</span><br>${'♥ '.repeat(Math.max(0, lives)).trim() || '-'}`;
  } else { $('crH1').innerHTML = ''; $('crH2').innerHTML = ''; }
  if (performance.now() > toastUntil) $('crToast').textContent = '';
}
function updatePlayerVisual() { player.g.position.copy(U(...player.p)); player.g.visible = true; }
function droneTick(d, dt, passive) {
  const pc = centerOf(), to = [pc[0] - d.pos[0], pc[1] - d.pos[1], pc[2] - d.pos[2]], flat = Math.hypot(to[0], to[2]);
  const chasing = !passive && flat < 9 && Math.abs(to[1]) < 3.5 && Math.hypot(player.p[0] - d.post[0], player.p[1] - d.post[1], player.p[2] - d.post[2]) < d.radius + 9 + 4;
  let goal, speed;
  if (chasing) { goal = pc.slice(); speed = 5.6; }
  else { d.angle += 3 / Math.max(d.radius, 1) * dt; goal = [d.post[0] + Math.cos(d.angle) * d.radius, d.post[1], d.post[2] + Math.sin(d.angle) * d.radius]; speed = 4.5; }
  goal[1] = Math.max(goal[1], d.post[1]) + Math.sin(now * 3 + d.angle) * .25;
  const dv = [goal[0] - d.pos[0], goal[1] - d.pos[1], goal[2] - d.pos[2]], dl = Math.hypot(...dv), st = speed * dt;
  const next = dl <= st ? goal : [d.pos[0] + dv[0] / dl * st, d.pos[1] + dv[1] / dl * st, d.pos[2] + dv[2] / dl * st];
  const lx = next[0] - d.pos[0], lz = next[2] - d.pos[2]; if (lx * lx + lz * lz > 1e-8) d.yaw = lerpAngle(d.yaw, Math.atan2(lx, lz), Math.min(1, 8 * dt));
  d.pos = next; d.g.position.copy(U(...d.pos)); d.g.rotation.y = -d.yaw + Math.PI;
  d.eye.scale.set(chasing ? .5 : .45, chasing ? .5 : .3 + Math.abs(Math.sin(now * 2)) * .15, .2);
}
function spinnerTouches(s) {
  const f = player.p, by = .75;
  if (f[1] > by + .5 || f[1] + 2 < by - .3) return false;
  const a = s.angle * Math.PI / 180, rx = Math.cos(a), rz = -Math.sin(a);    // bar.right in Unity after yaw
  const A = [s.pos[0] + rx * s.half, s.pos[2] + rz * s.half], B = [s.pos[0] - rx * s.half, s.pos[2] - rz * s.half];
  const ab = [B[0] - A[0], B[1] - A[1]], t = Math.max(0, Math.min(1, ((f[0] - A[0]) * ab[0] + (f[2] - A[1]) * ab[1]) / (ab[0] ** 2 + ab[1] ** 2)));
  return Math.hypot(f[0] - (A[0] + ab[0] * t), f[2] - (A[1] + ab[1] * t)) < .75;
}

buildWorld(); showTitle();
let last = performance.now();
function loop(t) { const dt = Math.min(1 / 30, (t - last) / 1000); last = t; tick(dt); pressed.clear(); clicked = false; mdx = 0; mdy = 0; scroll = 0; renderer.render(scene, camera); requestAnimationFrame(loop); }
requestAnimationFrame(loop);
document.addEventListener('pointerlockchange', () => { if (!document.pointerLockElement && state === 'play') { state = 'paused'; center('PAUSED', 'Click or Esc to resume · R to restart'); } });
})();
