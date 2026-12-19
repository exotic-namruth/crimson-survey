// DeskToggle: double-click an empty spot on the desktop to show/hide desktop icons.
// Usage:  DeskToggle.exe            -> runs in background (single instance)
//         DeskToggle.exe --toggle   -> toggles once and exits (handy for a hotkey)
//         DeskToggle.exe --quit     -> stops the background instance
using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;

static class DeskToggle
{
    delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);
    delegate bool EnumProc(IntPtr h, IntPtr l);

    [StructLayout(LayoutKind.Sequential)] struct POINT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] struct MSLL { public POINT pt; public uint data, flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr h; public uint msg; public IntPtr w, l; public uint t; public POINT p; }

    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, HookProc fn, IntPtr mod, uint tid);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern int GetMessage(out MSG m, IntPtr h, uint a, uint b);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n);
    [DllImport("user32.dll")] static extern uint GetDoubleClickTime();
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc f, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr v);
    [DllImport("user32.dll")] static extern bool PostThreadMessage(uint tid, uint msg, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();

    const int WH_MOUSE_LL = 14, WM_LBUTTONDOWN = 0x201;
    const uint WM_COMMAND = 0x111, WM_QUIT = 0x12, TOGGLE_ICONS = 0x7402;

    static HookProc _proc;                 // keep delegate alive
    static uint _lastTime; static POINT _lastPt; static long _lastToggle;
    static uint _dblTime; static int _dx, _dy;

    static string Cls(IntPtr h) { var s = new StringBuilder(256); GetClassName(h, s, 256); return s.ToString(); }

    static IntPtr FindDefView()
    {
        IntPtr found = IntPtr.Zero;
        EnumWindows((h, l) =>
        {
            string c = Cls(h);
            if (c == "Progman" || c == "WorkerW")
            {
                IntPtr d = FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (d != IntPtr.Zero) { found = d; return false; }
            }
            return true;
        }, IntPtr.Zero);
        return found;
    }

    static void Toggle()
    {
        IntPtr d = FindDefView();
        if (d != IntPtr.Zero) SendMessage(d, WM_COMMAND, (IntPtr)TOGGLE_ICONS, IntPtr.Zero);
    }

    static bool IsDesktop(IntPtr h)
    {
        if (h == IntPtr.Zero) return false;
        string root = Cls(GetAncestor(h, 2 /*GA_ROOT*/));
        return root == "Progman" || root == "WorkerW";
    }

    static readonly string LogPath = Environment.ExpandEnvironmentVariables("%USERPROFILE%\\.desktop-toggle\\debug.log");
    static void Dbg(string m) { if (Environment.GetEnvironmentVariable("DESKTOGGLE_DEBUG") == null && !System.IO.File.Exists(LogPath)) return; try { System.IO.File.AppendAllText(LogPath, DateTime.Now.ToString("HH:mm:ss.fff ") + m + "\r\n"); } catch { } }

    static void Check(object o)
    {
        var pt = (POINT)o;
        try
        {
            IntPtr h = WindowFromPoint(pt);
            Dbg(string.Format("dblclick at {0},{1} window={2} root={3}", pt.x, pt.y, Cls(h), Cls(GetAncestor(h, 2))));
            if (!IsDesktop(h)) return;
            // icons visible? then ignore double-clicks that land on an icon (that's "open")
            IntPtr dv = FindDefView();
            IntPtr lv = dv == IntPtr.Zero ? IntPtr.Zero : FindWindowEx(dv, IntPtr.Zero, "SysListView32", null);
            if (lv != IntPtr.Zero && IsWindowVisible(lv))
            {
                // 1) Ask the desktop list which icon is under the mouse (immune to tooltips)
                int hot = (int)SendMessage(lv, 0x103D /*LVM_GETHOTITEM*/, IntPtr.Zero, IntPtr.Zero);
                Dbg("hot item: " + hot);
                if (hot >= 0) return;
                // 2) Fallback: UI Automation, walking up from whatever is under the mouse
                try
                {
                    var el = AutomationElement.FromPoint(new System.Windows.Point(pt.x, pt.y));
                    var walker = TreeWalker.ControlViewWalker;
                    for (int i = 0; el != null && i < 4; i++, el = walker.GetParent(el))
                    {
                        var ct = el.Current.ControlType;
                        Dbg("uia: " + ct.ProgrammaticName + " '" + el.Current.Name + "'");
                        if (ct == ControlType.ListItem || ct == ControlType.ToolTip || ct == ControlType.Edit) return;
                        if (ct == ControlType.List) break;   // reached the list itself = empty spot
                    }
                }
                catch (Exception ex) { Dbg("uia error: " + ex.Message); return; }   // unsure -> do nothing
            }
            long now = Environment.TickCount;
            if (now - Interlocked.Read(ref _lastToggle) < 700) return;
            Interlocked.Exchange(ref _lastToggle, now);
            Dbg("toggle");
            Toggle();
        }
        catch (Exception ex) { Dbg("error: " + ex.Message); }
    }

    static IntPtr Hook(int n, IntPtr w, IntPtr l)
    {
        if (n >= 0 && (int)w == WM_LBUTTONDOWN)
        {
            var m = (MSLL)Marshal.PtrToStructure(l, typeof(MSLL));
            bool dbl = m.time - _lastTime <= _dblTime &&
                       Math.Abs(m.pt.x - _lastPt.x) <= _dx && Math.Abs(m.pt.y - _lastPt.y) <= _dy;
            if (dbl) { _lastTime = 0; ThreadPool.QueueUserWorkItem(Check, m.pt); }
            else { _lastTime = m.time; _lastPt = m.pt; }
        }
        return CallNextHookEx(IntPtr.Zero, n, w, l);
    }

    [STAThread]
    static int Main(string[] args)
    {
        try { SetProcessDpiAwarenessContext((IntPtr)(-4)); } catch { }
        if (args.Length > 0 && args[0] == "--toggle") { Toggle(); return 0; }

        bool created;
        using (var mx = new Mutex(true, "Local\\DeskToggle_NRQ", out created))
        {
            if (args.Length > 0 && args[0] == "--quit")
            {
                var ev = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\DeskToggle_NRQ_quit");
                ev.Set(); return 0;
            }
            if (!created) return 0;   // already running

            _dblTime = GetDoubleClickTime();
            _dx = Math.Max(4, GetSystemMetrics(36 /*SM_CXDOUBLECLK*/));
            _dy = Math.Max(4, GetSystemMetrics(37 /*SM_CYDOUBLECLK*/));
            _proc = Hook;
            SetWindowsHookEx(WH_MOUSE_LL, _proc, GetModuleHandle(null), 0);

            uint tid = GetCurrentThreadId();
            var quit = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\DeskToggle_NRQ_quit");
            new Thread(() => { quit.WaitOne(); PostThreadMessage(tid, WM_QUIT, IntPtr.Zero, IntPtr.Zero); }) { IsBackground = true }.Start();

            MSG msg;
            while (GetMessage(out msg, IntPtr.Zero, 0, 0) > 0) { }
            return 0;
        }
    }
}
