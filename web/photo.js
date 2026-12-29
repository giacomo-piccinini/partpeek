// HEIC / HEIF photo viewer: fit, zoom, pan, and previous / next photo of the folder in the window.
import { handToHost } from './host.js';

const qs = new URLSearchParams(location.search);
const PREVIEW = qs.has('preview');
if (PREVIEW) document.body.classList.add('preview');

const $ = (id) => document.getElementById(id);
const statusEl = $('status'), bar = $('bar'), info = $('info'), canvas = $('photo');
const g = canvas.getContext('2d', { colorSpace: 'display-p3' });

// ---------- view: device pixels, (cx, cy) = photo point at the center of the pane ----------
let photo = null;
let fitted = true, scale = 1, cx = 0, cy = 0;

const fitScale = () => Math.min(canvas.width / photo.width, canvas.height / photo.height, 1);

function render() {
  g.clearRect(0, 0, canvas.width, canvas.height);
  if (!photo) return;
  if (fitted) { scale = fitScale(); cx = photo.width / 2; cy = photo.height / 2; }
  // Keep the photo in the pane: centered when smaller, no empty border when bigger
  const clamp = (c, size, pane) => (size * scale <= pane ? size / 2 : Math.min(Math.max(c, pane / 2 / scale), size - pane / 2 / scale));
  cx = clamp(cx, photo.width, canvas.width);
  cy = clamp(cy, photo.height, canvas.height);
  g.imageSmoothingEnabled = scale < 3;
  g.imageSmoothingQuality = 'high';
  g.drawImage(photo, Math.round(canvas.width / 2 - cx * scale), Math.round(canvas.height / 2 - cy * scale),
              Math.round(photo.width * scale), Math.round(photo.height * scale));
}

function resize() {
  canvas.width = Math.max(1, Math.round(window.innerWidth * devicePixelRatio));
  canvas.height = Math.max(1, Math.round(window.innerHeight * devicePixelRatio));
  render();
}
window.addEventListener('resize', resize);
resize();

function zoomTo(next, x = canvas.width / 2, y = canvas.height / 2) {
  if (!photo) return;
  const min = fitScale();
  next = Math.min(Math.max(next, min), 8);
  const dx = x - canvas.width / 2, dy = y - canvas.height / 2;
  cx += dx / scale - dx / next;
  cy += dy / scale - dy / next;
  scale = next;
  fitted = next === min;
  render();
}
function fit() { fitted = true; render(); }

// ---------- loading ----------
function setStatus(html, kind) {
  statusEl.className = kind || '';
  statusEl.innerHTML = html;
}
function escapeHtml(s) { return String(s).replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c])); }

const worker = new Worker('photo-worker.js');
let pending = null;
function decode(buffer) {
  return new Promise((resolve, reject) => {
    pending = { resolve, reject };
    worker.postMessage({ buffer }, [buffer]);
  });
}
worker.onmessage = (ev) => (ev.data.error ? pending.reject(new Error(ev.data.error)) : pending.resolve(ev.data));
worker.onerror = (e) => { if (pending) pending.reject(new Error(e.message || 'Errore nel worker')); };

let current = '', wanted = null, busy = false;

// One photo at a time: while one is decoding only the last one asked for is kept,
// so holding an arrow key does not pile up work.
async function show(name) {
  current = name;
  wanted = name;
  updateNav();
  if (busy) return;
  busy = true;
  while (wanted !== null) {
    const n = wanted;
    wanted = null;
    await load(n);
  }
  busy = false;
}

async function load(name) {
  setStatus('<div class="spin"></div>' + (photo ? '' : `<div>Apertura di <b>${escapeHtml(name)}</b>…</div>`));
  try {
    const r = await fetch(folder + encodeURIComponent(name));
    if (!r.ok) throw new Error('HTTP ' + r.status);
    const buffer = await r.arrayBuffer();
    const bytes = buffer.byteLength;
    const res = await decode(buffer);
    if (wanted !== null) { res.bitmap.close(); return; }
    if (photo) photo.close();
    photo = res.bitmap;
    fit();
    $('infoName').textContent = name;
    $('infoMeta').textContent = describe(photo, bytes, res.exif);
    info.classList.remove('hide');
    setStatus('', 'hidden');
  } catch (e) {
    if (wanted !== null) return;
    if (photo) photo.close();
    photo = null;
    render();
    info.classList.add('hide');
    setStatus(`Impossibile aprire <b>${escapeHtml(name)}</b><br>${escapeHtml(e.message)}`, 'error');
  }
  bar.classList.remove('hide');
  document.title = name + ' — PartPeek';
}

