# dynblock — .NET helper for accoreconsole (full AutoCAD)

accoreconsole has no ActiveX, so plain LISP cannot switch a dynamic block's visibility state, stretch a
parameter, or edit a table through the AutoCAD API. Full AutoCAD's console *can* `NETLOAD` a .NET
plug-in; this one exposes those APIs to LISP. `core.py run … --dyn` loads it for you.
(AutoCAD LT has no .NET API and cannot load it.)

## Dynamic blocks (`Dyn.cs`)

```lisp
(dynget "A2220")                          ; (("Visibility1" . "Name only") ("Distance1" . 12.0) ...)
(dynallowed "A2220" "Visibility1")        ; ("Name only" "Name + finish" ...)
(dynset "A2220" "Visibility1" "Name + finish")   ; T  (numbers for distance / angle / flip)
(dynreset "A2220")                        ; back to the definition's defaults (also re-syncs ATTRIB positions)
(dynupdate "ROOM-TAG")                    ; after entmod-ing the DEFINITION's geometry: rebuild every *U
                                          ; representation (what saving in BEDIT does)
(xrefpath "X-BASE" "..\\Ref\\X-BASE.dwg")  ; set an xref's saved path (-XREF _P chokes on spaces)
```

Attribute positions are per instance: after a state switch, move / refill ATTRIBs with entmod.
`dynupdate` / `dynreset` put ATTRIBs back at their ATTDEF positions, so re-apply your moves after it.

```lisp
(dynname "A2220")                         ; effective block name: "*U21" -> "ELEVATION MARKER". If it returns the
                                          ; *U name itself, the block was exploded into a plain copy and lost its parameters
(blkimport "C:/std/standards.dwg" "BLOCK NAME")   ; copy a block definition (dynamic data included) from another
                                          ; drawing; fails if the name already exists here
(blkaddline "BLOCK" "LAYER" x1 y1 x2 y2)  ; append a ByLayer LINE to a block definition (all references update)
(blkaddhatch "BLOCK" "LAYER" "ANSI31" scale angle x1 y1 x2 y2)   ; append a rectangular hatch to a definition
(blkhatchbottom "BLOCK")                  ; send every hatch in a definition to the back (masks under the lines)
```

## Multileaders (`Tbl.cs`)

`(command "_.MLEADER" …)` hangs in the console (it waits for the text editor), so new leaders are made by cloning
an existing one of the same kind:

```lisp
(mlsettext "9B14B" "new contents")        ; replace MText contents through the API, keeping width / columns
(mlnote  "SRC" "L1\\PL2" tx ty tipx tipy scale)        ; clone, set scale/text/location, one leader to the tip
(mlnotel "SRC" "contents" tx ty tipx tipy "LAYOUT" T)  ; clone into a layout's paper space, scale 1, T = text frame
(mlmake  "SRC" "text" edgex midy tipx tipy width texth arrow dogleg)  ; clone at Scale 1 with absolute sizes;
                                          ; tip right of the text -> edgex is the RIGHT edge, text right-aligned
(mlinfo "H")                              ; ("contents" textx texty tipx tipy)
(mltextto "H" x y)                        ; move only the text; arrowheads stay
(mlwidth "H" w) (mltexth "H" h) (mlarrow "H" size)     ; MText width / text height / arrowhead size (drawing units)
(mldogleg "H" len)                        ; horizontal landing of length len on every leader
(mlanno "H" "1\" = 1'-0\"")               ; make annotative with exactly this scale
(annoset "1A2B" "1/4\" = 1'-0\"")         ; any object: keep exactly this annotation scale, drop the others
(mlhex  "SRC" "03" x y tipx1 tipy1 [tipx2 tipy2 ...])  ; clone a block-content (keynote bubble) multileader, set
                                          ; EVERY non-constant attribute to "03", one leader per tip
(mlhexd "SRC" "03" x y dog tipx tipy ...) ; same, but only the HEX attribute is filled (others cleared) + dogleg
```

`lisp/keynote.lsp` wraps `mlhex` into two fixed keynote shapes (`kn-point`, `kn-area`).
`mlvert` is experimental and not recommended.

## Layouts, viewports, xrefs (`Lay.cs`)

entmod on a VIEWPORT and MSPACE + PAN/ZOOM have no effect in the console; these go through the API instead.

```lisp
(layhandles "A-101")                      ; handles of every entity in that layout's paper space (nil if empty)
(laymove "A-102" dx dy "H1" "H2" ...)     ; deep-clone paper-space entities (all from ONE layout) into another
                                          ; layout, shift by (dx,dy), erase the originals; dynamic blocks,
                                          ; attributes and leader links are kept
(psimport "C:/src.dwg" "H1,H2" "Dst Layout" dx dy)    ; copy entities (any space, viewports too) from another DWG
(entimport "C:/src.dwg" "H1,H2" dx dy)    ; copy model-space entities from another DWG
(ps2ms "H" "VPH")                         ; move a paper-space entity into model space through viewport VPH
(vpadd "Layout" cx cy w h viewcx viewcy scale "LAYER" "1/2\" = 1'-0\"")   ; new viewport, display locked
(vpedit "H" cx w dvx dvy)                 ; viewport centre X / width (paper units, nil = keep), pan the view by
                                          ; (dvx,dvy) model units; works on locked viewports
(vpview "H" viewcx viewcy viewheight)     ; set the view directly (e.g. after SCALE-ing paper space)
(vpframe "H" cx cy width height)          ; set the paper-space frame only
(xattach "C:/full/x.dwg" "NAME" "..\\rel\\x.dwg" x y "LAYER")  ; attach (not overlay) an xref, relative path saved
```

`psimport` / `entimport` keep THIS drawing's definition when a block, layer or style of the same name exists.

## Layer states (`Ls.cs`)

```lisp
(lslist "STATE NAME" "L-FURN,*|L-FURN")   ; ((name . flags) ...) for matching entries; bit 1 = off, 2 = frozen
(lsflag "STATE NAME" "L-FURN,*|L-FURN" clearBits setBits)   ; change the flags; returns entries changed
(lsdropped)                               ; dead entries removed by the last lsflag write
```

LISP entmod on the ACAD_LAYERSTATES xrecords fails. .NET can't write null object pointers back, so entries that
hold one (layers of unloaded xrefs, layers deleted long ago, no name stored) are dropped on write. Patterns match
the exact name, or `*|NAME` = that layer in any xref.

## Tables (`Tbl.cs`)

See `reference/table-edit.md`.

## Rebuilding

The upstream `bin/dynblock.dll` is an AutoCAD 2027 (.NET 10) build. The default build still targets that version. For full AutoCAD 2026, build a separate helper without changing this project file:

```powershell
dotnet build -c Release -p:AcadYear=2026
# Nonstandard installation directory:
dotnet build -c Release -p:AcadYear=2026 '-p:AcadDir=D:/Apps/AutoCAD 2026'
```

This produces `bin/acad2026/dynblock.dll` (.NET 8). `core.py run --dyn` selects it automatically when the chosen engine path identifies AutoCAD 2026. Use `--dyn-dll PATH` with `--dyn` to select a matching build explicitly, e.g. when a custom installation directory does not contain the release name. No new binary is checked in.
