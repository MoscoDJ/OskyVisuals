// OskyVisuals - motor de salida (WebGL2 + ISF + analisis de audio)
'use strict';

const W = 1920, H = 1080;               // salida siempre Full HD
const RESERVED = ['bass', 'mid', 'treble', 'hue', 'drift', 'aa'];
const canvas = document.getElementById('c');
const hud = document.getElementById('hud');
const gl = canvas.getContext('webgl2', { antialias: false, alpha: false, preserveDrawingBuffer: false, powerPreference: 'high-performance' });

let settings = null;
let errors = [];
const T0 = performance.now();
const now = () => (performance.now() - T0) / 1000;
const rand = (a, b) => a + Math.random() * (b - a);
const pick = (arr) => arr[Math.floor(Math.random() * arr.length)];

// ============================================================ WebGL helpers
const VS = `#version 300 es
in vec2 p; out vec2 isf_FragNormCoord;
void main(){ isf_FragNormCoord = p * 0.5 + 0.5; gl_Position = vec4(p, 0.0, 1.0); }`;

function compile(type, src) {
  const s = gl.createShader(type);
  gl.shaderSource(s, src); gl.compileShader(s);
  if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) { const log = gl.getShaderInfoLog(s); gl.deleteShader(s); throw new Error(log); }
  return s;
}
function makeProgram(fsSrc) {
  const p = gl.createProgram();
  gl.attachShader(p, compile(gl.VERTEX_SHADER, VS));
  gl.attachShader(p, compile(gl.FRAGMENT_SHADER, fsSrc));
  gl.bindAttribLocation(p, 0, 'p');
  gl.linkProgram(p);
  if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(p));
  const locs = {};
  const n = gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS);
  for (let i = 0; i < n; i++) { const u = gl.getActiveUniform(p, i); locs[u.name] = gl.getUniformLocation(p, u.name); }
  return { prog: p, locs };
}

// ISF -> GLSL ES 3.00
function loadISF(name, source) {
  const m = source.match(/^\s*\/\*([\s\S]*?)\*\//);
  if (!m) throw new Error('sin encabezado ISF');
  const meta = JSON.parse(m[1]);
  let body = source.slice(m[0].length);
  body = body.replace(/\bgl_FragColor\b/g, 'isf_out').replace(/\btexture2D\b/g, 'texture');
  let decl = '';
  const images = [];
  for (const inp of meta.INPUTS || []) {
    const t = inp.TYPE;
    if (t === 'float') decl += `uniform float ${inp.NAME};\n`;
    else if (t === 'bool' || t === 'event') decl += `uniform bool ${inp.NAME};\n`;
    else if (t === 'long') decl += `uniform int ${inp.NAME};\n`;
    else if (t === 'color') decl += `uniform vec4 ${inp.NAME};\n`;
    else if (t === 'point2D') decl += `uniform vec2 ${inp.NAME};\n`;
    else if (t === 'image') { decl += `uniform sampler2D ${inp.NAME};\n`; images.push(inp.NAME); }
  }
  const hdr = `#version 300 es
precision highp float; precision highp int;
out vec4 isf_out;
#define IMG_NORM_PIXEL(i,c) texture(i,c)
#define IMG_PIXEL(i,c) texture(i,(c)/RENDERSIZE)
#define IMG_THIS_PIXEL(i) texture(i,isf_FragNormCoord)
#define IMG_THIS_NORM_PIXEL(i) texture(i,isf_FragNormCoord)
uniform vec2 RENDERSIZE; uniform float TIME; uniform float TIMEDELTA; uniform int FRAMEINDEX;
in vec2 isf_FragNormCoord;
`;
  const P = makeProgram(hdr + decl + body);
  const cats = (meta.CATEGORIES || []).map(c => c.toLowerCase());
  let kind = 'gen';
  if (name === 'DJDrop') kind = 'dj';
  else if (cats.includes('overlay') && images.length === 0) kind = 'overlay';
  else if (images.length === 1) kind = 'filter';
  else if (images.length > 1) kind = 'other';
  return { name, meta, inputs: meta.INPUTS || [], images, kind, ...P };
}

function makeTarget() {
  const tex = gl.createTexture();
  gl.bindTexture(gl.TEXTURE_2D, tex);
  gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA8, W, H, 0, gl.RGBA, gl.UNSIGNED_BYTE, null);
  setTexParams();
  const fb = gl.createFramebuffer();
  gl.bindFramebuffer(gl.FRAMEBUFFER, fb);
  gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, tex, 0);
  gl.bindFramebuffer(gl.FRAMEBUFFER, null);
  return { tex, fb };
}
function setTexParams() {
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
}
function makeTex() {
  const t = gl.createTexture();
  gl.bindTexture(gl.TEXTURE_2D, t);
  gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, 1, 1, 0, gl.RGBA, gl.UNSIGNED_BYTE, new Uint8Array([0, 0, 0, 255]));
  setTexParams();
  return t;
}

