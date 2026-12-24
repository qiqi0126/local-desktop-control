# 打包与发布 / Packaging & Publishing

> [简体中文](#简体中文) · [English](#english)

---

## 简体中文

### 1. 豆包插件目录结构

本仓库根目录就是一个完整的豆包标准协议插件工程（除 GitHub 专属文档、CI 与工具外）：

```text
local-desktop-control/
├── plugin.json                          # 必需：插件根清单
├── com.doubao/assets/
│   ├── icon.png                         # 512×512 图标（可直接使用）
│   └── icon.b64                         # 图标无损 base64（CI 解码生成 icon.png）
└── skills/
    └── local-desktop-control/
        ├── SKILL.md                     # 必需：业务技能说明（含 frontmatter）
        └── scripts/
            ├── dc.ps1                   # 启动器（UTF-8 with BOM）
            ├── DesktopControl.cs        # 控制引擎源码（UTF-8，C# 5）
            └── ocr.ps1                  # OCR 脚本（UTF-8 with BOM）
```

- 本插件为 **纯本地能力**：没有 `mcp.json`、没有远程 MCP 端点、没有远程服务依赖。豆包 Agent 通过 `SKILL.md` 的指引在本地 PowerShell 中运行随包脚本。
- `README.md`、`docs/`、`.github/`、`tools/`、`AGENTS.md`、`DESIGN.md`、`LICENSE` 等为 GitHub 仓库内容，不影响插件运行时；上传插件时平台按 `plugin.json` 与 `skills/`、`com.doubao/` 读取能力配置。

### 2. `plugin.json` 字段说明

| 字段 | 当前值 | 说明 |
| --- | --- | --- |
| `$schema` | `https://agent-plugins.org/schemas/1.0.0/plugin.schema.json` | 通用插件清单 schema |
| `name` | `local-desktop-control` | 稳定包标识（小写字母、数字、连字符） |
| `description` | 见文件 | ≤300 字符，说明能力与触发场景，影响模型路由 |
| `extensions["com.doubao"].displayName` | `zh`: 本地桌面直控；`en`: Local Desktop Control | 客户端展示名称（每值 ≤128 字符） |
| `extensions["com.doubao"].displayDescription` | 中英文 | 客户端展示简介（每值 ≤1024 字符） |
| `extensions["com.doubao"].icon` | `./com.doubao/assets/icon.png` | 相对包根的图标路径 |
| `extensions["com.doubao"].pluginVisiblePlatforms` | `["pc"]` | 仅在 PC 端展示（Windows 桌面能力） |

> 个人插件的 `project.json`（发布域 PERSONAL、资源 ID）属于本地账号绑定信息，**不纳入 Git 仓库**（见 `.gitignore`）。克隆仓库后运行 `dbx upload --source personal` 会自动为你的账号创建/绑定新的个人插件。

### 3. `SKILL.md` 约束

- 位于 `skills/local-desktop-control/SKILL.md`，是 `skills/` 的直接子目录。
- frontmatter 必须包含：`name`（与目录名一致）、`description`（≤300 字符）、`metadata.display_name`、`metadata.display_description`。
- 正文必须包含三条执行边界（缺少文件/路径、缺少必需参数、连接器/MCP 未授权时的处理规则）——本仓库 `SKILL.md` 末尾已包含。
- 运行时技能说明为中文；完整英文译本位于 `docs/SKILL.en.md`，两者保持同步更新。

### 4. 图标要求

- 格式：PNG（或 JPEG）；尺寸 **512×512**；大小 **≤ 500 KB**（当前 `icon.png` 约 69 KB）。
- 四角圆角透明，主体为蓝紫渐变 + 白色显示器与鼠标指针点击光标。
- 图标由 `tools/make-icon.ps1` 使用 `System.Drawing` 确定性绘制；`com.doubao/assets/icon.b64` 是当前图标文件的 base64 文本表示，GitHub Actions `build-icon.yml` 会自动解码回 `icon.png`。
- 修改图标后请同时更新 `icon.png` 与 `icon.b64`（`make-icon.ps1` 会自动完成）。

### 5. 编码与换行要求（重要）

| 文件 | 编码 | 原因 |
| --- | --- | --- |
| `scripts/dc.ps1`、`scripts/ocr.ps1` | **UTF-8 with BOM** | Windows PowerShell 5.1 无 BOM 时会按系统 ANSI（GBK）读取，导致中文字符串解析错误 |
| `scripts/DesktopControl.cs` | UTF-8（无 BOM 亦可） | `dc.ps1` 编译时传入 `/codepage:65001` |
| `SKILL.md`、`plugin.json`、全部 Markdown | UTF-8 | 平台与 GitHub 标准 |

`.gitattributes` 仅对 `*.png`、`*.jpg` 标记为 binary，不强制转换 PowerShell 脚本的 BOM；请勿在编辑器里去掉两个 `.ps1` 的 BOM（`tools/verify.ps1` 会检查）。

### 6. 上传到豆包（个人插件）

前置：已安装豆包开发工具 `dbx`，并已登录（`dbx auth status` 显示已登录）。

```powershell
cd local-desktop-control
dbx upload --source personal
dbx status --json
```

- 首次上传：创建个人插件，平台分配资源 ID 并自动安装启用；CLI 写回 `project.json` 与 `.dbx/` 基线（均被 `.gitignore` 忽略）。
- 后续上传：基于 `.dbx/` 基线的乐观锁保存新版本；平台分配版本号（本仓库当前对应 **1.0.1**）。
- 常见问题：`dbx upload` 报冲突时先执行 `dbx pull` 并按其提示合并；不要手工修改 `.dbx/` 或 `plugin.json.id`。

### 7. 在豆包中启用

1. 打开豆包工作（PC 端）；
2. 输入框下方点击「技能·插件」/「插件」，选择「本地桌面直控」；或输入 `@` 查找；
3. 新保存的插件不会热加载进旧会话，必要时重新打开窗口或新建会话；
4. 如列表不可见，到插件管理页确认插件已启用。

### 8. 版本管理与发布清单

当前版本：**1.0.1**（引擎内部 `version` 命令返回 `1.0.0`，插件平台版本为 `1.0.1`）。

发布前检查清单：

- [ ] `plugin.json` 名称/简介/展示信息完整，字符数合规
- [ ] `icon.png` 为 512×512、≤500 KB，`icon.b64` 已同步
- [ ] `dc.ps1` / `ocr.ps1` 保留 UTF-8 BOM
- [ ] `tools/verify.ps1` 通过（包含真实编译与 `version` 运行）
- [ ] `SKILL.md` 包含三条执行边界与最新命令参数
- [ ] 中英文文档同步更新，`CHANGELOG.md` 记录变更
- [ ] `dbx upload --source personal` 成功且 `dbx status --json` 显示 `localDirty: false`
- [ ] 在真实桌面按 `docs/TESTING.md` 回归关键路径

### 9. GitHub 仓库与自动化

- **CI（`.github/workflows/ci.yml`）**：在 `windows-latest` 检出仓库并运行 `pwsh tools/verify.ps1`。
- **图标构建（`.github/workflows/build-icon.yml`）**：当 `com.doubao/assets/icon.b64` 或工作流变化时，使用 `base64 -d` 生成 `com.doubao/assets/icon.png` 并通过 `GITHUB_TOKEN`（`contents: write`）提交；提交信息带 `[skip ci]`。
- **发布 Release（人工）**：在 GitHub 仓库页面创建与插件版本对应的标签（如 `v1.0.1`）与 Release，附上 `CHANGELOG.md` 对应段落及 `zip` 包（可通过 `git archive -o local-desktop-control-1.0.1.zip HEAD` 生成）。

### 10. 脱离豆包独立运行

无需上传：克隆仓库后在 PowerShell 中直接调用：

```powershell
$dc = ".\skills\local-desktop-control\scripts\dc.ps1"
& $dc info
```

---

## English

### 1. Doubao Plugin Directory Layout

The repository root is itself a complete Doubao standard-protocol plugin project (besides GitHub-only docs, CI and tools):

```text
local-desktop-control/
├── plugin.json                          # Required: plugin root manifest
├── com.doubao/assets/
│   ├── icon.png                         # 512×512 icon (ready to use)
│   └── icon.b64                         # Lossless base64 copy (decoded to icon.png by CI)
└── skills/
    └── local-desktop-control/
        ├── SKILL.md                     # Required: business skill with frontmatter
        └── scripts/
            ├── dc.ps1                   # Launcher (UTF-8 with BOM)
            ├── DesktopControl.cs        # Engine source (UTF-8, C# 5)
            └── ocr.ps1                  # OCR script (UTF-8 with BOM)
```

- This plugin is **purely local**: there is no `mcp.json`, no remote MCP endpoint and no remote service dependency. The Doubao agent executes the bundled scripts locally in PowerShell following `SKILL.md`.
- `README.md`, `docs/`, `.github/`, `tools/`, `AGENTS.md`, `DESIGN.md`, `LICENSE`, etc. are GitHub repository content and do not affect runtime; the platform reads capabilities from `plugin.json`, `skills/` and `com.doubao/`.

### 2. `plugin.json` Fields

| Field | Current value | Notes |
| --- | --- | --- |
| `$schema` | `https://agent-plugins.org/schemas/1.0.0/plugin.schema.json` | Generic plugin manifest schema |
| `name` | `local-desktop-control` | Stable package id (lowercase, digits, hyphens) |
| `description` | see file | ≤300 characters describing capabilities and trigger scenarios |
| `extensions["com.doubao"].displayName` | `zh`: 本地桌面直控; `en`: Local Desktop Control | Client display name (≤128 chars each) |
| `extensions["com.doubao"].displayDescription` | Chinese + English | Client display description (≤1024 chars each) |
| `extensions["com.doubao"].icon` | `./com.doubao/assets/icon.png` | Icon path relative to package root |
| `extensions["com.doubao"].pluginVisiblePlatforms` | `["pc"]` | Shown on PC only (Windows desktop capability) |

> `project.json` (publication domain PERSONAL, personal resource ID) is account-binding metadata and is **excluded from Git** (see `.gitignore`). After cloning, `dbx upload --source personal` creates/binds a new personal plugin for your own account.

### 3. `SKILL.md` Requirements

- Located at `skills/local-desktop-control/SKILL.md` as a direct child of `skills/`.
- Frontmatter must include `name` (matching the folder), `description` (≤300 chars), `metadata.display_name` and `metadata.display_description`.
- The body must include the three execution boundaries (missing files/paths, missing required parameters, unauthorized connector/MCP) — already present at the end of `SKILL.md`.
- The runtime skill is written in Chinese; the full English translation lives in `docs/SKILL.en.md` and must be kept in sync.

### 4. Icon Requirements

- Format: PNG (or JPEG); size **512×512**; file size **≤ 500 KB** (current `icon.png` is ~69 KB).
- Rounded transparent corners; blue-to-violet gradient with a white monitor and click cursor.
- `tools/make-icon.ps1` draws the icon deterministically with `System.Drawing`; `com.doubao/assets/icon.b64` is the lossless base64 text of the icon and GitHub Actions `build-icon.yml` decodes it back to `icon.png`.
- After changing the icon, update both `icon.png` and `icon.b64` (`make-icon.ps1` does both).

### 5. Encoding & Line Endings (Important)

| File | Encoding | Reason |
| --- | --- | --- |
| `scripts/dc.ps1`, `scripts/ocr.ps1` | **UTF-8 with BOM** | Windows PowerShell 5.1 falls back to the ANSI (GBK) code page without a BOM and mis-parses Chinese strings |
| `scripts/DesktopControl.cs` | UTF-8 (BOM optional) | Compiled with `/codepage:65001` by `dc.ps1` |
| `SKILL.md`, `plugin.json`, all Markdown | UTF-8 | Platform and GitHub standard |

`.gitattributes` marks only `*.png` / `*.jpg` as binary and does not alter BOMs on PowerShell scripts. Never strip the BOM from the two `.ps1` files (`tools/verify.ps1` checks it).

### 6. Uploading to Doubao (Personal Plugin)

Prerequisite: the Doubao developer CLI `dbx` is installed and signed in (`dbx auth status`).

```powershell
cd local-desktop-control
dbx upload --source personal
dbx status --json
```

- First upload: creates the personal plugin, assigns a resource ID, installs and enables it; the CLI writes `project.json` and the `.dbx/` baseline (both git-ignored).
- Later uploads: optimistic-lock saves based on the `.dbx/` baseline; the platform assigns version numbers (this repository currently corresponds to **1.0.1**).
- If `dbx upload` reports a conflict, run `dbx pull` and merge as instructed; never edit `.dbx/` or `plugin.json.id` manually.

### 7. Enabling in Doubao

1. Open Doubao Work (PC client);
2. Below the input box click “技能·插件” / “插件” and select “本地桌面直控”; or type `@` to search;
3. Newly saved plugins are not hot-loaded into existing sessions — reopen the window or start a new session if needed;
4. If the plugin is not listed, check the plugin management page that it is enabled.

### 8. Versioning & Release Checklist

Current version: **1.0.1** (`version` returns engine version `1.0.0`; the Doubao platform version is `1.0.1`).

Pre-release checklist:

- [ ] `plugin.json` name/description/display metadata complete and within limits
- [ ] `icon.png` is 512×512, ≤500 KB and `icon.b64` is in sync
- [ ] `dc.ps1` / `ocr.ps1` keep the UTF-8 BOM
- [ ] `tools/verify.ps1` passes (real compile + `version` run)
- [ ] `SKILL.md` contains the three execution boundaries and up-to-date options
- [ ] Chinese and English docs updated; `CHANGELOG.md` records changes
- [ ] `dbx upload --source personal` succeeds and `dbx status --json` shows `localDirty: false`
- [ ] Key paths re-tested on a real desktop per `docs/TESTING.md`

### 9. GitHub Repository & Automation

- **CI (`.github/workflows/ci.yml`)**: checks out the repo on `windows-latest` and runs `pwsh tools/verify.ps1`.
- **Icon build (`.github/workflows/build-icon.yml`)**: when `com.doubao/assets/icon.b64` or the workflow changes, decodes `icon.png` via `base64 -d` and commits it using `GITHUB_TOKEN` (`contents: write`); the commit message includes `[skip ci]`.
- **Release (manual)**: create a tag matching the plugin version (e.g., `v1.0.1`) and a GitHub Release with the matching `CHANGELOG.md` section plus a zip (`git archive -o local-desktop-control-1.0.1.zip HEAD`).

### 10. Running Standalone (Without Doubao)

No upload needed — clone the repo and call the launcher directly from PowerShell:

```powershell
$dc = ".\skills\local-desktop-control\scripts\dc.ps1"
& $dc info
```