'use strict';
const $ = (id) => document.getElementById(id);
let S = null;
let running = false;

const SCENE_LABELS = {
  RobotHead: 'Robot 3D', HoloFace: 'Cara holográfica', Silhouettes: 'Siluetas', Tunnel3D: 'Túnel 3D',
  AudioWarp: 'Video: deformación', NeonEdges: 'Video: neón', VideoCube3D: 'Video: cubo 3D', Kaleido: 'Video: caleidoscopio'
};

function set(patch) { Object.assign(S, patch); window.api.setSettings(patch); }

async function fillAudio() {
  const sel = $('audio');
  try {
    // pedir permiso una vez para obtener los nombres de los dispositivos
    const s = await navigator.mediaDevices.getUserMedia({ audio: true });
    s.getTracks().forEach(t => t.stop());
  } catch (e) { /* sin permiso o sin dispositivos */ }
  const devs = (await navigator.mediaDevices.enumerateDevices()).filter(d => d.kind === 'audioinput');
  sel.innerHTML = '';
  const def = document.createElement('option'); def.value = 'default'; def.textContent = 'Predeterminada del sistema'; sel.appendChild(def);
  for (const d of devs) {
    if (d.deviceId === 'default' || d.deviceId === 'communications') continue;
    const o = document.createElement('option'); o.value = d.deviceId; o.textContent = d.label || 'Entrada ' + d.deviceId.slice(0, 6);
    sel.appendChild(o);
  }
  sel.value = [...sel.options].some(o => o.value === S.audioDeviceId) ? S.audioDeviceId : 'default';
}

function fillDisplays(list) {
  const sel = $('display');
  sel.innerHTML = '';
  for (const d of list) { const o = document.createElement('option'); o.value = d.id; o.textContent = d.label; sel.appendChild(o); }
  if (S.displayId && list.some(d => d.id === S.displayId)) sel.value = S.displayId;
  else { const ext = list.find(d => !d.primary) || list[0]; sel.value = ext.id; set({ displayId: ext.id }); }
}

async function fillScenes() {
  const box = $('scenes');
  box.innerHTML = '';
  const names = Object.keys(SCENE_LABELS);
  for (const n of names) {
    const l = document.createElement('label'); l.className = 'chk'; l.style.margin = '2px 0';
    const c = document.createElement('input'); c.type = 'checkbox'; c.checked = !S.disabledScenes.includes(n);
    c.onchange = () => {
      const dis = new Set(S.disabledScenes);
      if (c.checked) dis.delete(n); else dis.add(n);
      set({ disabledScenes: [...dis] });
    };
    const sp = document.createElement('span'); sp.textContent = SCENE_LABELS[n];
    l.append(c, sp); box.appendChild(l);
  }
}

async function updateVidCount() {
  const n = await window.api.countVideos();
  $('vidCount').textContent = S.videoFolder ? `${n} video(s) encontrados (mp4, mov, webm, mkv). Recomendado: MP4 H.264 1080p.` : '';
}

function bindRange(id, fmt) {
  const el = $(id);
  el.value = S[id];
  const show = () => { if (fmt) fmt(Number(el.value)); };
  show();
  el.oninput = () => { show(); set({ [id]: Number(el.value) }); };
}
function bindNum(id) { const el = $(id); el.value = S[id]; el.onchange = () => set({ [id]: Number(el.value) }); }
function bindChk(id) { const el = $(id); el.checked = !!S[id]; el.onchange = () => set({ [id]: el.checked }); }

function setRunning(on) {
  running = on;
  $('startBtn').textContent = on ? '■ DETENER SALIDA' : '▶ INICIAR SALIDA';
  $('startBtn').classList.toggle('stop', on);
  $('outState').textContent = on ? 'Salida activa' : 'Salida apagada';
  $('outState').classList.toggle('on', on);
  if (!on) { $('runInfo').textContent = ''; }
}

function hueColor(h) { return `hsl(${Math.round(h * 360)},90%,55%)`; }

