// Doubao Local Desktop Control Engine (dc.exe)
// 直接操控本机 Windows 真实桌面：截屏、鼠标、键盘、窗口、UIA、剪贴板、OCR、应用启动、批处理
// 兼容 C# 5（.NET Framework 4.x csc.exe）

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Automation;
using System.Windows.Forms;

namespace DoubaoDesktopControl
{
    class CliException : Exception
    {
        public string Code;
        public CliException(string message) : base(message) { }
        public CliException(string message, string code) : base(message) { Code = code; }
    }

    static class Native
    {
        // ---------- constants ----------
        public const uint INPUT_MOUSE = 0;
        public const uint INPUT_KEYBOARD = 1;

        public const uint MOUSEEVENTF_MOVE = 0x0001;
        public const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        public const uint MOUSEEVENTF_LEFTUP = 0x0004;
        public const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        public const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        public const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
        public const uint MOUSEEVENTF_MIDDLEUP = 0x0040;
        public const uint MOUSEEVENTF_WHEEL = 0x0800;
        public const uint MOUSEEVENTF_HWHEEL = 0x01000;

        public const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
        public const uint KEYEVENTF_KEYUP = 0x0002;
        public const uint KEYEVENTF_UNICODE = 0x0004;

        public const int SW_HIDE = 0;
        public const int SW_SHOWNORMAL = 1;
        public const int SW_SHOWMINIMIZED = 2;
        public const int SW_SHOWMAXIMIZED = 3;
        public const int SW_SHOW = 5;
        public const int SW_MINIMIZE = 6;
        public const int SW_RESTORE = 9;

        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_SHOWWINDOW = 0x0040;

        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TOOLWINDOW = 0x00000080;

