---
name: local-desktop-control
description: 直接操控用户本机 Windows 真实桌面（非虚拟桌面/云电脑）：截屏、窗口管理、鼠标键盘精确输入、UI 自动化控件树、OCR 文字定位、剪贴板、应用启动与批处理。用户要求查看或操作本机屏幕、点击界面、输入文字、打开软件或跨应用完成桌面任务时使用。
metadata:
  display_name: 本地桌面直控
  display_description: 直接操控你当前这台 Windows 电脑的真实桌面：截屏观察、鼠标键盘输入、窗口与 UI 控件精准操作、OCR 找字、剪贴板和应用启动，支持批处理与前台校验，无需虚拟电脑或云电脑。
---

# 本地桌面直控（dc 引擎）

本技能随包提供本地桌面控制引擎，**运行在用户当前这台 Windows 电脑的真实交互桌面**上（不是虚拟桌面、不是云电脑）。通过 `scripts/dc.ps1` 调用：首次运行会把 `scripts/DesktopControl.cs` 编译为缓存 exe，之后直接复用。

- 所有命令输出**单行 UTF-8 JSON**：成功 `{"ok":true,...}`，失败 `{"ok":false,"error":"...","code":"..."}`，退出码 0 / 1。
- 依赖：Windows 10/11 + Windows PowerShell 5.1 + .NET Framework 4.x（系统自带）。OCR 使用 Windows 自带 OCR 引擎（中文 `zh-Hans-CN`）。

## 调用方式

本技能脚本位于 **本 SKILL.md 所在目录** 的 `scripts/dc.ps1`。设技能目录为 `<SKILL_DIR>`，在 PowerShell 中执行：

```powershell
$dc = "<SKILL_DIR>\scripts\dc.ps1"
powershell.exe -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $dc <命令> [参数...]
```

也可以直接用 `& $dc <命令> [参数...]`（pwsh 7 / Windows PowerShell 均可）。

> 若 `<SKILL_DIR>\scripts\dc.ps1` 不存在，说明插件文件未同步完整：告知用户并请其在插件管理页重新启用或更新「本地桌面直控」，不要自行伪造脚本。

- **参数格式**：`--名称 值` 或 `--名称=值`；布尔开关直接写 `--flag`。
- **引号与特殊字符**：`<command>` 经 `powershell.exe -File` 传参时会剥离参数里的双引号。文本含引号、换行或复杂符号时，**必须写入 UTF-8 文件再用 `--text-file <文件>`**；`batch` 一律用 `--file <JSON文件>`。
- **批处理**：连续多步操作写入一个 JSON 数组文件后执行一次 `batch --file <path>`（同一进程内顺序执行，避免多次启动开销，也更不容易被用户操作打断）：

```json
[
  ["window", "activate", "--title", "记事本"],
  ["key", "type", "--text", "Hello", "--fg-title", "记事本"],
  ["screenshot", "--out", "C:\\temp\\after.png"]
]
```

文件编码 UTF-8。任何一步失败会停止并返回 `failed_index`；加 `--continue-on-error` 可继续执行剩余步骤。

## 必须遵守的操作规范

1. **先观察，再动作，后验证**：
   - 先 `info` 看屏幕/光标/前台窗口；再 `screenshot` 看画面（用 Read 查看返回的图片路径）；需要精确定位文字用 `ocr`，需要控件用 `uia tree`。
   - 每次点击/输入/窗口操作后，用新的 `screenshot`、`uia tree`、`uia text` 或 `pixel` 验证结果；没有变化就重新观察，**不要盲目重复点击**。
2. **用户可能同时正在使用这台电脑**。坐标点击和键盘输入前，必须让目标窗口处于前台：
   - 先 `window activate --title "<标题包含>"`（或 `--hwnd` / `--process`），失败会返回 `code=ACTIVATE_FAILED`，此时**停止输入**并重新观察。
   - 所有 `mouse` / `key` 命令都可附加 `--fg-title "<标题包含>"`、`--fg-hwnd <句柄>` 或 `--fg-process <进程名>`，执行前校验前台窗口，不匹配立即返回 `FOREGROUND_MISMATCH`。**建议在 batch 中把 `window activate` 与后续输入放进同一批，并给每条输入命令加 `--fg-title`**。
   - 优先使用 `uia click`（通过 UI Automation 的 Invoke/Toggle 等模式直接触发控件，不依赖坐标和前台）；仅在没有可用控件时才用截图坐标点击。
