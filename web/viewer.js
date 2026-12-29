import * as THREE from 'three';
import { OrbitControls } from './vendor/OrbitControls.js';
import { handToHost } from './host.js';

const qs = new URLSearchParams(location.search);
const PREVIEW = qs.has('preview');
if (PREVIEW) document.body.classList.add('preview');

const $ = (id) => document.getElementById(id);
const statusEl = $('status'), bar = $('bar'), info = $('info');

// ---------- scene ----------
const renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true, logarithmicDepthBuffer: false });
renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
$('view').appendChild(renderer.domElement);

const scene = new THREE.Scene();
const camera = new THREE.PerspectiveCamera(35, 1, 0.1, 1e6);
camera.up.set(0, 0, 1);                       // CAD convention: Z up
scene.add(camera);

scene.add(new THREE.HemisphereLight(0xffffff, 0x8a8f96, 1.6));
const key = new THREE.DirectionalLight(0xffffff, 1.6); key.position.set(1, 1.5, 2); camera.add(key);
const fill = new THREE.DirectionalLight(0xffffff, 0.5); fill.position.set(-2, -1, 0.5); camera.add(fill);

const controls = new OrbitControls(camera, renderer.domElement);
controls.enableDamping = false;
controls.screenSpacePanning = true;
controls.zoomToCursor = true;
controls.addEventListener('change', render);

const model = new THREE.Group();
scene.add(model);
let edgesGroup = null;
let bounds = null;
let showEdges = true, showWire = false;

function render() { renderer.render(scene, camera); }

function resize() {
  const w = window.innerWidth, h = window.innerHeight;
  renderer.setSize(w, h, false);
  renderer.domElement.style.width = w + 'px';
  renderer.domElement.style.height = h + 'px';
  camera.aspect = w / Math.max(h, 1);
  camera.updateProjectionMatrix();
  render();
}
window.addEventListener('resize', resize);
resize();

// ---------- views ----------
const VIEWS = {
  iso:   new THREE.Vector3(1, -1, 0.8),
  front: new THREE.Vector3(0, -1, 0),
  top:   new THREE.Vector3(0, 0, 1),
  right: new THREE.Vector3(1, 0, 0),
};

function setView(name) {
  if (!bounds) return;
  const dir = VIEWS[name].clone().normalize();
  const sphere = bounds.getBoundingSphere(new THREE.Sphere());
  const r = Math.max(sphere.radius, 1e-3);
  const fov = THREE.MathUtils.degToRad(camera.fov);
  const fitFov = camera.aspect < 1 ? 2 * Math.atan(Math.tan(fov / 2) * camera.aspect) : fov;
  const dist = r / Math.sin(fitFov / 2) * 1.05;
  camera.up.set(0, 0, 1);
  if (name === 'top') camera.up.set(0, 1, 0);
  camera.position.copy(sphere.center).addScaledVector(dir, dist);
  camera.near = Math.max(dist / 1000, 1e-3);
  camera.far = dist * 100;
  camera.updateProjectionMatrix();
  controls.target.copy(sphere.center);
  controls.update();
  render();
}

// ---------- materials ----------
const matCache = new Map();
function material(rgb) {
  const k = rgb ? rgb.map((v) => v.toFixed(3)).join(',') : 'default';
  if (!matCache.has(k)) {
    const c = rgb ? new THREE.Color().setRGB(...rgb.map((v) => (v > 1 ? v / 255 : v)), THREE.SRGBColorSpace)
                  : new THREE.Color(0xb9c2cc);
    matCache.set(k, new THREE.MeshStandardMaterial({
      color: c, metalness: 0.15, roughness: 0.55, side: THREE.DoubleSide,
      polygonOffset: true, polygonOffsetFactor: 1, polygonOffsetUnits: 1,
    }));
  }
  return matCache.get(k);
}
const edgeMat = new THREE.LineBasicMaterial({ color: 0x20262d, transparent: true, opacity: 0.55 });

// ---------- loading ----------
function setStatus(html, kind) {
  statusEl.className = kind === 'hidden' ? 'hidden' : (kind || '');
  statusEl.innerHTML = html;
}

function clearModel() {
  model.traverse((o) => { if (o.geometry) o.geometry.dispose(); });
  model.clear();
  if (edgesGroup) { edgesGroup.traverse((o) => o.geometry && o.geometry.dispose()); scene.remove(edgesGroup); }
  edgesGroup = null; bounds = null;
}

let worker = null;
function tessellate(buffer, ext) {
  return new Promise((resolve, reject) => {
    worker = worker || new Worker('worker.js');
    worker.onmessage = (ev) => (ev.data.error ? reject(new Error(ev.data.error)) : resolve(ev.data));
    worker.onerror = (e) => reject(new Error(e.message || 'Errore nel worker'));
    const params = {
      linearUnit: 'millimeter',
      linearDeflectionType: 'bounding_box_ratio',
      linearDeflection: PREVIEW ? 0.003 : 0.001,
      angularDeflection: PREVIEW ? 0.8 : 0.5,
    };
    worker.postMessage({ buffer, ext, params }, [buffer]);
  });
}