// ============================================================ built-in shaders
const TRANSITION_FS = `#version 300 es
precision highp float;
in vec2 isf_FragNormCoord; out vec4 o;
uniform sampler2D A; uniform sampler2D B; uniform float x; uniform float style; uniform float bass; uniform float TIME;
float hash(float n){ return fract(sin(n) * 43758.5453); }
void main(){
  vec2 uv = isf_FragNormCoord;
  vec4 c;
  if (style < 0.5) {
    // glitch por franjas
    float slice = floor(uv.y * 18.0);
    float off = (hash(slice + floor(TIME * 20.0)) - 0.5) * 0.15 * sin(x * 3.14159);
    vec4 ca = texture(A, clamp(vec2(uv.x + off, uv.y), 0.0, 1.0));
    vec4 cb = texture(B, clamp(vec2(uv.x - off, uv.y), 0.0, 1.0));
    float sw = step(hash(slice * 7.7 + 3.0), x * 1.3 - 0.15);
    c = mix(ca, cb, clamp(mix(x, sw, 0.6), 0.0, 1.0));
  } else if (style < 1.5) {
    // zoom punch
    vec2 d = uv - 0.5;
    vec4 ca = texture(A, 0.5 + d * (1.0 - x * 0.35));
    vec4 cb = texture(B, 0.5 + d * (1.0 + (1.0 - x) * 0.25));
    c = mix(ca, cb, smoothstep(0.3, 0.7, x));
  } else {
    // RGB split + corte en el centro
    float k = sin(x * 3.14159) * 0.03;
    vec4 ca = vec4(texture(A, uv + vec2(k, 0.0)).r, texture(A, uv).g, texture(A, uv - vec2(k, 0.0)).b, 1.0);
    vec4 cb = vec4(texture(B, uv + vec2(k, 0.0)).r, texture(B, uv).g, texture(B, uv - vec2(k, 0.0)).b, 1.0);
    c = x < 0.5 ? ca : cb;
  }
  c.rgb += vec3(1.0) * pow(sin(x * 3.14159), 6.0) * (0.2 + bass * 0.5);
  o = vec4(c.rgb, 1.0);
}`;
const COPY_FS = `#version 300 es
precision highp float;
in vec2 isf_FragNormCoord; out vec4 o;
uniform sampler2D A; uniform float gain;
void main(){ o = vec4(texture(A, isf_FragNormCoord).rgb * gain, 1.0); }`;

const TEXT_FS = `#version 300 es
precision highp float;
in vec2 isf_FragNormCoord; out vec4 o;
uniform sampler2D A; uniform sampler2D T;
uniform float style; uniform float bass; uniform float treble; uniform float TIME; uniform float opacity; uniform float aspect;
float hash(float n){ return fract(sin(n) * 43758.5453); }
void main(){
  vec2 uv = isf_FragNormCoord;
  vec3 base = texture(A, uv).rgb;
  vec2 tu = uv;
  if (style > 0.5 && style < 1.5) {
    // pulso: escala con los graves
    tu = 0.5 + (uv - 0.5) / (1.0 + bass * 0.12);
  } else if (style > 1.5 && style < 2.5) {
    // glitch: franjas desplazadas con agudos/graves
    float slice = floor(uv.y * 40.0);
    float g = 0.25 + treble * 0.75;
    float on = step(1.0 - g * 0.35, hash(slice + floor(TIME * 14.0)));
    tu.x += (hash(slice * 3.1 + floor(TIME * 22.0)) - 0.5) * 0.06 * on;
  } else if (style > 2.5) {
    // marquesina: se desplaza de derecha a izquierda
    tu.x = fract(uv.x + TIME * 0.08);
  }
  vec4 t = texture(T, tu);
  if (style > 1.5 && style < 2.5) {
    // separacion RGB en glitch
    float k = 0.004 + bass * 0.006;
    t.r = max(t.r, texture(T, tu + vec2(k, 0.0)).r * texture(T, tu + vec2(k, 0.0)).a);
    t.b = max(t.b, texture(T, tu - vec2(k, 0.0)).b * texture(T, tu - vec2(k, 0.0)).a);
  }
  float a = t.a * opacity;
  vec3 col = base * (1.0 - a) + t.rgb * opacity;   // texto premultiplicado
  col += t.rgb * opacity * bass * 0.25 * step(0.5, style) * step(style, 1.5);
  o = vec4(col, 1.0);
}`;

