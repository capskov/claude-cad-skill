// Layer-state helper for FULL AutoCAD's accoreconsole (loaded with dynblock.dll):
//   (lsflag "STATE NAME" "L-FURN,*|L-FURN" clearBits setBits)
//     -> in the named layer state (ACAD_LAYERSTATES xrecord) change the flags (DXF 90) of every layer entry whose
//        layer (330 pointer, or 8 name) matches the comma-separated pattern (exact name, or "*|NAME" = any xref layer NAME).
//        bit 1 = off, bit 2 = frozen. Returns the number of entries changed, or nil if the state is missing.
//   (lsdropped) -> number of dead entries (null layer pointer) removed by the last lsflag write
//   (lslist "STATE NAME" "pattern") -> list of (name . flags) for matching entries (read only)
using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices.Core;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;

public class Ls
{
    static int lastDropped = 0;
    [LispFunction("lsdropped")] public static object LsDropped(ResultBuffer rb) { return lastDropped; }
    static bool Match(string name, string pat)
    {
        foreach (var p0 in pat.Split(','))
        {
            var p = p0.Trim();
            if (p.StartsWith("*|")) { if (name.EndsWith(p.Substring(1), StringComparison.OrdinalIgnoreCase)) return true; }
            else if (string.Equals(name, p, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    static object Run(ResultBuffer rb, bool write)
    {
        var a = rb.AsArray(); var db = HostApplicationServices.WorkingDatabase;
        string st = a[0].Value.ToString(), pat = a[1].Value.ToString();
        int clr = write ? Convert.ToInt32(a[2].Value) : 0, set = write ? Convert.ToInt32(a[3].Value) : 0;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            if (lt.ExtensionDictionary.IsNull) return null;
            var xd = (DBDictionary)tr.GetObject(lt.ExtensionDictionary, OpenMode.ForRead);
            if (!xd.Contains("ACAD_LAYERSTATES")) return null;
            var lsd = (DBDictionary)tr.GetObject(xd.GetAt("ACAD_LAYERSTATES"), OpenMode.ForRead);
            if (!lsd.Contains(st)) return null;
            var xr = (Xrecord)tr.GetObject(lsd.GetAt(st), write ? OpenMode.ForWrite : OpenMode.ForRead);
            var arr = xr.Data.AsArray(); int n = 0; string cur = null; bool started = false;
            var outl = new ResultBuffer();
            for (int i = 0; i < arr.Length; i++)
            {
                var t = arr[i];
                if (t.TypeCode == 330 || t.TypeCode == 8) { started = true; cur = null;
                    if (t.TypeCode == 8) cur = t.Value.ToString();
                    else { var id = (ObjectId)t.Value; if (!id.IsNull && id.IsValid && !id.IsErased) { var o = tr.GetObject(id, OpenMode.ForRead) as LayerTableRecord; if (o != null) cur = o.Name; } } }
                else if (t.TypeCode == 90 && started && cur != null && Match(cur, pat))
                {
                    int f = Convert.ToInt32(t.Value);
                    if (write) { arr[i] = new TypedValue(90, (f & ~clr) | set); }
                    outl.Add(new TypedValue((int)LispDataType.ListBegin));
                    outl.Add(new TypedValue((int)LispDataType.Text, cur));
                    outl.Add(new TypedValue((int)LispDataType.Int32, write ? ((f & ~clr) | set) : f));
                    outl.Add(new TypedValue((int)LispDataType.ListEnd));
                    n++; cur = null;
                }
            }
            int dropped = 0;
            if (write)
            {
                // entries holding a null object pointer (dead layer / linetype refs, no name) cannot be written back: drop them
                var keep = new List<TypedValue>(); var seg = new List<TypedValue>(); bool inEntry = false, bad = false;
                for (int i = 0; i <= arr.Length; i++)
                {
                    bool end = i == arr.Length;
                    bool entryStart = !end && (arr[i].TypeCode == 330 || arr[i].TypeCode == 8) && i + 1 < arr.Length && arr[i + 1].TypeCode == 90;
                    if (end || entryStart)
                    {
                        if (inEntry) { if (bad) dropped++; else keep.AddRange(seg); }
                        else { foreach (var h in seg) if (h.Value is ObjectId && ((ObjectId)h.Value).IsNull) throw new System.Exception("null id in header"); keep.AddRange(seg); }
                        seg.Clear(); bad = false; inEntry = true;
                        if (end) break;
                    }
                    var t = arr[i];
                    if (t.Value is ObjectId && ((ObjectId)t.Value).IsNull) bad = true;
                    seg.Add(t);
                }
                xr.Data = new ResultBuffer(keep.ToArray());
                lastDropped = dropped;
            }
            tr.Commit();
            if (write) return n;
            return outl;
        }
    }

    [LispFunction("lsflag")] public static object LsFlag(ResultBuffer rb) { try { return Run(rb, true); } catch (System.Exception ex) { return "ERR " + ex.Message + " @ " + ex.StackTrace.Replace("\n"," | "); } }
    [LispFunction("lslist")] public static object LsList(ResultBuffer rb) { return Run(rb, false); }
}
