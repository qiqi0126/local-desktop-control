# 本地桌面直控 · Local Desktop Control

<p align="center">
  <img src="https://cdn.jsdelivr.net/gh/qiqi0126/local-desktop-control@main/com.doubao/assets/icon.png" alt="Local Desktop Control icon" width="180" height="180">
</p>

<p align="center">
  <strong>让豆包直接操控你当前这台 Windows 电脑的真实桌面 —— 不经过虚拟桌面，也不经过云电脑。</strong><br>
  <strong>Let Doubao directly control the <em>real</em> Windows desktop in front of you — no virtual desktop, no cloud PC.</strong>
</p>

<p align="center">
  <a href="LICENSE"><img alt="License: MIT" src="https://img.shields.io/badge/license-MIT-2563EB.svg"></a>
  <a href="docs/PACKAGING.md"><img alt="Doubao Plugin" src="https://img.shields.io/badge/Doubao-Standard%20Plugin%20v1.0.1-7C3AED.svg"></a>
  <a href="#系统要求--requirements"><img alt="Platform" src="https://img.shields.io/badge/platform-Windows%2010%2F11%20x64-0078D6.svg"></a>
  <a href="#开发--development"><img alt="PowerShell" src="https://img.shields.io/badge/PowerShell-5.1%2B-5391FE.svg"></a>
  <a href="#开发--development"><img alt=".NET" src="https://img.shields.io/badge/.NET%20Framework-4.x-512BD4.svg"></a>
  <a href="docs/COMMAND_REFERENCE.md"><img alt="Docs" src="https://img.shields.io/badge/docs-bilingual%20%E4%B8%AD%2FEN-10B981.svg"></a>
</p>

<p align="center">
  <a href="#简体中文">简体中文</a> · <a href="#english">English</a> · <a href="docs/COMMAND_REFERENCE.md">完整命令手册 Command Reference</a>
</p>

---

## 简体中文

### 项目简介

**本地桌面直控（local-desktop-control）** 是一款标准协议豆包插件，随包附带一个自包含的本地桌面控制引擎 `dc`。它在用户当前登录的 Windows 交互桌面上直接运行，通过系统原生 API 完成截屏、OCR、UI Automation、鼠标键盘注入、窗口管理、剪贴板读写、应用启动与批处理，**不依赖虚拟桌面、不依赖云电脑、不依赖任何远端服务器**。

