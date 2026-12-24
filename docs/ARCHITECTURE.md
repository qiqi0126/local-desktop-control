# 架构设计 / Architecture

> [简体中文](#简体中文) · [English](#english)

---

## 简体中文

### 1. 设计目标

1. **真实桌面优先**：引擎必须运行在用户当前登录的 Windows 交互桌面上，直接使用 Win32 / UI Automation / GDI+ / SendInput 等系统原生能力，不依赖虚拟桌面、云电脑、远程会话或第三方服务。
2. **零外部依赖**：仅使用 Windows 自带的 PowerShell 5.1、.NET Framework 4.x（`csc.exe` 与 `System.Windows.Forms` / `System.Drawing` / `UIAutomationClient` / `System.Web.Extensions`）与 Windows Runtime OCR。
3. **单文件引擎**：全部核心逻辑集中在 `DesktopControl.cs` 一个文件中，使用 C# 5 语法，确保系统自带旧版 `csc.exe` 可直接编译为单个约 80 KB 的 exe。
4. **可预测、可验证**：每个命令输出单行 UTF-8 JSON；失败带 `error` 与 `code`；所有输入动作可附加前台窗口校验；不猜测歧义目标。
5. **低启动成本**：通过启动器 `dc.ps1` 按源码 SHA-256 哈希缓存已编译 exe；需要连续多步时使用 `batch` 在单进程内完成。
6. **安全克制**：只做用户明确要求的动作；不联网、不写注册表、不安装服务/驱动、不绕过权限边界。

### 2. 组件与职责

| 组件 | 路径 | 职责 |
| --- | --- | --- |
| 插件清单 | `plugin.json` | 插件名称（`local-desktop-control`）、描述、中英文展示名称与简介、图标路径、PC 平台可见性 |
| 图标 | `com.doubao/assets/icon.png` | 512×512 PNG 图标（≤500 KB）；`icon.b64` 为其无损 base64 文本源，CI 自动解码生成 `icon.png` |
| 运行时技能 | `skills/local-desktop-control/SKILL.md` | 告诉豆包 Agent：何时使用本技能、调用方式、观察-动作-验证规范、前台校验、输入法/全选注意事项、完整命令参考与执行边界 |
| 启动器 | `skills/local-desktop-control/scripts/dc.ps1` | 计算 `DesktopControl.cs` 的 SHA-256 前 12 位；在 `%LOCALAPPDATA%\DoubaoDesktopControl\dc-<hash>.exe` 不存在时调用系统 `csc.exe` 编译；设置 `DC_SCRIPT_DIR` 环境变量；透传参数与退出码 |
| 控制引擎 | `skills/local-desktop-control/scripts/DesktopControl.cs` | 全部桌面能力的单文件 C# 5 实现，编译后为标准控制台程序 `dc-<hash>.exe` |
| OCR 桥接 | `skills/local-desktop-control/scripts/ocr.ps1` | 在 Windows PowerShell 5.1（STA）中加载 `Windows.Media.Ocr` WinRT 类型，对引擎保存的 PNG 做 OCR，输出 UTF-8 JSON 文件；由引擎以子进程方式调用 |
| 图标生成脚本 | `tools/make-icon.ps1` | 用 `System.Drawing` 重新绘制 512×512 图标 |
| 仓库自检 | `tools/verify.ps1` | 校验 `plugin.json`、`SKILL.md`、脚本 UTF-8 BOM、图标尺寸、编译引擎并运行 `version` |
| CI 工作流 | `.github/workflows/ci.yml`、`build-icon.yml` | Windows 上运行自检；从 `icon.b64` 解码生成并提交 `icon.png` |

### 3. 启动与编译流程

```mermaid
flowchart TD
    A["Agent / 终端调用 dc.ps1"] --> B{"计算 DesktopControl.cs SHA-256 前 12 位"}
    B --> C{"缓存 exe 是否存在?"}
    C -- "是" --> E["设置 DC_SCRIPT_DIR"]
    C -- "否" --> D["csc.exe /optimize+ /target:exe /codepage:65001<br/>引用 System / System.Core / System.Drawing /<br/>System.Windows.Forms / System.Web.Extensions /<br/>UIAutomationClient / UIAutomationTypes / WindowsBase"]
    D --> D1["写入临时 exe → 原子 Move 为 dc-<hash>.exe<br/>清理本目录旧 dc-*.exe"]
    D1 --> E
    E --> F["& dc-<hash>.exe @args → 输出 JSON → 透传退出码"]
    D -- "编译失败" --> G["输出 JSON 错误并退出 1"]
```

- 编译参数含 `/codepage:65001`，确保 UTF-8 源码中的中文字符串被正确解析；含 `/preferreduilang:en-US` 使编译错误为英文 ASCII，避免在 GBK 控制台乱码。
- 缓存文件名带内容哈希：源码变更自动触发重新编译，不会执行旧逻辑；旧版本 exe 在编译成功后清理（被占用时静默跳过）。
- `dc.ps1` 在 Windows PowerShell 5.1 与 PowerShell 7 下均可直接运行；脚本本身以 UTF-8 **带 BOM** 保存，防止 5.1 按 ANSI 代码页误读中文。

### 4. 进程内初始化

`Main` 入口按顺序执行：

1. 以 `Console.OpenStandardOutput()` 直接写 UTF-8 字节，避免控制台代码页影响 JSON 输出。
2. 调用 `SetProcessDpiAwarenessContext(-4)`（PER_MONITOR_AWARE_V2），失败则回退 `SetProcessDPIAware()`，确保 `SystemInformation.VirtualScreen`、鼠标坐标、UIA 矩形与截图坐标全部处于同一**物理像素**坐标系（多显示器、不同缩放比例下依然对齐）。
3. 使用 `[STAThread]` 主线程：桌面剪贴板 API（`System.Windows.Forms.Clipboard`）与 UIAutomation 客户端在此线程模型下工作正常。

### 5. 输出与错误模型

- 自实现 `Json` 序列化器：支持 `Dictionary<string,object>`、`IDictionary`、`IEnumerable`、数值、布尔、`null`；字符串转义控制字符并保留 UTF-8 原文。
- 命令分发 `Execute(string[] raw)` 按首参数匹配命令；子命令（`mouse`/`key`/`window`/`clipboard`/`uia`/`app`/`process`）按第二参数分发。
- 参数解析 `CliArgs`：支持 `--name value`、`--name=value` 与布尔开关集合（`--instant`、`--interactive-only`、`--include-offscreen`、`--continue-on-error`、`--exact`、`--desktop`、`--keep-clipboard`、`--all` 等）。
- 异常模型：业务错误抛 `CliException(message, code)`，可附带 `Data["candidates"]`、`Data["window"]`、`Data["foreground"]`、`Data["last_color"]` 等结构化字段；`Main` 统一捕获并输出 `{"ok":false,"error","code"?,"type"?}`，退出码 1。

### 6. 截图子系统

- **屏幕截取**：`Graphics.CopyFromScreen` 从虚拟桌面坐标拷贝到 `Format24bppRgb` 位图（避免 alpha 通道导致 PNG 半透明异常）；区域自动与 `VirtualScreen` 求交。
- **窗口截取**：先用 `PrintWindow(hwnd, hdc, 2)`（`PW_RENDERFULLCONTENT`）把窗口内容绘制到位图，可获取被遮挡窗口与硬件加速窗口内容；通过 8×10 采样判断是否全黑（`LooksBlank`），若全黑或失败则回退到窗口矩形与虚拟屏幕的交集做 `CopyFromScreen`；最小化或屏幕外窗口返回明确错误。
- **缩放**：`HighQualityBicubic` + `ImageAttributes.WrapMode=TileFlipXY`（避免边缘半透明/黑边）；JPEG 编码通过 `EncoderParameters` 设置质量。
- **坐标映射**：返回 `region`（屏幕坐标）与 `scale`，调用方按 `screen = region.xy + image_xy / scale` 换算；未缩放时 `scale=1`。

### 7. 输入注入子系统

#### 7.1 鼠标

- 移动使用 `SetCursorPos` 在 10–90 步内按三次缓动函数（ease-in-out cubic）插值，并叠加 ±0.35px 的随机抖动；终点再精确 `SetCursorPos` 到目标像素，保证“类人轨迹 + 像素级落点”。
- 按键与滚轮通过 `SendInput`（`MOUSEINPUT`）发送，支持左/右/中键、`WHEEL`/`HWHEEL`（每格 120 单位，逐格发送并带 18–40ms 随机间隔）。
- 拖拽支持两点与多点路径：按路径总长度分配时长，每段内二次缓动；`try/finally` 保证异常时也释放鼠标按键与修饰键。
- 点击默认按下持续 35–75ms、多击间隔约 90ms；`--instant` 时降为 8ms / 最小间隔以追求速度。

#### 7.2 键盘

- 组合键 `SendCombo`：按 `+` 拆分，区分修饰键（`ctrl/alt/shift/win` 及其左右变体）与主键；修饰键先按下，主键依次按下/抬起，最后逆序释放修饰键。
- 虚拟键码来自静态 `VkMap`（字母、数字、F1–F24、编辑键、导航键、小键盘、媒体键、符号键位与别名）；扫描码通过 `MapVirtualKey` 获取；方向键、编辑键、媒体键等自动附加 `KEYEVENTF_EXTENDEDKEY`。
- 文本输入 `TypeUnicode`：逐字符发送 `INPUT_KEYBOARD` + `KEYEVENTF_UNICODE`（不经过输入法）；BMP 字符一次发送 down/up 两个事件；代理对（emoji）一次 `SendInput` 发送 4 个事件（高/低代理 down，高/低代理 up）；`\r\n`/`\n` 转为回车键，`\t` 转为 Tab。
- 粘贴模式 `--method paste`：可选保存旧文本剪贴板 → 写入新文本 → `Ctrl+V` → 等待 140ms → 恢复旧文本（`--keep-clipboard` 可关闭恢复）。
- 所有 `SendInput` 调用校验发送数量是否等于请求数量，否则输出 Win32 错误码。

#### 7.3 输入法与环境经验

- 中文输入法开启时，合成字母 VK 事件会进入输入法组合态，导致文本延迟或丢失；因此**文本输入必须走 Unicode 注入**。
- 部分 Win32/WinForms 控件（例如标准多行 `TextBox`）在 Unicode 注入后不再响应 `Ctrl+A`；`SKILL.md` 规定使用 `Ctrl+Home` 后 `Ctrl+Shift+End` 作为通用全选回退（实测在多种编辑控件中有效）。

### 8. 窗口管理子系统

- 枚举使用 `EnumWindows`，逐窗口读取 `IsWindowVisible`、`GetWindowLong(GWL_EXSTYLE)`（过滤 `WS_EX_TOOLWINDOW`）、`DwmGetWindowAttribute(DWMWA_CLOAKED)`（过滤 UWP 隐形窗口）、`GetWindowText`、`GetClassName`、`GetWindowRect`、`IsIconic/IsZoomed`、`GetWindowThreadProcessId` 与进程名。
- 激活采用多级回退：`ShowWindow(SW_RESTORE/SW_SHOW)` → `AttachThreadInput` 附加前台线程与目标线程 → `BringWindowToTop` + `SetForegroundWindow` + `SetActiveWindow` → `SwitchToThisWindow` → `TOPMOST/NOTOPMOST` `SetWindowPos` → 模拟左 Alt 键解锁前台限制。每级后等待并验证 `GetForegroundWindow()`；全部失败返回 `ACTIVATE_FAILED`。
- 移动/调整大小先还原最大/最小化状态，再 `MoveWindow`；关闭仅发送 `WM_CLOSE` 而不强杀进程，给应用保存与确认的机会。

### 9. UI Automation 子系统

- 根元素：`AutomationElement.FromHandle(hwnd)`；未指定窗口时取当前前台窗口；`--desktop` 时使用 `AutomationElement.RootElement`。
- 遍历：`TreeWalker.ControlViewWalker` 深度优先；先读 `IsOffscreen`（默认跳过离屏子树）；`GetSupportedPatterns()` 一次获取全部 Pattern（比逐 Pattern 探测快）；读取名称、AutomationId、Class、矩形、启用、焦点、键盘可聚焦性、Value、Toggle 与 ExpandCollapse 状态。
- 过滤：默认剔除“无名称、无值、非交互、非 Window/Document/Edit”的结构容器以减少噪声，但仍继续遍历其子节点；`--interactive-only` 仅保留交互角色/可聚焦/带可执行 Pattern 的元素；`--filter` 做全字段子串过滤。
- 限制与截断：`--max-depth`（默认 10）、`--max-elements`（默认 300）与访问上限 `max(2000, maxElements×15)`；截断时 `truncated=true` 并给出提示。
- 点击策略：`auto` 依次 `TryGetCurrentPattern`：Invoke → Toggle → SelectionItem.Select → ExpandCollapse（折叠展开/展开折叠）→ LegacyIAccessible（通过 `AutomationPattern.LookupById(10018)` 反射调用 `DoDefaultAction`）→ 鼠标点击元素中心（需前台校验）。显式 `--pattern` 时只使用指定 Pattern，不支持即报错。
- 元素选择与索引：`uia click/set/focus` 调用与 `uia tree` 相同的收集逻辑；`--index` 对应 tree 的 `i`（要求范围/过滤参数一致）；文本选择器匹配多个且未给 `--nth` 时返回 `AMBIGUOUS_ELEMENT` 与最多 8 个候选。
- 文本读取 `uia text`：`Document` + TextPattern 优先，否则任意 TextPattern 后代，最后焦点元素 ValuePattern；输出上限 30000 字符并标记 `truncated`。

### 10. OCR 子系统

1. 引擎把 `--image`（或现场整屏截图）按 `--region` 裁剪，并按 `--upscale` 用双三次插值放大，保存为临时 PNG。
2. 启动 `powershell.exe -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File ocr.ps1 -ImagePath ... -OutPath ...`（45 秒超时）。
3. `ocr.ps1` 加载 `Windows.Storage.StorageFile`、`BitmapDecoder`、`SoftwareBitmap`、`OcrEngine` 等 WinRT 类型，借助泛型 `AsTask` 反射等待异步操作，优先 `zh-Hans-CN`，失败回退 `TryCreateFromUserProfileLanguages()`。
4. 逐行读取 `OcrResult.Lines` 与 `Words`，计算包围盒与中心点，输出压缩 JSON。
5. 引擎把坐标除以 `upscale` 并加回 `region` 偏移，合并到最终结果；输出 `width/height` 为裁剪后原图尺寸，`upscale` 记录缩放因子。
6. 临时文件在 `finally` 中清理；仅保留默认截图目录中的输出文件。

### 11. 剪贴板与其他

- `System.Windows.Forms.Clipboard` 在 STA 线程工作；`WithClipboardRetry` 对 COM/External 异常最多重试 8 次（间隔 70ms）应对其他程序短暂占用剪贴板。
- 应用扫描：递归枚举 `CommonStartMenu\Programs` 与用户 `StartMenu\Programs` 的 `.lnk` / `.url` / `.appref-ms`，通过 `WScript.Shell` COM 反射读取 `TargetPath` 与 `Arguments`；`app launch` 通过 `Process.Start(UseShellExecute=true)` 启动并解析 PATH 中的可执行文件。
- 颜色/像素：`CopyFromScreen` 截取 1×1 位图取色；`wait --pixel` 按通道容差轮询。
- 批处理：`JavaScriptSerializer` 解析 JSON 数组，每步递归调用 `Execute`；一层嵌套保护（禁止 `batch` 内再 `batch`）；失败立即返回 `failed_index` 与已完成步骤结果。

### 12. 安全机制汇总

| 机制 | 实现 |
| --- | --- |
| 前台窗口校验 | `EnsureForeground` 在 `CmdMouse`、`CmdKey` 以及 UIA 鼠标回退前执行，检查 `--fg-hwnd` / `--fg-title` / `--fg-process`，不匹配抛 `FOREGROUND_MISMATCH` |
| 激活失败中止 | `window activate` 失败即抛 `ACTIVATE_FAILED`，附带 `window` 与 `foreground` 快照 |
| 坐标越界 | `ValidatePointInScreen` 校验虚拟屏幕范围，抛 `OUT_OF_SCREEN` |
| 歧义拒绝 | UIA 多匹配抛 `AMBIGUOUS_ELEMENT` + `candidates`；应用多匹配抛 `AMBIGUOUS_APP` + `candidates` |
| 输入完整性 | `SendInput` 校验返回数量；拖拽 `finally` 释放按键；点击 `finally` 释放修饰键 |
| 关闭语义 | `window close` 只发送 `WM_CLOSE`，不强制结束进程 |
| 本地与隐私 | 无网络、无遥测、无注册表；临时文件位于 `%TEMP%\DoubaoDesktopControl`，缓存位于 `%LOCALAPPDATA%\DoubaoDesktopControl` |

### 13. 设计权衡与后续方向

- **C# 5 单文件 vs 现代 SDK 项目**：选择前者以换取“系统开箱即用、零依赖、无需安装”；代价是需避免现代语法糖，文件较大。
- **每次调用新进程 vs 常驻守护进程**：无状态进程避免残留、崩溃恢复简单；通过 `batch` 弥补连续操作延迟。后续可考虑可选的命名管道常驻模式。
- **Windows OCR vs 外部 OCR**：系统 OCR 无依赖、离线、中文可用；准确性依赖字号与清晰度，因此提供 `--upscale` 并在文档中建议结合 UIA / 视觉模型。
- **UI Automation 控件优先**：跨窗口定位最稳；但 Chromium/Electron 等大型应用的 UIA 树可能懒加载或很深，因此提供深度、数量、过滤与交互模式限制。
- **前台校验默认关闭**：作为可选参数而不是强制，便于后台 UIA 操作；但 `SKILL.md` 要求所有坐标/键盘输入前必须显式激活并使用校验。

---

## English

### 1. Design Goals

1. **Real desktop first**: the engine must run inside the signed-in Windows interactive desktop and use native capabilities (Win32, UI Automation, GDI+, SendInput) directly — no virtual desktop, cloud PC, remote session or third-party service.
2. **Zero external dependencies**: only Windows PowerShell 5.1, .NET Framework 4.x (`csc.exe` plus `System.Windows.Forms`, `System.Drawing`, `UIAutomationClient`, `System.Web.Extensions`) and Windows Runtime OCR.
3. **Single-file engine**: all core logic lives in `DesktopControl.cs`, written in C# 5 syntax so the in-box legacy `csc.exe` compiles it into one ~80 KB executable.
4. **Predictable and verifiable**: every command emits one line of UTF-8 JSON; failures carry `error` and optional `code`; every input action can verify the foreground window; ambiguous targets are never guessed.
5. **Low startup cost**: launcher `dc.ps1` caches the compiled exe keyed by the source SHA-256; `batch` executes multi-step flows in a single process.
6. **Restrained and safe**: only performs user-requested actions; no network, no registry writes, no services/drivers, no bypassing permission boundaries.

### 2. Components and Responsibilities

| Component | Path | Responsibility |
| --- | --- | --- |
| Plugin manifest | `plugin.json` | Plugin name (`local-desktop-control`), description, bilingual display name/description, icon path, PC-only visibility |
| Icon | `com.doubao/assets/icon.png` | 512×512 PNG icon (≤500 KB); `icon.b64` is its lossless base64 text source, decoded by CI into `icon.png` |
| Runtime skill | `skills/local-desktop-control/SKILL.md` | Tells the Doubao agent when and how to use the engine, the observe→act→verify protocol, foreground guards, IME/select-all caveats, full command reference and execution boundaries |
| Launcher | `skills/local-desktop-control/scripts/dc.ps1` | Hashes `DesktopControl.cs` (first 12 hex of SHA-256); compiles with in-box `csc.exe` when `%LOCALAPPDATA%\DoubaoDesktopControl\dc-<hash>.exe` is missing; exports `DC_SCRIPT_DIR`; forwards args and exit code |
| Engine | `skills/local-desktop-control/scripts/DesktopControl.cs` | Single-file C# 5 implementation of all desktop capabilities; compiles to console executable `dc-<hash>.exe` |
| OCR bridge | `skills/local-desktop-control/scripts/ocr.ps1` | Loads `Windows.Media.Ocr` WinRT types in Windows PowerShell 5.1 (STA), OCRs the engine-provided PNG and writes a UTF-8 JSON file; invoked as a child process |
| Icon generator | `tools/make-icon.ps1` | Redraws the 512×512 icon with `System.Drawing` |
| Repo self-check | `tools/verify.ps1` | Validates `plugin.json`, `SKILL.md`, UTF-8 BOM on scripts, icon size, compiles the engine and runs `version` |
| CI workflows | `.github/workflows/ci.yml`, `build-icon.yml` | Runs the self-check on Windows; decodes and commits `icon.png` from `icon.b64` |

### 3. Bootstrap and Compilation Flow

```mermaid
flowchart TD
    A["Agent / terminal invokes dc.ps1"] --> B{"SHA-256(DesktopControl.cs), first 12 hex"}
    B --> C{"Cached exe exists?"}
    C -- "yes" --> E["Set DC_SCRIPT_DIR"]
    C -- "no" --> D["csc.exe /optimize+ /target:exe /codepage:65001<br/>references System / System.Core / System.Drawing /<br/>System.Windows.Forms / System.Web.Extensions /<br/>UIAutomationClient / UIAutomationTypes / WindowsBase"]
    D --> D1["Write temp exe → atomic move to dc-<hash>.exe<br/>clean old dc-*.exe in cache dir"]
    D1 --> E
    E --> F["& dc-<hash>.exe @args → JSON stdout → exit code"]
    D -- "compile error" --> G["Print JSON error and exit 1"]
```

- `/codepage:65001` ensures Chinese string literals in the UTF-8 source are read correctly; `/preferreduilang:en-US` keeps compiler diagnostics ASCII/English so they survive GBK consoles.
- Cache filenames embed a content hash: changing the source automatically triggers a rebuild and never runs stale logic; old exes are deleted after a successful build (silently skipped if locked).
- `dc.ps1` runs on Windows PowerShell 5.1 and PowerShell 7. Both `.ps1` scripts are stored as **UTF-8 with BOM** so 5.1 does not misparse Chinese text under ANSI code pages.

### 4. In-Process Initialization

1. `Main` writes UTF-8 bytes directly through `Console.OpenStandardOutput()` so the console code page cannot corrupt JSON output.
2. It calls `SetProcessDpiAwarenessContext(-4)` (PER_MONITOR_AWARE_V2), falling back to `SetProcessDPIAware()`. This keeps `SystemInformation.VirtualScreen`, cursor coordinates, UIA rectangles and screenshot coordinates in one **physical-pixel** coordinate space across multi-monitor and mixed-DPI setups.
3. The main thread is `[STAThread]`, required for `System.Windows.Forms.Clipboard` and well-tested for the UIAutomation client.

### 5. Output and Error Model

- Custom `Json` serializer supports `Dictionary<string,object>`, `IDictionary`, `IEnumerable`, numbers, booleans and `null`; it escapes control characters and preserves UTF-8 text.
- `Execute(string[] raw)` dispatches top-level commands; second tokens dispatch subcommands for `mouse`, `key`, `window`, `clipboard`, `uia`, `app` and `process`.
- `CliArgs` accepts `--name value`, `--name=value` and a fixed set of boolean flags (`--instant`, `--interactive-only`, `--include-offscreen`, `--continue-on-error`, `--exact`, `--desktop`, `--keep-clipboard`, `--all`, …).
- Errors: business failures throw `CliException(message, code)` optionally carrying structured `Data` entries (`candidates`, `window`, `foreground`, `last_color`). `Main` prints `{"ok":false,"error","code"?,"type"?}` and exits with code 1.

### 6. Screenshot Subsystem

- **Screen capture** uses `Graphics.CopyFromScreen` into a `Format24bppRgb` bitmap (avoids alpha-channel transparency artifacts in PNG); regions are intersected with the virtual screen.
- **Window capture** first calls `PrintWindow(hwnd, hdc, 2)` (`PW_RENDERFULLCONTENT`) so occluded and hardware-accelerated windows render correctly; an 8×10 grid sample (`LooksBlank`) detects all-black output and falls back to `CopyFromScreen` on the intersection of the window rect and the virtual screen. Minimized/off-screen windows return an explicit error.
- **Scaling** uses `HighQualityBicubic` with `ImageAttributes.WrapMode=TileFlipXY` to avoid edge artifacts; JPEG encoding uses `EncoderParameters` with a quality setting.
- **Mapping**: results include `region` (screen coordinates) and `scale`; callers compute `screen = region.xy + image_xy / scale` (`scale=1` when unscaled).

### 7. Input Injection Subsystem

#### 7.1 Mouse

- Movement interpolates `SetCursorPos` over 10–90 steps with an ease-in-out cubic curve plus ±0.35 px jitter, then snaps exactly to the target pixel — human-like trajectory with pixel-accurate landing.
- Buttons and wheel use `SendInput` (`MOUSEINPUT`): left/right/middle, `WHEEL`/`HWHEEL` in 120-unit notches sent one at a time with 18–40 ms jittered gaps.
- Drags support two-point and multi-point paths: duration is distributed by path length and each segment uses quadratic easing. `try/finally` guarantees button and modifier release even on exceptions.
- Clicks hold for 35–75 ms by default and multi-click with ~90 ms gaps; `--instant` reduces holds to 8 ms and uses the minimum interval.

#### 7.2 Keyboard

- `SendCombo` splits on `+`, classifies modifiers (`ctrl/alt/shift/win` and left/right variants) versus main keys, presses modifiers first, taps main keys in order, then releases modifiers in reverse.
- Virtual-key codes come from a static `VkMap` (letters, digits, F1–F24, editing, navigation, numpad, media, symbols and aliases); scan codes come from `MapVirtualKey`; arrows, editing and media keys get `KEYEVENTF_EXTENDEDKEY` automatically.
- `TypeUnicode` sends per-character `INPUT_KEYBOARD` + `KEYEVENTF_UNICODE` (bypasses IMEs). BMP characters send down/up in one call; surrogate pairs (emoji) send four events (high/low down, high/low up) in one `SendInput`. `\r\n`/`\n` become Enter, `\t` becomes Tab.
- Paste mode (`--method paste`) optionally saves the old text clipboard, writes the new text, sends `Ctrl+V`, waits 140 ms, then restores the old text (`--keep-clipboard` disables restoration).
- Every `SendInput` call checks that the number of events sent equals the number requested, otherwise reports the Win32 error code.

#### 7.3 IME and Environment Findings

- With a Chinese IME active, synthesized letter VK events enter IME composition and may be delayed or lost; therefore **text must go through Unicode injection**.
- Some Win32/WinForms controls (e.g., the standard multiline `TextBox`) stop honoring `Ctrl+A` after Unicode injection; `SKILL.md` prescribes `Ctrl+Home` then `Ctrl+Shift+End` as the portable select-all fallback (verified across editor controls).

### 8. Window Management Subsystem

- Enumeration uses `EnumWindows` and reads `IsWindowVisible`, `GetWindowLong(GWL_EXSTYLE)` (skips `WS_EX_TOOLWINDOW`), `DwmGetWindowAttribute(DWMWA_CLOAKED)` (skips cloaked UWP windows), `GetWindowText`, `GetClassName`, `GetWindowRect`, `IsIconic`/`IsZoomed`, `GetWindowThreadProcessId` and the process name.
- Activation uses layered fallbacks: `ShowWindow(SW_RESTORE/SW_SHOW)` → `AttachThreadInput` to foreground and target threads → `BringWindowToTop` + `SetForegroundWindow` + `SetActiveWindow` → `SwitchToThisWindow` → `TOPMOST/NOTOPMOST` via `SetWindowPos` → a synthetic left-Alt tap to release the foreground lock. Each layer sleeps and verifies `GetForegroundWindow()`; exhausting all returns `ACTIVATE_FAILED`.
- Move/resize restores maximized/minimized state first, then calls `MoveWindow`. Close only posts `WM_CLOSE` (never force-kills) so apps can save or prompt.

### 9. UI Automation Subsystem

- Root: `AutomationElement.FromHandle(hwnd)`; defaults to the foreground window when no window is given; `--desktop` uses `AutomationElement.RootElement`.
- Traversal: depth-first with `TreeWalker.ControlViewWalker`; checks `IsOffscreen` (skips off-screen subtrees unless `--include-offscreen`); `GetSupportedPatterns()` gathers all patterns in one call (faster than probing each); reads name, AutomationId, class, rectangle, enabled, focused, focusable, Value, Toggle state and ExpandCollapse state.
- Filtering: structural containers (no name, no value, non-interactive, not Window/Document/Edit) are omitted from output while traversal still descends into them; `--interactive-only` keeps interactive roles / focusable / actionable-pattern elements; `--filter` searches all fields.
- Limits: `--max-depth` (default 10), `--max-elements` (default 300) and a visit cap of `max(2000, maxElements×15)`; when exceeded `truncated=true` with a hint.
- Click strategy: `auto` tries `TryGetCurrentPattern` in order Invoke → Toggle → SelectionItem.Select → ExpandCollapse (expand when collapsed, collapse when expanded) → LegacyIAccessible (resolved via `AutomationPattern.LookupById(10018)` and reflection to `DoDefaultAction`) → mouse click at element center (foreground guard required). An explicit `--pattern` only uses that pattern and fails if unsupported.
- Selection and indices: `uia click/set/focus` use the exact same collection logic as `uia tree`; `--index` refers to the tree `i` (same scope/filter options required). Text selectors matching multiple elements without `--nth` fail with `AMBIGUOUS_ELEMENT` and up to 8 candidates.
- Text reading (`uia text`): `Document` + TextPattern first, then any descendant with TextPattern, then the focused element's ValuePattern; capped at 30,000 characters with `truncated`.

### 10. OCR Subsystem

1. The engine crops `--image` (or a fresh full-screen capture) by `--region`, upscales by `--upscale` with bicubic interpolation and saves a temporary PNG.
2. It spawns `powershell.exe -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File ocr.ps1 -ImagePath ... -OutPath ...` with a 45 s timeout.
3. `ocr.ps1` loads WinRT types (`StorageFile`, `BitmapDecoder`, `SoftwareBitmap`, `OcrEngine`), awaits async operations through generic `AsTask` reflection, tries `zh-Hans-CN` first and falls back to `TryCreateFromUserProfileLanguages()`.
4. It reads every `OcrResult.Lines`/`Words` entry, computes bounding boxes and centers, and writes compact JSON.
5. The engine divides coordinates by `upscale`, adds the `region` offset, and returns final results; `width`/`height` are the cropped original dimensions and `upscale` records the factor.
6. Temporary files are cleaned in `finally`; only requested screenshot outputs persist.

### 11. Clipboard and Others

- `System.Windows.Forms.Clipboard` runs on the STA thread; `WithClipboardRetry` retries up to 8 times (70 ms apart) on COM/External exceptions caused by clipboard contention.
- App scanning recursively enumerates `.lnk` / `.url` / `.appref-ms` in `CommonStartMenu\Programs` and the user's `StartMenu\Programs`, resolving `.lnk` `TargetPath` and `Arguments` through `WScript.Shell` COM reflection. `app launch` starts processes with `Process.Start(UseShellExecute=true)` and resolves executables on `PATH`.
- Pixel/color: a 1×1 `CopyFromScreen` bitmap reads the pixel; `wait --pixel` polls with per-channel tolerance.
- Batch: `JavaScriptSerializer` parses the JSON array and recursively invokes `Execute` per step; nested `batch` is rejected; failures stop early with `failed_index` and results collected so far.

### 12. Safety Mechanisms

| Mechanism | Implementation |
| --- | --- |
| Foreground guard | `EnsureForeground` runs in `CmdMouse`, `CmdKey` and the UIA mouse fallback; checks `--fg-hwnd` / `--fg-title` / `--fg-process`; raises `FOREGROUND_MISMATCH` |
| Abort on failed activation | `window activate` raises `ACTIVATE_FAILED` with `window` and `foreground` snapshots |
| Bounds check | `ValidatePointInScreen` enforces the virtual screen and raises `OUT_OF_SCREEN` |
| Refuse ambiguity | Multiple UIA matches raise `AMBIGUOUS_ELEMENT` with `candidates`; multiple app matches raise `AMBIGUOUS_APP` with `candidates` |
| Input integrity | `SendInput` validates return counts; drag releases buttons in `finally`; click releases modifiers in `finally` |
| Close semantics | `window close` only posts `WM_CLOSE`, never kills processes |
| Local & private | No network, no telemetry, no registry; temp files under `%TEMP%\DoubaoDesktopControl`, cache under `%LOCALAPPDATA%\DoubaoDesktopControl` |

### 13. Trade-offs and Future Work

- **C# 5 single file vs modern SDK project**: chosen for zero-install, in-box compilation; the cost is avoiding modern syntax and a larger single file.
- **Per-invocation process vs daemon**: stateless processes avoid leftovers and simplify crash recovery; `batch` compensates for multi-step latency. An optional named-pipe daemon could be added later.
- **Windows OCR vs external OCR**: in-box OCR is offline with zero dependencies and good Chinese support; accuracy depends on font size, hence `--upscale` and guidance to combine with UIA / vision when needed.
- **UIA-first**: most reliable across windows, but large Chromium/Electron apps may expose lazy or deep trees — mitigated by depth, element-count, filter and interactive-only options.
- **Foreground guards opt-in**: kept optional for background UIA automation, while `SKILL.md` requires explicit activation and guards before coordinate or keyboard input.