// ============================================================ audio
const audio = {
  ok: false, demo: true, ctx: null, analyser: null, stream: null, data: null,
  bands: { bass: [30, 150], mid: [250, 2000], treble: [4000, 14000] },
  range: { bass: 18, mid: 20, treble: 22 },
  shape: { bass: 2.0, mid: 1.5, treble: 1.5 },
  peakDb: { bass: -60, mid: -60, treble: -60 },
  val: { bass: 0, mid: 0, treble: 0 },
  level: -100, lastKick: -10, prevBass: 0, deviceLabel: ''
};

async function startAudio(deviceId) {
  try {
    if (audio.stream) audio.stream.getTracks().forEach(t => t.stop());
    if (audio.ctx) await audio.ctx.close();
  } catch (e) { /* ignore */ }
  audio.ok = false; audio.demo = true;
  try {
    const c = { echoCancellation: false, noiseSuppression: false, autoGainControl: false, channelCount: { ideal: 2 } };
    if (deviceId && deviceId !== 'default') c.deviceId = { exact: deviceId };
    try {
      audio.stream = await navigator.mediaDevices.getUserMedia({ audio: c, video: false });
    } catch (e1) {
      // la interfaz guardada no esta conectada: usar la entrada predeterminada
      delete c.deviceId;
      audio.stream = await navigator.mediaDevices.getUserMedia({ audio: c, video: false });
      errors.push('La entrada elegida no está disponible; usando la predeterminada');
    }
    audio.ctx = new AudioContext({ latencyHint: 'interactive' });
    const src = audio.ctx.createMediaStreamSource(audio.stream);
    audio.analyser = audio.ctx.createAnalyser();
    audio.analyser.fftSize = 4096;
    audio.analyser.smoothingTimeConstant = 0.35;
    src.connect(audio.analyser);           // NO se conecta a la salida: sin retroalimentacion
    audio.data = new Float32Array(audio.analyser.frequencyBinCount);
    audio.deviceLabel = audio.stream.getAudioTracks()[0].label;
    audio.ok = true;
  } catch (e) {
    errors.push('Audio: ' + e.message + ' (usando modo demo)');
    audio.ok = false;
  }
}

function bandDb(lo, hi) {
  const sr = audio.ctx.sampleRate, n = audio.data.length;
  const i0 = Math.max(1, Math.floor(lo / (sr / 2) * n)), i1 = Math.min(n - 1, Math.ceil(hi / (sr / 2) * n));
  let s = 0;
  for (let i = i0; i <= i1; i++) s += Math.pow(10, audio.data[i] / 10);
  return 10 * Math.log10(s / (i1 - i0 + 1) + 1e-12);
}

