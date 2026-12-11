using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

[assembly: AssemblyTitle("WindowVanisher")]
[assembly: AssemblyProduct("WindowVanisher 窗口隐身器")]
[assembly: AssemblyDescription("把任意窗口移出屏幕之外并隐藏其任务栏按钮")]
[assembly: AssemblyCopyright("Copyright (C) 2026 Jun.li")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

namespace WindowVanisher
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    #region Win32

    static class Native
    {
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_APPWINDOW = 0x00040000;

        public const int SW_HIDE = 0;
        public const int SW_SHOWNA = 8;
        public const int SW_RESTORE = 9;
        public const int SW_MINIMIZE = 6;
        public const int SW_MAXIMIZE = 3;

        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_NOOWNERZORDER = 0x0200;

        public const int GA_ROOT = 2;

        public const int WH_MOUSE_LL = 14;
        public const int WH_KEYBOARD_LL = 13;
        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_SYSKEYDOWN = 0x0104;
        public const int VK_ESCAPE = 0x1B;

        public const int DWMWA_CLOAKED = 14;

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public int mouseData;
            public int flags;
            public int time;
            public IntPtr dwExtraInfo;
        }

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        public delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr hWnd);
        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")]
        public static extern bool IsZoomed(IntPtr hWnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowTextW(IntPtr hWnd, StringBuilder sb, int maxCount);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowTextLengthW(IntPtr hWnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassNameW(IntPtr hWnd, StringBuilder sb, int maxCount);
        [DllImport("user32.dll")]
        public static extern int GetWindowThreadProcessId(IntPtr hWnd, out int pid);
        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr hWnd, int index);
        [DllImport("user32.dll")]
        public static extern int SetWindowLong(IntPtr hWnd, int index, int newLong);
        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
            int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int cmd);
        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
        [DllImport("user32.dll")]
        public static extern IntPtr WindowFromPoint(POINT pt);
        [DllImport("user32.dll")]
        public static extern IntPtr GetAncestor(IntPtr hWnd, int flags);
        [DllImport("user32.dll")]
        public static extern bool GetCursorPos(out POINT pt);
        [DllImport("user32.dll")]
        public static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint threadId);
        [DllImport("user32.dll")]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr GetModuleHandleW(string moduleName);
        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SendMessageW(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();
        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hWnd, int attr, out int value, int size);

        public static string GetWindowTextSafe(IntPtr hWnd)
        {
            int len = GetWindowTextLengthW(hWnd);
            if (len <= 0) return string.Empty;
            StringBuilder sb = new StringBuilder(len + 2);
            GetWindowTextW(hWnd, sb, sb.Capacity);
            return sb.ToString();
        }

        public static string GetClassNameSafe(IntPtr hWnd)
        {
            StringBuilder sb = new StringBuilder(256);
            GetClassNameW(hWnd, sb, sb.Capacity);
            return sb.ToString();
        }

        public static bool IsCloaked(IntPtr hWnd)
        {
            try
            {
                int cloaked;
                int hr = DwmGetWindowAttribute(hWnd, DWMWA_CLOAKED, out cloaked, sizeof(int));
                return hr == 0 && cloaked != 0;
            }
            catch { return false; }
        }
    }

    #endregion

    #region Models

    class WinItem
    {
        public IntPtr Handle;
        public string Title;
        public string Sub;
        public bool Vanished;

        public override string ToString() { return Title; }
    }

    class SavedState
    {
        public Native.RECT Rect;
        public int ExStyle;
        public bool WasMinimized;
        public bool WasMaximized;
        public string Title;
    }

    #endregion

    #region RoundButton

    class RoundButton : Control
    {
        public int Radius = 8;
        public Color FillColor = Color.White;
        public Color HoverColor = Color.FromArgb(240, 243, 249);
        public Color PressColor = Color.FromArgb(228, 233, 241);
        public Color TextColor = Color.FromArgb(40, 48, 64);
        public Color BorderColor = Color.Transparent;
        public bool Bold = false;

        bool _hover, _press;

        public RoundButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = new Font("Microsoft YaHei UI", 9.5f);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _press = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _press = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _press = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color fill = !Enabled ? Color.FromArgb(238, 241, 246)
                        : _press ? PressColor
                        : _hover ? HoverColor
                        : FillColor;
            Color text = !Enabled ? Color.FromArgb(175, 183, 196) : TextColor;

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Geo.Round(r, Radius))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                if (BorderColor.A > 0)
                {
                    using (Pen p = new Pen(BorderColor)) g.DrawPath(p, path);
                }
            }

            using (Font f = Bold ? new Font(Font, FontStyle.Bold) : new Font(Font, Font.Style))
            {
                TextRenderer.DrawText(g, Text, f, r, text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            }
        }
    }

    #endregion

    #region Geo

    class BufferedPanel : Panel
    {
        public BufferedPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw, true);
        }
    }

    static class Geo
    {
        public static GraphicsPath Round(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            if (radius <= 0 || r.Width <= 0 || r.Height <= 0)
            {
                p.AddRectangle(r);
                return p;
            }
            int d = radius * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    #endregion

    #region Picker

    class PickerForm : Form
    {
        public IntPtr Picked = IntPtr.Zero;

        IntPtr _hover = IntPtr.Zero;
        Timer _timer;
        IntPtr _mouseHook = IntPtr.Zero;
        IntPtr _keyHook = IntPtr.Zero;
        Native.HookProc _mouseProc;
        Native.HookProc _keyProc;
        bool _done;
        DateTime _started;

        static readonly Color Accent = Color.FromArgb(47, 91, 224);

        public PickerForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Bounds = SystemInformation.VirtualScreen;
            BackColor = Color.FromArgb(255, 0, 255);
            TransparencyKey = Color.FromArgb(255, 0, 255);
            Cursor = Cursors.Cross;
            DoubleBuffered = true;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000020;   // WS_EX_TRANSPARENT
                cp.ExStyle |= 0x00000080;   // WS_EX_TOOLWINDOW
                cp.ExStyle |= 0x08000000;   // WS_EX_NOACTIVATE
                return cp;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _started = DateTime.Now;
            _mouseProc = MouseHookProc;
            _keyProc = KeyHookProc;
            _mouseHook = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, _mouseProc, Native.GetModuleHandleW(null), 0);
            _keyHook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, _keyProc, Native.GetModuleHandleW(null), 0);

            _timer = new Timer();
            _timer.Interval = 30;
            _timer.Tick += delegate
            {
                if ((DateTime.Now - _started).TotalSeconds > 60) { Finish(true); return; }
                Native.POINT pt;
                Native.GetCursorPos(out pt);
                IntPtr h = Native.GetAncestor(Native.WindowFromPoint(pt), Native.GA_ROOT);
                if (h == Handle) h = IntPtr.Zero;
                if (h != _hover) { _hover = h; Invalidate(); }
            };
            _timer.Start();
        }

        IntPtr MouseHookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && wParam.ToInt32() == Native.WM_LBUTTONDOWN)
            {
                try
                {
                    Native.MSLLHOOKSTRUCT info = (Native.MSLLHOOKSTRUCT)
                        Marshal.PtrToStructure(lParam, typeof(Native.MSLLHOOKSTRUCT));
                    IntPtr h = Native.GetAncestor(Native.WindowFromPoint(info.pt), Native.GA_ROOT);
                    if (h != IntPtr.Zero && h != Handle)
                    {
                        Picked = h;
                        try { BeginInvoke(new MethodInvoker(delegate { Finish(false); })); }
                        catch { Finish(false); }
                    }
                }
                catch { }
                return (IntPtr)1;   // 吞掉这次点击，避免误触目标窗口
            }
            return Native.CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
        }

        IntPtr KeyHookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == Native.WM_KEYDOWN || msg == Native.WM_SYSKEYDOWN)
                {
                    int vk = Marshal.ReadInt32(lParam);
                    if (vk == Native.VK_ESCAPE)
                    {
                        Picked = IntPtr.Zero;
                        try { BeginInvoke(new MethodInvoker(delegate { Finish(true); })); }
                        catch { Finish(true); }
                        return (IntPtr)1;
                    }
                }
            }
            return Native.CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
        }

        void Unhook()
        {
            try
            {
                if (_mouseHook != IntPtr.Zero) { Native.UnhookWindowsHookEx(_mouseHook); _mouseHook = IntPtr.Zero; }
                if (_keyHook != IntPtr.Zero) { Native.UnhookWindowsHookEx(_keyHook); _keyHook = IntPtr.Zero; }
            }
            catch { }
        }

        void Finish(bool cancelled)
        {
            if (_done) return;
            _done = true;
            if (cancelled) Picked = IntPtr.Zero;
            try { if (_timer != null) _timer.Stop(); }
            catch { }
            Unhook();
            try { Close(); }
            catch { }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            Unhook();
            base.OnFormClosed(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (_hover != IntPtr.Zero && Native.IsWindow(_hover))
            {
                Native.RECT r;
                if (Native.GetWindowRect(_hover, out r))
                {
                    int x = r.Left - Left;
                    int y = r.Top - Top;
                    int w = r.Right - r.Left;
                    int h = r.Bottom - r.Top;
                    if (w > 0 && h > 0)
                    {
                        Rectangle box = new Rectangle(x, y, w, h);
                        using (Pen p = new Pen(Color.FromArgb(70, Accent), 4))
                            g.DrawRectangle(p, box);
                        using (Pen p2 = new Pen(Accent, 2))
                            g.DrawRectangle(p2, box);

                        string title = Native.GetWindowTextSafe(_hover);
                        if (title.Length > 40) title = title.Substring(0, 40) + "…";
                        if (title.Length == 0) title = "(无标题窗口)";
                        using (Font f = new Font("Microsoft YaHei UI", 9f))
                        {
                            Size ts = TextRenderer.MeasureText(title, f);
                            Rectangle tag = new Rectangle(x, y - 30, ts.Width + 20, 26);
                            if (tag.Y < 0) tag.Y = y + 6;
                            using (GraphicsPath path = Geo.Round(tag, 6))
                            {
                                using (SolidBrush b = new SolidBrush(Accent)) g.FillPath(b, path);
                            }
                            TextRenderer.DrawText(g, title, f, tag, Color.White,
                                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                        }
                    }
                }
            }

            string hint = "移动鼠标到目标窗口，单击选中　·　Esc 取消";
            using (Font f = new Font("Microsoft YaHei UI", 10f))
            {
                Size ts = TextRenderer.MeasureText(hint, f);
                Rectangle tag = new Rectangle((Width - ts.Width - 44) / 2, 40, ts.Width + 44, 42);
                using (GraphicsPath path = Geo.Round(tag, 10))
                {
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(240, 25, 32, 48))) g.FillPath(b, path);
                }
                TextRenderer.DrawText(g, hint, f, tag, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
    }

    #endregion

    #region MainForm

    class MainForm : Form
    {
        static readonly Color Accent = Color.FromArgb(47, 91, 224);
        static readonly Color Accent2 = Color.FromArgb(76, 124, 247);
        static readonly Color PageBg = Color.FromArgb(245, 247, 251);
        static readonly Color TextMain = Color.FromArgb(27, 34, 51);
        static readonly Color TextSub = Color.FromArgb(128, 138, 154);
        static readonly Color LineColor = Color.FromArgb(226, 231, 240);

        Panel header;
        Panel searchBox;
        TextBox txtFilter;
        Label lblPlaceholder;
        ListBox list;
        Panel listCard;
        RoundButton btnRefresh, btnPick, btnVanish, btnRestore, btnAll;
        Label lblStatus, lblHint;
        CheckBox chkRestore;

        readonly List<WinItem> _items = new List<WinItem>();
        readonly Dictionary<IntPtr, SavedState> _vanished = new Dictionary<IntPtr, SavedState>();
        PickerForm _picker;
        NotifyIcon _tray;
        Icon _appIcon;
        bool _balloonShown;
        bool _binding;
        Rectangle _closeRect, _minRect;

        Font _fontTitle, _fontSub, _fontItem;

        public MainForm()
        {
            Text = "窗口隐身器";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(620, 608);
            BackColor = PageBg;
            Font = new Font("Microsoft YaHei UI", 9f);
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            KeyPreview = true;

            _fontTitle = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold);
            _fontSub = new Font("Microsoft YaHei UI", 8.5f);
            _fontItem = new Font("Microsoft YaHei UI", 9f);

            BuildUi();
            BuildTray();
            RefreshList();
            UpdatePlaceholder();
        }

        void UpdatePlaceholder()
        {
            if (lblPlaceholder == null) return;
            lblPlaceholder.Visible = txtFilter.Text.Length == 0 && !txtFilter.Focused;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x00020000;   // CS_DROPSHADOW
                return cp;
            }
        }

        void BuildUi()
        {
            // ---------- 顶栏 ----------
            header = new BufferedPanel();
            header.Bounds = new Rectangle(0, 0, 620, 76);
            header.Paint += Header_Paint;
            header.MouseDown += Header_MouseDown;
            header.MouseMove += Header_MouseMove;
            header.MouseLeave += delegate { header.Cursor = Cursors.Default; };
            Controls.Add(header);

            _closeRect = new Rectangle(620 - 46, 14, 32, 32);
            _minRect = new Rectangle(620 - 86, 14, 32, 32);

            // ---------- 搜索框 ----------
            searchBox = new BufferedPanel();
            searchBox.Bounds = new Rectangle(16, 92, 380, 32);
            searchBox.BackColor = Color.White;
            searchBox.Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(0, 0, searchBox.Width - 1, searchBox.Height - 1);
                using (GraphicsPath p = Geo.Round(r, 8))
                {
                    using (Pen pen = new Pen(LineColor)) e.Graphics.DrawPath(pen, p);
                }
            };
            Controls.Add(searchBox);

            txtFilter = new TextBox();
            txtFilter.BorderStyle = BorderStyle.None;
            txtFilter.Font = new Font("Microsoft YaHei UI", 9.5f);
            txtFilter.ForeColor = TextMain;
            txtFilter.BackColor = Color.White;
            txtFilter.Bounds = new Rectangle(12, 8, 356, 20);
            txtFilter.TextChanged += delegate
            {
                UpdatePlaceholder();
                BindList();
            };
            txtFilter.GotFocus += delegate { UpdatePlaceholder(); };
            txtFilter.LostFocus += delegate { UpdatePlaceholder(); };
            searchBox.Controls.Add(txtFilter);

            lblPlaceholder = new Label();
            lblPlaceholder.Text = "筛选窗口标题 / 进程名…";
            lblPlaceholder.Font = new Font("Microsoft YaHei UI", 9f);
            lblPlaceholder.ForeColor = Color.FromArgb(170, 178, 192);
            lblPlaceholder.BackColor = Color.White;
            lblPlaceholder.Bounds = new Rectangle(13, 9, 350, 18);
            lblPlaceholder.TextAlign = ContentAlignment.MiddleLeft;
            lblPlaceholder.Cursor = Cursors.IBeam;
            lblPlaceholder.Click += delegate { txtFilter.Focus(); };
            searchBox.Controls.Add(lblPlaceholder);
            lblPlaceholder.BringToFront();

            // ---------- 按钮：刷新 / 拾取 ----------
            btnRefresh = MakeButton("刷新", 406, 92, 84, 32);
            btnRefresh.FillColor = Color.White;
            btnRefresh.BorderColor = LineColor;
            btnRefresh.Click += delegate { RefreshList(); };

            btnPick = MakeButton("◎ 拾取窗口", 498, 92, 106, 32);
            btnPick.FillColor = Color.FromArgb(232, 238, 254);
            btnPick.HoverColor = Color.FromArgb(220, 230, 253);
            btnPick.PressColor = Color.FromArgb(208, 221, 252);
            btnPick.TextColor = Accent;
            btnPick.Click += delegate { StartPick(); };

            // ---------- 列表 ----------
            listCard = new BufferedPanel();
            listCard.Bounds = new Rectangle(16, 136, 588, 356);
            listCard.BackColor = Color.White;
            listCard.Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(0, 0, listCard.Width - 1, listCard.Height - 1);
                using (GraphicsPath p = Geo.Round(r, 10))
                {
                    using (Pen pen = new Pen(LineColor)) e.Graphics.DrawPath(pen, p);
                }
            };
            Controls.Add(listCard);

            list = new ListBox();
            list.Bounds = new Rectangle(8, 8, 572, 340);
            list.BorderStyle = BorderStyle.None;
            list.BackColor = Color.White;
            list.DrawMode = DrawMode.OwnerDrawFixed;
            list.ItemHeight = 52;
            list.IntegralHeight = false;
            list.Font = _fontItem;
            list.DrawItem += List_DrawItem;
            list.SelectedIndexChanged += delegate { UpdateButtons(); };
            list.DoubleClick += delegate { ToggleSelected(); };
            listCard.Controls.Add(list);

            // ---------- 操作按钮 ----------
            btnVanish = MakeButton("隐身选中窗口", 16, 504, 140, 40);
            btnVanish.FillColor = Accent;
            btnVanish.HoverColor = Color.FromArgb(63, 105, 231);
            btnVanish.PressColor = Color.FromArgb(38, 78, 200);
            btnVanish.TextColor = Color.White;
            btnVanish.Bold = true;
            btnVanish.Click += delegate { ToggleSelected(); };

            btnRestore = MakeButton("恢复选中窗口", 166, 504, 140, 40);
            btnRestore.FillColor = Color.White;
            btnRestore.BorderColor = LineColor;
            btnRestore.Click += delegate { RestoreSelected(); };

            btnAll = MakeButton("全部恢复", 316, 504, 140, 40);
            btnAll.FillColor = Color.White;
            btnAll.BorderColor = LineColor;
            btnAll.Click += delegate { RestoreAll(true); };

            chkRestore = new CheckBox();
            chkRestore.Text = "退出时自动恢复";
            chkRestore.Font = _fontSub;
            chkRestore.ForeColor = TextSub;
            chkRestore.Bounds = new Rectangle(470, 513, 134, 22);
            chkRestore.Checked = true;
            Controls.Add(chkRestore);

            // ---------- 状态 ----------
            lblStatus = new Label();
            lblStatus.Bounds = new Rectangle(16, 556, 588, 20);
            lblStatus.Font = _fontSub;
            lblStatus.ForeColor = TextSub;
            lblStatus.Text = "就绪";
            Controls.Add(lblStatus);

            lblHint = new Label();
            lblHint.Bounds = new Rectangle(16, 580, 588, 18);
            lblHint.Font = _fontSub;
            lblHint.ForeColor = Color.FromArgb(160, 168, 182);
            lblHint.Text = "双击列表项可快速切换 · 隐身后的窗口不在任务栏显示，也不会被 Alt+Tab 找到";
            Controls.Add(lblHint);
        }

        RoundButton MakeButton(string text, int x, int y, int w, int h)
        {
            RoundButton b = new RoundButton();
            b.Text = text;
            b.Bounds = new Rectangle(x, y, w, h);
            Controls.Add(b);
            return b;
        }

        // ================= 顶栏绘制 =================

        void Header_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = header.ClientRectangle;
            using (LinearGradientBrush b = new LinearGradientBrush(
                new Rectangle(0, 0, Math.Max(r.Width, 1), Math.Max(r.Height, 1)),
                Accent, Accent2, LinearGradientMode.Horizontal))
            {
                g.FillRectangle(b, r);
            }

            using (Font f = new Font("Microsoft YaHei UI", 15f, FontStyle.Bold))
                TextRenderer.DrawText(g, "窗口隐身器", f, new Point(20, 12), Color.White,
                    TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "把窗口移出屏幕 · 同时隐藏任务栏按钮", _fontSub,
                new Point(21, 46), Color.FromArgb(214, 227, 255), TextFormatFlags.NoPadding);

            using (SolidBrush sb = new SolidBrush(Color.FromArgb(46, 255, 255, 255)))
            {
                g.FillEllipse(sb, _minRect);
                g.FillEllipse(sb, _closeRect);
            }

            using (Pen pen = new Pen(Color.White, 1.6f))
            {
                int mx = _minRect.X + _minRect.Width / 2;
                int my = _minRect.Y + _minRect.Height / 2;
                g.DrawLine(pen, mx - 6, my + 1, mx + 6, my + 1);

                int cx = _closeRect.X + _closeRect.Width / 2;
                int cy = _closeRect.Y + _closeRect.Height / 2;
                g.DrawLine(pen, cx - 5, cy - 5, cx + 5, cy + 5);
                g.DrawLine(pen, cx + 5, cy - 5, cx - 5, cy + 5);
            }
        }

        void Header_MouseDown(object sender, MouseEventArgs e)
        {
            if (_closeRect.Contains(e.Location)) { Close(); return; }
            if (_minRect.Contains(e.Location)) { HideToTray(); return; }

            Native.ReleaseCapture();
            Native.SendMessageW(Handle, 0x00A1, (IntPtr)2, IntPtr.Zero);   // WM_NCLBUTTONDOWN / HTCAPTION
        }

        void Header_MouseMove(object sender, MouseEventArgs e)
        {
            header.Cursor = (_closeRect.Contains(e.Location) || _minRect.Contains(e.Location))
                ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen p = new Pen(LineColor))
                e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }

        // ================= 列表 =================

        void List_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= list.Items.Count) return;
            WinItem it = list.Items[e.Index] as WinItem;
            if (it == null) return;

            Graphics g = e.Graphics;
            Rectangle b = e.Bounds;
            bool sel = (e.State & DrawItemState.Selected) != 0;

            using (SolidBrush bg = new SolidBrush(sel ? Color.FromArgb(237, 242, 254) : Color.White))
                g.FillRectangle(bg, b);

            if (sel)
            {
                using (SolidBrush bar = new SolidBrush(Accent))
                    g.FillRectangle(bar, b.X, b.Y, 3, b.Height);
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color dot = it.Vanished ? Color.FromArgb(158, 170, 188) : Color.FromArgb(52, 199, 123);
            using (SolidBrush db = new SolidBrush(dot))
                g.FillEllipse(db, b.X + 16, b.Y + b.Height / 2 - 4, 8, 8);

            int textW = b.Width - 130;
            TextRenderer.DrawText(g, it.Title, _fontTitle,
                new Rectangle(b.X + 34, b.Y + 8, textW, 20), TextMain,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, it.Sub, _fontSub,
                new Rectangle(b.X + 34, b.Y + 28, textW, 18), TextSub,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            if (it.Vanished)
            {
                using (Font bf = new Font("Microsoft YaHei UI", 8f))
                {
                    Size ts = TextRenderer.MeasureText("已隐身", bf);
                    Rectangle pill = new Rectangle(b.Right - ts.Width - 32, b.Y + b.Height / 2 - 10,
                        ts.Width + 20, 20);
                    using (GraphicsPath p = Geo.Round(pill, 10))
                    using (SolidBrush pb = new SolidBrush(Color.FromArgb(236, 240, 247)))
                        g.FillPath(pb, p);
                    TextRenderer.DrawText(g, "已隐身", bf, pill, Color.FromArgb(120, 132, 150),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                        TextFormatFlags.NoPadding);
                }
            }
            else
            {
                using (Pen sp = new Pen(Color.FromArgb(240, 243, 248)))
                    g.DrawLine(sp, b.X + 16, b.Bottom - 1, b.Right - 16, b.Bottom - 1);
            }
        }

        void BindList()
        {
            IntPtr keep = SelectedHandle();
            string filter = txtFilter.Text.Trim();

            List<WinItem> shown = new List<WinItem>();
            for (int i = 0; i < _items.Count; i++)
            {
                WinItem it = _items[i];
                if (filter.Length == 0 ||
                    it.Title.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    it.Sub.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    shown.Add(it);
                }
            }

            _binding = true;
            list.BeginUpdate();
            list.Items.Clear();
            for (int i = 0; i < shown.Count; i++) list.Items.Add(shown[i]);
            list.EndUpdate();
            _binding = false;

            if (keep != IntPtr.Zero)
            {
                for (int i = 0; i < list.Items.Count; i++)
                {
                    WinItem it = list.Items[i] as WinItem;
                    if (it != null && it.Handle == keep) { list.SelectedIndex = i; break; }
                }
            }
            if (list.SelectedIndex < 0 && list.Items.Count > 0) list.SelectedIndex = 0;

            UpdateButtons();
        }

        void RefreshList()
        {
            IntPtr keep = SelectedHandle();
            _items.Clear();

            // 已隐身的窗口（已隐藏，枚举不到，单独补上）
            List<IntPtr> dead = new List<IntPtr>();
            foreach (KeyValuePair<IntPtr, SavedState> kv in _vanished)
            {
                if (!Native.IsWindow(kv.Key)) { dead.Add(kv.Key); continue; }
                WinItem it = new WinItem();
                it.Handle = kv.Key;
                it.Title = kv.Value.Title;
                it.Sub = "已移出屏幕 · 任务栏已隐藏";
                it.Vanished = true;
                _items.Add(it);
            }
            for (int i = 0; i < dead.Count; i++) _vanished.Remove(dead[i]);

            // 当前可见的顶层窗口
            IntPtr self = Handle;
            int selfPid = System.Diagnostics.Process.GetCurrentProcess().Id;
            Native.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (h == self) return true;
                if (!Native.IsWindowVisible(h)) return true;
                if (Native.GetWindowTextLengthW(h) == 0) return true;
                if (Native.IsCloaked(h)) return true;

                string cls = Native.GetClassNameSafe(h);
                if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" ||
                    cls == "Shell_SecondaryTrayWnd" || cls == "Windows.UI.Core.CoreWindow")
                    return true;

                int pid;
                Native.GetWindowThreadProcessId(h, out pid);
                if (pid == selfPid) return true;
                if (_vanished.ContainsKey(h)) return true;

                WinItem it = new WinItem();
                it.Handle = h;
                it.Title = Native.GetWindowTextSafe(h);
                string proc = "";
                try { proc = System.Diagnostics.Process.GetProcessById(pid).ProcessName + ".exe"; }
                catch { proc = "PID " + pid; }
                it.Sub = proc + "  ·  PID " + pid;
                it.Vanished = false;
                _items.Add(it);
                return true;
            }, IntPtr.Zero);

            _items.Sort(delegate(WinItem a, WinItem b)
            {
                if (a.Vanished != b.Vanished) return a.Vanished ? -1 : 1;
                return string.Compare(a.Title, b.Title, StringComparison.CurrentCulture);
            });

            BindList();
            SetStatus("已刷新，共 " + _items.Count + " 个窗口");
        }

        void UpdateButtons()
        {
            if (_binding) return;
            WinItem it = SelectedItem();
            btnVanish.Enabled = it != null && !it.Vanished;
            btnRestore.Enabled = it != null && it.Vanished;
            btnAll.Enabled = _vanished.Count > 0;
            if (it != null)
            {
                btnVanish.Text = it.Vanished ? "已隐身" : "隐身选中窗口";
            }
            else
            {
                btnVanish.Text = "隐身选中窗口";
            }
        }

        WinItem SelectedItem()
        {
            if (list.SelectedIndex < 0 || list.SelectedIndex >= list.Items.Count) return null;
            return list.Items[list.SelectedIndex] as WinItem;
        }

        IntPtr SelectedHandle()
        {
            WinItem it = SelectedItem();
            return it == null ? IntPtr.Zero : it.Handle;
        }

        void SetStatus(string s)
        {
            lblStatus.Text = s;
        }

        // ================= 核心操作 =================

        void ToggleSelected()
        {
            WinItem it = SelectedItem();
            if (it == null) { SetStatus("请先在列表中选择一个窗口"); return; }

            if (it.Vanished) { RestoreHandle(it.Handle, true); return; }

            string err;
            if (Vanish(it.Handle, out err))
            {
                SetStatus("已隐身：" + it.Title);
            }
            else
            {
                SetStatus("隐身失败：" + err);
                MessageBox.Show(this, err, "无法隐身该窗口", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            RefreshList();
        }

        void RestoreSelected()
        {
            WinItem it = SelectedItem();
            if (it == null) { SetStatus("请先在列表中选择一个窗口"); return; }
            RestoreHandle(it.Handle, true);
            RefreshList();
        }

        bool Vanish(IntPtr h, out string error)
        {
            error = null;
            try
            {
                if (!Native.IsWindow(h)) { error = "窗口已关闭或句柄失效。"; return false; }

                SavedState st = new SavedState();
                st.Title = Native.GetWindowTextSafe(h);
                st.WasMinimized = Native.IsIconic(h);
                st.WasMaximized = Native.IsZoomed(h);

                if (st.WasMinimized) Native.ShowWindow(h, Native.SW_RESTORE);

                Native.RECT r;
                Native.GetWindowRect(h, out r);
                st.Rect = r;
                st.ExStyle = Native.GetWindowLong(h, Native.GWL_EXSTYLE);

                int newStyle = (st.ExStyle | Native.WS_EX_TOOLWINDOW) & ~Native.WS_EX_APPWINDOW;
                Native.SetWindowLong(h, Native.GWL_EXSTYLE, newStyle);

                if ((Native.GetWindowLong(h, Native.GWL_EXSTYLE) & Native.WS_EX_TOOLWINDOW) == 0)
                {
                    error = "无法修改目标窗口样式。\r\n如果对方是以管理员身份运行的程序，请右键本工具「以管理员身份运行」后再试。";
                    return false;
                }

                // 隐藏再显示一次，让任务栏按钮真正消失
                Native.ShowWindow(h, Native.SW_HIDE);
                Native.ShowWindow(h, Native.SW_SHOWNA);

                int w = r.Right - r.Left;
                int ht = r.Bottom - r.Top;
                if (w <= 0) w = 400;
                if (ht <= 0) ht = 300;

                Rectangle vs = SystemInformation.VirtualScreen;
                int x = vs.Left - w - 240;
                int y = vs.Top;
                Native.SetWindowPos(h, IntPtr.Zero, x, y, w, ht,
                    Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);

                // 某些程序会把自己的窗口拉回屏幕内，做一次校验
                Native.RECT after;
                if (Native.GetWindowRect(h, out after))
                {
                    Rectangle cur = Rectangle.FromLTRB(after.Left, after.Top, after.Right, after.Bottom);
                    if (vs.IntersectsWith(cur))
                    {
                        Native.SetWindowPos(h, IntPtr.Zero, -32000, -32000, w, ht,
                            Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
                    }
                }

                _vanished[h] = st;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        void RestoreHandle(IntPtr h, bool updateStatus)
        {
            SavedState st;
            if (!_vanished.TryGetValue(h, out st)) return;

            try
            {
                if (Native.IsWindow(h))
                {
                    Native.SetWindowLong(h, Native.GWL_EXSTYLE, st.ExStyle);
                    Native.ShowWindow(h, Native.SW_HIDE);
                    Native.ShowWindow(h, Native.SW_SHOWNA);

                    int w = st.Rect.Right - st.Rect.Left;
                    int ht = st.Rect.Bottom - st.Rect.Top;
                    Native.SetWindowPos(h, IntPtr.Zero, st.Rect.Left, st.Rect.Top, w, ht,
                        Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);

                    if (st.WasMaximized) Native.ShowWindow(h, Native.SW_MAXIMIZE);
                    else if (st.WasMinimized) Native.ShowWindow(h, Native.SW_MINIMIZE);
                }
                if (updateStatus) SetStatus("已恢复：" + st.Title);
            }
            catch (Exception ex)
            {
                if (updateStatus) SetStatus("恢复失败：" + ex.Message);
            }
            _vanished.Remove(h);
        }

        void RestoreAll(bool updateStatus)
        {
            if (_vanished.Count == 0) return;
            List<IntPtr> keys = new List<IntPtr>(_vanished.Keys);
            for (int i = 0; i < keys.Count; i++) RestoreHandle(keys[i], false);
            if (updateStatus)
            {
                SetStatus("已恢复全部窗口");
                RefreshList();
            }
        }

        // ================= 拾取 =================

        void StartPick()
        {
            if (_picker != null) return;
            Hide();
            _picker = new PickerForm();
            _picker.FormClosed += delegate
            {
                IntPtr h = _picker.Picked;
                try { _picker.Dispose(); } catch { }
                _picker = null;
                Show();
                Activate();
                if (h != IntPtr.Zero) PickResult(h);
            };
            _picker.Show();
        }

        void PickResult(IntPtr h)
        {
            // 选中并立即隐身
            RefreshList();
            WinItem target = null;
            for (int i = 0; i < list.Items.Count; i++)
            {
                WinItem it = list.Items[i] as WinItem;
                if (it != null && it.Handle == h) { target = it; list.SelectedIndex = i; break; }
            }
            if (target == null)
            {
                SetStatus("没有找到该窗口（可能已被关闭）");
                return;
            }
            if (target.Vanished) { SetStatus("该窗口已经隐身了"); return; }

            string err;
            if (Vanish(h, out err)) SetStatus("已隐身：" + target.Title);
            else
            {
                SetStatus("隐身失败：" + err);
                MessageBox.Show(this, err, "无法隐身该窗口", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            RefreshList();
        }

        // ================= 托盘 =================

        void BuildTray()
        {
            try { _appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { _appIcon = SystemIcons.Application; }

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = new Font("Microsoft YaHei UI", 9f);
            menu.ShowImageMargin = false;

            ToolStripMenuItem miShow = new ToolStripMenuItem("显示主窗口");
            miShow.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
            miShow.Click += delegate { ShowFromTray(); };

            ToolStripMenuItem miRestore = new ToolStripMenuItem("全部恢复");
            miRestore.Click += delegate
            {
                if (_vanished.Count == 0)
                {
                    Balloon("当前没有隐身的窗口。");
                    return;
                }
                int n = _vanished.Count;
                RestoreAll(true);
                Balloon("已恢复 " + n + " 个窗口。");
            };

            ToolStripMenuItem miExit = new ToolStripMenuItem("退出");
            miExit.Click += delegate { Close(); };

            menu.Items.Add(miShow);
            menu.Items.Add(miRestore);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(miExit);

            _tray = new NotifyIcon();
            _tray.Icon = _appIcon;
            _tray.Text = "窗口隐身器";
            _tray.ContextMenuStrip = menu;
            _tray.DoubleClick += delegate { ShowFromTray(); };
            _tray.Visible = true;
        }

        void Balloon(string text)
        {
            if (_tray == null) return;
            try { _tray.ShowBalloonTip(2000, "窗口隐身器", text, ToolTipIcon.Info); }
            catch { }
        }

        /// <summary>最小化到托盘：隐藏主窗口，程序继续在托盘运行。</summary>
        void HideToTray()
        {
            if (!Visible) return;
            if (WindowState != FormWindowState.Normal) WindowState = FormWindowState.Normal;
            Hide();
            if (!_balloonShown)
            {
                _balloonShown = true;
                Balloon("已最小化到托盘，双击图标可重新打开。");
            }
        }

        /// <summary>从托盘回到主窗口。</summary>
        void ShowFromTray()
        {
            if (!Visible) Show();
            if (WindowState != FormWindowState.Normal) WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
            RefreshList();
        }

        const int WM_SYSCOMMAND = 0x0112;
        const int SC_MINIMIZE = 0xF020;

        protected override void WndProc(ref Message m)
        {
            // 系统菜单 / Win+↓ / 任务栏右键的「最小化」一律转为最小化到托盘
            if (m.Msg == WM_SYSCOMMAND && (m.WParam.ToInt32() & 0xFFF0) == SC_MINIMIZE)
            {
                HideToTray();
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            // 兜底：万一窗口真的被最小化了，也收进托盘
            if (WindowState == FormWindowState.Minimized) HideToTray();
        }

        // ================= 退出 =================

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (chkRestore != null && chkRestore.Checked && _vanished.Count > 0)
            {
                RestoreAll(false);
            }
            if (_tray != null)
            {
                _tray.Visible = false;
                _tray.Dispose();
                _tray = null;
            }
            base.OnFormClosing(e);
        }
    }

    #endregion
}
