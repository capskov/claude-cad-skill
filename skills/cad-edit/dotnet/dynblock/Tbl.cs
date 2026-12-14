// Table helpers for FULL AutoCAD's accoreconsole (loaded with dynblock.dll):
//   (tblrows "B096D")                    -> number of rows
//   (tblrowh "B096D" 1)                  -> row height (drawing units)
//   (tblinsrow "B096D" 2 1)              -> insert one row at index 2, format inherited from row 1; T
//   (tblset  "B096D" 2 0 "AL.2")         -> set cell text (keeps cell style); T
//   (tblget  "B096D" 2 0)                -> cell text
//   (tblcols "B096D") -> number of columns ; (tblcolw "B096D" 0 [w]) -> get / set column width
//   (tbldelcols "B096D" 4 3) -> delete 3 columns starting at 4; T
//   (tblsetval "B096D" r c "txt") -> set the cell VALUE (data) as well as its text; T
//   (tblborders "B096D" r c) -> "T:ci/lw/vis B:.. L:.. R:.." ; (tblsetborder "B096D" r c "B" 5) -> set one edge's ACI color
//   (tblregen "B096D")                   -> rebuild the table graphics block (call after edits, before saving); T
using System;
using Autodesk.AutoCAD.ApplicationServices.Core;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;

public class Tbl
{
    static TypedValue[] A(ResultBuffer rb) { return rb == null ? new TypedValue[0] : rb.AsArray(); }
    static Table Get(Transaction tr, string h, OpenMode m)
    {
        var db = HostApplicationServices.WorkingDatabase;
        var id = db.GetObjectId(false, new Handle(Convert.ToInt64(h, 16)), 0);
        return tr.GetObject(id, m) as Table;
    }
    static int I(TypedValue v) { return Convert.ToInt32(v.Value); }

