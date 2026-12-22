using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace TaskbarGuardApp
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            NativeMethods.SetProcessDpiAwarenessContext(new IntPtr(-4));
            TerminateExistingInstances();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var ctx = new GuardApplicationContext()) { Application.Run(ctx); }
        }

        static void TerminateExistingInstances()
        {
            Process current = Process.GetCurrentProcess();
            Process[] procs = Process.GetProcessesByName(current.ProcessName);
            for (int i = 0; i < procs.Length; i++)
            {
                using (Process p = procs[i])
                {
                    if (p.Id == current.Id) continue;
                    try
                    {
                        uint targetPid = (uint)p.Id;
                        NativeMethods.EnumWindows((hwnd, lParam) =>
                        {
                            uint pid;
                            NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
                            if (pid == targetPid) NativeMethods.PostMessage(hwnd, 0x0010, IntPtr.Zero, IntPtr.Zero);
                            return true;
                        }, IntPtr.Zero);
                        if (!p.WaitForExit(1000)) { p.Kill(); p.WaitForExit(1000); }
                    }
                    catch { }
                }
            }
        }
    }

    enum GuardMode { Standard = 0, MoveOnly = 1, ZOrderOnly = 2 }
    enum BypassKeyOption { Control = 0, Shift = 1, Alt = 2, None = 3 }
    enum ThemeColor { Cyan = 0, Amber = 1, Emerald = 2, Rose = 3 }
    static class NativeMethods
    {
        public delegate void WinEventDelegate(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] public struct MONITORINFO { public int cbSize; public RECT rcMonitor; public RECT rcWork; public uint dwFlags; }
        [StructLayout(LayoutKind.Sequential)] public struct WINDOWPLACEMENT { public int length, flags, showCmd; public POINT ptMinPosition, ptMaxPosition; public RECT rcNormalPosition; }
        [StructLayout(LayoutKind.Sequential)] public struct POWERBROADCAST_SETTING { public Guid PowerSetting; public uint DataLength; public byte Data; }

        public static readonly Guid GUID_CONSOLE_DISPLAY_STATE = new Guid("6fe69556-704a-47a0-8f24-c28d936fda47");
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
        [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr hmodWinEventProc, WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);
        [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr hWinEventHook);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] public static extern bool GetWindowPlacement(IntPtr hWnd, ref WINDOWPLACEMENT lpwndpl);
        [DllImport("user32.dll")] public static extern bool SetWindowPlacement(IntPtr hWnd, ref WINDOWPLACEMENT lpwndpl);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);
        [DllImport("user32.dll")] public static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam, uint fuFlags, uint uTimeout, out IntPtr lpdwResult);
        [DllImport("user32.dll")] public static extern IntPtr RegisterPowerSettingNotification(IntPtr hRecipient, ref Guid PowerSettingGuid, int Flags);
        [DllImport("user32.dll")] public static extern bool UnregisterPowerSettingNotification(IntPtr Handle);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr handle);
        [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);
        [DllImport("shell32.dll")] public static extern int SHQueryUserNotificationState(out int pquns);
        [DllImport("psapi.dll")] public static extern bool EmptyWorkingSet(IntPtr hwProc);

        public static void TrimSelf()
        {
            try { GC.Collect(); GC.WaitForPendingFinalizers(); EmptyWorkingSet(Process.GetCurrentProcess().Handle); } catch { }
        }
    }
    sealed class AppConfig
    {
        public bool Enabled = true;
        public GuardMode Mode = GuardMode.Standard;
        public BypassKeyOption BypassKey = BypassKeyOption.Control;
        public ThemeColor Theme = ThemeColor.Cyan;
        public HashSet<string> ExcludedProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly string _cfgPath;

        private static readonly string[] DefaultExclusions = { "ThermalVitalsBar.exe", "ScreenClippingHost.exe", "SnippingTool.exe" };

        public AppConfig()
        {
            _cfgPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TaskbarGuard.cfg");
            Load();
            bool dirty = false;
            for (int i = 0; i < DefaultExclusions.Length; i++)
            {
                if (!ExcludedProcesses.Contains(DefaultExclusions[i])) { ExcludedProcesses.Add(DefaultExclusions[i]); dirty = true; }
            }
            if (dirty) Save();
        }

        public string ConfigFilePath { get { return _cfgPath; } }

        public void Load()
        {
            if (!File.Exists(_cfgPath)) { for (int i = 0; i < DefaultExclusions.Length; i++) ExcludedProcesses.Add(DefaultExclusions[i]); Save(); return; }
            try
            {
                string[] lines = File.ReadAllLines(_cfgPath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim(), v = line.Substring(eq + 1).Trim();
                    if (k == "Enabled") { bool b; if (bool.TryParse(v, out b)) Enabled = b; }
                    else if (k == "Mode") { GuardMode m; if (Enum.TryParse(v, true, out m)) Mode = m; }
                    else if (k == "BypassKey") { BypassKeyOption bk; if (Enum.TryParse(v, true, out bk)) BypassKey = bk; }
                    else if (k == "Theme") { ThemeColor tc; if (Enum.TryParse(v, true, out tc)) Theme = tc; }
                    else if (k == "ExcludedProcesses")
                    {
                        ExcludedProcesses.Clear();
                        foreach (string p in v.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) ExcludedProcesses.Add(p.Trim());
                    }
                }
            }
            catch { }
        }

        public void Save()
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("# TaskbarGuard Configuration");
                sb.AppendLine("Enabled=" + Enabled);
                sb.AppendLine("Mode=" + Mode);
                sb.AppendLine("BypassKey=" + BypassKey);
                sb.AppendLine("Theme=" + Theme);
                sb.AppendLine("ExcludedProcesses=" + string.Join(",", ExcludedProcesses));
                File.WriteAllText(_cfgPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }

        public static void GetThemeColors(ThemeColor theme, out Color edge, out Color baseCol)
        {
            switch (theme)
            {
                case ThemeColor.Amber: edge = Color.FromArgb(255, 215, 100); baseCol = Color.FromArgb(245, 135, 20); break;
                case ThemeColor.Emerald: edge = Color.FromArgb(140, 255, 180); baseCol = Color.FromArgb(16, 210, 110); break;
                case ThemeColor.Rose: edge = Color.FromArgb(255, 155, 210); baseCol = Color.FromArgb(244, 55, 135); break;
                default: edge = Color.FromArgb(150, 245, 255); baseCol = Color.FromArgb(14, 185, 245); break;
            }
        }
    }

    sealed class DarkMenuColorTable : ProfessionalColorTable
    {
        public override Color MenuBorder { get { return Color.FromArgb(60, 62, 68); } }
        public override Color MenuItemBorder { get { return Color.FromArgb(60, 62, 68); } }
        public override Color MenuItemSelected { get { return Color.FromArgb(55, 55, 62); } }
        public override Color MenuItemSelectedGradientBegin { get { return Color.FromArgb(55, 55, 62); } }
        public override Color MenuItemSelectedGradientEnd { get { return Color.FromArgb(55, 55, 62); } }
        public override Color ToolStripDropDownBackground { get { return Color.FromArgb(28, 30, 35); } }
        public override Color ImageMarginGradientBegin { get { return Color.FromArgb(28, 30, 35); } }
        public override Color ImageMarginGradientMiddle { get { return Color.FromArgb(28, 30, 35); } }
        public override Color ImageMarginGradientEnd { get { return Color.FromArgb(28, 30, 35); } }
        public override Color SeparatorDark { get { return Color.FromArgb(60, 62, 68); } }
        public override Color SeparatorLight { get { return Color.FromArgb(60, 62, 68); } }
    }

    sealed class AdaptiveMenuRenderer : ToolStripProfessionalRenderer
    {
        private readonly bool _isDark;
        public AdaptiveMenuRenderer(bool isDark) : base(isDark ? (ProfessionalColorTable)new DarkMenuColorTable() : new ProfessionalColorTable()) { _isDark = isDark; RoundedEdges = false; }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { if (_isDark) e.TextColor = e.Item.Enabled ? Color.FromArgb(235, 238, 245) : Color.FromArgb(120, 124, 134); base.OnRenderItemText(e); }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { if (_isDark) e.ArrowColor = Color.FromArgb(235, 238, 245); base.OnRenderArrow(e); }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            if (!_isDark) { base.OnRenderItemCheck(e); return; }
            Rectangle r = e.ImageRectangle;
            using (var pen = new Pen(Color.FromArgb(235, 238, 245), 1.8f))
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.DrawLines(pen, new[] { new Point(r.Left + 3, r.Top + r.Height / 2), new Point(r.Left + r.Width / 2 - 1, r.Bottom - 4), new Point(r.Right - 3, r.Top + 4) });
            }
        }
    }
    sealed class GuardEngine : IDisposable
    {
        private sealed class CorrectionRecord { public NativeMethods.RECT TargetERect; public long Timestamp; public int FailCount; public long CooldownUntil; }

        private readonly AppConfig _cfg;
        private readonly NativeMethods.WinEventDelegate _winEventProc;
        private readonly IntPtr _hHookMoveEnd, _hHookForeground, _hHookLocation, _hHookMinimizeEnd;
        private readonly Timer _debounceTimer;
        private readonly Dictionary<IntPtr, long> _pendingEvents = new Dictionary<IntPtr, long>();
        private readonly Dictionary<IntPtr, CorrectionRecord> _records = new Dictionary<IntPtr, CorrectionRecord>();
        private readonly long _freq = Stopwatch.Frequency;
        private bool _suspended;
        private IntPtr _lastTargetHwnd = IntPtr.Zero;

        private static readonly HashSet<string> IgnoredClasses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd",
            "Windows.UI.Core.CoreWindow", "#32768", "tooltips_class32", "Xaml_WindowedPopupClass", "NotifyIconOverflowWindow",
            "IME", "MSCTFIME UI", "CiceroUIWndFrame"
        };

        public GuardEngine(AppConfig cfg)
        {
            _cfg = cfg;
            _winEventProc = new NativeMethods.WinEventDelegate(OnWinEvent);
            _hHookMoveEnd = NativeMethods.SetWinEventHook(0x000B, 0x000B, IntPtr.Zero, _winEventProc, 0, 0, 0x0002);
            _hHookForeground = NativeMethods.SetWinEventHook(0x0003, 0x0003, IntPtr.Zero, _winEventProc, 0, 0, 0x0002);
            _hHookLocation = NativeMethods.SetWinEventHook(0x800B, 0x800B, IntPtr.Zero, _winEventProc, 0, 0, 0x0002);
            _hHookMinimizeEnd = NativeMethods.SetWinEventHook(0x0017, 0x0017, IntPtr.Zero, _winEventProc, 0, 0, 0x0002);

            _debounceTimer = new Timer { Interval = 15 };
            _debounceTimer.Tick += OnDebounceTick;
        }

        public bool IsSuspended { get { return _suspended; } set { _suspended = value; } }
        public IntPtr LastTargetHwnd { get { return _lastTargetHwnd; } }
        private long MsToTicks(int ms) { return (_freq * ms) / 1000L; }

        private void OnWinEvent(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
        {
            if (!_cfg.Enabled || _suspended || idObject != 0 || idChild != 0 || hwnd == IntPtr.Zero) return;
            int delayMs = (eventType == 0x000B) ? 0 : 60;
            _pendingEvents[hwnd] = Stopwatch.GetTimestamp() + MsToTicks(delayMs);
            if (!_debounceTimer.Enabled) _debounceTimer.Start();
        }

        private void OnDebounceTick(object sender, EventArgs e)
        {
            if (_pendingEvents.Count == 0) { _debounceTimer.Stop(); return; }
            long now = Stopwatch.GetTimestamp();
            List<IntPtr> ready = null;
            foreach (var kv in _pendingEvents) { if (now >= kv.Value) { if (ready == null) ready = new List<IntPtr>(); ready.Add(kv.Key); } }
            if (ready != null) { for (int i = 0; i < ready.Count; i++) { _pendingEvents.Remove(ready[i]); EvaluateWindow(ready[i], false); } }
            if (_pendingEvents.Count == 0) { _debounceTimer.Stop(); NativeMethods.TrimSelf(); }
        }
        public void PurgeDeadRecords()
        {
            if (_records.Count == 0) return;
            List<IntPtr> dead = null;
            foreach (var kv in _records) { if (!NativeMethods.IsWindow(kv.Key)) { if (dead == null) dead = new List<IntPtr>(); dead.Add(kv.Key); } }
            if (dead != null) { for (int i = 0; i < dead.Count; i++) _records.Remove(dead[i]); }
        }

        public void EvaluateAllVisibleWindows(bool forceManual)
        {
            if (!_cfg.Enabled && !forceManual) return;
            PurgeDeadRecords();
            NativeMethods.EnumWindows((hwnd, lParam) => { EvaluateWindow(hwnd, forceManual); return true; }, IntPtr.Zero);
            EnsureTaskbarZOrderAllMonitors();
            NativeMethods.TrimSelf();
        }

        private static bool IsClickThroughOverlay(int exStyle) { return (exStyle & 0x00080000) != 0 && (exStyle & 0x00000020) != 0; }

        public void EvaluateWindow(IntPtr hwnd, bool forceManual)
        {
            if ((!_cfg.Enabled && !forceManual) || (_suspended && !forceManual)) return;
            if (!forceManual && IsBypassKeyPressed()) return;
            if (!NativeMethods.IsWindow(hwnd) || !NativeMethods.IsWindowVisible(hwnd) || NativeMethods.IsIconic(hwnd)) return;

            int cloaked;
            if (NativeMethods.DwmGetWindowAttribute(hwnd, 14, out cloaked, 4) == 0 && cloaked != 0) return;

            int style = NativeMethods.GetWindowLong(hwnd, -16);
            int exStyle = NativeMethods.GetWindowLong(hwnd, -20);
            if ((style & 0x40000000) != 0 || IsClickThroughOverlay(exStyle)) return;
            if ((exStyle & 0x00000080) != 0 && (style & 0x00C00000) == 0) return;

            var sbClass = new StringBuilder(128);
            NativeMethods.GetClassName(hwnd, sbClass, sbClass.Capacity);
            if (IgnoredClasses.Contains(sbClass.ToString())) return;

            string procName = GetProcessNameSafe(hwnd);
            if (!string.IsNullOrEmpty(procName) && _cfg.ExcludedProcesses.Contains(procName)) return;

            IntPtr pingResult;
            if (NativeMethods.SendMessageTimeout(hwnd, 0x0000, IntPtr.Zero, IntPtr.Zero, 0x0003, 50, out pingResult) == IntPtr.Zero) return;

            NativeMethods.RECT wRect, eRect;
            if (!NativeMethods.GetWindowRect(hwnd, out wRect)) return;
            if (NativeMethods.DwmGetWindowAttribute(hwnd, 9, out eRect, Marshal.SizeOf(typeof(NativeMethods.RECT))) != 0) eRect = wRect;
            if (eRect.Right <= eRect.Left || eRect.Bottom <= eRect.Top) return;

            IntPtr hMon = NativeMethods.MonitorFromWindow(hwnd, 2);
            var mi = new NativeMethods.MONITORINFO { cbSize = Marshal.SizeOf(typeof(NativeMethods.MONITORINFO)) };
            if (!NativeMethods.GetMonitorInfo(hMon, ref mi)) return;

            if (IsFullscreenOrScreenOverlay(hwnd, eRect, mi.rcMonitor, style, exStyle)) return;

            _lastTargetHwnd = hwnd;
            long now = Stopwatch.GetTimestamp();
            CorrectionRecord rec;
            if (_records.TryGetValue(hwnd, out rec) && !forceManual)
            {
                if (now < rec.CooldownUntil) return;
                if ((now - rec.Timestamp) < MsToTicks(1500) && RectEquals(eRect, rec.TargetERect))
                {
                    if (_cfg.Mode != GuardMode.MoveOnly) EnsureTaskbarZOrderForMonitor(hMon);
                    return;
                }
                if ((now - rec.Timestamp) < MsToTicks(150)) return;
            }

            bool isZoomed = NativeMethods.IsZoomed(hwnd);
            int intrusion = GetTaskbarIntrusion(eRect, mi.rcMonitor, mi.rcWork);
            if (isZoomed && (intrusion <= 3 || _cfg.Mode == GuardMode.ZOrderOnly)) { EnsureTaskbarZOrderForMonitor(hMon); return; }

            if (_cfg.Mode != GuardMode.ZOrderOnly && intrusion > 0)
                ApplyBoundaryClamp(hwnd, wRect, eRect, mi.rcMonitor, mi.rcWork, isZoomed, now);

            EnsureTaskbarZOrderForMonitor(hMon);
        }
        private static bool IsFullscreenOrScreenOverlay(IntPtr hwnd, NativeMethods.RECT eRect, NativeMethods.RECT rcMon, int style, int exStyle)
        {
            bool coversMonitor = eRect.Left <= rcMon.Left + 1 && eRect.Top <= rcMon.Top + 1 &&
                                 eRect.Right >= rcMon.Right - 1 && eRect.Bottom >= rcMon.Bottom - 1;
            if (!coversMonitor) return false;

            // 枠なし（タイトルバー・リサイズ枠なし）で画面全体を覆うウィンドウは、ゲーム・全画面動画・スクショツールのオーバーレイとみなす
            bool noFrame = (style & 0x00C00000) == 0 && (style & 0x00040000) == 0;
            if (noFrame) return true;

            int quns;
            if (NativeMethods.SHQueryUserNotificationState(out quns) == 0 && (quns == 2 || quns == 3)) return true;

            return (NativeMethods.GetForegroundWindow() == hwnd) && (NativeMethods.GetWindow(hwnd, 4) == IntPtr.Zero);
        }

        private int GetTaskbarIntrusion(NativeMethods.RECT eRect, NativeMethods.RECT rcMon, NativeMethods.RECT rcWork)
        {
            int maxInt = 0;
            if (rcWork.Bottom < rcMon.Bottom && eRect.Bottom > rcWork.Bottom) maxInt = Math.Max(maxInt, eRect.Bottom - rcWork.Bottom);
            if (rcWork.Top > rcMon.Top && eRect.Top < rcWork.Top) maxInt = Math.Max(maxInt, rcWork.Top - eRect.Top);
            if (rcWork.Left > rcMon.Left && eRect.Left < rcWork.Left) maxInt = Math.Max(maxInt, rcWork.Left - eRect.Left);
            if (rcWork.Right < rcMon.Right && eRect.Right > rcWork.Right) maxInt = Math.Max(maxInt, eRect.Right - rcWork.Right);
            return maxInt;
        }

        private void ApplyBoundaryClamp(IntPtr hwnd, NativeMethods.RECT wRect, NativeMethods.RECT eRect, NativeMethods.RECT rcMon, NativeMethods.RECT rcWork, bool isZoomed, long now)
        {
            int mLeft = eRect.Left - wRect.Left, mTop = eRect.Top - wRect.Top, mRight = wRect.Right - eRect.Right, mBottom = wRect.Bottom - eRect.Bottom;
            int eW = eRect.Right - eRect.Left, eH = eRect.Bottom - eRect.Top;
            NativeMethods.RECT tE = eRect;
            bool allowResize = (_cfg.Mode == GuardMode.Standard);

            if (rcWork.Bottom < rcMon.Bottom && tE.Bottom > rcWork.Bottom) { int over = tE.Bottom - rcWork.Bottom; tE.Top -= over; tE.Bottom -= over; if (tE.Top < rcWork.Top) { tE.Top = rcWork.Top; tE.Bottom = allowResize ? rcWork.Bottom : (tE.Top + eH); } }
            if (rcWork.Top > rcMon.Top && tE.Top < rcWork.Top) { int over = rcWork.Top - tE.Top; tE.Top += over; tE.Bottom += over; if (tE.Bottom > rcWork.Bottom) { tE.Bottom = rcWork.Bottom; tE.Top = allowResize ? rcWork.Top : (tE.Bottom - eH); } }
            if (rcWork.Right < rcMon.Right && tE.Right > rcWork.Right) { int over = tE.Right - rcWork.Right; tE.Left -= over; tE.Right -= over; if (tE.Left < rcWork.Left) { tE.Left = rcWork.Left; tE.Right = allowResize ? rcWork.Right : (tE.Left + eW); } }
            if (rcWork.Left > rcMon.Left && tE.Left < rcWork.Left) { int over = rcWork.Left - tE.Left; tE.Left += over; tE.Right += over; if (tE.Right > rcWork.Right) { tE.Right = rcWork.Right; tE.Left = allowResize ? rcWork.Left : (tE.Right - eW); } }

            if (RectEquals(eRect, tE)) return;
            int targetWLeft = tE.Left - mLeft, targetWTop = tE.Top - mTop, targetWWidth = (tE.Right + mRight) - targetWLeft, targetWHeight = (tE.Bottom + mBottom) - targetWTop;

            if (isZoomed)
            {
                var wp = new NativeMethods.WINDOWPLACEMENT { length = Marshal.SizeOf(typeof(NativeMethods.WINDOWPLACEMENT)) };
                if (NativeMethods.GetWindowPlacement(hwnd, ref wp))
                {
                    wp.rcNormalPosition.Left = targetWLeft; wp.rcNormalPosition.Top = targetWTop;
                    wp.rcNormalPosition.Right = targetWLeft + targetWWidth; wp.rcNormalPosition.Bottom = targetWTop + targetWHeight;
                    NativeMethods.SetWindowPlacement(hwnd, ref wp);
                }
                NativeMethods.ShowWindow(hwnd, 9);
            }

            NativeMethods.SetWindowPos(hwnd, IntPtr.Zero, targetWLeft, targetWTop, targetWWidth, targetWHeight, 0x0004 | 0x0010);

            NativeMethods.RECT afterE;
            if (NativeMethods.DwmGetWindowAttribute(hwnd, 9, out afterE, Marshal.SizeOf(typeof(NativeMethods.RECT))) == 0)
            {
                if (GetTaskbarIntrusion(afterE, rcMon, rcWork) > 0 && rcWork.Bottom < rcMon.Bottom && afterE.Bottom > rcWork.Bottom)
                {
                    int shiftUp = afterE.Bottom - rcWork.Bottom;
                    NativeMethods.RECT afterW;
                    if (NativeMethods.GetWindowRect(hwnd, out afterW))
                    {
                        NativeMethods.SetWindowPos(hwnd, IntPtr.Zero, afterW.Left, afterW.Top - shiftUp, afterW.Right - afterW.Left, afterW.Bottom - afterW.Top, 0x0004 | 0x0010);
                        NativeMethods.DwmGetWindowAttribute(hwnd, 9, out afterE, Marshal.SizeOf(typeof(NativeMethods.RECT)));
                    }
                }
                tE = afterE;
            }

            CorrectionRecord rec;
            if (!_records.TryGetValue(hwnd, out rec)) { rec = new CorrectionRecord(); _records[hwnd] = rec; }
            if ((now - rec.Timestamp) < MsToTicks(2000)) rec.FailCount++; else rec.FailCount = 1;
            rec.TargetERect = tE; rec.Timestamp = now;
            if (rec.FailCount >= 3) { rec.CooldownUntil = now + MsToTicks(10000); rec.FailCount = 0; }
        }
        public void EnsureTaskbarZOrderAllMonitors()
        {
            IntPtr hPrimary = NativeMethods.FindWindow("Shell_TrayWnd", null);
            if (hPrimary != IntPtr.Zero) CheckAndPromoteTaskbar(hPrimary);
            NativeMethods.EnumWindows((hwnd, lParam) =>
            {
                var sb = new StringBuilder(64);
                NativeMethods.GetClassName(hwnd, sb, sb.Capacity);
                if (sb.ToString() == "Shell_SecondaryTrayWnd") CheckAndPromoteTaskbar(hwnd);
                return true;
            }, IntPtr.Zero);
        }

        private void EnsureTaskbarZOrderForMonitor(IntPtr hMon)
        {
            IntPtr hPrimary = NativeMethods.FindWindow("Shell_TrayWnd", null);
            if (hPrimary != IntPtr.Zero && NativeMethods.MonitorFromWindow(hPrimary, 2) == hMon) { CheckAndPromoteTaskbar(hPrimary); return; }
            NativeMethods.EnumWindows((hwnd, lParam) =>
            {
                var sb = new StringBuilder(64);
                NativeMethods.GetClassName(hwnd, sb, sb.Capacity);
                if (sb.ToString() == "Shell_SecondaryTrayWnd" && NativeMethods.MonitorFromWindow(hwnd, 2) == hMon) { CheckAndPromoteTaskbar(hwnd); return false; }
                return true;
            }, IntPtr.Zero);
        }

        private static bool RectsIntersect(NativeMethods.RECT a, NativeMethods.RECT b)
        {
            return a.Left < b.Right && a.Right > b.Left && a.Top < b.Bottom && a.Bottom > b.Top;
        }

        private bool IsTaskbarObscured(IntPtr hTaskbar, NativeMethods.RECT tbRect, IntPtr hVitals)
        {
            IntPtr cur = NativeMethods.GetWindow(hTaskbar, 3);
            while (cur != IntPtr.Zero)
            {
                if (cur != hVitals && NativeMethods.IsWindowVisible(cur) && !NativeMethods.IsIconic(cur))
                {
                    int exStyle = NativeMethods.GetWindowLong(cur, -20);
                    if (!IsClickThroughOverlay(exStyle))
                    {
                        var sb = new StringBuilder(64);
                        NativeMethods.GetClassName(cur, sb, sb.Capacity);
                        if (!IgnoredClasses.Contains(sb.ToString()))
                        {
                            string procName = GetProcessNameSafe(cur);
                            if (string.IsNullOrEmpty(procName) || !_cfg.ExcludedProcesses.Contains(procName))
                            {
                                NativeMethods.RECT curRect;
                                if (NativeMethods.GetWindowRect(cur, out curRect) && RectsIntersect(tbRect, curRect))
                                    return true;
                            }
                        }
                    }
                }
                cur = NativeMethods.GetWindow(cur, 3);
            }
            return false;
        }

        private void CheckAndPromoteTaskbar(IntPtr hTaskbar)
        {
            if (!NativeMethods.IsWindowVisible(hTaskbar)) return;
            IntPtr hMon = NativeMethods.MonitorFromWindow(hTaskbar, 2);
            var mi = new NativeMethods.MONITORINFO { cbSize = Marshal.SizeOf(typeof(NativeMethods.MONITORINFO)) };
            if (!NativeMethods.GetMonitorInfo(hMon, ref mi)) return;

            bool hasFullscreen = false;
            NativeMethods.EnumWindows((hwnd, lParam) =>
            {
                if (!NativeMethods.IsWindowVisible(hwnd) || NativeMethods.IsIconic(hwnd)) return true;
                int exStyle = NativeMethods.GetWindowLong(hwnd, -20);
                if (IsClickThroughOverlay(exStyle)) return true;
                var sb = new StringBuilder(64);
                NativeMethods.GetClassName(hwnd, sb, sb.Capacity);
                if (IgnoredClasses.Contains(sb.ToString())) return true;
                NativeMethods.RECT eRect;
                if (NativeMethods.DwmGetWindowAttribute(hwnd, 9, out eRect, Marshal.SizeOf(typeof(NativeMethods.RECT))) != 0)
                {
                    if (!NativeMethods.GetWindowRect(hwnd, out eRect)) return true;
                }
                if (IsFullscreenOrScreenOverlay(hwnd, eRect, mi.rcMonitor, NativeMethods.GetWindowLong(hwnd, -16), exStyle)) { hasFullscreen = true; return false; }
                return true;
            }, IntPtr.Zero);

            if (!hasFullscreen)
            {
                IntPtr hVitals = NativeMethods.FindWindow(null, "ThermalVitalsBarOverlay");
                NativeMethods.RECT tbRect;
                if (NativeMethods.GetWindowRect(hTaskbar, out tbRect) && IsTaskbarObscured(hTaskbar, tbRect, hVitals))
                {
                    NativeMethods.SetWindowPos(hTaskbar, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
                }
            }
        }

        private bool IsBypassKeyPressed()
        {
            int vk = (_cfg.BypassKey == BypassKeyOption.Control) ? 0x11 : (_cfg.BypassKey == BypassKeyOption.Shift) ? 0x10 : (_cfg.BypassKey == BypassKeyOption.Alt) ? 0x12 : 0;
            return vk != 0 && (NativeMethods.GetAsyncKeyState(vk) & 0x8000) != 0;
        }

        public static string GetProcessNameSafe(IntPtr hwnd)
        {
            try { uint pid; NativeMethods.GetWindowThreadProcessId(hwnd, out pid); if (pid == 0) return null; using (Process p = Process.GetProcessById((int)pid)) return p.ProcessName + ".exe"; }
            catch { return null; }
        }

        private static bool RectEquals(NativeMethods.RECT a, NativeMethods.RECT b) { return a.Left == b.Left && a.Top == b.Top && a.Right == b.Right && a.Bottom == b.Bottom; }

        public void Dispose()
        {
            _debounceTimer.Stop(); _debounceTimer.Dispose();
            if (_hHookMoveEnd != IntPtr.Zero) NativeMethods.UnhookWinEvent(_hHookMoveEnd);
            if (_hHookForeground != IntPtr.Zero) NativeMethods.UnhookWinEvent(_hHookForeground);
            if (_hHookLocation != IntPtr.Zero) NativeMethods.UnhookWinEvent(_hHookLocation);
            if (_hHookMinimizeEnd != IntPtr.Zero) NativeMethods.UnhookWinEvent(_hHookMinimizeEnd);
        }
    }
    sealed class GuardApplicationContext : ApplicationContext
    {
        private sealed class PowerMessageWindow : NativeWindow, IDisposable
        {
            private readonly IntPtr _hPowerNotify;
            private readonly Action<bool> _onDisplayStateChanged;
            private readonly Action _onDisplayChanged;

            public PowerMessageWindow(Action<bool> onDisplayStateChanged, Action onDisplayChanged)
            {
                _onDisplayStateChanged = onDisplayStateChanged; _onDisplayChanged = onDisplayChanged;
                CreateHandle(new CreateParams());
                Guid g = NativeMethods.GUID_CONSOLE_DISPLAY_STATE;
                _hPowerNotify = NativeMethods.RegisterPowerSettingNotification(Handle, ref g, 0);
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x0218 && m.WParam.ToInt32() == 0x8013)
                {
                    var ps = (NativeMethods.POWERBROADCAST_SETTING)Marshal.PtrToStructure(m.LParam, typeof(NativeMethods.POWERBROADCAST_SETTING));
                    if (ps.PowerSetting == NativeMethods.GUID_CONSOLE_DISPLAY_STATE) _onDisplayStateChanged(ps.Data != 0);
                }
                else if (m.Msg == 0x007E) _onDisplayChanged();
                else if (m.Msg == 0x0010) { Application.ExitThread(); return; }
                base.WndProc(ref m);
            }

            public void Dispose() { if (_hPowerNotify != IntPtr.Zero) NativeMethods.UnregisterPowerSettingNotification(_hPowerNotify); DestroyHandle(); }
        }

        private readonly AppConfig _cfg;
        private readonly GuardEngine _engine;
        private readonly NotifyIcon _trayIcon;
        private readonly ContextMenuStrip _menu;
        private readonly PowerMessageWindow _msgWin;
        private IntPtr _currentHIcon = IntPtr.Zero;
        private string _lastIconStateKey = string.Empty;

        public GuardApplicationContext()
        {
            _cfg = new AppConfig(); _engine = new GuardEngine(_cfg); _menu = BuildContextMenu();
            _trayIcon = new NotifyIcon { ContextMenuStrip = _menu };
            _trayIcon.MouseClick += OnTrayMouseClick;
            UpdateTrayVisuals(); _trayIcon.Visible = true; PromoteTrayIcon();
            SystemEvents.SessionSwitch += OnSessionSwitch;
            _msgWin = new PowerMessageWindow(
                displayOn => { _engine.IsSuspended = !displayOn; if (displayOn) _engine.EvaluateAllVisibleWindows(false); },
                () => { _engine.EvaluateAllVisibleWindows(false); }
            );
            _engine.EvaluateAllVisibleWindows(false); NativeMethods.TrimSelf();
        }

        private void OnTrayMouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { _cfg.Enabled = !_cfg.Enabled; _cfg.Save(); UpdateTrayVisuals(); if (_cfg.Enabled) _engine.EvaluateAllVisibleWindows(false); }
        }

        private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionLock) { _engine.IsSuspended = true; NativeMethods.TrimSelf(); }
            else if (e.Reason == SessionSwitchReason.SessionUnlock) { _engine.IsSuspended = false; _engine.EvaluateAllVisibleWindows(false); }
        }

        private ContextMenuStrip BuildContextMenu()
        {
            var menu = new ContextMenuStrip { Renderer = new AdaptiveMenuRenderer(IsWindowsDarkMode()) };
            menu.Opening += (s, e) => RefreshMenuChecks(menu);
            var itemEnabled = new ToolStripMenuItem("監視を有効にする") { Name = "Enabled" };
            itemEnabled.Click += (s, e) => { _cfg.Enabled = !_cfg.Enabled; _cfg.Save(); UpdateTrayVisuals(); if (_cfg.Enabled) _engine.EvaluateAllVisibleWindows(false); };
            menu.Items.Add(itemEnabled);

            var itemPreview = new ToolStripMenuItem("全ウィンドウを今すぐ補正（プレビュー実行）");
            itemPreview.Click += (s, e) => _engine.EvaluateAllVisibleWindows(true);
            menu.Items.Add(itemPreview); menu.Items.Add(new ToolStripSeparator());

            var modeMenu = new ToolStripMenuItem("動作モード") { Name = "ModeMenu" };
            AddModeItem(modeMenu, "標準（境界補正 ＋ タスクバー最前面保護）", GuardMode.Standard);
            AddModeItem(modeMenu, "位置移動のみ（サイズを変更しない）", GuardMode.MoveOnly);
            AddModeItem(modeMenu, "タスクバー最前面保護のみ", GuardMode.ZOrderOnly);
            menu.Items.Add(modeMenu);

            var keyMenu = new ToolStripMenuItem("一時バイパスキー") { Name = "KeyMenu" };
            AddKeyItem(keyMenu, "Ctrl キー", BypassKeyOption.Control);
            AddKeyItem(keyMenu, "Shift キー", BypassKeyOption.Shift);
            AddKeyItem(keyMenu, "Alt キー", BypassKeyOption.Alt);
            AddKeyItem(keyMenu, "無効", BypassKeyOption.None);
            menu.Items.Add(keyMenu);
            var excludeMenu = new ToolStripMenuItem("対象外プロセス設定");
            var itemAddLast = new ToolStripMenuItem("直前の操作アプリを除外に追加");
            itemAddLast.Click += (s, e) => { string p = GuardEngine.GetProcessNameSafe(_engine.LastTargetHwnd); if (!string.IsNullOrEmpty(p)) { _cfg.ExcludedProcesses.Add(p); _cfg.Save(); } };
            var itemOpenCfg = new ToolStripMenuItem("設定ファイル（TaskbarGuard.cfg）を開く");
            itemOpenCfg.Click += (s, e) => { try { Process.Start("notepad.exe", _cfg.ConfigFilePath); } catch { } };
            excludeMenu.DropDownItems.Add(itemAddLast); excludeMenu.DropDownItems.Add(itemOpenCfg);
            menu.Items.Add(excludeMenu);

            var themeMenu = new ToolStripMenuItem("カラーテーマ") { Name = "ThemeMenu" };
            AddThemeItem(themeMenu, "シアン (Cyan)", ThemeColor.Cyan);
            AddThemeItem(themeMenu, "アンバー (Amber)", ThemeColor.Amber);
            AddThemeItem(themeMenu, "グリーン (Emerald)", ThemeColor.Emerald);
            AddThemeItem(themeMenu, "ローズ (Rose)", ThemeColor.Rose);
            menu.Items.Add(themeMenu);

            menu.Items.Add(new ToolStripSeparator());
            var itemStartup = new ToolStripMenuItem("Windows起動時に自動実行") { Name = "Startup" };
            itemStartup.Click += (s, e) => ToggleStartup();
            menu.Items.Add(itemStartup);

            var itemExit = new ToolStripMenuItem("終了");
            itemExit.Click += (s, e) => ExitThread();
            menu.Items.Add(itemExit);
            return menu;
        }

        private void AddModeItem(ToolStripMenuItem p, string t, GuardMode m) { var i = new ToolStripMenuItem(t) { Tag = m }; i.Click += (s, e) => { _cfg.Mode = m; _cfg.Save(); }; p.DropDownItems.Add(i); }
        private void AddKeyItem(ToolStripMenuItem p, string t, BypassKeyOption k) { var i = new ToolStripMenuItem(t) { Tag = k }; i.Click += (s, e) => { _cfg.BypassKey = k; _cfg.Save(); }; p.DropDownItems.Add(i); }
        private void AddThemeItem(ToolStripMenuItem p, string t, ThemeColor c) { var i = new ToolStripMenuItem(t) { Tag = c }; i.Click += (s, e) => { _cfg.Theme = c; _cfg.Save(); UpdateTrayVisuals(); }; p.DropDownItems.Add(i); }

        private void RefreshMenuChecks(ContextMenuStrip menu)
        {
            ((ToolStripMenuItem)menu.Items["Enabled"]).Checked = _cfg.Enabled;
            ((ToolStripMenuItem)menu.Items["Startup"]).Checked = IsStartupEnabled();
            foreach (ToolStripMenuItem sub in ((ToolStripMenuItem)menu.Items["ModeMenu"]).DropDownItems) sub.Checked = ((GuardMode)sub.Tag == _cfg.Mode);
            foreach (ToolStripMenuItem sub in ((ToolStripMenuItem)menu.Items["KeyMenu"]).DropDownItems) sub.Checked = ((BypassKeyOption)sub.Tag == _cfg.BypassKey);
            foreach (ToolStripMenuItem sub in ((ToolStripMenuItem)menu.Items["ThemeMenu"]).DropDownItems) sub.Checked = ((ThemeColor)sub.Tag == _cfg.Theme);
        }

        private void UpdateTrayVisuals()
        {
            _trayIcon.Text = _cfg.Enabled ? "TaskbarGuard - 監視有効" : "TaskbarGuard - 停止中";
            string stateKey = _cfg.Enabled + "_" + _cfg.Theme;
            if (_lastIconStateKey == stateKey) return;
            _lastIconStateKey = stateKey;

            Color edge, baseCol;
            if (_cfg.Enabled) AppConfig.GetThemeColors(_cfg.Theme, out edge, out baseCol);
            else { edge = Color.FromArgb(165, 170, 180); baseCol = Color.FromArgb(95, 100, 108); }

            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Color.Transparent);
                using (var bgBrush = new SolidBrush(Color.FromArgb(28, 30, 35)))
                using (var fillBrush = new SolidBrush(Color.FromArgb(75, baseCol)))
                using (var edgePen = new Pen(edge, 2.4f))
                using (var barBrush = new SolidBrush(edge))
                {
                    g.FillRectangle(bgBrush, 3, 4, 26, 24); g.FillRectangle(fillBrush, 4, 5, 24, 16);
                    g.DrawRectangle(edgePen, 4, 5, 24, 22); g.FillRectangle(barBrush, 4, 21, 24, 6);
                }
                IntPtr newHIcon = bmp.GetHicon();
                Icon oldIcon = _trayIcon.Icon;
                _trayIcon.Icon = Icon.FromHandle(newHIcon);
                if (oldIcon != null) oldIcon.Dispose();
                if (_currentHIcon != IntPtr.Zero) NativeMethods.DestroyIcon(_currentHIcon);
                _currentHIcon = newHIcon;
            }
        }

        private static bool IsWindowsDarkMode()
        {
            try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) if (k != null && k.GetValue("AppsUseLightTheme") is int && (int)k.GetValue("AppsUseLightTheme") == 0) return true; } catch { }
            return true;
        }

        private static bool IsStartupEnabled()
        {
            try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false)) return k != null && k.GetValue("TaskbarGuard") != null; } catch { return false; }
        }

        private static void ToggleStartup()
        {
            try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true)) { if (k == null) return; if (k.GetValue("TaskbarGuard") != null) k.DeleteValue("TaskbarGuard", false); else k.SetValue("TaskbarGuard", "\"" + Application.ExecutablePath + "\""); } } catch { }
        }

        private static void PromoteTrayIcon()
        {
            try
            {
                string exeName = Path.GetFileName(Application.ExecutablePath);
                using (RegistryKey root = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\NotifyIconSettings", true))
                {
                    if (root == null) return;
                    foreach (string subName in root.GetSubKeyNames())
                    {
                        using (RegistryKey sub = root.OpenSubKey(subName, true))
                        {
                            if (sub == null) continue;
                            string ep = sub.GetValue("ExecutablePath") as string;
                            if (!string.IsNullOrEmpty(ep) && ep.EndsWith(exeName, StringComparison.OrdinalIgnoreCase)) sub.SetValue("IsPromoted", 1, RegistryValueKind.DWord);
                        }
                    }
                }
            }
            catch { }
        }

        protected override void ExitThreadCore()
        {
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            _msgWin.Dispose(); _engine.Dispose();
            _trayIcon.Visible = false;
            if (_trayIcon.Icon != null) _trayIcon.Icon.Dispose();
            if (_currentHIcon != IntPtr.Zero) NativeMethods.DestroyIcon(_currentHIcon);
            _trayIcon.Dispose(); _menu.Dispose();
            base.ExitThreadCore();
        }
    }
}
