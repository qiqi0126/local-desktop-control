# DESIGN.md — 视觉与文档设计规范 / Visual & Documentation Design

> [简体中文](#简体中文) · [English](#english)

---

## 简体中文

### 1. 品牌与命名

| 项目 | 规范 |
| --- | --- |
| 英文包名 / 仓库名 | `local-desktop-control` |
| 中文展示名 | 本地桌面直控 |
| 英文展示名 | Local Desktop Control |
| 引擎名 | `dc`（启动器 `dc.ps1`，缓存 exe `dc-<hash>.exe`） |
| 技能目录 | `skills/local-desktop-control/` |
| 一句话定位 | 让豆包直接操控当前这台 Windows 电脑的真实桌面，无需虚拟电脑或云电脑。 |

### 2. 图标设计

- 文件：`com.doubao/assets/icon.png`（512×512，PNG，≤500 KB），无损文本备份 `icon.b64`，生成脚本 `tools/make-icon.ps1`。
- 造型：圆角正方形（半径 104/512）蓝紫对角渐变背景；细网格与柔光圆；白色显示器轮廓 + 支架；屏幕内白色鼠标指针带深靛描边与点击涟漪。
- 配色：

| 用途 | 色值 |
| --- | --- |
| 品牌主蓝 | `#2563EB` |
| 品牌主紫 | `#7C3AED` |
| 指针描边深靛 | `#312E81` |
| 点缀青 | `#7DF9FF` |
| 纯白前景 | `#FFFFFF` |
| 页面浅底（文档/图示） | `#F8FAFC` / `#EEF2FF` |
| 安全提示条（架构图） | `#FEF3C7` / `#F59E0B` / `#78350F` |

- 架构图 `docs/assets/architecture.svg` 使用同一套渐变与配色，字体栈 `Segoe UI, Microsoft YaHei, Arial, sans-serif`。

### 3. 文档风格

- **双语结构**：每篇文档顶部提供 `简体中文 · English` 导航；中文在前、英文在后，内容等价，不做删减式摘要。
- **标题**：`# 中文标题 / English Title`；二级标题用 `## 简体中文` 与 `## English`。
- **命令与代码**：使用围栏代码块并标注语言（`powershell`、`json`、`yaml`、`csharp`、`bash`）；命令统一通过 `$dc` 启动器调用。
- **表格**：用于参数、返回字段、错误码与测试矩阵；列标题保持 `项目 / Item` 或 `选项 / Option` 形式。
- **术语统一**：
  - “本地桌面直控”不加引号时指插件名称；命令名用反引号包裹。
  - 坐标统一说明为“物理像素 / physical pixels”。
  - 路径使用仓库相对路径（`skills/local-desktop-control/scripts/dc.ps1`）。
- **不使用 emoji 作为结构标记**；少量用于强调时可以接受，但标题保持纯文本。

### 4. 插件展示文案

- `displayName.zh`：本地桌面直控
- `displayName.en`：Local Desktop Control
- `displayDescription.zh`：直接操控你当前这台 Windows 电脑的真实桌面：截屏观察、鼠标键盘输入、窗口与 UI 控件精准操作、OCR 找字、剪贴板和应用启动，支持批处理与前台校验，无需虚拟电脑或云电脑。
- `displayDescription.en`：Directly control your real Windows desktop: screenshots, mouse and keyboard input, window management, UI Automation, OCR, clipboard and app launching, with batch execution and foreground guards.

### 5. 仓库约定

- 所有 Markdown 使用 UTF-8（LF 或 CRLF 均可）。
- `dc.ps1`、`ocr.ps1` 保持 UTF-8 **with BOM**。
- 不包含 MCP Apps / 工作台界面；本插件没有前端页面或 UI 主题。

---

## English

### 1. Brand & Naming

| Item | Rule |
| --- | --- |
| Package / repo name | `local-desktop-control` |
| Chinese display name | 本地桌面直控 |
| English display name | Local Desktop Control |
| Engine name | `dc` (launcher `dc.ps1`, cache `dc-<hash>.exe`) |
| Skill folder | `skills/local-desktop-control/` |
| One-line positioning | Let Doubao directly control the real Windows desktop in front of you — no virtual PC, no cloud PC. |

### 2. Icon Design

- Files: `com.doubao/assets/icon.png` (512×512, PNG, ≤500 KB), lossless text backup `icon.b64`, generator `tools/make-icon.ps1`.
- Composition: rounded square (radius 104/512) with a diagonal blue→violet gradient, subtle grid and glow circle, white monitor outline and stand, and a white cursor with deep-indigo stroke plus click ripples inside the screen.
- Palette:

| Usage | Color |
| --- | --- |
| Brand blue | `#2563EB` |
| Brand violet | `#7C3AED` |
| Cursor stroke indigo | `#312E81` |
| Accent cyan | `#7DF9FF` |
| Foreground white | `#FFFFFF` |
| Page tints (docs/diagrams) | `#F8FAFC` / `#EEF2FF` |
| Safety ribbon (architecture) | `#FEF3C7` / `#F59E0B` / `#78350F` |

- The architecture diagram `docs/assets/architecture.svg` shares the same gradients and palette with font stack `Segoe UI, Microsoft YaHei, Arial, sans-serif`.

### 3. Documentation Style

- **Bilingual layout**: every document starts with a `简体中文 · English` navigation line; Chinese comes first, English follows with equivalent content — never a shortened summary.
- **Headings**: `# 中文标题 / English Title`; section headings are `## 简体中文` and `## English`.
- **Commands & code**: fenced code blocks with language tags (`powershell`, `json`, `yaml`, `csharp`, `bash`); examples always call the `$dc` launcher.
- **Tables**: used for options, returned fields, error codes and the test matrix; column headers follow `项目 / Item` or `选项 / Option`.
- **Terminology**:
  - “本地桌面直控” without quotes names the plugin; command names are wrapped in backticks.
  - Coordinates are always described as “物理像素 / physical pixels”.
  - Paths are repository-relative (e.g., `skills/local-desktop-control/scripts/dc.ps1`).
- **No emoji as structural markers**; sparing emphasis is acceptable but headings stay plain text.

### 4. Plugin Display Copy

- `displayName.zh`: 本地桌面直控
- `displayName.en`: Local Desktop Control
- `displayDescription.zh`: 直接操控你当前这台 Windows 电脑的真实桌面：截屏观察、鼠标键盘输入、窗口与 UI 控件精准操作、OCR 找字、剪贴板和应用启动，支持批处理与前台校验，无需虚拟电脑或云电脑。
- `displayDescription.en`: Directly control your real Windows desktop: screenshots, mouse and keyboard input, window management, UI Automation, OCR, clipboard and app launching, with batch execution and foreground guards.

### 5. Repository Conventions

- All Markdown is UTF-8 (LF or CRLF both fine).
- `dc.ps1` and `ocr.ps1` keep **UTF-8 with BOM**.
- There are no MCP Apps or workbench UIs; this plugin ships no frontend pages or UI themes.