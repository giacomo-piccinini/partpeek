// StepViewer.exe
//   StepViewer.exe [file.step]                    normal window (double-click / "Apri con")
//   StepViewer.exe --preview <hwnd> <file.step>   child window inside Explorer's preview pane
using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace StepViewer
{
    static class App
    {
        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [STAThread]
        static void Main(string[] args)
        {
            try { SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch (Exception) { } // per-monitor v2, like Explorer
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args.Length >= 3 && args[0] == "--preview")
            {
                RunPreview(new IntPtr(long.Parse(args[1])), args[2]);
                return;
            }

            var form = new Form();
            form.Text = "STEP Viewer";
            form.Size = new Size(1200, 850);
            form.StartPosition = FormStartPosition.CenterScreen;
            try { form.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }

            var view = new StepView(false);
            view.Dock = DockStyle.Fill;
            view.TitleChanged += t => form.Text = t;
            form.Controls.Add(view);

            string path = args.Length > 0 ? args[0] : null;
            form.Shown += (s, e) =>
            {
                if (path != null && File.Exists(path)) view.Open(Path.GetFullPath(path));
                else view.Open(null);
            };
            Application.Run(form);
        }

        static void RunPreview(IntPtr parent, string path)
        {
            if (!PreviewForm.IsWindow(parent)) return;
            var form = new PreviewForm(parent);
            Control view;
            if (FusionPreview.Handles(path))
            {
                view = new FusionPreview(path);       // Fusion: picture saved in the file, no WebView2
            }
            else
            {
                var sv = new StepView(true);
                form.Shown += (s, e) => sv.Open(path);
                view = sv;
            }
            view.Dock = DockStyle.Fill;
            form.Controls.Add(view);
            Application.Run(form);
        }
    }

    // Autodesk Fusion .f3d / .f3z. The geometry is in Autodesk's closed format, but every .f3d
    // (a zip) carries the picture Fusion saved with it: <asset>/Previews/small.png.
    // A .f3z is a zip of .f3d files; Manifest.json names the root design.
    class FusionPreview : Control
    {
        public static bool Handles(string path)
        {
            string e = (Path.GetExtension(path) ?? "").ToLowerInvariant();
            return e == ".f3d" || e == ".f3z";
        }

        readonly Image img;
        readonly string message;
        readonly string name;

        public FusionPreview(string path)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                   | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(226, 231, 236);
            Font = new Font("Segoe UI", 9f);
            name = Path.GetFileName(path);
            try
            {
                Log.W("Fusion " + path);
                img = Load(path);
                if (img == null) message = "Il file non contiene un'immagine di anteprima.";
            }
            catch (Exception ex)
            {
                Log.W("Fusion ERROR " + ex);
                message = "Impossibile leggere il file:\r\n" + ex.Message;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            int line = Font.Height;
            int footer = line * 2 + 12;
            var area = new Rectangle(12, 12, Width - 24, Height - 24 - footer);
            var muted = Color.FromArgb(90, 100, 112);
            if (area.Width > 0 && area.Height > 0)
            {
                if (img != null)
                {
                    float s = Math.Min(Math.Min((float)area.Width / img.Width, (float)area.Height / img.Height), 2f);
                    int w = (int)(img.Width * s), h = (int)(img.Height * s);
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                    g.DrawImage(img, new Rectangle(area.X + (area.Width - w) / 2, area.Y + (area.Height - h) / 2, w, h));
                }
                else
                {
                    TextRenderer.DrawText(g, message, Font, area, muted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                }
            }
            var f = TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            TextRenderer.DrawText(g, name, Font, new Rectangle(8, Height - footer, Width - 16, line), Color.FromArgb(40, 48, 56), f);
            TextRenderer.DrawText(g, "Immagine salvata da Fusion (non 3D)", Font, new Rectangle(8, Height - footer + line + 2, Width - 16, line), muted, f);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && img != null) img.Dispose();
            base.Dispose(disposing);
        }

        static Image Load(string path)
        {
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                var zip = new MiniZip(fs);
                if (zip.Find("Manifest.json") == null && !HasDesigns(zip)) return FromDesign(zip);   // .f3d

                // .f3z: only the root design (Manifest.json), else the biggest one. A component's
                // picture would be misleading, so no fallback to the other designs.
                MiniZip.Entry root = null;
                var man = zip.Find("Manifest.json");
                if (man != null)
                {
                    var m = System.Text.RegularExpressions.Regex.Match(
                        System.Text.Encoding.UTF8.GetString(zip.Read(man)), "\"root\"\\s*:\\s*\"([^\"]+)\"");
                    if (m.Success) root = zip.Find(m.Groups[1].Value);
                }
                if (root == null)
                    foreach (var e in zip.Entries)
                        if (IsDesign(e) && (root == null || e.USize > root.USize)) root = e;
                if (root == null) return FromDesign(zip);
                Log.W("Fusion root " + root.Name);
                using (var ms = new MemoryStream(zip.Read(root)))
                    return FromDesign(new MiniZip(ms));
            }
        }

        static bool IsDesign(MiniZip.Entry e) { return e.Name.EndsWith(".f3d", StringComparison.OrdinalIgnoreCase); }
        static bool HasDesigns(MiniZip zip) { foreach (var e in zip.Entries) if (IsDesign(e)) return true; return false; }

        // Picture saved in a design: <asset>/Previews/*.png, preferring the active asset
        static Image FromDesign(MiniZip zip)
        {
            MiniZip.Entry best = null;
            foreach (var e in zip.Entries)
            {
                string n = e.Name.Replace('\\', '/');
                if (e.USize == 0 || !n.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                    || n.IndexOf("/Previews/", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (best == null || (n.Contains("[Active]") && !best.Name.Contains("[Active]"))) best = e;
            }
            if (best == null) return null;
            using (var ms = new MemoryStream(zip.Read(best)))
            using (var tmp = Image.FromStream(ms))
                return new Bitmap(tmp);
        }
    }

    // Minimal zip reader: Fusion stores entries as stored (0), deflate (8) or Zstandard (93),
    // and System.IO.Compression on .NET Framework can't open the zstd ones.
    class MiniZip
    {
        public class Entry { public string Name; public int Method; public long CSize, USize, Offset; }

        const long MaxEntry = 512L << 20;
        readonly Stream s;
        public readonly System.Collections.Generic.List<Entry> Entries = new System.Collections.Generic.List<Entry>();

        public MiniZip(Stream stream)
        {
            s = stream;
            int tail = (int)Math.Min(s.Length, 22 + 65535);
            byte[] t = ReadAt(s.Length - tail, tail);
            int eocd = -1;
            for (int i = tail - 22; i >= 0; i--) if (U32(t, i) == 0x06054b50) { eocd = i; break; }
            if (eocd < 0) throw new InvalidDataException("non è un archivio Fusion valido");
            int count = U16(t, eocd + 10);
            long cdSize = U32(t, eocd + 12), cdOff = U32(t, eocd + 16);
            if (count == 0xFFFF || cdOff == 0xFFFFFFFF || cdOff + cdSize > s.Length) throw new InvalidDataException("archivio zip64 non supportato");
            byte[] cd = ReadAt(cdOff, (int)cdSize);
            int p = 0;
            for (int k = 0; k < count && p + 46 <= cd.Length; k++)
            {
                if (U32(cd, p) != 0x02014b50) break;
                int nl = U16(cd, p + 28), el = U16(cd, p + 30), cl = U16(cd, p + 32);
                var e = new Entry();
                e.Method = U16(cd, p + 10);
                e.CSize = U32(cd, p + 20);
                e.USize = U32(cd, p + 24);
                e.Offset = U32(cd, p + 42);
                e.Name = System.Text.Encoding.UTF8.GetString(cd, p + 46, nl);
                Entries.Add(e);
                p += 46 + nl + el + cl;
            }
        }

        public Entry Find(string name)
        {
            foreach (var e in Entries) if (string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase)) return e;
            return null;
        }

        public byte[] Read(Entry e)
        {
            if (e.CSize > MaxEntry || e.USize > MaxEntry) throw new InvalidDataException("voce troppo grande");
            byte[] h = ReadAt(e.Offset, 30);
            if (U32(h, 0) != 0x04034b50) throw new InvalidDataException("intestazione zip non valida");
            byte[] data = ReadAt(e.Offset + 30 + U16(h, 26) + U16(h, 28), (int)e.CSize);
            switch (e.Method)
            {
                case 0: return data;
                case 8:
                    using (var d = new System.IO.Compression.DeflateStream(new MemoryStream(data), System.IO.Compression.CompressionMode.Decompress))
                        return ReadAll(d, e.USize);
                case 93:
                    using (var z = new ZstdSharp.DecompressionStream(new MemoryStream(data)))
                        return ReadAll(z, e.USize);
                default: throw new NotSupportedException("compressione zip " + e.Method + " non supportata");
            }
        }

        static byte[] ReadAll(Stream src, long expected)
        {
            using (var ms = new MemoryStream(expected > 0 && expected < MaxEntry ? (int)expected : 0))
            {
                src.CopyTo(ms);
                return ms.ToArray();
            }
        }

        byte[] ReadAt(long pos, int len)
        {
            var b = new byte[len];
            s.Position = pos;
            int got = 0;
            while (got < len) { int n = s.Read(b, got, len - got); if (n <= 0) throw new EndOfStreamException(); got += n; }
            return b;
        }

        static int U16(byte[] b, int i) { return b[i] | (b[i + 1] << 8); }
        static long U32(byte[] b, int i) { return (uint)(b[i] | (b[i + 1] << 8) | (b[i + 2] << 16) | (b[i + 3] << 24)); }
    }

    // Borderless window re-parented into another process's window (the preview pane).
    // It is created off-screen as a normal popup and attached to the pane once WinForms has
    // finished showing it (WinForms resets the parent of WS_CHILD forms while showing them).
    // It follows the pane's size and quits as soon as the pane goes away.
    class PreviewForm : Form
    {
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] static extern IntPtr SetParent(IntPtr child, IntPtr parent);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static extern IntPtr SetWindowLongPtr(IntPtr h, int idx, IntPtr v);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetWindowLongPtr(IntPtr h, int idx);

        const int GWL_STYLE = -16;
        const long WS_CHILD = 0x40000000, WS_POPUP = 0x80000000, WS_CLIPCHILDREN = 0x02000000, WS_CLIPSIBLINGS = 0x04000000;
        const uint SWP_NOZORDER = 0x4, SWP_NOACTIVATE = 0x10, SWP_FRAMECHANGED = 0x20, SWP_SHOWWINDOW = 0x40;

        readonly IntPtr parent;
        readonly Timer watch = new Timer();
        Size last;
        bool attached;

        public PreviewForm(IntPtr parent)
        {
            this.parent = parent;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(-32000, -32000);
            Size = new Size(400, 400);
            BackColor = Color.FromArgb(226, 231, 236);
            watch.Interval = 200;
            watch.Tick += (s, e) => Follow();
            Shown += (s, e) => Attach();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        void Attach()
        {
            long style = GetWindowLongPtr(Handle, GWL_STYLE).ToInt64();
            style = (style & ~WS_POPUP) | WS_CHILD | WS_CLIPCHILDREN | WS_CLIPSIBLINGS;
            SetWindowLongPtr(Handle, GWL_STYLE, new IntPtr(style));
            SetParent(Handle, parent);
            attached = true;
            last = Size.Empty;
            Follow();
            SetWindowPos(Handle, IntPtr.Zero, 0, 0, last.Width, last.Height, SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED | SWP_SHOWWINDOW);
            watch.Start();
        }

        void Follow()
        {
            if (!IsWindow(parent)) { watch.Stop(); Application.Exit(); return; }
            if (!attached) return;
            RECT r;
            if (!GetClientRect(parent, out r)) return;
            var size = new Size(r.right - r.left, r.bottom - r.top);
            if (size == last) return;
            last = size;
            SetWindowPos(Handle, IntPtr.Zero, 0, 0, size.Width, size.Height, SWP_NOZORDER | SWP_NOACTIVATE);
        }
    }
}
