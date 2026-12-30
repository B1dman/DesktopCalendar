using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;

partial class Desk
{
    sealed class Editor : Form
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr h, int msg, int w, string s);
        public readonly TextBox Input = new TextBox();
        public DateTime Selected;
        DateTime month;
        public int Mask;
        public bool SkipOnly;
        readonly bool series;
        readonly bool goal, editing;
        bool calendar, confirm, invalid;
        readonly float zoom;
        Point mouse = new Point(-1, -1);
        const string white = "FFFFFF", border = "D9E5E0", red = "B7493C";
        const int width = 428;
        int Footer
        {
            get {
                return calendar ? 532 : goal ? 294 : 412;
            }
        }
        int S(int n)
        {
            return (int)Math.Round(n * zoom);
        }
        protected override CreateParams CreateParams
        {
            get {
                var cp = base.CreateParams;
                cp.ClassStyle |= 0x20000;
                return cp;
            }
        }
        public Editor(bool isGoal, string value, DateTime date, float dpi, int mask = 0)
        {
            goal = isGoal;
            Mask = mask;
            series = mask != 0;
            editing = value != null;
            Selected = date;
            zoom = dpi;
            Text = goal ? (editing ? "编辑倒计时" : "设置倒计时") : (editing ? "编辑任务" : "添加任务");
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            BackColor = C(white);
            Input.BorderStyle = BorderStyle.None;
            Input.Font = F(17 * zoom);
            Input.ForeColor = C(ink);
            Input.MaxLength = 200;
            Input.Text = value ?? "";
            Input.AccessibleName = goal ? "目标名称" : "任务内容";
            Input.Bounds = new Rectangle(S(43), S(142), S(342), S(28));
            Controls.Add(Input);
            Input.TextChanged += delegate
            {
                invalid = confirm = false;
                Invalidate();
            };
            Input.GotFocus += delegate
            {
                Invalidate();
            };
            Input.LostFocus += delegate
            {
                Invalidate();
            };
            ResizeCard();
        }
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate();
            Input.Focus();
            Input.SelectAll();
            SendMessage(Input.Handle, 0x1501, 1, goal ? "例如，毕业旅行" : "写下要做的事…");
        }
        void ResizeCard()
        {
            int h = S(Footer + 68);
            if (Height > 0 && Visible)
            {
                int y = Top + (Height - h) / 2;
                var a = Screen.FromControl(this).WorkingArea;
                Top = Math.Max(a.Top, Math.Min(y, a.Bottom - h));
            }
            ClientSize = new Size(S(width), h);
            using (var path = Round(0, 0, Width, Height, S(22))) Region = new Region(path);
            Invalidate();
        }
        void Toggle()
        {
            calendar = !calendar;
            confirm = false;
            month = new DateTime(Selected.Year, Selected.Month, 1);
            ResizeCard();
        }
        void Choose(DateTime date)
        {
            Selected = date;
            confirm = false;
            if (calendar)
                Toggle();
            Invalidate();
        }
        void Accept()
        {
            if (confirm)
            {
                if(series) return;
                DialogResult = DialogResult.Abort;
                return;
            }
            if (Input.Text.Trim().Length > 0)
            {
                Selected = NextDue(Selected,Mask);
                DialogResult = DialogResult.OK;
                return;
            }
            invalid = true;
            Input.Focus();
            Invalidate();
        }
        protected override bool ProcessCmdKey(ref Message m, Keys key)
        {
            if (key == Keys.Escape)
            {
                if (calendar)
                    Toggle();
                else if (confirm)
                {
                    confirm = false;
                    Invalidate();
                }
                else
                    DialogResult = DialogResult.Cancel;
                return true;
            }
            if (key == Keys.Enter)
            {
                if (calendar)
                    Toggle();
                else
                    Accept();
                return true;
            }
            if (key == Keys.F4)
            {
                Toggle();
                return true;
            }
            return base.ProcessCmdKey(ref m, key);
        }
        bool Over(int x, int y, int w, int h)
        {
            return Hit(mouse, x, y, w, h);
        }
        void Poly(Graphics g, string c, params int[] xy)
        {
            PointF[] pts = new PointF[xy.Length / 2];
            for (int i = 0; i < pts.Length; i++)
                pts[i] = P(xy[2 * i], xy[2 * i + 1]);
            using (var b = new SolidBrush(C(c))) g.FillPolygon(b, pts);
        }
        void Banner(Graphics g)
        {
            using (var b = new LinearGradientBrush(new Rectangle(0, 0, width, 100), C("DFF3EC"), C(white),
                                                   90f)) g.FillRectangle(b, 0, 0, width, 99);
            Box(g, "FFE0A4", 299, 18, 49, 49, 24);
            if (goal)
            {
                Poly(g, "A8D9C9", 236, 84, 295, 38, 349, 84);
                Poly(g, "509F8C", 269, 84, 331, 32, 391, 84);
                Poly(g, "287967", 331, 32, 350, 84, 391, 84);
                Line(g, ink, 2, P(331, 34), P(331, 10));
                Poly(g, "EF8559", 332, 10, 354, 16, 332, 22);
            }
            else
            {
                using (var p = new Pen(C("69A998"), 1.6f))
                {
                    p.DashPattern = new[] { 2.5f, 3f };
                    g.DrawBeziers(p, new[] { P(184, 52), P(236, 100), P(287, 22), P(248, 37), P(226, 48),
                                             P(276, 85), P(316, 46) });
                }
                Poly(g, "4FAF98", 273, 35, 359, 14, 308, 48);
                Poly(g, "124E4A", 308, 48, 310, 69, 359, 14);
                Poly(g, "8BCFBA", 310, 69, 322, 54, 314, 50);
                Poly(g, "247B6E", 314, 50, 359, 14, 339, 73);
            }
            T(g, Text, 24, 21, 210, 46, 25, ink, true);
            if (Over(378, 10, 40, 40))
                Box(g, white, 381, 13, 34, 34, 17);
            Line(g, muted, 1.7f, P(393, 25), P(403, 35));
            Line(g, muted, 1.7f, P(403, 25), P(393, 35));
        }
        void Pill(Graphics g, int x, int y, int w, int h, string label, bool primary, bool danger)
        {
            bool hover = Over(x, y, w, h);
            string color = danger ? red : green;
            Box(g, primary ? (hover ? (danger ? "96382F" : "0B584B") : color) : (hover ? mint : "EFF5F2"), x,
                y, w, h, 12);
            T(g, label, x, y, w, h, 15, primary ? white : ink, primary, true);
        }
        DateTime GridStart
        {
            get {
                return month.AddDays(-(((int)month.DayOfWeek + 6) % 7));
            }
        }
        void Grid(Graphics g)
        {
            Box(g, "F4F8F5", 26, 264, 376, 256, 15);
            T(g, month.ToString("yyyy 年 M 月"), 110, 270, 208, 32, 16, ink, true, true);
            foreach (int x in new[] { 48, 84, 344, 380 })
            {
                int d = x < 100 ? 1 : -1;
                if (Over(x - 17, 269, 34, 34))
                    Box(g, mint, x - 16, 270, 32, 32, 12);
                for (int i = 0; i < (x == 48 || x == 380 ? 2 : 1); i++)
                {
                    int a = x + i * 5 * d;
                    Line(g, green, 1.6f, P(a + 2 * d, 281), P(a - 3 * d, 286), P(a + 2 * d, 291));
                }
            }
            for (int i = 0; i < 7; i++)
                T(g, "一二三四五六日" [i].ToString(), 39 + i * 50, 306, 50, 24, 12, muted, false, true);
            DateTime start = GridStart;
            for (int i = 0; i < 42; i++)
            {
                int x = 39 + i % 7 * 50, y = 331 + i / 7 * 30;
                DateTime d = start.AddDays(i);
                if (d == Selected || Over(x, y, 50, 30) || d == DateTime.Today)
                    Box(g, d == Selected ? green : mint, x + 10, y, 30, 30, 15);
                T(g, d.Day.ToString(), x, y, 50, 30, 14,
                  d == Selected            ? white
                  : d.Month == month.Month ? ink
                                           : "A5B9B1",
                  d == Selected, true);
            }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.ScaleTransform(zoom, zoom);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            Banner(g);
            T(g, goal ? "目标名称" : "任务内容", 25, 90, 155, 26, 14, muted, true);
            if (invalid)
                T(g, "请先填写内容", 301, 90, 120, 26, 14, red);
            Box(g, invalid ? red : Input.Focused ? green : border, 26, 126, 376, 54, 13);
            Box(g, white, 27.5f, 127.5f, 373, 51, 12);
            T(g, goal ? "目标日期" : "任务日期", 25, 190, 160, 27, 14, muted, true);
            int n = (Selected - DateTime.Today).Days;
            if (goal)
                T(g, n == 0 ? "今天" : (n > 0 ? "还有 " : "已过 ") + Math.Abs(n) + " 天", 269, 190, 135, 27,
                  14, green, true, true);
            Box(g, calendar || Over(26, 221, 376, 40) ? mint : "F0F6F3", 26, 221, 376, 40, 12);
            Box(g, green, 42, 233, 18, 17, 4);
            Box(g, white, 44, 238, 14, 10, 2);
            foreach (int x in new[] { 46, 54 })
                Line(g, green, 2, P(x, 231), P(x, 235));
            T(g, Selected.ToString("yyyy 年 M 月 d 日") + "   " + Week(Selected), 69, 221, 247, 40, 15, ink,
              true);
            if (n == 0 || n == 1)
                T(g, n == 0 ? "今天" : "明天", 300, 221, 56, 40, 13, green, false, true);
            int a = calendar ? -1 : 1;
            Line(g, green, 1.8f, P(371, 241 - 2 * a), P(376, 241 + 3 * a), P(381, 241 - 2 * a));
            if (calendar)
                Grid(g);
            if (!calendar && !goal)
            {
                T(g,"每周重复",26,278,96,32,15,ink,true);
                Pill(g,128,278,82,32,"不重复",Mask==0,false);
                Pill(g,218,278,96,32,"工作日",Mask==31,false);
                Pill(g,322,278,80,32,"每天",Mask==127,false);
                for(int i=0;i<7;i++)
                {
                    int x=26+i*55;
                    bool on=(Mask & (1<<i))!=0;
                    Box(g,on?green:Over(x,322,46,42)?mint:"F0F6F3",x,322,46,42,18);
                    T(g,"一二三四五六日"[i].ToString(),x,321,46,42,16,on?white:ink,on,true);
                }
                string note=Mask==0?"仅此一次":"首次 "+NextDue(Selected,Mask).ToString("M月d日")+" · 每周按选中日期重复";
                if(series) note=confirm?"跳过一次，或结束本次及以后的重复":"修改本次及以后 · "+(Mask==0?"取消重复":"下次 "+NextDue(Selected,Mask).ToString("M月d日"));
                T(g,note,26,369,376,32,13,muted);
            }
            int y = Footer;
            if (series && confirm && !calendar)
            {
                Pill(g,26,y,80,42,"取消",false,false);
                Pill(g,113,y,128,42,"只跳过这次",false,false);
                Pill(g,248,y,154,42,"结束本次及以后",true,true);
                return;
            }
            if (confirm)
                T(g, "确认删除？", 25, y, 130, 42, 15, red, true);
            else if (editing)
            {
                T(g, "删除", 48, y, 66, 42, 15, red, false, true);
                Line(g, red, 1.6f, P(32, y + 17), P(33, y + 29), P(44, y + 29), P(45, y + 17));
                Line(g, red, 1.6f, P(30, y + 14), P(47, y + 14));
                Line(g, red, 2, P(36, y + 11), P(41, y + 11));
            }
            Pill(g, 177, y, 86, 42, "取消", false, false);
            Pill(g, 275, y, 127, 42,
                 confirm   ? "确认删除"
                 : editing ? "保存修改"
                 : goal    ? "设置倒计时"
                           : "添加任务",
                 true, confirm);
            using (var pen = new Pen(C(border), 1)) using (
                var path = Round(.5f, .5f, width - 1, Footer + 67, 22)) g.DrawPath(pen, path);
        }
        Point Pos(MouseEventArgs e)
        {
            return new Point((int)(e.X / zoom), (int)(e.Y / zoom));
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            mouse = Pos(e);
            Cursor = (!goal && !calendar && Over(26,278,376,86)) || Over(378, 10, 40, 40) || Over(26, 221, 376, 40) || Over(177, Footer, 225, 42) ||
                             (editing && Over(26, Footer, 85, 42)) || (calendar && Over(26, 264, 376, 256))
                         ? Cursors.Hand
                         : Cursors.Default;
            Invalidate();
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            mouse = new Point(-1, -1);
            Invalidate();
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;
            mouse = Pos(e);
            if (Over(378, 10, 40, 40))
            {
                DialogResult = DialogResult.Cancel;
                return;
            }
            if (series && confirm && !calendar)
            {
                if(Over(26,Footer,80,42)){confirm=false;Invalidate();}
                else if(Over(113,Footer,128,42)){SkipOnly=true;DialogResult=DialogResult.Abort;}
                else if(Over(248,Footer,154,42)) DialogResult=DialogResult.Abort;
                return;
            }
            if (!goal && !calendar && Over(26,278,376,86))
            {
                if(Over(128,278,82,32)) Mask=0;
                if(Over(218,278,96,32)) Mask=31;
                if(Over(322,278,80,32)) Mask=127;
                for(int i=0;i<7;i++)
                    if(Over(26+i*55,322,46,42)) Mask^=1<<i;
                confirm=false;
                Invalidate();
                return;
            }
            if (Over(177, Footer, 86, 42))
            {
                if (confirm)
                {
                    confirm = false;
                    Invalidate();
                }
                else
                    DialogResult = DialogResult.Cancel;
                return;
            }
            if (Over(275, Footer, 127, 42))
            {
                Accept();
                return;
            }
            if (editing && Over(26, Footer, 85, 42))
            {
                confirm = true;
                Invalidate();
                return;
            }
            if (Over(26, 221, 376, 40))
            {
                Toggle();
                return;
            }
            if (calendar && Over(39, 331, 350, 180))
            {
                Choose(GridStart.AddDays((mouse.Y - 331) / 30 * 7 + (mouse.X - 39) / 50));
                return;
            }
            if (calendar && Over(30, 269, 368, 34))
            {
                int x = mouse.X, step = x < 66 ? -12 : x < 102 ? -1 : x < 327 ? 0 : x < 363 ? 1 : 12;
                DateTime next = month.AddMonths(step);
                if (next.Year >= 1753 && next.Year <= 9998)
                    month = next;
                Invalidate();
            }
        }
