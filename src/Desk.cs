using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.IO;
using System.Xml.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;

partial class Desk : Control
{
    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string name, string title);
    [DllImport("user32.dll")]
    static extern IntPtr GetParent(IntPtr h);
    [DllImport("user32.dll")]
    static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int height, int flags);
    [DllImport("user32.dll")]
    static extern bool ScreenToClient(IntPtr h, ref Point p);
    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr h);
    // Explorer can host the icon view under Progman or a WorkerW window.
    static IntPtr Host()
    {
        foreach (string cls in new[] { "Progman", "WorkerW" })
        {
            IntPtr root = IntPtr.Zero;
            while ((root = FindWindowEx(IntPtr.Zero, root, cls, null)) != IntPtr.Zero)
            {
                IntPtr v = FindWindowEx(root, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (v != IntPtr.Zero)
                    return v;
            }
        }
        return IntPtr.Zero;
    }
    // Transient foreground mode is independent of the saved always-on-top preference.
    bool floating;
    bool Pinned
    {
        get {
            return floating || (string)data.Attribute("pinned") == "1";
        }
    }
    readonly Timer outside = new Timer { Interval = 15 };
    MouseButtons previous;
    void Watch(MouseButtons buttons, Point point)
    {
        bool press = (buttons & ~previous) != MouseButtons.None;
        previous = buttons;
        if (!press || Folded || busy || menu.Visible || !IsHandleCreated)
            return;
        if (!ClientRectangle.Contains(point) || Region != null && !Region.IsVisible(point))
            Fold();
    }
    void RaisePanel()
    {
        if (floating)
            return;
        floating = true;
        Attach();
    }
    void DockPanel()
    {
        floating = false;
        if (!Pinned && host == IntPtr.Zero && Host() != IntPtr.Zero)
            Attach();
        else
            Place();
    }
    bool Folded
    {
        get {
            return (string)data.Attribute("folded") == "1";
        }
    }
    bool OnLeft
    {
        get {
            return (string)data.Attribute("side") == "left";
        }
    }
    const int TabW = 194, TabH = 94;
    readonly Timer slide = new Timer { Interval = 15 };
    readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch();
    Bitmap panelImage, tabImage;
    int panelX, tabX, tabY;
    double phase, origin;
    bool Moving
    {
        get {
            return panelImage != null;
        }
    }
    Bitmap Snapshot(int w, int h, bool tab)
    {
        var b = new Bitmap((int)Math.Round(w * scale), (int)Math.Round(h * scale));
        using (var g = Graphics.FromImage(b))
        {
            g.ScaleTransform(scale, scale);
            if (tab)
                DrawTab(g);
            else
                Draw(g);
        }
        return b;
    }
    void Fold()
    {
        bool was = Folded;
        if (was && !Moving)
            RaisePanel();
        Change(() => data.SetAttributeValue("folded", was ? "0" : "1"));
        if (was == Folded)
        {
            if (was)
                DockPanel();
            return;
        }
        mouse = new Point(-1, -1);
        lastClick = DateTime.MinValue;

        if (!Moving)
        {
            phase = was ? 1 : 0;
            panelImage = Snapshot(W, H, false);
            tabImage = Snapshot(TabW, TabH, true);
            int w = panelImage.Width + 12, h = panelImage.Height;
            tabY = h - tabImage.Height;
            Point p = new Point(OnLeft ? area.Left : area.Right - w, area.Bottom - h - 12);
            if (!Pinned)
                ScreenToClient(host, ref p);
            SetWindowPos(Handle, IntPtr.Zero, p.X, p.Y, w, h, 0x0114);
            Frame();
        }
        if (Folded)
            outside.Stop();
        else
        {
            previous = Control.MouseButtons;
            outside.Start();
        }
        origin = phase;
        clock.Reset();
        clock.Start();
        slide.Start();
    }
    void Step()
    {
        phase = Math.Max(0, Math.Min(1, origin + (Folded ? 1 : -1) * clock.Elapsed.TotalMilliseconds / 285));
        if (phase == (Folded ? 1 : 0))
        {
            if (Folded)
                DockPanel();
            else
                Place();
            Update();
            return;
        }
        Frame();
    }
    void Frame()
    {
        // Slide the cached calendar under the screen edge, leaving the tab behind.
        double t = phase * phase * (3 - 2 * phase);
        int w = panelImage.Width, h = panelImage.Height, tw = tabImage.Width;
        int dx = (int)Math.Round((w + 12) * t);
        panelX = OnLeft ? 12 - dx : dx;
        int reveal = (int)Math.Round(tw * Math.Min(1, t * 2));
        tabX = OnLeft ? reveal - tw : w + 12 - reveal;
        using (var path = Round(panelX, 0, w, h, 21 * scale))
        {
            var r = new Region(path);
            int pad = (int)(15 * scale);
            using (var tabPath = Round(tabX - (OnLeft ? pad : 0), tabY, tw + pad, tabImage.Height,
                                       14 * scale)) r.Union(tabPath);
            Region = r;
        }
        Invalidate();
        Update();
    }
    void StopSlide()
    {
        slide.Stop();
        clock.Reset();
        if (Moving)
        {
            panelImage.Dispose();
            tabImage.Dispose();
            panelImage = tabImage = null;
        }
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            StopSlide();
            slide.Dispose();
            outside.Dispose();
        }
        base.Dispose(disposing);
    }
    void Pin()
    {
        Change(() => data.SetAttributeValue("pinned", (string)data.Attribute("pinned") == "1" ? "0" : "1"));
        Attach();
    }
    void Arrow(Graphics g, int x, int y, bool left, string color)
    {
        int d = left ? 1 : -1;
        Line(g, color, 2, P(x + 3 * d, y - 5), P(x - 2 * d, y), P(x + 3 * d, y + 5));
    }
    XElement CurrentTask
    {
        get {
            return Tasks(today).FirstOrDefault(t => !Done(t));
        }
    }
    string Countdown
    {
        get {
            if (Goal == null)
                return "未设置";
            int days = ((DateTime)Goal.Attribute("date") - today).Days;
            return days == 0 ? "今天" : (days < 0 ? "已过 " : "剩 ") + Math.Abs(days) + " 天";
        }
    }
    void DrawTab(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using (var b = new LinearGradientBrush(new Rectangle(0, 0, TabW, TabH),
                                               C(mouse.X < 0 ? "164B48" : "1B6057"), C("207464"), 25f))
            g.FillRectangle(b, 0, 0, TabW, TabH);
        int x = OnLeft ? 12 : 27;
        int badge = Countdown.Length > 8 ? 102 : Countdown.Length > 6 ? 82 : 64;
        T(g, Goal == null ? "倒计时" : Goal.Value, x, 7, 154 - badge, 25, 14, "FFFFFF", true);
        Box(g, "FFE2A6", x + 156 - badge, 8, badge, 23, 11);
        T(g, Countdown, x + 156 - badge, 7, badge, 25, 13, "503B1C", true, true);
        Line(g, "4D8A7B", 1, P(x + 2, 39), P(x + 154, 39));
        var task = CurrentTask;
        int count = Tasks(today).Count(t => !Done(t));
        T(g, today.ToString("M月d日") + "  " + Week(today), x, 43, 104, 20, 12, "B9E3D6");
        if (count > 0)
            T(g, count + " 待办", x + 103, 43, 55, 20, 12, "B9E3D6", false, true);
        T(g,
          task != null         ? task.Value
          : Tasks(today).Any() ? "今日任务已完成"
                               : "今天暂无任务",
          x, 62, 160, 24, 15, "FFFFFF", true);
        Arrow(g, OnLeft ? 180 : 12, 46, !OnLeft, "D8F6EC");
    }
    IntPtr host;
    protected override CreateParams CreateParams
    {
        get {
            CreateParams p = base.CreateParams;
            p.Parent = host;
            p.Style = Pinned ? unchecked((int)0x90000000) : 0x50000000;
            p.ExStyle = Pinned ? 0x08000088 : 0x08000080;
            return p;
        }
    }
    const int W = 440, H = 780;
    float scale = 1;
    Rectangle area;
    DateTime today = DateTime.Today, day = DateTime.Today;
    XElement data = new XElement("calendar");
    string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "日程.xml");
    static string Key(DateTime d)
    {
        return d.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
    }
    IEnumerable<XElement> Tasks(DateTime d)
    {
        string key = Key(d);
        return data.Elements("task").Where(t => (string)t.Attribute("date") == key).Concat(Weekly(d));
    }
    static bool Done(XElement t)
    {
        return (string)t.Attribute("done") == "1";
    }
    XElement Goal
    {
        get {
            return data.Element("goal");
        }
    }
    bool Save()
    {
        try
        {
            data.Save(file + ".tmp");
            if (File.Exists(file))
                File.Replace(file + ".tmp", file, file + ".bak");
            else
                File.Move(file + ".tmp", file);
            Invalidate();
            return true;
        }
        catch (Exception e)
        {
            MessageBox.Show("未能保存，请检查目录写入权限。\n" + e.Message, "桌面日历");
            return false;
        }
    }
    void Change(Action edit)
    {
        var before = new XElement(data);
        edit();
        if (!Save())
            data = before;
        Invalidate();
    }
    void RefreshDate(DateTime current)
    {
        if (day == today && today != current)
        {
            day = current;
            offset = 0;
        }
        today = current;
        var overdue = data.Elements("task").Where(t => {
            DateTime date;
            return !Done(t) && DateTime.TryParseExact((string)t.Attribute("date"), "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out date) && date < current;
        }).ToList();
        if (overdue.Count > 0)
            Change(() => {
                foreach (var task in overdue)
                    task.SetAttributeValue("date", Key(current));
            });
        Invalidate();
    }
    NotifyIcon tray;
    ContextMenuStrip menu = new ContextMenuStrip();
    Timer timer = new Timer();
    bool busy;
    int offset;
    Point mouse = new Point(-1, -1);
    static readonly string FontName = Environment.OSVersion.Version < new Version(6,2) ? "Microsoft YaHei" : "Microsoft YaHei UI";
    static Color C(string s)
    {
        return ColorTranslator.FromHtml("#" + s);
    }
    const string ink = "193D3C", muted = "617E79", green = "157766", paper = "FAFBF7", mint = "DDF1E7";
    static Font F(float size, bool bold = false)
    {
        return new Font(FontName, size, bold ? FontStyle.Bold : FontStyle.Regular,
                        GraphicsUnit.Pixel);
    }
    static GraphicsPath Round(float x, float y, float w, float h, float r)
    {
        var p = new GraphicsPath();
        float d = 2 * r;
        p.AddArc(x, y, d, d, 180, 90);
        p.AddArc(x + w - d, y, d, d, 270, 90);
        p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        p.AddArc(x, y + h - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
    static void Box(Graphics g, string color, float x, float y, float w, float h, float r)
    {
        using (var b = new SolidBrush(C(color))) using (var p = Round(x, y, w, h, r)) g.FillPath(b, p);
    }
    static void Line(Graphics g, string color, float width, params PointF[] pts)
    {
        using (var p = new Pen(C(color), width))
        {
            p.StartCap = p.EndCap = LineCap.Round;
            p.LineJoin = LineJoin.Round;
            g.DrawLines(p, pts);
        }
    }
    static PointF P(float x, float y)
    {
        return new PointF(x, y);
    }
    static void T(Graphics g, string s, float x, float y, float w, float h, float size, string color,
                  bool bold = false, bool center = false, bool strike = false)
    {
        using (
            var f = new Font(
                FontName, size, (bold ? FontStyle.Bold : 0) | (strike ? FontStyle.Strikeout : 0),
                GraphicsUnit.Pixel)) using (var b = new SolidBrush(C(color))) using (var fmt =
                                                                                         new StringFormat())
        {
            fmt.Alignment = center ? StringAlignment.Center : StringAlignment.Near;
            fmt.LineAlignment = StringAlignment.Center;
            fmt.FormatFlags = StringFormatFlags.NoWrap;
            fmt.Trimming = StringTrimming.EllipsisCharacter;
            g.DrawString(s, f, b, new RectangleF(x, y, w, h), fmt);
        }
    }
    static void Art(Graphics g)
    {
        using (var b = new LinearGradientBrush(new Rectangle(0, 0, W, 161), C("BEE2DA"), C("FFF1CD"), 90f))
            g.FillRectangle(b, 0, 0, W, 161);
        using (var b = new SolidBrush(C("FFFADE"))) g.FillEllipse(b, 313, 32, 61, 61);
        var rng = new Random(5);
        for (int i = 0; i < 3; i++)
        {
            var pts = new List<PointF>();
            for (int x = 0; x <= 450; x += 3)
            {
                double y = 137 + 18 * i -
                           (46 + 13 * Math.Sin(x * .039 + i * 3) + 9 * Math.Cos(x * .07 + i) +
                            6 * Math.Sin(x * .11)) *
                               Math.Min(1, Math.Max(0, (x - 110) / 210.0)) -
                           rng.NextDouble() * 3;
                pts.Add(P(x, (float)y));
            }
            pts.Add(P(450, 180));
            pts.Add(P(0, 180));
            using (var b = new SolidBrush(C(new[] { "98C5B7", "589D91", "266F69" }[i])))
                g.FillPolygon(b, pts.ToArray());
        }
        for (int x = 334; x < 446; x += 4)
        {
            float y = 155 - (x - 334) * .36f;
            float h = rng.Next(8, 35);
            using (var b = new SolidBrush(C("165451"))) for (int j = 0; j < 4; j++)
            {
                float a = y - h + j * h * .2f, r = h * (.09f + j * .024f);
                g.FillPolygon(b, new[] { P(x, a), P(x - r, a + h * .44f), P(x + r, a + h * .44f) });
            }
        }
        using (var p = new Pen(C("356460"), 1.5f)) foreach (Point q in new[] { new Point(266, 44),
                                                                               new Point(284, 34),
                                                                               new Point(293, 51) })
            g.DrawBeziers(p,
                          new[] { P(q.X - 6, q.Y - 1), P(q.X - 3, q.Y - 1), P(q.X - 2, q.Y), P(q.X, q.Y + 2),
                                  P(q.X + 1, q.Y - 1), P(q.X + 3, q.Y - 3), P(q.X + 6, q.Y - 3) });
    }
    DateTime First
    {
        get {
            return new DateTime(day.Year, day.Month, 1);
        }
    }
    DateTime StartDay
    {
        get {
            return First.AddDays(-(((int)First.DayOfWeek + 6) % 7));
        }
    }
    static string Week(DateTime d)
    {
        return "周" + "日一二三四五六"[(int)d.DayOfWeek];
    }
    int Cell(Point p)
    {
        return p.X >= 24 && p.X < 416 && p.Y >= 262 && p.Y < 514 ? (p.Y - 262) / 42 * 7 + (p.X - 24) / 56
                                                                 : -1;
    }
    int Row(Point p)
    {
        return p.X >= 24 && p.X < 416 && p.Y >= 600 && p.Y < 752 ? (p.Y - 600) / 38 : -1;
    }
    static bool Hit(Point p, int x, int y, int w, int h)
    {
        return new Rectangle(x, y, w, h).Contains(p);
    }
    void Draw(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        g.Clear(C(paper));
        Art(g);
        Box(g, paper, 0, 154, W, 626, 20);
        T(g, "目标倒计时", 26, 16, 225, 26, 13, ink, true);
        Box(g, Hit(mouse, 173, 8, 80, 42) ? mint : "F5FCF7", 175, 14, 74, 30, 15);
        T(g, "收起", OnLeft ? 197 : 179, 14, 44, 30, 13, green, true, true);
        Arrow(g, OnLeft ? 191 : 233, 29, OnLeft, green);
        for (int i = 0; i < 3; i++)
            Box(g, ink, 391 + 8 * i, 27, 4, 4, 2);
        if (Goal == null)
        {
            T(g, "下一个重要日子", 24, 46, 253, 42, 26, ink, true);
            Box(g, "F8FBEB", 27, 94, 138, 31, 15);
            T(g, "＋  设置倒计时", 27, 94, 138, 31, 14, green, true, true);
        }
        else
        {
            DateTime end = (DateTime)Goal.Attribute("date");
            int n = (end - today).Days;
            T(g, Goal.Value, 24, 43, 254, 36, 21, ink, true);
            T(g, n == 0 ? "就是今天" : (n > 0 ? "还有 " : "已过 ") + Math.Abs(n) + " 天", 23, 76, 285, 49, 31,
              ink, true);
            T(g, end.ToString("yyyy.MM.dd"), 244, 117, 150, 25, 13, "FFFFFF", true, true);
        }
        T(g, day.ToString("yyyy 年 M 月"), 22, 176, 220, 43, 24, ink, true);
        Box(g, mint, 268, 182, 60, 31, 15);
        T(g, "今天", 268, 182, 60, 31, 14, green, true, true);
        foreach (int x in new[] { 357, 400 })
        {
            int a = x == 357 ? 1 : -1;
            Line(g, ink, 2, P(x + 3 * a, 191), P(x - 3 * a, 197), P(x + 3 * a, 203));
        }
        for (int i = 0; i < 7; i++)
            T(g, "一二三四五六日" [i].ToString(), 24 + i * 56, 228, 56, 28, 14, i >= 5 ? green : muted, false,
              true);
        var start = StartDay;
        for (int i = 0; i < 42; i++)
        {
            DateTime d = start.AddDays(i);
            int x = 24 + i % 7 * 56, y = 262 + i / 7 * 42;
            bool sel = d == day;
            bool now = d == today;
            if (sel || now || Cell(mouse) == i)
                Box(g, sel ? green : mint, x + 9, y + 1, 38, 38, 19);
            T(g, d.Day.ToString(), x, y, 56, 37, 16,
              sel                    ? "FFFFFF"
              : d.Month != day.Month ? "AEBEB8"
              : now || i % 7 >= 5    ? green
                                     : ink,
              sel || now, true);
            var ts = Tasks(d);
            if (ts.Any() || (Goal != null && (DateTime)Goal.Attribute("date") == d))
                Box(g,
                    sel                        ? "FFFFFF"
                    : ts.Any() && ts.All(Done) ? "79BDA5"
                                               : "E88949",
                    x + 26, y + 31, 4, 4, 2);
        }
        Line(g, "DBE6DF", 1, P(28, 527), P(412, 527));
        var list = Tasks(day).ToList();
        int count = list.Count;
        offset = Math.Max(0, Math.Min(offset, count - 4));
        T(g, day.ToString("M 月 d 日") + "   " + Week(day), 24, 540, 227, 46, 19, ink, true);
        T(g, list.Count(Done) + " / " + count + " 完成", 236, 542, 128, 42, 14, muted, false, true);
        Box(g, green, 377, 545, 36, 36, 18);
        Line(g, "FFFFFF", 2, P(388, 563), P(402, 563));
        Line(g, "FFFFFF", 2, P(395, 556), P(395, 570));
        if (count == 0)
        {
            Box(g, "EDF4EE", 26, 601, 388, 140, 16);
            Box(g, "D3E9DF", 200, 618, 40, 40, 20);
            Line(g, green, 2, P(211, 638), P(217, 644), P(229, 631));
            T(g, "这一天还没有安排", 30, 663, 380, 29, 16, ink, true, true);
            T(g, "双击日期，写下要做的事", 30, 692, 380, 27, 14, muted, false, true);
        }
        for (int i = 0; i < 4 && offset + i < count; i++)
        {
            XElement t = list[offset + i];
            bool done = Done(t);
            int y = 600 + i * 38;
            if (Row(mouse) == i)
                Box(g, "EAF3EC", 24, y, 392, 37, 10);
            Box(g, done ? green : "8DAC9F", 32, y + 9, 20, 20, 7);
            if (done)
                Line(g, "FFFFFF", 2, P(37, y + 19), P(41, y + 23), P(48, y + 15));
            else
                Box(g, paper, 33.5f, y + 10.5f, 17, 17, 6);
            bool repeat = t.Attribute("series") != null;
            if (repeat) T(g, "每周", 358, y, 51, 37, 13, green, true, true);
            T(g, t.Value, 62, y, repeat ? 290 : 337, 37, 15, done ? muted : ink, false, false, done);
        }
        if (count > 4)
        {
            Box(g, "DFEAE4", 419, 600, 4, 152, 2);
            Box(g, green, 419, 600 + offset * 152f / count, 4, 608f / count, 2);
        }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        if (Moving)
        {
            var g = e.Graphics;
            g.DrawImageUnscaled(tabImage, tabX, tabY);
            using (var clip = Round(panelX, 0, panelImage.Width, panelImage.Height, 21 * scale))
            {
                g.SetClip(clip);
                g.DrawImageUnscaled(panelImage, panelX, 0);
            }
            return;
        }
        e.Graphics.ScaleTransform(scale, scale);
        if (Folded)
            DrawTab(e.Graphics);
        else
            Draw(e.Graphics);
    }
    void Edit(bool goal, XElement old)
    {
        if (busy)
            return;
        busy = true;

        try
        {
            using (var f = new Editor(goal, old == null ? null : old.Value,
                                      old != null           ? (DateTime)old.Attribute("date")
                                      : goal && day < today ? today
                                                            : day,
                                      Math.Max(.75f, scale), Rule(old) == null ? 0 : (int)old.Attribute("mask")))
            {
                f.TopMost = Pinned;
                var pt = PointToScreen(Point.Empty);
                f.Location = new Point(
                    Math.Max(area.Left, Math.Min(area.Right - f.Width, pt.X + (Width - f.Width) / 2)),
                    Math.Max(area.Top, Math.Min(area.Bottom - f.Height, pt.Y + (Height - f.Height) / 2)));
                var result = f.ShowDialog();
                if (result == DialogResult.Abort)
                    Change(() => StopRule(old,f.SkipOnly));
                if (result == DialogResult.OK)
                {
                    Change(delegate {
                        if (!goal) { StoreTask(old,f.Input.Text.Trim(),f.Selected,f.Mask); return; }
                        var t = old ?? new XElement("goal");
                        t.Value = f.Input.Text.Trim();
                        t.SetAttributeValue("date", Key(f.Selected));
                        if (old == null)
                            data.Add(t);
                    });
                    if (!goal)
                    {
                        day = f.Selected;
                        offset = old == null ? Math.Max(0, Tasks(day).Count() - 4) : offset;
                    }
                }
            }
        }
        finally
        {
            busy = false;
            Invalidate();
        }
    }
    Point Local(Point p)
    {
        return new Point((int)(p.X / scale), (int)(p.Y / scale));
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        Point p = Local(e.Location);
        if (mouse == p)
            return;
        mouse = p;
        Cursor = Folded || Cell(p) >= 0 || Row(p) >= 0 || p.Y < 154 || Hit(p, 262, 174, 159, 46) ||
                         Hit(p, 375, 542, 42, 42)
                     ? Cursors.Hand
                     : Cursors.Default;
        Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e)
    {
        mouse = new Point(-1, -1);
        Invalidate();
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x21)
        {
            m.Result = (IntPtr)3;
            return;
        }
        if (m.Msg == 0x20A)
        {
            if (Folded)
                return;
            offset += (short)((long)m.WParam >> 16) > 0 ? -1 : 1;
            Invalidate();
            return;
        }
        base.WndProc(ref m);
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (busy)
            return;
        Point p = Local(e.Location);
        if (e.Button == MouseButtons.Right || Hit(p, 378, 6, 58, 44))
        {
            menu.Show(Cursor.Position);
            return;
        }
        if (e.Button != MouseButtons.Left)
            return;
        if (Moving)
        {
            Fold();
            return;
        }
        if (Folded || Hit(p, 173, 8, 80, 42))
        {
            Fold();
            return;
        }
        if (IsHandleCreated && !floating)
            RaisePanel();
        int i = Cell(p), r = Row(p);
        bool twice = (DateTime.UtcNow - lastClick).TotalMilliseconds <= SystemInformation.DoubleClickTime &&
                     Math.Abs(p.X - lastPoint.X) <= 5 && Math.Abs(p.Y - lastPoint.Y) <= 5;
        lastClick = twice ? DateTime.MinValue : DateTime.UtcNow;
        lastPoint = p;
        var t = Tasks(day).ElementAtOrDefault(offset + Math.Max(0, r));
        if (p.Y < 154)
            Edit(true, Goal);
        else if (Hit(p, 260, 173, 160, 48))
        {
            if (p.X < 336)
                day = today;
            else if (day.Year > 1753 && day.Year < 9998)
                day = day.AddMonths(p.X < 380 ? -1 : 1);
            offset = 0;
        }
        else if (i >= 0)
        {
            if (twice)
                Edit(false, null);
            else
            {
                day = StartDay.AddDays(i);
                offset = 0;
            }
        }
        else if (Hit(p, 370, 537, 50, 51))
            Edit(false, null);
        else if (r >= 0 && t != null)
        {
            if (p.X < 61 && !twice)
                Change(() => ToggleTask(t));
            else if (p.X >= 61)
                Edit(false, t);
        }
        else if (p.Y >= 590 && twice)
            Edit(false, null);
        Invalidate();
    }
    DateTime lastClick;
    Point lastPoint;
    void Place()
    {
        StopSlide();
        area = Screen.PrimaryScreen.WorkingArea;
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale =
            Math.Min(g.DpiX / 96f, Math.Min((area.Height - 32f) / H, (area.Width - 32f) / W));

        int w = (int)Math.Round((Folded ? TabW : W) * scale),
            h = (int)Math.Round((Folded ? TabH : H) * scale);
        int margin = Folded ? 0 : 12;
        Point pos = new Point(OnLeft ? area.Left + margin : area.Right - w - margin, area.Bottom - h - 12);
        if (!Pinned)
            ScreenToClient(host, ref pos);
        SetWindowPos(Handle, Pinned ? new IntPtr(-1) : IntPtr.Zero, pos.X, pos.Y, w, h, 0x150);
        int extra = Folded ? (int)(15 * scale) : 0;
        using (var path = Round(OnLeft ? -extra : 0, 0, w + extra, h, (Folded ? 14 : 21) * scale)) Region =
            new Region(path);
        Invalidate();
    }
    // Recreate the handle when switching between desktop child and top-level popup.
    void Attach()
    {
        var h = Pinned ? IntPtr.Zero : Host();
        if (!Pinned && h == IntPtr.Zero)
            return;
        if (host != h || !IsHandleCreated || !IsWindow(Handle) || GetParent(Handle) != h)
        {
            host = h;
            if (IsHandleCreated)
                DestroyHandle();
            CreateHandle();
            Place();
        }
        else if (area != Screen.PrimaryScreen.WorkingArea)
            Place();
    }
    const string run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    void Setup()
    {
        if (File.Exists(file))
            data = XElement.Load(file);
        RefreshDate(DateTime.Today);
        var fold = new ToolStripMenuItem();
        fold.Click += delegate
        {
            Fold();
        };
        menu.Items.Add(fold);
        var pin = new ToolStripMenuItem("始终置顶");
        pin.Click += delegate
        {
            Pin();
        };
        menu.Items.Add(pin);
        menu.Opening += delegate
        {
            fold.Text = Folded ? "展开日历" : "收起到角落";
            pin.Checked = (string)data.Attribute("pinned") == "1";
        };
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("添加任务", null, delegate { Edit(false, null); });
        menu.Items.Add("设置倒计时", null, delegate { Edit(true, Goal); });
        menu.Items.Add("回到今天", null, delegate {
            day = today;
            offset = 0;
            if (Folded)
                Fold();
            Invalidate();
        });
        menu.Items.Add("切换左下角 / 右下角", null, delegate {
            Change(() => data.SetAttributeValue("side",
                                                (string)data.Attribute("side") == "left" ? "right" : "left"));
            Place();
        });
        var auto = new ToolStripMenuItem("登录后自动启动");
        using (var k = Registry.CurrentUser.OpenSubKey(run)) auto.Checked =
            k != null && k.GetValue("DesktopTaskCalendar") != null;
        auto.Click += delegate
        {
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(run))
                {
                    if (auto.Checked)
                        k.DeleteValue("DesktopTaskCalendar", false);
                    else
                        k.SetValue("DesktopTaskCalendar", "\"" + Application.ExecutablePath + "\"");
                    auto.Checked = !auto.Checked;
                }
            }
            catch (Exception e)
            {
                MessageBox.Show(e.Message);
            }
        };
        menu.Items.Add(auto);
        menu.Items.Add("退出桌面日历", null, delegate { Application.ExitThread(); });
        tray = new NotifyIcon { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath),
                                Text = "桌面日历 · 双击添加任务", ContextMenuStrip = menu, Visible = true };
        tray.DoubleClick += delegate
        {
            Edit(false, null);
        };
        outside.Tick += delegate
        {
            if (!IsHandleCreated)
                return;
            Watch(Control.MouseButtons, PointToClient(Cursor.Position));
        };
        timer.Interval = 3000;
        timer.Tick += delegate
        {
            if (busy)
                return;
            Attach();
            var current = DateTime.Today;
            if (today != current)
                RefreshDate(current);
        };
        Attach();
        timer.Start();
        if (!Folded)
            outside.Start();
    }
    Desk()
    {
        slide.Tick += delegate
        {
            if (Moving)
                Step();
        };
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.AllPaintingInWmPaint | ControlStyles.StandardClick |
                     ControlStyles.StandardDoubleClick,
                 true);
    }
    [STAThread]
    static void Main(string[] args)
    {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        try
        {
            using (var desk = new Desk())
            {
#if TESTS
                if (args.Contains("--dock"))
                {
                    desk.CheckDock();
                    return;
                }
                if (args.Contains("--test"))
                {
                    desk.Test();
                    return;
                }
#endif
                bool first;
                using (var mutex =
                           new System.Threading.Mutex(true, @"Local\DesktopTaskCalendarV1", out first))
                {
                    if (!first)
                        return;
                    desk.Setup();
                    try
                    {
                        Application.Run();
                    }
                    finally
                    {
                        desk.timer.Stop();
                        desk.tray.Dispose();
                    }
                }
            }
        }
        catch (Exception ex)
        {
#if TESTS
            Console.Error.WriteLine(ex);
            Environment.ExitCode = 1;
#else
            MessageBox.Show(ex.Message, "桌面日历");
#endif
        }
    }
}