async function init() {
  const init = await window.api.getInit();
  S = init.settings;
  fillDisplays(init.displays);
  await fillAudio();
  await fillScenes();
  $('folder').textContent = S.videoFolder || '(ninguna: solo visuales 3D)';
  $('logo').textContent = S.logoPath;
  updateVidCount();
  bindRange('videoShare', v => $('shareTxt').textContent = `(${Math.round(v * 100)} % videos)`);
  bindRange('hue', v => { $('hueTxt').textContent = '■'; $('hueTxt').style.color = hueColor(v); });
  bindRange('drift'); bindRange('sensBass'); bindRange('sensMid'); bindRange('sensTreble');
  bindNum('sceneSeconds'); bindNum('djEveryMin'); bindNum('djDuration');
  bindChk('overlay'); bindChk('djEnabled'); bindChk('autoStart');
  // texto en pantalla
  bindChk('textOn');
  bindRange('textSize', v => $('sizeTxt').textContent = `(${v}px, se ajusta solo si no cabe)`);
  bindRange('textOpacity');
  for (const id of ['textFont', 'textStyle', 'textPos', 'textColor', 'textGlow']) {
    $(id).value = S[id];
    $(id).oninput = () => set({ [id]: $(id).value });
  }
  $('text').value = S.text;
  let tt = null;
  $('text').oninput = () => { clearTimeout(tt); tt = setTimeout(() => set({ text: $('text').value }), 250); };
  document.querySelectorAll('.preset').forEach(b => b.onclick = () => { $('text').value = b.dataset.t; set({ text: b.dataset.t, textOn: true }); $('textOn').checked = true; });
  $('textBtn').onclick = () => window.api.command('text');
  setRunning(init.outputRunning);

  $('display').onchange = () => { set({ displayId: Number($('display').value) }); if (running) window.api.startOutput(); };
  $('audio').onchange = () => set({ audioDeviceId: $('audio').value });
  $('refreshAudio').onclick = fillAudio;
  $('pickFolder').onclick = async () => {
    const r = await window.api.pickFolder();
    if (r) { S.videoFolder = r.folder; $('folder').textContent = r.folder; updateVidCount(); }
  };
  $('pickLogo').onclick = async () => { const p = await window.api.pickLogo(); if (p) { S.logoPath = p; $('logo').textContent = p; } };
  $('startBtn').onclick = () => { if (running) window.api.stopOutput(); else window.api.startOutput(); };
  $('nextBtn').onclick = () => window.api.command('next');
  $('djBtn').onclick = () => window.api.command('dj');
  $('blackBtn').onclick = () => window.api.command('blackout');
  $('hudBtn').onclick = () => window.api.command('hud');

  window.api.on('output-state', setRunning);
  window.api.on('displays', fillDisplays);
  window.api.on('stats', (s) => {
    for (const [k, id] of [['bass', 'Bass'], ['mid', 'Mid'], ['treble', 'Treble']]) {
      $('m' + id).style.width = (s[k] * 100).toFixed(0) + '%';
      $('v' + id).textContent = s[k].toFixed(2);
    }
    $('audioInfo').innerHTML = s.audioOk
      ? (s.demo ? '⚠ <b>Sin señal</b> en la entrada: modo demo (124 BPM). Revisa el cable o el volumen del mixer.' : `✔ Recibiendo audio de <b>${escapeHtml(s.device)}</b>`)
      : '⚠ <b>No se pudo abrir la entrada de audio</b>: modo demo.';
    const dj = s.djShowing ? '<b>en pantalla</b>' : `en ${Math.floor(s.djIn / 60)}:${String(Math.floor(s.djIn % 60)).padStart(2, '0')}`;
    $('runInfo').innerHTML = `FPS <b>${s.fps.toFixed(0)}</b> · Escena: <b>${escapeHtml(s.scene)}</b><br>Siguiente en ${s.nextIn.toFixed(0)} s · DJ ${dj} · Videos: ${s.videos}`;
    $('errs').textContent = (s.errors || []).join('\n');
    if (typeof s.textOn === 'boolean' && s.textOn !== S.textOn) { S.textOn = s.textOn; $('textOn').checked = s.textOn; }
  });
}
function escapeHtml(t) { return String(t).replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c])); }
init();
