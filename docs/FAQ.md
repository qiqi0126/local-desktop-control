# 常见问题与排障 / FAQ & Troubleshooting

> [简体中文](#简体中文) · [English](#english)

---

## 简体中文

### 基础概念

**Q1：这个插件和“虚拟桌面 / 云电脑 / PIP”有什么区别？**
本地桌面直控直接运行在你当前登录的 Windows 交互桌面上（`WTSGetActiveConsoleSessionId` 对应的真实屏幕），操作的是你此刻看到的窗口、任务栏、输入法和剪贴板。它不创建虚拟桌面，也不连接到云主机；没有 `switchDesktop('main')` 之类的切换步骤。

**Q2：需要安装 Python、Node.js 或额外运行库吗？**
不需要。只依赖 Windows 10/11 自带的 Windows PowerShell 5.1、.NET Framework 4.x（`csc.exe`）和系统 OCR。

**Q3：支持哪些 Windows 版本？**
Windows 10 与 Windows 11（推荐 x64）。Windows 7/8 未测试；macOS / Linux 不支持。

**Q4：插件会联网或上传我的屏幕吗？**
不会。引擎不发起任何网络请求，没有遥测，也不写注册表。截图与 OCR 临时文件只写入本机 `%TEMP%\DoubaoDesktopControl`，编译缓存位于 `%LOCALAPPDATA%\DoubaoDesktopControl`。只有当你把截图路径交给豆包对话时，豆包才会按对话模型的方式处理该图片。

### 安装与调用

**Q5：在豆包里看不到“本地桌面直控”怎么办？**
1. 确认已登录保存该插件的豆包账号；
2. 在输入框下方点击「技能·插件」/「插件」，或输入 `@` 查找；
3. 仍不可见时重新打开豆包工作窗口，或打开插件管理页确认插件已启用；
4. 新保存的插件不会热加载到已经打开的旧会话。

**Q6：`dc.ps1` 报“缺少 DesktopControl.cs”或“未找到 csc.exe”？**
- 确认插件文件完整（`skills/local-desktop-control/scripts/` 下应同时存在 `dc.ps1`、`DesktopControl.cs`、`ocr.ps1`）。若缺失，请在插件管理页重新启用/更新插件。
- `csc.exe` 位于 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`（32 位系统在 `Framework` 下）。若系统精简掉了 .NET Framework 4.x，需要先在“启用或关闭 Windows 功能”中启用 `.NET Framework 4.8`。

**Q7：第一次运行很慢，之后会快吗？**
第一次会把 `DesktopControl.cs` 编译为 `dc-<hash>.exe` 并缓存（约 1 秒）。之后每次仍会有约 0.7–1 秒的 PowerShell 启动开销；连续步骤请使用 `batch --file` 合并为一次调用。

**Q8：为什么我传入带双引号的文本会被截断？**
通过 `powershell.exe -File` 传参时，参数里的内嵌双引号会被 PowerShell 剥离。含引号、换行或复杂符号的文本请先写入 UTF-8 文件，再使用 `--text-file <file>`；`batch` 一律用 `--file <json>`。

### 输入与输入法

**Q9：开启中文输入法后，`key press a` 没反应或延迟出现？**
中文输入法会截获合成的字母虚拟键事件并进入候选组合态。**输入文字请始终使用 `key type`**（Unicode 注入，直接产生字符，绕过输入法）。`key press` 仅用于快捷键（Ctrl+C、Win+R 等）。

**Q10：为什么 `ctrl+a` 在有些输入框里不生效？**
实测部分 Win32/WinForms 控件（例如标准多行 `TextBox`）在注入 Unicode 文本后会忽略 `Ctrl+A`。通用回退是：
```powershell
& $dc key press ctrl+home --fg-title "窗口标题"
& $dc key press ctrl+shift+end --fg-title "窗口标题"
& $dc key type --text "新内容" --fg-title "窗口标题"
```
对于支持 `ValuePattern` 的输入框，直接 `uia set` 更可靠。

**Q11：特殊字符（引号、换行、Tab、emoji）怎么输入？**
写入 UTF-8 文件后 `key type --text-file <file>`。文本模式会把 `\n` 转为回车、`\t` 转为 Tab；emoji（代理对）会以 Unicode 事件正确发送。注意：如果目标文本框的 `AcceptsTab` 为 false，Tab 会被用于切换焦点，这是目标控件自身行为。

**Q12：长文本输入太慢怎么办？**
使用 `--method paste`（写入剪贴板 + `Ctrl+V`，默认自动恢复原剪贴板文本），或 `clipboard set --text-file <file>` 后 `key press ctrl+v`。

**Q13：按住 Shift 再按字母没有大写？**
优先用 `key type --text "ABC"` 直接输入大写。如果确实需要物理按键效果，使用 `key down shift` → `key press a` → `key up shift`。请注意中文输入法可能响应单独的 Shift 键切换中英文模式。

**Q14：为什么键盘输入跑到了别的窗口？**
Windows 前台焦点可能被用户操作、弹窗或其他程序抢走。请：
- 在输入前执行 `window activate --title "..."`；
- 给每条 `mouse` / `key` 命令加 `--fg-title "..."` 或 `--fg-hwnd`；
- 把激活与输入放进同一个 `batch --file`，缩短时间窗口；
- 收到 `FOREGROUND_MISMATCH` 或 `ACTIVATE_FAILED` 时停止流程并重新观察。

### 截图 / 坐标 / OCR

**Q15：多显示器或 DPI 缩放后坐标不对？**
引擎在启动时设置为 PER_MONITOR_AWARE_V2，所有坐标都是**物理像素**。请以 `info.virtual_screen` 与 `info.monitors[].bounds` 为准（左侧/上方显示器会出现负坐标）。截图使用 `--scale` / `--max-width` 时按 `屏幕 = region.xy + 图片 / scale` 换算。

**Q16：`screenshot --window` 截出的窗口是全黑或失败？**
引擎先尝试 `PrintWindow(PW_RENDERFULLCONTENT)`，若结果全黑会自动回退为屏幕可见区域截取（`captured_by=screen`）。若窗口最小化或完全在屏幕外会返回错误，请先 `window activate` 恢复显示。

**Q17：OCR 识别小字不准确？**
使用 `--upscale 2`（或 `3`）放大后再识别；也可只对目标区域 `--region x,y,w,h` 做 OCR 提高速度与准确度。Windows OCR 对极小字体或花体仍有误差，可查看截图本身或改用 `uia tree` 的控件名称。

**Q18：OCR 返回失败“系统没有可用的 OCR 语言包”？**
在 Windows 设置 → 时间和语言 → 语言和区域 中为目标语言安装“光学字符识别”功能（简体中文通常在中文系统默认存在）。没有 OCR 时其他全部功能不受影响，可直接用截图 + UIA。

**Q19：`ocr` 返回的坐标是图片坐标还是屏幕坐标？**
相对传给 `--image` 的**原图**（已包含 `--region` 偏移并已除以 `--upscale`）。若原图是未缩放整屏截图，则直接等于屏幕物理像素坐标。

### 窗口 / UIA / 权限

**Q20：`window activate` 返回 `ACTIVATE_FAILED`？**
常见原因：
- 目标窗口被模态对话框阻塞（先处理弹窗）；
- 目标以管理员身份运行而豆包不是（UIPI 限制）；
- 目标在另一个虚拟桌面、锁屏或安全桌面；
- 系统前台锁定策略（极少见）。错误 JSON 附带 `window` 与 `foreground` 快照，便于判断。

**Q21：豆包不是管理员，能操作管理员窗口吗？**
不能。Windows UIPI 会阻止普通完整性级别进程向高完整性级别窗口发送输入。请用“以管理员身份运行”启动豆包或目标程序。可用 `info.elevated` 查看当前引擎是否提权。

**Q22：UIA 树太大/太慢？**
用 `--interactive-only`、`--max-depth 6`、`--max-elements 60` 与 `--filter` 缩小范围。Chromium/Electron 窗口的 UIA 树可能懒加载，若控件未出现可先对窗口执行一次 `uia tree` 或改用截图 + OCR。

**Q23：提示 `AMBIGUOUS_ELEMENT` 怎么办？**
说明选择器匹配到多个元素。查看返回的 `candidates[]`（含 `i/name/role/rect`），然后用 `--nth <序号>`，或改用更精确的 `--automation-id`、`--role`、`--exact`。也可直接使用候选里的 `i` 配合相同范围/过滤参数执行 `--index <i>`。

**Q24：`uia set` 报“元素不支持 ValuePattern”？**
该控件是自定义绘制或不提供 ValuePattern。改用：`uia click` 聚焦 → `key press ctrl+a`（或 `ctrl+home` + `ctrl+shift+end`）→ `key type --text "..."`。

**Q25：锁屏、UAC 提权弹窗、Ctrl+Alt+Del 能操作吗？**
不能。这些属于安全桌面/Winlogon 桌面，普通进程无法截图或注入输入，本插件不会也不能绕过。

**Q26：可以操作游戏或反作弊程序吗？**
可能被拦截或触发账号风险。`SendInput` 属于系统级合成输入，部分游戏会忽略或判定异常；请自行评估使用场景与合规性。

### 其他

**Q27：剪贴板读写偶尔失败？**
剪贴板同一时间只能被一个进程打开。引擎会自动重试最多 8 次（每次间隔 70ms）；若仍失败，请稍后重试或减少同时运行的其他剪贴板工具。

**Q28：`batch` 能嵌套吗？**
不能，嵌套 `batch` 会被拒绝并返回错误。`batch` 内也不应包含 `--json` 中未转义的双引号，统一把参数写成字符串数组。

**Q29：`app launch --name` 同名冲突？**
会返回 `AMBIGUOUS_APP` 和 `candidates[]`。使用开始菜单完整名称，或直接用 `--path` 指定可执行文件/快捷方式/文件路径，或用 `--shell` 传 URI（如 `ms-settings:`）。

**Q30：如何更新或卸载插件？**
- 更新：在豆包插件管理页更新；或开发者运行 `dbx upload --source personal` 后重新选择插件。
- 卸载：在插件管理页停用/移除即可。引擎只在 `%LOCALAPPDATA%\DoubaoDesktopControl` 留有编译缓存，可手动删除该目录彻底清理。

**Q31：哪里可以反馈问题？**
请在 GitHub 仓库提交 Issue（使用模板并附上脱敏后的 JSON 输出与环境信息）。安全漏洞请使用 GitHub 私密漏洞报告，不要公开敏感截图、剪贴板内容或账号信息。

---

## English

### Basics

**Q1 — How is this different from a “virtual desktop / cloud PC / PIP”?**
Local Desktop Control runs directly inside the signed-in Windows interactive desktop (the real console session), operating on the windows, taskbar, IME and clipboard you see right now. It creates no virtual desktop and connects to no cloud host; there is no `switchDesktop('main')` step.

**Q2 — Do I need Python, Node.js or extra runtimes?**
No. It only depends on Windows PowerShell 5.1, .NET Framework 4.x (`csc.exe`) and the Windows OCR engine, all shipped with Windows 10/11.

**Q3 — Which Windows versions are supported?**
Windows 10 and Windows 11 (x64 recommended). Windows 7/8 is untested; macOS/Linux are unsupported.

**Q4 — Does the plugin access the network or upload my screen?**
No. The engine makes no network requests, has no telemetry and writes no registry keys. Temporary screenshots/OCR files live in `%TEMP%\DoubaoDesktopControl` on this machine; the compile cache lives in `%LOCALAPPDATA%\DoubaoDesktopControl`. Only screenshots whose paths you hand to the Doubao chat are processed as conversation content.

### Installation & Invocation

**Q5 — I can't see “本地桌面直控” in Doubao.**
1. Make sure you are signed in to the Doubao account that saved the plugin;
2. Click “技能·插件” / “插件” below the input box, or type `@` to search;
3. Reopen the Doubao Work window or check the plugin management page that the plugin is enabled;
4. Newly saved plugins are not hot-loaded into already open sessions.

**Q6 — `dc.ps1` reports missing `DesktopControl.cs` or `csc.exe`.**
- Verify the plugin files are complete (`dc.ps1`, `DesktopControl.cs`, `ocr.ps1` under `skills/local-desktop-control/scripts/`). Re-enable/update the plugin if files are missing.
- `csc.exe` lives in `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` (`Framework` on 32-bit Windows). If .NET Framework 4.x was stripped from the image, enable “.NET Framework 4.8” in Windows Features.

**Q7 — The first run is slow; will it get faster?**
The first run compiles `DesktopControl.cs` into `dc-<hash>.exe` and caches it (~1 s). Each invocation still pays ~0.7–1 s of PowerShell startup; use `batch --file` to combine consecutive steps into one process.

**Q8 — Why is my text truncated when it contains double quotes?**
`powershell.exe -File` strips embedded double quotes from arguments. Write text containing quotes, newlines or complex punctuation to a UTF-8 file and use `--text-file <file>`; always use `--file <json>` for `batch`.

### Input & IME

**Q9 — With a Chinese IME on, `key press a` does nothing or appears late.**
The IME intercepts synthesized letter VK events and starts composition. **Always use `key type` for text** (Unicode injection bypasses the IME). `key press` is for shortcuts only (Ctrl+C, Win+R, …).

**Q10 — Why doesn't `ctrl+a` work in some text boxes?**
Some Win32/WinForms controls (e.g., the standard multiline `TextBox`) ignore `Ctrl+A` after Unicode text injection. The portable fallback is:
```powershell
& $dc key press ctrl+home --fg-title "Window title"
& $dc key press ctrl+shift+end --fg-title "Window title"
& $dc key type --text "New content" --fg-title "Window title"
```
If the field supports `ValuePattern`, `uia set` is even more reliable.

**Q11 — How do I type quotes, newlines, tabs or emoji?**
Write a UTF-8 file and use `key type --text-file <file>`. Text mode maps `\n` to Enter and `\t` to Tab; emoji surrogate pairs are sent correctly as Unicode events. Note: if the target text box has `AcceptsTab=false`, Tab moves focus — that is the control's own behavior.

**Q12 — Long text typing is slow.**
Use `--method paste` (clipboard + `Ctrl+V`, restoring the previous text clipboard by default), or `clipboard set --text-file <file>` then `key press ctrl+v`.

**Q13 — Holding Shift then pressing a letter does not produce uppercase.**
Prefer `key type --text "ABC"` for uppercase text. For physical key effects use `key down shift` → `key press a` → `key up shift`. Remember a Chinese IME may use a lone Shift to toggle Chinese/English mode.

**Q14 — My keyboard input went to the wrong window.**
Foreground focus can be stolen by user activity, popups or other apps. Always:
- `window activate --title "..."` before input;
- add `--fg-title "..."` or `--fg-hwnd` to each `mouse` / `key` command;
- put activation and input into one `batch --file` to shrink the race window;
- stop and re-observe on `FOREGROUND_MISMATCH` or `ACTIVATE_FAILED`.

### Screenshots / Coordinates / OCR

**Q15 — Coordinates are wrong on multi-monitor or scaled-DPI setups.**
The engine enables PER_MONITOR_AWARE_V2 at startup; all coordinates are **physical pixels**. Rely on `info.virtual_screen` and `info.monitors[].bounds` (monitors left/above the primary have negative coordinates). When using `--scale` / `--max-width`, map with `screen = region.xy + image / scale`.

**Q16 — `screenshot --window` is all black or fails.**
The engine tries `PrintWindow(PW_RENDERFULLCONTENT)` first and automatically falls back to an on-screen capture (`captured_by=screen`) if the result is blank. Minimized or fully off-screen windows return an error — call `window activate` first.

**Q17 — OCR is inaccurate on tiny text.**
Use `--upscale 2` (or `3`), and restrict with `--region x,y,w,h` for speed and accuracy. Windows OCR still struggles with very small or stylized text; inspect the screenshot itself or use UIA control names instead.

**Q18 — OCR fails with “系统没有可用的 OCR 语言包”.**
Install the OCR feature for your language in Windows Settings → Time & language → Language & region (Simplified Chinese is present by default on Chinese Windows). All other capabilities work without OCR: use screenshots plus UIA.

**Q19 — Are OCR coordinates image or screen coordinates?**
They are relative to the **original image** passed to `--image` (`--region` offset added, `--upscale` divided out). For an unscaled full-screen screenshot they equal screen physical pixels.

### Windows / UIA / Permissions

**Q20 — `window activate` returns `ACTIVATE_FAILED`.**
Common causes:
- a modal dialog blocks the target window (handle the dialog first);
- the target runs elevated while Doubao does not (UIPI restriction);
- the target is on another virtual desktop, lock screen or secure desktop;
- rare foreground-lock policies. The error JSON includes `window` and `foreground` snapshots to diagnose.

**Q21 — Can a non-elevated Doubao operate an elevated window?**
No. Windows UIPI blocks input from a lower-integrity process to a higher-integrity window. Start Doubao or the target app “as administrator”. Check `info.elevated` to see whether the engine is elevated.

**Q22 — The UIA tree is huge or slow.**
Narrow with `--interactive-only`, `--max-depth 6`, `--max-elements 60` and `--filter`. Chromium/Electron UIA trees may load lazily; if controls do not show up, run `uia tree` once on the window or fall back to screenshot + OCR.

**Q23 — I get `AMBIGUOUS_ELEMENT`.**
The selector matched multiple elements. Inspect `candidates[]` (`i/name/role/rect`), then use `--nth <index>` or a tighter `--automation-id`, `--role`, `--exact`. You can also pass a candidate's `i` to `--index` with the same scope/filter options.

**Q24 — `uia set` reports the element does not support ValuePattern.**
The control is custom-drawn or lacks ValuePattern. Use `uia click` to focus, then `key press ctrl+a` (or `ctrl+home` + `ctrl+shift+end`), then `key type --text "..."`.

**Q25 — Can it operate the lock screen, UAC prompts or Ctrl+Alt+Del?**
No. Those belong to the secure desktop / Winlogon desktop; normal processes cannot capture or inject input there, and this plugin neither can nor attempts to bypass those boundaries.

**Q26 — Does it work with games or anti-cheat software?**
It may be blocked or trigger account risk. `SendInput` is synthetic system-level input; some games ignore it or flag it. Evaluate the use case and compliance yourself.

### Miscellaneous

**Q27 — Clipboard operations occasionally fail.**
Only one process can open the clipboard at a time. The engine retries up to 8 times (70 ms apart); if it still fails, retry later or reduce other clipboard tools running concurrently.

**Q28 — Can `batch` be nested?**
No. Nested `batch` calls are rejected with an error. Avoid unescaped double quotes inside `--json`; express every step as an array of strings in a JSON file.

**Q29 — `app launch --name` matches multiple apps.**
It returns `AMBIGUOUS_APP` with `candidates[]`. Use the full Start Menu name, pass `--path` to an executable/shortcut/file, or pass a URI via `--shell` (e.g., `ms-settings:`).

**Q30 — How do I update or uninstall the plugin?**
- Update: use the Doubao plugin management page, or as a developer run `dbx upload --source personal` and re-select the plugin.
- Uninstall: disable/remove it in the plugin management page. The only local leftover is the compile cache in `%LOCALAPPDATA%\DoubaoDesktopControl`, which can be deleted manually.

**Q31 — Where can I report issues?**
Open an Issue on the GitHub repository (use the templates and include redacted JSON output and environment details). Report security vulnerabilities through GitHub private vulnerability reporting; never post sensitive screenshots, clipboard content or account data publicly.