# cad-edit 简体中文使用说明

基于 [上游 Claude CAD Skill v1.3.8](https://github.com/xy425yi/claude-cad-skill/tree/v1.3.8)（`50e16dd`，MIT）。这是 AutoCAD Core Console 无图操作技能，不替代 AutoCAD，也不要求窗口或 COM。**上游已经支持中文图层、布局、块名及文字的读取与写入**；此分支主要增加中文指引、兼容 UTF-8 BOM 的本地命令文件，以及简化完整版 AutoCAD 2026 辅助插件的构建与选择。

## 快速使用

在 Windows 上安装 Python 和 AutoCAD。安装 Skill 可参照 [INSTALL.md](INSTALL.md)；也可直接从仓库运行：

```powershell
$Cad = '.\skills\cad-edit\scripts\core.py'
python $Cad help-zh
python $Cad exe
python $Cad info 'D:/样例/副本.dwg'
python $Cad survey 'D:/样例/副本.dwg' --type TEXT --layer '标注层' --print
python $Cad run 'D:/样例/副本.dwg' --file '命令.txt' --readonly
python $Cad run 'D:/样例/副本.dwg' --file '命令.txt' --save
```

命令文件每行一条，保存为 UTF-8（可带 BOM）。仅使用可信脚本。先用工作副本验证；`--save` 请求保存并默认创建备份；保存后用独立进程重开核查。多个 AutoCAD 版本共存时，先用 `exe` 核认选中的版本。如需绑定指定安装，可用上游安装脚本的 `-AutoCAD`，或在实际运行的 Skill 根目录的 `cadcore.json` 中设置 `accoreconsole` 路径。

`survey --out` 为竖线分隔的 AutoLISP 原始文本，并非 CSV，也不保证是 UTF-8；简体中文 Windows 上原始文件通常为 ANSI/GBK。使用 `--print` 可让 Python 按上游规则解码，重定向时应显式采用 UTF-8。能读取汉字不等于出图字体齐全，交付时仍要核对 SHX/大字体、外参和打印样式。

## AutoCAD 2026：可选的 .NET 8 辅助插件

普通 `info`、`survey`、AutoLISP 和出图无需此插件。仅在完整版 AutoCAD 使用 `run --dyn` 做动态块、表格或其他辅助 API 时，先在实际运行的 Skill 目录编译：

```powershell
Push-Location '.\skills\cad-edit\dotnet\dynblock'
dotnet build -c Release -p:AcadYear=2026
Pop-Location
```

需要能编译 .NET 8 目标的 .NET SDK；若 AutoCAD 装在别处，再传 `'-p:AcadDir=D:/Apps/AutoCAD 2026'`。输出在 `bin/acad2026/dynblock.dll`。标准 AutoCAD 2026 路径会自动选择该 DLL，自定义目录未带版本时可用 `run --dyn --dyn-dll <路径>` 明确选择匹配的 DLL。程序集不可与另一版本混用；AutoCAD LT 不支持 NETLOAD。默认构建仍为上游 AutoCAD 2027 / .NET 10，上游原附带的 2027 DLL 未更改。

## 本分支的验证边界

- 对 AutoCAD 2026 中文环境，用原厂空白模板临时生成虚构样例，写入中文图层及文字，保存并独立重开验证；加载新编译的辅助 DLL 并调用 `layhandles`。复跑：`python tests/smoke_acad2026.py '<原厂 acadiso.dwt 路径>'`，请先按上节构建。
- .NET SDK 10 编译 .NET 8 目标时实际出现 3 项 MSBuild 程序集版本消解警告（`MSB3277`），没有构建错误，本机辅助 API 烟测通过；未宣称其它辅助 API 已全部验证。
- 未对 AutoCAD 2027 重新做实机验收，也未更改视口行为。不要把 `vpadd` 在当前非纸空间的失败当成中文编码故障；正式改图前应按具体布局及视口场景单独验证。
- 提交只包含源码、文档与生成式测试；不打包工程 DWG、字体、Autodesk 程序集或新的插件二进制。

### 中文工作流：直接交付 UTF-8 实体清单

例如 \`python skills/cad-edit/scripts/core.py survey 副本.dwg --type MTEXT --out 实体清单.txt --utf8-out\`。
显式启用 \`--utf8-out\` 会返回带 BOM 的 UTF-8 管线分隔清单，方便记事本、Python 和 Excel（导入时选择竖线分隔）。
不加该开关时保留上游原生 ANSI 输出；\`--print\` 始终显示解码后的文字。清单不是对代理对象的完整反序列化。

脚本按 Windows 实际 ANSI 代码页解码原生清单，即使启动 Python 时设置了 PYTHONUTF8=1；不要用控制台编码猜测 DWG 导出文件的编码。
