// WebView2 host used by StepViewer.exe, both as a window and in --preview mode for Explorer.
// Written for the C# 5 compiler that ships with .NET Framework 4.x (no SDK needed).
using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace StepViewer
{
    public class StepView : UserControl
    {
        const string AppHost = "app.stepviewer.local";
        const string FileHost = "file.stepviewer.local";

        static readonly Color Bg = Color.FromArgb(226, 231, 236);
        readonly bool preview;
        readonly WebView2 web;
        readonly Label fallback;
        Task initTask;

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
                string url = "https://" + AppHost + "/index.html?file=" + Uri.EscapeDataString(fileUrl)
                           + "&name=" + Uri.EscapeDataString(name) + (preview ? "&preview=1" : "");
                core.Navigate(url);
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        async Task InitAsync()
        {
            string baseDir = Log.BaseDir;
            try { CoreWebView2Environment.SetLoaderDllFolderPath(baseDir); } catch (Exception) { /* already set in this process */ }

            // The preview runs at low integrity (inherited from prevhost): its profile must live in LocalLow
            string udf = preview
                ? Path.Combine(Log.LowDir, "WebView2-preview")
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StepViewer", "WebView2");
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
            core.DocumentTitleChanged += (s, e) => { var h = TitleChanged; if (h != null) h(core.DocumentTitle); };
        }

        public event Action<string> TitleChanged;

        void ShowError(Exception ex)
        {
            Log.W("ERROR " + ex);
            fallback.Text = "STEP Viewer non riesce ad avviare WebView2:\r\n" + ex.Message;
            fallback.Visible = true;
            fallback.BringToFront();
        }
    }
}
