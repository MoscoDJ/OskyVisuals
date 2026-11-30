const { contextBridge, ipcRenderer } = require('electron');

// ruta local -> file:// URL (Windows y Linux), sin depender del modulo 'url' (no disponible en sandbox)
function toFileUrl(p) {
  let q = String(p).replace(/\\/g, '/');
  if (!q.startsWith('/')) q = '/' + q;
  return 'file://' + q.split('/').map(seg => /^[A-Za-z]:$/.test(seg) ? seg : encodeURIComponent(seg)).join('/');
}

contextBridge.exposeInMainWorld('api', {
  getInit: () => ipcRenderer.invoke('get-init'),
  getShaders: () => ipcRenderer.invoke('get-shaders'),
  listVideos: () => ipcRenderer.invoke('list-videos'),
  countVideos: () => ipcRenderer.invoke('count-videos'),
  getSettings: () => ipcRenderer.invoke('get-settings'),
  setSettings: (patch) => ipcRenderer.send('set-settings', patch),
  pickFolder: () => ipcRenderer.invoke('pick-folder'),
  pickLogo: () => ipcRenderer.invoke('pick-logo'),
  startOutput: () => ipcRenderer.send('start-output'),
  stopOutput: () => ipcRenderer.send('stop-output'),
  command: (c) => ipcRenderer.send('command', c),
  sendStats: (s) => ipcRenderer.send('stats', s),
  escape: () => ipcRenderer.send('output-escape'),
  fileUrl: (p) => toFileUrl(p),
  on: (ch, fn) => {
    const ok = ['settings', 'command', 'stats', 'output-state', 'displays', 'videos-changed'];
    if (ok.includes(ch)) ipcRenderer.on(ch, (e, ...a) => fn(...a));
  }
});
