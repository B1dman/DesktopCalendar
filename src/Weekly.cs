using System;
using System.Linq;
using System.Xml.Linq;
using System.Collections.Generic;
partial class Desk
{
    static int Bit(DateTime d) { return 1 << (((int)d.DayOfWeek + 6) % 7); }
    static DateTime NextDue(DateTime d, int mask)
    {
        if (mask > 0 && mask <= 127)
            while ((mask & Bit(d)) == 0) d = d.AddDays(1);
        return d;
    }
    XElement Rule(XElement t)
    {
        string id = t == null ? null : (string)t.Attribute("series");
        return id == null ? null : data.Elements("weekly").FirstOrDefault(r => (string)r.Attribute("id") == id);
    }
    // Store exceptions only. One completion clears earlier missed occurrences.
    IEnumerable<XElement> Weekly(DateTime d)
    {
        foreach (var r in data.Elements("weekly"))
        {
            DateTime start = (DateTime)r.Attribute("start");
            if (d < start || d >= ((DateTime?)r.Attribute("end") ?? DateTime.MaxValue)) continue;
            int mask = (int)r.Attribute("mask");
            string date = Key(d);
            var mark = r.Elements().FirstOrDefault(x => (string)x.Attribute("date") == date);
            if (mark != null && mark.Name == "skip") continue;
            if (mark == null)
            {
                if (d < today) continue;
                if ((mask & Bit(d)) == 0)
                {
                    if (d != today) continue;
                    foreach (var m in r.Elements())
                    {
                        DateTime when = (DateTime)m.Attribute("date");
                        if (when < d && when >= start) start = when.AddDays(1);
                    }
                    if (NextDue(start,mask) >= d) continue;
                }
            }
            yield return new XElement("task", new XAttribute("date",date), new XAttribute("mask",mask),
                new XAttribute("series",(string)r.Attribute("id")), new XAttribute("done",mark == null ? "0":"1"),
                (string)r.Attribute("title"));
        }
    }
    void ToggleTask(XElement t)
    {
        var r = Rule(t);
        if (r == null) t.SetAttributeValue("done",Done(t) ? "0":"1");
        else
        {
            string date = (string)t.Attribute("date");
            if (Done(t)) r.Elements("done").Where(x => (string)x.Attribute("date") == date).Remove();
            else r.Add(new XElement("done",new XAttribute("date",date)));
        }
    }
    void StopRule(XElement old,bool skip)
    {
        var r = Rule(old);
        if (r == null) { old.Remove(); return; }
        var d = (DateTime)old.Attribute("date");
        if (skip)
        {
            r.Elements().Where(x => (DateTime)x.Attribute("date") == d).Remove();
            r.Add(new XElement("skip",new XAttribute("date",Key(d))));
        }
        else if (d <= (DateTime)r.Attribute("start")) r.Remove();
        else r.SetAttributeValue("end",Key(d));
    }
    void StoreTask(XElement old,string title,DateTime date,int mask)
    {
        bool done = old != null && Done(old) && (DateTime)old.Attribute("date") == date;
        if (old != null && Rule(old)==null && mask==0)
        {
            old.Value=title;
            old.SetAttributeValue("date",Key(date));
            return;
        }
        var previous = Rule(old);
        if (previous != null)
        {
            var original = (DateTime)old.Attribute("date");
            if (title == old.Value && mask == (int)old.Attribute("mask") &&
                date == NextDue(original,mask)) return;
            // Moving an occurrence earlier must not overlap its old series.
            if (date < original) old.SetAttributeValue("date",Key(date));
        }
        if (old != null) StopRule(old,false);
        if (mask == 0)
            data.Add(new XElement("task",new XAttribute("date",Key(date)),new XAttribute("done",done?"1":"0"),title));
        else
        {
            var r = new XElement("weekly",new XAttribute("id",Guid.NewGuid().ToString("N")),
                new XAttribute("start",Key(date)),new XAttribute("mask",mask),new XAttribute("title",title));
            if (previous != null && (int)previous.Attribute("mask") == mask)
                foreach (var mark in previous.Elements().Where(m => (DateTime)m.Attribute("date") > date))
                    r.Add(new XElement(mark));
            if (done) r.Add(new XElement("done",new XAttribute("date",Key(date))));
            data.Add(r);
        }
    }
}
