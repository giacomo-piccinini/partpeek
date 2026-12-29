# Third-party components

These components are included in the repository in compiled form, so that the build needs neither NuGet nor npm. They are unmodified and keep their own licenses.

| Component | Location | Version | License |
|---|---|---|---|
| [three.js](https://github.com/mrdoob/three.js) (with OrbitControls) | `web/vendor/` | 0.188.0 | MIT, [text](web/vendor/LICENSE.three.txt) |
| [occt-import-js](https://github.com/kovacsv/occt-import-js) | `web/vendor/` | 0.0.23 | LGPL-2.1, [text](web/vendor/license.occt-import-js.txt) |
| [Open CASCADE Technology](https://github.com/Open-Cascade-SAS/OCCT), compiled into `occt-import-js.wasm` | `web/vendor/` | as shipped in occt-import-js 0.0.23 | LGPL-2.1, [text](web/vendor/license.occt.txt) |
| [libheif](https://github.com/strukturag/libheif), with [libde265](https://github.com/strukturag/libde265) compiled into `libheif.wasm`, from the [libheif-js](https://github.com/catdad-experiments/libheif-js) package | `web/vendor/` | 1.23.7 | LGPL-3.0, [text](web/vendor/license.libheif.txt) |
| [Microsoft WebView2 SDK](https://www.nuget.org/packages/Microsoft.Web.WebView2) (Core, WinForms, WebView2Loader) | `lib/` | 1.0.4402.50 | BSD-style, [text](licenses/WebView2.txt) |
| [ZstdSharp](https://github.com/oleg-st/ZstdSharp) | `lib/` | 0.9.1 | MIT, [text](licenses/ZstdSharp.txt) |
| System.Buffers, System.Memory, System.Numerics.Vectors | `lib/` | 4.6.0 | MIT, [text](licenses/dotnet.txt) |
| System.Runtime.CompilerServices.Unsafe | `lib/` | 6.1.0 | MIT, [text](licenses/dotnet.txt) |
| System.Threading.Tasks.Extensions | `lib/` | 4.5.4 | MIT, [text](licenses/dotnet.txt) |

The LGPL components are separate files, loaded at run time by `web/worker.js` and `web/photo-worker.js`. To use your own build of occt-import-js or libheif, replace its `.js` and `.wasm` files in `web/vendor/` and run `build.ps1` again.
