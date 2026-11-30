// OskyVisuals - proceso principal
const { app, BrowserWindow, ipcMain, screen, dialog, powerSaveBlocker, session } = require('electron');
const path = require('path');
const fs = require('fs');

// Laptops con Intel + NVIDIA: pedir la GPU de alto rendimiento
app.commandLine.appendSwitch('force_high_performance_gpu');
app.commandLine.appendSwitch('ignore-gpu-blocklist');
app.commandLine.appendSwitch('disable-renderer-backgrounding');
app.commandLine.appendSwitch('disable-background-timer-throttling');
app.commandLine.appendSwitch('autoplay-policy', 'no-user-gesture-required');

const ROOT = path.join(__dirname, '..');
const SETTINGS_FILE = () => path.join(app.getPath('userData'), 'settings.json');

const DEFAULTS = {
  displayId: null,
  audioDeviceId: 'default',
  videoFolder: '',
  logoPath: path.join(ROOT, 'assets', 'osky.png'),
  sceneSeconds: 45,
  videoShare: 0.6,          // 60 % escenas con tus videos, 40 % generadores 3D
  djEveryMin: 20,
  djDuration: 6,
  djEnabled: true,
  overlay: true,            // esfera 3D encima de algunos videos
  hue: 0.07,                // naranja de marca
  drift: 0.3,
  sensBass: 1.0, sensMid: 1.0, sensTreble: 1.0,
  autoStart: false,
  disabledScenes: [],
  // texto en pantalla
  textOn: false,
  text: 'OSKY',
  textFont: 'Impact',
  textSize: 160,
  textColor: '#ffffff',
  textGlow: '#ff7a1a',
  textPos: 'bottom',
  textStyle: 'pulse',
  textOpacity: 1.0
};

let settings = { ...DEFAULTS };
let controlWin = null;
let outputWin = null;
let psbId = null;

function loadSettings() {
  try {
    const s = JSON.parse(fs.readFileSync(SETTINGS_FILE(), 'utf8'));
    settings = { ...DEFAULTS, ...s };
    if (!settings.logoPath || !fs.existsSync(settings.logoPath)) settings.logoPath = DEFAULTS.logoPath;
  } catch (e) { settings = { ...DEFAULTS }; }
}
function saveSettings() {
  try { fs.writeFileSync(SETTINGS_FILE(), JSON.stringify(settings, null, 2)); } catch (e) { console.error(e); }
}

function listDisplays() {
  const primary = screen.getPrimaryDisplay().id;
  return screen.getAllDisplays().map((d, i) => ({
    id: d.id,
    label: `Pantalla ${i + 1}${d.id === primary ? ' (principal)' : ''} - ${d.size.width}x${d.size.height}` + (d.label ? ` - ${d.label}` : ''),
    primary: d.id === primary
  }));
}

function readShaders() {
  const dir = path.join(ROOT, 'shaders');
  return fs.readdirSync(dir).filter(f => f.toLowerCase().endsWith('.fs')).map(f => ({
    name: f.replace(/\.fs$/i, ''),
    source: fs.readFileSync(path.join(dir, f), 'utf8')
  }));
}

const VIDEO_EXT = ['.mp4', '.m4v', '.mov', '.webm', '.mkv', '.ogv'];
function listVideos(folder) {
  if (!folder || !fs.existsSync(folder)) return [];
  const out = [];
  const walk = (d, depth) => {
    for (const f of fs.readdirSync(d, { withFileTypes: true })) {
      const p = path.join(d, f.name);
      if (f.isDirectory() && depth < 2) walk(p, depth + 1);
      else if (VIDEO_EXT.includes(path.extname(f.name).toLowerCase())) out.push(p);
    }
  };
  try { walk(folder, 0); } catch (e) { console.error(e); }
  return out.sort();
}

function createControl() {
  controlWin = new BrowserWindow({
    width: 560, height: 900, minWidth: 480,
    title: 'OskyVisuals - Control',
    backgroundColor: '#0d0d10',
    autoHideMenuBar: true,
    webPreferences: { preload: path.join(__dirname, 'preload.js'), contextIsolation: true, nodeIntegration: false }
  });
  controlWin.loadFile(path.join(__dirname, 'control.html'));
  controlWin.on('closed', () => { controlWin = null; if (outputWin) outputWin.close(); app.quit(); });
}

function startOutput() {
  if (outputWin) { outputWin.close(); outputWin = null; }
  const displays = screen.getAllDisplays();
  let d = displays.find(x => x.id === settings.displayId);
  if (!d) d = displays.find(x => x.id !== screen.getPrimaryDisplay().id) || screen.getPrimaryDisplay();
  const b = process.env.OSKY_TEST ? { x: d.bounds.x + 40, y: d.bounds.y + 40, width: 960, height: 540 } : d.bounds;
  const testMode = !!process.env.OSKY_TEST;
  outputWin = new BrowserWindow({
    x: b.x, y: b.y, width: b.width, height: b.height,
    frame: false, fullscreen: !testMode, backgroundColor: '#000000',
    autoHideMenuBar: true, show: false,
    title: 'OskyVisuals - Salida',
    webPreferences: {
      preload: path.join(__dirname, 'preload.js'),
      contextIsolation: true, nodeIntegration: false,
      backgroundThrottling: false
    }
  });
  outputWin.loadFile(path.join(__dirname, 'output.html'));
  if (process.env.OSKY_TEST) outputWin.webContents.on('console-message', (ev) => console.log('[out]', ev.level, ev.message, ev.lineNumber));
  outputWin.once('ready-to-show', () => {
    outputWin.setBounds(b);
    outputWin.show();
    if (!testMode) { outputWin.setFullScreen(true); outputWin.setAlwaysOnTop(true, 'screen-saver'); }
  });
  outputWin.on('closed', () => { outputWin = null; if (controlWin) controlWin.webContents.send('output-state', false); });
  if (psbId === null) psbId = powerSaveBlocker.start('prevent-display-sleep');
  if (controlWin) controlWin.webContents.send('output-state', true);
}

