// TaskbarSysMon - 任务栏极窄系统状态浮层
// 读数可自选：CPU / 内存 / 磁盘 / 网速(上传·下载) / 电池。
// 默认贴靠通知区域左侧，拖出后变为可移动的置顶悬浮窗。
// 编译: csc /target:winexe ...

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace TaskbarSysMon
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (var mutex = new Mutex(true, @"Local\TaskbarSysMon.SingleInstance", out createdNew))
            {
                if (!createdNew) return;
                Native.EnableDpiAwareness();

                // 不要让任何未处理异常弹出「应用程序中发生了未经处理的异常」对话框，
                // 记录到日志后继续运行，桌面常驻组件不能因为一次点击就崩掉。
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                {
                    Log.Write("thread exception: " + e.Exception);
                };
                AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
                {
                    Log.Write("unhandled exception: " + e.ExceptionObject);
                };

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var ctx = new WidgetContext())
                {
                    Application.Run(ctx);
                }
            }
        }
    }

    internal sealed class WidgetContext : ApplicationContext
    {
        private readonly MonitorForm form;

        public WidgetContext()
        {
            form = new MonitorForm();
            form.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) form.Dispose();
            base.Dispose(disposing);
        }
    }

    internal static class Log
    {
        // 放在 exe 同目录：AppData 目录在某些受限环境下不可写
        private static readonly string FilePath = System.IO.Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "startup.log");

        public static void Write(string message)
        {
            try
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(FilePath));
                System.IO.File.AppendAllText(FilePath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message + "\r\n");
            }
            catch { }
        }
    }

    internal static class Native
    {
        public const int SW_HIDE = 0;
        public const int SW_SHOWNOACTIVATE = 4;
        public const int ULW_ALPHA = 2;
        public const byte AC_SRC_OVER = 0;
        public const byte AC_SRC_ALPHA = 1;
        public const int GA_ROOT = 2;
        public const uint ABM_GETSTATE = 0x00000004;
        public const int ABS_AUTOHIDE = 0x00000001;

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X, Y;
            public POINT(int x, int y) { X = x; Y = y; }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE
        {
            public int cx, cy;
            public SIZE(int w, int h) { cx = w; cy = h; }
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct FILETIME
        {
            public uint Low, High;
            public ulong Value { get { return ((ulong)High << 32) | Low; } }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile;
            public ulong ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SYSTEM_POWER_STATUS
        {
            public byte ACLineStatus;
            public byte BatteryFlag;
            public byte BatteryLifePercent;
            public byte SystemStatusFlag;
            public int BatteryLifeTime;
            public int BatteryFullLifeTime;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct APPBARDATA
        {
            public int cbSize;
            public IntPtr hWnd;
            public uint uCallbackMessage;
            public uint uEdge;
            public RECT rc;
            public IntPtr lParam;
        }

        [DllImport("user32.dll", EntryPoint = "SetProcessDpiAwarenessContext", SetLastError = true)]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll", EntryPoint = "SetProcessDPIAware", SetLastError = true)]
        private static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindow(string className, string windowName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string windowName);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int cmd);

        [DllImport("user32.dll")]
        public static extern IntPtr WindowFromPoint(POINT point);

        [DllImport("user32.dll")]
        public static extern IntPtr GetAncestor(IntPtr hWnd, int flags);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

        [DllImport("user32.dll")]
        public static extern uint GetDpiForWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromPoint(POINT point, uint flags);

        [DllImport("shcore.dll")]
        public static extern int GetDpiForMonitor(IntPtr monitor, int dpiType, out uint x, out uint y);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int key);

        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hdc);

        [DllImport("user32.dll")]
        public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst,
            ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteObject(IntPtr obj);

        [DllImport("kernel32.dll")]
        public static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX buffer);

        [DllImport("kernel32.dll")]
        public static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS status);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool GetDiskFreeSpaceEx(string directoryName, out ulong freeBytesAvailable,
            out ulong totalNumberOfBytes, out ulong totalNumberOfFreeBytes);

        [DllImport("shell32.dll")]
        public static extern IntPtr SHAppBarMessage(uint message, ref APPBARDATA data);

        public static void EnableDpiAwareness()
        {
            try
            {
                bool ok = SetProcessDpiAwarenessContext(new IntPtr(-4)); // PER_MONITOR_AWARE_V2
                Log.Write("SetProcessDpiAwarenessContext=" + ok + " err=" + Marshal.GetLastWin32Error());
                if (ok) return;
            }
            catch (Exception ex)
            {
                Log.Write("SetProcessDpiAwarenessContext threw " + ex.GetType().Name);
            }
            try
            {
                bool ok = SetProcessDPIAware();
                Log.Write("SetProcessDPIAware=" + ok + " err=" + Marshal.GetLastWin32Error());
            }
            catch { }
        }

        public static bool TaskbarAutoHide()
        {
            var data = new APPBARDATA();
            data.cbSize = Marshal.SizeOf(typeof(APPBARDATA));
            var state = SHAppBarMessage(ABM_GETSTATE, ref data);
            return ((int)state & ABS_AUTOHIDE) != 0;
        }
    }

    internal enum MetricKind
    {
        Cpu = 0,
        Memory = 1,
        Disk = 2,
        Network = 3,
        Battery = 4
    }

    internal sealed class MonitorForm : Form
    {
        // 逻辑尺寸（96 DPI 下的像素），实际按系统缩放放大。
        // 圆环款每列多留 10 个逻辑像素，避免 100% 挤到标签。
        private const float ColumnWidth = 56f;
        private const float RingColumnWidth = 66f;
        private enum Appearance { Ring, Minimal, Classic }
        private Appearance appearance = Appearance.Ring;
        private readonly List<ToolStripMenuItem> styleItems = new List<ToolStripMenuItem>();
        private float CurrentColumnWidth
        {
            get { return appearance == Appearance.Ring ? RingColumnWidth : ColumnWidth; }
        }
        private const float ColumnGap = 4f;
        private const float NormalRowHeight = 18f;
        private const float CompactRowHeight = 13f;
        private const float FloatPadX = 7.5f, FloatPadY = 4.5f;

        private const string StartupKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string StartupValue = "TaskbarSysMon";
        private const string SettingsFileName = "settings.ini";

        private static readonly MetricKind[] AllMetrics =
        {
            MetricKind.Cpu, MetricKind.Memory, MetricKind.Disk, MetricKind.Network, MetricKind.Battery
        };

        // settings.ini 里 items= 的取值，下标与 MetricKind 一一对应
        private static readonly string[] MetricTokens = { "cpu", "mem", "disk", "net", "battery" };

        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        private readonly System.Windows.Forms.Timer dragTimer = new System.Windows.Forms.Timer();
        private bool floating, dragging;
        private Point? floatingPosition;
        private Point dragStart, dragPoint;
        private float grabX, grabY;
        private bool FloatingView { get { return floating || dragging; } }
        private readonly List<MetricKind> enabled = new List<MetricKind>();
        private readonly Dictionary<MetricKind, ToolStripMenuItem> metricMenuItems = new Dictionary<MetricKind, ToolStripMenuItem>();

        // 常规 / 紧凑两套字体
        private Font labelFontN, valueFontN, netFontN, boltFontN;
        private Font labelFontC, valueFontC, netFontC, boltFontC;
        private Font unitFontN, unitFontC;
        private int dpi = 96;

        private int cpuPercent = -1;
        private int memPercent = -1;
        private int diskPercent = -1;
        private string diskRoot = "C:";
        private int batteryPercent = -1;
        private bool batteryCharging;
        private double netDown;
        private double netUp;
        private long lastNetRx, lastNetTx, lastNetTime;
        private bool hasNetSample, hasNetSpeed;
        private ulong lastIdle, lastKernel, lastUser;
        private bool hasSample;

        private Rectangle lastRect = Rectangle.Empty;
        private bool shown;
        private long lastRenderKey = long.MinValue;
        private bool lightTaskbar;
        private bool loggedGeometry;
        private DateTime lightChecked = DateTime.MinValue;

        private ContextMenuStrip menu;
        private ToolStripMenuItem autoStartItem, positionItem;
        private bool keepMenuOpen;
        private Point menuAnchor;

        public MonitorForm()
        {
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Bounds = new Rectangle(-20000, -20000, (int)ColumnWidth, (int)(NormalRowHeight * 2));
            Text = "TaskbarSysMon";
            SetStyle(ControlStyles.Opaque | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);

            timer.Interval = 1000;
            timer.Tick += OnTick;
            dragTimer.Interval = 16;
            dragTimer.Tick += OnDragTimer;
            Cursor = Cursors.SizeAll;
            LoadSettings();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x00000008; // WS_EX_TOPMOST   (压在任务栏之上)
                cp.ExStyle |= 0x00080000; // WS_EX_LAYERED
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW  (不进 Alt+Tab / 任务栏)
                cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE  (点它不会抢走当前窗口焦点)
                return cp;
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // 图层窗口内容由 UpdateLayeredWindow 提供，这里不能画任何东西
        }

        public void Start()
        {
            IntPtr handle = Handle; // 强制创建窗口句柄
            dpi = ReadDpi(handle);
            Log.Write("start dpi=" + dpi + " mode=" + (floating ? "floating" : "taskbar"));
            CreateFonts();
            RefreshLightTheme(true);
            // 先取一次基线，第二个采样点才出 CPU 值
            RefreshSample();
            timer.Start();
            OnTick(null, EventArgs.Empty);
        }

        private static int ReadDpi(IntPtr handle)
        {
            try
            {
                uint value = Native.GetDpiForWindow(handle);
                if (value >= 48 && value <= 480) return (int)value;
            }
            catch (EntryPointNotFoundException) { }
            using (var g = Graphics.FromHwnd(IntPtr.Zero))
            {
                return (int)Math.Round(g.DpiX);
            }
        }

        private void CreateFonts()
        {
            DisposeFonts();
            float s = dpi / 96f;
            bool classic = appearance == Appearance.Classic;
            labelFontN = CreateFont("Microsoft YaHei UI", (classic ? 8.1f : 8.8f) * s, FontStyle.Regular);
            valueFontN = CreateFont("Segoe UI Semibold", (classic ? 10.6f : 11.5f) * s, FontStyle.Regular);
            unitFontN = CreateFont("Segoe UI Semibold", 8.3f * s, FontStyle.Regular);
            netFontN = CreateFont("Segoe UI Semibold", 9.2f * s, FontStyle.Regular);
            boltFontN = CreateFont("Segoe UI Symbol", 9.5f * s, FontStyle.Regular);
            // 紧凑：三行时字号略收小
            labelFontC = CreateFont("Microsoft YaHei UI", (classic ? 7.3f : 8.1f) * s, FontStyle.Regular);
            valueFontC = CreateFont("Segoe UI Semibold", (classic ? 9.2f : 10.1f) * s, FontStyle.Regular);
            unitFontC = CreateFont("Segoe UI Semibold", 7.6f * s, FontStyle.Regular);
            netFontC = CreateFont("Segoe UI Semibold", 8.2f * s, FontStyle.Regular);
            boltFontC = CreateFont("Segoe UI Symbol", 8.4f * s, FontStyle.Regular);
        }

        private void DisposeFonts()
        {
            Font[] all =
            {
                labelFontN, valueFontN, netFontN, boltFontN,
                labelFontC, valueFontC, netFontC, boltFontC, unitFontN, unitFontC
            };
            foreach (Font f in all)
            {
                if (f != null) f.Dispose();
            }
            labelFontN = valueFontN = netFontN = boltFontN = null;
            labelFontC = valueFontC = netFontC = boltFontC = null;
            unitFontN = unitFontC = null;
        }

        private static Font CreateFont(string family, float pixelSize, FontStyle style)
        {
            try
            {
                return new Font(family, pixelSize, style, GraphicsUnit.Pixel);
            }
            catch (ArgumentException)
            {
                return new Font("Microsoft Sans Serif", pixelSize, style, GraphicsUnit.Pixel);
            }
        }

        private void OnTick(object sender, EventArgs e)
        {
            RefreshSample();
            RefreshLightTheme(false);
            UpdatePlacement();
        }

        private void RefreshSample()
        {
            Native.FILETIME idle, kernel, user;
            if (Native.GetSystemTimes(out idle, out kernel, out user))
            {
                ulong i = idle.Value, k = kernel.Value, u = user.Value;
                if (hasSample)
                {
                    ulong di = i - lastIdle;
                    ulong dt = (k - lastKernel) + (u - lastUser);
                    if (dt > 0)
                    {
                        double busy = 1.0 - (double)di / (double)dt;
                        if (busy < 0) busy = 0;
                        if (busy > 1) busy = 1;
                        cpuPercent = (int)Math.Round(busy * 100);
                    }
                }
                lastIdle = i;
                lastKernel = k;
                lastUser = u;
                hasSample = true;
            }

            var mem = new Native.MEMORYSTATUSEX();
            mem.dwLength = (uint)Marshal.SizeOf(typeof(Native.MEMORYSTATUSEX));
            if (Native.GlobalMemoryStatusEx(ref mem))
            {
                memPercent = (int)mem.dwMemoryLoad;
            }

            // 其余读数只在被勾选时才去采样，没勾的项目不花 CPU
            if (enabled.Contains(MetricKind.Disk)) RefreshDisk();
            if (enabled.Contains(MetricKind.Battery)) RefreshBattery();
            if (enabled.Contains(MetricKind.Network)) RefreshNetwork();
        }

        private void RefreshDisk()
        {
            try
            {
                string root = System.IO.Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows));
                if (string.IsNullOrEmpty(root)) root = "C:\\";
                ulong freeAvail, total, totalFree;
                if (Native.GetDiskFreeSpaceEx(root, out freeAvail, out total, out totalFree) && total > 0)
                {
                    double used = 1.0 - (double)freeAvail / (double)total;
                    if (used < 0) used = 0;
                    if (used > 1) used = 1;
                    diskPercent = (int)Math.Round(used * 100);
                    diskRoot = root.TrimEnd('\\');
                }
            }
            catch { }
        }

        private void RefreshBattery()
        {
            try
            {
                Native.SYSTEM_POWER_STATUS ps;
                if (Native.GetSystemPowerStatus(out ps))
                {
                    bool noBattery = (ps.BatteryFlag & 128) != 0 || ps.BatteryFlag == 255;
                    if (noBattery || ps.BatteryLifePercent == 255)
                    {
                        batteryPercent = -1;
                        batteryCharging = false;
                    }
                    else
                    {
                        batteryPercent = Math.Min(100, (int)ps.BatteryLifePercent);
                        batteryCharging = (ps.BatteryFlag & 8) != 0;
                    }
                }
            }
            catch { }
        }

        private void RefreshNetwork()
        {
            try
            {
                long rx = 0, tx = 0;
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    try
                    {
                        IPv4InterfaceStatistics s4 = ni.GetIPv4Statistics();
                        rx += s4.BytesReceived;
                        tx += s4.BytesSent;
                    }
                    catch { }
                }

                long now = Stopwatch.GetTimestamp();
                if (hasNetSample && lastNetTime != 0 && now > lastNetTime)
                {
                    double dt = (now - lastNetTime) / (double)Stopwatch.Frequency;
                    if (dt > 0.05)
                    {
                        double dRx = rx - lastNetRx;
                        double dTx = tx - lastNetTx;
                        if (dRx < 0) dRx = 0;
                        if (dTx < 0) dTx = 0;
                        double rxSpeed = dRx / dt;
                        double txSpeed = dTx / dt;
                        // 轻度平滑：跟得上突发，数字又不会一秒一个样地乱跳
                        if (!hasNetSpeed)
                        {
                            netDown = rxSpeed;
                            netUp = txSpeed;
                            hasNetSpeed = true;
                        }
                        else
                        {
                            netDown = netDown * 0.4 + rxSpeed * 0.6;
                            netUp = netUp * 0.4 + txSpeed * 0.6;
                        }
                    }
                }

                lastNetRx = rx;
                lastNetTx = tx;
                lastNetTime = now;
                hasNetSample = true;
            }
            catch { }
        }

        private void RefreshLightTheme(bool force)
        {
            if (!force && (DateTime.Now - lightChecked).TotalSeconds < 20) return;
            lightChecked = DateTime.Now;
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object value = key.GetValue("SystemUsesLightTheme");
                        if (value is int) lightTaskbar = (int)value != 0;
                        return;
                    }
                }
            }
            catch { }
            lightTaskbar = false;
        }

        // 提前按目标显示器缩放，避免跨屏拖动时窗口尺寸落后一帧。
        private void UseMonitorDpi(Point point)
        {
            int next = dpi;
            try
            {
                IntPtr monitor = Native.MonitorFromPoint(new Native.POINT(point.X, point.Y), 2);
                uint x, y;
                if (Native.GetDpiForMonitor(monitor, 0, out x, out y) == 0 && x >= 48 && x <= 480)
                    next = (int)x;
            }
            catch (DllNotFoundException) { next = ReadDpi(Handle); }
            catch (EntryPointNotFoundException) { next = ReadDpi(Handle); }
            if (next == dpi) return;
            dpi = next;
            CreateFonts();
        }

        private static Point KeepOnScreen(Point wanted, Size size, Rectangle area)
        {
            return new Point(
                Math.Max(area.Left, Math.Min(wanted.X, area.Right - size.Width)),
                Math.Max(area.Top, Math.Min(wanted.Y, area.Bottom - size.Height)));
        }

        private Rectangle FloatingBounds()
        {
            Point reference = dragging ? dragPoint : floatingPosition.GetValueOrDefault(lastRect.Location);
            Screen screen = Screen.FromPoint(reference);
            UseMonitorDpi(reference);
            LayoutInfo lay = ComputeLayout();
            Size size = new Size((int)Math.Round(lay.Width * DpiScale), (int)Math.Round(lay.Height * DpiScale));
            Point origin;
            if (dragging)
            {
                // 抓取点保存为比例，从透明任务栏切换为带内边距的卡片时仍跟手。
                origin = new Point(dragPoint.X - (int)Math.Round(grabX * size.Width),
                                   dragPoint.Y - (int)Math.Round(grabY * size.Height));
                return new Rectangle(KeepOnScreen(origin, size, screen.Bounds), size);
            }
            if (floatingPosition.HasValue) origin = floatingPosition.Value;
            else
            {
                int gap = (int)Math.Round(12 * DpiScale);
                origin = new Point(lastRect.IsEmpty ? screen.WorkingArea.Right - size.Width - gap : lastRect.Right - size.Width,
                    !lastRect.IsEmpty && lastRect.Top < screen.WorkingArea.Top ?
                        screen.WorkingArea.Top + gap : screen.WorkingArea.Bottom - size.Height - gap);
            }
            Point safe = KeepOnScreen(origin, size, screen.WorkingArea);
            floatingPosition = safe;
            return new Rectangle(safe, size);
        }

        private void UpdatePlacement()
        {
            // 悬浮状态不依赖任务栏可见性，也不受全屏应用遮住通知区域影响。
            if (FloatingView)
            {
                DisplayAt(FloatingBounds());
                return;
            }
            IntPtr shell = Native.FindWindow("Shell_TrayWnd", null);
            if (shell == IntPtr.Zero)
            {
                HideWidget();
                return;
            }

            Native.RECT bar;
            if (!Native.GetWindowRect(shell, out bar))
            {
                HideWidget();
                return;
            }

            // 竖排任务栏（任务栏被拖到屏幕左右侧）不支持，直接不显示
            if ((bar.Right - bar.Left) <= (bar.Bottom - bar.Top))
            {
                HideWidget();
                return;
            }

            UseMonitorDpi(new Point(bar.Left + (bar.Right - bar.Left) / 2, bar.Top + (bar.Bottom - bar.Top) / 2));
            Native.RECT tray;
            IntPtr trayWnd = Native.FindWindowEx(shell, IntPtr.Zero, "TrayNotifyWnd", null);
            if (trayWnd == IntPtr.Zero || !Native.GetWindowRect(trayWnd, out tray))
            {
                tray = bar;
                tray.Left = bar.Right - (int)(180 * DpiScale);
            }

            if (!TaskbarExposed(shell, tray))
            {
                HideWidget();
                return;
            }

            if (!loggedGeometry)
            {
                loggedGeometry = true;
                Log.Write("bar=" + bar.Left + "," + bar.Top + "," + bar.Right + "," + bar.Bottom +
                          " tray=" + tray.Left + "," + tray.Top + "," + tray.Right + "," + tray.Bottom);
            }

            float s = DpiScale;
            LayoutInfo lay = ComputeLayout();
            int width = (int)Math.Round(lay.Width * s);
            int height = (int)Math.Round(lay.Height * s);
            int right = tray.Left - (int)Math.Round(6 * s);
            int x = right - width;
            int y = bar.Top + (bar.Bottom - bar.Top - height) / 2;

            DisplayAt(new Rectangle(x, y, width, height));
        }

        private void DisplayAt(Rectangle target)
        {
            long key = MakeRenderKey();
            // 仅移动时复用已经上传的图层，避免为每个鼠标事件重新分配位图。
            bool needsRepaint = !shown || target.Size != lastRect.Size || key != lastRenderKey;

            if (!shown)
            {
                Native.ShowWindow(Handle, Native.SW_SHOWNOACTIVATE);
                Log.Write("show at " + target.X + "," + target.Y + " " + target.Width + "x" + target.Height);
                shown = true;
                needsRepaint = true;
            }

            // 每秒重新置顶：explorer 有时会把自己的任务栏重新提到最上层。
            // 右键菜单展开时别去抢 z-order，否则会把菜单盖住。
            if (menu == null || !menu.Visible)
            {
                Native.SetWindowPos(Handle, new IntPtr(-1), target.X, target.Y,
                    target.Width, target.Height, 0x0010); // HWND_TOPMOST | SWP_NOACTIVATE
            }

            lastRect = target;
            if (needsRepaint)
            {
                Render(target);
            }
        }

        private struct LayoutInfo
        {
            public int Cols;
            public int Rows;
            public float RowHeight;   // 逻辑像素
            public float Width;       // 逻辑像素
            public float Height;      // 逻辑像素
            public bool Compact { get { return RowHeight < 15f; } }
        }

        /// <summary>
        /// 1–3 项：单列纵向排（3 项时用紧凑行高，保证不超出任务栏）；
        /// 4–5 项：两列，每列最多 3 行。
        /// </summary>
        private LayoutInfo ComputeLayout()
        {
            int n = enabled.Count;
            if (n < 1) n = 1;
            int cols = n <= 3 ? 1 : 2;
            int rows = (n + cols - 1) / cols;
            float rowH = rows >= 3 ? CompactRowHeight : NormalRowHeight;
            var lay = new LayoutInfo();
            lay.Cols = cols;
            lay.Rows = rows;
            lay.RowHeight = rowH;
            lay.Width = cols * CurrentColumnWidth + (cols - 1) * ColumnGap;
            lay.Height = rows * rowH;
            if (FloatingView)
            {
                lay.Width += 2 * FloatPadX;
                lay.Height += 2 * FloatPadY;
            }
            return lay;
        }

        private long MakeRenderKey()
        {
            unchecked
            {
                long k = 1469598103934665603L;
                k = (k ^ (long)appearance) * 1099511628211L;
                k = (k ^ (FloatingView ? 1 : 0)) * 1099511628211L;
                k = (k ^ dpi) * 1099511628211L;
                for (int i = 0; i < enabled.Count; i++)
                {
                    k = (k ^ (long)enabled[i]) * 1099511628211L;
                }
                k = (k ^ cpuPercent) * 1099511628211L;
                k = (k ^ memPercent) * 1099511628211L;
                k = (k ^ diskPercent) * 1099511628211L;
                k = (k ^ batteryPercent) * 1099511628211L;
                k = (k ^ (batteryCharging ? 1 : 0)) * 1099511628211L;
                k = (k ^ (long)Math.Round(netDown)) * 1099511628211L;
                k = (k ^ (long)Math.Round(netUp)) * 1099511628211L;
                k = (k ^ (lightTaskbar ? 1 : 0)) * 1099511628211L;
                return k;
            }
        }

        private void HideWidget()
        {
            if (!shown) return;
            Native.ShowWindow(Handle, Native.SW_HIDE);
            shown = false;
        }

        private bool TaskbarExposed(IntPtr shell, Native.RECT tray)
        {
            // 取通知区域中心点：若最上层窗口不是任务栏（全屏应用、任务栏自动隐藏），就隐藏自己
            var probe = new Native.POINT(tray.Left + (tray.Right - tray.Left) / 2,
                                         tray.Top + (tray.Bottom - tray.Top) / 2);
            IntPtr hit = Native.WindowFromPoint(probe);
            if (hit == IntPtr.Zero) return false;
            // 正在拖回的悬浮窗可能刚好遮住探测点，不应把它当作全屏程序。
            IntPtr root = Native.GetAncestor(hit, Native.GA_ROOT);
            return root == shell || root == Handle;
        }

        private float DpiScale
        {
            get { return dpi / 96f; }
        }

        private Color LevelColor(int percent)
        {
            bool light = lightTaskbar;
            if (percent >= 90) return light ? Color.FromArgb(220, 38, 38) : Color.FromArgb(248, 113, 113);
            if (percent >= 70) return light ? Color.FromArgb(217, 119, 6) : Color.FromArgb(251, 191, 36);
            return light ? Color.FromArgb(21, 128, 61) : Color.FromArgb(74, 222, 128);
        }

        // 电池方向和 CPU/内存相反：电量越高越好。充电中一律绿（闪电图标表示正在充）。
        private Color BatteryColor(int percent, bool charging)
        {
            bool light = lightTaskbar;
            if (charging) return light ? Color.FromArgb(21, 128, 61) : Color.FromArgb(74, 222, 128);
            if (percent < 20) return light ? Color.FromArgb(220, 38, 38) : Color.FromArgb(248, 113, 113);
            if (percent < 50) return light ? Color.FromArgb(217, 119, 6) : Color.FromArgb(251, 191, 36);
            return light ? Color.FromArgb(21, 128, 61) : Color.FromArgb(74, 222, 128);
        }

        private void Render(Rectangle target)
        {
            using (var bmp = new Bitmap(target.Width, target.Height, PixelFormat.Format32bppPArgb))
            {
                DrawContent(bmp);
                PushLayered(bmp, target);
            }
            lastRenderKey = MakeRenderKey();
        }

        private void DrawContent(Bitmap bmp)
        {
            float s = DpiScale;
            int w = bmp.Width, h = bmp.Height;
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                if (FloatingView)
                {
                    float edge = Math.Max(1f, (float)Math.Round(.65f * s));
                    float radius = Math.Min(9f * s, h / 2f);
                    Color border = lightTaskbar ? Color.FromArgb(80, 66, 77, 94) : Color.FromArgb(82, 230, 236, 246);
                    Color surface = lightTaskbar ? Color.FromArgb(241, 247, 249, 252) : Color.FromArgb(237, 28, 32, 40);
                    using (var outline = new SolidBrush(border))
                    using (var background = new SolidBrush(surface))
                    {
                        FillRound(g, outline, new RectangleF(0, 0, w, h), radius);
                        FillRound(g, background, new RectangleF(edge, edge, w - 2 * edge, h - 2 * edge), radius - edge);
                    }
                }
                else
                {
                    // alpha=1 让透明的行间隙也能接收拖动和右键。
                    using (var hitBrush = new SolidBrush(Color.FromArgb(1, 255, 255, 255)))
                        g.FillRectangle(hitBrush, 0, 0, w, h);
                }

                LayoutInfo lay = ComputeLayout();
                float pad = 2.5f * s;
                float colW = CurrentColumnWidth * s;
                float gap = ColumnGap * s;
                float rowH = lay.RowHeight * s;

                for (int i = 0; i < enabled.Count; i++)
                {
                    int col = i / lay.Rows;
                    int row = i % lay.Rows;
                    float colX = col * (colW + gap) + (FloatingView ? FloatPadX * s : 0);
                    float top = row * rowH + (FloatingView ? FloatPadY * s : 0);
                    // 双行版收拢行距，让上下留白相同。
                    if (appearance != Appearance.Classic && lay.Rows == 2)
                        top += (row == 0 ? 1f : -1f) * s;

                    switch (enabled[i])
                    {
                        case MetricKind.Cpu:
                            DrawMeterRow(g, colX, colW, top, rowH, pad, s, lay.Compact, "CPU", cpuPercent, false, false);
                            break;
                        case MetricKind.Memory:
                            DrawMeterRow(g, colX, colW, top, rowH, pad, s, lay.Compact, "内存", memPercent, false, false);
                            break;
                        case MetricKind.Disk:
                            DrawMeterRow(g, colX, colW, top, rowH, pad, s, lay.Compact, "磁盘", diskPercent, false, false);
                            break;
                        case MetricKind.Battery:
                            DrawMeterRow(g, colX, colW, top, rowH, pad, s, lay.Compact, "电池", batteryPercent, batteryCharging, true);
                            break;
                        case MetricKind.Network:
                            DrawNetworkRow(g, colX, colW, top, rowH, pad, s, lay.Compact);
                            break;
                    }
                }

            }
        }

        private Color Accent(int percent, bool battery, bool charging)
        {
            if (percent < 0) return lightTaskbar ? Color.FromArgb(102, 112, 126) : Color.FromArgb(181, 190, 201);
            if (battery && charging) return lightTaskbar ? Color.FromArgb(4, 121, 92) : Color.FromArgb(117, 231, 193);
            if (battery ? percent < 20 : percent >= 90)
                return lightTaskbar ? Color.FromArgb(191, 54, 57) : Color.FromArgb(255, 138, 125);
            if (battery ? percent < 50 : percent >= 70)
                return lightTaskbar ? Color.FromArgb(165, 92, 7) : Color.FromArgb(255, 199, 114);
            return lightTaskbar ? Color.FromArgb(0, 113, 150) : Color.FromArgb(116, 218, 251);
        }

        private void DrawIndicator(Graphics g, Color accent, int percent, bool charging,
            float x, float cy, float size, float s)
        {
            float cx = x + size / 2f;
            if (appearance == Appearance.Ring)
            {
                float stroke = Math.Max(1.5f, size * 0.15f);
                float d = size - stroke;
                var bounds = new RectangleF(cx - d / 2, cy - d / 2, d, d);
                Color track = lightTaskbar ? Color.FromArgb(50, 13, 33, 51) : Color.FromArgb(70, 241, 247, 255);
                using (var rail = new Pen(track, stroke))
                    g.DrawEllipse(rail, bounds);
                if (percent > 0)
                {
                    using (var pen = new Pen(accent, stroke))
                    {
                        if (percent >= 100) g.DrawEllipse(pen, bounds);
                        else
                        {
                            pen.StartCap = pen.EndCap = LineCap.Round;
                            g.DrawArc(pen, bounds, -90f, 3.6f * percent);
                        }
                    }
                }
            }
            else if (!charging)
            {
                float line = (float)Math.Max(2, Math.Round(1.8f * s));
                using (var brush = new SolidBrush(accent))
                    FillRound(g, brush, new RectangleF((float)Math.Round(cx - line / 2), cy - size / 2, line, size), line / 2);
            }
            if (charging)
            {
                float r = appearance == Appearance.Ring ? size * 0.29f : size * 0.46f;
                using (var brush = new SolidBrush(accent))
                    g.FillPolygon(brush, new[] {
                        new PointF(cx + r * .36f, cy - r), new PointF(cx - r * .64f, cy + r * .15f),
                        new PointF(cx, cy + r * .15f), new PointF(cx - r * .36f, cy + r),
                        new PointF(cx + r * .64f, cy - r * .15f), new PointF(cx, cy - r * .15f) });
            }
        }

        private void DrawTextRun(Graphics g, string text, Font font, Color color,
            float x, float cy, SizeF extent, StringFormat format)
        {
            float left = (float)Math.Round(x);
            float top = (float)Math.Round(cy - extent.Height / 2f);
            if (!lightTaskbar)
            {
                using (var shadow = new SolidBrush(Color.FromArgb(88, 0, 0, 0)))
                    g.DrawString(text, font, shadow, left, top + 1, format);
            }
            using (var brush = new SolidBrush(color))
                g.DrawString(text, font, brush, left, top, format);
        }

        private void DrawReadout(Graphics g, float colX, float colW, float top, float rowH, float s,
            bool compact, string label, int percent, bool charging, bool battery, StringFormat format)
        {
            bool ring = appearance == Appearance.Ring;
            Font labelFont = compact ? labelFontC : labelFontN;
            Font digitFont = compact ? valueFontC : valueFontN;
            Font unitFont = compact ? unitFontC : unitFontN;
            float mid = (float)Math.Round(top + rowH / 2f);
            float size = (float)Math.Round((ring ? (compact ? 9f : 10.5f) : (compact ? 7f : 8f)) * s);
            float labelX = colX + (ring ? 15.5f : 6.5f) * s;
            float left = ring ? colX + 1.5f * s : colX + 2.5f * s - size / 2f;
            DrawIndicator(g, Accent(percent, battery, charging), percent, charging, left, mid, size, s);

            string digits = percent < 0 ? "–" : percent.ToString();
            SizeF labelSize = g.MeasureString(label, labelFont, PointF.Empty, format);
            SizeF digitSize = g.MeasureString(digits, digitFont, PointF.Empty, format);
            SizeF unitSize = g.MeasureString("%", unitFont, PointF.Empty, format);
            float unitX = colX + colW - 1.5f * s - unitSize.Width;
            float digitX = unitX - 0.6f * s - digitSize.Width;
            Color secondary = lightTaskbar ? Color.FromArgb(60, 71, 85) : Color.FromArgb(220, 228, 236);
            Color primary = lightTaskbar ? Color.FromArgb(20, 29, 42) : Color.White;
            // 低 DPI 和替代字体下也给 100% 留出空间。
            float room = digitX - s - labelX;
            if (room < labelSize.Width && room > 0)
            {
                using (var small = new Font(labelFont.FontFamily, labelFont.Size * room / labelSize.Width, labelFont.Style, GraphicsUnit.Pixel))
                    DrawTextRun(g, label, small, secondary, labelX, mid, g.MeasureString(label, small, PointF.Empty, format), format);
            }
            else DrawTextRun(g, label, labelFont, secondary, labelX, mid, labelSize, format);
            DrawTextRun(g, digits, digitFont, primary, digitX, mid - 0.8f * s, digitSize, format);
            if (percent >= 0) DrawTextRun(g, "%", unitFont, secondary, unitX, mid + 0.45f * s, unitSize, format);
        }

        private void DrawMeterRow(Graphics g, float colX, float colW, float top, float rowH, float pad, float s,
            bool compact, string label, int percent, bool charging, bool isBattery)
        {
            using (var format = StringFormat.GenericTypographic)
            {
                format.FormatFlags |= StringFormatFlags.NoWrap;
                if (appearance == Appearance.Classic)
                    DrawClassic(g, colX, colW, top, rowH, pad, s, compact, label, percent, charging, isBattery, format);
                else
                    DrawReadout(g, colX, colW, top, rowH, s, compact, label, percent, charging, isBattery, format);
            }
        }

        private void DrawClassic(Graphics g, float colX, float colW, float top, float rowH, float pad, float s,
            bool compact, string label, int percent, bool charging, bool isBattery, StringFormat format)
        {
            int value = percent < 0 ? 0 : percent;
            bool hasValue = percent >= 0;

            Font labelFont = compact ? labelFontC : labelFontN;
            Font valueFont = compact ? valueFontC : valueFontN;
            Font boltFont = compact ? boltFontC : boltFontN;

            float barHeight = (compact ? 1.5f : 1.8f) * s;
            float textGap = (compact ? 1.2f : 2.5f) * s;
            float textArea = rowH - barHeight - textGap;
            string valueText = hasValue ? value.ToString() + "%" : "--";

            Color valueColor;
            if (!hasValue) valueColor = Color.FromArgb(150, 150, 150);
            else if (isBattery) valueColor = BatteryColor(value, charging);
            else valueColor = LevelColor(value);
            Color labelColor = lightTaskbar ? Color.FromArgb(90, 96, 105) : Color.FromArgb(196, 202, 212);

            SizeF labelSize = g.MeasureString(label, labelFont, PointF.Empty, format);
            SizeF valueSize = g.MeasureString(valueText, valueFont, PointF.Empty, format);
            SizeF boltSize = charging ? g.MeasureString("\u26A1", boltFont, PointF.Empty, format) : SizeF.Empty;

            float labelY = top + (textArea - labelSize.Height) / 2f;
            float valueY = top + (textArea - valueSize.Height) / 2f;
            float boltGap = charging ? 1.5f * s : 0f;
            float boltX = colX + colW - pad - valueSize.Width - boltGap - boltSize.Width;

            using (var labelBrush = new SolidBrush(labelColor))
            using (var valueBrush = new SolidBrush(valueColor))
            {
                g.DrawString(label, labelFont, labelBrush, colX + pad, labelY, format);
                g.DrawString(valueText, valueFont, valueBrush, colX + colW - pad - valueSize.Width, valueY, format);
                if (charging)
                {
                    Color boltColor = lightTaskbar ? Color.FromArgb(180, 120, 0) : Color.FromArgb(250, 204, 21);
                    using (var boltBrush = new SolidBrush(boltColor))
                    {
                        g.DrawString("\u26A1", boltFont, boltBrush, boltX, top + (textArea - boltSize.Height) / 2f, format);
                    }
                }
            }

            // 底部细进度条
            float barY = top + rowH - barHeight - 0.5f * s;
            var track = new RectangleF(colX + pad, barY, colW - pad * 2, barHeight);
            using (var trackBrush = new SolidBrush(lightTaskbar ? Color.FromArgb(38, 0, 0, 0) : Color.FromArgb(48, 255, 255, 255)))
            {
                FillRound(g, trackBrush, track, barHeight / 2f);
            }
            if (hasValue && value > 0)
            {
                float fillWidth = Math.Max(barHeight, track.Width * value / 100f);
                var fill = new RectangleF(track.X, track.Y, fillWidth, track.Height);
                using (var fillBrush = new SolidBrush(valueColor))
                {
                    FillRound(g, fillBrush, fill, barHeight / 2f);
                }
            }
        }

        private static string FormatSpeed(double bytesPerSecond)
        {
            if (double.IsNaN(bytesPerSecond) || bytesPerSecond < 0) bytesPerSecond = 0;
            double k = bytesPerSecond / 1024.0;
            if (k < 1) return "0K";
            if (k < 1024) return Math.Round(k).ToString("0") + "K";
            double m = k / 1024.0;
            if (m < 10) return m.ToString("0.0") + "M";
            if (m < 1024) return Math.Round(m).ToString("0") + "M";
            double g2 = m / 1024.0;
            if (g2 < 10) return g2.ToString("0.0") + "G";
            return Math.Round(g2).ToString("0") + "G";
        }

        private void DrawNetworkRow(Graphics g, float colX, float colW, float top, float rowH, float pad, float s, bool compact)
        {
            using (var format = StringFormat.GenericTypographic)
                DrawNetworkSpeeds(g, colX, colW, top, rowH, pad, s, compact, format);
        }

        private void DrawNetworkSpeeds(Graphics g, float colX, float colW, float top, float rowH, float pad, float s, bool compact, StringFormat format)
        {
            format.FormatFlags |= StringFormatFlags.NoWrap;
            format.Alignment = StringAlignment.Near;

            string downText = "\u2193" + FormatSpeed(netDown);
            string upText = "\u2191" + FormatSpeed(netUp);

            Font font = compact ? netFontC : netFontN;
            float available = colW - pad * 2;
            SizeF dSize = g.MeasureString(downText, font, PointF.Empty, format);
            SizeF uSize = g.MeasureString(upText, font, PointF.Empty, format);
            float need = dSize.Width + uSize.Width + 2f * s;
            if (need > available && need > 0)
            {
                // 网速数字太长时等比缩字号，保证两个方向都放得下
                float newSize = Math.Max(6f * s, font.Size * available / need * 0.96f);
                using (var small = new Font(font.FontFamily, newSize, FontStyle.Regular, GraphicsUnit.Pixel))
                {
                    dSize = g.MeasureString(downText, small, PointF.Empty, format);
                    uSize = g.MeasureString(upText, small, PointF.Empty, format);
                    DrawNetPair(g, colX, colW, top, rowH, pad, s, compact, downText, upText, small, dSize, uSize, format);
                }
                return;
            }
            DrawNetPair(g, colX, colW, top, rowH, pad, s, compact, downText, upText, font, dSize, uSize, format);
        }

        private void DrawNetPair(Graphics g, float colX, float colW, float top, float rowH, float pad, float s, bool compact,
            string downText, string upText, Font font, SizeF dSize, SizeF uSize, StringFormat format)
        {
            if (appearance != Appearance.Classic)
            {
                float cy = top + rowH / 2;
                Color down = lightTaskbar ? Color.FromArgb(0, 113, 150) : Color.FromArgb(116, 218, 251);
                Color up = lightTaskbar ? Color.FromArgb(85, 61, 155) : Color.FromArgb(207, 189, 255);
                DrawTextRun(g, downText, font, down, colX + pad, cy, dSize, format);
                DrawTextRun(g, upText, font, up, colX + colW - pad - uSize.Width, cy, uSize, format);
                return;
            }
            float barHeight = (compact ? 1.5f : 1.8f) * s;
            float textGap = (compact ? 1.2f : 2.5f) * s;
            float textArea = rowH - barHeight - textGap;

            float downY = top + (textArea - dSize.Height) / 2f;
            float upY = top + (textArea - uSize.Height) / 2f;

            Color downColor = lightTaskbar ? Color.FromArgb(21, 128, 61) : Color.FromArgb(74, 222, 128);
            Color upColor = lightTaskbar ? Color.FromArgb(29, 78, 216) : Color.FromArgb(96, 165, 250);

            using (var downBrush = new SolidBrush(downColor))
            using (var upBrush = new SolidBrush(upColor))
            {
                g.DrawString(downText, font, downBrush, colX + pad, downY, format);
                g.DrawString(upText, font, upBrush, colX + colW - pad - uSize.Width, upY, format);
            }
        }

        private static void FillRound(Graphics g, Brush brush, RectangleF rect, float radius)
        {
            if (rect.Width <= 0 || rect.Height <= 0) return;
            float r = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2f);
            using (var path = new GraphicsPath())
            {
                if (r <= 0.01f)
                {
                    path.AddRectangle(rect);
                }
                else
                {
                    float d = r * 2f;
                    path.AddArc(rect.X, rect.Y, d, d, 180, 90);
                    path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
                    path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
                    path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
                    path.CloseFigure();
                }
                g.FillPath(brush, path);
            }
        }

        private void PushLayered(Bitmap bitmap, Rectangle target)
        {
            IntPtr screenDc = Native.GetDC(IntPtr.Zero);
            IntPtr memDc = Native.CreateCompatibleDC(screenDc);
            IntPtr hBitmap = bitmap.GetHbitmap(Color.FromArgb(0));
            IntPtr old = Native.SelectObject(memDc, hBitmap);
            try
            {
                var size = new Native.SIZE(bitmap.Width, bitmap.Height);
                var src = new Native.POINT(0, 0);
                var dst = new Native.POINT(target.X, target.Y);
                var blend = new Native.BLENDFUNCTION
                {
                    BlendOp = Native.AC_SRC_OVER,
                    BlendFlags = 0,
                    SourceConstantAlpha = 255,
                    AlphaFormat = Native.AC_SRC_ALPHA
                };
                Native.UpdateLayeredWindow(Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref blend, Native.ULW_ALPHA);
            }
            finally
            {
                Native.SelectObject(memDc, old);
                Native.DeleteObject(hBitmap);
                Native.DeleteDC(memDc);
                Native.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        private static bool OverTaskbar(Point pointer)
        {
            IntPtr main = Native.FindWindow("Shell_TrayWnd", null);
            Native.RECT bounds;
            if (main == IntPtr.Zero || !Native.GetWindowRect(main, out bounds) ||
                bounds.Right - bounds.Left <= bounds.Bottom - bounds.Top) return false;
            if (Rectangle.FromLTRB(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom).Contains(pointer)) return true;
            // 副屏任务栏同样可以作为释放目标，统一停靠到主屏通知区域。
            IntPtr other = IntPtr.Zero;
            while ((other = Native.FindWindowEx(IntPtr.Zero, other, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero)
            {
                if (Native.GetWindowRect(other, out bounds) &&
                    Rectangle.FromLTRB(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom).Contains(pointer)) return true;
            }
            return false;
        }

        private void BeginDrag(Point pointer)
        {
            if (dragTimer.Enabled || lastRect.IsEmpty) return;
            dragStart = dragPoint = pointer;
            grabX = Math.Max(0f, Math.Min(1f, (pointer.X - lastRect.X) / (float)lastRect.Width));
            grabY = Math.Max(0f, Math.Min(1f, (pointer.Y - lastRect.Y) / (float)lastRect.Height));
            Capture = true;
            dragTimer.Start();
        }

        private void DragTo(Point pointer)
        {
            if (!dragTimer.Enabled || pointer == dragPoint) return;
            if (!dragging)
            {
                // 忽略按下和双击时手指的轻微抖动。
                Size threshold = SystemInformation.DragSize;
                if (Math.Abs(pointer.X - dragStart.X) < Math.Max(4, threshold.Width / 2) &&
                    Math.Abs(pointer.Y - dragStart.Y) < Math.Max(4, threshold.Height / 2)) return;
                dragging = true;
            }
            dragPoint = pointer;
            UpdatePlacement();
        }

        private void FinishDrag(Point pointer, bool cancel)
        {
            if (!dragTimer.Enabled) return;
            if (!cancel) DragTo(pointer);
            dragTimer.Stop();
            if (Capture) Capture = false;
            if (!dragging) return;
            dragging = false;
            if (cancel)
            {
                UpdatePlacement();
                return;
            }
            // 只看释放点，不因悬浮窗边缘碰到任务栏就误吸附。
            bool dock = OverTaskbar(pointer);
            if (!dock) floatingPosition = lastRect.Location;
            SetFloating(!dock);
        }

        private static bool LeftButtonDown()
        {
            return (Native.GetAsyncKeyState(SystemInformation.MouseButtonsSwapped ? 2 : 1) & 0x8000) != 0;
        }

        private void OnDragTimer(object sender, EventArgs e)
        {
            // WS_EX_NOACTIVATE 窗口可能收不到窗口外的鼠标消息。仅在左键按住期间补查。
            Point pointer = Cursor.Position;
            if (LeftButtonDown()) DragTo(pointer);
            else FinishDrag(pointer, false);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) BeginDrag(PointToScreen(e.Location));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragTimer.Enabled) DragTo(PointToScreen(e.Location));
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (dragTimer.Enabled && !Capture)
                FinishDrag(Cursor.Position, LeftButtonDown());
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left) FinishDrag(PointToScreen(e.Location), false);
            if (e.Button == MouseButtons.Right && !dragTimer.Enabled) ShowMenu();
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left && !dragging) StartTaskManager();
        }

        private string PositionAction
        {
            get { return floating ? "返回任务栏" : "悬浮置顶"; }
        }

        private void SetFloating(bool enabledState)
        {
            keepMenuOpen = false;
            floating = enabledState;
            if (positionItem != null) positionItem.Text = PositionAction;
            if (IsHandleCreated) UpdatePlacement();
            SaveSettings();
        }

        /// <summary>
        /// 菜单只创建一次、全程复用（不要每次 new 再在 Closed 里 Dispose：
        /// 菜单关闭时 WinForms 仍在收尾，同步 Dispose 会让后续代码访问已释放的
        /// ContextMenuStrip，弹出「无法访问已释放的对象」异常对话框）。
        /// </summary>
        private void EnsureMenu()
        {
            if (menu == null)
            {
                menu = new ContextMenuStrip();
                menu.Font = new Font("Microsoft YaHei UI", 9f);
                menu.ShowImageMargin = true;

                positionItem = new ToolStripMenuItem(PositionAction);
                positionItem.Click += delegate { SetFloating(!floating); };
                menu.Items.Add(positionItem);
                menu.Items.Add(new ToolStripSeparator());

                var header = new ToolStripMenuItem("显示项目");
                header.Enabled = false;
                menu.Items.Add(header);

                foreach (MetricKind kind in AllMetrics)
                {
                    var item = new ToolStripMenuItem(MenuLabelFor(kind));
                    metricMenuItems[kind] = item;
                    menu.Items.Add(item);
                }

                menu.Items.Add(new ToolStripSeparator());

                var styles = new ToolStripMenuItem("显示样式");
                string[] labels = { "圆环", "极简", "经典" };
                for (int i = 0; i < labels.Length; i++)
                {
                    Appearance choice = (Appearance)i;
                    var option = new ToolStripMenuItem(labels[i]);
                    option.Checked = appearance == choice;
                    option.Click += delegate { SetAppearance(choice); };
                    styles.DropDownItems.Add(option);
                    styleItems.Add(option);
                }
                menu.Items.Add(styles);
                autoStartItem = new ToolStripMenuItem("开机自启动");

                var taskMgrItem = new ToolStripMenuItem("打开任务管理器");
                taskMgrItem.Click += delegate { StartTaskManager(); };

                var exitItem = new ToolStripMenuItem("退出");
                exitItem.Click += delegate { Application.Exit(); };

                menu.Items.Add(autoStartItem);
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add(taskMgrItem);
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add(exitItem);

                // 勾选显示项时菜单保持展开，方便连续勾几项。
                // 实测 .NET 4.8 的事件顺序：ItemClicked → Closing → Closed → Click → MouseUp。
                // 所以「要不要保持展开」在 ItemClicked 里决定、在 Closing 里取消关闭，
                // 动作也放在 ItemClicked 里做（若取消关闭，Click 不会再触发）。
                menu.ItemClicked += delegate(object s, ToolStripItemClickedEventArgs ev)
                {
                    ToolStripItem clicked = ev.ClickedItem;
                    if (clicked == null) return;
                    keepMenuOpen = false;
                    foreach (KeyValuePair<MetricKind, ToolStripMenuItem> kv in metricMenuItems)
                    {
                        if (ReferenceEquals(kv.Value, clicked))
                        {
                            keepMenuOpen = true;
                            ToggleMetric(kv.Key);
                            return;
                        }
                    }
                    if (ReferenceEquals(clicked, autoStartItem))
                    {
                        keepMenuOpen = true;
                        ToggleAutoStart();
                    }
                };

                menu.Closing += delegate(object sender, ToolStripDropDownClosingEventArgs e)
                {
                    if (e.CloseReason == ToolStripDropDownCloseReason.ItemClicked && keepMenuOpen)
                    {
                        e.Cancel = true;
                        return;
                    }
                    keepMenuOpen = false;
                };

                // 兜底：万一某场景下 e.Cancel 没生效、菜单还是关了，就按原位置再弹出来
                menu.Closed += delegate
                {
                    if (!keepMenuOpen) return;
                    keepMenuOpen = false;
                    try
                    {
                        BeginInvoke(new MethodInvoker(delegate
                        {
                            if (!IsDisposed && menu != null) ShowMenuAt(menuAnchor);
                        }));
                    }
                    catch { }
                };
            }
        }

        private void ShowMenu()
        {
            EnsureMenu();
            autoStartItem.Checked = IsAutoStartEnabled();
            foreach (KeyValuePair<MetricKind, ToolStripMenuItem> kv in metricMenuItems)
            {
                kv.Value.Checked = enabled.Contains(kv.Key);
                kv.Value.Text = MenuLabelFor(kv.Key);
            }
            if (menu.Visible) return;

            menuAnchor = Cursor.Position;
            try { menu.Show(menuAnchor); }
            catch { }
        }

        private void SetAppearance(Appearance choice)
        {
            keepMenuOpen = false;
            if (choice == appearance) return;
            appearance = choice;
            for (int i = 0; i < styleItems.Count; i++)
                styleItems[i].Checked = (int)choice == i;
            CreateFonts();
            SaveSettings();
            if (IsHandleCreated) UpdatePlacement();
        }

        private void ToggleAutoStart()
        {
            bool enable = !IsAutoStartEnabled();
            SetAutoStart(enable);
            autoStartItem.Checked = enable;
        }

        private void ShowMenuAt(Point anchor)
        {
            if (menu == null || menu.Visible) return;
            autoStartItem.Checked = IsAutoStartEnabled();
            foreach (KeyValuePair<MetricKind, ToolStripMenuItem> kv in metricMenuItems)
            {
                kv.Value.Checked = enabled.Contains(kv.Key);
                kv.Value.Text = MenuLabelFor(kv.Key);
            }
            try { menu.Show(anchor); }
            catch { }
        }

        private string MenuLabelFor(MetricKind kind)
        {
            switch (kind)
            {
                case MetricKind.Cpu: return "CPU";
                case MetricKind.Memory: return "内存";
                case MetricKind.Disk: return "磁盘 (" + diskRoot + ")";
                case MetricKind.Network: return "网速 (下载 / 上传)";
                case MetricKind.Battery: return "电池";
            }
            return kind.ToString();
        }

        private void ToggleMetric(MetricKind kind)
        {
            bool wasOn = enabled.Contains(kind);
            if (wasOn)
            {
                if (enabled.Count <= 1)
                {
                    // 至少保留一项，否则窗口就没内容了
                    keepMenuOpen = true;
                    return;
                }
                enabled.Remove(kind);
            }
            else
            {
                enabled.Add(kind);
                SortEnabled();
            }
            keepMenuOpen = true;

            ToolStripMenuItem item;
            if (metricMenuItems.TryGetValue(kind, out item)) item.Checked = enabled.Contains(kind);

            SaveSettings();
            RefreshSample();
            RefreshLightTheme(true);
            UpdatePlacement();
        }

        private string SettingsPath
        {
            get
            {
                string dir = System.IO.Path.GetDirectoryName(Application.ExecutablePath);
                return System.IO.Path.Combine(dir, SettingsFileName);
            }
        }

        private void SortEnabled()
        {
            enabled.Sort(delegate(MetricKind a, MetricKind b) { return ((int)a).CompareTo((int)b); });
        }

        private void LoadSettings()
        {
            var loaded = new List<MetricKind>();
            floating = false;
            floatingPosition = null;
            try
            {
                string path = SettingsPath;
                if (System.IO.File.Exists(path))
                {
                    foreach (string raw in System.IO.File.ReadAllLines(path))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                        string v = line.Substring(eq + 1).Trim();
                        if (k == "mode")
                        {
                            floating = v.Equals("floating", StringComparison.OrdinalIgnoreCase);
                            continue;
                        }
                        if (k == "float_position")
                        {
                            string[] xy = v.Split(',');
                            int x, y;
                            if (xy.Length == 2 && int.TryParse(xy[0], out x) && int.TryParse(xy[1], out y))
                                floatingPosition = new Point(x, y);
                            continue;
                        }
                        if (k == "style")
                        {
                            if (v.Equals("minimal", StringComparison.OrdinalIgnoreCase)) appearance = Appearance.Minimal;
                            else if (v.Equals("classic", StringComparison.OrdinalIgnoreCase)) appearance = Appearance.Classic;
                            else appearance = Appearance.Ring;
                            continue;
                        }
                        if (k != "items") continue;
                        foreach (string token in v.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            int idx = Array.IndexOf(MetricTokens, token.Trim().ToLowerInvariant());
                            if (idx >= 0)
                            {
                                var kind = (MetricKind)idx;
                                if (!loaded.Contains(kind)) loaded.Add(kind);
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { Log.Write("load settings failed: " + ex.Message); }

            if (loaded.Count == 0)
            {
                loaded.Add(MetricKind.Cpu);
                loaded.Add(MetricKind.Memory);
            }
            enabled.Clear();
            enabled.AddRange(loaded);
            SortEnabled();
        }

        private void SaveSettings()
        {
            try
            {
                var tokens = new List<string>();
                foreach (MetricKind kind in enabled) tokens.Add(MetricTokens[(int)kind]);
                string text = "# TaskbarSysMon 显示项目：cpu, mem, disk, net, battery\r\n" +
                              "items=" + string.Join(",", tokens.ToArray()) + "\r\n" +
                              "style=" + appearance.ToString().ToLowerInvariant() + "\r\n" +
                              "mode=" + (floating ? "floating" : "taskbar") + "\r\n";
                if (floatingPosition.HasValue)
                    text += "float_position=" + floatingPosition.Value.X + "," + floatingPosition.Value.Y + "\r\n";
                System.IO.File.WriteAllText(SettingsPath, text, new UTF8Encoding(true));
            }
            catch (Exception ex) { Log.Write("save settings failed: " + ex.Message); }
        }

        private static void StartTaskManager()
        {
            try
            {
                var psi = new ProcessStartInfo("taskmgr.exe");
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch { }
        }

        private static bool IsAutoStartEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(StartupKey))
                {
                    if (key == null) return false;
                    object value = key.GetValue(StartupValue);
                    string text = value as string;
                    if (string.IsNullOrEmpty(text)) return false;
                    return string.Equals(text.Trim('"'), Application.ExecutablePath, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch { return false; }
        }

        private static void SetAutoStart(bool enable)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(StartupKey, true))
                {
                    if (key == null) return;
                    if (enable) key.SetValue(StartupValue, "\"" + Application.ExecutablePath + "\"");
                    else key.DeleteValue(StartupValue, false);
                }
            }
            catch { }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Stop();
                timer.Dispose();
                dragTimer.Stop();
                dragTimer.Dispose();
                DisposeFonts();
                if (menu != null) menu.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
