# 完整命令手册 / Complete Command Reference

> 适用于 **本地桌面直控 v1.0.1** / Applies to **Local Desktop Control v1.0.1**
>
> 中文 · English (每个条目同时给出双语说明 / every entry is documented in both Chinese and English)

## 目录 / Table of Contents

1. [调用约定 / Invocation & Conventions](#1-调用约定--invocation--conventions)
2. [输出与错误模型 / Output & Error Model](#2-输出与错误模型--output--error-model)
3. [观察命令 / Observation Commands](#3-观察命令--observation-commands)
   - `info` / `screen`
   - `screenshot`
   - `pixel`
   - `windows` / `window`
   - `uia tree` / `uia text`
   - `ocr`
4. [鼠标命令 / Mouse Commands](#4-鼠标命令--mouse-commands)
5. [键盘命令 / Keyboard Commands](#5-键盘命令--keyboard-commands)
6. [剪贴板命令 / Clipboard Commands](#6-剪贴板命令--clipboard-commands)
7. [UI Automation 操作 / UI Automation Actions](#7-ui-automation-操作--ui-automation-actions)
8. [等待 / 应用 / 进程 / 批处理 / Wait, Apps, Processes, Batch](#8-等待--应用--进程--批处理--wait-apps-processes-batch)
9. [按键名称表 / Key Names](#9-按键名称表--key-names)
10. [错误码 / Error Codes](#10-错误码--error-codes)

---

## 1. 调用约定 / Invocation & Conventions

| 项目 / Item | 说明 / Description |
| --- | --- |
| 启动器 / Launcher | `powershell.exe -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "<SKILL_DIR>\scripts\dc.ps1" <command> [options...]`，或直接 `& "<SKILL_DIR>\scripts\dc.ps1" <command> [options...]`。<br>Either invoke via Windows PowerShell as shown, or call `& dc.ps1 ...` directly from PowerShell 5.1 / 7. |
| 首次运行 / First run | 自动用系统 `csc.exe` 将 `DesktopControl.cs` 编译为 `%LOCALAPPDATA%\DoubaoDesktopControl\dc-<hash>.exe` 并缓存（约 1 秒）；之后复用缓存。<br>Compiles `DesktopControl.cs` with the built-in `csc.exe` into `%LOCALAPPDATA%\DoubaoDesktopControl\dc-<hash>.exe` on first run (~1 s), then reuses the cache. |
| 参数格式 / Option syntax | `--name value` 或 `--name=value`；布尔开关直接写 `--flag`（如 `--instant`、`--interactive-only`）。<br>Use `--name value` or `--name=value`; boolean flags are written alone (e.g. `--instant`, `--interactive-only`). |
| 引号 / Quotes | 参数中的内嵌双引号经 `powershell.exe -File` 传递时会被剥离。含引号、换行或复杂符号的文本请写入 UTF-8 文件并使用 `--text-file <file>`；`batch` 使用 `--file <json>`。<br>Embedded double quotes are stripped by `powershell.exe -File`. Put text containing quotes, newlines or complex punctuation into a UTF-8 file and use `--text-file <file>`; always use `--file <json>` for `batch`. |
| 坐标 / Coordinates | 一律为物理像素屏幕坐标（多显示器允许负值）；完整桌面范围见 `info.virtual_screen`。所有坐标都会校验越界。<br>Always physical-pixel desktop coordinates (may be negative on multi-monitor setups); see `info.virtual_screen`. Out-of-bounds coordinates are rejected. |
| 文本编码 / Encoding | 输出为单行 UTF-8 JSON；`--text-file` 与 `batch --file` 读取 UTF-8 文件。<br>Output is single-line UTF-8 JSON; `--text-file` and `batch --file` read UTF-8 files. |
| 退出码 / Exit code | `0` = 成功 (`ok:true`)；`1` = 失败 (`ok:false`)。失败时 stdout 仍输出 JSON。<br>`0` on success (`ok:true`); `1` on failure (`ok:false`). JSON is still printed to stdout on failure. |

**前台窗口校验 / Foreground guard**（适用于所有 `mouse` 与 `key` 命令 / available on every `mouse` and `key` command）：

| 选项 / Option | 说明 / Description |
| --- | --- |
| `--fg-title "<substring>"` | 要求当前前台窗口标题包含指定子串，否则返回 `FOREGROUND_MISMATCH`。<br>Require the foreground window title to contain the substring, otherwise fail with `FOREGROUND_MISMATCH`. |
| `--fg-hwnd <handle>` | 要求当前前台窗口句柄完全一致（十进制或 `0x` 十六进制）。<br>Require the foreground window handle to match exactly (decimal or `0x` hex). |
| `--fg-process "<name>"` | 要求当前前台窗口所属进程名一致（忽略大小写，可带 `.exe`）。<br>Require the foreground window process name to match (case-insensitive; `.exe` optional). |

---

## 2. 输出与错误模型 / Output & Error Model

成功示例 / Success:

```json
{"ok":true,"x":712,"y":559}
```

失败示例 / Failure:

```json
{"ok":false,"error":"坐标 (5000,100) 超出屏幕范围 (0,0)-(1919,1079)","code":"OUT_OF_SCREEN"}
```

- 除 `ok` 外的字段取决于命令；完整列表见各命令“返回字段 / Returns”。<br>Fields other than `ok` depend on the command; see “Returns” for each command.
- 若失败包含 `code`，客户端可据此分支处理；错误码见[第 10 节](#10-错误码--error-codes)。<br>Failures may include a machine-readable `code`; see [Section 10](#10-错误码--error-codes).

---

## 3. 观察命令 / Observation Commands

### 3.1 `info`（别名 `screen` / alias `screen`）

返回系统、屏幕、光标与前台窗口信息。 / Returns system, display, cursor and foreground window information.

**选项 / Options:** 无 / none.

**返回字段 / Returns**

| 字段 / Field | 说明 / Description |
| --- | --- |
| `os` | 操作系统版本字符串 / OS version string |
| `user` | 当前用户名 / Current user name |
| `elevated` | 当前进程是否管理员权限 / Whether the engine process is elevated |
| `desktop_input_accessible` | 输入桌面是否可访问 / Whether the input desktop is accessible |
| `coordinate_space` | 固定为 `physical_pixels` / Always `physical_pixels` |
| `virtual_screen` | `[x,y,width,height]` 整个虚拟桌面 / Bounding box of the virtual desktop |
| `monitors[]` | `index, device, primary, bounds, working_area, dpi, scale` / per-monitor geometry & DPI |
| `cursor` | `{x, y}` 当前光标位置 / Current cursor position |
| `foreground` | 前台窗口对象（字段同 `windows`）/ Foreground window object (same fields as `windows`) |

```powershell
& $dc info | ConvertFrom-Json | Select-Object virtual_screen, cursor, elevated
```

### 3.2 `screenshot`

截屏并保存为 PNG 或 JPG。 / Capture the screen, monitor, region or a window to PNG/JPG.

**选项 / Options**

| 选项 / Option | 默认 / Default | 说明 / Description |
| --- | --- | --- |
| `--out <path>` | `%TEMP%\DoubaoDesktopControl\shots\shot-<time>.png` | 输出文件路径；父目录自动创建 / Output path; parent folders are created automatically |
| `--window <hwnd\|title>` | — | 截取指定窗口。参数为纯数字时按句柄处理，否则按标题子串匹配。优先 `PrintWindow`（`captured_by=printwindow`），全黑或失败时回退屏幕截取（`captured_by=screen`）。<br>Capture a specific window. Numeric values are handles; otherwise a title substring. Uses `PrintWindow` first (`captured_by=printwindow`), falls back to screen capture when blank or failed (`captured_by=screen`). |
| `--monitor <index\|all\|-1>` | 整个虚拟桌面 / entire virtual desktop | 指定显示器索引（0 起，见 `info.monitors`）；`all` 或 `-1` 表示全部。<br>Zero-based monitor index from `info.monitors`; `all` or `-1` means the whole virtual desktop. |
| `--region <x,y,w,h>` | — | 截取屏幕区域（物理像素）。 / Capture a screen region in physical pixels. |
| `--scale <0.05~4>` | `1` | 缩放输出图片。 / Scale the output image. |
| `--max-width <px>` | — | 若图片过宽，按比例缩小到该宽度以内（与 `--scale` 同时给出时取更小结果）。<br>Downscale proportionally to at most this width (the smaller factor wins when combined with `--scale`). |
| `--format png\|jpg` | 由 `--out` 扩展名推断，默认 `png` | 输出格式 / Output format |
| `--quality <10~100>` | `90` | JPG 质量 / JPEG quality |

**返回字段 / Returns**

`path, image_width, image_height, region (屏幕区域 [x,y,w,h]), scale, captured_by (screen|printwindow), cursor {x,y}`，缩放时附带 `mapping`，窗口截图附带 `window`。

**坐标换算 / Coordinate mapping**

- 未缩放（`scale=1`）：`屏幕坐标 = region.x + 图片x, region.y + 图片y`。<br>Unscaled: `screen = region.x + image_x, region.y + image_y`.
- 已缩放：`屏幕坐标 = region.x + 图片x / scale, region.y + 图片y / scale`。<br>Scaled: `screen = region.x + image_x / scale, region.y + image_y / scale`.

### 3.3 `pixel`

读取屏幕某一点颜色。 / Read the color of one screen pixel.

| 选项 / Option | 必需 / Required | 说明 / Description |
| --- | --- | --- |
| `--x <int>` | 是 / yes | 屏幕 X / Screen X |
| `--y <int>` | 是 / yes | 屏幕 Y / Screen Y |

**返回 / Returns:** `x, y, color ("#RRGGBB"), rgb ([r,g,b])`.

### 3.4 `windows`

按 z-order 列出顶层窗口。 / List top-level windows in z-order.

| 选项 / Option | 默认 / Default | 说明 / Description |
| --- | --- | --- |
| `--filter <text>` | — | 在标题、类名、进程名中做不区分大小写子串过滤 / Case-insensitive substring filter over title, class and process |
| `--process <name>` | — | 精确匹配进程名（忽略大小写，可带 `.exe`）/ Exact process name match (case-insensitive, `.exe` optional) |
| `--all` | 关 / off | 包含隐藏窗口、工具窗口、无标题窗口 / Include hidden, tool and untitled windows |
| `--limit <N>` | `80` | 最多返回条数 / Maximum number of entries |

**返回 / Returns:** `count, foreground_hwnd, windows[]`

每个窗口字段 / Window fields: `z` (z-order index), `hwnd`, `title`, `class`, `process`, `pid`, `rect [x,y,w,h]`, `center [x,y]`, `minimized`, `maximized`, `active`, `visible`, `cloaked`, `tool_window`。

### 3.5 `window <subcommand>`

窗口定位（所有子命令通用）/ Window selection (shared by all subcommands):

| 选择方式 / Selector | 说明 / Description |
| --- | --- |
| `--hwnd <N\|0xN>` | 直接用窗口句柄；必须存在 / Use an exact window handle; must exist |
| `--title <substring>` | 标题匹配：先尝试忽略大小写精确匹配，否则子串匹配；多个命中时优先前台窗口，否则取 z-order 最靠前窗口。<br>Title match: exact (case-insensitive) first, then substring; multiple hits prefer the foreground window, else the topmost in z-order. |
| `--process <name>` | 进程名匹配（可与 `--title` 组合）/ Match by process name (can be combined with `--title`) |

| 子命令 / Subcommand | 选项 / Options | 说明 / Description |
| --- | --- | --- |
| `activate`（`focus`） | — | 恢复最小化并切到前台；依次尝试 `ShowWindow(RESTORE)`、线程输入附加、`BringWindowToTop`、`SetForegroundWindow`、`SwitchToThisWindow`、TOPMOST 切换、模拟 Alt 解锁。全部失败时返回 `code=ACTIVATE_FAILED`，并附带 `window` 与 `foreground`。<br>Restore if minimized and bring to foreground via several fallbacks; raises `ACTIVATE_FAILED` with `window` and `foreground` if all fail. |
| `minimize` / `maximize` / `restore` | — | 最小化 / 最大化 / 还原 / Minimize, maximize or restore |
| `close` | — | 发送 `WM_CLOSE`；返回 `still_exists` / Sends `WM_CLOSE`; returns `still_exists` |
| `move`（`resize` / `set`） | `--x --y --width --height`（别名 `--w --h`） | 移动和/或调整尺寸；省略字段保持原值；宽高不得小于 50；最大化/最小化窗口会先还原。<br>Move and/or resize; omitted fields keep current values; width/height must be ≥ 50; maximized/minimized windows are restored first. |
| `state` | — | 返回单个窗口信息 / Return one window's information |
| `list` | 同 `windows` / same as `windows` | 等价于 `windows` 命令 / Equivalent to the `windows` command |

**返回 / Returns:** `ok, action, window`（部分子命令附带 `activated` / `still_exists`）。

### 3.6 `uia tree`

输出 UI Automation 控件树。 / Dump the UI Automation control tree.

**范围与过滤选项（`uia tree/click/set/focus/text` 通用）/ Scope & filter options (shared by `uia tree/click/set/focus/text`)**

| 选项 / Option | 默认 / Default | 说明 / Description |
| --- | --- | --- |
| `--hwnd <N>` / `--title <substr>` / `--process <name>` | 当前前台窗口 / foreground window | 目标窗口；均未指定且未给 `--desktop` 时使用前台窗口。<br>Target window; when none is given (and `--desktop` is absent), the foreground window is used. |
| `--desktop` | 关 / off | 以整个桌面根元素为起点 / Start from the desktop root element |
| `--max-depth <N>` | `10` | 最大深度（0–40）/ Maximum depth (0–40) |
| `--max-elements <N>` | `300` | 最多收集元素数（1–3000）；超出时 `truncated=true` / Maximum collected elements (1–3000); sets `truncated=true` when exceeded |
| `--interactive-only` | 关 / off | 只保留可交互元素（交互角色、可聚焦或带 Invoke/Value/Toggle/SelectionItem/ExpandCollapse/LegacyIAccessible Pattern）。<br>Keep only interactive elements (interactive roles, focusable, or having an actionable pattern). |
| `--include-offscreen` | 关 / off | 包含离屏元素（默认跳过离屏元素及其子树）/ Include off-screen elements (by default off-screen subtrees are skipped) |
| `--filter <text>` | — | 在 name / automation-id / class / value / role 中做不区分大小写子串过滤 / Case-insensitive substring filter over name, automation-id, class, value and role |

**返回 / Returns:** `root`（窗口对象或 `null`）、`count`、`truncated`、`elements[]`、`hint`（截断时）。

元素字段 / Element fields:

| 字段 / Field | 说明 / Description |
| --- | --- |
| `i` | 0 起始索引，用于 `--index` / Zero-based index used by `--index` |
| `depth` | 相对根的深度 / Depth relative to the root |
| `role` | 控件类型（去掉 `ControlType.` 前缀），如 `Button`、`Edit`、`ListItem`、`ComboBox`、`Document`、`Window` / Control type without the `ControlType.` prefix |
| `name` | 控件名称（最多 160 字符，超出以 `…` 结尾）/ Control name (truncated to 160 chars with `…`) |
| `aid` | AutomationId |
| `cls` | ClassName |
| `rect` / `center` | `[x,y,width,height]` 屏幕物理像素矩形与中心点 / Screen-pixel rectangle and center |
| `enabled` / `focused` | 是否启用 / 是否有键盘焦点 / Enabled and keyboard-focused flags |
| `patterns[]` | 支持的 Pattern 简称，如 `Invoke`、`Value`、`Toggle`、`SelectionItem`、`ExpandCollapse`、`Scroll`、`Text`、`Window`、`LegacyIAccessible` / Supported pattern short names |
| `value?` | ValuePattern 的值（最多 300 字符）/ ValuePattern value (up to 300 chars) |
| `toggle?` | TogglePattern 状态（`On`/`Off`/`Indeterminate`）/ Toggle state |
| `expand?` | ExpandCollapsePattern 状态 / Expand-collapse state |

> 结构容器（空名称、非交互、无值的 Pane/Group/Custom 等）不会出现在结果中，但遍历仍会进入其子节点以发现控件。 / Empty structural containers (unnamed, non-interactive panes/groups/custom) are omitted from results while traversal still descends into their children.

### 3.7 `uia text`

读取窗口文本。 / Read text from a window.

- 优先查找带 TextPattern 的 `Document` 元素（`via: "TextPattern"`）；找不到则取第一个带 TextPattern 的后代；如果仍为空，再读取当前焦点元素的 ValuePattern（`via: "FocusedElement.ValuePattern"`）。<br>Prefers a `Document` with TextPattern (`via: "TextPattern"`), then the first descendant with TextPattern, then the focused element's ValuePattern (`via: "FocusedElement.ValuePattern"`).
- **返回 / Returns:** `ok, via, text, length, truncated (text > 30000), root?`。
- 没有可用文本时返回错误。 / Returns an error when no text source is available.

### 3.8 `ocr`

调用 Windows 自带 OCR 对截图或图片做文字定位。 / Locate text in a screenshot or image using the built-in Windows OCR engine.

| 选项 / Option | 默认 / Default | 说明 / Description |
| --- | --- | --- |
| `--image <path>` | 现场截取整屏 / capture the full screen on the fly | 输入图片路径（PNG/JPG/BMP 等）。 / Input image path (PNG/JPG/BMP, etc.) |
| `--region <x,y,w,h>` | 整图 / whole image | 只在图片的指定区域做 OCR（原图像素坐标）；返回坐标已自动加回区域偏移。<br>OCR only this region (original-image pixels); returned coordinates are offset back to the original image. |
| `--upscale <0.5~3>` | `1` | OCR 前缩放倍数；小字号建议 `2`；输出坐标已除回原图尺度。<br>Scale factor before OCR; `2` recommended for tiny UI fonts; returned coordinates are divided back. |

**返回字段 / Returns:** `ok, width, height, language, upscale, image, temp_image, text, lines[]`, 可选 `region_offset`。

每行 / Each line: `text`（引擎原文，可能含空格 / raw engine text, may contain spaces）、`compact`（词拼接无空格 / words concatenated without spaces）、`x, y, width, height, cx, cy`、`words[]`（每词含 `text, x, y, width, height, cx, cy`）。坐标相对 `--image` 原图左上角。

```powershell
$shot = (& $dc screenshot) | ConvertFrom-Json
$ocr  = (& $dc ocr --image $shot.path --upscale 2) | ConvertFrom-Json
$target = $ocr.lines | Where-Object { $_.compact -match '登录' } | Select-Object -First 1
# 原图未缩放且未裁剪时，OCR 坐标即屏幕坐标 / With an unscaled full-screen shot, OCR coords are screen coords
& $dc mouse click --x ([int]$target.cx) --y ([int]$target.cy)
```

---

## 4. 鼠标命令 / Mouse Commands

所有鼠标命令都支持前台校验（`--fg-title` / `--fg-hwnd` / `--fg-process`）与 `--instant`（跳过缓动与类人停顿）。 / Every mouse command supports the foreground guards and `--instant`.

| 子命令 / Subcommand | 选项 / Options | 说明 / Description |
| --- | --- | --- |
| `move` | `--x <X> --y <Y>` 或 `--dx <DX> --dy <DY>`；`--duration <ms>`（默认 160）；`--steps <N>`；`--instant` | 平滑缓动移动到绝对坐标或相对当前位置偏移。默认带微小轨迹抖动；到达后精确定位到目标像素。<br>Eased movement to absolute coordinates or relative to the current cursor. Default human-like trajectory; finishes exactly on the target pixel. |
| `click` | `--x --y`（可选，先移动过去）；`--button left\|right\|middle`（默认 `left`）；`--count <1~10>`（默认 1）；`--interval <ms>`（多击间隔，默认 90）；`--modifiers "ctrl,shift"`；`--duration <ms>`（默认 150）；`--instant` | 单击/多击；`--modifiers` 在点击期间按住修饰键。 / Click or multi-click; `--modifiers` are held during the click. |
| `doubleclick` | 同 `click` 的通用选项 | 等价于 `click --count 2` / Alias of `click --count 2` |
| `rightclick` | 同上 / same | 等价于 `click --button right` / Alias of `click --button right` |
| `middleclick` | 同上 / same | 等价于 `click --button middle` / Alias of `click --button middle` |
| `down` / `up` | `--button left\|right\|middle`；可选 `--x --y` 先移动；`--duration` | 按下或抬起鼠标按键（用于自定义拖拽，需成对调用）。 / Press or release a button (for custom gestures; call in pairs). |
| `drag` | `--from "x,y" --to "x,y"`，或 `--points "x1,y1;x2,y2;..."`；`--button left`；`--duration <ms>`（默认 520）；`--steps <N>`；`--modifiers`；`--instant` | 按住并沿两点或多点路径拖拽；内部 `finally` 保证抬起按键；到达终点后精确落点。<br>Hold and drag along a two-point or multi-point path; releases the button in `finally`; ends exactly on the last point. |
| `scroll` | `--direction up\|down\|left\|right` + `--clicks <N>`（默认 3），或 `--amount <±notches>`（正=上/右）；可选 `--x --y` 先移动；`--instant` | 垂直/水平滚轮，每格 120 单位并带随机间隔。 / Vertical/horizontal wheel in 120-unit notches with jittered intervals. |
| `position`（`pos`） | — | 返回当前光标 `x, y`。 / Return the current cursor `x, y`. |

**返回字段 / Returns**

- `move` → `x, y, from [x,y]`
- `click` → `action, button, count, x, y`
- `down` / `up` → `action, button, x, y`
- `drag` → `action, from, to, points, button, x, y`
- `scroll` → `action, direction, notches`
- `position` → `x, y`

**示例 / Examples**

```powershell
& $dc mouse click --x 640 --y 420 --fg-title "记事本"
& $dc mouse doubleclick --x 700 --y 305 --fg-title "记事本"
& $dc mouse drag --from "760,305" --to "640,305" --duration 300 --fg-title "记事本"
& $dc mouse drag --points "100,100;200,120;300,180;400,140" --duration 600
& $dc mouse scroll --direction down --clicks 5 --x 900 --y 400
& $dc mouse move --dx 10 --dy -5 --instant
```

---

## 5. 键盘命令 / Keyboard Commands

所有键盘命令都支持前台校验 / All keyboard commands support the foreground guards.

| 子命令 / Subcommand | 语法 / Syntax | 说明 / Description |
| --- | --- | --- |
| `press`（`combo` / `tap`） | `key press <combo>` 或 `--combo "<combo>"` | 发送组合键。修饰键先按下，主键按下/抬起，最后逆序释放修饰键。支持多主键（依次敲击）。<br>Send a key combo: modifiers down, main keys tapped in order, modifiers released in reverse. |
| `down` / `up` | `key down <key>` / `key up <key>`（或 `--key`） | 单独按下或抬起一个键（用于按住 Shift/Ctrl 等）。 / Hold or release a single key (e.g., Shift/Ctrl). |
| `type`（`text`） | `key type --text "..."` 或 `--text-file <file>`；`--method unicode\|paste`；`--interval <ms>`（默认 4）；`--keep-clipboard` | 输入任意 Unicode 文本。`unicode`：逐字符发送 `KEYEVENTF_UNICODE`（绕过输入法，支持 emoji 代理对）；`\r\n`/`\n` → 回车，`\t` → Tab。`paste`：写入剪贴板后按 `Ctrl+V`，默认自动恢复原文本剪贴板（`--keep-clipboard` 不恢复）。<br>Type arbitrary Unicode text. `unicode`: per-character `KEYEVENTF_UNICODE` (bypasses IMEs, supports emoji surrogate pairs); newlines become Enter, tabs become Tab. `paste`: copy to clipboard then press `Ctrl+V`, restoring previous text clipboard by default (`--keep-clipboard` keeps it). |

**重要提示 / Important notes**

- **输入文本一律用 `key type`**，不要用 `key press` 逐字母输入：中文输入法开启时字母 VK 事件会被输入法拦截并进入候选组合，导致文字丢失或延迟出现。<br>**Always use `key type` for text** — with a Chinese IME active, letter-level `key press` events are intercepted by the IME and may be lost or delayed.
- 某些 Win32/WinForms 控件在注入 Unicode 文本后会忽略 `Ctrl+A`；全选请改用 `key press ctrl+home` + `key press ctrl+shift+end`。<br>Some Win32/WinForms controls ignore `Ctrl+A` after Unicode injection; use `key press ctrl+home` + `key press ctrl+shift+end` to select all instead.
- 所有按键发送前都会校验 `SendInput` 返回值；失败时抛出带 Win32 错误码的异常。<br>Every `SendInput` call validates its return value and reports Win32 error codes on failure.

**返回字段 / Returns**

- `press` → `action:"press", combo`
- `down` / `up` → `action, key`
- `type` → `action:"type", method, length`

**示例 / Examples**

```powershell
& $dc key press ctrl+c --fg-title "记事本"
& $dc key press ctrl+shift+esc
& $dc key type --text "你好，豆包 DC! ✓" --fg-title "记事本"
& $dc key type --text-file "C:\temp\long_text.txt" --fg-title "记事本"
& $dc key type --method paste --text "长文本粘贴模式"
& $dc key down shift ; & $dc key press a ; & $dc key up shift
```

---

## 6. 剪贴板命令 / Clipboard Commands

| 子命令 / Subcommand | 选项 / Options | 说明 / Description |
| --- | --- | --- |
| `get` | `--format text\|image\|files`（默认 `text`）；图片输出路径 `--out <png>` | 读取剪贴板。`text` 返回 `has_text, text, length, available_formats`；`image` 返回 `has_image, path, width, height`；`files` 返回 `files[]`。<br>Read clipboard. `text` returns `has_text, text, length, available_formats`; `image` returns `has_image, path, width, height`; `files` returns `files[]`. |
| `set` | `--text "..."` 或 `--text-file <file>` 或 `--image <path>` | 写入文本或图片；剪贴板被占用时自动重试最多 8 次。<br>Write text or an image; retries up to 8 times while the clipboard is locked. |
| `clear` | — | 清空剪贴板。 / Clear the clipboard. |

```powershell
& $dc clipboard get | ConvertFrom-Json | ForEach-Object { $_.text }
& $dc clipboard set --text "Hello clipboard"
& $dc clipboard set --text-file "C:\temp\text.txt"
& $dc clipboard set --image "C:\temp\shot.png"
& $dc clipboard get --format image --out "C:\temp\from_clipboard.png"
```

---

## 7. UI Automation 操作 / UI Automation Actions

### 7.1 元素选择器 / Element selectors

`uia click` / `uia set` / `uia focus` 共用（范围与过滤选项见 3.6）。 / Shared by `uia click`, `uia set` and `uia focus` (scope/filter options in 3.6).

| 选择器 / Selector | 说明 / Description |
| --- | --- |
| `--index <i>` | 使用 `uia tree` 结果中的 `i`；调用时必须使用与 `tree` 完全相同的范围/过滤参数。<br>Use `i` from `uia tree`; pass exactly the same scope/filter options as the tree call. |
| `--name <text>` | 名称包含（忽略大小写）；加 `--exact` 为精确匹配。<br>Name contains (case-insensitive); add `--exact` for exact match. |
| `--automation-id <value>` | AutomationId 精确匹配（忽略大小写）。 / Exact AutomationId match (case-insensitive). |
| `--role <role>` | 控件角色精确匹配，如 `Button`、`Edit`、`ListItem`。 / Exact control role match. |
| `--class <class>` | ClassName 精确匹配（忽略大小写）。 / Exact ClassName match (case-insensitive). |
| `--nth <0..N-1>` | 多个匹配时选择第 N 个（0 起）。未提供且匹配多于一个时返回 `AMBIGUOUS_ELEMENT` 与 `candidates[]`（最多 8 个）。<br>Pick the N-th match (0-based). If omitted with multiple matches, fails with `AMBIGUOUS_ELEMENT` and up to 8 `candidates[]`. |

### 7.2 `uia click`（别名 `invoke` / `toggle` / `select` / `expand` / `collapse`）

| 选项 / Option | 默认 / Default | 说明 / Description |
| --- | --- | --- |
| `<选择器 / selectors>` | 必需 / required | 见 7.1 / see 7.1 |
| `--pattern <auto\|invoke\|toggle\|select\|expand\|collapse>` | `auto` | 指定 Pattern；别名子命令在未指定 `--pattern` 时自动使用对应 Pattern。`auto` 依次尝试 Invoke → Toggle → SelectionItem → ExpandCollapse（折叠则展开，展开则折叠）→ LegacyIAccessible 默认动作，最后回退为鼠标点击元素中心（需前台校验）。<br>Force a pattern; alias subcommands select their own pattern. `auto` tries Invoke → Toggle → SelectionItem → ExpandCollapse (toggle expand/collapse) → LegacyIAccessible default action, then falls back to a mouse click on the center (requires foreground guard). |

**返回 / Returns:** `action:"click", via (Invoke | Toggle | SelectionItem.Select | ExpandCollapse | LegacyIAccessible.DoDefaultAction | mouse_click_center), element{...}, clicked_at?`。

- 元素禁用（`enabled=false`）时返回错误，不会尝试点击。 / Disabled elements fail immediately.
- 指定 `--pattern` 但元素不支持该 Pattern 时返回错误。 / Requesting an unsupported pattern fails with an error.

### 7.3 `uia set`

- 选择器 + `--text "..."` 或 `--text-file <file>`。 / Selectors plus `--text` or `--text-file`.
- 要求元素支持 `ValuePattern` 且 `IsReadOnly=false`；否则返回错误并建议改用 `uia click` + `key press ctrl+a` + `key type`。<br>Requires `ValuePattern` and `IsReadOnly=false`; otherwise returns an error suggesting `uia click` + `key press ctrl+a` + `key type`.
- **返回 / Returns:** `previous, value, matched (value == text), element`。

### 7.4 `uia focus`

- `SetFocus()` 后等待 120ms 并读取 `HasKeyboardFocus`。 / Calls `SetFocus()`, waits 120 ms and reads `HasKeyboardFocus`.
- **返回 / Returns:** `focused, element`（`element.focused` 同步更新 / updated accordingly）。

---

## 8. 等待 / 应用 / 进程 / 批处理 / Wait, Apps, Processes, Batch

### 8.1 `wait`

三种模式之一 / one of three modes:

| 模式 / Mode | 选项 / Options | 说明 / Description |
| --- | --- | --- |
| 毫秒 / milliseconds | `--ms <N>` | 等待 N 毫秒（≤ 600000）。 / Sleep N ms (≤ 600000). |
| 窗口 / window | `--window <title substr>`（或 `--title`），可选 `--process`；`--timeout <ms>`（默认 10000）；`--interval <ms>`（默认 150） | 轮询直到出现可见普通窗口，返回 `found, elapsed_ms, window`；超时返回 `TIMEOUT`。<br>Poll until a visible normal window matches; returns `found, elapsed_ms, window`; timeout gives `TIMEOUT`. |
| 像素 / pixel | `--pixel "x,y"`；`--color RRGGBB`（`#` 可省略）；`--tolerance <0~255>`（默认 12）；`--timeout <ms>`（默认 5000）；`--interval <ms>`（默认 150） | 逐通道容差比较；匹配返回 `matched, elapsed_ms, color, target`；超时返回 `TIMEOUT` 及 `last_color`。<br>Per-channel tolerance comparison; success returns `matched, elapsed_ms, color, target`; timeout returns `TIMEOUT` with `last_color`. |

### 8.2 `app`

| 子命令 / Subcommand | 选项 / Options | 说明 / Description |
| --- | --- | --- |
| `list` | `--filter <text>` | 扫描当前用户与公共开始菜单的 `.lnk` / `.url` / `.appref-ms`，解析 `.lnk` 目标与参数，过滤卸载/帮助类项。返回 `count, apps[{name, target, args, shortcut, ext}]`。<br>Scans user and common Start Menu shortcuts, resolves `.lnk` targets/arguments and filters uninstall/help entries. Returns `count, apps[...]`. |
| `launch`（`start`） | `--name <App>` 或 `--path <path>` 或 `--shell <URI>`；可选 `--args "..."`、`--cwd <dir>` | `--name` 先精确匹配开始菜单项，再唯一子串匹配，最后在 `PATH` 中查找可执行文件；多候选返回 `AMBIGUOUS_APP` 与 `candidates[]`。通过 ShellExecute 启动，返回 `launched, target, args, name, pid?`。<br>`--name` prefers exact Start Menu name, then a unique substring match, then resolves from `PATH`; multiple candidates raise `AMBIGUOUS_APP` with `candidates[]`. Launches via ShellExecute and returns `launched, target, args, name, pid?`. |

### 8.3 `process list`

| 选项 / Option | 默认 / Default | 说明 / Description |
| --- | --- | --- |
| `--filter <text>` | — | 在进程名与主窗口标题中做子串过滤 / Substring filter over process name and main window title |
| `--all-processes`（或 `--all`） | 关 / off | 包含没有主窗口的后台进程 / Include background processes without a main window |

**返回 / Returns:** `count, processes[{pid, name, title, memory_mb}]`（最多 200 条 / up to 200 entries）。

### 8.4 `batch`

| 选项 / Option | 说明 / Description |
| --- | --- |
| `--file <path>` | 读取 UTF-8 JSON 文件，内容为“命令参数数组”的数组，例如 `[["window","activate","--title","记事本"],["key","type","--text","Hello"]]`。<br>Read a UTF-8 JSON file containing an array of command-argument arrays. |
| `--json "<json>"` | 直接传 JSON（仅建议用于无引号/无空格的简单命令；含引号时请用 `--file`）。<br>Pass JSON inline (recommended only for simple commands without quotes/spaces; use `--file` otherwise). |
| `--continue-on-error` | 某步失败后继续执行剩余步骤（默认立即中止）。 / Keep executing after a failed step (default aborts immediately). |

**语义 / Semantics**

- 每一步的字符串会按普通命令行参数解析（数字请写成字符串或 JSON 数字，内部统一转字符串）。<br>Each step is parsed like normal CLI arguments (numbers may be JSON numbers or strings).
- 禁止嵌套 `batch`。 / Nested `batch` is rejected.
- 全部成功返回 `{ok:true, count, results:[...]}`；任一步失败且未开启 `--continue-on-error` 时返回 `{ok:false, error, failed_index, results:[...]}`。<br>All steps succeed → `{ok:true, count, results:[...]}`; a failure stops the batch and returns `{ok:false, error, failed_index, results:[...]}` unless `--continue-on-error` is set.

**示例文件 / Example file**

```json
[
  ["window", "activate", "--title", "记事本"],
  ["uia", "focus", "--title", "记事本", "--automation-id", "inputBox"],
  ["key", "press", "ctrl+a", "--fg-title", "记事本"],
  ["key", "type", "--text", "批处理写入完成", "--fg-title", "记事本"],
  ["screenshot", "--window", "记事本", "--out", "C:\\temp\\notepad.png"]
]
```

### 8.5 `help` / `version`

- `help` 返回命令列表 JSON；`version` 返回引擎名称与版本（`1.0.0` 为引擎内部版本，插件平台版本为 `1.0.1`）。<br>`help` returns a JSON command list; `version` returns engine name and version (internal engine version `1.0.0`, Doubao plugin version `1.0.1`).

---

## 9. 按键名称表 / Key Names

| 类别 / Category | 按键名（忽略大小写）/ Key names (case-insensitive) |
| --- | --- |
| 字母/数字 / Letters & digits | `a`–`z`, `0`–`9` |
| 功能键 / Function keys | `f1`–`f24` |
| 编辑/导航 / Editing & navigation | `enter` (`return`), `tab`, `esc` (`escape`), `space`, `backspace` (`back`, `bksp`), `delete` (`del`), `insert` (`ins`), `home`, `end`, `pageup` (`pgup`), `pagedown` (`pgdn`), `up`, `down`, `left`, `right` |
| 锁定/系统 / Locks & system | `capslock` (`caps`), `numlock`, `scrolllock`, `printscreen` (`prtsc`), `pause`, `apps` (`menu`, `contextmenu`) |
| 修饰键 / Modifiers | `ctrl` (`control`), `lctrl`, `rctrl`, `alt`, `lalt`, `ralt`, `shift`, `lshift`, `rshift`, `win` (`lwin`, `meta`, `super`), `rwin` |
| 小键盘 / Numpad | `numpad0`–`numpad9`, `multiply`, `add`, `subtract`, `decimal`, `divide`, `minus`, `plus` |
| 媒体/浏览器 / Media & browser | `volumeup` (`volup`), `volumedown` (`voldown`), `volumemute` (`mute`), `playpause`, `nexttrack`, `prevtrack`, `stop`, `browserback`, `browserforward`, `browserrefresh`, `browserstop`, `browserhome`, `search`, `favorites` |
| 符号键位 / Symbol keys | `-`, `=`, `[`, `]`, `\`, `;`, `'`, `,`, `.`, `/`, `` ` ``；别名 `minus`, `plus`, `comma`, `period`, `slash`, `semicolon`, `quote`, `backslash`, `lbracket`, `rbracket`, `backtick`, `equals` |

组合键写法 / Combo syntax: `ctrl+shift+esc`、`alt+tab`、`win+r`、`ctrl++`（等价 `ctrl+plus`）。`ctrl`/`alt`/`shift`/`win` 会被识别为修饰键并自动按住/释放。 / Modifiers are detected and held/released automatically.

---

## 10. 错误码 / Error Codes

| `code` | 触发条件 / Condition | 处理建议 / Recommended handling |
| --- | --- | --- |
| `OUT_OF_SCREEN` | 坐标不在 `info.virtual_screen` 内 / Coordinate outside `info.virtual_screen` | 重新 `info`、检查多显示器负坐标或截图缩放换算。<br>Re-check `info`, negative multi-monitor coordinates or screenshot scale mapping. |
| `FOREGROUND_MISMATCH` | `--fg-*` 校验失败 / Foreground guard mismatch | 重新 `info`，`window activate` 后再输入；把激活与输入放进同一 batch。<br>Run `info`, re-activate, then retry; keep activation and input in one batch. |
| `ACTIVATE_FAILED` | 窗口无法切到前台；错误 JSON 含 `window` 与 `foreground` / Window cannot be brought to foreground; JSON includes `window` and `foreground` | 检查是否有模态框、更高权限窗口、其他虚拟桌面；不要盲目重试输入。<br>Check for modal dialogs, elevated windows or other virtual desktops; do not send input blindly. |
| `AMBIGUOUS_ELEMENT` | UIA 选择器匹配多个元素；附 `candidates[]` / Selector matched multiple elements; includes `candidates[]` | 增大精度：`--exact`、`--automation-id`、`--role` 或 `--nth`。<br>Narrow with `--exact`, `--automation-id`, `--role` or `--nth`. |
| `AMBIGUOUS_APP` | `app launch --name` 匹配多个开始菜单项；附 `candidates[]` / Multiple Start Menu apps matched | 使用精确名称或 `--path`。<br>Use the exact name or `--path`. |
| `TIMEOUT` | `wait` 窗口或像素等待超时；像素模式附 `last_color` / Wait timed out; pixel mode includes `last_color` | 重新截图观察当前状态，再决定下一步。<br>Take a fresh screenshot and reassess. |
| 无 / none | 其他错误：参数缺失/无效、窗口或元素不存在、SendInput 失败、OCR 失败、文件不存在、剪贴板占用等 / Other errors: missing/invalid options, missing window/element, SendInput failure, OCR failure, missing file, clipboard locked, etc. | 查看 `error` 文本与 `type` 字段；修正参数或状态后重试。<br>Inspect `error` and `type`; fix inputs/state before retrying. |

---

*本手册与仓库 README 均保持中英双语同步；若发现遗漏或错误，欢迎提交 Issue / PR。 / This manual and the repository README are kept in bilingual sync; issues and PRs for omissions or mistakes are welcome.*