function updateAudio(t, dt) {
  const sens = { bass: settings.sensBass, mid: settings.sensMid, treble: settings.sensTreble };
  let raw = { bass: 0, mid: 0, treble: 0 };
  if (audio.ok) {
    audio.analyser.getFloatFrequencyData(audio.data);
    let loud = -200;
    for (const b of ['bass', 'mid', 'treble']) {
      const db = bandDb(audio.bands[b][0], audio.bands[b][1]);
      loud = Math.max(loud, db);
      // control automatico de ganancia: sigue el pico y lo deja caer 3 dB/s
      audio.peakDb[b] = Math.max(db, audio.peakDb[b] - 3 * dt, -90);
      const r = audio.range[b];
      let v = (db - (audio.peakDb[b] - r)) / r;
      v = Math.min(1, Math.max(0, v));
      raw[b] = Math.pow(v, audio.shape[b]);
    }
    audio.level = loud;
    audio.demo = loud < -95;               // silencio total: modo demo para no quedarse congelado
  }
  if (!audio.ok || audio.demo) {
    // modo demo: 124 BPM sintetico
    const beat = (t * 124 / 60) % 1;
    raw.bass = Math.pow(1 - beat, 4);
    raw.mid = 0.35 + 0.25 * Math.sin(t * 0.7);
    raw.treble = ((t * 124 / 60 * 2) % 1) < 0.15 ? 0.6 : 0.15;
  }
  const rel = Math.exp(-dt / 0.12);
  for (const b of ['bass', 'mid', 'treble']) {
    const v = Math.min(1, raw[b] * sens[b]);
    audio.val[b] = v > audio.val[b] ? v : audio.val[b] * rel + v * (1 - rel);
  }
  // deteccion de kick para cambiar de escena en el golpe
  if (audio.val.bass > 0.6 && audio.prevBass < 0.4) audio.lastKick = t;
  audio.prevBass = audio.val.bass;
}

// ============================================================ media
let shaders = {};
let videoFiles = [];
let badVideos = new Set();
let logoTex = null;
const videoSlots = [];   // { el, tex, file, ready }

function makeVideoSlot() {
  const el = document.createElement('video');
  el.muted = true; el.loop = true; el.playsInline = true; el.preload = 'auto';
  document.body.appendChild(el);
  const slot = { el, tex: makeTex(), file: null, ready: false, busy: false };
  el.addEventListener('error', () => {
    if (slot.file) { badVideos.add(slot.file); errors.push('No se pudo reproducir: ' + slot.file.split(/[\\/]/).pop()); }
    slot.ready = false;
  });
  return slot;
}

let lastVideo = null;
function loadVideoInto(slot, sceneSeconds) {
  const pool = videoFiles.filter(f => !badVideos.has(f) && f !== lastVideo);
  const list = pool.length ? pool : videoFiles.filter(f => !badVideos.has(f));
  if (!list.length) return false;
  const f = pick(list);
  lastVideo = f;
  slot.file = f; slot.ready = false;
  slot.el.src = window.api.fileUrl(f);
  slot.el.onloadeddata = () => {
    const d = slot.el.duration;
    if (isFinite(d) && d > sceneSeconds + 6) slot.el.currentTime = rand(0, d - sceneSeconds - 3);
    slot.el.play().catch(() => {});
    slot.ready = true;
  };
  slot.el.load();
  return true;
}

function uploadVideo(slot) {
  if (!slot.ready || slot.el.readyState < 2) return;
  gl.bindTexture(gl.TEXTURE_2D, slot.tex);
  gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, slot.el);
}

function loadLogo(path) {
  const img = new Image();
  img.onload = () => {
    if (!logoTex) logoTex = makeTex();
    gl.bindTexture(gl.TEXTURE_2D, logoTex);
    gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, img);
  };
  img.onerror = () => errors.push('No se pudo cargar la imagen del DJ');
  img.src = window.api.fileUrl(path);
}

