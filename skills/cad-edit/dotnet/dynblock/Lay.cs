// Layout helpers for FULL AutoCAD's accoreconsole (loaded with dynblock.dll):
//   (laymove "Layout B" dx dy "H1" "H2" ...) -> deep-clone the given paper-space entities (all from ONE layout) into
//        layout "Layout B", shift the clones by (dx,dy) paper units, erase the originals. Dynamic blocks, attributes and
//        leader<->annotation links inside the set are kept (DeepCloneObjects + IdMapping). Returns the number of clones.
//   (layhandles "Layout A") -> list of handles of every entity in that layout's paper space (viewports included)
using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices.Core;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;

public class Lay
{
    static TypedValue[] A(ResultBuffer rb) { return rb == null ? new TypedValue[0] : rb.AsArray(); }

    static ObjectId LayoutBtr(Transaction tr, Database db, string name)
    {
        var ld = (DBDictionary)tr.GetObject(db.LayoutDictionaryId, OpenMode.ForRead);
        var lay = (Layout)tr.GetObject(ld.GetAt(name), OpenMode.ForRead);
        return lay.BlockTableRecordId;
    }

    [LispFunction("laymove")]
    public static object LayMove(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        string dst = a[0].Value.ToString();
        double dx = Convert.ToDouble(a[1].Value), dy = Convert.ToDouble(a[2].Value);
        var ids = new ObjectIdCollection();
        for (int i = 3; i < a.Length; i++)
            ids.Add(db.GetObjectId(false, new Handle(Convert.ToInt64(a[i].Value.ToString(), 16)), 0));
        if (ids.Count == 0) return 0;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var btrId = LayoutBtr(tr, db, dst);
            var map = new IdMapping();
            db.DeepCloneObjects(ids, btrId, map, false);
            var m = Matrix3d.Displacement(new Vector3d(dx, dy, 0));
            int n = 0;
            foreach (IdPair p in map)
            {
                if (!p.IsPrimary || !p.IsCloned) continue;
                var e = tr.GetObject(p.Value, OpenMode.ForWrite) as Entity;
                if (e == null) continue;
                e.TransformBy(m); n++;
            }
            foreach (ObjectId id in ids) { var e = (Entity)tr.GetObject(id, OpenMode.ForWrite); e.Erase(); }
            tr.Commit();
            return n;
        }
    }

    // (xattach "C:/full/path/x.dwg" "BLOCK NAME" "..\\relative\\x.dwg" x y "LAYER") -> attach (not overlay) an xref,
    //   store the relative path, insert one reference in MODEL space at (x,y), scale 1, rotation 0, on LAYER with
    //   ByLayer colour/linetype/lineweight. Returns the new reference's handle. Reuses the xref block if it already exists.
    [LispFunction("xattach")]
    public static object XAttach(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        string full = a[0].Value.ToString(), name = a[1].Value.ToString(), rel = a[2].Value.ToString();
        double x = Convert.ToDouble(a[3].Value), y = Convert.ToDouble(a[4].Value);
        string layer = a[5].Value.ToString();
        ObjectId bid;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            bid = bt.Has(name) ? bt[name] : ObjectId.Null;
            tr.Commit();
        }
        if (bid.IsNull) bid = db.AttachXref(full, name);
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var btr = (BlockTableRecord)tr.GetObject(bid, OpenMode.ForWrite);
            btr.PathName = rel;
            var ms = (BlockTableRecord)tr.GetObject(SymbolUtilityServices.GetBlockModelSpaceId(db), OpenMode.ForWrite);
            var br = new BlockReference(new Point3d(x, y, 0), bid);
            br.SetDatabaseDefaults(db);
            br.Layer = layer;
            br.ColorIndex = 256; br.Linetype = "BYLAYER"; br.LineWeight = LineWeight.ByLayer;
            ms.AppendEntity(br); tr.AddNewlyCreatedDBObject(br, true);
            tr.Commit();
            return br.Handle.ToString();
        }
    }

    // (vpadd "Layout" cx cy w h viewcx viewcy scale "LAYER" "1/2\" = 1'-0\"") -> new paper-space viewport in that layout:
    //   centre (cx,cy) and size w x h in paper units, looking at model point (viewcx,viewcy), plan view, CustomScale = scale
    //   (e.g. 1/24.0), on LAYER, annotation scale set when the named scale exists, display locked. Returns the handle.
    [LispFunction("vpadd")]
    public static object VpAdd(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        string lname = a[0].Value.ToString();
        double cx = Convert.ToDouble(a[1].Value), cy = Convert.ToDouble(a[2].Value);
        double w = Convert.ToDouble(a[3].Value), h = Convert.ToDouble(a[4].Value);
        double vx = Convert.ToDouble(a[5].Value), vy = Convert.ToDouble(a[6].Value);
        double sc = Convert.ToDouble(a[7].Value);
        string layer = a[8].Value.ToString();
        string anno = a.Length > 9 ? a[9].Value.ToString() : null;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var btr = (BlockTableRecord)tr.GetObject(LayoutBtr(tr, db, lname), OpenMode.ForWrite);
            var vp = new Viewport();
            vp.SetDatabaseDefaults(db);
            vp.CenterPoint = new Point3d(cx, cy, 0);
            vp.Width = w; vp.Height = h;
            vp.Layer = layer;
            btr.AppendEntity(vp); tr.AddNewlyCreatedDBObject(vp, true);
            vp.ViewDirection = Vector3d.ZAxis;
            vp.ViewTarget = Point3d.Origin;
            vp.ViewCenter = new Point2d(vx, vy);
            vp.CustomScale = sc;
            if (!string.IsNullOrEmpty(anno))
            {
                var occ = db.ObjectContextManager.GetContextCollection("ACDB_ANNOTATIONSCALES");
                var ctx = occ.GetContext(anno) as AnnotationScale;
                if (ctx != null) vp.AnnotationScale = ctx;
            }
            vp.On = true;
            vp.Locked = true;
            tr.Commit();
            return vp.Handle.ToString();
        }
    }

    // (vpedit "H" cx w dvx dvy) -> existing paper-space viewport: set centre X to cx and width to w (paper units; pass
    //   nil to keep), then shift its ViewCenter by (dvx,dvy) model units (DCS). Scale/height untouched. Works on locked
    //   viewports (entmod and PAN both fail in accoreconsole). Returns (cx w viewcx viewcy).
    [LispFunction("vpedit")]
    public static object VpEdit(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        var id = db.GetObjectId(false, new Handle(Convert.ToInt64(a[0].Value.ToString(), 16)), 0);
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var vp = (Viewport)tr.GetObject(id, OpenMode.ForWrite);
            if (a[1].TypeCode != (int)LispDataType.Nil) vp.CenterPoint = new Point3d(Convert.ToDouble(a[1].Value), vp.CenterPoint.Y, 0);
            if (a[2].TypeCode != (int)LispDataType.Nil) vp.Width = Convert.ToDouble(a[2].Value);
            double dvx = Convert.ToDouble(a[3].Value), dvy = a.Length > 4 ? Convert.ToDouble(a[4].Value) : 0.0;
            vp.ViewCenter = new Point2d(vp.ViewCenter.X + dvx, vp.ViewCenter.Y + dvy);
            var r = new ResultBuffer(new TypedValue((int)LispDataType.Double, vp.CenterPoint.X), new TypedValue((int)LispDataType.Double, vp.Width),
                                     new TypedValue((int)LispDataType.Double, vp.ViewCenter.X), new TypedValue((int)LispDataType.Double, vp.ViewCenter.Y));
            tr.Commit();
            return r;
        }
    }

    // (vpview "H" viewcx viewcy viewheight) -> set a viewport's ViewCenter (DCS) and ViewHeight directly (entmod and
    //   MSPACE/ZOOM both fail in accoreconsole). Used after SCALE-ing paper space, which keeps the zoom factor. Returns T.
    [LispFunction("vpview")]
    public static object VpView(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        var id = db.GetObjectId(false, new Handle(Convert.ToInt64(a[0].Value.ToString(), 16)), 0);
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var vp = (Viewport)tr.GetObject(id, OpenMode.ForWrite);
            vp.ViewCenter = new Point2d(Convert.ToDouble(a[1].Value), Convert.ToDouble(a[2].Value));
            vp.ViewHeight = Convert.ToDouble(a[3].Value);
            tr.Commit();
            return true;
        }
    }

    // (vpframe "H" cx cy width height) -> set a viewport's paper-space frame (CenterPoint, Width, Height); the view
    //   (ViewCenter/ViewHeight) is left alone, so pair with vpview to keep the zoom factor. Returns T.
    [LispFunction("vpframe")]
    public static object VpFrame(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        var id = db.GetObjectId(false, new Handle(Convert.ToInt64(a[0].Value.ToString(), 16)), 0);
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var vp = (Viewport)tr.GetObject(id, OpenMode.ForWrite);
            vp.CenterPoint = new Point3d(Convert.ToDouble(a[1].Value), Convert.ToDouble(a[2].Value), 0);
            vp.Width = Convert.ToDouble(a[3].Value);
            vp.Height = Convert.ToDouble(a[4].Value);
            tr.Commit();
            return true;
        }
    }

    // (ps2ms "H" "VPH") -> move a paper-space entity into model space through viewport VPH (like CHSPACE): deep-cloned
    //   (dynamic block data and attributes kept), scaled by ViewHeight/Height about the viewport centre, original erased.
    //   Returns the new handle.
    [LispFunction("ps2ms")]
    public static object Ps2Ms(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        var id = db.GetObjectId(false, new Handle(Convert.ToInt64(a[0].Value.ToString(), 16)), 0);
        var vid = db.GetObjectId(false, new Handle(Convert.ToInt64(a[1].Value.ToString(), 16)), 0);
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var vp = (Viewport)tr.GetObject(vid, OpenMode.ForRead);
            double s = vp.ViewHeight / vp.Height;
            var m = Matrix3d.Displacement(new Vector3d(vp.ViewCenter.X, vp.ViewCenter.Y, 0))
                  * Matrix3d.Scaling(s, Point3d.Origin)
                  * Matrix3d.Displacement(Point3d.Origin - vp.CenterPoint);
            var msId = SymbolUtilityServices.GetBlockModelSpaceId(db);
            var ids = new ObjectIdCollection(); ids.Add(id);
            var map = new IdMapping();
            db.DeepCloneObjects(ids, msId, map, false);
            var nid = map[id].Value;
            var ne = (Entity)tr.GetObject(nid, OpenMode.ForWrite);
            ne.TransformBy(m);
            var oe = (Entity)tr.GetObject(id, OpenMode.ForWrite); oe.Erase();
            tr.Commit();
            return ne.Handle.ToString();
        }
    }

    // (entimport "C:/src.dwg" "H1,H2,..." dx dy) -> copy model-space entities (by handle) from another drawing into this
    //   drawing's model space (WblockClone: tables, dynamic blocks, attributes kept; same-name blocks/layers/styles keep
    //   THIS drawing's definition), then move them by (dx,dy). Returns "n|newH1,newH2,...".
    [LispFunction("entimport")]
    public static object EntImport(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        string path = a[0].Value.ToString();
        string[] hs = a[1].Value.ToString().Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
        double dx = Convert.ToDouble(a[2].Value), dy = Convert.ToDouble(a[3].Value);
        var outH = new List<string>();
        using (var src = new Database(false, true))
        {
            src.ReadDwgFile(path, System.IO.FileShare.Read, true, "");
            src.CloseInput(true);
            var ids = new ObjectIdCollection();
            foreach (var h in hs)
            {
                ObjectId id;
                if (src.TryGetObjectId(new Handle(Convert.ToInt64(h.Trim(), 16)), out id) && !id.IsErased) ids.Add(id);
            }
            var map = new IdMapping();
            var msId = SymbolUtilityServices.GetBlockModelSpaceId(db);
            src.WblockCloneObjects(ids, msId, map, DuplicateRecordCloning.Ignore, false);
            using (var tr = db.TransactionManager.StartTransaction())
            {
                var m = Matrix3d.Displacement(new Vector3d(dx, dy, 0));
                foreach (ObjectId sid in ids)
                {
                    if (!map.Contains(sid)) continue;
                    var p = map[sid];
                    if (!p.IsCloned) continue;
                    var ent = tr.GetObject(p.Value, OpenMode.ForWrite) as Entity;
                    if (ent == null) continue;
                    ent.TransformBy(m);
                    outH.Add(ent.Handle.ToString());
                }
                tr.Commit();
            }
        }
        return outH.Count.ToString() + "|" + string.Join(",", outH);
    }


    // (psimport "C:/src.dwg" "H1,H2,..." "Dst Layout" dx dy) -> copy entities (by handle, any space, viewports included)
    //   from another drawing into layout "Dst Layout" of this drawing (WblockClone: dynamic blocks, attributes, leader links,
    //   viewport frozen-layer lists and annotation scales kept; same-name blocks/layers/styles keep THIS drawing's
    //   definition), then move them by (dx,dy). Returns "n|newH1,newH2,..." in input order (missing -> "-").
    [LispFunction("psimport")]
    public static object PsImport(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        string path = a[0].Value.ToString();
        string[] hs = a[1].Value.ToString().Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
        string dst = a[2].Value.ToString();
        double dx = Convert.ToDouble(a[3].Value), dy = Convert.ToDouble(a[4].Value);
        var outH = new List<string>(); int n = 0;
        using (var src = new Database(false, true))
        {
            src.ReadDwgFile(path, System.IO.FileShare.Read, true, "");
            src.CloseInput(true);
            var ids = new ObjectIdCollection(); var order = new List<ObjectId>();
            foreach (var h in hs)
            {
                ObjectId id;
                if (src.TryGetObjectId(new Handle(Convert.ToInt64(h.Trim(), 16)), out id) && !id.IsErased) { ids.Add(id); order.Add(id); }
                else order.Add(ObjectId.Null);
            }
            ObjectId btr;
            using (var tr = db.TransactionManager.StartTransaction()) { btr = LayoutBtr(tr, db, dst); tr.Commit(); }
            var map = new IdMapping();
            src.WblockCloneObjects(ids, btr, map, DuplicateRecordCloning.Ignore, false);
            using (var tr = db.TransactionManager.StartTransaction())
            {
                var m = Matrix3d.Displacement(new Vector3d(dx, dy, 0));
                foreach (ObjectId sid in order)
                {
                    if (sid.IsNull || !map.Contains(sid) || !map[sid].IsCloned) { outH.Add("-"); continue; }
                    var ent = tr.GetObject(map[sid].Value, OpenMode.ForWrite) as Entity;
                    if (ent == null) { outH.Add("-"); continue; }
                    ent.TransformBy(m); n++;
                    outH.Add(ent.Handle.ToString());
                }
                tr.Commit();
            }
        }
        return n.ToString() + "|" + string.Join(",", outH);
    }

    // (dynname "H") -> effective (dynamic parent) block name of a block reference, e.g. "*U21" -> "ELEVATION MARKER"
    [LispFunction("dynname")]
    public static object DynName(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        var id = db.GetObjectId(false, new Handle(Convert.ToInt64(a[0].Value.ToString(), 16)), 0);
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var br = tr.GetObject(id, OpenMode.ForRead) as BlockReference;
            if (br == null) return null;
            var b = (BlockTableRecord)tr.GetObject(br.IsDynamicBlock ? br.DynamicBlockTableRecord : br.BlockTableRecord, OpenMode.ForRead);
            string n = b.Name; tr.Commit(); return n;
        }
    }

    // (blkhatchbottom "BLOCK") -> inside a block definition, move every HATCH to the bottom of the block's draw order
    //   (same as BEDIT > DRAWORDER > Send to Back on the hatches) so masking fills sit under the block's own lines.
    [LispFunction("blkhatchbottom")]
    public static object BlkHatchBottom(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            if (!bt.Has(a[0].Value.ToString())) return null;
            var btr = (BlockTableRecord)tr.GetObject(bt[a[0].Value.ToString()], OpenMode.ForRead);
            var ids = new ObjectIdCollection();
            foreach (ObjectId id in btr) if (id.ObjectClass.DxfName == "HATCH") ids.Add(id);
            if (ids.Count > 0) { var dot = (DrawOrderTable)tr.GetObject(btr.DrawOrderTableId, OpenMode.ForWrite); dot.MoveToBottom(ids); }
            tr.Commit(); return ids.Count;
        }
    }

    // (blkaddline "BLOCK" "LAYER" x1 y1 x2 y2) -> append a ByLayer LINE to a block definition (all references update)
    [LispFunction("blkaddline")]
    public static object BlkAddLine(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            var btr = (BlockTableRecord)tr.GetObject(bt[a[0].Value.ToString()], OpenMode.ForWrite);
            var ln = new Line(new Point3d(Convert.ToDouble(a[2].Value), Convert.ToDouble(a[3].Value), 0), new Point3d(Convert.ToDouble(a[4].Value), Convert.ToDouble(a[5].Value), 0));
            ln.SetDatabaseDefaults(db); ln.Layer = a[1].Value.ToString();
            ln.ColorIndex = 256; ln.Linetype = "BYLAYER"; ln.LineWeight = LineWeight.ByLayer; ln.LinetypeScale = 1.0;
            btr.AppendEntity(ln); tr.AddNewlyCreatedDBObject(ln, true);
            tr.Commit(); return ln.Handle.ToString();
        }
    }

    // (blkaddhatch "BLOCK" "LAYER" "PATTERN" scale angle x1 y1 x2 y2) -> append a ByLayer predefined-pattern hatch over the
    //   rectangle (x1,y1)-(x2,y2) to a block definition (or "*Model_Space"). Returns the handle.
    [LispFunction("blkaddhatch")]
    public static object BlkAddHatch(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            string bn = a[0].Value.ToString();
            var btr = (BlockTableRecord)tr.GetObject(bn == "*Model_Space" ? SymbolUtilityServices.GetBlockModelSpaceId(db) : bt[bn], OpenMode.ForWrite);
            var h = new Hatch(); h.SetDatabaseDefaults(db);
            btr.AppendEntity(h); tr.AddNewlyCreatedDBObject(h, true);
            h.Layer = a[1].Value.ToString(); h.ColorIndex = 256; h.Linetype = "BYLAYER"; h.LineWeight = LineWeight.ByLayer;
            h.SetHatchPattern(HatchPatternType.PreDefined, a[2].Value.ToString());
            h.PatternScale = Convert.ToDouble(a[3].Value); h.PatternAngle = Convert.ToDouble(a[4].Value);
            h.SetHatchPattern(HatchPatternType.PreDefined, a[2].Value.ToString());
            double x1 = Convert.ToDouble(a[5].Value), y1 = Convert.ToDouble(a[6].Value), x2 = Convert.ToDouble(a[7].Value), y2 = Convert.ToDouble(a[8].Value);
            var pts = new Point2dCollection { new Point2d(x1, y1), new Point2d(x2, y1), new Point2d(x2, y2), new Point2d(x1, y2), new Point2d(x1, y1) };
            var bul = new DoubleCollection { 0, 0, 0, 0, 0 };
            h.AppendLoop(HatchLoopTypes.Polyline, pts, bul);
            h.EvaluateHatch(true);
            tr.Commit(); return h.Handle.ToString();
        }
    }

    [LispFunction("layhandles")]
    public static object LayHandles(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        var res = new ResultBuffer();
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var btr = (BlockTableRecord)tr.GetObject(LayoutBtr(tr, db, a[0].Value.ToString()), OpenMode.ForRead);
            foreach (ObjectId id in btr) res.Add(new TypedValue((int)LispDataType.Text, id.Handle.ToString()));
            tr.Commit();
        }
        return res.AsArray().Length == 0 ? null : res;   // empty ResultBuffer -> ADS request error; return nil instead
    }
}