    [LispFunction("tblrows")]
    public static object Rows(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction()) { var t = Get(tr, a[0].Value.ToString(), OpenMode.ForRead); tr.Commit(); return t.Rows.Count; }
    }
    [LispFunction("tblrowh")]
    public static object RowH(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction()) { var t = Get(tr, a[0].Value.ToString(), OpenMode.ForRead); var h = t.Rows[I(a[1])].Height; tr.Commit(); return h; }
    }
    [LispFunction("tblinsrow")]
    public static object InsRow(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var t = Get(tr, a[0].Value.ToString(), OpenMode.ForWrite);
            int at = I(a[1]), from = I(a[2]);
            var h = t.Rows[from].Height;
            t.InsertRowsAndInherit(at, from, 1);
            t.Rows[at].Height = h;
            t.GenerateLayout(); t.RecomputeTableBlock(true); tr.Commit(); return true;
        }
    }
    [LispFunction("tblset")]
    public static object Set(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var t = Get(tr, a[0].Value.ToString(), OpenMode.ForWrite);
            t.Cells[I(a[1]), I(a[2])].TextString = a[3].Value.ToString();
            t.GenerateLayout(); tr.Commit(); return true;
        }
    }
    [LispFunction("tblget")]
    public static object GetText(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction()) { var t = Get(tr, a[0].Value.ToString(), OpenMode.ForRead); var s = t.Cells[I(a[1]), I(a[2])].TextString; tr.Commit(); return s; }
    }

    [LispFunction("tblregen")]
    public static object Regen(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var t = Get(tr, a[0].Value.ToString(), OpenMode.ForWrite);
            t.GenerateLayout(); t.RecomputeTableBlock(true); tr.Commit(); return true;
        }
    }

    [LispFunction("tblcols")]
    public static object Cols(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction()) { var t = Get(tr, a[0].Value.ToString(), OpenMode.ForRead); tr.Commit(); return t.Columns.Count; }
    }
    [LispFunction("tblcolw")]
    public static object ColW(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var t = Get(tr, a[0].Value.ToString(), a.Length > 2 ? OpenMode.ForWrite : OpenMode.ForRead);
            int c = I(a[1]);
            if (a.Length > 2) { t.Columns[c].Width = Convert.ToDouble(a[2].Value); t.GenerateLayout(); t.RecomputeTableBlock(true); }
            var w = t.Columns[c].Width; tr.Commit(); return w;
        }
    }
    [LispFunction("tbldelcols")]
    public static object DelCols(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var t = Get(tr, a[0].Value.ToString(), OpenMode.ForWrite);
            t.DeleteColumns(I(a[1]), I(a[2])); t.GenerateLayout(); t.RecomputeTableBlock(true); tr.Commit(); return true;
        }
    }

    // (tblinscol "B096D" at width n) -> insert n columns at index at, each width wide, format inherited from the column to the left; T
    [LispFunction("tblinscol")]
    public static object InsCol(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var t = Get(tr, a[0].Value.ToString(), OpenMode.ForWrite);
            int at = I(a[1]); double w = Convert.ToDouble(a[2].Value); int n = a.Length > 3 ? I(a[3]) : 1;
            t.InsertColumnsAndInherit(at, at > 0 ? at - 1 : 0, n);
            for (int i = 0; i < n; i++) t.Columns[at + i].Width = w;
            t.GenerateLayout(); t.RecomputeTableBlock(true); tr.Commit(); return true;
        }
    }

    [LispFunction("tblsetval")]
    public static object SetVal(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var t = Get(tr, a[0].Value.ToString(), OpenMode.ForWrite);
            var cell = t.Cells[I(a[1]), I(a[2])]; var s = a[3].Value.ToString();
            cell.Value = s; cell.TextString = s;
            t.GenerateLayout(); tr.Commit(); return true;
        }
    }

    [LispFunction("tbldelrows")]
    public static object DelRows(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var t = Get(tr, a[0].Value.ToString(), OpenMode.ForWrite);
            t.DeleteRows(I(a[1]), I(a[2])); t.GenerateLayout(); t.RecomputeTableBlock(true); tr.Commit(); return true;
        }
    }

    [LispFunction("tblsetrowh")]
    public static object SetRowH(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var t = Get(tr, a[0].Value.ToString(), OpenMode.ForWrite);
            t.Rows[I(a[1])].Height = Convert.ToDouble(a[2].Value); t.GenerateLayout(); t.RecomputeTableBlock(true);
            var h = t.Rows[I(a[1])].Height; tr.Commit(); return h;
        }
    }

    // (tblcellblk "9AFF9" r c) -> block name shown in the cell, or nil
    [LispFunction("tblcellblk")]
    public static object CellBlk(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var t = Get(tr, a[0].Value.ToString(), OpenMode.ForRead);
            var cell = t.Cells[I(a[1]), I(a[2])]; object res = null;
            if (cell.Contents.Count > 0 && !cell.Contents[0].BlockTableRecordId.IsNull)
                res = ((BlockTableRecord)tr.GetObject(cell.Contents[0].BlockTableRecordId, OpenMode.ForRead)).Name;
            tr.Commit(); return res;
        }
    }
    // (tblclear "9AFF9" r c) -> remove all contents (text / block) from a cell; T
    [LispFunction("tblclear")]
    public static object Clear(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var t = Get(tr, a[0].Value.ToString(), OpenMode.ForWrite);
            t.Cells[I(a[1]), I(a[2])].Contents.Clear(); t.GenerateLayout(); tr.Commit(); return true;
        }
    }
    // (tblcopyblk "9AFF9" srcR srcC dstR dstC) -> put the same block (same scale / autoscale / rotation) as the source cell into the target cell; T
    [LispFunction("tblcopyblk")]
    public static object CopyBlk(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var t = Get(tr, a[0].Value.ToString(), OpenMode.ForWrite);
            var src = t.Cells[I(a[1]), I(a[2])].Contents[0];
            var dst = t.Cells[I(a[3]), I(a[4])];
            dst.Contents.Clear();
            dst.BlockTableRecordId = src.BlockTableRecordId;
            var c = dst.Contents[0];
            c.IsAutoScale = src.IsAutoScale; if (!src.IsAutoScale) c.Scale = src.Scale; c.Rotation = src.Rotation;
            dst.Alignment = t.Cells[I(a[1]), I(a[2])].Alignment;
            t.GenerateLayout(); tr.Commit(); return true;
        }
    }

    // (mlsettext "9B14B" "new contents") -> replace a multileader's MText contents through the API, keeping width / columns; T
    [LispFunction("mlsettext")]
    public static object MlSetText(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var id = db.GetObjectId(false, new Handle(Convert.ToInt64(a[0].Value.ToString(), 16)), 0);
            var ml = (MLeader)tr.GetObject(id, OpenMode.ForWrite);
            var mt = ml.MText; mt.Contents = a[1].Value.ToString(); ml.MText = mt;
            tr.Commit(); return true;
        }
    }

    // (mlhex "SRC" "03" x y tipx1 tipy1 [tipx2 tipy2 ...]) -> clone a block-content multileader (keynote hexagon),
    // move its block to x,y, set every non-constant attribute to the value, drop its leaders and add one leader
    // line per tip point. Returns the new handle.
    [LispFunction("mlhex")]
    public static object MlHex(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var sid = db.GetObjectId(false, new Handle(Convert.ToInt64(a[0].Value.ToString(), 16)), 0);
            var src = (MLeader)tr.GetObject(sid, OpenMode.ForRead);
            var ml = (MLeader)src.Clone();
            var ms = (BlockTableRecord)tr.GetObject(src.OwnerId, OpenMode.ForWrite);   // same space as the source (model or a layout)
            ms.AppendEntity(ml); tr.AddNewlyCreatedDBObject(ml, true);
            string val = a[1].Value.ToString();
            ml.BlockPosition = new Autodesk.AutoCAD.Geometry.Point3d(Convert.ToDouble(a[2].Value), Convert.ToDouble(a[3].Value), 0);
            var btr = (BlockTableRecord)tr.GetObject(ml.BlockContentId, OpenMode.ForRead);
            foreach (ObjectId oid in btr)
            {
                var ad = tr.GetObject(oid, OpenMode.ForRead) as AttributeDefinition;
                if (ad != null && !ad.Constant) { var ar = ml.GetBlockAttribute(oid); ar.TextString = val; ml.SetBlockAttribute(oid, ar); }
            }
            foreach (int li in ml.GetLeaderIndexes()) ml.RemoveLeader(li);
            for (int i = 4; i + 1 < a.Length; i += 2)
                ml.AddLeaderLine(new Autodesk.AutoCAD.Geometry.Point3d(Convert.ToDouble(a[i].Value), Convert.ToDouble(a[i + 1].Value), 0));
            var h = ml.Handle.ToString(); tr.Commit(); return h;
        }
    }

    // (mlhexd "SRC" "n" x y dog tipx tipy ...) -> like mlhex, but only the HEX attribute gets "n" (others cleared)
    //   and the landing gets a horizontal dogleg of length dog (model units). Returns handle.
    [LispFunction("mlhexd")]
    public static object MlHexD(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var sid = db.GetObjectId(false, new Handle(Convert.ToInt64(a[0].Value.ToString(), 16)), 0);
            var src = (MLeader)tr.GetObject(sid, OpenMode.ForRead);
            var ml = (MLeader)src.Clone();
            var ms = (BlockTableRecord)tr.GetObject(src.OwnerId, OpenMode.ForWrite);
            ms.AppendEntity(ml); tr.AddNewlyCreatedDBObject(ml, true);
            string val = a[1].Value.ToString();
            ml.BlockPosition = new Autodesk.AutoCAD.Geometry.Point3d(Convert.ToDouble(a[2].Value), Convert.ToDouble(a[3].Value), 0);
            var btr = (BlockTableRecord)tr.GetObject(ml.BlockContentId, OpenMode.ForRead);
            foreach (ObjectId oid in btr)
            {
                var ad = tr.GetObject(oid, OpenMode.ForRead) as AttributeDefinition;
                if (ad != null && !ad.Constant) { var ar = ml.GetBlockAttribute(oid); ar.TextString = ad.Tag.ToUpper() == "HEX" ? val : ""; ml.SetBlockAttribute(oid, ar); }
            }
            foreach (int li in ml.GetLeaderIndexes()) ml.RemoveLeader(li);
            ml.EnableDogleg = true; ml.DoglegLength = Convert.ToDouble(a[4].Value);
            for (int i = 5; i + 1 < a.Length; i += 2)
                ml.AddLeaderLine(new Autodesk.AutoCAD.Geometry.Point3d(Convert.ToDouble(a[i].Value), Convert.ToDouble(a[i + 1].Value), 0));
            var h = ml.Handle.ToString(); tr.Commit(); return h;
        }
    }

    // (mlwidth "H" w) -> set the MText width of an MText multileader (keeps contents/style). Returns T.
    [LispFunction("mlwidth")]
    public static object MlWidth(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var id = db.GetObjectId(false, new Handle(Convert.ToInt64(a[0].Value.ToString(), 16)), 0);
            var ml = (MLeader)tr.GetObject(id, OpenMode.ForWrite);
            var mt = ml.MText; mt.Width = Convert.ToDouble(a[1].Value); ml.MText = mt;
            tr.Commit(); return true;
        }
    }

    // (mltexth "H" h) -> set the text height of an MText multileader (drawing units, i.e. already times its Scale):
    //   needed after mlnote changes Scale, because the clone then falls back to the style height x Scale. Returns T.
    [LispFunction("mltexth")]
    public static object MlTextH(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var id = db.GetObjectId(false, new Handle(Convert.ToInt64(a[0].Value.ToString(), 16)), 0);
            var ml = (MLeader)tr.GetObject(id, OpenMode.ForWrite);
            double h = Convert.ToDouble(a[1].Value);
            ml.TextHeight = h / ml.Scale;
            var mt = ml.MText; mt.TextHeight = h; ml.MText = mt;
            tr.Commit(); return true;
        }
    }

    // (mlmake "SRC" "text" edgex topy tipx tipy width texth arrow dogleg) -> clone an MText multileader at Scale 1
    //   (non-annotative), absolute text height / arrow / dogleg in drawing units. Text box MIDDLE at topy; if the tip is
    //   right of the text, edgex is the box's RIGHT edge and the text is right-aligned (left-column note), else edgex is
    //   the LEFT edge, left-aligned. One leader to the tip with a horizontal landing. Returns the new handle.
    [LispFunction("mlmake")]
    public static object MlMake(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var sid = db.GetObjectId(false, new Handle(Convert.ToInt64(a[0].Value.ToString(), 16)), 0);
            var src = (MLeader)tr.GetObject(sid, OpenMode.ForRead);
            var ml = (MLeader)src.Clone();
            var ms = (BlockTableRecord)tr.GetObject(SymbolUtilityServices.GetBlockModelSpaceId(db), OpenMode.ForWrite);
            ms.AppendEntity(ml); tr.AddNewlyCreatedDBObject(ml, true);
            if (ml.Annotative == AnnotativeStates.True) ml.Annotative = AnnotativeStates.False;
            ml.Scale = 1.0;
            foreach (int li in ml.GetLeaderIndexes()) ml.RemoveLeader(li);
            double ex = Convert.ToDouble(a[2].Value), ty = Convert.ToDouble(a[3].Value);
            double px = Convert.ToDouble(a[4].Value), py = Convert.ToDouble(a[5].Value);
            double w = Convert.ToDouble(a[6].Value), th = Convert.ToDouble(a[7].Value);
            bool leftNote = px > ex;   // tip right of the text edge -> note sits left of its leader
            ml.TextHeight = th; ml.ArrowSize = Convert.ToDouble(a[8].Value);
            ml.EnableLanding = true; ml.EnableDogleg = true; ml.DoglegLength = Convert.ToDouble(a[9].Value);
            ml.TextAlignmentType = leftNote ? TextAlignmentType.RightAlignment : TextAlignmentType.LeftAlignment;
            var mt = ml.MText; mt.Contents = a[1].Value.ToString(); mt.TextHeight = th; mt.Width = w;
            mt.Attachment = leftNote ? AttachmentPoint.MiddleRight : AttachmentPoint.MiddleLeft;
            mt.Location = new Autodesk.AutoCAD.Geometry.Point3d(ex, ty, 0);
            ml.MText = mt;
            int idx = ml.AddLeaderLine(new Autodesk.AutoCAD.Geometry.Point3d(px, py, 0));
            foreach (int li in ml.GetLeaderIndexes())
                ml.SetDogleg(li, new Autodesk.AutoCAD.Geometry.Vector3d(leftNote ? -1 : 1, 0, 0));
            var m2 = ml.MText; m2.Location = new Autodesk.AutoCAD.Geometry.Point3d(ex, ty, 0); ml.MText = m2;
            var h = ml.Handle.ToString(); tr.Commit(); return h;
        }
    }

    // (mlarrow "H" size) -> arrowhead size of a multileader in drawing units (already times its Scale). Returns T.
    [LispFunction("mlarrow")]
    public static object MlArrow(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var id = db.GetObjectId(false, new Handle(Convert.ToInt64(a[0].Value.ToString(), 16)), 0);
            var ml = (MLeader)tr.GetObject(id, OpenMode.ForWrite);
            ml.ArrowSize = Convert.ToDouble(a[1].Value) / ml.Scale;
            tr.Commit(); return true;
        }
    }

    // (mlnote "SRC" "LINE1\PLINE2" textx texty tipx tipy scale) -> clone an MText multileader (same style/layer/arrow),
    //   set overall scale, text and text location, replace its leaders by one leader to (tipx,tipy). Returns handle.
    [LispFunction("mlnote")]
    public static object MlNote(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var sid = db.GetObjectId(false, new Handle(Convert.ToInt64(a[0].Value.ToString(), 16)), 0);
            var src = (MLeader)tr.GetObject(sid, OpenMode.ForRead);
            var ml = (MLeader)src.Clone();
            var ms = (BlockTableRecord)tr.GetObject(SymbolUtilityServices.GetBlockModelSpaceId(db), OpenMode.ForWrite);
            ms.AppendEntity(ml); tr.AddNewlyCreatedDBObject(ml, true);
            if (!(a[6].Value is string))
            {
                if (ml.Annotative == AnnotativeStates.True) ml.Annotative = AnnotativeStates.False;
                ml.Scale = Convert.ToDouble(a[6].Value);
            }
            foreach (int li in ml.GetLeaderIndexes()) ml.RemoveLeader(li);
            var mt = ml.MText; mt.Contents = a[1].Value.ToString(); mt.Width = 0;
            mt.Location = new Autodesk.AutoCAD.Geometry.Point3d(Convert.ToDouble(a[2].Value), Convert.ToDouble(a[3].Value), 0);
            ml.MText = mt;
            ml.AddLeaderLine(new Autodesk.AutoCAD.Geometry.Point3d(Convert.ToDouble(a[4].Value), Convert.ToDouble(a[5].Value), 0));
            var h = ml.Handle.ToString(); tr.Commit(); return h;
        }
    }

    // (mlnotel "SRC" "contents" textx texty tipx tipy "LAYOUT" frame) -> clone an MText multileader into the named
    //   layout's paper space (non-annotative, scale 1), set text/location, one leader to tip; frame T = text frame on.
    [LispFunction("mlnotel")]
    public static object MlNoteL(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var sid = db.GetObjectId(false, new Handle(Convert.ToInt64(a[0].Value.ToString(), 16)), 0);
            var src = (MLeader)tr.GetObject(sid, OpenMode.ForRead);
            var lm = LayoutManager.Current; var lid = lm.GetLayoutId(a[6].Value.ToString());
            var lay = (Layout)tr.GetObject(lid, OpenMode.ForRead);
            var ps = (BlockTableRecord)tr.GetObject(lay.BlockTableRecordId, OpenMode.ForWrite);
            var ml = (MLeader)src.Clone();
            ps.AppendEntity(ml); tr.AddNewlyCreatedDBObject(ml, true);
            if (ml.Annotative == AnnotativeStates.True) ml.Annotative = AnnotativeStates.False;
            ml.Scale = 1.0;
            foreach (int li in ml.GetLeaderIndexes()) ml.RemoveLeader(li);
            bool fr = a.Length > 7 && a[7].TypeCode != (int)LispDataType.Nil;
            var mt = ml.MText; mt.Contents = a[1].Value.ToString(); mt.Width = 0;
            mt.Location = new Autodesk.AutoCAD.Geometry.Point3d(Convert.ToDouble(a[2].Value), Convert.ToDouble(a[3].Value), 0);
            if (fr) { mt.BackgroundFill = true; mt.UseBackgroundColor = true; mt.BackgroundScaleFactor = 1.25; }
            ml.MText = mt;
            ml.AddLeaderLine(new Autodesk.AutoCAD.Geometry.Point3d(Convert.ToDouble(a[4].Value), Convert.ToDouble(a[5].Value), 0));
            ml.EnableFrameText = a.Length > 7 && a[7].TypeCode != (int)LispDataType.Nil;
            var h = ml.Handle.ToString(); tr.Commit(); return h;
        }
    }

    // (mlinfo "H") -> ("contents" textx texty tipx tipy) for an MText multileader (first leader line, first vertex)
    [LispFunction("mlinfo")]
    public static object MlInfo(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var id = db.GetObjectId(false, new Handle(Convert.ToInt64(a[0].Value.ToString(), 16)), 0);
            var ml = (MLeader)tr.GetObject(id, OpenMode.ForRead);
            var r = new ResultBuffer();
            var mt = ml.MText;
            r.Add(new TypedValue((int)LispDataType.Text, mt.Contents));
            r.Add(new TypedValue((int)LispDataType.Double, mt.Location.X)); r.Add(new TypedValue((int)LispDataType.Double, mt.Location.Y));
            var lds = ml.GetLeaderIndexes();
            System.Collections.ArrayList lls = lds.Count > 0 ? ml.GetLeaderLineIndexes((int)lds[0]) : new System.Collections.ArrayList();
            if (lls.Count > 0) { var v = ml.GetFirstVertex((int)lls[0]); r.Add(new TypedValue((int)LispDataType.Double, v.X)); r.Add(new TypedValue((int)LispDataType.Double, v.Y)); }
            tr.Commit(); return r;
        }
    }

    // (mlanno "H" "1\" = 1'-0\"") -> make a multileader annotative and give it exactly this annotation scale. Returns T/nil.
    [LispFunction("mlanno")]
    public static object MlAnno(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var id = db.GetObjectId(false, new Handle(Convert.ToInt64(a[0].Value.ToString(), 16)), 0);
            var ml = (MLeader)tr.GetObject(id, OpenMode.ForWrite);
            var occ = db.ObjectContextManager.GetContextCollection("ACDB_ANNOTATIONSCALES");
            var want = occ.GetContext(a[1].Value.ToString());
            if (want == null) { tr.Commit(); return null; }
            ml.Annotative = AnnotativeStates.True;
            if (!ml.HasContext(want)) ml.AddContext(want);
            foreach (ObjectContext c in occ) if (c.Name != want.Name && ml.HasContext(c)) ml.RemoveContext(c);
            tr.Commit(); return true;
        }
    }

    // (mldogleg "H" len) -> horizontal landing on every leader of a multileader: dogleg on, pointing toward the text,
    //   length len (drawing units). Returns the number of leaders changed.
    [LispFunction("mldogleg")]
    public static object MlDogleg(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var id = db.GetObjectId(false, new Handle(Convert.ToInt64(a[0].Value.ToString(), 16)), 0);
            var ml = (MLeader)tr.GetObject(id, OpenMode.ForWrite);
            double len = Convert.ToDouble(a[1].Value);
            ml.EnableDogleg = true; ml.EnableLanding = true;
            int n = 0; double tx = ml.MText.Location.X;
            foreach (int li in ml.GetLeaderIndexes())
            {
                var lls = ml.GetLeaderLineIndexes(li);
                double px = lls.Count > 0 ? ml.GetFirstVertex((int)lls[0]).X : tx - 1;
                ml.SetDogleg(li, new Autodesk.AutoCAD.Geometry.Vector3d(tx >= px ? 1 : -1, 0, 0));
                ml.SetDoglegLength(li, len); n++;
            }
            tr.Commit(); return n;
        }
    }

    // (mltextto "H" x y) -> move only the text of an MText multileader to (x,y); arrow heads stay where they are.
    [LispFunction("mltextto")]
    public static object MlTextTo(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var id = db.GetObjectId(false, new Handle(Convert.ToInt64(a[0].Value.ToString(), 16)), 0);
            var ml = (MLeader)tr.GetObject(id, OpenMode.ForWrite);
            var mt = ml.MText; mt.Location = new Autodesk.AutoCAD.Geometry.Point3d(Convert.ToDouble(a[1].Value), Convert.ToDouble(a[2].Value), 0); ml.MText = mt;
            tr.Commit(); return true;
        }
    }

    // (annoset "1A2B" "1/4\" = 1'-0\"") -> make the object carry exactly this annotation scale (adds it, removes every other); returns the number of scales removed, or nil
    [LispFunction("annoset")]
    public static object AnnoSet(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var id = db.GetObjectId(false, new Handle(Convert.ToInt64(a[0].Value.ToString(), 16)), 0);
            var ent = (Entity)tr.GetObject(id, OpenMode.ForWrite);
            var occ = db.ObjectContextManager.GetContextCollection("ACDB_ANNOTATIONSCALES");
            var want = occ.GetContext(a[1].Value.ToString());
            if (want == null) { tr.Commit(); return null; }
            if (!ent.HasContext(want)) ent.AddContext(want);
            int n = 0;
            foreach (ObjectContext c in occ)
                if (c.Name != want.Name && ent.HasContext(c)) { ent.RemoveContext(c); n++; }
            tr.Commit(); return n;
        }
    }

    // (tblborders "B096D" r c) -> "T:ci/lw/vis B:.. L:.. R:.." ; (tblsetborder "B096D" r c "B" 5) -> T  (edge T/B/L/R, ACI color)
    static string BS(CellBorder b) { return b.Color.ColorIndex + "/" + (int)b.LineWeight + "/" + (b.IsVisible.HasValue ? b.IsVisible.Value.ToString() : "-"); }
    [LispFunction("tblborders")]
    public static object Borders(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var t = Get(tr, a[0].Value.ToString(), OpenMode.ForRead); var c = t.Cells[I(a[1]), I(a[2])];
            var s = "T:" + BS(c.Borders.Top) + " B:" + BS(c.Borders.Bottom) + " L:" + BS(c.Borders.Left) + " R:" + BS(c.Borders.Right);
            tr.Commit(); return s;
        }
    }
    [LispFunction("tblsetborder")]
    public static object SetBorder(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var t = Get(tr, a[0].Value.ToString(), OpenMode.ForWrite); var c = t.Cells[I(a[1]), I(a[2])];
            var e = a[3].Value.ToString().ToUpper(); var col = Autodesk.AutoCAD.Colors.Color.FromColorIndex(Autodesk.AutoCAD.Colors.ColorMethod.ByAci, (short)I(a[4]));
            if (e == "T") c.Borders.Top.Color = col; else if (e == "B") c.Borders.Bottom.Color = col; else if (e == "L") c.Borders.Left.Color = col; else c.Borders.Right.Color = col;
            if (a.Length > 5) { var lw = (Autodesk.AutoCAD.DatabaseServices.LineWeight)I(a[5]); var bd = e == "T" ? c.Borders.Top : e == "B" ? c.Borders.Bottom : e == "L" ? c.Borders.Left : c.Borders.Right; bd.LineWeight = lw; }
            t.GenerateLayout(); t.RecomputeTableBlock(true); tr.Commit(); return true;
        }
    }

    // (blkimport "C:/path/src.dwg" "BLOCK NAME") -> copy a block definition (incl. dynamic-block data) from another drawing; fails if the name already exists here
    [LispFunction("blkimport")]
    public static object BlkImport(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        string path = a[0].Value.ToString(), name = a[1].Value.ToString();
        using (var src = new Database(false, true))
        {
            src.ReadDwgFile(path, System.IO.FileShare.Read, true, "");
            ObjectId id;
            using (var tr = src.TransactionManager.StartTransaction())
            {
                var bt = (BlockTable)tr.GetObject(src.BlockTableId, OpenMode.ForRead);
                if (!bt.Has(name)) return "NOT IN SOURCE";
                id = bt[name]; tr.Commit();
            }
            using (var tr = db.TransactionManager.StartTransaction())
            {
                var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                if (bt.Has(name)) return "EXISTS";
                tr.Commit();
            }
            var ids = new ObjectIdCollection(); ids.Add(id);
            var map = new IdMapping();
            src.WblockCloneObjects(ids, db.BlockTableId, map, DuplicateRecordCloning.Ignore, false);
            return "IMPORTED";
        }
    }

    // (tblcellinfo "B096D" r c) -> "th=<text height> mt=<top margin> mb=<bottom margin> rh=<row height>"
    [LispFunction("tbltexth")]
    public static object TextH(ResultBuffer rb)
    {   // (tbltexth h r0 c0 r1 c1 height) : set text height of a cell range
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var t = Get(tr, a[0].Value.ToString(), OpenMode.ForWrite);
            double h = Convert.ToDouble(a[5].Value);
            for (int r = I(a[1]); r <= I(a[3]); r++)
                for (int c = I(a[2]); c <= I(a[4]); c++) t.Cells[r, c].TextHeight = h;
            t.GenerateLayout(); t.RecomputeTableBlock(true); tr.Commit(); return true;
        }
    }
    [LispFunction("tblmerge")]
    public static object Merge(ResultBuffer rb)
    {   // (tblmerge h r0 c0 r1 c1)
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var t = Get(tr, a[0].Value.ToString(), OpenMode.ForWrite);
            t.MergeCells(CellRange.Create(t, I(a[1]), I(a[2]), I(a[3]), I(a[4])));
            t.GenerateLayout(); t.RecomputeTableBlock(true); tr.Commit(); return true;
        }
    }
    [LispFunction("tblunmerge")]
    public static object UnMerge(ResultBuffer rb)
    {   // (tblunmerge h r0 c0 r1 c1)
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var t = Get(tr, a[0].Value.ToString(), OpenMode.ForWrite);
            t.UnmergeCells(CellRange.Create(t, I(a[1]), I(a[2]), I(a[3]), I(a[4])));
            t.GenerateLayout(); t.RecomputeTableBlock(true); tr.Commit(); return true;
        }
    }
    [LispFunction("tblcellinfo")]
    public static object CellInfo(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var t = Get(tr, a[0].Value.ToString(), OpenMode.ForRead); int r = I(a[1]), c = I(a[2]); var cl = t.Cells[r, c];
            string s = "th=" + cl.TextHeight + " mt=" + cl.Borders.Top.Margin + " mb=" + cl.Borders.Bottom.Margin + " rh=" + t.Rows[r].Height + " align=" + cl.Alignment;
            tr.Commit(); return s;
        }
    }
    // (tblsetvmargin "B096D" top bottom) -> set top/bottom cell margins on every data row (row 1..n-1), all columns; rows regrow to fit; T
    [LispFunction("tblsetvmargin")]
    public static object SetVMargin(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var t = Get(tr, a[0].Value.ToString(), OpenMode.ForWrite);
            double mt = Convert.ToDouble(a[1].Value), mb = Convert.ToDouble(a[2].Value);
            for (int r = 1; r < t.Rows.Count; r++)
                for (int c = 0; c < t.Columns.Count; c++) { var cl = t.Cells[r, c]; cl.Borders.Top.Margin = mt; cl.Borders.Bottom.Margin = mb; }
            t.GenerateLayout(); t.RecomputeTableBlock(true); tr.Commit(); return true;
        }
    }

    // (tblcopyfmt "8CF19" src dst "bg"|"text"|"all") -> copy cell formatting of row src onto row dst, column by column.
    //   "bg" = background fill only; "text" = text height / style / color / alignment only; "all" = both.
    [LispFunction("tblcopyfmt")]
    public static object CopyFmt(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var t = Get(tr, a[0].Value.ToString(), OpenMode.ForWrite);
            int s = I(a[1]), d = I(a[2]); string mode = a.Length > 3 ? a[3].Value.ToString() : "all";
            for (int c = 0; c < t.Columns.Count; c++)
            {
                var cs = t.Cells[s, c]; var cd = t.Cells[d, c];
                if (mode == "bg" || mode == "all")
                {
                    bool none = cs.IsBackgroundColorNone == true; cd.IsBackgroundColorNone = none;
                    if (!none) cd.BackgroundColor = cs.BackgroundColor;
                }
                if (mode == "text" || mode == "all")
                {
                    cd.TextHeight = cs.TextHeight; cd.TextStyleId = cs.TextStyleId;
                    cd.ContentColor = cs.ContentColor; cd.Alignment = cs.Alignment;
                }
            }
            t.GenerateLayout(); t.RecomputeTableBlock(true); tr.Commit(); return true;
        }
    }

    // (tblcellfmt "12EE42" sr sc r0 c0 r1 c1 ["A"]) -> copy text height / style / color of cell (sr,sc) onto every cell
    //   in the block r0..r1 x c0..c1 (inclusive). Alignment is left as it is unless the 8th argument is "A".
    [LispFunction("tblcellfmt")]
    public static object CellFmt(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var t = Get(tr, a[0].Value.ToString(), OpenMode.ForWrite);
            var cs = t.Cells[I(a[1]), I(a[2])];
            for (int r = I(a[3]); r <= I(a[5]); r++)
                for (int c = I(a[4]); c <= I(a[6]); c++)
                {
                    var cd = t.Cells[r, c];
                    cd.TextHeight = cs.TextHeight; cd.TextStyleId = cs.TextStyleId; cd.ContentColor = cs.ContentColor;
                    if (a.Length > 7 && a[7].Value.ToString() == "A") cd.Alignment = cs.Alignment;
                    else if (a.Length > 7) cd.Alignment = (CellAlignment)I(a[7]);   // 1 TL 2 TC 3 TR 4 ML 5 MC 6 MR 7 BL 8 BC 9 BR
                }
            t.GenerateLayout(); t.RecomputeTableBlock(true); tr.Commit(); return true;
        }
    }

    // (tblbg "B096D" r c) -> "none" or "aci:N rgb:R,G,B"
    // (tblbg "B096D" r0 c0 r1 c1 "none"|"R,G,B"|aci) -> set cell background on the block r0..r1 x c0..c1; T
    [LispFunction("tblbg")]
    public static object Bg(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            if (a.Length == 3)
            {
                var t0 = Get(tr, a[0].Value.ToString(), OpenMode.ForRead); var cl = t0.Cells[I(a[1]), I(a[2])];
                string s = cl.IsBackgroundColorNone == true ? "none" :
                    "aci:" + cl.BackgroundColor.ColorIndex + " rgb:" + cl.BackgroundColor.Red + "," + cl.BackgroundColor.Green + "," + cl.BackgroundColor.Blue + " m:" + cl.BackgroundColor.ColorMethod;
                tr.Commit(); return s;
            }
            var t = Get(tr, a[0].Value.ToString(), OpenMode.ForWrite);
            string v = a[5].Value.ToString();
            for (int r = I(a[1]); r <= I(a[3]); r++)
                for (int c = I(a[2]); c <= I(a[4]); c++)
                {
                    var cd = t.Cells[r, c];
                    if (v == "none") { cd.IsBackgroundColorNone = true; continue; }
                    Autodesk.AutoCAD.Colors.Color col;
                    if (v.Contains(",")) { var p3 = v.Split(','); col = Autodesk.AutoCAD.Colors.Color.FromRgb(byte.Parse(p3[0]), byte.Parse(p3[1]), byte.Parse(p3[2])); }
                    else col = Autodesk.AutoCAD.Colors.Color.FromColorIndex(Autodesk.AutoCAD.Colors.ColorMethod.ByAci, short.Parse(v));
                    cd.IsBackgroundColorNone = false; cd.BackgroundColor = col;
                }
            t.GenerateLayout(); t.RecomputeTableBlock(true); tr.Commit(); return true;
        }
    }

    // (mlvert "H" dist) -> range keynote: turn every leader of a block multileader into a straight vertical arrow
    //   leaving the top or bottom of the bubble. Tip i is moved to (block.x, block.y +/- dist); dogleg points
    //   vertically back to the block, length 0. Returns number of leaders changed.
    [LispFunction("mlvert")]
    public static object MlVert(ResultBuffer rb)
    {
        var a = A(rb); var db = HostApplicationServices.WorkingDatabase;
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var id = db.GetObjectId(false, new Handle(Convert.ToInt64(a[0].Value.ToString(), 16)), 0);
            var ml = (MLeader)tr.GetObject(id, OpenMode.ForWrite);
            double d = Convert.ToDouble(a[1].Value); double g = a.Length > 2 ? Convert.ToDouble(a[2].Value) : 3.5;
            foreach (int li0 in ml.GetLeaderIndexes()) ml.RemoveLeader(li0);
            var ex = ml.GeometricExtents;
            var bp = new Autodesk.AutoCAD.Geometry.Point3d((ex.MinPoint.X + ex.MaxPoint.X) / 2, (ex.MinPoint.Y + ex.MaxPoint.Y) / 2, 0);
            g = (ex.MaxPoint.Y - ex.MinPoint.Y) / 2;
            ml.BlockConnectionType = BlockConnectionType.ConnectExtents;
            ml.EnableDogleg = true; ml.EnableLanding = true;
            int n = 0;
            foreach (double s in new double[] { 1, -1 })
            {
                int li = ml.AddLeader(); int ll = ml.AddLeaderLine(li);
                ml.AddFirstVertex(ll, new Autodesk.AutoCAD.Geometry.Point3d(bp.X, bp.Y + s * d, 0));
                ml.AddLastVertex(ll, new Autodesk.AutoCAD.Geometry.Point3d(bp.X, bp.Y + s * g, 0));
                ml.SetDogleg(li, new Autodesk.AutoCAD.Geometry.Vector3d(0, -s, 0));
                ml.SetDoglegLength(li, 0.0); n++;
            }
            tr.Commit(); return n;
        }
    }
}