// ============================================================ texto en pantalla
let textTex = null, textKey = '';
const textCanvas = document.createElement('canvas');
textCanvas.width = W; textCanvas.height = H;
function textSettingsKey(st) { return [st.text, st.textFont, st.textSize, st.textColor, st.textGlow, st.textPos].join('|'); }
function renderTextCanvas() {
  const k = textSettingsKey(settings);
  if (k === textKey && textTex) return;
  textKey = k;
  const c = textCanvas.getContext('2d');
  c.clearRect(0, 0, W, H);
  const lines = String(settings.text || '').split(/\r?\n/).filter(l => l.length);
  if (lines.length) {
    const size = Math.max(20, Math.min(600, settings.textSize));
    c.font = `900 ${size}px "${settings.textFont}", Impact, "Arial Black", sans-serif`;
    c.textAlign = 'center'; c.textBaseline = 'middle';
    // auto-ajuste si una linea no cabe en 1920
    let scale = 1;
    for (const l of lines) scale = Math.min(scale, (W * 0.92) / Math.max(1, c.measureText(l).width));
    const fs = Math.floor(size * scale);
    c.font = `900 ${fs}px "${settings.textFont}", Impact, "Arial Black", sans-serif`;
    const lh = fs * 1.1, total = lh * lines.length;
    let y0 = settings.textPos === 'top' ? 60 + lh / 2 : settings.textPos === 'center' ? H / 2 - total / 2 + lh / 2 : H - 60 - total + lh / 2;
    lines.forEach((l, i) => {
      const y = y0 + i * lh;
      c.shadowColor = settings.textGlow; c.shadowBlur = fs * 0.35;
      c.lineWidth = Math.max(2, fs * 0.06); c.strokeStyle = 'rgba(0,0,0,0.85)';
      c.strokeText(l, W / 2, y);
      c.fillStyle = settings.textColor; c.fillText(l, W / 2, y);
      c.shadowBlur = fs * 0.12; c.fillText(l, W / 2, y);
    });
  }
  if (!textTex) textTex = makeTex();
  gl.bindTexture(gl.TEXTURE_2D, textTex);
  gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, true);
  gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, textCanvas);
  gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, false);
}
const TEXT_STYLES = { static: 0, pulse: 1, glitch: 2, marquee: 3 };

// ============================================================ scenes
// parametros aleatorios por escena para que nunca se repita igual
const VARIATIONS = {
  Kaleido: { segments: [4, 10, true], spin: [0.1, 0.6] },
  Tunnel3D: { sides: [3, 8, true], speed: [0.6, 1.4] },
  Silhouettes: { dancers: [2, 5, true] },
  RobotHead: { zoom: [0.85, 1.2] },
  AudioWarp: { bulge: [0.4, 0.9], wave: [0.2, 0.8] },
  NeonEdges: { original: [0.05, 0.35], thickness: [1.0, 2.5] },
  VideoCube3D: { spin: [0.3, 0.9], bgVideo: [0.1, 0.4] }
};

function newScene(prevName) {
  const gens = Object.values(shaders).filter(s => s.kind === 'gen' && !settings.disabledScenes.includes(s.name));
  const filters = Object.values(shaders).filter(s => s.kind === 'filter' && !settings.disabledScenes.includes(s.name));
  const haveVideo = videoFiles.some(f => !badVideos.has(f)) && filters.length > 0;
  let useVideo = haveVideo && (Math.random() < settings.videoShare || gens.length === 0);
  let pool = useVideo ? filters : gens;
  if (!pool.length) pool = gens.length ? gens : filters;
  let cand = pool.filter(s => s.name !== prevName);
  const sh = pick(cand.length ? cand : pool);
  const params = {};
  const v = VARIATIONS[sh.name] || {};
  for (const k in v) { let x = rand(v[k][0], v[k][1]); if (v[k][2]) x = Math.round(x); params[k] = x; }
  const scene = { shader: sh, params, brandHue: Math.random() < 0.5, hueOffset: rand(-0.04, 0.04), slot: null, overlay: false };
  if (sh.kind === 'filter') {
    scene.slot = videoSlots.find(s => !s.busy) || videoSlots[0];
    scene.slot.busy = true;
    if (!loadVideoInto(scene.slot, settings.sceneSeconds)) { scene.slot.busy = false; return newScene(sh.name); }
    scene.overlay = settings.overlay && shaders.HoloSphere_Overlay && Math.random() < 0.45;
    scene.overlaySize = rand(0.6, 1.0);
  }
  return scene;
}
function releaseScene(s) { if (s && s.slot) { s.slot.busy = false; try { s.slot.el.pause(); } catch (e) {} } }
function sceneReady(s) { return !s.slot || (s.slot.ready && s.slot.el.readyState >= 2); }

// ============================================================ rendering
let quadVao, targets = {}, transProg, copyProg, textProg;
let frameIndex = 0;