async function loadBuffer(buffer, name) {
  const ext = (name.split('.').pop() || 'step').toLowerCase();
  const sizeMb = buffer.byteLength / 1048576;
  setStatus(`<div class="spin"></div><div>Lettura di <b>${escapeHtml(name)}</b> (${sizeMb.toFixed(1)} MB)…</div>`);
  info.classList.add('hide');
  const t0 = performance.now();
  let data;
  try { data = await tessellate(buffer, ext); }
  catch (e) { setStatus(`Impossibile aprire <b>${escapeHtml(name)}</b><br>${escapeHtml(e.message)}`, 'error'); return; }

  clearModel();
  let tris = 0;
  for (const m of data.meshes) {
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.BufferAttribute(m.pos, 3));
    if (m.nrm && m.nrm.length === m.pos.length) g.setAttribute('normal', new THREE.BufferAttribute(m.nrm, 3));
    else g.computeVertexNormals();
    g.setIndex(new THREE.BufferAttribute(m.idx, 1));
    tris += m.idx.length / 3;

    let mat = material(m.color);
    const faceColored = m.faces.some((f) => f.color);
    if (faceColored) {
      const mats = [mat];
      const slot = new Map([['base', 0]]);
      for (const f of m.faces) {
        const k = f.color ? f.color.join(',') : 'base';
        if (!slot.has(k)) { slot.set(k, mats.length); mats.push(material(f.color)); }
        g.addGroup(f.first * 3, (f.last - f.first + 1) * 3, slot.get(k));
      }
      mat = mats;
    }
    const mesh = new THREE.Mesh(g, mat);
    mesh.name = m.name || '';
    model.add(mesh);
  }

  bounds = new THREE.Box3().setFromObject(model);
  if (bounds.isEmpty()) { setStatus(`Il file <b>${escapeHtml(name)}</b> non contiene geometria visualizzabile.`, 'error'); return; }

  edgesGroup = null;
  if (showEdges) buildEdges(tris);

  const size = bounds.getSize(new THREE.Vector3());
  const fmt = (v) => (v >= 100 ? v.toFixed(0) : v >= 10 ? v.toFixed(1) : v.toFixed(2));
  $('infoName').textContent = name;
  $('infoMeta').textContent =
    `${fmt(size.x)} × ${fmt(size.y)} × ${fmt(size.z)} mm · ${data.meshes.length} ${data.meshes.length === 1 ? 'corpo' : 'corpi'}` +
    (PREVIEW ? '' : ` · ${Math.round(tris).toLocaleString('it-IT')} triangoli · ${((performance.now() - t0) / 1000).toFixed(1)} s`);
  info.classList.remove('hide');
  bar.classList.remove('hide');
  setStatus('', 'hidden');
  document.title = name + ' — PartPeek';
  applyWire();
  setView('iso');
}

function buildEdges(tris) {
  if (edgesGroup) return;
  if (tris > 3e6) return;                       // too heavy, skip silently
  edgesGroup = new THREE.Group();
  model.children.forEach((mesh) => {
    const e = new THREE.LineSegments(new THREE.EdgesGeometry(mesh.geometry, 28), edgeMat);
    edgesGroup.add(e);
  });
  scene.add(edgesGroup);
}

function applyWire() {
  for (const m of matCache.values()) m.wireframe = showWire;
  if (edgesGroup) edgesGroup.visible = showEdges && !showWire;
  render();
}

function escapeHtml(s) { return String(s).replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c])); }

// ---------- UI ----------
bar.addEventListener('click', (ev) => {
  const b = ev.target.closest('button'); if (!b) return;
  if (b.dataset.view) setView(b.dataset.view);
  const act = b.dataset.act;
  if (act === 'fit') setView('iso');
  if (act === 'edges') toggleEdges(b);
  if (act === 'wire') { showWire = !showWire; b.classList.toggle('on', showWire); applyWire(); }
  if (act === 'open') $('picker').click();
});
function toggleEdges(b) {
  showEdges = !showEdges;
  (b || bar.querySelector('[data-act=edges]')).classList.toggle('on', showEdges);
  if (showEdges && !edgesGroup && model.children.length) buildEdges(0);
  applyWire();
}
window.addEventListener('keydown', (e) => {
  if (e.ctrlKey || e.altKey || e.metaKey) return;
  const k = e.key.toLowerCase();
  if (k === 'f' || k === '0') setView('iso');
  else if (k === '1') setView('front');
  else if (k === '7') setView('top');
  else if (k === '3') setView('right');
  else if (k === 'e') toggleEdges();
  else if (k === 'w') bar.querySelector('[data-act=wire]').click();
  else if (k === 'o' && !PREVIEW) $('picker').click();
});

async function openFile(file) {
  if (!file) return;
  if (/\.hei[cf]$/i.test(file.name)) { handToHost(file); return; }   // photos have their own page
  loadBuffer(await file.arrayBuffer(), file.name);
}
$('picker').addEventListener('change', (e) => openFile(e.target.files[0]));
statusEl.addEventListener('click', (e) => { if (e.target.closest('#drop')) $('picker').click(); });
window.addEventListener('dragover', (e) => { e.preventDefault(); document.body.classList.add('dragging'); });
window.addEventListener('dragleave', () => document.body.classList.remove('dragging'));
window.addEventListener('drop', (e) => {
  e.preventDefault(); document.body.classList.remove('dragging');
  if (!PREVIEW) openFile(e.dataTransfer.files[0]);
});
if (PREVIEW) $('openBtn').classList.add('hide');

// ---------- startup: file handed over by the host app ----------
const src = qs.get('file');
if (src) {
  const name = qs.get('name') || 'modello.step';
  setStatus(`<div class="spin"></div><div>Apertura di <b>${escapeHtml(name)}</b>…</div>`);
  fetch(src)
    .then((r) => { if (!r.ok) throw new Error('HTTP ' + r.status); return r.arrayBuffer(); })
    .then((buf) => loadBuffer(buf, name))
    .catch((e) => setStatus(`Impossibile leggere <b>${escapeHtml(name)}</b><br>${escapeHtml(e.message)}`, 'error'));
}
