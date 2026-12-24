# 实战示例 / Usage Examples

> [简体中文](#简体中文) · [English](#english)

---

## 简体中文

以下示例均假设已设置：

```powershell
$dc = "<仓库路径>\skills\local-desktop-control\scripts\dc.ps1"
```

### 示例 1：查看屏幕并保存截图

```powershell
$info = (& $dc info) | ConvertFrom-Json
"屏幕: $($info.virtual_screen -join ',')  光标: $($info.cursor.x),$($info.cursor.y)"
"前台窗口: $($info.foreground.title) [$($info.foreground.process)]"

$shot = (& $dc screenshot) | ConvertFrom-Json
"截图已保存: $($shot.path)  尺寸: $($shot.image_width)x$($shot.image_height)"
```

### 示例 2：OCR 找字并点击

```powershell
$shot = (& $dc screenshot) | ConvertFrom-Json
$ocr  = (& $dc ocr --image $shot.path --upscale 2) | ConvertFrom-Json

# 精确匹配某个词（优先 words 以拿到更小粒度坐标）
$word = $null
foreach ($line in $ocr.lines) {
    foreach ($w in $line.words) {
        if ($w.text -eq '登录') { $word = $w; break }
    }
    if ($word) { break }
}
if (-not $word) { throw "屏幕上没有找到“登录”" }

# 点击前激活并校验前台
$fg = (& $dc info) | ConvertFrom-Json
& $dc window activate --hwnd $fg.foreground.hwnd
& $dc mouse click --x ([int]$word.cx) --y ([int]$word.cy) --fg-hwnd $fg.foreground.hwnd
```

> 若截图带缩放，坐标换算公式：`屏幕x = region[0] + 图片x / scale`。使用 `--upscale` 的 OCR 坐标已换算回原图，无需再处理。

### 示例 3：通过 UIA 控件点击（推荐，不依赖坐标）

```powershell
# 1) 列出可交互控件
$tree = (& $dc uia tree --title "目标窗口标题" --interactive-only --max-elements 80) | ConvertFrom-Json
$tree.elements | ForEach-Object { "#$($_.i) [$($_.role)] $($_.name) aid=$($_.aid)" }

# 2) 按名称点击（唯一匹配）
& $dc uia click --title "目标窗口标题" --name "确定"

# 3) 按 automation-id 点击
& $dc uia click --title "目标窗口标题" --automation-id "submitButton"

# 4) 名称匹配多个时：查看候选并用 --nth 指定
$r = (& $dc uia click --title "目标窗口标题" --name "删除") | ConvertFrom-Json
if (-not $r.ok -and $r.code -eq 'AMBIGUOUS_ELEMENT') {
    $r.candidates | ForEach-Object { "#$($_.i) $($_.name) [$($_.role)] @ $($_.rect -join ',')" }
    # & $dc uia click --title "目标窗口标题" --name "删除" --nth 1
}
```

### 示例 4：UIA 直接设值填写表单

```powershell
$r = (& $dc uia set --title "用户信息" --automation-id "username" --text "qiqi") | ConvertFrom-Json
if (-not $r.matched) { "实际值: $($r.value)" }
& $dc uia set --title "用户信息" --automation-id "email" --text "hello@example.com"
```

若控件不支持 `ValuePattern`，返回的错误会提示改用“聚焦 + 全选 + 输入”：

```powershell
& $dc uia click --title "用户信息" --automation-id "remark"
& $dc key press ctrl+a --fg-title "用户信息"
& $dc key type --text "备注内容" --fg-title "用户信息"
```

### 示例 5：全选并替换输入框内容（含 Ctrl+A 失效回退）

```powershell
& $dc window activate --title "目标窗口标题"
& $dc uia focus --title "目标窗口标题" --automation-id "inputBox"

# 首选
& $dc key press ctrl+a --fg-title "目标窗口标题"

# 如果目标控件忽略 Ctrl+A（部分 Win32/WinForms 控件在 Unicode 注入后如此）：
# & $dc key press ctrl+home --fg-title "目标窗口标题"
# & $dc key press ctrl+shift+end --fg-title "目标窗口标题"

& $dc key type --text "新的完整内容" --fg-title "目标窗口标题"

# 验证
$t = (& $dc uia text --title "目标窗口标题") | ConvertFrom-Json
$t.text
```

### 示例 6：复杂文本与长文本输入

```powershell
# 含引号、换行、Tab 的文本：先写 UTF-8 文件
$text = @"
第一行：他说“你好” & "hello"
第二行	Tab 分隔
第三行：emoji 😀 ✓
"@
[IO.File]::WriteAllText("C:\temp\complex.txt", $text, [Text.UTF8Encoding]::new($false))

& $dc key type --text-file "C:\temp\complex.txt" --fg-title "记事本"

# 超长文本：粘贴模式更快，并自动恢复原剪贴板文本
& $dc key type --method paste --text-file "C:\temp\long.txt" --fg-title "记事本"
```

### 示例 7：打开应用并等待窗口

```powershell
& $dc app list --filter 记事本           # 查询开始菜单应用
& $dc app launch --name notepad           # 名称 → 开始菜单或 PATH
& $dc app launch --path "C:\Windows\System32\mspaint.exe"
& $dc app launch --shell "ms-settings:network"

$w = (& $dc wait --window "记事本" --timeout 10000) | ConvertFrom-Json
& $dc window activate --hwnd $w.window.hwnd
```

### 示例 8：窗口布局（并排两个窗口）

```powershell
$info   = (& $dc info) | ConvertFrom-Json
$wa     = $info.monitors[0].working_area   # [x,y,w,h]
$x = $wa[0]; $y = $wa[1]; $w = $wa[2]; $h = $wa[3]
$half = [int]($w / 2)

& $dc window move --title "文档A" --x $x --y $y --width $half --height $h
& $dc window move --title "文档B" --x ($x + $half) --y $y --width ($w - $half) --height $h
```

### 示例 9：画布签名/自由绘制（多点拖拽）

```powershell
& $dc window activate --title "画图"
# 画一条平滑曲线：多点路径，总时长 800ms
& $dc mouse drag --points "400,300;450,280;510,300;560,340;620,330" --duration 800 --fg-title "画图"
```

### 示例 10：滚动与等待加载完成

```powershell
# 鼠标滚轮向下 5 格
& $dc mouse scroll --x 900 --y 500 --direction down --clicks 5

# 等待某个像素变成绿色（例如“已连接”指示灯），最多 8 秒
& $dc wait --pixel "1880,42" --color "22C55E" --tolerance 20 --timeout 8000
```

### 示例 11：读取控件文本

```powershell
$t = (& $dc uia text --title "记事本") | ConvertFrom-Json
"via=$($t.via) length=$($t.length)"
$t.text
```

### 示例 12：剪贴板图片往返

```powershell
$shot = (& $dc screenshot --out "C:\temp\before.png") | ConvertFrom-Json
& $dc clipboard set --image $shot.path
& $dc clipboard get --format image --out "C:\temp\from_clipboard.png"
& $dc clipboard get --format text
& $dc clipboard clear
```

### 示例 13：批处理完成整段流程（推荐）

`steps.json`（UTF-8）：

```json
[
  ["window", "activate", "--title", "记事本"],
  ["uia", "focus", "--title", "记事本", "--automation-id", "inputBox"],
  ["key", "press", "ctrl+home", "--fg-title", "记事本"],
  ["key", "press", "ctrl+shift+end", "--fg-title", "记事本"],
  ["key", "type", "--text", "第一行", "--fg-title", "记事本"],
  ["key", "press", "enter", "--fg-title", "记事本"],
  ["key", "type", "--text", "第二行", "--fg-title", "记事本"],
  ["screenshot", "--window", "记事本", "--out", "C:\\temp\\result.png"]
]
```

```powershell
$r = (& $dc batch --file "C:\temp\steps.json") | ConvertFrom-Json
if (-not $r.ok) { "第 $($r.failed_index) 步失败: $($r.error)" }
```

### 示例 14：PowerShell 中根据错误码分支处理

```powershell
function Invoke-Dc {
    param([Parameter(ValueFromRemainingArguments = $true)]$CliArgs)
    $raw = & $dc @CliArgs
    $obj = $raw | ConvertFrom-Json
    if (-not $obj.ok) {
        switch ($obj.code) {
            'FOREGROUND_MISMATCH' { Write-Warning "焦点被抢，请重新激活窗口" }
            'ACTIVATE_FAILED'     { Write-Warning "无法激活窗口: $($obj.error)" }
            'OUT_OF_SCREEN'       { Write-Warning "坐标越界" }
            'AMBIGUOUS_ELEMENT'   { Write-Warning "匹配多个元素，共 $($obj.candidates.Count) 个候选" }
            default               { Write-Warning "失败: $($obj.error)" }
        }
    }
    return $obj
}

$r = Invoke-Dc mouse click --x 640 --y 420 --fg-title "记事本"
if ($r.ok) { "点击成功" }
```

### 示例 15：任务完成后恢复现场

```powershell
# 记录初始前台窗口与光标
$orig = (& $dc info) | ConvertFrom-Json
$origHwnd = $orig.foreground.hwnd
$origX = $orig.cursor.x; $origY = $orig.cursor.y

# ... 执行任务 ...

# 关闭任务中打开的窗口（仅限自己打开的窗口）
& $dc window close --title "无标题 - 记事本"

# 还原光标与前台窗口
& $dc mouse move --x $origX --y $origY --instant
& $dc window activate --hwnd $origHwnd
```

---

## English

All examples assume:

```powershell
$dc = "<repo>\skills\local-desktop-control\scripts\dc.ps1"
```

### Example 1 — Inspect the desktop and save a screenshot

```powershell
$info = (& $dc info) | ConvertFrom-Json
"Screen: $($info.virtual_screen -join ',')  Cursor: $($info.cursor.x),$($info.cursor.y)"
"Foreground: $($info.foreground.title) [$($info.foreground.process)]"

$shot = (& $dc screenshot) | ConvertFrom-Json
"Screenshot saved: $($shot.path)  Size: $($shot.image_width)x$($shot.image_height)"
```

### Example 2 — OCR a label and click it

```powershell
$shot = (& $dc screenshot) | ConvertFrom-Json
$ocr  = (& $dc ocr --image $shot.path --upscale 2) | ConvertFrom-Json

# Prefer word-level boxes for the tightest coordinates
$word = $null
foreach ($line in $ocr.lines) {
    foreach ($w in $line.words) {
        if ($w.text -eq 'Sign in') { $word = $w; break }
    }
    if ($word) { break }
}
if (-not $word) { throw "Text 'Sign in' was not found on screen" }

# Activate and verify the foreground window before clicking
$fg = (& $dc info) | ConvertFrom-Json
& $dc window activate --hwnd $fg.foreground.hwnd
& $dc mouse click --x ([int]$word.cx) --y ([int]$word.cy) --fg-hwnd $fg.foreground.hwnd
```

> If the screenshot is scaled, map with `screen_x = region[0] + image_x / scale`. OCR coordinates with `--upscale` are already mapped back to the original image.

### Example 3 — Click a UIA control (preferred; coordinate-free)

```powershell
# 1) List interactive controls
$tree = (& $dc uia tree --title "Target window title" --interactive-only --max-elements 80) | ConvertFrom-Json
$tree.elements | ForEach-Object { "#$($_.i) [$($_.role)] $($_.name) aid=$($_.aid)" }

# 2) Click by unique name
& $dc uia click --title "Target window title" --name "OK"

# 3) Click by automation-id
& $dc uia click --title "Target window title" --automation-id "submitButton"

# 4) Multiple name matches: inspect candidates and pick with --nth
$r = (& $dc uia click --title "Target window title" --name "Delete") | ConvertFrom-Json
if (-not $r.ok -and $r.code -eq 'AMBIGUOUS_ELEMENT') {
    $r.candidates | ForEach-Object { "#$($_.i) $($_.name) [$($_.role)] @ $($_.rect -join ',')" }
    # & $dc uia click --title "Target window title" --name "Delete" --nth 1
}
```

### Example 4 — Fill a form with UIA `set`

```powershell
$r = (& $dc uia set --title "User Info" --automation-id "username" --text "qiqi") | ConvertFrom-Json
if (-not $r.matched) { "Actual value: $($r.value)" }
& $dc uia set --title "User Info" --automation-id "email" --text "hello@example.com"
```

If the control lacks `ValuePattern`, the error suggests focus + select-all + type:

```powershell
& $dc uia click --title "User Info" --automation-id "remark"
& $dc key press ctrl+a --fg-title "User Info"
& $dc key type --text "Note text" --fg-title "User Info"
```

### Example 5 — Replace an input's text (including the Ctrl+A fallback)

```powershell
& $dc window activate --title "Target window title"
& $dc uia focus --title "Target window title" --automation-id "inputBox"

# Preferred
& $dc key press ctrl+a --fg-title "Target window title"

# If the control ignores Ctrl+A (some Win32/WinForms controls do after Unicode injection):
# & $dc key press ctrl+home --fg-title "Target window title"
# & $dc key press ctrl+shift+end --fg-title "Target window title"

& $dc key type --text "New complete content" --fg-title "Target window title"

# Verify
$t = (& $dc uia text --title "Target window title") | ConvertFrom-Json
$t.text
```

### Example 6 — Complex and long text input

```powershell
# Quotes, newlines and tabs: write a UTF-8 file first
$text = @"
Line 1: He said "hello" & 'hi'
Line 2	Tab separated
Line 3: emoji 😀 ✓
"@
[IO.File]::WriteAllText("C:\temp\complex.txt", $text, [Text.UTF8Encoding]::new($false))

& $dc key type --text-file "C:\temp\complex.txt" --fg-title "Notepad"

# Very long text: paste mode is faster and restores the previous text clipboard
& $dc key type --method paste --text-file "C:\temp\long.txt" --fg-title "Notepad"
```

### Example 7 — Open an app and wait for its window

```powershell
& $dc app list --filter notepad
& $dc app launch --name notepad           # Start Menu first, then PATH
& $dc app launch --path "C:\Windows\System32\mspaint.exe"
& $dc app launch --shell "ms-settings:network"

$w = (& $dc wait --window "Notepad" --timeout 10000) | ConvertFrom-Json
& $dc window activate --hwnd $w.window.hwnd
```

### Example 8 — Tile two windows side by side

```powershell
$info = (& $dc info) | ConvertFrom-Json
$wa   = $info.monitors[0].working_area   # [x,y,w,h]
$x = $wa[0]; $y = $wa[1]; $w = $wa[2]; $h = $wa[3]
$half = [int]($w / 2)

& $dc window move --title "Document A" --x $x --y $y --width $half --height $h
& $dc window move --title "Document B" --x ($x + $half) --y $y --width ($w - $half) --height $h
```

### Example 9 — Draw a signature / freehand stroke (multi-point drag)

```powershell
& $dc window activate --title "Paint"
# A smooth curve over 800 ms
& $dc mouse drag --points "400,300;450,280;510,300;560,340;620,330" --duration 800 --fg-title "Paint"
```

### Example 10 — Scroll and wait for a condition

```powershell
# Scroll down 5 notches
& $dc mouse scroll --x 900 --y 500 --direction down --clicks 5

# Wait up to 8 s for a status pixel to turn green
& $dc wait --pixel "1880,42" --color "22C55E" --tolerance 20 --timeout 8000
```

### Example 11 — Read text from a control

```powershell
$t = (& $dc uia text --title "Notepad") | ConvertFrom-Json
"via=$($t.via) length=$($t.length)"
$t.text
```

### Example 12 — Clipboard image round-trip

```powershell
$shot = (& $dc screenshot --out "C:\temp\before.png") | ConvertFrom-Json
& $dc clipboard set --image $shot.path
& $dc clipboard get --format image --out "C:\temp\from_clipboard.png"
& $dc clipboard get --format text
& $dc clipboard clear
```

### Example 13 — Batch a whole workflow (recommended)

`steps.json` (UTF-8):

```json
[
  ["window", "activate", "--title", "Notepad"],
  ["uia", "focus", "--title", "Notepad", "--automation-id", "inputBox"],
  ["key", "press", "ctrl+home", "--fg-title", "Notepad"],
  ["key", "press", "ctrl+shift+end", "--fg-title", "Notepad"],
  ["key", "type", "--text", "First line", "--fg-title", "Notepad"],
  ["key", "press", "enter", "--fg-title", "Notepad"],
  ["key", "type", "--text", "Second line", "--fg-title", "Notepad"],
  ["screenshot", "--window", "Notepad", "--out", "C:\\temp\\result.png"]
]
```

```powershell
$r = (& $dc batch --file "C:\temp\steps.json") | ConvertFrom-Json
if (-not $r.ok) { "Step $($r.failed_index) failed: $($r.error)" }
```

### Example 14 — Branch on error codes in PowerShell

```powershell
function Invoke-Dc {
    param([Parameter(ValueFromRemainingArguments = $true)]$CliArgs)
    $raw = & $dc @CliArgs
    $obj = $raw | ConvertFrom-Json
    if (-not $obj.ok) {
        switch ($obj.code) {
            'FOREGROUND_MISMATCH' { Write-Warning "Focus was stolen; re-activate the window" }
            'ACTIVATE_FAILED'     { Write-Warning "Cannot activate window: $($obj.error)" }
            'OUT_OF_SCREEN'       { Write-Warning "Coordinates out of screen" }
            'AMBIGUOUS_ELEMENT'   { Write-Warning "Multiple matches: $($obj.candidates.Count) candidates" }
            default               { Write-Warning "Failed: $($obj.error)" }
        }
    }
    return $obj
}

$r = Invoke-Dc mouse click --x 640 --y 420 --fg-title "Notepad"
if ($r.ok) { "Click succeeded" }
```

### Example 15 — Restore the workspace after the task

```powershell
# Remember the original foreground window and cursor
$orig = (& $dc info) | ConvertFrom-Json
$origHwnd = $orig.foreground.hwnd
$origX = $orig.cursor.x; $origY = $orig.cursor.y

# ... perform the task ...

# Close only windows opened by the task
& $dc window close --title "Untitled - Notepad"

# Restore cursor and foreground window
& $dc mouse move --x $origX --y $origY --instant
& $dc window activate --hwnd $origHwnd
```