function setUniforms(S, t, extra) {
  const L = S.locs;
  if (L.RENDERSIZE) gl.uniform2f(L.RENDERSIZE, W, H);
  if (L.TIME) gl.uniform1f(L.TIME, extra.TIME !== undefined ? extra.TIME : t);
  if (L.TIMEDELTA) gl.uniform1f(L.TIMEDELTA, 1 / 60);
  if (L.FRAMEINDEX) gl.uniform1i(L.FRAMEINDEX, frameIndex);
  let unit = 0;
  for (const inp of S.inputs) {
    const loc = L[inp.NAME];
    if (inp.TYPE === 'image') {
      gl.activeTexture(gl.TEXTURE0 + unit);
      gl.bindTexture(gl.TEXTURE_2D, extra.images[inp.NAME] || logoTex);
      if (loc) gl.uniform1i(loc, unit);
      unit++;
      continue;
    }
    if (!loc) continue;
    let v = inp.DEFAULT;
    if (inp.NAME in audio.val) v = audio.val[inp.NAME];
    if (inp.NAME in extra.params) v = extra.params[inp.NAME];
    if (inp.TYPE === 'float') gl.uniform1f(loc, v);
    else if (inp.TYPE === 'bool' || inp.TYPE === 'event') gl.uniform1i(loc, v ? 1 : 0);
    else if (inp.TYPE === 'long') gl.uniform1i(loc, v | 0);
    else if (inp.TYPE === 'color') gl.uniform4fv(loc, v);
    else if (inp.TYPE === 'point2D') gl.uniform2fv(loc, v);
  }
}

function draw() { gl.bindVertexArray(quadVao); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4); }

function renderScene(scene, target, t) {
  gl.bindFramebuffer(gl.FRAMEBUFFER, target.fb);
  gl.viewport(0, 0, W, H);
  gl.disable(gl.BLEND);
  const S = scene.shader;
  const params = { ...scene.params, drift: settings.drift };
  if (scene.brandHue) params.hue = (settings.hue + scene.hueOffset + 1) % 1;
  const images = {};
  if (scene.slot) { uploadVideo(scene.slot); images[S.images[0]] = scene.slot.tex; }
  gl.useProgram(S.prog);
  setUniforms(S, t, { params, images });
  draw();
  if (scene.overlay) {
    const O = shaders.HoloSphere_Overlay;
    gl.enable(gl.BLEND);
    gl.blendColor(0.6, 0.6, 0.6, 0.6);
    gl.blendFunc(gl.CONSTANT_COLOR, gl.ONE);
    gl.useProgram(O.prog);
    setUniforms(O, t, { params: { hue: (settings.hue + 0.5) % 1, drift: settings.drift, size: scene.overlaySize }, images: {} });
    draw();
    gl.disable(gl.BLEND);
  }
}

// ============================================================ scheduler state
const st = {
  cur: null, next: null, sceneStart: 0, trans: null,   // trans = { start, dur, style }
  forceNext: false, blackout: false, blackGain: 1,
  dj: { windowStart: 0, target: 0, showing: false, start: 0, count: 0 },
  fps: 60, fpsAcc: 0, fpsN: 0, lastStats: 0, showHud: false
};

function planDj(t) {
  const every = settings.djEveryMin * 60, dur = settings.djDuration;
  const margin = Math.min(20, every * 0.1);
  st.dj.target = st.dj.windowStart + margin + Math.random() * Math.max(0, every - dur - 2 * margin);
}

