"""End-to-end smoke using a vendor blank DWT and synthetic contents only."""
import argparse
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[1]
CORE = ROOT / "skills" / "cad-edit" / "scripts" / "core.py"
LAYER = "合成测试层"
LABEL = "中文合成文字"


def cli(*args):
    result = subprocess.run(
        [sys.executable, str(CORE), *map(str, args)],
        capture_output=True, encoding="utf-8", errors="replace",
        env={**os.environ, "PYTHONIOENCODING": "utf-8", "PYTHONUTF8": "1"}, timeout=90,
    )
    if result.returncode:
        raise RuntimeError(f"CLI exited {result.returncode}:\n{result.stdout}\n{result.stderr}")
    return result.stdout


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("blank_dwt", type=Path, help="stock blank AutoCAD acadiso.dwt")
    args = parser.parse_args()
    if args.blank_dwt.suffix.lower() != ".dwt" or not args.blank_dwt.is_file():
        parser.error("provide a readable blank AutoCAD template (.dwt)")
    assert "2026" in cli("exe"), "Requires an AutoCAD 2026 engine selection"
    assert "无图操作" in cli("help-zh")

    with tempfile.TemporaryDirectory(prefix="cad-edit-cn-") as folder:
        folder = Path(folder)
        dwg = folder / "中文合成样例.dwg"
        commands = folder / "commands.txt"
        survey = folder / "survey.txt"
        shutil.copyfile(args.blank_dwt, dwg)
        commands.write_text(
            f'(entmake \'((0 . "LAYER") (2 . "{LAYER}") (70 . 0) (62 . 2)))\n'
            f'(entmake \'((0 . "TEXT") (8 . "{LAYER}") (10 0.0 0.0 0.0) (40 . 2.5) (1 . "{LABEL}")))\n',
            encoding="utf-8-sig",
        )
        cli("run", dwg, "--save", "--file", commands, "--timeout", "45")
        expected = rf"(?m)^[0-9A-F]+\|TEXT\|{LAYER}\|[^\n]*\|{LABEL}$"
        report = cli("survey", dwg, "--type", "TEXT", "--layer", LAYER,
                     "--out", survey, "--print", "--timeout", "45")
        assert re.search(expected, report), report
        portable = folder / "中文导出清单.txt"
        cli("survey", dwg, "--type", "TEXT", "--layer", LAYER,
            "--out", portable, "--utf8-out", "--timeout", "45")
        raw = portable.read_bytes()
        assert raw.startswith(bytes([239, 187, 191])), "UTF-8 BOM missing"
        assert re.search(expected, portable.read_text(encoding="utf-8-sig"))

        assert re.search(r"(?m)^TEXT\|1$", cli("info", dwg, "--timeout", "45")), "Unexpected TEXT count"
        out = cli("run", dwg, "--readonly", "--dyn", "--timeout", "45",
                  "--cmd", '(progn (princ (layhandles "Model")) (princ "\\nNET2026_OK"))')
        assert "bin/acad2026/dynblock.dll" in out and re.search(r"(?m)^\([0-9A-F ]+\)$", out), out
    print("PASS: Chinese CLI help, UTF-8 BOM input, save/reopen, info, native survey + portable UTF-8 export, AutoCAD 2026 helper.")


if __name__ == "__main__":
    main()