3. **文本输入**：
   - 要输入文字（尤其中文）一律用 `key type --text "..."` 或 `--text-file <文件>`（Unicode 注入，绕过中文输入法）。**不要用 `key press` 逐个字母敲文本**——中文输入法开启时字母键会被输入法拦截。
   - 清空输入框并重填：先聚焦，`key press ctrl+a`，再 `key type ...`。若 `ctrl+a` 在该控件中无效（部分 Win32/WinForms 控件在注入 Unicode 文本后会忽略 Ctrl+A，实测如此），改用：`key press ctrl+home` → `key press ctrl+shift+end` → `key type ...`。
   - 长文本（>500 字）或含大量特殊符号：用 `key type --method paste --text-file <文件>`，或 `clipboard set --text-file <文件>` 后 `key press ctrl+v`。
   - 支持 ValuePattern 的输入框优先 `uia set`（直接用 `uia tree` 里的元素信息确认是否带 `Value` pattern）。
4. **坐标与截图换算**：
   - 所有坐标都是**物理像素屏幕坐标**（多显示器可为负，以 `info.virtual_screen` 为准）；越界返回 `OUT_OF_SCREEN`。
   - `screenshot` 返回 `region=[x,y,w,h]` 与 `scale`。**未缩放时（scale=1）屏幕坐标 = region 左上角 + 图片坐标**。若使用了 `--scale` 或 `--max-width`，换算公式：`屏幕坐标 = region.x + 图片x / scale`，`region.y + 图片y / scale`。
   - `screenshot --window` 使用 `PrintWindow` 截取窗口自身（即使被遮挡），`captured_by=printwindow`，`region` 为窗口矩形；失败时回退屏幕截取（`captured_by=screen`）。
5. **OCR**：
   - 先 `screenshot` 得到未缩放原图（scale=1），再 `ocr --image <原图路径>`；小字号界面建议 `--upscale 2`（坐标已自动换算回原图）。
   - 每条 line 含 `text`（可能带空格）、`compact`（无空格拼接）、`x,y,width,height,cx,cy` 和 `words[]`（每个词同样带 `cx,cy`）。点击时用目标词/行的 `cx,cy`。
   - 只做区域 OCR：`--region x,y,w,h` 使用**原图像素坐标**，返回坐标已自动偏移回原图坐标。
6. **不要破坏用户数据**：
   - 不要关闭、改写用户未保存的文档/聊天窗口，除非任务明确要求；不要清空剪贴板或修改系统设置。
   - `window close` 只用于任务要求关闭的窗口，或在确认没有未保存更改时使用。
   - 若 `info.elevated=false`，对“以管理员身份运行”的窗口发送输入会被系统 UIPI 拒绝；这不是引擎故障，告知用户需要以管理员身份运行豆包或目标程序。

## 命令参考

### 观察类

| 命令 | 说明 |
| --- | --- |
| `info`（别名 `screen`） | 返回 `virtual_screen`、`monitors[]`（bounds / working_area / dpi / scale）、`cursor`、`foreground` 窗口、`elevated`、`desktop_input_accessible`。 |
| `screenshot [选项]` | 截屏并保存 PNG/JPG。返回 `path,image_width,image_height,region,scale,captured_by,cursor`。选项：`--out <路径>`（默认存 `%TEMP%\DoubaoDesktopControl\shots\shot-时间.png`）、`--window <hwnd或标题包含>`、`--monitor <索引>`（`all` 或 `-1` 为全部显示器）、`--region x,y,w,h`、`--scale <0.05~4>`、`--max-width <像素>`、`--format png|jpg`、`--quality 10~100`。 |
| `pixel --x X --y Y` | 读取屏幕上一点颜色，返回 `color`（`#RRGGBB`）与 `rgb`。 |
| `windows [--filter <文本>] [--process <进程名>] [--all] [--limit N]` | 列出顶层窗口（按 z-order，含 `hwnd,title,class,process,pid,rect,center,minimized,maximized,active,visible`）。默认只列可见普通窗口；`--all` 含隐藏/工具窗口。 |
| `uia tree [选项]` | 输出 UI Automation 控件树。返回 `root, count, truncated, elements[]`；每个元素含 `i, depth, role, name, aid(automation-id), cls, rect, center, enabled, focused, patterns[], value?, toggle?, expand?`。 |
| `uia text [范围选项]` | 读取窗口文本（优先 TextPattern 的 Document，其次焦点元素 ValuePattern）。返回 `text, length, truncated, via`。 |
| `ocr [选项]` | OCR 找字。`--image <图片>`（省略则现截整屏）、`--region x,y,w,h`、`--upscale 1~3`。返回 `lines[]`（含 `text,compact,x,y,width,height,cx,cy,words[]`）与 `text`。 |

