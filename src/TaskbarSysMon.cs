// TaskbarSysMon - 任务栏极窄 CPU / 内存 监视器
// 透明图层窗口，贴在通知区域左侧空白处，随任务栏自动定位/隐藏。
// 编译: csc /target:winexe ...

using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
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

    internal sealed class MonitorForm : Form
    {
        // 逻辑尺寸（96 DPI 下的像素），实际按系统缩放放大
        private const int LogicalWidth = 56;
        private const int LogicalHeight = 36;

        private const string StartupKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string StartupValue = "TaskbarSysMon";

        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        private Font labelFont;
        private Font valueFont;
        private int dpi = 96;

        private int cpuPercent = -1;
        private int memPercent = -1;
        private ulong lastIdle, lastKernel, lastUser;
        private bool hasSample;

        private Rectangle lastRect = Rectangle.Empty;
        private bool shown;
        private int lastCpu = int.MinValue;
        private int lastMem = int.MinValue;
        private bool lightTaskbar;
        private bool loggedGeometry;
        private DateTime lightChecked = DateTime.MinValue;

        private ContextMenuStrip menu;
        private ToolStripMenuItem autoStartItem;

        public MonitorForm()
        {
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Bounds = new Rectangle(-20000, -20000, LogicalWidth, LogicalHeight);
            Text = "TaskbarSysMon";
            SetStyle(ControlStyles.Opaque | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);

            timer.Interval = 1000;
            timer.Tick += OnTick;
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
            Log.Write("start dpi=" + dpi + " show=[" + ShowInTaskbar + "]");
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
            if (labelFont != null) labelFont.Dispose();
            if (valueFont != null) valueFont.Dispose();
            float s = dpi / 96f;
            labelFont = CreateFont("Microsoft YaHei UI", 8.1f * s, FontStyle.Regular);
            valueFont = CreateFont("Segoe UI Semibold", 10.6f * s, FontStyle.Regular);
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

        private void UpdatePlacement()
        {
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
            int width = (int)Math.Round(LogicalWidth * s);
            int height = (int)Math.Round(LogicalHeight * s);
            int right = tray.Left - (int)Math.Round(6 * s);
            int x = right - width;
            int y = bar.Top + (bar.Bottom - bar.Top - height) / 2;

            var target = new Rectangle(x, y, width, height);
            bool valuesChanged = cpuPercent != lastCpu || memPercent != lastMem;
            bool needsRepaint = !shown || target != lastRect || lastRect == Rectangle.Empty || valuesChanged;

            if (!shown)
            {
                Native.ShowWindow(Handle, Native.SW_SHOWNOACTIVATE);
                Log.Write("show at " + x + "," + y + " " + width + "x" + height);
                shown = true;
                needsRepaint = true;
            }

            // 每秒重新置顶：explorer 有时会把自己的任务栏重新提到最上层
            Native.SetWindowPos(Handle, new IntPtr(-1), x, y, width, height, 0x0010); // HWND_TOPMOST | SWP_NOACTIVATE

            lastRect = target;
            if (needsRepaint)
            {
                lastCpu = cpuPercent;
                lastMem = memPercent;
                Render(target);
            }
        }

        private void HideWidget()
        {
            if (!shown) return;
            Native.ShowWindow(Handle, Native.SW_HIDE);
            shown = false;
        }

        private static bool TaskbarExposed(IntPtr shell, Native.RECT tray)
        {
            // 取通知区域中心点：若最上层窗口不是任务栏（全屏应用、任务栏自动隐藏），就隐藏自己
            var probe = new Native.POINT(tray.Left + (tray.Right - tray.Left) / 2,
                                         tray.Top + (tray.Bottom - tray.Top) / 2);
            IntPtr hit = Native.WindowFromPoint(probe);
            if (hit == IntPtr.Zero) return false;
            return Native.GetAncestor(hit, Native.GA_ROOT) == shell;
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

        private void Render(Rectangle target)
        {
            float s = DpiScale;
            int w = target.Width;
            int h = target.Height;

            using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                // 全窗口铺一层 alpha=1 的底色：肉眼不可见，但让整块区域都能接收鼠标
                // （分层窗口 alpha=0 处默认穿透，右键菜单就点不到了）
                using (var hitBrush = new SolidBrush(Color.FromArgb(1, 255, 255, 255)))
                {
                    g.FillRectangle(hitBrush, 0, 0, w, h);
                }

                float pad = 2.5f * s;
                float rowHeight = h / 2f;
                DrawRow(g, 0f, rowHeight, pad, "CPU", cpuPercent, s);
                DrawRow(g, rowHeight, rowHeight, pad, "内存", memPercent, s);

                PushLayered(bmp, target);
            }
        }

        private void DrawRow(Graphics g, float top, float rowHeight, float pad, string label, int percent, float s)
        {
            int value = percent < 0 ? 0 : percent;
            bool hasValue = percent >= 0;

            var format = (StringFormat)StringFormat.GenericTypographic.Clone();
            format.FormatFlags |= StringFormatFlags.NoWrap;
            format.Alignment = StringAlignment.Near;

            float barHeight = Math.Max(1.5f, 1.8f * s);
            float textArea = rowHeight - barHeight - 2.5f * s;
            string valueText = hasValue ? value.ToString() + "%" : "--";

            Color valueColor = hasValue ? LevelColor(value) : Color.FromArgb(150, 150, 150);
            Color labelColor = lightTaskbar ? Color.FromArgb(90, 96, 105) : Color.FromArgb(196, 202, 212);

            SizeF labelSize = hasValue ? g.MeasureString(label, labelFont, PointF.Empty, format) : SizeF.Empty;
            SizeF valueSize = g.MeasureString(valueText, valueFont, PointF.Empty, format);

            float labelY = top + (textArea - labelSize.Height) / 2f;
            float valueY = top + (textArea - valueSize.Height) / 2f;

            using (var labelBrush = new SolidBrush(labelColor))
            using (var valueBrush = new SolidBrush(valueColor))
            {
                g.DrawString(label, labelFont, labelBrush, pad, labelY, format);
                g.DrawString(valueText, valueFont, valueBrush, g.VisibleClipBounds.Width - pad - valueSize.Width, valueY, format);
            }

            // 底部细进度条
            float barY = top + rowHeight - barHeight - 0.5f * s;
            var track = new RectangleF(pad, barY, g.VisibleClipBounds.Width - pad * 2, barHeight);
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

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Right) ShowMenu();
        }

        protected override void OnDoubleClick(EventArgs e)
        {
            base.OnDoubleClick(e);
            StartTaskManager();
        }

        /// <summary>
        /// 菜单只创建一次、全程复用（不要每次 new 再在 Closed 里 Dispose：
        /// 菜单关闭时 WinForms 仍在收尾，同步 Dispose 会让后续代码访问已释放的
        /// ContextMenuStrip，弹出「无法访问已释放的对象」异常对话框）。
        /// </summary>
        private void ShowMenu()
        {
            if (menu == null)
            {
                menu = new ContextMenuStrip();
                menu.Font = new Font("Microsoft YaHei UI", 9f);
                menu.ShowImageMargin = false;

                autoStartItem = new ToolStripMenuItem("开机自启动");
                autoStartItem.Click += delegate
                {
                    bool enable = !IsAutoStartEnabled();
                    SetAutoStart(enable);
                    autoStartItem.Checked = enable;
                };

                var taskMgrItem = new ToolStripMenuItem("打开任务管理器");
                taskMgrItem.Click += delegate { StartTaskManager(); };

                var exitItem = new ToolStripMenuItem("退出");
                exitItem.Click += delegate { Application.Exit(); };

                menu.Items.Add(autoStartItem);
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add(taskMgrItem);
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add(exitItem);
            }

            autoStartItem.Checked = IsAutoStartEnabled();
            if (menu.Visible) return;

            try { menu.Show(Cursor.Position); }
            catch { }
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
                if (labelFont != null) labelFont.Dispose();
                if (valueFont != null) valueFont.Dispose();
                if (menu != null) menu.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
