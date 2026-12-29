// Decodes HEIC / HEIF photos with libheif (WebAssembly) and reads the EXIF data worth showing.
importScripts('vendor/libheif.js');

let libPromise = null;
function getLib() {
  libPromise = libPromise || (async () => {
    const r = await fetch('vendor/libheif.wasm');
    if (!r.ok) throw new Error('libheif.wasm: HTTP ' + r.status);
    return libheif({ wasmBinary: new Uint8Array(await r.arrayBuffer()) });
  })();
  return libPromise;
}

onmessage = async (ev) => {
  const { buffer } = ev.data;
  try {
    const bytes = new Uint8Array(buffer);
    const isHeif = String.fromCharCode(...bytes.subarray(4, 8)) === 'ftyp';
    let out = null, error = null;
    if (isHeif) {
      try { out = await decodeHeif(await getLib(), bytes); } catch (e) { error = e; }
    }
    if (!out) {
      // Some ".heic" files are really JPEG or PNG with the wrong extension, or AVIF: the browser reads those
      try { out = { bitmap: await createImageBitmap(new Blob([bytes])), exif: {} }; }
      catch (e) { throw error || new Error('Il file non è una foto HEIC valida.'); }
    }
    postMessage({ bitmap: out.bitmap, exif: out.exif }, [out.bitmap]);
  } catch (e) {
    postMessage({ error: String(e && e.message || e) });
  }
};

async function decodeHeif(lib, bytes) {
  const ctx = lib.heif_context_alloc();
  let handle = null, decoded = null;
  try {
    const err = lib.heif_context_read_from_memory(ctx, bytes);
    if (err.code !== lib.heif_error_code.heif_error_Ok) throw new Error('Il file è danneggiato o incompleto (' + err.message + ').');
    handle = lib.heif_js_context_get_primary_image_handle(ctx);
    if (!handle || handle.code) throw new Error('Il file non contiene una foto.');

    // Rotation and mirroring are applied by libheif, so the EXIF orientation must be ignored
    decoded = await lib.heif_js_decode_image2(handle, lib.heif_colorspace.heif_colorspace_RGB,
                                              lib.heif_chroma.heif_chroma_interleaved_RGBA);
    if (!decoded || decoded.code) {
      const why = decoded && decoded.message;
      decoded = null;
      throw new Error('Impossibile decodificare la foto' + (why ? ' (' + why + ').' : '.'));
    }
    const ch = decoded.channels.find((c) => c.id === lib.heif_channel.heif_channel_interleaved);
    const w = ch.width, h = ch.height, row = w * 4;
    let px;
    if (ch.stride === row) px = new Uint8ClampedArray(ch.data.buffer, ch.data.byteOffset, row * h);
    else {
      px = new Uint8ClampedArray(row * h);
      for (let y = 0; y < h; y++) px.set(ch.data.subarray(y * ch.stride, y * ch.stride + row), y * row);
    }
    const colorSpace = isDisplayP3(lib, handle) ? 'display-p3' : 'srgb';
    const bitmap = await createImageBitmap(new ImageData(px, w, h, { colorSpace }));
    let exif = {};
    try { exif = readExif(lib, handle); } catch (e) { /* the photo matters more than its data */ }
    return { bitmap, exif };
  } finally {
    if (decoded && decoded.image) lib.heif_image_release(decoded.image);
    if (handle && !handle.code) lib.heif_image_handle_release(handle);
    lib.heif_context_free(ctx);
  }
}

// ---------- raw libheif calls (the ones that fill a buffer) ----------
function withBuffer(lib, size, fn) {
  const p = lib._malloc(size);
  try { return fn(p); } finally { lib._free(p); }
}
// These functions return a heif_error struct: its address goes first (12 bytes: code, subcode, message)
function readBytes(lib, size, call) {
  return withBuffer(lib, 12, (err) => withBuffer(lib, size, (p) => {
    call(err, p);
    if (lib.HEAP32[err / 4] !== 0) throw new Error('libheif error ' + lib.HEAP32[err / 4]);
    return lib.HEAPU8.slice(p, p + size);
  }));
}

// iPhones store Display P3 colors: shown as sRGB they would look washed out.
// Recognized from the red primary of the ICC profile (P3 0.515, sRGB 0.436, Adobe RGB 0.609).
function isDisplayP3(lib, handle) {
  try {
    const h = handle.$$.ptr;
    const n = lib._heif_image_handle_get_raw_color_profile_size(h);
    if (n < 132) return false;
    const icc = readBytes(lib, n, (err, p) => lib._heif_image_handle_get_raw_color_profile(err, h, p));
    const v = new DataView(icc.buffer);
    const tags = v.getUint32(128);
    for (let i = 0; i < tags && 144 + i * 12 <= n; i++) {
      if (v.getUint32(132 + i * 12) !== 0x7258595a) continue;             // 'rXYZ'
      const x = v.getInt32(v.getUint32(136 + i * 12) + 8) / 65536;
      return x > 0.49 && x < 0.55;
    }
  } catch (e) { /* unusual profile: sRGB */ }
  return false;
}

function readExif(lib, handle) {
  const h = handle.$$.ptr;
  const count = lib._heif_image_handle_get_number_of_metadata_blocks(h, 0);
  if (count <= 0) return {};
  const ids = withBuffer(lib, count * 4, (p) => {
    const got = lib._heif_image_handle_get_list_of_metadata_block_IDs(h, 0, p, count);
    return Array.from(lib.HEAPU32.subarray(p / 4, p / 4 + got));
  });
  for (const id of ids) {
    const t = lib._heif_image_handle_get_metadata_type(h, id);
    if (String.fromCharCode(...lib.HEAPU8.subarray(t, t + 4)) !== 'Exif') continue;
    const n = lib._heif_image_handle_get_metadata_size(h, id);
    const d = readBytes(lib, n, (err, p) => lib._heif_image_handle_get_metadata(err, h, id, p));
    return parseTiff(d, 4 + new DataView(d.buffer).getUint32(0));         // 4 bytes: offset of the TIFF header
  }
  return {};
}

function parseTiff(bytes, start) {
  const v = new DataView(bytes.buffer, start);
  const le = v.getUint16(0) === 0x4949;
  const u16 = (o) => v.getUint16(o, le), u32 = (o) => v.getUint32(o, le);
  const ifd = (o) => {
    const m = new Map();
    for (let i = 0, n = u16(o); i < n; i++) m.set(u16(o + 2 + i * 12), o + 2 + i * 12);
    return m;
  };
  const text = (e) => {
    if (e === undefined) return '';
    const n = u32(e + 4), o = n > 4 ? u32(e + 8) : e + 8;
    let s = '';
    for (let i = 0; i < n && v.getUint8(o + i); i++) s += String.fromCharCode(v.getUint8(o + i));
    return s.trim();
  };
  const main = ifd(u32(4));
  const sub = main.has(0x8769) ? ifd(u32(main.get(0x8769) + 8)) : new Map();
  return { model: text(main.get(0x0110)), date: text(sub.get(0x9003)) || text(main.get(0x0132)) };
}
