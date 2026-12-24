# 测试矩阵与实测记录 / Test Matrix & Verification Record

> [简体中文](#简体中文) · [English](#english)

---

## 简体中文

### 1. 测试环境

| 项目 | 值 |
| --- | --- |
| 操作系统 | Windows 11（x64） |
| 显示环境 | 单显示器 1920×1080，DPI 96（100% 缩放），`virtual_screen=[0,0,1920,1080]` |
| 运行环境 | Windows PowerShell 5.1.26100（.NET Framework 4.0.30319）；启动器同时验证 PowerShell 7 直接调用 |
| 编译器 | 系统自带 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` |
| OCR | `Windows.Media.Ocr`，识别语言 `zh-Hans-CN` |
| 测试目标 | 独立 WinForms 测试窗口（标题“DC测试窗口”，含多行 TextBox、Button、Label、CheckBox）以及真实系统窗口 |
| 测试日期 | 2026-12-22（引擎 v1.0.0） / 仓库发布 2026-12-24（插件版本 1.0.1，运行时代码未变） |

### 2. 测试结果矩阵

| 编号 | 测试项 | 方法 | 预期 | 结果 |
| --- | --- | --- | --- | --- |
| T01 | `info` | 获取屏幕、显示器、光标、前台窗口 | 返回 1920×1080、DPI 96、正确前台窗口 | PASS |
| T02 | `windows` / `--filter` / `--process` | 列出窗口并过滤 | 字段完整，z-order 正确 | PASS |
| T03 | 整屏截图 | `screenshot --out` | PNG 1920×1080，可正常查看 | PASS |
| T04 | 窗口截图（PrintWindow） | `screenshot --window "DC测试窗口"` | 800×600，`captured_by=printwindow`，内容与窗口一致 | PASS |
| T05 | 截图缩放 + JPG | `screenshot --max-width 400 --format jpg` | 400×300，`scale=0.5`，`mapping` 正确 | PASS |
| T06 | 像素读取 | `pixel --x 500 --y 700`（白色区域） | `#FFFFFF` | PASS |
| T07 | `wait --pixel` 成功 | 目标设为当前颜色，容差 5 | 立即匹配 `elapsed_ms≈10` | PASS |
| T08 | `wait --pixel` 超时 | 目标 `#000000`，超时 300ms | `ok=false, code=TIMEOUT, last_color=#FFFFFF` | PASS |
| T09 | OCR 区域裁剪 | `ocr --image shot --region 0,0,600,1080` | 坐标已加回偏移，中文行文本正确 | PASS |
| T10 | OCR 小字增强 | `ocr --image win.png --upscale 2` | 坐标除以 2 映射回原图，识别改善 | PASS |
| T11 | OCR 实时截图 | `ocr --region 0,0,400,200 --upscale 2` | 自动截图并识别出前台界面文字 | PASS |
| T12 | UIA 控件树 | `uia tree --title "DC测试窗口"` | 14 个元素，含 Document/Button/CheckBox/滚动条/标题栏按钮 | PASS |
| T13 | UIA Invoke 点击 | `uia click --name "测试按钮"` | `via=Invoke`，Label 变为“已点击:1” | PASS |
| T14 | UIA Toggle 勾选 | `uia click --name "测试勾选"` | `via=Toggle`，`toggle=On` | PASS |
| T15 | UIA 歧义保护 | `uia click --name "小幅度"` | `ok=false, code=AMBIGUOUS_ELEMENT`，2 个 candidates | PASS |
| T16 | UIA 不支持 ValuePattern | `uia set --automation-id inputBox` | 返回清晰错误并提示替代方案 | PASS |
| T17 | UIA Focus + TextPattern | `uia focus inputBox` → `uia text` | `focused=true`，`via=TextPattern` 读到完整文本 | PASS |
| T18 | UIA `--filter` | `uia tree --filter "已点击"` | 仅返回匹配元素 | PASS |
| T19 | 鼠标精确点击 | 激活后 `mouse click --x 712 --y 559` | 命中按钮中心，Label 变为“已点击:2”，光标停在 712,559 | PASS |
| T20 | 鼠标拖拽选中 | `mouse drag --from 760,305 --to 640,305 --duration 300` | 选中文本框第一行，Ctrl+C 验证内容 | PASS |
| T21 | 鼠标双击 | `mouse doubleclick --x 700 --y 305` | 选中词语“包 ”，Ctrl+C 验证 | PASS |
| T22 | 鼠标滚轮 / 右键 | `mouse scroll --direction down --clicks 1`；`mouse click --button right` + Esc | 无错误；右键菜单可打开并关闭 | PASS |
| T23 | 鼠标相对移动 | `mouse move --dx 10 --dy -5 --instant` | 位置准确偏移 (+10,−5) | PASS |
| T24 | 组合键 | `key press ctrl+a`、`ctrl+c`、`ctrl+end`、`enter`、`esc` | 选择/复制/跳转/换行均生效 | PASS |
| T25 | 按键按住/抬起 | `key down shift` → `key press a` → `key up shift` | 正确发送组合（受输入法环境影响见第 3 节） | PASS（带环境说明） |
| T26 | Unicode 文本输入 | `key type --text "你好，豆包 DC! 123"` | `uia text` 精确得到该文本 | PASS |
| T27 | 复杂文本文件输入 | `--text-file` 含双引号、单引号、换行、Tab、✓ | 引号与换行正确，`\t` 受目标控件 `AcceptsTab` 影响（见第 3 节） | PASS（带环境说明） |
| T28 | 粘贴模式与剪贴板恢复 | `key type --method paste --text "粘贴方法测试✓"` | 成功粘贴，原剪贴板文本自动恢复 | PASS |
| T29 | 全选回退 | `ctrl+home` + `ctrl+shift+end` + `key type` | 在 Ctrl+A 失效的控件中成功替换全部文本 | PASS |
| T30 | 剪贴板文本 | `clipboard set --text` / `--text-file` / `get` | 读写一致，长度正确 | PASS |
| T31 | 剪贴板图片 | `clipboard set --image win.png` → `clipboard get --format image` | 800×600 图片成功往返 | PASS |
| T32 | 窗口移动/改尺寸 | `window move --x 200 --y 150 --width 800 --height 600` | 新矩形完全一致 | PASS |
| T33 | 窗口最大化/还原 | `maximize` → `restore` | `maximized` 状态与矩形正确切换 | PASS |
| T34 | 窗口最小化/还原 | `minimize` → `restore` | `minimized=true` → 恢复原矩形 | PASS |
| T35 | 窗口激活 | `window activate --title` | `activated=true`，前台窗口正确 | PASS |
| T36 | 窗口关闭 | `window close --title` | `still_exists=false`，窗口消失、进程退出 | PASS |
| T37 | `wait --window` | 启动测试窗口后等待 | 1.2 秒内发现窗口并返回信息 | PASS |
| T38 | `app list` / `app launch` | 扫描开始菜单（120 项）；`app launch --name notepad` | 快捷方式目标/参数解析正确；应用成功启动 | PASS |
| T39 | `process list` | `--filter edge` / `--all-processes` | 返回 PID、名称、标题与内存 | PASS |
| T40 | 批处理 | `batch --file`：激活 + UIA 点击 + 鼠标点击 + 树验证 | 4 步全部成功，Label 正确递增到“已点击:4” | PASS |
| T41 | 批处理中止 | 第 2 步越界坐标 | `ok=false, failed_index=1, results` 含前两步 | PASS |
| T42 | 越界坐标 | `mouse click --x 5000 --y 100` | `ok=false, code=OUT_OF_SCREEN` | PASS |
| T43 | 未知按键 | `key press ctrl+badkey` | `ok=false`，提示未知按键名 | PASS |
| T44 | 不存在窗口/元素 | `window activate --title "不存在窗口XYZ"`；`uia click --name "不存在"` | 均返回 `ok=false` 与可读错误 | PASS |
| T45 | 前台窗口校验 | `key type --text "X" --fg-title "不存在"` | `ok=false, code=FOREGROUND_MISMATCH`，附实际标题 | PASS |
| T46 | 首次编译与缓存 | 清空 `%LOCALAPPDATA%\DoubaoDesktopControl` 后经 pwsh 7 调用 `version`、`info` | 自动编译 `dc-<hash>.exe`（约 79 KB），之后复用；`powershell.exe` 调用正常 | PASS |
| T47 | 中文 JSON 输出 | 全流程读取 stdout | UTF-8 中文无乱码；`ConvertFrom-Json` 正常解析 | PASS |

### 3. 已知环境行为（非缺陷）

1. **中文输入法会拦截合成的字母键**：在中文输入法开启时，`key press x` 这类字母键会进入输入法组合态而不会立即写入文本；等待下一次 Shift 或切换后才可能提交。因此所有文本输入都应使用 `key type`（Unicode 注入），不要用 `key press` 逐字母输入。
2. **部分 Win32/WinForms 控件注入 Unicode 文本后忽略 `Ctrl+A`**：在标准多行 TextBox 上验证到该现象；使用 `key press ctrl+home` 后 `key press ctrl+shift+end` 选择全部文本可稳定替代。
3. **Tab 键行为取决于目标控件**：如果多行文本框未设置 `AcceptsTab=true`，`\t` 会按 Tab 键语义移动焦点而不是插入制表符。
4. **用户同时操作电脑会抢占前台**：测试过程中真实用户切换窗口导致一次鼠标点击落到其他窗口；补充 `window activate` 与 `--fg-title` 校验后复测精确命中。该现象促成了前台强校验与激活失败即中止的设计。
5. **OCR 对极小字号存在误差**：12px 左右的小字直接 OCR 会出现错字（如“测试窗口”→“测满到囗”），`--upscale 2` 可明显改善；坐标中心仍可定位。

### 4. GitHub CI 验证

- `.github/workflows/ci.yml` 在 `windows-latest` 上运行 `pwsh -NoProfile -File tools/verify.ps1`：
  - 校验 `plugin.json` 字段与字符数；
  - 校验 `icon.png` / `icon.b64` 为 512×512 且 ≤500 KB；
  - 校验 `SKILL.md` frontmatter 与三条执行边界文本；
  - 校验 `dc.ps1` / `ocr.ps1` 的 UTF-8 BOM；
  - 调用 `dc.ps1 version` 完成真实编译并检查 `ok:true`；
  - 校验关键文档存在且 README 含中英双语标记。
- `.github/workflows/build-icon.yml` 从 `icon.b64` 解码 `icon.png` 并自动提交，保证二进制图标在纯文本上传管线中可复现。

---

## English

### 1. Test Environment

| Item | Value |
| --- | --- |
| OS | Windows 11 (x64) |
| Display | Single monitor 1920×1080, 96 DPI (100% scaling), `virtual_screen=[0,0,1920,1080]` |
| Runtime | Windows PowerShell 5.1.26100 (.NET Framework 4.0.30319); launcher also verified when invoked directly from PowerShell 7 |
| Compiler | In-box `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` |
| OCR | `Windows.Media.Ocr`, language `zh-Hans-CN` |
| Targets | Isolated WinForms test window (“DC测试窗口” with multiline TextBox, Button, Label, CheckBox) and real system windows |
| Dates | 2026-12-22 (engine v1.0.0) / repository release 2026-12-24 (plugin v1.0.1; runtime code unchanged) |

### 2. Test Matrix

| ID | Test | Method | Expected | Result |
| --- | --- | --- | --- | --- |
| T01 | `info` | Read screens, cursor, foreground window | 1920×1080, 96 DPI, correct foreground | PASS |
| T02 | `windows` / filters | List and filter windows | Complete fields, correct z-order | PASS |
| T03 | Full-screen screenshot | `screenshot --out` | 1920×1080 PNG, visually correct | PASS |
| T04 | Window screenshot (PrintWindow) | `screenshot --window "DC测试窗口"` | 800×600, `captured_by=printwindow`, content matches | PASS |
| T05 | Scaled JPG screenshot | `screenshot --max-width 400 --format jpg` | 400×300, `scale=0.5`, correct `mapping` | PASS |
| T06 | Pixel read | `pixel --x 500 --y 700` (white area) | `#FFFFFF` | PASS |
| T07 | `wait --pixel` success | Target = current color, tolerance 5 | Immediate match (~10 ms) | PASS |
| T08 | `wait --pixel` timeout | Target `#000000`, timeout 300 ms | `ok=false, code=TIMEOUT, last_color=#FFFFFF` | PASS |
| T09 | OCR region crop | `ocr --image shot --region 0,0,600,1080` | Offset added, Chinese lines recognized | PASS |
| T10 | OCR upscaling | `ocr --image win.png --upscale 2` | Coordinates divided by 2, accuracy improved | PASS |
| T11 | OCR live capture | `ocr --region 0,0,400,200 --upscale 2` | Fresh screenshot recognized | PASS |
| T12 | UIA tree | `uia tree --title "DC测试窗口"` | 14 elements incl. Document/Button/CheckBox/scrollbars/title buttons | PASS |
| T13 | UIA Invoke click | `uia click --name "测试按钮"` | `via=Invoke`, label becomes “已点击:1” | PASS |
| T14 | UIA Toggle | `uia click --name "测试勾选"` | `via=Toggle`, `toggle=On` | PASS |
| T15 | UIA ambiguity guard | `uia click --name "小幅度"` | `ok=false, code=AMBIGUOUS_ELEMENT`, 2 candidates | PASS |
| T16 | Unsupported ValuePattern | `uia set --automation-id inputBox` | Clear error with alternative suggestion | PASS |
| T17 | UIA Focus + TextPattern | `uia focus inputBox` → `uia text` | `focused=true`, `via=TextPattern`, full text | PASS |
| T18 | UIA `--filter` | `uia tree --filter "已点击"` | Only matching elements | PASS |
| T19 | Precise mouse click | Activated then `mouse click --x 712 --y 559` | Button hit, label “已点击:2”, cursor stays 712,559 | PASS |
| T20 | Mouse drag selection | `mouse drag --from 760,305 --to 640,305 --duration 300` | First line selected, verified via Ctrl+C | PASS |
| T21 | Mouse double click | `mouse doubleclick --x 700 --y 305` | Word selected, verified via Ctrl+C | PASS |
| T22 | Wheel / right click | `mouse scroll --direction down --clicks 1`; right click + Esc | No errors; context menu opens/closes | PASS |
| T23 | Relative mouse move | `mouse move --dx 10 --dy -5 --instant` | Exact (+10,−5) offset | PASS |
| T24 | Key combos | `ctrl+a`, `ctrl+c`, `ctrl+end`, `enter`, `esc` | All effective | PASS |
| T25 | Key down/up | `key down shift` → `key press a` → `key up shift` | Combo sent (see Section 3 for IME caveat) | PASS (with caveat) |
| T26 | Unicode typing | `key type --text "你好，豆包 DC! 123"` | `uia text` matches exactly | PASS |
| T27 | Complex text file | `--text-file` with quotes, newlines, tab, ✓ | Quotes/newlines correct; `\t` obeys control `AcceptsTab` (Section 3) | PASS (with caveat) |
| T28 | Paste mode + clipboard restore | `key type --method paste --text "粘贴方法测试✓"` | Pasted; original text clipboard restored | PASS |
| T29 | Select-all fallback | `ctrl+home` + `ctrl+shift+end` + `key type` | Replaced all text in a control where Ctrl+A failed | PASS |
| T30 | Clipboard text | `clipboard set/get` with text and file | Round-trip and lengths correct | PASS |
| T31 | Clipboard image | `clipboard set --image win.png` → `get --format image` | 800×600 image round-trip | PASS |
| T32 | Window move/resize | `window move --x 200 --y 150 --width 800 --height 600` | Exact new rectangle | PASS |
| T33 | Maximize/restore | `maximize` → `restore` | State and rectangle toggle correctly | PASS |
| T34 | Minimize/restore | `minimize` → `restore` | `minimized=true` → original rectangle restored | PASS |
| T35 | Window activate | `window activate --title` | `activated=true`, correct foreground window | PASS |
| T36 | Window close | `window close --title` | `still_exists=false`, window gone, process exits | PASS |
| T37 | `wait --window` | Wait after launching test window | Found within 1.2 s with full details | PASS |
| T38 | `app list` / `app launch` | Scan Start Menu (120 entries); `app launch --name notepad` | Targets/args resolved; app launched | PASS |
| T39 | `process list` | `--filter edge` / `--all-processes` | PID, name, title, memory returned | PASS |
| T40 | Batch | `batch --file`: activate + UIA click + mouse click + tree verify | 4/4 steps succeed; label “已点击:4” | PASS |
| T41 | Batch abort | Out-of-bounds click at step 2 | `ok=false, failed_index=1`, partial results kept | PASS |
| T42 | Out-of-bounds | `mouse click --x 5000 --y 100` | `ok=false, code=OUT_OF_SCREEN` | PASS |
| T43 | Unknown key | `key press ctrl+badkey` | `ok=false`, unknown key message | PASS |
| T44 | Missing window/element | `window activate --title "不存在窗口XYZ"`; `uia click --name "不存在"` | Both `ok=false` with readable errors | PASS |
| T45 | Foreground guard | `key type --text "X" --fg-title "不存在"` | `ok=false, code=FOREGROUND_MISMATCH` with actual title | PASS |
| T46 | First compile & cache | Emptied `%LOCALAPPDATA%\DoubaoDesktopControl`, ran `version` and `info` via pwsh 7 | Compiled `dc-<hash>.exe` (~79 KB) and reused; `powershell.exe` invocation OK | PASS |
| T47 | Chinese JSON output | Read stdout throughout | Valid UTF-8 Chinese, parses with `ConvertFrom-Json` | PASS |

### 3. Known Environment Behaviors (Not Defects)

1. **Chinese IMEs intercept synthesized letter keys**: with a Chinese IME active, `key press x` enters IME composition instead of inserting immediately; committing may require Shift or another event. Always use `key type` (Unicode injection) for text, never letter-level `key press`.
2. **Some Win32/WinForms controls ignore `Ctrl+A` after Unicode injection**: observed on the standard multiline `TextBox`; `key press ctrl+home` followed by `key press ctrl+shift+end` reliably replaces select-all.
3. **Tab behavior depends on the control**: if a multiline text box has `AcceptsTab=false`, `\t` moves focus rather than inserting a tab — the target control's own semantics.
4. **Concurrent user activity steals focus**: during testing, a real user switched windows and one mouse click landed on another window; adding `window activate` and `--fg-title` guards made clicks precise again. This finding drove the strict foreground guard and abort-on-`ACTIVATE_FAILED` design.
5. **OCR on very small fonts is imperfect**: ~12 px text produced occasional wrong glyphs (“测试窗口”→“测满到囗”); `--upscale 2` clearly improves accuracy while centers remain usable.

### 4. GitHub CI Verification

- `.github/workflows/ci.yml` runs `pwsh -NoProfile -File tools/verify.ps1` on `windows-latest`:
  - validates `plugin.json` fields and character limits;
  - validates `icon.png` / `icon.b64` are 512×512 and ≤500 KB;
  - validates `SKILL.md` frontmatter and the three execution boundary texts;
  - validates the UTF-8 BOM on `dc.ps1` and `ocr.ps1`;
  - invokes `dc.ps1 version` for a real compile and checks `ok:true`;
  - checks key documents exist and README contains both Chinese and English markers.
- `.github/workflows/build-icon.yml` decodes `icon.png` from `icon.b64` and commits it automatically, making the binary icon reproducible through a text-only publishing pipeline.