- 插件会话中，豆包会自动读取随包的技能说明 `skills/local-desktop-control/SKILL.md` 并按规范调用 `dc`。
- 也可以脱离豆包，直接在 PowerShell 中调用同一个引擎（见[快速开始](#快速开始)）。

> 版本：**1.0.1**（豆包个人插件版本） · 许可证：**MIT** · 平台：**Windows 10 / 11 x64**

### 核心特性

| 能力 | 说明 |
| --- | --- |
| **截屏观察** | 全屏 / 指定显示器 / 任意区域 / 指定窗口截图；支持 PNG、JPG、缩放、限定最大宽度；窗口截图优先 `PrintWindow`（被遮挡也能截），失败自动回退屏幕截取。 |
| **OCR 文字定位** | 调用 Windows 自带 OCR（默认简体中文 `zh-Hans-CN`，自动回退用户语言配置）；返回行/词的文本、包围盒与中心坐标；支持区域裁剪与 `--upscale 2` 小字增强，坐标自动换算回原图。 |
| **UI Automation** | 输出控件树（角色、名称、automation-id、矩形、启用/聚焦、支持的 Pattern、值、勾选/展开状态）；支持 `click`（Invoke/Toggle/Select/ExpandCollapse/LegacyIAccessible，最后回退鼠标点击）、`set`（ValuePattern）、`focus`、`text`（TextPattern / ValuePattern）。匹配多个元素时拒绝猜测并返回候选列表。 |
| **鼠标控制** | 类人缓动移动（可 `--instant`）、左/右/中键单击、双击、多击、修饰键点击、按下/抬起、两点或多点路径拖拽、垂直/水平滚轮、相对移动、光标位置查询。 |
| **键盘控制** | 任意组合键（`ctrl+c`、`ctrl+shift+end`、`win+r`……）、按住/抬起单键、Unicode 文本注入（绕过中文输入法，支持 emoji 代理对）、长文本粘贴模式（自动恢复剪贴板）、`--text-file` 读取复杂文本。 |
| **窗口管理** | 枚举顶层窗口（z-order、标题、类名、进程、PID、矩形、最小化/最大化/激活状态），激活（含多种前台锁定回退）、最小化、最大化、还原、移动/改尺寸、发送关闭、按标题/进程/句柄定位。 |
| **剪贴板** | 读取/写入文本、图片；读取文件列表；剪贴板被占用时自动重试。 |
| **应用与进程** | 扫描开始菜单快捷方式（解析 `.lnk` 目标与参数）、按名称/PATH/路径/URI 启动、列出窗口进程。 |
| **等待与断言** | 毫秒等待、等待窗口出现、等待像素颜色匹配（带容差），超时返回结构化错误。 |
| **批处理** | 从 UTF-8 JSON 文件顺序执行多步命令；单进程内完成，降低启动开销；任一步失败默认中止并返回 `failed_index`，可 `--continue-on-error`。 |
| **安全防护** | 输入命令支持 `--fg-title` / `--fg-hwnd` / `--fg-process` 前台窗口强校验；坐标越界直接拒绝；窗口激活失败返回 `ACTIVATE_FAILED` 并中止输入；JSON 结构化错误码。 |
| **零外部依赖** | 仅使用 Windows 自带的 Windows PowerShell 5.1、.NET Framework 4.x 与 Win32 API；首次运行自动用系统 `csc.exe` 编译并缓存引擎（约 80 KB）。不联网、无遥测、不写注册表。 |

### 实测验证摘要

在 Windows 11、1920×1080（DPI 96）的真实桌面上，使用独立 WinForms 测试窗口与真实系统窗口完成了全功能回归：

- 截屏：整屏、窗口 `PrintWindow`、JPG、`--max-width` 缩放、区域映射
- OCR：整图、区域裁剪偏移、`--upscale 2` 坐标换算
- UIA：控件树、Invoke 点击、Toggle 勾选、SetFocus、TextPattern 读文本、歧义元素候选、ValuePattern 不支持提示
- 鼠标：精确点击、双击、右键菜单、拖拽选中、滚轮、相对移动、光标位置
- 键盘：组合键、按住 Shift、Unicode 中文/符号/emoji、粘贴模式与剪贴板恢复、`ctrl+home` + `ctrl+shift+end` 全选回退
- 窗口：激活、最小化/最大化/还原、移动改尺寸、关闭、等待窗口
- 剪贴板：文本读写、图片写入/读出
- 批处理：JSON 文件顺序执行、失败中止与 `failed_index`
- 错误处理：越界坐标、未知按键、不存在窗口/元素、前台校验失败、等待像素超时

完整测试矩阵与结果见 [docs/TESTING.md](docs/TESTING.md)。

### 系统要求 / Requirements

- Windows 10 或 Windows 11（x64 推荐）
- Windows PowerShell 5.1（系统自带）与 .NET Framework 4.x（系统自带，含 `csc.exe`）
- Windows OCR：如需中文识别，系统需安装简体中文 OCR 语言包（中文 Windows 默认已带）；未安装时 `ocr.ps1` 会尝试用户配置语言，失败返回清晰错误
- 豆包桌面客户端（作为插件使用）；或任意 PowerShell 终端（直接调用引擎）

> 不支持 macOS / Linux；不支持锁屏、安全桌面（UAC 提权弹窗、Ctrl+Alt+Del）上的自动化；管理员权限窗口受 Windows UIPI 限制，详见 [docs/FAQ.md](docs/FAQ.md)。

### 安装与启用

#### 方式 A：在豆包中使用（推荐）

1. 插件“本地桌面直控”已保存到豆包账号并启用（个人版 1.0.1）。
2. 在豆包工作输入框下方点击 **「技能·插件」 / 「插件」**，选择 **「本地桌面直控」**；或输入 `@` 从插件列表中查找。
3. 直接描述桌面任务，例如：“看看我现在屏幕上有什么，帮我点开设置里的网络页面”“把这段文字粘贴到记事本并保存”。

#### 方式 B：从源码重新上传到你的豆包账号

需要安装豆包开发工具 `dbx`（随豆包开发者环境提供）：

```powershell
cd local-desktop-control
dbx upload --source personal
dbx status --json
```

上传成功后平台会自动安装并启用个人插件；在会话中选择「本地桌面直控」即可使用。

#### 方式 C：不经过豆包，直接调用引擎

```powershell
$dc = "<仓库路径>\skills\local-desktop-control\scripts\dc.ps1"
powershell.exe -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $dc info
```

### 快速开始

```powershell
$dc = "<仓库路径>\skills\local-desktop-control\scripts\dc.ps1"

# 1) 查看屏幕、显示器、光标与前台窗口
& $dc info

# 2) 截屏并查看（返回 JSON，path 为图片绝对路径）
$shot = (& $dc screenshot) | ConvertFrom-Json
$shot.path

# 3) 对截图做 OCR（小字号加 --upscale 2，坐标自动映射回原图）
$ocr = (& $dc ocr --image $shot.path --upscale 2) | ConvertFrom-Json
$ocr.lines | ForEach-Object { "$($_.compact) -> ($([int]$_.cx),$([int]$_.cy))" }

# 4) 用 UI Automation 精确点击控件（不依赖坐标）
& $dc uia tree --title "目标窗口标题" --interactive-only --max-elements 80
& $dc uia click --title "目标窗口标题" --name "登录"

# 5) 激活窗口并输入文字（带前台校验，防止误输入到别的窗口）
& $dc window activate --title "目标窗口标题"
& $dc key type --text "你好，本地桌面直控" --fg-title "目标窗口标题"

# 6) 批量执行（推荐把连续步骤写入 UTF-8 JSON 文件）
@'
[
  ["window", "activate", "--title", "目标窗口标题"],
  ["mouse", "click", "--x", "640", "--y", "420", "--fg-title", "目标窗口标题"],
  ["wait", "--ms", "300"],
  ["key", "type", "--text", "批量输入完成", "--fg-title", "目标窗口标题"],
  ["screenshot", "--out", "C:\\temp\\result.png"]
]
'@ | Set-Content -Path steps.json -Encoding UTF8
& $dc batch --file steps.json
```

更完整的逐命令语法、返回字段与示例见 **[docs/COMMAND_REFERENCE.md](docs/COMMAND_REFERENCE.md)** 与 **[docs/USAGE_EXAMPLES.md](docs/USAGE_EXAMPLES.md)**。

### 命令速览

| 分类 | 命令 | 作用 |
| --- | --- | --- |
| 观察 | `info`（`screen`） | 屏幕/显示器/DPI/光标/前台窗口/权限状态 |
| 观察 | `screenshot` | 截屏（全屏/显示器/区域/窗口、缩放、PNG/JPG） |
| 观察 | `pixel` | 读取屏幕某点颜色 |
| 观察 | `windows` / `window` | 枚举窗口 / 激活、最小化、最大化、还原、移动、关闭、状态 |
| 观察 | `uia tree` / `uia text` | UI Automation 控件树 / 读取窗口文本 |
| 观察 | `ocr` | Windows OCR 找字（行/词 + 坐标） |
| 操作 | `mouse ...` | move / click / doubleclick / rightclick / middleclick / down / up / drag / scroll / position |
| 操作 | `key ...` | press / type / down / up |
| 操作 | `uia click/set/focus` | 控件点击、设值、聚焦 |
| 操作 | `clipboard ...` | get / set / clear（文本、图片、文件列表） |
| 操作 | `app ...` / `process list` | 应用扫描与启动 / 进程列表 |
| 控制 | `wait` | 等待毫秒 / 窗口出现 / 像素颜色 |
| 控制 | `batch` | 批处理顺序执行 |
| 元信息 | `help` / `version` | 帮助 / 版本 |

所有输入类命令均支持 `--fg-title "<标题包含>"`、`--fg-hwnd <句柄>`、`--fg-process <进程名>` 进行前台窗口校验；所有命令输出单行 UTF-8 JSON，成功 `ok=true`、失败 `ok=false` 并附 `error` 与可选 `code`。

### 架构总览

<p align="center">
  <img src="https://cdn.jsdelivr.net/gh/qiqi0126/local-desktop-control@main/docs/assets/architecture.svg" alt="Architecture diagram" width="900">
</p>

```text
豆包会话 / 开发者终端
        │  PowerShell
        ▼
scripts/dc.ps1  ──首次运行编译并缓存──▶  %LOCALAPPDATA%\DoubaoDesktopControl\dc-<hash>.exe
        │                                        │
        │                                        ├─ Win32 / SendInput / GDI+ / PrintWindow / UIAutomation
        │                                        ├─ Windows.Clipboard / Start Menu (.lnk)
        │                                        └─ scripts/ocr.ps1（Windows.Media.Ocr）
        ▼
真实 Windows 交互桌面（当前用户的显示器、窗口、输入法与剪贴板）
```

- `dc.ps1`：无状态启动器，按 `DesktopControl.cs` 的 SHA-256 前 12 位生成缓存文件名，自动用系统自带的 `csc.exe`（`/codepage:65001`）编译为 exe；注入 `DC_SCRIPT_DIR` 供 OCR 使用。
- `DesktopControl.cs`：单文件 C# 5 兼容引擎（约 145 KB，3000+ 行），所有能力通过 P/Invoke 与 .NET Framework 自带程序集实现。
- `ocr.ps1`：Windows Runtime OCR 异步封装，输出 UTF-8 JSON；通过 `-ImagePath` / `-OutPath` 调用。
- 详细设计、关键决策与数据流见 [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)。

### 安全与可靠性

- **纯本地运行**：引擎不发起任何网络请求、不写注册表、不安装服务与驱动、无遥测；仅写入 `%TEMP%\DoubaoDesktopControl` 下的截图/OCR 临时文件与 `%LOCALAPPDATA%\DoubaoDesktopControl` 下的编译缓存。
- **前台窗口校验**：输入前可验证当前前台窗口的标题/句柄/进程，焦点被抢时立即返回 `FOREGROUND_MISMATCH`，避免误输入到其他窗口。
- **激活失败即中止**：`window activate` 多级回退仍失败时返回 `ACTIVATE_FAILED`，上层流程不再继续后续输入。
- **不猜测**：UIA 元素匹配到多个且未指定 `--nth` 时返回 `AMBIGUOUS_ELEMENT` 与 `candidates[]`；`app launch --name` 匹配多个时返回 `AMBIGUOUS_APP` 与候选。
- **越界拦截**：所有屏幕坐标都会校验是否位于 `info.virtual_screen` 范围内，越界返回 `OUT_OF_SCREEN`。
- **状态验证**：所有命令返回结构化结果，建议遵循“观察 → 动作 → 验证”的循环（详见 `SKILL.md`）。
- **权限边界**：不绕过 UAC / 安全桌面 / 权限隔离；不修改系统设置；不主动点击管理员确认弹窗。

详细安全模型、隐私说明与漏洞报告流程见 [SECURITY.md](SECURITY.md)。

### 目录结构

```text
local-desktop-control/
├── plugin.json                      # 豆包插件根清单（名称、描述、展示信息、图标）
├── com.doubao/assets/
│   ├── icon.png                     # 512×512 插件图标（由 CI 从 icon.b64 生成）
│   └── icon.b64                     # 图标的 base64 文本源（便于纯文本管线无损传输）
├── skills/local-desktop-control/
│   ├── SKILL.md                     # 运行时技能说明（中文，供豆包 Agent 读取）
│   └── scripts/
│       ├── dc.ps1                   # 启动器：自动编译并缓存 dc.exe
│       ├── DesktopControl.cs        # 控制引擎源码（C# 5 兼容）
│       └── ocr.ps1                  # Windows OCR 封装脚本
├── docs/
│   ├── COMMAND_REFERENCE.md         # 完整命令手册（中英双语）
│   ├── ARCHITECTURE.md              # 架构设计（中英双语）
│   ├── USAGE_EXAMPLES.md            # 实战示例（中英双语）
│   ├── FAQ.md                       # 常见问题与排障（中英双语）
│   ├── PACKAGING.md                 # 豆包插件打包、发布与安装（中英双语）
│   ├── TESTING.md                   # 测试矩阵与实测记录（中英双语）
│   ├── SKILL.en.md                  # 运行时技能说明的英文译本
│   └── assets/architecture.svg      # 架构图
├── tools/
│   ├── make-icon.ps1                # 从脚本重新绘制 512×512 图标
│   └── verify.ps1                   # 仓库自检：清单/技能/脚本编码/编译
├── .github/
│   ├── workflows/
│   │   ├── build-icon.yml           # 从 icon.b64 解码生成 icon.png 并提交
│   │   └── ci.yml                   # Windows CI：运行仓库自检
│   ├── ISSUE_TEMPLATE/{bug_report.md,feature_request.md}
│   └── PULL_REQUEST_TEMPLATE.md
├── README.md                        # 本文件（中英双语）
├── CHANGELOG.md                     # 更新日志（中英双语）
├── CONTRIBUTING.md                  # 贡献指南（中英双语）
├── SECURITY.md                      # 安全策略与隐私（中英双语）
├── AGENTS.md                        # 面向 AI Agent 的开发指引（中英双语）
├── DESIGN.md                        # 图标与文档设计规范（中英双语）
├── LICENSE                          # MIT 许可证
├── .gitignore / .gitattributes / .editorconfig
```

### 文档索引

| 文档 | 内容 | 语言 |
| --- | --- | --- |
| [docs/COMMAND_REFERENCE.md](docs/COMMAND_REFERENCE.md) | 每个命令的完整参数、默认值、返回字段、示例与错误码 | 中英对照 |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | 组件、编译缓存、输入注入、UIA、OCR、安全机制与设计权衡 | 中英双语 |
| [docs/USAGE_EXAMPLES.md](docs/USAGE_EXAMPLES.md) | 15+ 个可直接复制的实战脚本与批处理模板 | 中英双语 |
| [docs/FAQ.md](docs/FAQ.md) | 常见问题、输入法/全选/DPI/权限等疑难解答 | 中英双语 |
| [docs/PACKAGING.md](docs/PACKAGING.md) | 豆包标准协议插件结构、编码要求、`dbx` 上传与版本管理 | 中英双语 |
| [docs/TESTING.md](docs/TESTING.md) | 测试环境、测试矩阵、逐项实测结果与已知环境行为 | 中英双语 |
| [docs/SKILL.en.md](docs/SKILL.en.md) | `SKILL.md` 的完整英文翻译 | English |
| [SECURITY.md](SECURITY.md) | 安全模型、权限清单、隐私与漏洞报告 | 中英双语 |
| [CONTRIBUTING.md](CONTRIBUTING.md) | 贡献流程、代码规范、提交信息规范 | 中英双语 |
| [CHANGELOG.md](CHANGELOG.md) | 版本历史与变更说明 | 中英双语 |
| [AGENTS.md](AGENTS.md) | 给 AI 编码 Agent 的仓库操作指南 | 中英双语 |
| [DESIGN.md](DESIGN.md) | 图标配色、命名、文档风格约定 | 中英双语 |

### 开发与测试

```powershell
# 自检（校验 plugin.json、SKILL.md、脚本 UTF-8 BOM、调用 csc 编译并运行 version）
pwsh -NoProfile -File tools\verify.ps1

# 重新绘制图标（写入 com.doubao\assets\icon.png，并更新 icon.b64）
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\make-icon.ps1

# 本地模拟豆包个人插件上传
dbx upload --source personal
dbx status --json
```

- **CI**：`.github/workflows/ci.yml` 在 `windows-latest` 上执行 `tools/verify.ps1`；`.github/workflows/build-icon.yml` 在 `icon.b64` 变更时解码生成 `icon.png` 并自动提交。
- **编码要求**：`dc.ps1` 与 `ocr.ps1` 必须保留 **UTF-8 with BOM**（Windows PowerShell 5.1 在无 BOM 时按系统 ANSI 代码页解析，会导致中文报错）；`DesktopControl.cs` 为 UTF-8，由 `csc /codepage:65001` 编译。详见 [docs/PACKAGING.md](docs/PACKAGING.md)。

### 已知限制与注意事项

- 仅支持 Windows 10/11；不控制锁屏、安全桌面（UAC 弹窗、Ctrl+Alt+Del）与跨虚拟桌面隐藏窗口。
- 非管理员进程向管理员窗口注入输入会被 Windows UIPI 拒绝；请以相同或更高权限运行豆包/目标程序。
- 部分 Win32/WinForms 控件在注入 Unicode 文本后会忽略 `Ctrl+A`；请使用 `key press ctrl+home` + `key press ctrl+shift+end` 作为全选回退（`SKILL.md` 已内置说明）。
- 中文输入法开启时，逐字母 `key press` 可能被输入法拦截；输入文本请统一使用 `key type`（Unicode 注入，绕过输入法）。
- OCR 使用 Windows 自带引擎，极小字号建议 `--upscale 2`；复杂艺术字/低对比度场景可直接查看截图或结合 UIA。
- 用户同时操作电脑时可能抢走焦点；建议把 `window activate`、输入步骤与 `--fg-title` 校验放在同一个 `batch` 中执行。
- 不要用本插件修改用户未保存的文档、关闭无关窗口或执行未授权的破坏性操作。

### 贡献与反馈

欢迎提交 Issue 与 Pull Request。提交前请阅读 [CONTRIBUTING.md](CONTRIBUTING.md)、[SECURITY.md](SECURITY.md)，并确保中英双语文档同步更新。安全问题请通过 GitHub 私密漏洞报告渠道反馈，不要在公开 Issue 中披露敏感信息。

### 许可证

本项目采用 [MIT License](LICENSE) 开源。Copyright © 2026 qiqi0126。

### 免责声明

本工具会向当前 Windows 桌面发送真实的鼠标与键盘输入，并读取屏幕、剪贴板与窗口内容。使用者应确保自己有权操作目标电脑与目标应用，并对自动化操作的结果负责。作者不对因误操作、权限配置、第三方软件行为或数据丢失造成的任何损失承担责任。

---

## English

### Overview

**Local Desktop Control (`local-desktop-control`)** is a standard-protocol Doubao plugin bundled with a self-contained local desktop automation engine, `dc`. It runs directly inside the signed-in Windows interactive desktop and uses native Windows APIs for screenshots, OCR, UI Automation, mouse and keyboard injection, window management, clipboard access, application launching and batch execution — **no virtual desktop, no cloud PC, and no remote server required**.

- Inside a plugin-enabled Doubao session, the agent reads the bundled skill `skills/local-desktop-control/SKILL.md` and drives `dc` following its operating rules.
- The same engine can also be used standalone from any PowerShell terminal (see [Quick Start](#quick-start)).

> Version: **1.0.1** (Doubao personal plugin version) · License: **MIT** · Platform: **Windows 10 / 11 x64**

### Key Features

| Capability | Details |
| --- | --- |
| **Screenshots** | Full desktop / specific monitor / arbitrary region / specific window; PNG & JPG, scaling and max-width; window captures use `PrintWindow` first (works even when covered) with automatic screen fallback. |
| **OCR** | Built-in Windows OCR (`zh-Hans-CN` default, falls back to user profile languages); returns line/word text, bounding boxes and centers; supports region cropping and `--upscale 2` for tiny text with automatic coordinate mapping back to the original image. |
| **UI Automation** | Control tree dump (role, name, automation-id, rectangle, enabled/focused, supported patterns, value, toggle/expand state); `click` via Invoke/Toggle/Select/ExpandCollapse/LegacyIAccessible with mouse fallback, `set` via ValuePattern, `focus`, and `text` via TextPattern/ValuePattern. Refuses to guess when selectors match multiple elements and returns `candidates[]`. |
| **Mouse** | Human-like eased movement (`--instant` to skip), left/right/middle single/double/multi click, modifier clicks, down/up, two-point and multi-point drag paths, vertical/horizontal wheel scrolling, relative moves, cursor position query. |
| **Keyboard** | Any key combo (`ctrl+c`, `ctrl+shift+end`, `win+r`, …), key down/up, Unicode text injection (bypasses Chinese IMEs, supports emoji surrogate pairs), paste mode for long text (restores clipboard), and `--text-file` for complex text. |
| **Windows** | Enumerate top-level windows (z-order, title, class, process, PID, rect, state), activate (multiple foreground-lock fallbacks), minimize, maximize, restore, move/resize, close (WM_CLOSE), lookup by title/process/handle. |
| **Clipboard** | Read/write text and images, read file drop lists, automatic retries while the clipboard is locked. |
| **Apps & Processes** | Scan Start Menu shortcuts (resolves `.lnk` targets and arguments), launch by name/PATH/path/shell URI, list windowed processes. |
| **Wait & Assert** | Sleep, wait for a window to appear, wait for a pixel color with tolerance; timeouts return structured errors. |
| **Batch** | Execute multi-step commands from a UTF-8 JSON file in one process for lower latency; aborts at the first failure with `failed_index` (or `--continue-on-error`). |
| **Safety Guards** | Optional strict foreground verification with `--fg-title` / `--fg-hwnd` / `--fg-process`; out-of-screen coordinates rejected; failed activation raises `ACTIVATE_FAILED` and stops input; structured JSON error codes. |
| **Zero External Dependencies** | Uses only Windows PowerShell 5.1, .NET Framework 4.x and Win32 APIs that ship with Windows; compiles and caches a ~80 KB engine on first run with the system `csc.exe`. No network calls, no telemetry, no registry writes. |

### Verified Test Summary

On a real Windows 11 desktop at 1920×1080 (96 DPI), a full functional regression was executed against an isolated WinForms test window and real system windows:

- Screenshots: full screen, window `PrintWindow`, JPG, `--max-width` scaling, region mapping
- OCR: whole image, region cropping offsets, `--upscale 2` coordinate mapping
- UIA: tree dump, Invoke click, Toggle checkbox, SetFocus, TextPattern reading, ambiguous-element candidates, clear error when ValuePattern is unsupported
- Mouse: precise click, double click, right-click context menu, drag selection, wheel scroll, relative move, cursor query
- Keyboard: combos, held Shift, Unicode Chinese/punctuation/emoji, paste mode with clipboard restore, select-all fallback (`ctrl+home` + `ctrl+shift+end`)
- Windows: activate, minimize/maximize/restore, move/resize, close, wait-for-window
- Clipboard: text round-trip, image set/get
- Batch: sequential JSON file execution, stop-on-failure with `failed_index`
- Error handling: out-of-screen coordinates, unknown key, missing window/element, foreground guard mismatch, pixel-wait timeout

See the full test matrix in [docs/TESTING.md](docs/TESTING.md).

### 系统要求 / Requirements

- Windows 10 or Windows 11 (x64 recommended)
- Windows PowerShell 5.1 (built-in) and .NET Framework 4.x (built-in, including `csc.exe`)
- Windows OCR: install the Simplified Chinese OCR language pack for Chinese recognition (included by default on Chinese Windows); otherwise `ocr.ps1` falls back to user profile languages and returns a clear error if none is available
- Doubao desktop client (to use it as a plugin) **or** any PowerShell terminal (standalone engine usage)

> macOS / Linux are not supported. Lock screens, secure desktops (UAC prompts, Ctrl+Alt+Del) are not controllable. Administrator-level windows are subject to Windows UIPI — see [docs/FAQ.md](docs/FAQ.md).

### Installation

#### Option A — Use inside Doubao (recommended)

1. The plugin “本地桌面直控” is saved to the Doubao account and enabled (personal version 1.0.1).
2. Below the Doubao Work input box, click **“技能·插件” / “插件”** and choose **“本地桌面直控”**; or type `@` and pick it from the plugin list.
3. Describe your desktop task, e.g. “look at my screen and open the Network page in Settings”, or “paste this text into Notepad and save it”.

#### Option B — Re-upload from source to your Doubao account

Requires the Doubao developer CLI `dbx`:

```powershell
cd local-desktop-control
dbx upload --source personal
dbx status --json
```

On success the platform automatically installs and enables the personal plugin; select “本地桌面直控” in a session to use it.

#### Option C — Standalone engine without Doubao

```powershell
$dc = "<repo>\skills\local-desktop-control\scripts\dc.ps1"
powershell.exe -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $dc info
```

### Quick Start

```powershell
$dc = "<repo>\skills\local-desktop-control\scripts\dc.ps1"

# 1) Inspect screens, cursor, DPI and foreground window
& $dc info

# 2) Take a screenshot (JSON result; .path is the absolute PNG path)
$shot = (& $dc screenshot) | ConvertFrom-Json
$shot.path

# 3) OCR the screenshot (use --upscale 2 for small fonts; coordinates map back automatically)
$ocr = (& $dc ocr --image $shot.path --upscale 2) | ConvertFrom-Json
$ocr.lines | ForEach-Object { "$($_.compact) -> ($([int]$_.cx),$([int]$_.cy))" }

# 4) Click a control via UI Automation (no coordinates needed)
& $dc uia tree --title "Target window title" --interactive-only --max-elements 80
& $dc uia click --title "Target window title" --name "Sign in"

# 5) Activate a window and type text with a foreground guard
& $dc window activate --title "Target window title"
& $dc key type --text "Hello from Local Desktop Control" --fg-title "Target window title"

# 6) Batch execution (recommended for multi-step flows)
@'
[
  ["window", "activate", "--title", "Target window title"],
  ["mouse", "click", "--x", "640", "--y", "420", "--fg-title", "Target window title"],
  ["wait", "--ms", "300"],
  ["key", "type", "--text", "Batch input complete", "--fg-title", "Target window title"],
  ["screenshot", "--out", "C:\\temp\\result.png"]
]
'@ | Set-Content -Path steps.json -Encoding UTF8
& $dc batch --file steps.json
```

For every command, option, default, returned field and error code see **[docs/COMMAND_REFERENCE.md](docs/COMMAND_REFERENCE.md)** and **[docs/USAGE_EXAMPLES.md](docs/USAGE_EXAMPLES.md)**.

### Command Overview

| Category | Command | Purpose |
| --- | --- | --- |
| Observe | `info` (`screen`) | Screen/monitors/DPI/cursor/foreground window/elevation |
| Observe | `screenshot` | Capture full screen / monitor / region / window; scaling; PNG/JPG |
| Observe | `pixel` | Read the color of a screen pixel |
| Observe | `windows` / `window` | Enumerate windows / activate, minimize, maximize, restore, move, close, state |
| Observe | `uia tree` / `uia text` | UI Automation control tree / read window text |
| Observe | `ocr` | Windows OCR text localization (lines/words + coordinates) |
| Act | `mouse ...` | move / click / doubleclick / rightclick / middleclick / down / up / drag / scroll / position |
| Act | `key ...` | press / type / down / up |
| Act | `uia click/set/focus` | Control click, set value, focus |
| Act | `clipboard ...` | get / set / clear (text, image, file list) |
| Act | `app ...` / `process list` | App scan & launch / process list |
| Control | `wait` | Wait for milliseconds / window / pixel color |
| Control | `batch` | Sequential batch execution |
| Meta | `help` / `version` | Help / engine version |

All input commands accept `--fg-title "<title substring>"`, `--fg-hwnd <handle>` and `--fg-process <process name>` for foreground verification. Every command prints a single UTF-8 JSON line: `ok=true` on success; `ok=false` with `error` and optional `code` on failure.

### Architecture Overview

<p align="center">
  <img src="https://cdn.jsdelivr.net/gh/qiqi0126/local-desktop-control@main/docs/assets/architecture.svg" alt="Architecture diagram" width="900">
</p>

```text
Doubao session / developer terminal
        │  PowerShell
        ▼
scripts/dc.ps1  ──compile & cache on first run──▶  %LOCALAPPDATA%\DoubaoDesktopControl\dc-<hash>.exe
        │                                        │
        │                                        ├─ Win32 / SendInput / GDI+ / PrintWindow / UIAutomation
        │                                        ├─ Windows.Clipboard / Start Menu (.lnk)
        │                                        └─ scripts/ocr.ps1 (Windows.Media.Ocr)
        ▼
Real Windows interactive desktop (the current user's displays, windows, IME and clipboard)
```

- `dc.ps1`: stateless launcher; names the cached binary with the first 12 hex characters of the SHA-256 of `DesktopControl.cs`; compiles with the built-in `csc.exe` (`/codepage:65001`); exports `DC_SCRIPT_DIR` for OCR.
- `DesktopControl.cs`: single-file C# 5–compatible engine (~145 KB, 3000+ lines) built entirely on P/Invoke and .NET Framework assemblies.
- `ocr.ps1`: Windows Runtime OCR async wrapper producing UTF-8 JSON; invoked with `-ImagePath` / `-OutPath`.
- See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for data flows, design decisions and trade-offs.

### Security & Reliability

- **Strictly local**: no network requests, no registry writes, no services or drivers, no telemetry. Only temporary screenshots/OCR files under `%TEMP%\DoubaoDesktopControl` and the compiled cache under `%LOCALAPPDATA%\DoubaoDesktopControl`.
- **Foreground guard**: input commands can verify the foreground window by title/handle/process and fail fast with `FOREGROUND_MISMATCH` if focus was stolen.
- **Abort on activation failure**: `window activate` tries multiple fallbacks and raises `ACTIVATE_FAILED` if the window cannot be brought to the front, so callers stop input.
- **Never guesses**: UIA selectors matching multiple elements return `AMBIGUOUS_ELEMENT` with `candidates[]`; `app launch --name` does the same with `AMBIGUOUS_APP`.
- **Bounds checking**: every screen coordinate is checked against `info.virtual_screen`; invalid coordinates return `OUT_OF_SCREEN`.
- **Verify after acting**: every command returns structured state so workflows can follow “observe → act → verify” (see `SKILL.md`).
- **Permission boundaries**: never bypasses UAC, secure desktop or integrity levels; never changes system settings; never clicks elevation prompts on its own.

See [SECURITY.md](SECURITY.md) for the full security model, privacy notes and vulnerability reporting.

### Repository Layout

```text
local-desktop-control/
├── plugin.json                      # Doubao plugin manifest (name, description, display metadata, icon)
├── com.doubao/assets/
│   ├── icon.png                     # 512×512 plugin icon (generated by CI from icon.b64)
│   └── icon.b64                     # Lossless base64 text source of the icon
├── skills/local-desktop-control/
│   ├── SKILL.md                     # Runtime skill instructions (Chinese, read by the Doubao agent)
│   └── scripts/
│       ├── dc.ps1                   # Launcher: compiles & caches dc.exe
│       ├── DesktopControl.cs        # Control engine source (C# 5 compatible)
│       └── ocr.ps1                  # Windows OCR wrapper script
├── docs/
│   ├── COMMAND_REFERENCE.md         # Complete command manual (bilingual)
│   ├── ARCHITECTURE.md              # Architecture & design (bilingual)
│   ├── USAGE_EXAMPLES.md            # Practical recipes (bilingual)
│   ├── FAQ.md                       # Troubleshooting & FAQ (bilingual)
│   ├── PACKAGING.md                 # Doubao plugin packaging & publishing (bilingual)
│   ├── TESTING.md                   # Test matrix & verification record (bilingual)
│   ├── SKILL.en.md                  # Full English translation of SKILL.md
│   └── assets/architecture.svg      # Architecture diagram
├── tools/
│   ├── make-icon.ps1                # Redraws the 512×512 icon
│   └── verify.ps1                   # Repo self-check: manifest/skill/encodings/compile
├── .github/
│   ├── workflows/
│   │   ├── build-icon.yml           # Decodes icon.b64 → icon.png and commits it
│   │   └── ci.yml                   # Windows CI running the repo self-check
│   ├── ISSUE_TEMPLATE/{bug_report.md,feature_request.md}
│   └── PULL_REQUEST_TEMPLATE.md
├── README.md                        # This file (bilingual)
├── CHANGELOG.md                     # Changelog (bilingual)
├── CONTRIBUTING.md                  # Contributing guide (bilingual)
├── SECURITY.md                      # Security & privacy policy (bilingual)
├── AGENTS.md                        # Guide for AI coding agents (bilingual)
├── DESIGN.md                        # Icon & documentation conventions (bilingual)
├── LICENSE                          # MIT License
├── .gitignore / .gitattributes / .editorconfig
```

### Documentation Index

| Document | Contents | Language |
| --- | --- | --- |
| [docs/COMMAND_REFERENCE.md](docs/COMMAND_REFERENCE.md) | Every command, option, default, returned field, example and error code | 中文 / English |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | Components, compile cache, input injection, UIA, OCR, safety and trade-offs | 中文 + English |
| [docs/USAGE_EXAMPLES.md](docs/USAGE_EXAMPLES.md) | 15+ copy-paste recipes and batch templates | 中文 + English |
| [docs/FAQ.md](docs/FAQ.md) | FAQ: IME, select-all, DPI, permissions and troubleshooting | 中文 + English |
| [docs/PACKAGING.md](docs/PACKAGING.md) | Doubao plugin layout, encoding rules, `dbx` upload & versioning | 中文 + English |
| [docs/TESTING.md](docs/TESTING.md) | Test environment, matrix, per-item results and known environment behaviors | 中文 + English |
| [docs/SKILL.en.md](docs/SKILL.en.md) | Full English translation of `SKILL.md` | English |
| [SECURITY.md](SECURITY.md) | Security model, capabilities, privacy and reporting | 中文 + English |
| [CONTRIBUTING.md](CONTRIBUTING.md) | Workflow, code style and commit conventions | 中文 + English |
| [CHANGELOG.md](CHANGELOG.md) | Version history and release notes | 中文 + English |
| [AGENTS.md](AGENTS.md) | Repository guide for AI coding agents | 中文 + English |
| [DESIGN.md](DESIGN.md) | Icon palette, naming and documentation style | 中文 + English |

### Development & Testing

```powershell
# Self-check (validates plugin.json, SKILL.md, UTF-8 BOM on scripts, compiles and runs `version`)
pwsh -NoProfile -File tools\verify.ps1

# Redraw the icon (writes com.doubao\assets\icon.png and updates icon.b64)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\make-icon.ps1

# Simulate Doubao personal plugin upload
dbx upload --source personal
dbx status --json
```

- **CI**: `.github/workflows/ci.yml` runs `tools/verify.ps1` on `windows-latest`; `.github/workflows/build-icon.yml` decodes `icon.b64` into `icon.png` and commits it automatically.
- **Encoding**: `dc.ps1` and `ocr.ps1` must keep a **UTF-8 BOM** (Windows PowerShell 5.1 falls back to the ANSI code page without it and mis-parses Chinese strings); `DesktopControl.cs` is UTF-8 and compiled with `csc /codepage:65001`. See [docs/PACKAGING.md](docs/PACKAGING.md).

### Known Limitations

- Windows 10/11 only; does not control lock screens, secure desktops (UAC prompts, Ctrl+Alt+Del) or windows hidden on other virtual desktops.
- Input from a non-elevated process into an elevated window is blocked by Windows UIPI; run Doubao/target apps at the same or higher integrity level.
- Some Win32/WinForms controls ignore `Ctrl+A` after Unicode text injection; use `key press ctrl+home` followed by `key press ctrl+shift+end` as the select-all fallback (documented in `SKILL.md`).
- With a Chinese IME active, letter-by-letter `key press` may be intercepted by the IME; always use `key type` for text (Unicode injection bypasses IME).
- OCR relies on the Windows OCR engine; use `--upscale 2` for very small fonts, or inspect the screenshot / combine with UIA for stylized text.
- The user may steal focus while working; keep `window activate`, input steps and `--fg-title` guards inside a single `batch`.
- Never use this tool to alter unsaved documents, close unrelated windows, or perform destructive actions the user did not request.

### Contributing & Feedback

Issues and Pull Requests are welcome. Please read [CONTRIBUTING.md](CONTRIBUTING.md) and [SECURITY.md](SECURITY.md) before contributing, and keep both Chinese and English documentation in sync. Report security issues through GitHub private vulnerability reporting — do not disclose sensitive details in public issues.

### License

Released under the [MIT License](LICENSE). Copyright © 2026 qiqi0126.

### Disclaimer

This tool sends real mouse and keyboard input to the active Windows desktop and reads screen, clipboard and window contents. Users are responsible for ensuring they are authorized to operate the target computer and applications, and for the results of any automated actions. The authors accept no liability for loss caused by misuse, permission configuration, third-party software behavior or data loss.

---

## 更多项目 · More Projects

**qiqi0126** 持续发布 DeepSeek Harness 插件、Windows 桌面自动化、Agent 技能与独立游戏。浏览全部项目与中英双语介绍：[github.com/qiqi0126](https://github.com/qiqi0126)

**qiqi0126** keeps shipping DeepSeek Harness plugins, Windows desktop automation, agent skills and indie games. Browse every project with bilingual docs at [github.com/qiqi0126](https://github.com/qiqi0126).