UIA 范围/过滤选项（`uia tree/click/set/focus/text` 通用）：`--hwnd <句柄>`、`--title <标题包含>`、`--process <进程名>`（都不给默认当前前台窗口；`--desktop` 表示整个桌面根）；`--max-depth <默认10>`、`--max-elements <默认300>`、`--interactive-only`（只留可交互控件）、`--include-offscreen`、`--filter <文本>`（按 name/aid/class/value/role 子串过滤）。

元素选择器（`uia click/set/focus` 通用）：`--index <tree 的 i>`，或 `--name <名称包含>`（加 `--exact` 精确匹配）/`--automation-id <值>`/`--role <角色>`/`--class <类名>`，配合 `--nth <0起序号>`。**匹配到多个且未给 `--nth` 时不会猜测**，会返回 `AMBIGUOUS_ELEMENT` 和 `candidates[]`，请收窄条件或用 `--nth`。使用 `--index` 时，范围/过滤参数应与之前 `uia tree` 完全一致。

### 窗口操作

`window <子命令> [--hwnd N | --title <包含> | --process <名>]`

- `activate`（别名 `focus`）：恢复最小化并切到前台；失败返回 `ACTIVATE_FAILED` 和当前前台信息。
- `minimize` / `maximize` / `restore` / `close`（发送 WM_CLOSE）。
- `move`（别名 `resize`/`set`）：`--x --y --width --height`（省略字段保持原值，宽高不得小于 50）。
- `state`：返回单窗口信息。`window list` 等价 `windows`。

窗口匹配规则：有 `--hwnd` 优先；`--title` 先精确匹配标题（忽略大小写）再子串匹配；多个匹配时优先当前前台窗口，否则取 z-order 最靠前的窗口。

### 鼠标（全部支持 `--instant` 跳过缓动，`--fg-title/--fg-hwnd/--fg-process` 前台校验）

| 命令 | 参数与说明 |
| --- | --- |
| `mouse move` | `--x X --y Y`，或相对移动 `--dx DX --dy DY`。`--duration <毫秒，默认160>`、`--steps <步数>`；默认做类人缓动轨迹，`--instant` 直接到位。 |
| `mouse click` | 可选 `--x --y`（先移动过去）；`--button left|right|middle`（默认 left）；`--count <默认1，最大10>`；`--interval <多击间隔ms，默认90>`；`--modifiers "ctrl,shift"`（按住修饰键点击）；`--duration <移动时长ms>`。 |
| `mouse doubleclick` / `rightclick` / `middleclick` | 快捷别名（分别等于 click --count 2 / --button right / --button middle）。 |
| `mouse down` / `mouse up` | `--button`，可选 `--x --y` 先定位。用于按住拖动等自定义操作（记得成对调用）。 |
| `mouse drag` | `--from "x,y" --to "x,y"`，或路径 `--points "x1,y1;x2,y2;..."`；`--button left`；`--duration <总时长ms，默认520>`；`--steps`；`--modifiers`。内部保证抬起按键。 |
| `mouse scroll` | `--direction up|down|left|right` + `--clicks <格数，默认3>`，或 `--amount <±格数，正=上/右>`；可选 `--x --y` 先移动。 |
| `mouse position`（别名 `pos`） | 返回当前光标坐标。 |

### 键盘（全部支持 `--fg-title/--fg-hwnd/--fg-process`）

