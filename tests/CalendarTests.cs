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

partial class Desk
{
    void Preview(string name)
    {
        using (var b = new Bitmap(W, H)) using (var g = Graphics.FromImage(b))
        {
            Draw(g);
            b.Save(name, System.Drawing.Imaging.ImageFormat.Png);
        }
    }
    void Test()
    {
        file = Path.GetFullPath("test.xml");
        using (var b = new Bitmap(64, 64)) using (var g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Box(g, green, 0, 0, 64, 64, 15);
            Box(g, paper, 9, 14, 46, 42, 8);
            Line(g, green, 5, P(21, 35), P(29, 43), P(44, 28));
            foreach (int x in new[] { 20, 44 })
                Box(g, "FFBB75", x - 3, 6, 6, 16, 3);
            IntPtr h = b.GetHicon();
            using (var icon = Icon.FromHandle(h)) using (var stream = File.Create("app.ico"))
                icon.Save(stream);
            DestroyIcon(h);
        }
        using (var e = new Editor(false, null, today, 1)) e.Sample("add.png", false);
        using (var e = new Editor(true, "毕业旅行", today.AddDays(30), 1)) e.Sample("goal.png", true);
        Preview("empty.png");
        data.Add(new XElement("goal", new XAttribute("date", Key(today.AddDays(30))), "项目交付"));
        foreach (string s in new[] { "整理本周工作计划", "和团队确认设计稿", "晚饭后散步 30 分钟" })
            data.Add(new XElement("task", new XAttribute("date", Key(day)), s));
        if (!Save())
            throw new Exception();
        OnMouseUp(new MouseEventArgs(MouseButtons.Left, 1, 41, 617, 0));
        data = XElement.Load(file);
        if (!Done(Tasks(day).First()) || ((DateTime)Goal.Attribute("date") - today).Days != 30)
            throw new Exception();
        Preview("demo.png");
        if (CurrentTask.Value != "和团队确认设计稿" || Countdown != "剩 30 天")
            throw new Exception("summary");
        data.SetAttributeValue("side", "left");
        using (var image = Snapshot(TabW, TabH, true))
            image.Save("summary.png", System.Drawing.Imaging.ImageFormat.Png);
        CurrentTask.SetAttributeValue("done", "1");
        if (CurrentTask.Value != "晚饭后散步 30 分钟")
            throw new Exception("next task");
        CurrentTask.SetAttributeValue("done", "1");
        Goal.SetAttributeValue("date", Key(today));
        if (CurrentTask != null || Countdown != "今天")
            throw new Exception("finished");
        Goal.SetAttributeValue("date", Key(today.AddDays(-1)));
        if (Countdown != "已过 1 天")
            throw new Exception("expired");
        Goal.Remove();
        if (Countdown != "未设置")
            throw new Exception("empty");
        OnMouseUp(new MouseEventArgs(MouseButtons.Left, 1, 400, 197, 0));
        if (day != today.AddMonths(1))
            throw new Exception();
        day = today = new DateTime(2026, 12, 31);
        var start = today;
        data = XElement.Parse("<calendar><task date='2026-12-31'>待办</task>" +
            "<task date='2026-12-31' done='1'>完成</task><task date='2027-01-01'>元旦</task>" +
            "<task date='2027-02-01'>未来</task><goal date='2026-12-31'>目标</goal></calendar>");
        if (!Save()) throw new Exception("fixture");
        RefreshDate(start.AddDays(1));
        data = XElement.Load(file);
        if (day != today || Tasks(today).Count() != 2 || CurrentTask.Value != "待办" ||
            !Done(Tasks(start).Single()) || Countdown != "已过 1 天")
            throw new Exception("midnight");
        RefreshDate(today);
        if (XElement.Load(file + ".bak").Elements("task").First().Attribute("date").Value != Key(start))
            throw new Exception("redundant save");
        day = new DateTime(2027, 2, 1);
        today = start.AddDays(5);
        RefreshDate(today);
        data = XElement.Load(file);
        if (Tasks(today).Count() != 2 || Tasks(day).Single().Value != "未来" || data.Elements("task").Count() != 4)
            throw new Exception("restart");
        CurrentTask.SetAttributeValue("done", "1");
        RefreshDate(today.AddDays(1));
        if (Tasks(today).Single().Value != "元旦" || !Done(Tasks(today.AddDays(-1)).Single()))
            throw new Exception("completed after carry");
        data = new XElement("calendar");
        var monday = new DateTime(2026,12,28);
        today=day=monday;
        using (var e=new Editor(false,null,monday,1)) e.CheckWeekly();
        StoreTask(null,"例会",today,5);
        if(Tasks(today).Count()!=1 || Tasks(today.AddDays(1)).Any() ||
           !Tasks(today.AddDays(2)).Any() || !Tasks(today.AddDays(364)).Any()) throw new Exception("weekly");
        Preview("weekly-list.png");
        ToggleTask(Tasks(today).Single());
        if(!Save()) throw new Exception("weekly save");
        data=XElement.Load(file);
        RefreshDate(monday.AddDays(1));
        if(Tasks(today).Any() || !Done(Tasks(monday).Single())) throw new Exception("done once");
        RefreshDate(monday.AddDays(3));
        if(CurrentTask==null) throw new Exception("weekly carry");
        RefreshDate(monday.AddDays(14));
        if(Tasks(today).Count()!=1) throw new Exception("dedupe");
        StopRule(CurrentTask,true);
        RefreshDate(today.AddDays(1));
        if(Tasks(today).Any()) throw new Exception("skip");
        RefreshDate(today.AddDays(1));
        StoreTask(CurrentTask,"周报",today.AddDays(2),16);
        if(Tasks(today).Any() || Tasks(today.AddDays(2)).Single().Value!="周报" || !Done(Tasks(monday).Single()))
            throw new Exception("edit series");
        StopRule(Tasks(today.AddDays(2)).Single(),false);
        if(Tasks(today.AddDays(9)).Any()) throw new Exception("stop");
        if(NextDue(monday.AddDays(5),31)!=monday.AddDays(7) || NextDue(monday,64)!=monday.AddDays(6))
            throw new Exception("weekend");
        File.WriteAllText("test.log", "OK");
    }
    [DllImport("user32.dll")]
    static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")]
    static extern IntPtr WindowFromPoint(Point pt);
    void CheckDock()
    {
        File.WriteAllText("dock.log", "");
        file = Path.GetFullPath("dock-test.xml");
        data.SetAttributeValue("side", "left");
        Attach();
        Action verify = delegate
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            while (Moving && watch.ElapsedMilliseconds < 1200)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(2);
            }
            if (Moving)
                throw new Exception("animation timeout");
            File.AppendAllText("dock.log", watch.ElapsedMilliseconds + " ms ");
            Application.DoEvents();
            File.AppendAllText("dock.log", Pinned + " " + Folded + " " + Width + " " + Height + " " +
                                               PointToScreen(Point.Empty) + " " + GetParent(Handle) + " " +
                                               GetWindowLong(Handle, -20) + "\n");
            var loc = PointToScreen(Point.Empty);
            if (loc.Y + Height != area.Bottom - 12 ||
                (OnLeft ? loc.X - area.Left : area.Right - loc.X - Width) != (Folded ? 0 : 12))
                throw new Exception("corner");
            if (!Pinned && GetParent(Handle) != Host())
                throw new Exception("desktop");
            if ((GetParent(Handle) == IntPtr.Zero) != Pinned ||
                ((GetWindowLong(Handle, -20) & 8) != 0) != Pinned ||
                Math.Abs(Width - (Folded ? TabW : W) * scale) > 1)
                throw new Exception("dock");
        };
        verify();
        OnMouseUp(new MouseEventArgs(MouseButtons.Left, 1, (int)(210 * scale), (int)(28 * scale), 0));
        verify();
        if (!Folded || XElement.Load(file).Attribute("folded").Value != "1")
            throw new Exception("fold");
        using (var b = new Bitmap(Width, Height)) using (var g = Graphics.FromImage(b))
        {
            DrawTab(g);
            b.Save("tab.png", System.Drawing.Imaging.ImageFormat.Png);
        }
        using (var cover = new Form())
        {
            cover.StartPosition = FormStartPosition.Manual;
            cover.FormBorderStyle = FormBorderStyle.None;
            cover.ShowInTaskbar = false;
            cover.Bounds = new Rectangle(PointToScreen(Point.Empty), Size);
            cover.Show();
            Application.DoEvents();
            if (WindowFromPoint(PointToScreen(new Point(30, 30))) != cover.Handle)
                throw new Exception("window overlap");
            cover.Close();
            File.AppendAllText("dock.log", "normal window covers calendar OK\n");
        }
        OnMouseUp(new MouseEventArgs(MouseButtons.Left, 1, 20, 20, 0));
        verify();
        if (!Pinned || Folded)
            throw new Exception("raise");
        Watch(MouseButtons.None, Point.Empty);
        Watch(MouseButtons.Left, new Point(100, 100));
        if (Folded)
            throw new Exception("inside");
        Watch(MouseButtons.None, Point.Empty);
        Watch(MouseButtons.Left, new Point(-50, -50));
        verify();
        if (Pinned || !Folded)
            throw new Exception("outside");
        Fold();
        verify();
        data.SetAttributeValue("side", "right");
        Fold();
        verify();
        Fold();
        verify();
        Fold();
        System.Threading.Thread.Sleep(100);
        Application.DoEvents();
        Fold();
        verify();
        if (Folded)
            throw new Exception("reverse");
        File.AppendAllText("dock.log", "OK");
    }
}
