// Explorer preview pane handler (IPreviewHandler) for .step/.stp/.iges/.igs.
// Loaded in-process by prevhost.exe through mscoree.dll; registered per-user by install.ps1.
//
// Design: this class stays tiny and never blocks prevhost. It only launches
// "StepViewer.exe --preview <parent hwnd> <file>" as a separate process, which creates its
// window as a child of the preview pane and sizes itself to it. Unload kills that process.
// A crash or hang in the viewer can therefore never freeze Explorer.
using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

[assembly: AssemblyVersion("1.2.0.0")]

namespace StepViewer
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int left, top, right, bottom; }

    [StructLayout(LayoutKind.Sequential)]
    public struct MSG { public IntPtr hwnd; public int message; public IntPtr wParam; public IntPtr lParam; public int time; public int pt_x; public int pt_y; }

    [ComImport, Guid("8895b1c6-b41f-4c1c-a562-0d564250836f"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPreviewHandler
    {
        void SetWindow(IntPtr hwnd, ref RECT rect);
        void SetRect(ref RECT rect);
        void DoPreview();
        void Unload();
        void SetFocus();
        void QueryFocus(out IntPtr phwnd);
        [PreserveSig] uint TranslateAccelerator(ref MSG pmsg);
    }

    [ComImport, Guid("b7d14566-0509-4cce-a71f-0a554233bd9b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IInitializeWithFile
    {
        void Initialize([MarshalAs(UnmanagedType.LPWStr)] string pszFilePath, uint grfMode);
    }

    [ComImport, Guid("fc4801a3-2ba9-11cf-a229-00aa003d7352"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IObjectWithSite
    {
        void SetSite([MarshalAs(UnmanagedType.IUnknown)] object pUnkSite);
        void GetSite(ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppvSite);
    }

    [ComImport, Guid("00000114-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IOleWindow
    {
        void GetWindow(out IntPtr phwnd);
        void ContextSensitiveHelp([MarshalAs(UnmanagedType.Bool)] bool fEnterMode);
    }

    public static class Log
    {
        public static string BaseDir
        {
            get { return Path.GetDirectoryName(new Uri(Assembly.GetExecutingAssembly().CodeBase).LocalPath); }
        }

        [DllImport("shell32.dll")] static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint flags, IntPtr token, out IntPtr path);
        [DllImport("ole32.dll")] static extern void CoTaskMemFree(IntPtr p);

        // %USERPROFILE%\AppData\LocalLow\StepViewer: the only place a low-integrity process
        // (Explorer's prevhost and everything it starts) is allowed to write.
        public static string LowDir
        {
            get
            {
                IntPtr p;
                string root = null;
                if (SHGetKnownFolderPath(new Guid("A520A1A4-1780-4FF6-BD18-167343C5AF16"), 0, IntPtr.Zero, out p) == 0)
                {
                    root = Marshal.PtrToStringUni(p); CoTaskMemFree(p);
                }
                if (string.IsNullOrEmpty(root))
                    root = Path.Combine(Environment.GetEnvironmentVariable("USERPROFILE"), "AppData", "LocalLow");
                return Path.Combine(root, "StepViewer");
            }
        }

        static readonly object gate = new object();
        public static void W(string msg)
        {
            try
            {
                string dir = Path.Combine(LowDir, "logs");
                Directory.CreateDirectory(dir);
                string p = Path.Combine(dir, "preview.log");
                if (File.Exists(p) && new FileInfo(p).Length > 512 * 1024) File.Delete(p);
                string line = DateTime.Now.ToString("HH:mm:ss.fff") + " pid" + Process.GetCurrentProcess().Id + " " + msg + "\r\n";
                lock (gate) File.AppendAllText(p, line);
            }
            catch (Exception) { }
        }
    }

    [ComVisible(true)]
    [Guid("4b3d7c1e-9a52-4f0e-8d6b-2c5e7f1a9b30")]
    [ClassInterface(ClassInterfaceType.None)]
    [ProgId("StepViewer.PreviewHandler")]
    public sealed class StepPreviewHandler : IPreviewHandler, IInitializeWithFile, IObjectWithSite, IOleWindow
    {
        [DllImport("user32.dll")] static extern IntPtr GetFocus();

        string path;
        IntPtr parent;
        Process child;
        object site;

        public void Initialize(string pszFilePath, uint grfMode) { path = pszFilePath; }

        public void SetWindow(IntPtr hwnd, ref RECT r) { parent = hwnd; }

        public void SetRect(ref RECT r) { /* the viewer process follows the pane size by itself */ }

        public void DoPreview()
        {
            StopChild();
            if (string.IsNullOrEmpty(path) || parent == IntPtr.Zero) return;
            try
            {
                var psi = new ProcessStartInfo(Path.Combine(Log.BaseDir, "StepViewer.exe"),
                    "--preview " + parent.ToInt64() + " \"" + path + "\"");
                psi.UseShellExecute = false;
                psi.WorkingDirectory = Log.BaseDir;
                child = Process.Start(psi);
                Log.W("preview started pid" + child.Id + " for " + path);
            }
            catch (Exception ex) { Log.W("ERROR start: " + ex.Message); }
        }

        void StopChild()
        {
            var c = child; child = null;
            if (c == null) return;
            try { if (!c.HasExited) c.Kill(); } catch (Exception) { }
            try { c.Dispose(); } catch (Exception) { }
        }

        public void Unload() { StopChild(); path = null; }

        public void SetFocus() { }
        public void QueryFocus(out IntPtr phwnd) { phwnd = GetFocus(); }
        public uint TranslateAccelerator(ref MSG pmsg) { return 1; /* S_FALSE: not handled */ }

        public void SetSite(object pUnkSite) { site = pUnkSite; }
        public void GetSite(ref Guid riid, out object ppvSite) { ppvSite = site; }

        public void GetWindow(out IntPtr phwnd) { phwnd = parent; }
        public void ContextSensitiveHelp(bool fEnterMode) { throw new NotImplementedException(); }

        ~StepPreviewHandler() { StopChild(); }
    }
}