- `key press <组合键>`（如 `ctrl+c`、`ctrl+shift+esc`、`alt+tab`、`win+r`、`enter`、`esc`、`f5`）。修饰键：`ctrl`/`alt`/`shift`/`win`（也可 `lctrl/rctrl/lshift/...`）。
- `key down <按键>` / `key up <按键>`：按住/抬起单个键。
- `key type --text "文本"` 或 `--text-file <UTF-8文件>`：输入任意 Unicode 文本（换行→回车，Tab→Tab）。`--method unicode`（默认，逐字符 Unicode 注入）或 `--method paste`（写剪贴板后 Ctrl+V，默认自动恢复原文本剪贴板，`--keep-clipboard` 保持粘贴内容）；`--interval <字间毫秒，默认4>`。

按键名（忽略大小写）：`a`~`z`、`0`~`9`、`f1`~`f24`、`enter`/`return`、`tab`、`esc`/`escape`、`space`、`backspace`/`back`、`delete`/`del`、`insert`、`home`、`end`、`pageup`/`pgup`、`pagedown`/`pgdn`、`up`/`down`/`left`/`right`、`capslock`、`numlock`、`scrolllock`、`printscreen`、`pause`、`apps`/`menu`、`win`、`ctrl`、`alt`、`shift`、`numpad0`~`numpad9`、`volumeup`/`volumedown`/`mute`、`playpause`/`nexttrack`/`prevtrack`、`browserback`/`browserforward`/`browserrefresh`/`browserhome`、符号键 `-` `=` `[` `]` `\` `;` `'` `,` `.` `/` `` ` ``（以及 `minus`/`plus`/`comma`/`period`/`slash` 等别名）。组合键里的 `+` 键写 `ctrl+plus` 或 `ctrl++`。

常用快捷键：`ctrl+a` 全选、`ctrl+c` 复制、`ctrl+v` 粘贴、`ctrl+x` 剪切、`ctrl+z` 撤销、`ctrl+s` 保存、`ctrl+f` 查找、`ctrl+home`/`ctrl+end` 行首尾、`ctrl+shift+end` 选到末尾、`alt+tab` 切换窗口、`alt+f4` 关闭窗口、`win+d` 显示桌面、`win+e` 打开资源管理器、`win+r` 运行、`enter`、`esc`、`tab`。

### 剪贴板

- `clipboard get [--format text|image|files] [--out <图片路径>]`：文本返回 `has_text,text,length,available_formats`；图片返回 `has_image,path,width,height`；文件列表返回 `files[]`。
- `clipboard set --text "..."` / `--text-file <文件>` / `--image <图片路径>`。
- `clipboard clear`。

### UI Automation 操作

- `uia click [选择器] [--pattern auto|invoke|toggle|select|expand|collapse]`（别名 `invoke/toggle/select/expand/collapse`）。`auto` 依次尝试 Invoke → Toggle → SelectionItem → ExpandCollapse → LegacyIAccessible，都不支持时回退为鼠标点击元素中心（此时需要前台校验）。返回 `via` 表示实际方式（`Invoke`、`Toggle`、`mouse_click_center` 等）。
- `uia set [选择器] --text "..." | --text-file <文件>`：用 ValuePattern 设值，返回 `previous,value,matched`。
- `uia focus [选择器]`：SetFocus，返回 `focused`。
- `uia text [范围选项]`：见观察类。

### 等待 / 应用 / 进程 / 批处理

- `wait --ms <毫秒>`：等待（≤600000）。
- `wait --window <标题包含>`（或 `--title`，可配 `--process`）`--timeout <ms，默认10000> --interval <ms，默认150>`：轮询直到窗口出现，返回 `window`；超时返回 `TIMEOUT`。
- `wait --pixel x,y --color RRGGBB --tolerance <默认12> --timeout <默认5000> --interval <默认150>`：等待像素颜色匹配；超时返回 `TIMEOUT` 和 `last_color`。
- `app list [--filter <文本>]`：扫描开始菜单快捷方式，返回 `name,target,args,shortcut,ext`。
- `app launch --name <应用名>`（开始菜单名称/子串，找不到再查 PATH）或 `--path <完整路径>` 或 `--shell <URI，如 ms-settings:>`；可加 `--args "..."`、`--cwd <目录>`。返回 `launched,target,name,pid`。
- `process list [--filter <文本>] [--all-processes]`：列出有主窗口的进程（`--all-processes` 含无窗口进程）：`pid,name,title,memory_mb`。
- `batch --file <JSON路径> [--continue-on-error]`：按顺序执行 JSON 数组里的命令数组，返回 `count,results[]`；失败时返回 `ok:false,failed_index,results`。

