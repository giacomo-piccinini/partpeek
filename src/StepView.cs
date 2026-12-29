// WebView2 host used by PartPeek.exe, both as a window and in --preview mode for Explorer.
// Written for the C# 5 compiler that ships with .NET Framework 4.x (no SDK needed).
using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace PartPeek
{
    public class StepView : UserControl
    {
        const string AppHost = "app.partpeek.local";
        const string FileHost = "file.partpeek.local";

        static readonly Color Bg = Color.FromArgb(226, 231, 236);
        readonly bool preview;
        readonly WebView2 web;
        readonly Label fallback;
        Task initTask;
        string current;

        public StepView(bool preview)
        {
            this.preview = preview;
            BackColor = Bg;
            web = new WebView2();
            web.Dock = DockStyle.Fill;
            web.DefaultBackgroundColor = Bg;
            fallback = new Label();
            fallback.Dock = DockStyle.Fill;
            fallback.TextAlign = ContentAlignment.MiddleCenter;
            fallback.Font = new Font("Segoe UI", 9f);
            fallback.Visible = false;
            Controls.Add(web);
            Controls.Add(fallback);
        }

        public async void Open(string path)
        {
            try
            {
                Log.W("Open " + path);
                current = path;
                if (initTask == null) initTask = InitAsync();
                await initTask;
                Log.W("Init ok");

                var core = web.CoreWebView2;
                if (string.IsNullOrEmpty(path))
                {
                    core.Navigate("https://" + AppHost + "/index.html");   // empty viewer: drag & drop / Apri…
                    return;
                }
                string dir = Path.GetDirectoryName(path);
                string name = Path.GetFileName(path);
                core.ClearVirtualHostNameToFolderMapping(FileHost);
                core.SetVirtualHostNameToFolderMapping(FileHost, dir, CoreWebView2HostResourceAccessKind.Allow);

                string fileUrl = "https://" + FileHost + "/" + Uri.EscapeDataString(name);
                string page = IsPhoto(path) ? "/photo.html" : "/index.html";
                string url = "https://" + AppHost + page + "?file=" + Uri.EscapeDataString(fileUrl)
                           + "&name=" + Uri.EscapeDataString(name) + (preview ? "&preview=1" : "");
                core.Navigate(url);
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        public static bool IsPhoto(string path)
        {
            string e = (Path.GetExtension(path) ?? "").ToLowerInvariant();
            return e == ".heic" || e == ".heif";
        }

        // Messages from the page (window only): "open" carries a dropped or picked file,
        // "photos" asks for the other photos in the folder (one name per line).
        void OnMessage(CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                string msg = e.TryGetWebMessageAsString();
                if (msg == "open")
                {
                    foreach (object o in e.AdditionalObjects)
                    {
                        var f = o as CoreWebView2File;
                        if (f == null || !File.Exists(f.Path)) continue;
                        string path = f.Path;
                        BeginInvoke(new Action(() => Open(path)));      // not from inside the event
                        return;
                    }
                }
                else if (msg == "photos" && current != null && IsPhoto(current))
                {
                    var names = new System.Collections.Generic.List<string>();
                    foreach (string p in Directory.EnumerateFiles(Path.GetDirectoryName(current)))
                        if (IsPhoto(p)) names.Add(Path.GetFileName(p));
                    web.CoreWebView2.PostWebMessageAsString(string.Join("\n", names));
                }
            }
            catch (Exception ex) { Log.W("ERROR message " + ex.Message); }
        }

        async Task InitAsync()
        {
            string baseDir = Log.BaseDir;
            try { CoreWebView2Environment.SetLoaderDllFolderPath(baseDir); } catch (Exception) { /* already set in this process */ }

            // The preview runs at low integrity (inherited from prevhost): its profile must live in LocalLow
            string udf = preview
                ? Path.Combine(Log.LowDir, "WebView2-preview")
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PartPeek", "WebView2");
            Log.W("CreateAsync " + udf);
            var env = await CoreWebView2Environment.CreateAsync(null, udf, null);
            Log.W("Env ok " + env.BrowserVersionString);
            await web.EnsureCoreWebView2Async(env);
            Log.W("Core ok");

            var core = web.CoreWebView2;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = !preview;
            core.Settings.IsZoomControlEnabled = false;
            core.Settings.AreDevToolsEnabled = !preview;
            core.Settings.IsPasswordAutosaveEnabled = false;
            core.Settings.IsGeneralAutofillEnabled = false;
            core.SetVirtualHostNameToFolderMapping(AppHost, Path.Combine(baseDir, "web"), CoreWebView2HostResourceAccessKind.DenyCors);

            // Keep everything inside the viewer: no popups, no navigation away
            core.NewWindowRequested += (s, e) => { e.Handled = true; };
            core.NavigationStarting += (s, e) =>
            {
                if (!e.Uri.StartsWith("https://" + AppHost + "/", StringComparison.OrdinalIgnoreCase)) e.Cancel = true;
            };
            if (!preview) core.WebMessageReceived += (s, e) => OnMessage(e);
            core.DocumentTitleChanged += (s, e) => { var h = TitleChanged; if (h != null) h(core.DocumentTitle); };
        }

        public event Action<string> TitleChanged;

        void ShowError(Exception ex)
        {
            Log.W("ERROR " + ex);
            fallback.Text = "PartPeek non riesce ad avviare WebView2:\r\n" + ex.Message;
            fallback.Visible = true;
            fallback.BringToFront();
        }
    }
}