function frame() {
  requestAnimationFrame(frame);
  const t = now();
  const dt = Math.min(0.1, t - (st.lastT || t)); st.lastT = t;
  st.fpsAcc += dt; st.fpsN++;
  if (st.fpsAcc > 0.5) { st.fps = st.fpsN / st.fpsAcc; st.fpsAcc = 0; st.fpsN = 0; }
  frameIndex++;
  updateAudio(t, dt);

  if (!st.cur) { st.cur = newScene(null); st.sceneStart = t; }
  const elapsed = t - st.sceneStart;
  // prepara la siguiente escena unos segundos antes (precarga de video)
  if (!st.next && (elapsed > settings.sceneSeconds - 4 || st.forceNext)) st.next = newScene(st.cur.shader.name);
  // cambia en el siguiente kick despues de cumplir el tiempo (max 2.5 s de espera)
  if (!st.trans && st.next && sceneReady(st.next)) {
    const due = elapsed >= settings.sceneSeconds;
    const onKick = (t - audio.lastKick) < 0.05;
    if (st.forceNext || (due && (onKick || elapsed > settings.sceneSeconds + 2.5))) {
      st.trans = { start: t, dur: rand(1.2, 2.2), style: Math.floor(Math.random() * 3) };
      st.forceNext = false;
    }
  }
  // si el video de la siguiente escena no carga en 6 s, se reemplaza
  if (st.next && !sceneReady(st.next) && elapsed > settings.sceneSeconds + 6) { releaseScene(st.next); st.next = null; }

  let finalTex;
  renderScene(st.cur, targets.a, t);
  if (st.trans) {
    const x = Math.min(1, (t - st.trans.start) / st.trans.dur);
    renderScene(st.next, targets.b, t);
    gl.bindFramebuffer(gl.FRAMEBUFFER, targets.t.fb);
    gl.viewport(0, 0, W, H);
    gl.useProgram(transProg.prog);
    gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, targets.a.tex);
    gl.activeTexture(gl.TEXTURE1); gl.bindTexture(gl.TEXTURE_2D, targets.b.tex);
    const L = transProg.locs;
    gl.uniform1i(L.A, 0); gl.uniform1i(L.B, 1);
    gl.uniform1f(L.x, x); gl.uniform1f(L.style, st.trans.style); gl.uniform1f(L.bass, audio.val.bass); gl.uniform1f(L.TIME, t);
    draw();
    finalTex = targets.t.tex;
    if (x >= 1) {
      releaseScene(st.cur);
      st.cur = st.next; st.next = null; st.trans = null; st.sceneStart = t;
      // reusar el resultado de la transicion este frame; el siguiente ya renderiza la nueva escena
    }
  } else {
    finalTex = targets.a.tex;
  }

  // ---- texto en pantalla ----
  if (settings.textOn && String(settings.text || '').trim()) {
    renderTextCanvas();
    gl.bindFramebuffer(gl.FRAMEBUFFER, targets.x.fb);
    gl.viewport(0, 0, W, H);
    gl.useProgram(textProg.prog);
    gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, finalTex);
    gl.activeTexture(gl.TEXTURE1); gl.bindTexture(gl.TEXTURE_2D, textTex);
    const L = textProg.locs;
    gl.uniform1i(L.A, 0); gl.uniform1i(L.T, 1);
    gl.uniform1f(L.style, TEXT_STYLES[settings.textStyle] || 0);
    gl.uniform1f(L.bass, audio.val.bass); gl.uniform1f(L.treble, audio.val.treble);
    gl.uniform1f(L.TIME, t); gl.uniform1f(L.opacity, settings.textOpacity);
    draw();
    finalTex = targets.x.tex;
  }

  // ---- aparicion del DJ ----
  const dj = st.dj;
  const every = settings.djEveryMin * 60;
  if (!dj.showing && settings.djEnabled && t >= dj.target) { dj.showing = true; dj.start = t; dj.count++; }
  if (t >= dj.windowStart + every) { dj.windowStart += every; planDj(t); }
  const djLocal = t - dj.start;
  if (dj.showing && djLocal > settings.djDuration) dj.showing = false;

  st.blackGain += ((st.blackout ? 0 : 1) - st.blackGain) * Math.min(1, dt * 4);
  gl.bindFramebuffer(gl.FRAMEBUFFER, null);
  gl.viewport(0, 0, canvas.width, canvas.height);
  if (dj.showing && logoTex && shaders.DJDrop && st.blackGain > 0.5) {
    const D = shaders.DJDrop;
    gl.useProgram(D.prog);
    // TIME falso: hace que el shader muestre la aparicion desde el inicio y rote estilos
    setUniforms(D, t, {
      TIME: dj.count * settings.djDuration + djLocal,
      params: { force: true, enabled: true, duration: settings.djDuration, every: 1200 },
      images: { inputImage: finalTex, logoImage: logoTex }
    });
    draw();
  } else {
    gl.useProgram(copyProg.prog);
    gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, finalTex);
    gl.uniform1i(copyProg.locs.A, 0); gl.uniform1f(copyProg.locs.gain, st.blackGain);
    draw();
  }

  // ---- stats al panel de control ----
  if (t - st.lastStats > 0.12) {
    st.lastStats = t;
    const s = {
      bass: audio.val.bass, mid: audio.val.mid, treble: audio.val.treble,
      fps: st.fps, scene: st.cur.shader.name + (st.cur.slot && st.cur.slot.file ? ' · ' + st.cur.slot.file.split(/[\\/]/).pop() : '') + (st.cur.overlay ? ' + esfera' : ''),
      nextIn: Math.max(0, settings.sceneSeconds - (t - st.sceneStart)),
      djIn: dj.showing ? 0 : Math.max(0, dj.target - t),
      djShowing: dj.showing,
      audioOk: audio.ok, demo: audio.demo, device: audio.deviceLabel, level: audio.level,
      videos: videoFiles.length - badVideos.size,
      errors: errors.slice(-5),
      textOn: !!settings.textOn
    };
    window.api.sendStats(s);
    if (st.showHud) hud.textContent =
      `FPS ${s.fps.toFixed(0)} | ${s.scene}\nbass ${s.bass.toFixed(2)} mid ${s.mid.toFixed(2)} treble ${s.treble.toFixed(2)}${s.demo ? ' (DEMO)' : ''}\n` +
      `siguiente en ${s.nextIn.toFixed(0)} s | DJ en ${(s.djIn / 60).toFixed(1)} min`;
  }
}