function describe(p, bytes, exif) {
  const parts = [`${p.width} × ${p.height}`, (bytes / 1048576).toLocaleString('it-IT', { maximumFractionDigits: 1 }) + ' MB'];
  const d = /^(\d{4}):(\d\d):(\d\d) (\d\d):(\d\d)/.exec(exif.date || '');
  if (d && d[1] !== '0000') parts.push(`${d[3]}/${d[2]}/${d[1]} ${d[4]}:${d[5]}`);
  if (exif.model) parts.push(exif.model);
  return parts.join(' · ');
}

// ---------- previous / next: the host sends the photos in the folder ----------
let list = [];
function updateNav() {
  const i = list.indexOf(current);
  const many = i >= 0 && list.length > 1;
  for (const id of ['prevBtn', 'nextBtn']) $(id).classList.toggle('hide', !many);
  $('prevBtn').disabled = i <= 0;
  $('nextBtn').disabled = i >= list.length - 1;
}
function step(d) {
  const i = list.indexOf(current);
  if (i >= 0 && list[i + d] !== undefined) show(list[i + d]);
}
const host = window.chrome && window.chrome.webview;
if (host && !PREVIEW) {
  host.addEventListener('message', (e) => {
    if (typeof e.data !== 'string') return;
    list = e.data.split('\n').sort(new Intl.Collator('it', { numeric: true, sensitivity: 'base' }).compare);
    current = list.find((n) => n.toLowerCase() === current.toLowerCase()) || current;
    updateNav();
  });
  host.postMessage('photos');
}

// ---------- UI ----------
bar.addEventListener('click', (ev) => {
  const b = ev.target.closest('button'); if (!b) return;
  const act = b.dataset.act;
  if (act === 'prev') step(-1);
  if (act === 'next') step(1);
  if (act === 'fit') fit();
  if (act === 'full') zoomTo(1);
  if (act === 'open') $('picker').click();
  b.blur();
});
window.addEventListener('keydown', (e) => {
  if (e.ctrlKey || e.altKey || e.metaKey) return;
  const k = e.key.toLowerCase();
  if (k === 'arrowleft' || k === 'pageup') step(-1);
  else if (k === 'arrowright' || k === 'pagedown') step(1);
  else if (k === 'f' || k === '0') fit();
  else if (k === '1') zoomTo(1);
  else if (k === '+') zoomTo(scale * 1.25);
  else if (k === '-') zoomTo(scale / 1.25);
  else if (k === 'o' && !PREVIEW) $('picker').click();
});
canvas.addEventListener('wheel', (e) => {
  e.preventDefault();
  zoomTo(scale * Math.exp(-e.deltaY * 0.0015), e.offsetX * devicePixelRatio, e.offsetY * devicePixelRatio);
}, { passive: false });
canvas.addEventListener('dblclick', (e) => {
  if (fitted) zoomTo(1, e.offsetX * devicePixelRatio, e.offsetY * devicePixelRatio); else fit();
});
canvas.addEventListener('pointerdown', (e) => {
  if (e.button !== 0) return;
  canvas.setPointerCapture(e.pointerId);
  canvas.classList.add('moving');
});
canvas.addEventListener('pointermove', (e) => {
  if (!canvas.hasPointerCapture(e.pointerId) || !photo) return;
  cx -= e.movementX / scale;
  cy -= e.movementY / scale;
  render();
});
canvas.addEventListener('lostpointercapture', () => canvas.classList.remove('moving'));

$('picker').addEventListener('change', (e) => handToHost(e.target.files[0]));
window.addEventListener('dragover', (e) => e.preventDefault());
window.addEventListener('drop', (e) => { e.preventDefault(); if (!PREVIEW) handToHost(e.dataTransfer.files[0]); });
if (PREVIEW) $('openBtn').classList.add('hide');

// ---------- startup: file handed over by the host app ----------
const src = qs.get('file') || '';
const folder = src.slice(0, src.lastIndexOf('/') + 1);
if (src) show(qs.get('name'));