#if TESTS
        public void CheckWeekly()
        {
            Action<int,int> click=(x,y)=>OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,x,y,0));
            Input.Text="项目例会";
            Show();
            Application.DoEvents();
            click(270,294);
            if(Mask!=31) throw new Exception("weekdays");
            click(360,294);
            if(Mask!=127) throw new Exception("daily");
            click(170,294);
            click(46,345);
            click(155,345);
            if(Mask!=5) throw new Exception("custom");
            Input.CreateControl();
            using(var b=new Bitmap(Width,Height))
            {
                DrawToBitmap(b,ClientRectangle);
                b.Save("weekly.png",System.Drawing.Imaging.ImageFormat.Png);
            }
            Hide();
            click(325,Footer+16);
            if(DialogResult!=DialogResult.OK) throw new Exception("save weekly");
        }
        public void Sample(string file, bool expand)
        {
            if (expand)
                Toggle();
            Input.CreateControl();
            using (var b = new Bitmap(Width, Height))
            {
                DrawToBitmap(b, ClientRectangle);
                b.Save(file, System.Drawing.Imaging.ImageFormat.Png);
            }
            if (expand)
                Toggle();
            Action<int, int> click = (x, y) => OnMouseUp(new MouseEventArgs(MouseButtons.Left, 1, x, y, 0));
            if (!editing)
            {
                click(310, Footer+16);
                if (!invalid)
                    throw new Exception("validation");
                Input.Text = "test";
            }
            click(100, 243);
            click(344, 286);
            var expected = GridStart.AddDays(10);
            click(210, 372);
            if (calendar || Selected != expected)
                throw new Exception("date");
            if (editing)
            {
                click(48, Footer+15);
                if (!confirm)
                    throw new Exception("delete");
                click(200, Footer+16);
            }
            click(310, Footer+16);
            if (DialogResult != DialogResult.OK)
                throw new Exception("save");
        }
#endif
    }
}
