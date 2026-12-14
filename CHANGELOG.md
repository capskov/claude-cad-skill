# Changelog

## 1.3.8 — 2026-12-14

Non-English Windows and drawings (thanks to vickytsai1106 for PR #1, tested on zh-TW Windows 11):

- Console output is decoded as UTF-16 (what accoreconsole writes on every locale), so Chinese / Japanese /
  accented layer, layout and block names no longer come back garbled in `info`, `survey` and `run` (PR #1).
- Survey files written by AutoLISP are read in the ANSI codepage (PR #1); characters that codepage can't hold,
  which AutoLISP writes as `\U+XXXX`, are turned back into text.
- Scripts are written as UTF-8 **with BOM**: without it accoreconsole read them in the ANSI codepage, so a script
  that created a layer or text with a Chinese name failed with "Invalid layer name".
- Printing names the console codepage can't show no longer raises `UnicodeEncodeError` (no need for
  `PYTHONIOENCODING`).
- Engine choice: entries in `cadcore.json` are used whenever one exists (PR #1), still ranked full-before-LT so
  `-PreferLT` keeps working; DWG TrueView's accoreconsole (a viewer that can't run scripts) is skipped by both
  `core.py` and `install.ps1`.
- SKILL.md: full AutoCAD 2022–2023 reported working for plain LISP.

## 1.3.7 — 2026-12-14

- dynblock.dll: new layout / viewport / xref helpers (`Lay.cs`: `laymove`, `layhandles`, `psimport`, `entimport`,
  `ps2ms`, `vpadd`, `vpedit`, `vpview`, `vpframe`, `xattach`, `dynname`, `blk*`), saved layer states (`Ls.cs`:
  `lsflag`, `lslist`), more multileader functions (`mlmake`, `mlnote`, `mlnotel`, `mlsettext`, `mlhexd`, `mlwidth`,
  `mltexth`, `mlarrow`, `mldogleg`, `mltextto`, `mlanno`, `annoset`) and table functions (`tblinscol`, `tblcellinfo`,
  `tbltexth`, `tblcellfmt`, `tblcopyfmt`, `tblbg`, `tblborders`/`tblsetborder` with lineweight, `tblmerge`,
  `tblunmerge`, `tblsetvmargin`, `tblcellblk`, `tblcopyblk`, `tblclear`). Function list in `dotnet/dynblock/README.md`.
- `layhandles` returns nil for an empty layout instead of an ADS request error.
- `lisp/keynote.lsp`: keynote bubbles in one fixed shape (`kn-point`, `kn-area`).
- `core.py`: an `ErrorReports` item held open by a running AutoCAD is left in place instead of aborting the run.
- SKILL.md / references: rules for entmake colors, not adding layers/styles, hatching via entmake, copying block
  instances instead of re-inserting, `-INSERT` prompt order, annotative blocks, leaders (one bend, minimum length,
  no MLEADER command in the console), keynote placement, dynamic-block definition edits, viewports, xref paths that
  won't stick, layer states, table formatting and borders, plotting one sheet at a time, and safely reopening /
  overwriting drawings the user works on.

## 1.3.6 — 2026-10-01

- Removed the support/privacy link fields added in 1.3.5; the directory validator does not recognise them.

## 1.3.5 — 2026-10-01

- Support (GitHub Issues) and privacy (README safety section) links for the directory listing.

## 1.3.4 — 2026-10-01

- Display name "CAD Edit" and a homepage link for the directory listing.

## 1.3.3 — 2026-10-01

- No environment variables anywhere: `core.py` takes the AutoCAD location and LT preference only from `cadcore.json`
  (written by the installer), and the temp folder from the standard library. `ACCORECONSOLE`, `CADCORE_SEARCH` and
  `CADCORE_LT` are gone; use `install.ps1 -AutoCAD <folder>` and `-PreferLT` instead.
- The installer only accepts `accoreconsole.exe` files with a valid Autodesk code signature.

## 1.3.2 — 2026-10-01

- `core.py` no longer copies the whole environment when starting accoreconsole (the child process simply inherits it);
  the installer's help message no longer contains a URL. Nothing in the plugin reads credentials or sends data anywhere.

## 1.3.1 — 2026-10-01

- Added a plugin icon for the directory listing.

## 1.3.0 — 2026-10-01

- The repository root is now the plugin (`.claude-plugin/plugin.json` + `skills/cad-edit/`), so it can be submitted and
  installed without a sub-path. The marketplace (`/plugin marketplace add xy425yi/claude-cad-skill`) is unchanged.

## 1.2.0 — 2026-09-24

- Renamed the plugin and skill from `cad-headless` to **`cad-edit`**. Install with `/plugin install cad-edit@claude-cad-skill`;
  `install.ps1` moves an install under the old name out of the skills folder so it doesn't load twice.

## 1.1.0 — 2026-09-24

- Plotting: the agent asks which plot style (CTB) to use before plotting. New `core.py ctb <dwg>` lists each layout's
  CTB, whether it's installed, and all available CTBs; `plot --ctb <name>` overrides it for one plot without changing
  the drawing; `plot` stops if the layout's CTB file is missing (`--allow-missing-ctb` to override).

## 1.0.0 — 2026-09-24

First public release.

- `cad-headless` skill: read, edit and plot DWG files through AutoCAD's accoreconsole.exe with AutoLISP (full AutoCAD by default, AutoCAD LT supported).
- `dynblock.dll` (.NET, full AutoCAD): dynamic-block states/parameters, table editing, xref paths.
- Drafting standard for interior elevations and enlarged plans; table editing guide; PDF alignment recipe.
- `install.ps1` one-step installer for Claude Code and Codex, with self-test; `INSTALL.md` / `AGENTS.md` for AI agents.
- Claude Code plugin marketplace (`/plugin marketplace add xy425yi/claude-cad-skill`).