## 错误码

| code | 含义与处理 |
| --- | --- |
| `OUT_OF_SCREEN` | 坐标超出 `info.virtual_screen`，重新确认屏幕与坐标换算。 |
| `FOREGROUND_MISMATCH` | 前台校验失败（焦点被抢）。重新 `info` / `window activate`，确认前台后重试。 |
| `ACTIVATE_FAILED` | 窗口无法切到前台（错误 JSON 附带 `window` 与 `foreground` 信息）。检查是否有模态框/更高权限窗口挡住。 |
| `AMBIGUOUS_ELEMENT` | UIA 选择器匹配多个元素，返回 `candidates[]`。用 `--nth` 或更精确的 name/aid/role。 |
| `AMBIGUOUS_APP` | `app launch --name` 匹配多个开始菜单项，返回 `candidates[]`，改用 `--path` 或精确名称。 |
| `TIMEOUT` | `wait` 超时；窗口/像素未达到预期，重新观察屏幕。 |

其他失败：`{"ok":false,"error":"...","type":"..."}`。参数错误会明确指出缺哪个参数；不要把失败当成功继续后续步骤。

## 典型工作流

### 1) 看清当前屏幕

```powershell
& $dc info
$shot = (& $dc screenshot) | ConvertFrom-Json
# 用 Read 工具查看 $shot.path 图片
$ocr = (& $dc ocr --image $shot.path --upscale 2) | ConvertFrom-Json
$ocr.lines | ForEach-Object { "$($_.compact) -> ($([int]$_.cx),$([int]$_.cy))" }
```

### 2) 通过 UIA 控件完成点击/填表（首选，不依赖坐标）

```powershell
& $dc uia tree --title "目标窗口标题" --interactive-only --max-elements 80
& $dc uia click --title "目标窗口标题" --name "登录"
& $dc uia set --title "目标窗口标题" --automation-id "username" --text "hello"
```

### 3) 坐标点击 / OCR 找字后点击（记得前台校验）

```powershell
& $dc window activate --title "目标窗口标题"
& $dc mouse click --x 640 --y 420 --fg-title "目标窗口标题"
```

### 4) 在输入框中替换文字

```powershell
& $dc window activate --title "目标窗口标题"
& $dc uia focus --title "目标窗口标题" --automation-id "inputBox"
& $dc key press ctrl+a --fg-title "目标窗口标题"
& $dc key type --text "新的内容" --fg-title "目标窗口标题"
# 若 ctrl+a 无效：
# & $dc key press ctrl+home --fg-title "目标窗口标题"
# & $dc key press ctrl+shift+end --fg-title "目标窗口标题"
# & $dc key type --text "新的内容" --fg-title "目标窗口标题"
& $dc uia text --title "目标窗口标题"
```

### 5) 打开应用并等待窗口

```powershell
& $dc app launch --name "记事本"
& $dc wait --window "记事本" --timeout 10000
& $dc window activate --title "记事本"
```

### 6) 复杂流程用 batch（推荐）

把步骤写入 UTF-8 JSON 文件 `steps.json`：

```json
[
  ["window", "activate", "--title", "目标窗口"],
  ["mouse", "click", "--x", "640", "--y", "420", "--fg-title", "目标窗口"],
  ["wait", "--ms", "300"],
  ["key", "type", "--text", "你好，世界", "--fg-title", "目标窗口"],
  ["screenshot", "--out", "C:\\temp\\result.png"]
]
```

```powershell
& $dc batch --file steps.json
```

## 执行边界

- 缺少必需文件或路径不存在时，告知用户并请其补充。不扫描 `~/Downloads`、`~/Desktop` 等目录，不跨设备查找。
- 缺少必需参数（如目标窗口、要输入的内容、文件路径）时先问用户，不按定位或历史信息猜测。
- 连接器或 MCP 未授权、缺凭据时，引导用户授权或配置。不改用本机命令行，不误报“工具未上线”。