// ============================================================ commands / keys
function command(c) {
  if (c === 'next') st.forceNext = true;
  else if (c === 'dj') { st.dj.showing = true; st.dj.start = now(); st.dj.count++; }
  else if (c === 'blackout') st.blackout = !st.blackout;
  else if (c === 'text') { settings.textOn = !settings.textOn; window.api.setSettings({ textOn: settings.textOn }); }
  else if (c === 'hud') { st.showHud = !st.showHud; hud.style.display = st.showHud ? 'block' : 'none'; }
}
window.addEventListener('keydown', (e) => {
  if (e.key === 'Escape') window.api.escape();
  else if (e.key === ' ' || e.key === 'ArrowRight' || e.key === 'n') command('next');
  else if (e.key === 'd' || e.key === 'D') command('dj');
  else if (e.key === 'b' || e.key === 'B') command('blackout');
  else if (e.key === 'h' || e.key === 'H') command('hud');
  else if (e.key === 't' || e.key === 'T') command('text');
});

// ============================================================ boot
async function boot() {
  if (!gl) { document.body.innerHTML = '<p style="color:#f80;font:20px sans-serif;padding:40px">WebGL2 no disponible. Actualiza el driver de la GPU.</p>'; return; }
  gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, true);
  quadVao = gl.createVertexArray();
  gl.bindVertexArray(quadVao);
  const vb = gl.createBuffer();
  gl.bindBuffer(gl.ARRAY_BUFFER, vb);
  gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 1, -1, -1, 1, 1, 1]), gl.STATIC_DRAW);
  gl.enableVertexAttribArray(0);
  gl.vertexAttribPointer(0, 2, gl.FLOAT, false, 0, 0);
  targets = { a: makeTarget(), b: makeTarget(), t: makeTarget(), x: makeTarget() };
  transProg = makeProgram(TRANSITION_FS);
  copyProg = makeProgram(COPY_FS);
  textProg = makeProgram(TEXT_FS);

  settings = await window.api.getSettings();
  for (const s of await window.api.getShaders()) {
    try { shaders[s.name] = loadISF(s.name, s.source); }
    catch (e) { errors.push(`Shader ${s.name}: ${String(e.message).slice(0, 200)}`); console.error(s.name, e); }
  }
  videoFiles = await window.api.listVideos();
  videoSlots.push(makeVideoSlot(), makeVideoSlot(), makeVideoSlot());
  loadLogo(settings.logoPath);
  await startAudio(settings.audioDeviceId);
  st.dj.windowStart = now(); planDj(now());

  window.api.on('settings', async (s) => {
    const audioChanged = s.audioDeviceId !== settings.audioDeviceId;
    const logoChanged = s.logoPath !== settings.logoPath;
    const djChanged = s.djEveryMin !== settings.djEveryMin;
    settings = s;
    if (audioChanged) await startAudio(s.audioDeviceId);
    if (logoChanged) loadLogo(s.logoPath);
    if (djChanged) { st.dj.windowStart = now(); planDj(now()); }
  });
  window.api.on('videos-changed', async () => { videoFiles = await window.api.listVideos(); badVideos.clear(); });
  window.api.on('command', command);
  requestAnimationFrame(frame);
}
boot();
