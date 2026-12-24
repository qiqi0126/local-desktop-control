# 安全策略 / Security Policy

> [简体中文](#简体中文) · [English](#english)

---

## 简体中文

### 支持版本

| 版本 | 支持状态 |
| --- | --- |
| 1.0.x（当前 1.0.1） | 支持 / Supported |

### 漏洞报告

- 请使用 GitHub 仓库的 **Private vulnerability reporting / 私密漏洞报告** 功能提交安全问题。
- 不要在公开 Issue 中披露漏洞细节、利用代码、用户截图或剪贴板内容。
- 我们会在确认后 7 天内回复，并在修复发布后致谢（如你愿意）。
- 报告时请尽量提供：受影响版本、复现步骤、影响范围（如权限提升、误输入、路径穿越等）、最小复现示例（脱敏）。

### 安全模型

**本地桌面直控** 是一个故意设计为“拥有本机桌面输入/读取能力”的本地工具，运行在用户自己的 Windows 会话中：

| 能力 | 实现 | 权限边界 |
| --- | --- | --- |
| 截屏 / 取色 | GDI+ `CopyFromScreen`、`PrintWindow` | 仅当前交互桌面；锁屏/安全桌面不可读取 |
| OCR | Windows 自带 `Windows.Media.Ocr` | 仅处理本地临时图片；不联网 |
| UI Automation | `UIAutomationClient` | 仅当前桌面可见/可访问窗口 |
| 鼠标键盘输入 | `SendInput` / `SetCursorPos` | 受 UIPI 约束，不能向更高完整性级别窗口注入 |
| 窗口管理 | `user32` / `dwmapi` | 仅当前会话窗口；`close` 仅发送 `WM_CLOSE` |
| 剪贴板 | `System.Windows.Forms.Clipboard` | 仅当前用户会话 |
| 应用启动 | ShellExecute + 开始菜单扫描 | 以当前用户权限启动，不提权 |

### 安全设计要点

1. **不联网**：插件与引擎不发起任何网络请求，无遥测、自动更新或云同步。
2. **无持久化系统修改**：不写注册表、不安装服务/驱动/计划任务；仅写入：
   - `%LOCALAPPDATA%\DoubaoDesktopControl\dc-<hash>.exe`（编译缓存）
   - `%TEMP%\DoubaoDesktopControl\`（截图、OCR 临时文件）
3. **前台窗口校验**：所有 `mouse` / `key` 命令支持 `--fg-title` / `--fg-hwnd` / `--fg-process`，焦点被抢时返回 `FOREGROUND_MISMATCH`。
4. **激活失败即中止**：`window activate` 全部回退失败时返回 `ACTIVATE_FAILED` 并停止上层输入流程。
5. **不猜测歧义目标**：UIA 与应用名多匹配时返回候选列表，不自动选择。
6. **坐标越界拒绝**：所有屏幕坐标校验 `virtual_screen` 范围。
7. **关闭窗口仅发 WM_CLOSE**：不强制终止进程，避免未保存数据丢失。
8. **不绕过权限边界**：不处理 UAC 提权弹窗、锁屏、Winlogon 安全桌面，不调用提权 API，不修改前台锁定策略。

### 权限与已知限制

- 非管理员进程无法操控管理员窗口（Windows UIPI）。引擎的 `info.elevated` 可查看当前权限状态。
- 屏幕截图会包含当前屏幕上的全部可见内容；请勿将敏感截图留在临时目录或提交到公开仓库。可定期清理 `%TEMP%\DoubaoDesktopControl`。
- 剪贴板读写会接触用户复制的数据；`key type --method paste` 默认会恢复原文本剪贴板。
- 恶意或被提示注入的会话可能滥用桌面控制能力；请仅在信任的会话中使用，并遵循 `SKILL.md` 的“不要破坏用户数据”规范。

### 隐私

- 引擎本身不收集、上传或分析任何数据。
- 日志/JSON 输出可能包含窗口标题、控件名称、OCR 文本与剪贴板内容；提交 Issue 前请脱敏。
- GitHub CI 仅编译和校验仓库文件，不接触用户桌面或数据。

### 依赖安全

- 仅使用 Windows 系统自带组件（PowerShell 5.1、.NET Framework 4.x、Windows OCR）。
- 无可被投毒的第三方包依赖；GitHub Actions 仅使用官方 `actions/checkout`。

---

## English

### Supported Versions

| Version | Status |
| --- | --- |
| 1.0.x (current 1.0.1) | Supported |

### Reporting a Vulnerability

- Use GitHub **Private vulnerability reporting** on this repository.
- Do not disclose details, exploit code, user screenshots or clipboard contents in public issues.
- We aim to acknowledge reports within 7 days and credit reporters after a fix ships (if desired).
- Please include: affected version, reproduction steps, impact (e.g., privilege escalation, misdirected input, path traversal) and a minimal redacted reproducer.

### Security Model

Local Desktop Control is intentionally a local tool with real desktop read/input capability inside the user's own Windows session:

| Capability | Implementation | Boundary |
| --- | --- | --- |
| Screenshot / pixel | GDI+ `CopyFromScreen`, `PrintWindow` | Interactive desktop only; lock screen / secure desktop unreadable |
| OCR | In-box `Windows.Media.Ocr` | Local temporary images only; no network |
| UI Automation | `UIAutomationClient` | Visible/accessible windows in the current desktop |
| Mouse & keyboard | `SendInput` / `SetCursorPos` | Subject to UIPI; cannot inject into higher-integrity windows |
| Windows | `user32` / `dwmapi` | Current session windows; `close` only posts `WM_CLOSE` |
| Clipboard | `System.Windows.Forms.Clipboard` | Current user session only |
| App launch | ShellExecute + Start Menu scan | Runs as the current user, never elevates |

### Security Design Highlights

1. **No network access**: neither the plugin nor the engine makes network requests, telemetry, auto-updates or cloud sync.
2. **No persistent system changes**: no registry writes, services, drivers or scheduled tasks. Only writes:
   - `%LOCALAPPDATA%\DoubaoDesktopControl\dc-<hash>.exe` (compile cache)
   - `%TEMP%\DoubaoDesktopControl\` (temporary screenshots and OCR files)
3. **Foreground guards**: every `mouse` / `key` command accepts `--fg-title` / `--fg-hwnd` / `--fg-process`; stolen focus yields `FOREGROUND_MISMATCH`.
4. **Abort on activation failure**: `window activate` raises `ACTIVATE_FAILED` when every fallback fails, stopping downstream input.
5. **No guessing on ambiguity**: UIA and app-name collisions return candidate lists instead of picking one.
6. **Bounds checking**: every screen coordinate is validated against `virtual_screen`.
7. **Close posts `WM_CLOSE` only**: never force-kills processes, protecting unsaved data.
8. **No permission-boundary bypasses**: no UAC prompts, lock screen, Winlogon secure desktop handling, no elevation APIs, no foreground-lock policy tampering.

### Permissions & Known Limitations

- Non-elevated processes cannot control elevated windows (Windows UIPI). Check `info.elevated` for the current integrity state.
- Screenshots contain everything visible on screen; do not leave sensitive captures in temp folders or public repositories. Clean `%TEMP%\DoubaoDesktopControl` periodically.
- Clipboard access touches copied user data; `key type --method paste` restores the previous text clipboard by default.
- A malicious or prompt-injected session could misuse desktop control; only use it in trusted sessions and follow the “do not destroy user data” rules in `SKILL.md`.

### Privacy

- The engine collects, uploads and analyzes nothing.
- JSON outputs may contain window titles, control names, OCR text and clipboard contents; redact before posting issues.
- GitHub CI only compiles and validates repository files; it never touches user desktops or data.

### Dependency Security

- Only in-box Windows components are used (PowerShell 5.1, .NET Framework 4.x, Windows OCR).
- No third-party package dependencies that could be poisoned; GitHub Actions use only the official `actions/checkout`.