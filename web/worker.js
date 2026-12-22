// Tessellates STEP / IGES / BREP with OpenCascade (occt-import-js, WebAssembly)
importScripts('vendor/occt-import-js.js');

let occtPromise = null;

onmessage = async (ev) => {
  const { buffer, ext, params } = ev.data;
  try {
    occtPromise = occtPromise || occtimportjs({ locateFile: (p) => 'vendor/' + p });
    const occt = await occtPromise;
    const content = new Uint8Array(buffer);
    let res;
    if (ext === 'iges' || ext === 'igs') res = occt.ReadIgesFile(content, params);
    else if (ext === 'brep' || ext === 'brp') res = occt.ReadBrepFile(content, params);
    else res = occt.ReadStepFile(content, params);

    if (!res || !res.success) { postMessage({ error: 'OpenCascade non è riuscito a leggere il file.' }); return; }

    // Pack into typed arrays so the transfer to the page is cheap
    const transfer = [];
    const meshes = res.meshes.map((m) => {
      const pos = new Float32Array(m.attributes.position.array);
      const nrm = m.attributes.normal ? new Float32Array(m.attributes.normal.array) : null;
      const idx = new Uint32Array(m.index.array);
      transfer.push(pos.buffer, idx.buffer);
      if (nrm) transfer.push(nrm.buffer);
      return { name: m.name, color: m.color || null, faces: m.brep_faces || [], pos, nrm, idx };
    });
    postMessage({ meshes, root: res.root }, transfer);
  } catch (e) {
    postMessage({ error: String(e && e.message || e) });
  }
};