function stopOutput() {
  if (outputWin) outputWin.close();
  outputWin = null;
  if (psbId !== null) { powerSaveBlocker.stop(psbId); psbId = null; }
}

app.whenReady().then(() => {
  // permitir micro/linea de entrada sin dialogos
  session.defaultSession.setPermissionRequestHandler((wc, perm, cb) => cb(['media', 'audioCapture', 'mediaKeySystem', 'fullscreen'].includes(perm)));
  session.defaultSession.setPermissionCheckHandler(() => true);

  loadSettings();
  createControl();
  if (settings.autoStart) setTimeout(startOutput, 1500);

  screen.on('display-added', () => controlWin && controlWin.webContents.send('displays', listDisplays()));
  screen.on('display-removed', () => controlWin && controlWin.webContents.send('displays', listDisplays()));
});

app.on('window-all-closed', () => app.quit());

// ---------- IPC ----------
ipcMain.handle('get-init', () => ({ settings, displays: listDisplays(), outputRunning: !!outputWin }));
ipcMain.handle('get-shaders', () => readShaders());
ipcMain.handle('list-videos', () => listVideos(settings.videoFolder));
ipcMain.handle('get-settings', () => settings);

ipcMain.on('set-settings', (e, patch) => {
  settings = { ...settings, ...patch };
  saveSettings();
  if (outputWin) outputWin.webContents.send('settings', settings);
});

ipcMain.handle('pick-folder', async () => {
  const r = await dialog.showOpenDialog(controlWin, { title: 'Carpeta de videos', properties: ['openDirectory'] });
  if (r.canceled || !r.filePaths[0]) return null;
  settings.videoFolder = r.filePaths[0]; saveSettings();
  if (outputWin) outputWin.webContents.send('videos-changed');
  return { folder: settings.videoFolder, count: listVideos(settings.videoFolder).length };
});
ipcMain.handle('pick-logo', async () => {
  const r = await dialog.showOpenDialog(controlWin, { title: 'Imagen del DJ', properties: ['openFile'], filters: [{ name: 'Imagen', extensions: ['png', 'jpg', 'jpeg', 'webp'] }] });
  if (r.canceled || !r.filePaths[0]) return null;
  settings.logoPath = r.filePaths[0]; saveSettings();
  if (outputWin) outputWin.webContents.send('settings', settings);
  return settings.logoPath;
});
ipcMain.handle('count-videos', () => listVideos(settings.videoFolder).length);

ipcMain.on('start-output', () => startOutput());
ipcMain.on('stop-output', () => stopOutput());
ipcMain.on('command', (e, cmd) => { if (outputWin) outputWin.webContents.send('command', cmd); });
ipcMain.on('stats', (e, s) => { if (controlWin) controlWin.webContents.send('stats', s); });
ipcMain.on('output-escape', () => stopOutput());

// ---------- modo de prueba (solo desarrollo): OSKY_TEST=1 ----------
if (process.env.OSKY_TEST) {
  app.setPath('userData', path.join(ROOT, 'test', 'userdata'));
  app.whenReady().then(() => {
    settings = { ...settings, videoFolder: path.join(ROOT, 'test', 'videos'), sceneSeconds: Number(process.env.OSKY_SCENE || 6), autoStart: false, videoShare: Number(process.env.OSKY_SHARE ?? 0.6), textOn: !!process.env.OSKY_TEXT, text: process.env.OSKY_TEXT || settings.text, textStyle: process.env.OSKY_TEXTSTYLE || settings.textStyle };
    const out = path.join(ROOT, 'test', 'out');
    const statsLog = [];
    ipcMain.on('stats', (e, s) => statsLog.push(s));
    setTimeout(() => startOutput(), 1500);
    const shots = (process.env.OSKY_SHOTS || '5,9,13,17,21').split(',').map(Number);
    shots.forEach((sec, i) => setTimeout(async () => {
      if (!outputWin) return;
      if (i === 2) outputWin.webContents.send('command', 'dj');
      const img = await outputWin.webContents.capturePage();
      fs.writeFileSync(path.join(out, `out_${i}.png`), img.resize({ width: 960 }).toPNG());
      const last = statsLog[statsLog.length - 1];
      console.log('SHOT', i, last ? JSON.stringify({ fps: last.fps.toFixed(1), scene: last.scene, bass: last.bass.toFixed(2), demo: last.demo, err: last.errors }) : 'no stats');
    }, sec * 1000 + 1500));
    setTimeout(async () => {
      const img = await controlWin.webContents.capturePage();
      fs.writeFileSync(path.join(out, 'control.png'), img.toPNG());
      app.exit(0);
    }, (Math.max(...shots) + 3) * 1000);
  });
}