        public const uint WM_CLOSE = 0x0010;

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X; public int Y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Explicit)]
        public struct INPUTUNION
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT
        {
            public uint type;
            public INPUTUNION u;
        }

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        // ---------- user32 / kernel32 / dwmapi / shcore ----------
        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetCursorPos(int X, int Y);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll")]
        public static extern uint MapVirtualKey(uint uCode, uint uMapType);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsZoomed(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr SetActiveWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool ShowWindowAsync(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern bool MoveWindow(IntPtr hWnd, int X, int Y, int nWidth, int nHeight, bool bRepaint);

        [DllImport("user32.dll")]
        public static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("user32.dll")]
        public static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        public static extern bool SwitchToThisWindow(IntPtr hWnd, bool fAltTab);

        [DllImport("user32.dll")]
        public static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);

        [DllImport("user32.dll")]
        public static extern IntPtr GetDesktopWindow();

        [DllImport("user32.dll")]
        public static extern IntPtr OpenInputDesktop(uint dwFlags, bool fInherit, uint dwDesiredAccess);

        [DllImport("user32.dll")]
        public static extern bool CloseDesktop(IntPtr hDesktop);

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

        [DllImport("user32.dll")]
        public static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern bool ClientToScreen(IntPtr hWnd, ref POINT lpPoint);

        [DllImport("kernel32.dll")]
        public static extern uint GetCurrentThreadId();

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        [DllImport("shcore.dll")]
        public static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);
    }

    class CliArgs
    {
        static readonly HashSet<string> BoolFlags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "cursor", "all", "words", "interactive-only", "include-offscreen", "instant",
            "continue-on-error", "help", "exact", "desktop", "keep-clipboard", "full",
            "topmost", "all-processes"
        };

        public List<string> Pos = new List<string>();
        public Dictionary<string, string> Opt = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public CliArgs(string[] raw, int start)
        {
            for (int i = start; i < raw.Length; i++)
            {
                string t = raw[i];
                if (t == "--")
                {
                    for (int j = i + 1; j < raw.Length; j++) Pos.Add(raw[j]);
                    break;
                }
                if (t.StartsWith("--"))
                {
                    string body = t.Substring(2);
                    int eq = body.IndexOf('=');
                    if (eq >= 0)
                    {
                        Opt[body.Substring(0, eq)] = body.Substring(eq + 1);
                    }
                    else if (BoolFlags.Contains(body))
                    {
                        Opt[body] = "true";
                    }
                    else
                    {
                        if (i + 1 >= raw.Length)
                            throw new CliException("参数 --" + body + " 缺少值");
                        Opt[body] = raw[++i];
                    }
                }
                else
                {
                    Pos.Add(t);
                }
            }
        }

        public bool Has(string key) { return Opt.ContainsKey(key); }

        public string Str(string key, string def)
        {
            string v;
            return Opt.TryGetValue(key, out v) ? v : def;
        }

        public bool Flag(string key)
        {
            string v;
            if (!Opt.TryGetValue(key, out v)) return false;
            return v == "true" || v == "1" || v == "yes" || v == "";
        }

        public int? IntOpt(string key)
        {
            string v;
            if (!Opt.TryGetValue(key, out v)) return null;
            int r;
            if (!int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out r))
                throw new CliException("参数 --" + key + " 应为整数，实际为: " + v);
            return r;
        }

        public int IntOpt(string key, int def)
        {
            int? v = IntOpt(key);
            return v.HasValue ? v.Value : def;
        }

        public int IntReq(string key)
        {
            int? v = IntOpt(key);
            if (!v.HasValue) throw new CliException("缺少必需参数 --" + key);
            return v.Value;
        }

        public double? DblOpt(string key)
        {
            string v;
            if (!Opt.TryGetValue(key, out v)) return null;
            double r;
            if (!double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out r))
                throw new CliException("参数 --" + key + " 应为数字，实际为: " + v);
            return r;
        }
    }

    static class Program
    {
        const string Version = "1.0.0";
        static Stream StdOut;

        [STAThread]
        static int Main(string[] args)
        {
            StdOut = Console.OpenStandardOutput();
            try { Console.OutputEncoding = new UTF8Encoding(false); } catch { }
            try { Native.SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch { }
            try { Native.SetProcessDPIAware(); } catch { }

            try
            {
                object result = Execute(args);
                WriteLine(Json(result));
                return 0;
            }
            catch (CliException cex)
            {
                var err = new Dictionary<string, object>();
                err["ok"] = false;
                err["error"] = cex.Message;
                if (!string.IsNullOrEmpty(cex.Code)) err["code"] = cex.Code;
                foreach (DictionaryEntry de in cex.Data)
                {
                    if (de.Key is string) err[(string)de.Key] = de.Value;
                }
                WriteLine(Json(err));
                return 1;
            }
            catch (Exception ex)
            {
                var err = new Dictionary<string, object>();
                err["ok"] = false;
                err["error"] = ex.Message;
                err["type"] = ex.GetType().Name;
                WriteLine(Json(err));
                return 1;
            }
        }

        // ================= JSON =================
        static void WriteLine(string s)
        {
            byte[] bytes = new UTF8Encoding(false).GetBytes(s + "\n");
            StdOut.Write(bytes, 0, bytes.Length);
            StdOut.Flush();
        }

        static string Json(object v)
        {
            var sb = new StringBuilder();
            WriteJson(sb, v);
            return sb.ToString();
        }

        static void WriteJson(StringBuilder sb, object v)
        {
            if (v == null) { sb.Append("null"); return; }
            string s = v as string;
            if (s != null) { AppendJsonString(sb, s); return; }
            if (v is bool) { sb.Append(((bool)v) ? "true" : "false"); return; }
            if (v is int || v is long || v is uint || v is short || v is ushort || v is byte || v is sbyte)
            {
                sb.Append(Convert.ToString(v, CultureInfo.InvariantCulture));
                return;
            }
            if (v is double) { AppendDouble(sb, (double)v); return; }
            if (v is float) { AppendDouble(sb, (double)(float)v); return; }
            if (v is decimal) { AppendDouble(sb, (double)(decimal)v); return; }
            IDictionary dict = v as IDictionary;
            if (dict != null)
            {
                sb.Append('{');
                bool first = true;
                foreach (DictionaryEntry e in dict)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    AppendJsonString(sb, Convert.ToString(e.Key, CultureInfo.InvariantCulture));
                    sb.Append(':');
                    WriteJson(sb, e.Value);
                }
                sb.Append('}');
                return;
            }
            IEnumerable en = v as IEnumerable;
            if (en != null)
            {
                sb.Append('[');
                bool first = true;
                foreach (object o in en)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    WriteJson(sb, o);
                }
                sb.Append(']');
                return;
            }
            AppendJsonString(sb, Convert.ToString(v, CultureInfo.InvariantCulture));
        }

        static void AppendDouble(StringBuilder sb, double d)
        {
            if (double.IsNaN(d) || double.IsInfinity(d)) { sb.Append("null"); return; }
            sb.Append(d.ToString("0.####", CultureInfo.InvariantCulture));
        }

        static void AppendJsonString(StringBuilder sb, string s)
        {
            sb.Append('"');
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        // ================= helpers =================
        static Dictionary<string, object> D(params object[] kv)
        {
            var d = new Dictionary<string, object>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = kv[i + 1];
            return d;
        }

        static int[] RectArr(int x, int y, int w, int h) { return new int[] { x, y, w, h }; }

        static string TempDir()
        {
            string dir = Path.Combine(Path.GetTempPath(), "DoubaoDesktopControl");
            Directory.CreateDirectory(dir);
            return dir;
        }

        static string ShotDir()
        {
            string dir = Path.Combine(TempDir(), "shots");
            Directory.CreateDirectory(dir);
            return dir;
        }

        static string ResolveOutPath(string outPath, string ext)
        {
            if (string.IsNullOrEmpty(outPath))
            {
                string name = "shot-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ext;
                return Path.Combine(ShotDir(), name);
            }
            string full = Path.GetFullPath(outPath);
            string parent = Path.GetDirectoryName(full);
            if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent)) Directory.CreateDirectory(parent);
            return full;
        }

        static string SafeStr(Func<string> f)
        {
            try { return f() ?? ""; } catch { return ""; }
        }

        static string ReadTextFile(string path)
        {
            if (!File.Exists(path)) throw new CliException("文件不存在: " + path);
            return File.ReadAllText(path, Encoding.UTF8);
        }

        static string ReadTextOption(CliArgs a, string optName)
        {
            string text = a.Str(optName, null);
            if (text != null) return text;
            string file = a.Str(optName + "-file", null);
            if (file != null) return ReadTextFile(file);
            return null;
        }

        // ================= dispatch =================
        static object Execute(string[] raw)
        {
            if (raw == null || raw.Length == 0) return CmdHelp();
            string cmd = raw[0].ToLowerInvariant();
            switch (cmd)
            {
                case "help":
                case "--help":
                case "-h":
                    return CmdHelp();
                case "version":
                case "--version":
                    return D("ok", true, "name", "doubao-local-desktop-control", "version", Version);
                case "info":
                case "screen":
                    return CmdInfo();
                case "screenshot":
                    return CmdScreenshot(new CliArgs(raw, 1));
                case "pixel":
                    return CmdPixel(new CliArgs(raw, 1));
                case "windows":
                    return CmdWindows(new CliArgs(raw, 1));
                case "window":
                {
                    string sub = raw.Length > 1 ? raw[1].ToLowerInvariant() : "";
                    return CmdWindow(sub, new CliArgs(raw, 2));
                }
                case "mouse":
                {
                    string sub = raw.Length > 1 ? raw[1].ToLowerInvariant() : "";
                    return CmdMouse(sub, new CliArgs(raw, 2));
                }
                case "key":
                {
                    string sub = raw.Length > 1 ? raw[1].ToLowerInvariant() : "";
                    return CmdKey(sub, new CliArgs(raw, 2), raw);
                }
                case "clipboard":
                {
                    string sub = raw.Length > 1 ? raw[1].ToLowerInvariant() : "";
                    return CmdClipboard(sub, new CliArgs(raw, 2));
                }
                case "uia":
                {
                    string sub = raw.Length > 1 ? raw[1].ToLowerInvariant() : "";
                    return CmdUia(sub, new CliArgs(raw, 2));
                }
                case "ocr":
                    return CmdOcr(new CliArgs(raw, 1));
                case "wait":
                    return CmdWait(new CliArgs(raw, 1));
                case "app":
                {
                    string sub = raw.Length > 1 ? raw[1].ToLowerInvariant() : "";
                    return CmdApp(sub, new CliArgs(raw, 2));
                }
                case "process":
                {
                    string sub = raw.Length > 1 ? raw[1].ToLowerInvariant() : "";
                    return CmdProcess(sub, new CliArgs(raw, 2));
                }
                case "batch":
                    return CmdBatch(new CliArgs(raw, 1));
                default:
                    throw new CliException("未知命令: " + cmd + "（运行 help 查看命令列表）");
            }
        }

        static object CmdHelp()
        {
            return D(
                "ok", true,
                "name", "doubao-local-desktop-control",
                "version", Version,
                "commands", new string[] {
                    "info", "screenshot", "pixel", "windows", "window <activate|minimize|maximize|restore|close|move|state>",
                    "mouse <move|click|doubleclick|rightclick|middleclick|down|up|drag|scroll|position>",
                    "key <press|type|down|up>", "clipboard <get|set|clear>",
                    "uia <tree|click|set|focus|text>", "ocr", "wait", "app <list|launch>", "process list", "batch"
                },
                "docs", "详见插件技能 SKILL.md"
            );
        }

        // ================= info =================
        static bool IsElevated()
        {
            try
            {
                using (var id = WindowsIdentity.GetCurrent())
                {
                    var p = new WindowsPrincipal(id);
                    return p.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch { return false; }
        }

        static bool IsInputDesktopAccessible()
        {
            try
            {
                IntPtr h = Native.OpenInputDesktop(0, false, 0x0001);
                if (h == IntPtr.Zero) return false;
                Native.CloseDesktop(h);
                return true;
            }
            catch { return false; }
        }

        static object CmdInfo()
        {
            var d = new Dictionary<string, object>();
            d["ok"] = true;
            d["os"] = Environment.OSVersion.VersionString;
            d["user"] = Environment.UserName;
            d["elevated"] = IsElevated();
            d["desktop_input_accessible"] = IsInputDesktopAccessible();
            d["coordinate_space"] = "physical_pixels";

            Rectangle vs = SystemInformation.VirtualScreen;
            d["virtual_screen"] = RectArr(vs.X, vs.Y, vs.Width, vs.Height);

            var monitors = new List<object>();
            Screen[] all = Screen.AllScreens;
            for (int i = 0; i < all.Length; i++)
            {
                Screen s = all[i];
                uint dpiX = 96, dpiY = 96;
                try
                {
                    Native.POINT pt;
                    pt.X = s.Bounds.X + s.Bounds.Width / 2;
                    pt.Y = s.Bounds.Y + s.Bounds.Height / 2;
                    IntPtr hm = Native.MonitorFromPoint(pt, 2);
                    uint ox, oy;
                    if (Native.GetDpiForMonitor(hm, 0, out ox, out oy) == 0 && ox > 0) { dpiX = ox; dpiY = oy; }
                }
                catch { }
                monitors.Add(D(
                    "index", i,
                    "device", s.DeviceName,
                    "primary", s.Primary,
                    "bounds", RectArr(s.Bounds.X, s.Bounds.Y, s.Bounds.Width, s.Bounds.Height),
                    "working_area", RectArr(s.WorkingArea.X, s.WorkingArea.Y, s.WorkingArea.Width, s.WorkingArea.Height),
                    "dpi", (int)dpiX,
                    "scale", Math.Round(dpiX / 96.0, 3)
                ));
            }
            d["monitors"] = monitors;

            Native.POINT cur;
            Native.GetCursorPos(out cur);
            d["cursor"] = D("x", cur.X, "y", cur.Y);

            IntPtr fg = Native.GetForegroundWindow();
            d["foreground"] = fg != IntPtr.Zero ? WindowInfoDict(fg) : null;
            return d;
        }

        // ================= windows =================
        static string GetWindowTitle(IntPtr h)
        {
            int len = Native.GetWindowTextLength(h);
            if (len <= 0) return "";
            var sb = new StringBuilder(len + 2);
            Native.GetWindowText(h, sb, sb.Capacity);
            return sb.ToString();
        }

        static string GetWindowClass(IntPtr h)
        {
            var sb = new StringBuilder(256);
            Native.GetClassName(h, sb, sb.Capacity);
            return sb.ToString();
        }

        static bool IsCloaked(IntPtr h)
        {
            try
            {
                int cloaked;
                if (Native.DwmGetWindowAttribute(h, 14, out cloaked, sizeof(int)) == 0) return cloaked != 0;
            }
            catch { }
            return false;
        }

        static string ProcName(uint pid)
        {
            try { return Process.GetProcessById((int)pid).ProcessName; }
            catch { return ""; }
        }

        static bool GetWindowRectSafe(IntPtr h, out Rectangle rect)
        {
            Native.RECT r;
            if (Native.GetWindowRect(h, out r))
            {
                rect = new Rectangle(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
                return true;
            }
            rect = Rectangle.Empty;
            return false;
        }

        static Dictionary<string, object> WindowInfoDict(IntPtr h)
        {
            Rectangle r;
            GetWindowRectSafe(h, out r);
            uint pid;
            Native.GetWindowThreadProcessId(h, out pid);
            string title = GetWindowTitle(h);
            bool active = Native.GetForegroundWindow() == h;
            bool min = Native.IsIconic(h);
            bool max = Native.IsZoomed(h);
            return D(
                "hwnd", h.ToInt64(),
                "title", title,
                "class", GetWindowClass(h),
                "process", ProcName(pid),
                "pid", (int)pid,
                "rect", RectArr(r.X, r.Y, r.Width, r.Height),
                "center", new int[] { r.X + r.Width / 2, r.Y + r.Height / 2 },
                "minimized", min,
                "maximized", max,
                "active", active,
                "visible", Native.IsWindowVisible(h)
            );
        }

        class WinEntry
        {
            public IntPtr Hwnd;
            public string Title;
            public string ClassName;
            public string Process;
            public uint Pid;
            public Rectangle Rect;
            public bool Minimized;
            public bool Maximized;
            public bool Active;
            public bool Visible;
            public bool Cloaked;
            public bool ToolWindow;
        }

        static List<WinEntry> EnumerateWindowEntries()
        {
            var list = new List<WinEntry>();
            IntPtr fg = Native.GetForegroundWindow();
            Native.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (!Native.IsWindow(h)) return true;
                bool visible = Native.IsWindowVisible(h);
                int ex = Native.GetWindowLong(h, Native.GWL_EXSTYLE);
                bool tool = (ex & Native.WS_EX_TOOLWINDOW) != 0;
                bool cloaked = IsCloaked(h);
                string title = GetWindowTitle(h);
                Rectangle r;
                GetWindowRectSafe(h, out r);
                uint pid;
                Native.GetWindowThreadProcessId(h, out pid);
                var e = new WinEntry();
                e.Hwnd = h;
                e.Title = title;
                e.ClassName = GetWindowClass(h);
                e.Process = ProcName(pid);
                e.Pid = pid;
                e.Rect = r;
                e.Minimized = Native.IsIconic(h);
                e.Maximized = Native.IsZoomed(h);
                e.Active = (h == fg);
                e.Visible = visible;
                e.Cloaked = cloaked;
                e.ToolWindow = tool;
                list.Add(e);
                return true;
            }, IntPtr.Zero);
            return list;
        }

        static bool IsNormalWindow(WinEntry e)
        {
            if (!e.Visible) return false;
            if (e.Cloaked) return false;
            if (e.ToolWindow) return false;
            if (string.IsNullOrEmpty(e.Title)) return false;
            return true;
        }

        static Dictionary<string, object> WinEntryDict(WinEntry e, int index)
        {
            return D(
                "z", index,
                "hwnd", e.Hwnd.ToInt64(),
                "title", e.Title,
                "class", e.ClassName,
                "process", e.Process,
                "pid", (int)e.Pid,
                "rect", RectArr(e.Rect.X, e.Rect.Y, e.Rect.Width, e.Rect.Height),
                "center", new int[] { e.Rect.X + e.Rect.Width / 2, e.Rect.Y + e.Rect.Height / 2 },
                "minimized", e.Minimized,
                "maximized", e.Maximized,
                "active", e.Active,
                "visible", e.Visible,
                "cloaked", e.Cloaked,
                "tool_window", e.ToolWindow
            );
        }

        static object CmdWindows(CliArgs a)
        {
            string filter = a.Str("filter", null);
            string process = a.Str("process", null);
            bool all = a.Flag("all");
            int limit = a.IntOpt("limit", 80);
            var entries = EnumerateWindowEntries();
            var outList = new List<object>();
            int z = 0;
            foreach (WinEntry e in entries)
            {
                if (!all && !IsNormalWindow(e)) continue;
                if (!all && e.Rect.Width <= 0) continue;
                if (filter != null)
                {
                    string hay = (e.Title + " " + e.ClassName + " " + e.Process).ToLowerInvariant();
                    if (!hay.Contains(filter.ToLowerInvariant())) continue;
                }
                if (process != null)
                {
                    string p = process.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? process.Substring(0, process.Length - 4) : process;
                    if (!string.Equals(e.Process, p, StringComparison.OrdinalIgnoreCase)) continue;
                }
                outList.Add(WinEntryDict(e, z));
                z++;
                if (outList.Count >= limit) break;
            }
            return D(
                "ok", true,
                "count", outList.Count,
                "foreground_hwnd", Native.GetForegroundWindow().ToInt64(),
                "windows", outList
            );
        }

        static IntPtr ParseHwnd(string s)
        {
            long v;
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                if (!long.TryParse(s.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v))
                    throw new CliException("无效的 --hwnd: " + s);
            }
            else
            {
                if (!long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v))
                    throw new CliException("无效的 --hwnd: " + s);
            }
            return new IntPtr(v);
        }

        static IntPtr ResolveWindow(CliArgs a, bool required, string[] extraAliases)
        {
            if (a.Has("hwnd"))
            {
                IntPtr h = ParseHwnd(a.Str("hwnd", "0"));
                if (!Native.IsWindow(h)) throw new CliException("窗口句柄不存在或已关闭: " + a.Str("hwnd", ""));
                return h;
            }
            string title = a.Str("title", null);
            if (title == null && extraAliases != null)
            {
                foreach (string alias in extraAliases)
                {
                    title = a.Str(alias, null);
                    if (title != null) break;
                }
            }
            string process = a.Str("process", null);
            bool includeAll = a.Flag("all");
            if (title != null || process != null)
            {
                string proc = null;
                if (process != null)
                    proc = process.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? process.Substring(0, process.Length - 4) : process;
                var entries = EnumerateWindowEntries();
                var matches = new List<WinEntry>();
                foreach (WinEntry e in entries)
                {
                    if (!includeAll && !IsNormalWindow(e)) continue;
                    if (proc != null && !string.Equals(e.Process, proc, StringComparison.OrdinalIgnoreCase)) continue;
                    if (title != null)
                    {
                        if (string.IsNullOrEmpty(e.Title)) continue;
                        if (e.Title.IndexOf(title, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    }
                    matches.Add(e);
                }
                if (matches.Count == 0)
                {
                    if (required) throw new CliException("未找到匹配窗口" + (title != null ? "，标题包含: " + title : "") + (proc != null ? "，进程: " + proc : ""));
                    return IntPtr.Zero;
                }
                // 精确标题优先
                if (title != null)
                {
                    var exact = matches.Where(m => string.Equals(m.Title.Trim(), title.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
                    if (exact.Count > 0) matches = exact;
                }
                // 前台优先，其次 z-order 最靠前
                var activeMatches = matches.Where(m => m.Active).ToList();
                if (activeMatches.Count > 0) return activeMatches[0].Hwnd;
                return matches[0].Hwnd;
            }
            if (required) throw new CliException("需要指定窗口：--hwnd <句柄> 或 --title <标题包含> 或 --process <进程名>");
            return IntPtr.Zero;
        }

        static bool ActivateWindow(IntPtr hwnd)
        {
            if (!Native.IsWindow(hwnd)) throw new CliException("窗口不存在或已关闭");
            if (Native.GetForegroundWindow() == hwnd) return true;

            if (Native.IsIconic(hwnd))
            {
                Native.ShowWindow(hwnd, Native.SW_RESTORE);
                Thread.Sleep(60);
            }
            Native.ShowWindow(hwnd, Native.SW_SHOW);

            IntPtr fg = Native.GetForegroundWindow();
            uint fgThread = 0;
            if (fg != IntPtr.Zero)
            {
                uint fgPid;
                fgThread = Native.GetWindowThreadProcessId(fg, out fgPid);
            }
            uint dummy;
            uint targetThread = Native.GetWindowThreadProcessId(hwnd, out dummy);
            uint curThread = Native.GetCurrentThreadId();

            bool a1 = false, a2 = false;
            try
            {
                if (fgThread != 0 && fgThread != curThread) a1 = Native.AttachThreadInput(curThread, fgThread, true);
                if (targetThread != 0 && targetThread != curThread) a2 = Native.AttachThreadInput(curThread, targetThread, true);
                Native.BringWindowToTop(hwnd);
                Native.SetForegroundWindow(hwnd);
                Native.SetActiveWindow(hwnd);
            }
            catch { }
            finally
            {
                if (a2) Native.AttachThreadInput(curThread, targetThread, false);
                if (a1) Native.AttachThreadInput(curThread, fgThread, false);
            }
            Thread.Sleep(70);
            if (Native.GetForegroundWindow() == hwnd) return true;

            // 方法 2：SwitchToThisWindow
            try { Native.SwitchToThisWindow(hwnd, true); } catch { }
            Thread.Sleep(90);
            if (Native.GetForegroundWindow() == hwnd) return true;

            // 方法 3：TOPMOST 置顶再取消
            try
            {
                Native.SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_SHOWWINDOW);
                Thread.Sleep(40);
                Native.SetWindowPos(hwnd, new IntPtr(-2), 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_SHOWWINDOW);
                Native.SetForegroundWindow(hwnd);
            }
            catch { }
            Thread.Sleep(90);
            if (Native.GetForegroundWindow() == hwnd) return true;

            // 方法 4：模拟一次 Alt 键解锁前台限制
            try
            {
                SendVirtualKeyTap(0xA4); // left alt
                Thread.Sleep(30);
                Native.SetForegroundWindow(hwnd);
            }
            catch { }
            Thread.Sleep(90);
            return Native.GetForegroundWindow() == hwnd;
        }

        static object CmdWindow(string sub, CliArgs a)
        {
            if (sub == "")
            {
                // 等价 windows 查询
                return CmdWindows(a);
            }
            if (sub == "list")
            {
                return CmdWindows(a);
            }
            IntPtr hwnd = ResolveWindow(a, true, null);
            if (sub == "activate" || sub == "focus")
            {
                if (!ActivateWindow(hwnd))
                {
                    var ex = new CliException("窗口未能切换到前台（可能被系统前台锁、更高权限窗口或其他虚拟桌面阻止），已中止输入", "ACTIVATE_FAILED");
                    ex.Data["window"] = WindowInfoDict(hwnd);
                    ex.Data["foreground"] = Native.GetForegroundWindow() != IntPtr.Zero ? WindowInfoDict(Native.GetForegroundWindow()) : null;
                    throw ex;
                }
                return D(
                    "ok", true,
                    "action", "activate",
                    "activated", true,
                    "window", WindowInfoDict(hwnd)
                );
            }
            if (sub == "minimize")
            {
                Native.ShowWindow(hwnd, Native.SW_MINIMIZE);
                Thread.Sleep(150);
                return D("ok", true, "action", "minimize", "window", WindowInfoDict(hwnd));
            }
            if (sub == "maximize")
            {
                Native.ShowWindow(hwnd, Native.SW_SHOWMAXIMIZED);
                Thread.Sleep(150);
                return D("ok", true, "action", "maximize", "window", WindowInfoDict(hwnd));
            }
            if (sub == "restore")
            {
                Native.ShowWindow(hwnd, Native.SW_RESTORE);
                Thread.Sleep(150);
                return D("ok", true, "action", "restore", "window", WindowInfoDict(hwnd));
            }
            if (sub == "close")
            {
                Native.PostMessage(hwnd, Native.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                Thread.Sleep(150);
                return D("ok", true, "action", "close", "still_exists", Native.IsWindow(hwnd), "window", WindowInfoDict(hwnd));
            }
            if (sub == "move" || sub == "resize" || sub == "set")
            {
                Rectangle r;
                if (!GetWindowRectSafe(hwnd, out r)) throw new CliException("无法读取窗口位置");
                int x = a.IntOpt("x", r.X);
                int y = a.IntOpt("y", r.Y);
                int? nw = a.IntOpt("width");
                if (!nw.HasValue) nw = a.IntOpt("w");
                int? nh = a.IntOpt("height");
                if (!nh.HasValue) nh = a.IntOpt("h");
                int w = nw.HasValue ? nw.Value : r.Width;
                int h = nh.HasValue ? nh.Value : r.Height;
                if (w < 50 || h < 50) throw new CliException("窗口宽高不能小于 50");
                if (Native.IsIconic(hwnd) || Native.IsZoomed(hwnd))
                {
                    Native.ShowWindow(hwnd, Native.SW_RESTORE);
                    Thread.Sleep(80);
                }
                Native.MoveWindow(hwnd, x, y, w, h, true);
                Thread.Sleep(120);
                return D("ok", true, "action", "move", "window", WindowInfoDict(hwnd));
            }
            if (sub == "state")
            {
                return D("ok", true, "window", WindowInfoDict(hwnd));
            }
            throw new CliException("未知 window 子命令: " + sub + "（可用 activate/minimize/maximize/restore/close/move/state）");
        }

        // ================= screenshot =================
        static Bitmap CaptureScreenRegion(Rectangle region)
        {
            Rectangle vs = SystemInformation.VirtualScreen;
            Rectangle inter = Rectangle.Intersect(vs, region);
            if (inter.Width <= 0 || inter.Height <= 0) throw new CliException("截图区域不在屏幕范围内");
            var bmp = new Bitmap(inter.Width, inter.Height, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(inter.X, inter.Y, 0, 0, inter.Size, CopyPixelOperation.SourceCopy);
            }
            if (inter != region)
            {
                // 区域比屏幕大时以交集为准（调用方按返回 region 映射）
            }
            return bmp;
        }

        static bool LooksBlank(Bitmap bmp)
        {
            int w = bmp.Width, h = bmp.Height;
            if (w <= 0 || h <= 0) return true;
            int nonBlack = 0;
            for (int gy = 0; gy < 8; gy++)
            {
                for (int gx = 0; gx < 10; gx++)
                {
                    int x = Math.Min(w - 1, gx * w / 9);
                    int y = Math.Min(h - 1, gy * h / 7);
                    Color c = bmp.GetPixel(x, y);
                    if (c.R > 2 || c.G > 2 || c.B > 2) nonBlack++;
                }
            }
            return nonBlack == 0;
        }

        static Bitmap CaptureWindow(IntPtr hwnd, out Rectangle usedRegion, out string method)
        {
            if (!Native.IsWindow(hwnd)) throw new CliException("窗口不存在或已关闭");
            Rectangle r;
            if (!GetWindowRectSafe(hwnd, out r)) throw new CliException("无法读取窗口位置");
            if (r.Width <= 0 || r.Height <= 0 || r.Width > 12000 || r.Height > 12000 || r.X < -10000)
                throw new CliException("窗口当前不可见或已最小化，无法截图；请先执行 window activate");
            Bitmap bmp = null;
            bool printed = false;
            try
            {
                bmp = new Bitmap(r.Width, r.Height, PixelFormat.Format24bppRgb);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    IntPtr hdc = g.GetHdc();
                    try { printed = Native.PrintWindow(hwnd, hdc, 2); }
                    finally { g.ReleaseHdc(hdc); }
                }
            }
            catch { printed = false; }

            if (printed && bmp != null && !LooksBlank(bmp))
            {
                usedRegion = r;
                method = "printwindow";
                return bmp;
            }
            if (bmp != null) { bmp.Dispose(); bmp = null; }

            Rectangle vs = SystemInformation.VirtualScreen;
            Rectangle inter = Rectangle.Intersect(vs, r);
            if (inter.Width <= 0 || inter.Height <= 0)
                throw new CliException("窗口在屏幕可见区域之外，无法截图；请先执行 window activate");
            bmp = CaptureScreenRegion(inter);
            usedRegion = inter;
            method = "screen";
            return bmp;
        }

        static double? a_Scale = null;

        static object CmdScreenshot(CliArgs a)
        {
            Rectangle region = Rectangle.Empty;
            Bitmap bmp = null;
            string capturedBy = "screen";
            IntPtr win = IntPtr.Zero;

            string winArg = a.Str("window", null);
            if (winArg != null)
            {
                long hv;
                if (long.TryParse(winArg, out hv)) win = new IntPtr(hv);
                else
                {
                    CliArgs tmp = a;
                    win = ResolveWindow(a, true, new string[] { "window" });
                }
                if (!Native.IsWindow(win)) throw new CliException("窗口不存在: " + winArg);
                Rectangle used;
                string method;
                bmp = CaptureWindow(win, out used, out method);
                region = used;
                capturedBy = method;
            }
            else
            {
                if (a.Has("monitor"))
                {
                    string mv = a.Str("monitor", "0");
                    if (mv.Equals("all", StringComparison.OrdinalIgnoreCase) || mv == "-1")
                    {
                        region = SystemInformation.VirtualScreen;
                    }
                    else
                    {
                        int idx;
                        if (!int.TryParse(mv, out idx)) throw new CliException("无效的 --monitor: " + mv);
                        Screen[] all = Screen.AllScreens;
                        if (idx < 0 || idx >= all.Length) throw new CliException("显示器索引超出范围（共 " + all.Length + " 个）");
                        region = all[idx].Bounds;
                    }
                }
                else if (a.Has("region"))
                {
                    region = ParseRect(a.Str("region", ""));
                }
                else
                {
                    region = SystemInformation.VirtualScreen;
                }
                bmp = CaptureScreenRegion(region);
            }

            try
            {
                int origW = bmp.Width, origH = bmp.Height;
                double scale = 1.0;
                double? userScale = a.DblOpt("scale");
                int? maxWidth = a.IntOpt("max-width");
                if (userScale.HasValue && userScale.Value > 0 && userScale.Value <= 4) scale = userScale.Value;
                if (maxWidth.HasValue && maxWidth.Value > 0 && origW * scale > maxWidth.Value)
                    scale = (double)maxWidth.Value / origW;
                if (scale > 0.05 && Math.Abs(scale - 1.0) > 0.001)
                {
                    int nw = Math.Max(1, (int)Math.Round(origW * scale));
                    int nh = Math.Max(1, (int)Math.Round(origH * scale));
                    var resized = new Bitmap(nw, nh, PixelFormat.Format24bppRgb);
                    using (Graphics g = Graphics.FromImage(resized))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.SmoothingMode = SmoothingMode.HighQuality;
                        using (var ia = new ImageAttributes())
                        {
                            ia.SetWrapMode(WrapMode.TileFlipXY);
                            g.DrawImage(bmp, new Rectangle(0, 0, nw, nh), 0, 0, origW, origH, GraphicsUnit.Pixel, ia);
                        }
                    }
                    bmp.Dispose();
                    bmp = resized;
                }
                else
                {
                    scale = 1.0;
                }

                string fmt = a.Str("format", null);
                string outArg = a.Str("out", null);
                if (fmt == null)
                {
                    if (outArg != null && outArg.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)) fmt = "jpg";
                    else if (outArg != null && outArg.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)) fmt = "jpg";
                    else fmt = "png";
                }
                fmt = fmt.ToLowerInvariant();
                if (fmt == "jpeg") fmt = "jpg";
                if (fmt != "png" && fmt != "jpg") throw new CliException("--format 仅支持 png 或 jpg");
                string ext = fmt == "jpg" ? ".jpg" : ".png";
                string path = ResolveOutPath(outArg, ext);

                if (fmt == "jpg")
                {
                    int quality = a.IntOpt("quality", 90);
                    if (quality < 10) quality = 10;
                    if (quality > 100) quality = 100;
                    ImageCodecInfo jpeg = null;
                    foreach (ImageCodecInfo ci in ImageCodecInfo.GetImageEncoders())
                        if (ci.FormatID == ImageFormat.Jpeg.Guid) { jpeg = ci; break; }
                    var ep = new EncoderParameters(1);
                    ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, (long)quality);
                    bmp.Save(path, jpeg, ep);
                }
                else
                {
                    bmp.Save(path, ImageFormat.Png);
                }

                Native.POINT cur;
                Native.GetCursorPos(out cur);
                var res = D(
                    "ok", true,
                    "path", path,
                    "image_width", bmp.Width,
                    "image_height", bmp.Height,
                    "region", RectArr(region.X, region.Y, region.Width, region.Height),
                    "scale", scale,
                    "captured_by", capturedBy,
                    "cursor", D("x", cur.X, "y", cur.Y)
                );
                if (Math.Abs(scale - 1.0) > 0.001)
                    res["mapping"] = "屏幕坐标 = region 的 x,y + 图片坐标 / scale";
                if (win != IntPtr.Zero) res["window"] = WindowInfoDict(win);
                return res;
            }
            finally
            {
                if (bmp != null) bmp.Dispose();
            }
        }

        static Rectangle ParseRect(string s)
        {
            string[] parts = s.Split(new char[] { ',', ' ', 'x' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 4) throw new CliException("矩形格式应为 x,y,width,height，实际: " + s);
            int[] v = new int[4];
            for (int i = 0; i < 4; i++)
                if (!int.TryParse(parts[i], out v[i])) throw new CliException("无效的矩形数值: " + s);
            if (v[2] <= 0 || v[3] <= 0) throw new CliException("矩形宽高必须大于 0");
            return new Rectangle(v[0], v[1], v[2], v[3]);
        }

        static Point ParsePoint(string s)
        {
            string[] parts = s.Split(new char[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2) throw new CliException("坐标格式应为 x,y，实际: " + s);
            int x, y;
            if (!int.TryParse(parts[0], out x) || !int.TryParse(parts[1], out y))
                throw new CliException("无效的坐标: " + s);
            return new Point(x, y);
        }

        static Color GetPixelColor(int x, int y)
        {
            Rectangle vs = SystemInformation.VirtualScreen;
            if (x < vs.Left || x >= vs.Right || y < vs.Top || y >= vs.Bottom)
                throw new CliException(string.Format("坐标 ({0},{1}) 超出屏幕范围", x, y));
            using (var bmp = new Bitmap(1, 1, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(x, y, 0, 0, new Size(1, 1), CopyPixelOperation.SourceCopy);
                }
                return bmp.GetPixel(0, 0);
            }
        }

        static Color ParseColor(string s)
        {
            string t = s.Trim();
            if (t.StartsWith("#")) t = t.Substring(1);
            if (t.Length == 3)
                t = new string(new char[] { t[0], t[0], t[1], t[1], t[2], t[2] });
            if (t.Length != 6) throw new CliException("颜色格式应为 RRGGBB 或 #RRGGBB，实际: " + s);
            int v;
            if (!int.TryParse(t, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v))
                throw new CliException("无效的颜色: " + s);
            return Color.FromArgb((v >> 16) & 0xFF, (v >> 8) & 0xFF, v & 0xFF);
        }

        static string HexColor(Color c)
        {
            return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
        }

        static object CmdPixel(CliArgs a)
        {
            int x = a.IntReq("x");
            int y = a.IntReq("y");
            Color c = GetPixelColor(x, y);
            return D("ok", true, "x", x, "y", y, "color", HexColor(c), "rgb", new int[] { c.R, c.G, c.B });
        }

        // ================= input: mouse =================
        static void SendInputs(Native.INPUT[] inputs)
        {
            int size = Marshal.SizeOf(typeof(Native.INPUT));
            uint sent = Native.SendInput((uint)inputs.Length, inputs, size);
            if (sent != (uint)inputs.Length)
            {
                int err = Marshal.GetLastWin32Error();
                throw new CliException("SendInput 失败，发送 " + inputs.Length + " 条仅成功 " + sent + " 条，Win32 错误码 " + err);
            }
        }

        static Native.INPUT MakeMouseInput(uint flags, int dx, int dy, uint data)
        {
            var inp = new Native.INPUT();
            inp.type = Native.INPUT_MOUSE;
            inp.u.mi.dx = dx;
            inp.u.mi.dy = dy;
            inp.u.mi.mouseData = data;
            inp.u.mi.dwFlags = flags;
            inp.u.mi.time = 0;
            inp.u.mi.dwExtraInfo = IntPtr.Zero;
            return inp;
        }

        static void EnsureForeground(CliArgs a)
        {
            IntPtr fg = Native.GetForegroundWindow();
            if (a.Has("fg-hwnd"))
            {
                IntPtr expected = ParseHwnd(a.Str("fg-hwnd", "0"));
                if (fg != expected)
                {
                    throw new CliException("前台窗口校验失败：期望 hwnd=" + expected.ToInt64() + "，实际=" + fg.ToInt64() + "（" + GetWindowTitle(fg) + "）", "FOREGROUND_MISMATCH");
                }
            }
            string ft = a.Str("fg-title", null);
            if (ft != null)
            {
                string title = fg != IntPtr.Zero ? GetWindowTitle(fg) : "";
                if (title.IndexOf(ft, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    throw new CliException("前台窗口校验失败：期望标题包含「" + ft + "」，实际「" + title + "」", "FOREGROUND_MISMATCH");
                }
            }
            string fp = a.Str("fg-process", null);
            if (fp != null)
            {
                uint pid;
                Native.GetWindowThreadProcessId(fg, out pid);
                string pn = ProcName(pid);
                string expectedProc = fp.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? fp.Substring(0, fp.Length - 4) : fp;
                if (!string.Equals(pn, expectedProc, StringComparison.OrdinalIgnoreCase))
                {
                    throw new CliException("前台窗口校验失败：期望进程「" + fp + "」，实际「" + pn + "」", "FOREGROUND_MISMATCH");
                }
            }
        }

        static void ValidatePointInScreen(int x, int y)
        {
            Rectangle vs = SystemInformation.VirtualScreen;
            if (x < vs.Left || x >= vs.Right || y < vs.Top || y >= vs.Bottom)
                throw new CliException(string.Format("坐标 ({0},{1}) 超出屏幕范围 ({2},{3})-({4},{5})",
                    x, y, vs.Left, vs.Top, vs.Right - 1, vs.Bottom - 1), "OUT_OF_SCREEN");
        }

        static Point GetCursorPosPoint()
        {
            Native.POINT p;
            if (!Native.GetCursorPos(out p)) return new Point(0, 0);
            return new Point(p.X, p.Y);
        }

        static void MoveSmooth(int tx, int ty, int durationMs, int steps)
        {
            Point start = GetCursorPosPoint();
            if (start.X == tx && start.Y == ty)
            {
                Native.SetCursorPos(tx, ty);
                return;
            }
            if (durationMs <= 0)
            {
                if (!Native.SetCursorPos(tx, ty)) throw new CliException("SetCursorPos 失败");
                return;
            }
            if (steps <= 0) steps = Math.Max(10, Math.Min(90, durationMs / 8));
            if (steps < 1) steps = 1;
            double sx = start.X, sy = start.Y;
            Random rnd = new Random(Guid.NewGuid().GetHashCode());
            Stopwatch sw = Stopwatch.StartNew();
            for (int i = 1; i <= steps; i++)
            {
                double t = (double)i / steps;
                double e = t < 0.5 ? 4 * t * t * t : 1 - Math.Pow(-2 * t + 2, 3) / 2;
                double x = sx + (tx - sx) * e;
                double y = sy + (ty - sy) * e;
                if (i < steps)
                {
                    x += (rnd.NextDouble() - 0.5) * 0.7;
                    y += (rnd.NextDouble() - 0.5) * 0.7;
                }
                int ix = (int)Math.Round(x), iy = (int)Math.Round(y);
                Native.SetCursorPos(ix, iy);
                int targetMs = (int)Math.Round(durationMs * t);
                int remain = targetMs - (int)sw.ElapsedMilliseconds;
                if (remain > 0 && i < steps) Thread.Sleep(remain);
            }
            Native.SetCursorPos(tx, ty);
        }

        static uint ButtonDownFlag(string button)
        {
            switch (button.ToLowerInvariant())
            {
                case "left": return Native.MOUSEEVENTF_LEFTDOWN;
                case "right": return Native.MOUSEEVENTF_RIGHTDOWN;
                case "middle": return Native.MOUSEEVENTF_MIDDLEDOWN;
                default: throw new CliException("无效的鼠标按键: " + button + "（支持 left/right/middle）");
            }
        }

        static uint ButtonUpFlag(string button)
        {
            switch (button.ToLowerInvariant())
            {
                case "left": return Native.MOUSEEVENTF_LEFTUP;
                case "right": return Native.MOUSEEVENTF_RIGHTUP;
                case "middle": return Native.MOUSEEVENTF_MIDDLEUP;
                default: throw new CliException("无效的鼠标按键: " + button + "（支持 left/right/middle）");
            }
        }

        static void MouseButtonEvent(string button, bool down)
        {
            uint flag = down ? ButtonDownFlag(button) : ButtonUpFlag(button);
            SendInputs(new Native.INPUT[] { MakeMouseInput(flag, 0, 0, 0) });
        }

        static List<int> ParseModifiers(string mods)
        {
            var list = new List<int>();
            if (string.IsNullOrEmpty(mods)) return list;
            string[] parts = mods.Split(new char[] { ',', ' ', '+' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string p in parts)
            {
                int vk;
                if (!VkMap.TryGetValue(p, out vk))
                    throw new CliException("无效的修饰键: " + p + "（支持 ctrl/alt/shift/win）");
                list.Add(vk);
            }
            return list;
        }

        static void ClickAt(int? x, int? y, string button, int count, int intervalMs, string mods, bool instant, int durationMs)
        {
            if (count < 1) throw new CliException("--count 必须 >= 1");
            if (count > 10) throw new CliException("--count 最大 10");
            if (x.HasValue != y.HasValue) throw new CliException("--x 和 --y 必须同时提供");
            if (x.HasValue)
            {
                ValidatePointInScreen(x.Value, y.Value);
                MoveSmooth(x.Value, y.Value, instant ? 0 : durationMs, 0);
            }
            List<int> modVks = ParseModifiers(mods);
            foreach (int vk in modVks) { KeyDownVk(vk); Thread.Sleep(12); }
            try
            {
                Random rnd = new Random(Guid.NewGuid().GetHashCode());
                for (int i = 0; i < count; i++)
                {
                    MouseButtonEvent(button, true);
                    Thread.Sleep(instant ? 8 : rnd.Next(35, 75));
                    MouseButtonEvent(button, false);
                    if (i < count - 1) Thread.Sleep(instant ? Math.Max(20, intervalMs) : intervalMs + rnd.Next(-15, 20));
                }
            }
            finally
            {
                for (int i = modVks.Count - 1; i >= 0; i--) KeyUpVk(modVks[i]);
            }
        }

        static object CmdMouse(string sub, CliArgs a)
        {
            EnsureForeground(a);
            bool instant = a.Flag("instant");
            switch (sub)
            {
                case "position":
                case "pos":
                {
                    Point p = GetCursorPosPoint();
                    return D("ok", true, "x", p.X, "y", p.Y);
                }
                case "move":
                {
                    Point start = GetCursorPosPoint();
                    int nx, ny;
                    if (a.Has("dx") || a.Has("dy"))
                    {
                        nx = start.X + a.IntOpt("dx", 0);
                        ny = start.Y + a.IntOpt("dy", 0);
                    }
                    else
                    {
                        nx = a.IntReq("x");
                        ny = a.IntReq("y");
                    }
                    ValidatePointInScreen(nx, ny);
                    int duration = a.IntOpt("duration", instant ? 0 : 160);
                    int steps = a.IntOpt("steps", 0);
                    MoveSmooth(nx, ny, duration, steps);
                    Point p = GetCursorPosPoint();
                    return D("ok", true, "x", p.X, "y", p.Y, "from", new int[] { start.X, start.Y });
                }
                case "click":
                case "doubleclick":
                case "rightclick":
                case "middleclick":
                {
                    int count = a.IntOpt("count", 1);
                    string button = a.Str("button", "left");
                    if (sub == "doubleclick") { count = 2; }
                    else if (sub == "rightclick") { button = "right"; }
                    else if (sub == "middleclick") { button = "middle"; }
                    int? x = a.IntOpt("x");
                    int? y = a.IntOpt("y");
                    int interval = a.IntOpt("interval", 90);
                    int duration = a.IntOpt("duration", 150);
                    ClickAt(x, y, button, count, interval, a.Str("modifiers", null), instant, duration);
                    Point p = GetCursorPosPoint();
                    return D("ok", true, "action", "click", "button", button, "count", count, "x", p.X, "y", p.Y);
                }
                case "down":
                case "up":
                {
                    if (a.Has("x") || a.Has("y"))
                    {
                        int x = a.IntReq("x"), y = a.IntReq("y");
                        ValidatePointInScreen(x, y);
                        MoveSmooth(x, y, instant ? 0 : a.IntOpt("duration", 120), 0);
                    }
                    string button = a.Str("button", "left");
                    MouseButtonEvent(button, sub == "down");
                    Point p = GetCursorPosPoint();
                    return D("ok", true, "action", sub, "button", button, "x", p.X, "y", p.Y);
                }
                case "drag":
                {
                    var pts = new List<Point>();
                    string pointsArg = a.Str("points", null);
                    if (pointsArg != null)
                    {
                        foreach (string seg in pointsArg.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                            pts.Add(ParsePoint(seg.Trim()));
                    }
                    else
                    {
                        string from = a.Str("from", null), to = a.Str("to", null);
                        if (from == null || to == null) throw new CliException("drag 需要 --from x,y --to x,y 或 --points \"x1,y1;x2,y2;...\"");
                        pts.Add(ParsePoint(from));
                        pts.Add(ParsePoint(to));
                    }
                    if (pts.Count < 2) throw new CliException("drag 至少需要 2 个点");
                    foreach (Point pt in pts) ValidatePointInScreen(pt.X, pt.Y);
                    string button = a.Str("button", "left");
                    int duration = a.IntOpt("duration", 520);
                    int steps = a.IntOpt("steps", 0);
                    string mods = a.Str("modifiers", null);
                    List<int> modVks = ParseModifiers(mods);
                    foreach (int vk in modVks) { KeyDownVk(vk); Thread.Sleep(12); }
                    try
                    {
                        MoveSmooth(pts[0].X, pts[0].Y, instant ? 0 : Math.Min(duration / 3, 180), 0);
                        Thread.Sleep(instant ? 10 : 40);
                        MouseButtonEvent(button, true);
                        Thread.Sleep(instant ? 10 : 55);
                        try
                        {
                            double total = 0;
                            for (int i = 1; i < pts.Count; i++)
                                total += Math.Sqrt(Math.Pow(pts[i].X - pts[i - 1].X, 2) + Math.Pow(pts[i].Y - pts[i - 1].Y, 2));
                            if (total < 1) total = 1;
                            for (int i = 1; i < pts.Count; i++)
                            {
                                Point p0 = pts[i - 1], p1 = pts[i];
                                double dist = Math.Sqrt(Math.Pow(p1.X - p0.X, 2) + Math.Pow(p1.Y - p0.Y, 2));
                                int segMs = instant ? 0 : (int)Math.Round(duration * (dist / total));
                                int segSteps = steps > 0 ? Math.Max(2, steps / (pts.Count - 1)) : Math.Max(4, segMs / 12);
                                if (instant) segSteps = 1;
                                for (int s = 1; s <= segSteps; s++)
                                {
                                    double t = (double)s / segSteps;
                                    double e = t < 0.5 ? 2 * t * t : 1 - Math.Pow(-2 * t + 2, 2) / 2;
                                    int ix = (int)Math.Round(p0.X + (p1.X - p0.X) * e);
                                    int iy = (int)Math.Round(p0.Y + (p1.Y - p0.Y) * e);
                                    Native.SetCursorPos(ix, iy);
                                    if (!instant && segMs > 0) Thread.Sleep(Math.Max(1, segMs / segSteps));
                                }
                                Native.SetCursorPos(p1.X, p1.Y);
                            }
                        }
                        finally
                        {
                            Thread.Sleep(instant ? 10 : 50);
                            MouseButtonEvent(button, false);
                        }
                    }
                    finally
                    {
                        for (int i = modVks.Count - 1; i >= 0; i--) KeyUpVk(modVks[i]);
                    }
                    Point end = GetCursorPosPoint();
                    return D("ok", true, "action", "drag", "from", new int[] { pts[0].X, pts[0].Y }, "to", new int[] { pts[pts.Count - 1].X, pts[pts.Count - 1].Y }, "points", pts.Count, "button", button, "x", end.X, "y", end.Y);
                }
                case "scroll":
                {
                    int? sx = a.IntOpt("x");
                    int? sy = a.IntOpt("y");
                    if (sx.HasValue != sy.HasValue) throw new CliException("--x 和 --y 必须同时提供");
                    if (sx.HasValue)
                    {
                        ValidatePointInScreen(sx.Value, sy.Value);
                        MoveSmooth(sx.Value, sy.Value, instant ? 0 : 140, 0);
                    }
                    string direction = a.Str("direction", null);
                    int clicks = a.IntOpt("clicks", 3);
                    int amount = a.IntOpt("amount", int.MinValue);
                    bool horizontal = false;
                    int signedClicks;
                    if (amount != int.MinValue)
                    {
                        signedClicks = amount;
                    }
                    else
                    {
                        if (direction == null) direction = "down";
                        direction = direction.ToLowerInvariant();
                        if (clicks < 1) clicks = 1;
                        if (direction == "up") signedClicks = clicks;
                        else if (direction == "down") signedClicks = -clicks;
                        else if (direction == "right") { signedClicks = clicks; horizontal = true; }
                        else if (direction == "left") { signedClicks = -clicks; horizontal = true; }
                        else throw new CliException("无效的滚动方向: " + direction + "（支持 up/down/left/right）");
                    }
                    if (Math.Abs(signedClicks) > 100) throw new CliException("滚动格数过大（最大 100）");
                    int sign = Math.Sign(signedClicks);
                    int n = Math.Abs(signedClicks);
                    Random rnd = new Random(Guid.NewGuid().GetHashCode());
                    for (int i = 0; i < n; i++)
                    {
                        uint flag = horizontal ? Native.MOUSEEVENTF_HWHEEL : Native.MOUSEEVENTF_WHEEL;
                        uint data = unchecked((uint)(sign * 120));
                        SendInputs(new Native.INPUT[] { MakeMouseInput(flag, 0, 0, data) });
                        if (!instant) Thread.Sleep(rnd.Next(18, 40));
                    }
                    return D("ok", true, "action", "scroll", "direction", direction ?? (horizontal ? (sign > 0 ? "right" : "left") : (sign > 0 ? "up" : "down")), "notches", signedClicks);
                }
                default:
                    throw new CliException("未知 mouse 子命令: " + sub + "（可用 move/click/doubleclick/rightclick/middleclick/down/up/drag/scroll/position）");
            }
        }

        // ================= input: keyboard =================
        static readonly Dictionary<string, int> VkMap = BuildVkMap();

        static Dictionary<string, int> BuildVkMap()
        {
            var m = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (char c = 'a'; c <= 'z'; c++) m[c.ToString()] = 0x41 + (c - 'a');
            for (char c = '0'; c <= '9'; c++) m[c.ToString()] = 0x30 + (c - '0');
            for (int i = 1; i <= 24; i++) m["f" + i] = 0x6F + i;

            m["backspace"] = 0x08; m["back"] = 0x08; m["bksp"] = 0x08;
            m["tab"] = 0x09;
            m["enter"] = 0x0D; m["return"] = 0x0D;
            m["shift"] = 0x10; m["lshift"] = 0xA0; m["rshift"] = 0xA1;
            m["ctrl"] = 0x11; m["control"] = 0x11; m["lctrl"] = 0xA2; m["rctrl"] = 0xA3;
            m["alt"] = 0x12; m["lalt"] = 0xA4; m["ralt"] = 0xA5; m["menu-alt"] = 0xA5;
            m["win"] = 0x5B; m["lwin"] = 0x5B; m["meta"] = 0x5B; m["super"] = 0x5B; m["rwin"] = 0x5C;
            m["esc"] = 0x1B; m["escape"] = 0x1B;
            m["space"] = 0x20;
            m["pageup"] = 0x21; m["pgup"] = 0x21;
            m["pagedown"] = 0x22; m["pgdn"] = 0x22;
            m["end"] = 0x23; m["home"] = 0x24;
            m["left"] = 0x25; m["up"] = 0x26; m["right"] = 0x27; m["down"] = 0x28;
            m["printscreen"] = 0x2C; m["prtsc"] = 0x2C;
            m["insert"] = 0x2D; m["ins"] = 0x2D;
            m["delete"] = 0x2E; m["del"] = 0x2E;
            m["pause"] = 0x13; m["capslock"] = 0x14; m["caps"] = 0x14;
            m["numlock"] = 0x90; m["scrolllock"] = 0x91;
            m["apps"] = 0x5D; m["menu"] = 0x5D; m["contextmenu"] = 0x5D;
            m["multiply"] = 0x6A; m["add"] = 0x6B; m["plus"] = 0xBB; m["subtract"] = 0x6D; m["minus"] = 0xBD; m["decimal"] = 0x6E; m["divide"] = 0x6F;
            for (int i = 0; i <= 9; i++) m["numpad" + i] = 0x60 + i;
            m["volumeup"] = 0xAF; m["volup"] = 0xAF; m["volumedown"] = 0xAE; m["voldown"] = 0xAE;
            m["volumemute"] = 0xAD; m["mute"] = 0xAD;
            m["playpause"] = 0xB3; m["nexttrack"] = 0xB0; m["prevtrack"] = 0xB1; m["stop"] = 0xB2;
            m["browserback"] = 0xA6; m["browserforward"] = 0xA7; m["browserrefresh"] = 0xA8;
            m["browserstop"] = 0xA9; m["browserhome"] = 0xAC; m["search"] = 0xAA; m["favorites"] = 0xAB;
            // 常用符号键（物理键位，不自动加 Shift）
            m["-"] = 0xBD; m["="] = 0xBB; m["["] = 0xDB; m["]"] = 0xDD; m["\\"] = 0xDC;
            m[";"] = 0xBA; m["'"] = 0xDE; m[","] = 0xBC; m["."] = 0xBE; m["/"] = 0xBF; m["`"] = 0xC0;
            m["comma"] = 0xBC; m["period"] = 0xBE; m["slash"] = 0xBF; m["semicolon"] = 0xBA; m["quote"] = 0xDE;
            m["backslash"] = 0xDC; m["lbracket"] = 0xDB; m["rbracket"] = 0xDD; m["backtick"] = 0xC0; m["equals"] = 0xBB;
            return m;
        }

        static int ResolveVk(string token)
        {
            int vk;
            if (!VkMap.TryGetValue(token.Trim(), out vk))
                throw new CliException("未知按键名: " + token + "（支持字母/数字/f1-f24/enter/tab/esc/方向键等，详见 SKILL.md）");
            return vk;
        }

        static bool IsExtendedVk(int vk)
        {
            switch (vk)
            {
                case 0x21: case 0x22: case 0x23: case 0x24: case 0x25: case 0x26: case 0x27: case 0x28:
                case 0x2C: case 0x2D: case 0x2E: case 0x5B: case 0x5C: case 0x5D: case 0x90:
                case 0xA3: case 0xA5:
                    return true;
            }
            if (vk >= 0xA6 && vk <= 0xB7) return true;
            return false;
        }

        static bool IsModifierVk(int vk)
        {
            switch (vk)
            {
                case 0x10: case 0x11: case 0x12:
                case 0xA0: case 0xA1: case 0xA2: case 0xA3: case 0xA4: case 0xA5: case 0x5B: case 0x5C:
                    return true;
            }
            return false;
        }

        static Native.INPUT MakeKeyInput(ushort vk, ushort scan, uint flags)
        {
            var inp = new Native.INPUT();
            inp.type = Native.INPUT_KEYBOARD;
            inp.u.ki.wVk = vk;
            inp.u.ki.wScan = scan;
            inp.u.ki.dwFlags = flags;
            inp.u.ki.time = 0;
            inp.u.ki.dwExtraInfo = IntPtr.Zero;
            return inp;
        }

        static void KeyDownVk(int vk)
        {
            ushort scan = (ushort)Native.MapVirtualKey((uint)vk, 0);
            uint flags = IsExtendedVk(vk) ? Native.KEYEVENTF_EXTENDEDKEY : 0;
            SendInputs(new Native.INPUT[] { MakeKeyInput((ushort)vk, scan, flags) });
        }

        static void KeyUpVk(int vk)
        {
            ushort scan = (ushort)Native.MapVirtualKey((uint)vk, 0);
            uint flags = Native.KEYEVENTF_KEYUP | (IsExtendedVk(vk) ? Native.KEYEVENTF_EXTENDEDKEY : 0);
            SendInputs(new Native.INPUT[] { MakeKeyInput((ushort)vk, scan, flags) });
        }

        static void SendVirtualKeyTap(int vk)
        {
            KeyDownVk(vk);
            Thread.Sleep(15);
            KeyUpVk(vk);
        }

        static void SendCombo(string combo)
        {
            if (string.IsNullOrWhiteSpace(combo)) throw new CliException("按键组合不能为空");
            string[] parts = combo.Split('+');
            var keys = new List<int>();
            for (int i = 0; i < parts.Length; i++)
            {
                string t = parts[i].Trim();
                if (t.Length == 0)
                {
                    if (i == parts.Length - 1 && combo.EndsWith("+") && parts.Length > 1)
                    {
                        // "ctrl++" 形式：最后一个空串视为 plus
                        keys.Add(0xBB);
                        continue;
                    }
                    throw new CliException("按键组合格式错误: " + combo);
                }
                if (t.Length > 1 && (t[0] == 'f' || t[0] == 'F'))
                {
                    int fnum;
                    if (int.TryParse(t.Substring(1), out fnum) && (fnum < 1 || fnum > 24))
                        throw new CliException("功能键仅支持 F1-F24: " + t);
                }
                keys.Add(ResolveVk(t));
            }
            var mods = new List<int>();
            var mains = new List<int>();
            foreach (int vk in keys)
            {
                if (IsModifierVk(vk)) mods.Add(vk);
                else mains.Add(vk);
            }
            foreach (int vk in mods) { KeyDownVk(vk); Thread.Sleep(12); }
            try
            {
                if (mains.Count == 0)
                {
                    foreach (int vk in mods) { Thread.Sleep(20); KeyUpVk(vk); }
                    mods.Clear();
                }
                else
                {
                    foreach (int vk in mains)
                    {
                        KeyDownVk(vk);
                        Thread.Sleep(18);
                        KeyUpVk(vk);
                        Thread.Sleep(12);
                    }
                }
            }
            finally
            {
                for (int i = mods.Count - 1; i >= 0; i--) { KeyUpVk(mods[i]); Thread.Sleep(8); }
            }
        }

        static void TypeUnicode(string text, int intervalMs)
        {
            if (text == null) text = "";
            if (intervalMs < 0) intervalMs = 0;
            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                if (c == '\r')
                {
                    if (i + 1 < text.Length && text[i + 1] == '\n') { i++; }
                    KeyDownVk(0x0D); Thread.Sleep(12); KeyUpVk(0x0D);
                    i++;
                    if (intervalMs > 0) Thread.Sleep(intervalMs);
                    continue;
                }
                if (c == '\n') { KeyDownVk(0x0D); Thread.Sleep(12); KeyUpVk(0x0D); i++; if (intervalMs > 0) Thread.Sleep(intervalMs); continue; }
                if (c == '\t') { KeyDownVk(0x09); Thread.Sleep(12); KeyUpVk(0x09); i++; if (intervalMs > 0) Thread.Sleep(intervalMs); continue; }

                if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    Native.INPUT[] arr = new Native.INPUT[4];
                    arr[0] = MakeKeyInput(0, (ushort)c, Native.KEYEVENTF_UNICODE);
                    arr[1] = MakeKeyInput(0, (ushort)text[i + 1], Native.KEYEVENTF_UNICODE);
                    arr[2] = MakeKeyInput(0, (ushort)c, Native.KEYEVENTF_UNICODE | Native.KEYEVENTF_KEYUP);
                    arr[3] = MakeKeyInput(0, (ushort)text[i + 1], Native.KEYEVENTF_UNICODE | Native.KEYEVENTF_KEYUP);
                    SendInputs(arr);
                    i += 2;
                }
                else
                {
                    Native.INPUT[] arr = new Native.INPUT[2];
                    arr[0] = MakeKeyInput(0, (ushort)c, Native.KEYEVENTF_UNICODE);
                    arr[1] = MakeKeyInput(0, (ushort)c, Native.KEYEVENTF_UNICODE | Native.KEYEVENTF_KEYUP);
                    SendInputs(arr);
                    i++;
                }
                if (intervalMs > 0) Thread.Sleep(intervalMs);
            }
        }

        static void SetClipboardTextRobust(string text)
        {
            Exception last = null;
            for (int i = 0; i < 8; i++)
            {
                try
                {
                    if (string.IsNullOrEmpty(text)) Clipboard.Clear();
                    else Clipboard.SetText(text, TextDataFormat.UnicodeText);
                    return;
                }
                catch (Exception ex) { last = ex; Thread.Sleep(70); }
            }
            throw new CliException("写入剪贴板失败: " + (last != null ? last.Message : "unknown"));
        }

        static string GetClipboardTextSafe()
        {
            try
            {
                if (Clipboard.ContainsText(TextDataFormat.UnicodeText)) return Clipboard.GetText(TextDataFormat.UnicodeText);
                if (Clipboard.ContainsText()) return Clipboard.GetText();
            }
            catch { }
            return null;
        }

        static object CmdKey(string sub, CliArgs a, string[] raw)
        {
            EnsureForeground(a);
            if (sub == "press" || sub == "combo" || sub == "tap")
            {
                string combo = a.Pos.Count > 0 ? a.Pos[0] : a.Str("combo", a.Str("keys", null));
                if (string.IsNullOrEmpty(combo)) throw new CliException("key press 需要按键组合，如: key press ctrl+c");
                SendCombo(combo);
                return D("ok", true, "action", "press", "combo", combo);
            }
            if (sub == "down" || sub == "up")
            {
                string key = a.Pos.Count > 0 ? a.Pos[0] : a.Str("key", null);
                if (string.IsNullOrEmpty(key)) throw new CliException("key " + sub + " 需要按键名，如: key down ctrl");
                int vk = ResolveVk(key);
                if (sub == "down") KeyDownVk(vk); else KeyUpVk(vk);
                return D("ok", true, "action", sub, "key", key);
            }
            if (sub == "type" || sub == "text")
            {
                string text = a.Str("text", null);
                if (text == null)
                {
                    string tf = a.Str("text-file", null);
                    if (tf != null)
                    {
                        if (!File.Exists(tf)) throw new CliException("文本文件不存在: " + tf);
                        text = File.ReadAllText(tf, Encoding.UTF8);
                    }
                }
                if (text == null) throw new CliException("key type 需要 --text \"...\" 或 --text-file <UTF-8文件>");
                string method = a.Str("method", "unicode").ToLowerInvariant();
                int interval = a.IntOpt("interval", 4);
                if (method == "paste")
                {
                    bool keep = a.Flag("keep-clipboard");
                    string oldText = null;
                    bool hadText = false;
                    if (!keep)
                    {
                        try { hadText = Clipboard.ContainsText(TextDataFormat.UnicodeText); } catch { }
                        if (hadText) oldText = GetClipboardTextSafe();
                    }
                    SetClipboardTextRobust(text);
                    Thread.Sleep(70);
                    SendCombo("ctrl+v");
                    Thread.Sleep(140);
                    if (!keep && hadText && oldText != null)
                    {
                        try { SetClipboardTextRobust(oldText); } catch { }
                    }
                    return D("ok", true, "action", "type", "method", "paste", "length", text.Length);
                }
                else if (method == "unicode")
                {
                    TypeUnicode(text, interval);
                    return D("ok", true, "action", "type", "method", "unicode", "length", text.Length);
                }
                else
                {
                    throw new CliException("--method 仅支持 unicode 或 paste");
                }
            }
            throw new CliException("未知 key 子命令: " + sub + "（可用 press/type/down/up）");
        }

        // ================= clipboard =================
        static T WithClipboardRetry<T>(Func<T> f)
        {
            Exception last = null;
            for (int i = 0; i < 8; i++)
            {
                try { return f(); }
                catch (Exception ex) { last = ex; Thread.Sleep(70); }
            }
            throw new CliException("访问剪贴板失败: " + (last != null ? last.Message : "unknown"));
        }

        static object CmdClipboard(string sub, CliArgs a)
        {
            if (sub == "get")
            {
                string fmt = a.Str("format", "text").ToLowerInvariant();
                if (fmt == "text")
                {
                    string text = WithClipboardRetry<string>(delegate
                    {
                        if (Clipboard.ContainsText(TextDataFormat.UnicodeText)) return Clipboard.GetText(TextDataFormat.UnicodeText);
                        if (Clipboard.ContainsText()) return Clipboard.GetText();
                        return null;
                    });
                    var formats = new List<string>();
                    try
                    {
                        IDataObject dobj = Clipboard.GetDataObject();
                        if (dobj != null)
                            foreach (string f in dobj.GetFormats(false)) formats.Add(f);
                    }
                    catch { }
                    var res = D("ok", true, "format", "text", "has_text", text != null, "text", text, "length", text != null ? text.Length : 0, "available_formats", formats);
                    return res;
                }
                if (fmt == "image")
                {
                    Image img = WithClipboardRetry<Image>(delegate
                    {
                        return Clipboard.ContainsImage() ? Clipboard.GetImage() : null;
                    });
                    if (img == null) return D("ok", true, "format", "image", "has_image", false);
                    try
                    {
                        string path = ResolveOutPath(a.Str("out", null), ".png");
                        img.Save(path, ImageFormat.Png);
                        return D("ok", true, "format", "image", "has_image", true, "path", path, "width", img.Width, "height", img.Height);
                    }
                    finally { img.Dispose(); }
                }
                if (fmt == "files")
                {
                    var files = WithClipboardRetry<string[]>(delegate
                    {
                        return Clipboard.ContainsFileDropList() ? Clipboard.GetFileDropList().Cast<string>().ToArray() : new string[0];
                    });
                    return D("ok", true, "format", "files", "files", files);
                }
                throw new CliException("--format 支持 text/image/files");
            }
            if (sub == "set")
            {
                if (a.Has("image"))
                {
                    string ip = a.Str("image", "");
                    if (!File.Exists(ip)) throw new CliException("图片不存在: " + ip);
                    using (var img = Image.FromFile(ip))
                    {
                        WithClipboardRetry<object>(delegate { Clipboard.SetImage(img); return null; });
                    }
                    return D("ok", true, "format", "image", "path", ip);
                }
                string text = ReadTextOption(a, "text");
                if (text == null) throw new CliException("clipboard set 需要 --text \"...\"、--text-file <文件> 或 --image <图片>");
                SetClipboardTextRobust(text);
                return D("ok", true, "format", "text", "length", text.Length);
            }
            if (sub == "clear")
            {
                WithClipboardRetry<object>(delegate { Clipboard.Clear(); return null; });
                return D("ok", true, "action", "clear");
            }
            throw new CliException("未知 clipboard 子命令: " + sub + "（可用 get/set/clear）");
        }

        // ================= UI Automation =================
        class UiaNode
        {
            public AutomationElement El;
            public Dictionary<string, object> Info;
            public int Depth;
        }

        class UiaResult
        {
            public List<UiaNode> Nodes = new List<UiaNode>();
            public bool Truncated = false;
            public IntPtr RootHwnd = IntPtr.Zero;
            public AutomationElement RootEl = null;
        }

        static string CleanPatternName(string programmatic)
        {
            if (programmatic == null) return "";
            string s = programmatic.Replace("PatternIdentifiers.Pattern", "");
            return s;
        }

        static AutomationElement ResolveUiaRoot(CliArgs a, out IntPtr hwndOut)
        {
            bool useDesktop = a.Flag("desktop");
            hwndOut = IntPtr.Zero;
            if (!useDesktop)
            {
                IntPtr h = ResolveWindow(a, false, new string[] { "window" });
                if (h == IntPtr.Zero) h = Native.GetForegroundWindow();
                if (h == IntPtr.Zero) throw new CliException("没有可用的前台窗口");
                hwndOut = h;
                return AutomationElement.FromHandle(h);
            }
            return AutomationElement.RootElement;
        }

        static bool IsInteractiveRole(string role)
        {
            switch (role)
            {
                case "Button": case "CheckBox": case "RadioButton": case "ComboBox": case "Edit":
                case "Hyperlink": case "ListItem": case "MenuItem": case "TabItem": case "TreeItem":
                case "Slider": case "Spinner": case "SplitButton": case "DataItem": case "Thumb":
                    return true;
            }
            return false;
        }

        static bool HasInteractivePattern(string[] patterns)
        {
            foreach (string p in patterns)
            {
                if (p == "Invoke" || p == "Value" || p == "Toggle" || p == "SelectionItem" || p == "ExpandCollapse" || p == "LegacyIAccessible")
                    return true;
            }
            return false;
        }

        static UiaResult CollectUiaNodes(CliArgs a)
        {
            IntPtr rootHwnd;
            AutomationElement root = ResolveUiaRoot(a, out rootHwnd);
            int maxDepth = a.IntOpt("max-depth", 10);
            if (maxDepth < 0) maxDepth = 0;
            if (maxDepth > 40) maxDepth = 40;
            int maxElements = a.IntOpt("max-elements", 300);
            if (maxElements < 1) maxElements = 1;
            if (maxElements > 3000) maxElements = 3000;
            bool interactiveOnly = a.Flag("interactive-only");
            bool includeOffscreen = a.Flag("include-offscreen");
            string filter = a.Str("filter", null);

            var res = new UiaResult();
            res.RootHwnd = rootHwnd;
            res.RootEl = root;
            int visited = 0;
            int maxVisited = Math.Max(2000, maxElements * 15);

            Action<AutomationElement, int> walk = null;
            walk = delegate(AutomationElement el, int depth)
            {
                if (res.Nodes.Count >= maxElements) { res.Truncated = true; return; }
                if (visited++ > maxVisited) { res.Truncated = true; return; }

                bool offscreen = false;
                try { offscreen = el.Current.IsOffscreen; } catch { }
                if (!includeOffscreen && offscreen && depth > 0) return;

                Dictionary<string, object> info = null;
                try
                {
                    string role = el.Current.ControlType.ProgrammaticName.Replace("ControlType.", "");
                    string name = SafeStr(delegate { return el.Current.Name; });
                    string aid = SafeStr(delegate { return el.Current.AutomationId; });
                    string cls = SafeStr(delegate { return el.Current.ClassName; });
                    bool enabled = false, focused = false, focusable = false;
                    try { enabled = el.Current.IsEnabled; } catch { }
                    try { focused = el.Current.HasKeyboardFocus; } catch { }
                    try { focusable = el.Current.IsKeyboardFocusable; } catch { }

                    string[] patterns = new string[0];
                    try
                    {
                        AutomationPattern[] pats = el.GetSupportedPatterns();
                        var names = new List<string>();
                        foreach (AutomationPattern p in pats)
                        {
                            string clean = CleanPatternName(p.ProgrammaticName);
                            if (!string.IsNullOrEmpty(clean)) names.Add(clean);
                        }
                        patterns = names.ToArray();
                    }
                    catch { }

                    string value = "";
                    if (patterns.Contains("Value"))
                    {
                        try
                        {
                            var vp = (ValuePattern)el.GetCurrentPattern(ValuePattern.Pattern);
                            value = vp.Current.Value ?? "";
                            if (value.Length > 300) value = value.Substring(0, 300) + "…";
                        }
                        catch { }
                    }
                    string toggleState = null;
                    if (patterns.Contains("Toggle"))
                    {
                        try
                        {
                            var tp = (TogglePattern)el.GetCurrentPattern(TogglePattern.Pattern);
                            toggleState = tp.Current.ToggleState.ToString();
                        }
                        catch { }
                    }
                    string expandState = null;
                    if (patterns.Contains("ExpandCollapse"))
                    {
                        try
                        {
                            var ep = (ExpandCollapsePattern)el.GetCurrentPattern(ExpandCollapsePattern.Pattern);
                            expandState = ep.Current.ExpandCollapseState.ToString();
                        }
                        catch { }
                    }

                    bool interactive = IsInteractiveRole(role) || HasInteractivePattern(patterns) || focusable;
                    bool hasName = !string.IsNullOrEmpty(name);
                    bool hasValue = !string.IsNullOrEmpty(value);
                    bool keepRole = role == "Window" || role == "Document" || role == "Edit";
                    bool include = hasName || hasValue || keepRole || interactive;
                    if (interactiveOnly && !interactive) include = false;
                    if (include && filter != null)
                    {
                        string hay = (name + " " + aid + " " + cls + " " + value + " " + role).ToLowerInvariant();
                        if (!hay.Contains(filter.ToLowerInvariant())) include = false;
                    }
                    if (include)
                    {
                        System.Windows.Rect r = System.Windows.Rect.Empty;
                        try { r = el.Current.BoundingRectangle; } catch { }
                        int rx = double.IsInfinity(r.X) || double.IsNaN(r.X) ? 0 : (int)Math.Round(r.X);
                        int ry = double.IsInfinity(r.Y) || double.IsNaN(r.Y) ? 0 : (int)Math.Round(r.Y);
                        int rw = double.IsInfinity(r.Width) || double.IsNaN(r.Width) ? 0 : (int)Math.Round(r.Width);
                        int rh = double.IsInfinity(r.Height) || double.IsNaN(r.Height) ? 0 : (int)Math.Round(r.Height);
                        info = D(
                            "i", res.Nodes.Count,
                            "depth", depth,
                            "role", role,
                            "name", name.Length > 160 ? name.Substring(0, 160) + "…" : name,
                            "aid", aid,
                            "cls", cls,
                            "rect", RectArr(rx, ry, rw, rh),
                            "center", new int[] { rx + rw / 2, ry + rh / 2 },
                            "enabled", enabled,
                            "focused", focused,
                            "patterns", patterns
                        );
                        if (hasValue) info["value"] = value;
                        if (toggleState != null) info["toggle"] = toggleState;
                        if (expandState != null) info["expand"] = expandState;
                        var node = new UiaNode();
                        node.El = el;
                        node.Info = info;
                        node.Depth = depth;
                        res.Nodes.Add(node);
                    }
                }
                catch { }

                if (depth >= maxDepth) return;
                AutomationElement child = null;
                try { child = TreeWalker.ControlViewWalker.GetFirstChild(el); } catch { child = null; }
                while (child != null)
                {
                    if (res.Nodes.Count >= maxElements) { res.Truncated = true; break; }
                    walk(child, depth + 1);
                    try { child = TreeWalker.ControlViewWalker.GetNextSibling(child); } catch { break; }
                }
            };

            walk(root, 0);
            return res;
        }

        static UiaNode FindUiaNode(UiaResult res, CliArgs a)
        {
            if (a.Has("index"))
            {
                int idx = a.IntOpt("index").Value;
                if (idx < 0 || idx >= res.Nodes.Count)
                    throw new CliException("元素索引 " + idx + " 超出范围（当前共 " + res.Nodes.Count + " 个，truncated=" + res.Truncated + "）");
                return res.Nodes[idx];
            }
            string name = a.Str("name", null);
            string aid = a.Str("automation-id", null);
            string role = a.Str("role", null);
            string cls = a.Str("class", null);
            bool exact = a.Flag("exact");
            if (name == null && aid == null && role == null && cls == null)
                throw new CliException("需要 --index 或至少一个选择器（--name / --automation-id / --role / --class）");

            var matches = new List<UiaNode>();
            foreach (UiaNode n in res.Nodes)
            {
                string nn = Convert.ToString(n.Info["name"]);
                if (name != null)
                {
                    if (exact)
                    {
                        if (!string.Equals(nn, name, StringComparison.OrdinalIgnoreCase)) continue;
                    }
                    else
                    {
                        if (nn.IndexOf(name, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    }
                }
                if (aid != null && !string.Equals(Convert.ToString(n.Info["aid"]), aid, StringComparison.OrdinalIgnoreCase)) continue;
                if (role != null && !string.Equals(Convert.ToString(n.Info["role"]), role, StringComparison.OrdinalIgnoreCase)) continue;
                if (cls != null && !string.Equals(Convert.ToString(n.Info["cls"]), cls, StringComparison.OrdinalIgnoreCase)) continue;
                matches.Add(n);
            }
            if (matches.Count == 0)
                throw new CliException("未找到匹配元素（当前范围内共 " + res.Nodes.Count + " 个元素；可用 uia tree 重新查看）");

            int nth = a.IntOpt("nth", -1);
            if (nth >= 0)
            {
                if (nth >= matches.Count) throw new CliException("--nth " + nth + " 超出范围（匹配 " + matches.Count + " 个）");
                return matches[nth];
            }
            if (matches.Count > 1)
            {
                var cands = new List<object>();
                for (int i = 0; i < Math.Min(8, matches.Count); i++)
                {
                    var mi = new Dictionary<string, object>(matches[i].Info);
                    cands.Add(mi);
                }
                var ex = new CliException("匹配到 " + matches.Count + " 个元素，请用 --nth 0.." + (matches.Count - 1) + " 指定，或收窄条件（默认不猜测）", "AMBIGUOUS_ELEMENT");
                ex.Data["candidates"] = cands;
                throw ex;
            }
            return matches[0];
        }

        static bool TryLegacyDefaultAction(AutomationElement el)
        {
            try
            {
                AutomationPattern legacy = AutomationPattern.LookupById(10018);
                object pat;
                if (legacy != null && el.TryGetCurrentPattern(legacy, out pat))
                {
                    MethodInfo m = pat.GetType().GetMethod("DoDefaultAction");
                    if (m != null) { m.Invoke(pat, null); return true; }
                }
            }
            catch { }
            return false;
        }

        static bool TryInvokePattern(UiaNode node, string patternName, out string detail)
        {
            detail = null;
            AutomationElement el = node.El;
            object pat = null;
            if (patternName == "invoke")
            {
                if (el.TryGetCurrentPattern(InvokePattern.Pattern, out pat))
                {
                    ((InvokePattern)pat).Invoke();
                    detail = "Invoke";
                    return true;
                }
                throw new CliException("元素不支持 InvokePattern");
            }
            if (patternName == "toggle")
            {
                if (el.TryGetCurrentPattern(TogglePattern.Pattern, out pat))
                {
                    ((TogglePattern)pat).Toggle();
                    detail = "Toggle";
                    return true;
                }
                throw new CliException("元素不支持 TogglePattern");
            }
            if (patternName == "select")
            {
                if (el.TryGetCurrentPattern(SelectionItemPattern.Pattern, out pat))
                {
                    ((SelectionItemPattern)pat).Select();
                    detail = "SelectionItem.Select";
                    return true;
                }
                throw new CliException("元素不支持 SelectionItemPattern");
            }
            if (patternName == "expand")
            {
                if (el.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out pat))
                {
                    ((ExpandCollapsePattern)pat).Expand();
                    detail = "ExpandCollapse.Expand";
                    return true;
                }
                throw new CliException("元素不支持 ExpandCollapsePattern");
            }
            if (patternName == "collapse")
            {
                if (el.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out pat))
                {
                    ((ExpandCollapsePattern)pat).Collapse();
                    detail = "ExpandCollapse.Collapse";
                    return true;
                }
                throw new CliException("元素不支持 ExpandCollapsePattern");
            }
            throw new CliException("未知 --pattern: " + patternName);
        }

        static object CmdUia(string sub, CliArgs a)
        {
            if (sub == "tree" || sub == "dump")
            {
                UiaResult res = CollectUiaNodes(a);
                var els = new List<object>();
                foreach (UiaNode n in res.Nodes) els.Add(n.Info);
                Dictionary<string, object> rootInfo = null;
                if (res.RootHwnd != IntPtr.Zero && Native.IsWindow(res.RootHwnd)) rootInfo = WindowInfoDict(res.RootHwnd);
                var outD = D(
                    "ok", true,
                    "root", rootInfo,
                    "count", els.Count,
                    "truncated", res.Truncated,
                    "elements", els
                );
                if (res.Truncated) outD["hint"] = "结果被截断：可增大 --max-elements/--max-depth，或用 --filter/--interactive-only/--hwnd 缩小范围";
                return outD;
            }
            if (sub == "click" || sub == "invoke" || sub == "toggle" || sub == "select" || sub == "expand" || sub == "collapse")
            {
                UiaResult res = CollectUiaNodes(a);
                UiaNode node = FindUiaNode(res, a);
                bool enabled = true;
                try { enabled = node.El.Current.IsEnabled; } catch { }
                if (!enabled) throw new CliException("元素处于禁用状态（enabled=false），无法操作");
                string pattern = a.Str("pattern", "auto").ToLowerInvariant();
                if (sub != "click" && pattern == "auto") pattern = sub == "invoke" ? "invoke" : sub;

                string used = null;
                string detail = null;
                bool done = false;
                if (pattern != "auto")
                {
                    done = TryInvokePattern(node, pattern, out detail);
                    used = detail;
                }
                else
                {
                    object pat;
                    if (node.El.TryGetCurrentPattern(InvokePattern.Pattern, out pat))
                    {
                        ((InvokePattern)pat).Invoke();
                        used = "Invoke";
                        done = true;
                    }
                    else if (node.El.TryGetCurrentPattern(TogglePattern.Pattern, out pat))
                    {
                        ((TogglePattern)pat).Toggle();
                        used = "Toggle";
                        done = true;
                    }
                    else if (node.El.TryGetCurrentPattern(SelectionItemPattern.Pattern, out pat))
                    {
                        ((SelectionItemPattern)pat).Select();
                        used = "SelectionItem.Select";
                        done = true;
                    }
                    else if (node.El.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out pat))
                    {
                        var ec = (ExpandCollapsePattern)pat;
                        if (ec.Current.ExpandCollapseState == ExpandCollapseState.Collapsed) ec.Expand();
                        else if (ec.Current.ExpandCollapseState == ExpandCollapseState.Expanded) ec.Collapse();
                        else ec.Expand();
                        used = "ExpandCollapse";
                        done = true;
                    }
                    else if (TryLegacyDefaultAction(node.El))
                    {
                        used = "LegacyIAccessible.DoDefaultAction";
                        done = true;
                    }
                }
                int[] clickedAt = null;
                if (!done && pattern == "auto")
                {
                    EnsureForeground(a);
                    System.Windows.Rect r = node.El.Current.BoundingRectangle;
                    if (r.IsEmpty || r.Width <= 0 || r.Height <= 0) throw new CliException("元素没有可用坐标且不支持任何可执行 Pattern");
                    int cx = (int)Math.Round(r.X + r.Width / 2);
                    int cy = (int)Math.Round(r.Y + r.Height / 2);
                    ValidatePointInScreen(cx, cy);
                    ClickAt(cx, cy, "left", 1, 90, null, false, 130);
                    used = "mouse_click_center";
                    clickedAt = new int[] { cx, cy };
                }
                Thread.Sleep(120);
                var outD = D(
                    "ok", true,
                    "action", "click",
                    "via", used,
                    "element", node.Info
                );
                if (clickedAt != null) outD["clicked_at"] = clickedAt;
                return outD;
            }
            if (sub == "set" || sub == "set-value")
            {
                string text = ReadTextOption(a, "text");
                if (text == null) throw new CliException("uia set 需要 --text \"...\" 或 --text-file <文件>");
                UiaResult res = CollectUiaNodes(a);
                UiaNode node = FindUiaNode(res, a);
                object pat;
                if (!node.El.TryGetCurrentPattern(ValuePattern.Pattern, out pat))
                    throw new CliException("元素不支持 ValuePattern；可改用 uia click 聚焦后 key press ctrl+a + key type");
                var vp = (ValuePattern)pat;
                if (vp.Current.IsReadOnly) throw new CliException("元素为只读（IsReadOnly=true），无法设置值");
                string before = "";
                try { before = vp.Current.Value ?? ""; } catch { }
                vp.SetValue(text);
                Thread.Sleep(100);
                string after = "";
                try { after = vp.Current.Value ?? ""; } catch { }
                return D("ok", true, "action", "set", "previous", before, "value", after, "matched", after == text, "element", node.Info);
            }
            if (sub == "focus")
            {
                UiaResult res = CollectUiaNodes(a);
                UiaNode node = FindUiaNode(res, a);
                node.El.SetFocus();
                Thread.Sleep(120);
                bool focused = false;
                try { focused = node.El.Current.HasKeyboardFocus; } catch { }
                node.Info["focused"] = focused;
                return D("ok", true, "action", "focus", "focused", focused, "element", node.Info);
            }
            if (sub == "text")
            {
                IntPtr rootHwnd;
                AutomationElement root = ResolveUiaRoot(a, out rootHwnd);
                string text = null;
                string via = null;
                try
                {
                    AutomationElement found = null;
                    try
                    {
                        var cond = new AndCondition(
                            new PropertyCondition(AutomationElement.IsTextPatternAvailableProperty, true),
                            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document));
                        found = root.FindFirst(TreeScope.Descendants, cond);
                    }
                    catch { }
                    if (found == null)
                    {
                        try
                        {
                            var cond = new PropertyCondition(AutomationElement.IsTextPatternAvailableProperty, true);
                            found = root.FindFirst(TreeScope.Descendants, cond);
                        }
                        catch { }
                    }
                    if (found != null)
                    {
                        object pat;
                        if (found.TryGetCurrentPattern(TextPattern.Pattern, out pat))
                        {
                            text = ((TextPattern)pat).DocumentRange.GetText(-1);
                            via = "TextPattern";
                        }
                    }
                    if (string.IsNullOrEmpty(text))
                    {
                        AutomationElement fe = null;
                        try { fe = AutomationElement.FocusedElement; } catch { }
                        if (fe != null)
                        {
                            object pat;
                            if (fe.TryGetCurrentPattern(ValuePattern.Pattern, out pat))
                            {
                                text = ((ValuePattern)pat).Current.Value;
                                via = "FocusedElement.ValuePattern";
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    throw new CliException("读取文本失败: " + ex.Message);
                }
                if (text == null) throw new CliException("未找到可读取的文本内容（TextPattern/ValuePattern 均不可用）");
                bool truncated = false;
                if (text.Length > 30000) { text = text.Substring(0, 30000); truncated = true; }
                var outD = D("ok", true, "via", via, "text", text, "length", text.Length, "truncated", truncated);
                if (rootHwnd != IntPtr.Zero && Native.IsWindow(rootHwnd)) outD["root"] = WindowInfoDict(rootHwnd);
                return outD;
            }
            throw new CliException("未知 uia 子命令: " + sub + "（可用 tree/click/set/focus/text）");
        }

        // ================= OCR =================
        static Dictionary<string, object> RunOcrFile(string imagePath)
        {
            string scriptDir = Environment.GetEnvironmentVariable("DC_SCRIPT_DIR");
            if (string.IsNullOrEmpty(scriptDir)) scriptDir = AppDomain.CurrentDomain.BaseDirectory;
            string ocrScript = Path.Combine(scriptDir, "ocr.ps1");
            if (!File.Exists(ocrScript)) throw new CliException("缺少 OCR 脚本: " + ocrScript);
            string outJson = Path.Combine(TempDir(), "ocr-" + Guid.NewGuid().ToString("N") + ".json");
            var psi = new ProcessStartInfo();
            psi.FileName = "powershell.exe";
            psi.Arguments = string.Format(CultureInfo.InvariantCulture,
                "-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"{0}\" -ImagePath \"{1}\" -OutPath \"{2}\"",
                ocrScript, imagePath, outJson);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            Process p = Process.Start(psi);
            string stderr = p.StandardError.ReadToEnd();
            string stdout = p.StandardOutput.ReadToEnd();
            if (!p.WaitForExit(45000))
            {
                try { p.Kill(); } catch { }
                throw new CliException("OCR 超时（45 秒）");
            }
            if (!File.Exists(outJson))
                throw new CliException("OCR 未产生结果: " + (stderr.Length > 0 ? stderr.Trim() : stdout.Trim()));
            string json = File.ReadAllText(outJson, Encoding.UTF8);
            try { File.Delete(outJson); } catch { }
            var ser = new JavaScriptSerializer();
            ser.MaxJsonLength = int.MaxValue;
            var obj = ser.DeserializeObject(json) as Dictionary<string, object>;
            if (obj == null) throw new CliException("OCR 结果解析失败");
            object okv;
            if (!obj.TryGetValue("ok", out okv) || !(okv is bool) || !(bool)okv)
            {
                string em = obj.ContainsKey("error") ? Convert.ToString(obj["error"]) : "未知错误";
                throw new CliException("OCR 失败: " + em);
            }
            return obj;
        }

        static void OffsetOcrResult(Dictionary<string, object> ocr, int offX, int offY)
        {
            if (offX == 0 && offY == 0) return;
            object linesObj;
            if (!ocr.TryGetValue("lines", out linesObj)) return;
            object[] lines = linesObj as object[];
            if (lines == null) return;
            foreach (object lo in lines)
            {
                var line = lo as Dictionary<string, object>;
                if (line == null) continue;
                ShiftRectDict(line, offX, offY);
                object wordsObj;
                if (line.TryGetValue("words", out wordsObj))
                {
                    object[] words = wordsObj as object[];
                    if (words != null)
                    {
                        foreach (object wo in words)
                        {
                            var w = wo as Dictionary<string, object>;
                            if (w != null) ShiftRectDict(w, offX, offY);
                        }
                    }
                }
            }
        }

        static void ShiftRectDict(Dictionary<string, object> d, int offX, int offY)
        {
            double x = d.ContainsKey("x") ? Convert.ToDouble(d["x"], CultureInfo.InvariantCulture) : 0;
            double y = d.ContainsKey("y") ? Convert.ToDouble(d["y"], CultureInfo.InvariantCulture) : 0;
            double w = d.ContainsKey("width") ? Convert.ToDouble(d["width"], CultureInfo.InvariantCulture) : 0;
            double h = d.ContainsKey("height") ? Convert.ToDouble(d["height"], CultureInfo.InvariantCulture) : 0;
            double nx = x + offX, ny = y + offY;
            d["x"] = nx;
            d["y"] = ny;
            d["cx"] = nx + w / 2.0;
            d["cy"] = ny + h / 2.0;
        }

        static void ScaleRectDict(Dictionary<string, object> d, double factor)
        {
            double x = d.ContainsKey("x") ? Convert.ToDouble(d["x"], CultureInfo.InvariantCulture) : 0;
            double y = d.ContainsKey("y") ? Convert.ToDouble(d["y"], CultureInfo.InvariantCulture) : 0;
            double w = d.ContainsKey("width") ? Convert.ToDouble(d["width"], CultureInfo.InvariantCulture) : 0;
            double h = d.ContainsKey("height") ? Convert.ToDouble(d["height"], CultureInfo.InvariantCulture) : 0;
            double nx = x / factor, ny = y / factor, nw = w / factor, nh = h / factor;
            d["x"] = nx;
            d["y"] = ny;
            d["width"] = nw;
            d["height"] = nh;
            d["cx"] = nx + nw / 2.0;
            d["cy"] = ny + nh / 2.0;
        }

        static void ScaleOcrList(Dictionary<string, object> ocr, double factor)
        {
            if (Math.Abs(factor - 1.0) < 0.0001) return;
            object linesObj;
            if (!ocr.TryGetValue("lines", out linesObj)) return;
            object[] lines = linesObj as object[];
            if (lines == null) return;
            foreach (object lo in lines)
            {
                var line = lo as Dictionary<string, object>;
                if (line == null) continue;
                ScaleRectDict(line, factor);
                object wordsObj;
                if (line.TryGetValue("words", out wordsObj))
                {
                    object[] words = wordsObj as object[];
                    if (words != null)
                    {
                        foreach (object wo in words)
                        {
                            var w = wo as Dictionary<string, object>;
                            if (w != null) ScaleRectDict(w, factor);
                        }
                    }
                }
            }
        }

        static Bitmap ResizeBitmap(Bitmap src, int nw, int nh)
        {
            var dst = new Bitmap(nw, nh, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(dst))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.SmoothingMode = SmoothingMode.HighQuality;
                using (var ia = new ImageAttributes())
                {
                    ia.SetWrapMode(WrapMode.TileFlipXY);
                    g.DrawImage(src, new Rectangle(0, 0, nw, nh), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, ia);
                }
            }
            return dst;
        }

        static object CmdOcr(CliArgs a)
        {
            string imagePath = a.Str("image", null);
            bool tempImage = false;
            if (imagePath == null)
            {
                Rectangle vs = SystemInformation.VirtualScreen;
                using (Bitmap bmp = CaptureScreenRegion(vs))
                {
                    imagePath = Path.Combine(ShotDir(), "ocr-src-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".png");
                    bmp.Save(imagePath, ImageFormat.Png);
                    tempImage = true;
                }
            }
            else
            {
                if (!File.Exists(imagePath)) throw new CliException("图片不存在: " + imagePath);
                imagePath = Path.GetFullPath(imagePath);
            }

            double upscale = a.DblOpt("upscale") ?? 1.0;
            if (upscale < 0.5 || upscale > 3.0) throw new CliException("--upscale 范围 0.5 ~ 3.0");

            int offX = 0, offY = 0;
            int cropW = 0, cropH = 0;
            string regionArg = a.Str("region", null);
            string ocrJsonPath = null;
            try
            {
                using (var src = new Bitmap(imagePath))
                {
                    Rectangle rr = new Rectangle(0, 0, src.Width, src.Height);
                    if (regionArg != null)
                    {
                        Rectangle region = ParseRect(regionArg);
                        rr = Rectangle.Intersect(rr, region);
                        if (rr.Width <= 0 || rr.Height <= 0) throw new CliException("OCR 区域不在图片范围内");
                        offX = rr.X;
                        offY = rr.Y;
                    }
                    cropW = rr.Width;
                    cropH = rr.Height;
                    using (var crop = new Bitmap(rr.Width, rr.Height, PixelFormat.Format24bppRgb))
                    {
                        using (Graphics g = Graphics.FromImage(crop))
                            g.DrawImage(src, new Rectangle(0, 0, rr.Width, rr.Height), rr, GraphicsUnit.Pixel);
                        Bitmap final = crop;
                        Bitmap resized = null;
                        if (Math.Abs(upscale - 1.0) > 0.001)
                        {
                            int nw = Math.Max(1, (int)Math.Round(rr.Width * upscale));
                            int nh = Math.Max(1, (int)Math.Round(rr.Height * upscale));
                            resized = ResizeBitmap(crop, nw, nh);
                            final = resized;
                        }
                        try
                        {
                            ocrJsonPath = Path.Combine(TempDir(), "ocr-input-" + Guid.NewGuid().ToString("N") + ".png");
                            final.Save(ocrJsonPath, ImageFormat.Png);
                        }
                        finally
                        {
                            if (resized != null) resized.Dispose();
                        }
                    }
                }

                Dictionary<string, object> ocr = RunOcrFile(ocrJsonPath);
                ScaleOcrList(ocr, upscale);
                OffsetOcrResult(ocr, offX, offY);
                ocr["width"] = cropW;
                ocr["height"] = cropH;
                ocr["image"] = imagePath;
                ocr["temp_image"] = tempImage;
                ocr["upscale"] = upscale;
                if (regionArg != null) ocr["region_offset"] = new int[] { offX, offY };
                return ocr;
            }
            finally
            {
                if (ocrJsonPath != null) { try { File.Delete(ocrJsonPath); } catch { } }
            }
        }

        // ================= wait =================
        static object CmdWait(CliArgs a)
        {
            if (a.Has("ms"))
            {
                int ms = a.IntReq("ms");
                if (ms < 0) throw new CliException("--ms 不能为负");
                if (ms > 600000) ms = 600000;
                Thread.Sleep(ms);
                return D("ok", true, "waited_ms", ms);
            }
            if (a.Has("window") || a.Has("title") || a.Has("process"))
            {
                string title = a.Str("window", a.Str("title", ""));
                string process = a.Str("process", null);
                int timeout = a.IntOpt("timeout", 10000);
                if (timeout < 0) timeout = 0;
                int interval = a.IntOpt("interval", 150);
                Stopwatch sw = Stopwatch.StartNew();
                while (true)
                {
                    var entries = EnumerateWindowEntries();
                    foreach (WinEntry e in entries)
                    {
                        if (!IsNormalWindow(e)) continue;
                        if (title.Length > 0 && e.Title.IndexOf(title, StringComparison.OrdinalIgnoreCase) < 0) continue;
                        if (process != null)
                        {
                            string p = process.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? process.Substring(0, process.Length - 4) : process;
                            if (!string.Equals(e.Process, p, StringComparison.OrdinalIgnoreCase)) continue;
                        }
                        return D("ok", true, "found", true, "elapsed_ms", (int)sw.ElapsedMilliseconds, "window", WindowInfoDict(e.Hwnd));
                    }
                    if (sw.ElapsedMilliseconds >= timeout)
                        throw new CliException("等待窗口超时（" + timeout + "ms）: " + title, "TIMEOUT");
                    Thread.Sleep(interval);
                }
            }
            if (a.Has("pixel"))
            {
                Point pt = ParsePoint(a.Str("pixel", ""));
                string colorStr = a.Str("color", null);
                if (colorStr == null) throw new CliException("wait --pixel 需要 --color RRGGBB");
                Color target = ParseColor(colorStr);
                int tolerance = a.IntOpt("tolerance", 12);
                int timeout = a.IntOpt("timeout", 5000);
                int interval = a.IntOpt("interval", 150);
                Stopwatch sw = Stopwatch.StartNew();
                Color last = Color.Empty;
                while (true)
                {
                    last = GetPixelColor(pt.X, pt.Y);
                    int dr = Math.Abs(last.R - target.R), dg = Math.Abs(last.G - target.G), db = Math.Abs(last.B - target.B);
                    if (dr <= tolerance && dg <= tolerance && db <= tolerance)
                        return D("ok", true, "matched", true, "elapsed_ms", (int)sw.ElapsedMilliseconds, "color", HexColor(last), "target", HexColor(target));
                    if (sw.ElapsedMilliseconds >= timeout)
                    {
                        var ex = new CliException("等待像素颜色超时（" + timeout + "ms）：目标 " + HexColor(target) + "，实际 " + HexColor(last), "TIMEOUT");
                        ex.Data["last_color"] = HexColor(last);
                        throw ex;
                    }
                    Thread.Sleep(interval);
                }
            }
            throw new CliException("wait 需要 --ms <毫秒>、--window <标题包含> 或 --pixel x,y --color RRGGBB");
        }

        // ================= app =================
        static string ShortcutProperty(Type shellType, object shell, string lnkPath, string prop)
        {
            try
            {
                object sc = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                object val = sc.GetType().InvokeMember(prop, BindingFlags.GetProperty, null, sc, null);
                return val != null ? Convert.ToString(val) : "";
            }
            catch { return ""; }
        }

        static string ResolveFromPath(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (name.IndexOf('\\') >= 0 || name.IndexOf('/') >= 0) return File.Exists(name) ? name : null;
            string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
            string[] dirs = pathEnv.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            string[] exts = new string[] { "", ".exe", ".cmd", ".bat", ".com" };
            foreach (string d in dirs)
            {
                string dir = d.Trim().Trim('"');
                if (dir.Length == 0) continue;
                foreach (string ext in exts)
                {
                    try
                    {
                        string candidate = Path.Combine(dir, name + ext);
                        if (File.Exists(candidate)) return candidate;
                    }
                    catch { }
                }
            }
            return null;
        }

        static List<Dictionary<string, object>> ScanStartMenuApps()
        {
            var dirs = new List<string>();
            string common = Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu);
            string user = Environment.GetFolderPath(Environment.SpecialFolder.StartMenu);
            if (!string.IsNullOrEmpty(common)) dirs.Add(Path.Combine(common, "Programs"));
            if (!string.IsNullOrEmpty(user)) dirs.Add(Path.Combine(user, "Programs"));

            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            object shell = shellType != null ? Activator.CreateInstance(shellType) : null;

            var result = new List<Dictionary<string, object>>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string dir in dirs)
            {
                if (!Directory.Exists(dir)) continue;
                string[] files;
                try { files = Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories); }
                catch { continue; }
                foreach (string f in files)
                {
                    string ext = Path.GetExtension(f).ToLowerInvariant();
                    if (ext != ".lnk" && ext != ".url" && ext != ".appref-ms") continue;
                    string name = Path.GetFileNameWithoutExtension(f);
                    string key = name + "|" + f;
                    if (seen.Contains(key)) continue;
                    seen.Add(key);
                    string target = "";
                    string args = "";
                    if (ext == ".lnk" && shellType != null && shell != null)
                    {
                        target = ShortcutProperty(shellType, shell, f, "TargetPath");
                        args = ShortcutProperty(shellType, shell, f, "Arguments");
                    }
                    string lower = (name + " " + target).ToLowerInvariant();
                    if (lower.Contains("uninstall") || lower.Contains("卸载") || lower.Contains("readme") || lower.Contains("帮助"))
                        continue;
                    result.Add(D("name", name, "target", target, "args", args, "shortcut", f, "ext", ext.TrimStart('.')));
                    if (result.Count >= 600) break;
                }
                if (result.Count >= 600) break;
            }
            result.Sort(delegate(Dictionary<string, object> x, Dictionary<string, object> y)
            {
                return string.Compare(Convert.ToString(x["name"]), Convert.ToString(y["name"]), StringComparison.OrdinalIgnoreCase);
            });
            return result;
        }

        static object CmdApp(string sub, CliArgs a)
        {
            if (sub == "list")
            {
                string filter = a.Str("filter", null);
                var all = ScanStartMenuApps();
                var list = new List<object>();
                foreach (var app in all)
                {
                    if (filter != null)
                    {
                        string hay = (Convert.ToString(app["name"]) + " " + Convert.ToString(app["target"])).ToLowerInvariant();
                        if (!hay.Contains(filter.ToLowerInvariant())) continue;
                    }
                    list.Add(app);
                }
                return D("ok", true, "count", list.Count, "apps", list);
            }
            if (sub == "launch" || sub == "start")
            {
                string path = a.Str("path", null);
                string shell = a.Str("shell", null);
                string name = a.Str("name", null);
                string args = a.Str("args", null);
                string cwd = a.Str("cwd", null);
                string fileName = null;
                string launchedName = null;

                if (shell != null)
                {
                    fileName = shell;
                }
                else if (path != null)
                {
                    if (!File.Exists(path) && !Directory.Exists(path) && !path.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                        throw new CliException("路径不存在: " + path);
                    fileName = path;
                    if (cwd == null && File.Exists(path)) cwd = Path.GetDirectoryName(Path.GetFullPath(path));
                }
                else if (name != null)
                {
                    var all = ScanStartMenuApps();
                    var exact = all.Where(x => string.Equals(Convert.ToString(x["name"]), name, StringComparison.OrdinalIgnoreCase)).ToList();
                    if (exact.Count == 1)
                    {
                        fileName = Convert.ToString(exact[0]["shortcut"]);
                        launchedName = Convert.ToString(exact[0]["name"]);
                        if (args == null) args = Convert.ToString(exact[0]["args"]);
                    }
                    else
                    {
                        var part = all.Where(x => Convert.ToString(x["name"]).IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
                        if (part.Count == 1)
                        {
                            fileName = Convert.ToString(part[0]["shortcut"]);
                            launchedName = Convert.ToString(part[0]["name"]);
                            if (args == null) args = Convert.ToString(part[0]["args"]);
                        }
                        else if (part.Count == 0)
                        {
                            string fromPath = ResolveFromPath(name);
                            if (fromPath != null)
                            {
                                fileName = fromPath;
                                launchedName = name;
                            }
                            else
                            {
                                throw new CliException("开始菜单和 PATH 中均未找到应用: " + name + "（可先用 app list --filter 查询，或改用 --path 指定完整路径）");
                            }
                        }
                        else
                        {
                            var cands = new List<object>();
                            foreach (var c in part.Take(10)) cands.Add(D("name", c["name"], "target", c["target"], "shortcut", c["shortcut"]));
                            var ex = new CliException("匹配到多个应用，请用更精确名称或 --path 指定", "AMBIGUOUS_APP");
                            ex.Data["candidates"] = cands;
                            throw ex;
                        }
                    }
                }
                else
                {
                    throw new CliException("app launch 需要 --name <开始菜单应用名>、--path <路径> 或 --shell <URI>");
                }

                var psi = new ProcessStartInfo();
                psi.FileName = fileName;
                if (!string.IsNullOrEmpty(args)) psi.Arguments = args;
                if (!string.IsNullOrEmpty(cwd) && Directory.Exists(cwd)) psi.WorkingDirectory = cwd;
                psi.UseShellExecute = true;
                Process p = Process.Start(psi);
                Thread.Sleep(120);
                var res = D("ok", true, "launched", true, "target", fileName, "args", args ?? "", "name", launchedName);
                if (p != null)
                {
                    try { res["pid"] = p.Id; } catch { }
                }
                return res;
            }
            throw new CliException("未知 app 子命令: " + sub + "（可用 list/launch）");
        }

        // ================= process =================
        static object CmdProcess(string sub, CliArgs a)
        {
            if (sub == "list" || sub == "")
            {
                string filter = a.Str("filter", null);
                bool all = a.Flag("all-processes") || a.Flag("all");
                var list = new List<object>();
                Process[] procs;
                try { procs = Process.GetProcesses(); }
                catch (Exception ex) { throw new CliException("枚举进程失败: " + ex.Message); }
                Array.Sort(procs, delegate(Process x, Process y) { return string.Compare(x.ProcessName, y.ProcessName, StringComparison.OrdinalIgnoreCase); });
                foreach (Process p in procs)
                {
                    try
                    {
                        string title = "";
                        try { title = p.MainWindowTitle ?? ""; } catch { }
                        if (!all && string.IsNullOrEmpty(title)) continue;
                        string name = p.ProcessName;
                        if (filter != null)
                        {
                            string hay = (name + " " + title).ToLowerInvariant();
                            if (!hay.Contains(filter.ToLowerInvariant())) continue;
                        }
                        long ws = 0;
                        try { ws = p.WorkingSet64; } catch { }
                        list.Add(D("pid", p.Id, "name", name, "title", title, "memory_mb", (int)(ws / (1024 * 1024))));
                    }
                    catch { }
                    finally { try { p.Dispose(); } catch { } }
                    if (list.Count >= 200) break;
                }
                return D("ok", true, "count", list.Count, "processes", list);
            }
            throw new CliException("未知 process 子命令: " + sub + "（可用 list）");
        }

        // ================= batch =================
        static object CmdBatch(CliArgs a)
        {
            string json = a.Str("json", null);
            if (json == null && a.Has("file"))
            {
                string f = a.Str("file", "");
                if (!File.Exists(f)) throw new CliException("批处理文件不存在: " + f);
                json = File.ReadAllText(f, Encoding.UTF8);
            }
            if (json == null) throw new CliException("batch 需要 --json \"[[...],[...]]\" 或 --file actions.json");
            var ser = new JavaScriptSerializer();
            ser.MaxJsonLength = int.MaxValue;
            object parsed = ser.DeserializeObject(json);
            object[] steps = parsed as object[];
            if (steps == null) throw new CliException("batch JSON 必须是数组，每个元素是命令参数数组，例如: [[\"wait\",\"--ms\",\"100\"],[\"mouse\",\"click\",\"--x\",\"100\",\"--y\",\"200\"]]");
            bool cont = a.Flag("continue-on-error");
            var results = new List<object>();
            for (int i = 0; i < steps.Length; i++)
            {
                object[] arr = steps[i] as object[];
                string[] cmdArgs = null;
                if (arr != null)
                {
                    cmdArgs = new string[arr.Length];
                    for (int j = 0; j < arr.Length; j++)
                        cmdArgs[j] = Convert.ToString(arr[j], CultureInfo.InvariantCulture);
                }
                else
                {
                    string single = steps[i] as string;
                    if (single != null) cmdArgs = new string[] { single };
                }
                if (cmdArgs == null || cmdArgs.Length == 0)
                {
                    var bad = D("ok", false, "error", "batch 第 " + i + " 步格式错误");
                    results.Add(bad);
                    if (!cont) return D("ok", false, "error", "batch 第 " + i + " 步格式错误", "failed_index", i, "results", results);
                    continue;
                }
                if (string.Equals(cmdArgs[0], "batch", StringComparison.OrdinalIgnoreCase))
                {
                    var bad = D("ok", false, "error", "batch 不允许嵌套调用 batch");
                    results.Add(bad);
                    if (!cont) return D("ok", false, "error", "batch 不允许嵌套调用 batch", "failed_index", i, "results", results);
                    continue;
                }
                try
                {
                    object r = Execute(cmdArgs);
                    results.Add(r);
                }
                catch (CliException cex)
                {
                    var err = D("ok", false, "error", cex.Message);
                    if (!string.IsNullOrEmpty(cex.Code)) err["code"] = cex.Code;
                    results.Add(err);
                    if (!cont)
                        return D("ok", false, "error", "batch 在第 " + i + " 步失败: " + cex.Message, "failed_index", i, "results", results);
                }
                catch (Exception ex)
                {
                    var err = D("ok", false, "error", ex.Message);
                    results.Add(err);
                    if (!cont)
                        return D("ok", false, "error", "batch 在第 " + i + " 步失败: " + ex.Message, "failed_index", i, "results", results);
                }
            }
            return D("ok", true, "count", results.Count, "results", results);
        }
    }
}
