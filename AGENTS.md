# AGENTS.md — 面向 AI 编码 Agent 的仓库指南 / Guide for AI Coding Agents

> [简体中文](#简体中文) · [English](#english)

---

## 简体中文

本文件供 AI 编码 Agent（如豆包、Copilot、Claude 等）在本仓库工作时参考。

### 仓库性质

- 这是一个 **豆包标准协议插件** 工程，同时包含 GitHub 文档、CI 与工具脚本。
- 运行时能力位于 `plugin.json`、`skills/local-desktop-control/SKILL.md` 与 `skills/local-desktop-control/scripts/`。
- `skills/local-desktop-control/scripts/DesktopControl.cs` 是核心引擎，约 3000+ 行、C# 5 兼容；修改前先读 [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) 与 [docs/COMMAND_REFERENCE.md](docs/COMMAND_REFERENCE.md)。

### 修改前必读

1. `README.md`、`docs/COMMAND_REFERENCE.md`、`docs/ARCHITECTURE.md`（当前行为与设计约束）。
2. `skills/local-desktop-control/SKILL.md`（运行时对 Agent 的硬性规范）。
3. `docs/PACKAGING.md`（编码、图标、打包与版本要求）。

### 硬性约束

- **C# 5 语法**：禁止 `$""` 字符串插值、`?.`、`out var`、表达式体成员、局部函数、模式匹配、元组、`nameof` 等现代语法，因为部署环境使用 .NET Framework 4.x 自带 `csc.exe`。
- **零外部依赖**：不添加 NuGet 包、不引入网络调用、遥测、注册表写入、服务或驱动。
- **PowerShell 编码**：`dc.ps1` 与 `ocr.ps1` 必须保留 **UTF-8 with BOM**；新增 `.ps1` 同样如此，并兼容 Windows PowerShell 5.1 语法。
- **JSON 输出契约**：所有命令输出单行 UTF-8 JSON；成功 `ok:true`，失败抛 `CliException`（可带 `code` 与 `Data` 字段）。
- **输入安全**：任何鼠标/键盘或 UIA 鼠标回退路径都必须支持并尊重 `--fg-title/--fg-hwnd/--fg-process`（调用 `EnsureForeground(a)`）。
- **不猜测歧义**：多元素/多应用匹配必须返回 `candidates[]` 与错误码，不得自动选第一个。
- **中英双语同步**：所有面向用户的文档（README、docs、CHANGELOG、Issue 模板等）必须中英双语、内容等价。
- **不要提交** `project.json`、`.dbx/`、`.agents/`、`node_modules/`、临时截图或任何凭据。

### 修改后必须执行

```powershell
pwsh -NoProfile -File tools\verify.ps1
```

该脚本会检查清单、技能说明、脚本 BOM、图标尺寸，并实际调用 `csc.exe` 编译引擎、运行 `version` 命令。若修改了命令参数或行为，还需：

1. 更新 `skills/local-desktop-control/SKILL.md` 与 `docs/SKILL.en.md`；
2. 更新 `docs/COMMAND_REFERENCE.md`、`docs/USAGE_EXAMPLES.md`、`docs/FAQ.md`（涉及处）；
3. 更新 `docs/TESTING.md` 的测试矩阵并在真实 Windows 桌面回归；
4. 更新 `CHANGELOG.md`；
5. 如涉及图标：运行 `tools/make-icon.ps1`，同步提交 `icon.png` 与 `icon.b64`。

### 常用命令

```powershell
$dc = ".\skills\local-desktop-control\scripts\dc.ps1"
& $dc help
& $dc version
& $dc info
pwsh -NoProfile -File tools\verify.ps1
```

### 提交规范

使用 Conventional Commits（`feat:`、`fix:`、`docs:`、`ci:`、`chore:`），中英文均可，保持主题 ≤72 字符。不要重写或删除他人的历史提交。

---

## English

This file guides AI coding agents (Doubao, Copilot, Claude, etc.) working in this repository.

### Repository Overview

- This is a **Doubao standard-protocol plugin** project that also ships GitHub documentation, CI and tooling.
- Runtime capabilities live in `plugin.json`, `skills/local-desktop-control/SKILL.md` and `skills/local-desktop-control/scripts/`.
- `skills/local-desktop-control/scripts/DesktopControl.cs` is the core engine (~3000+ lines, C# 5 compatible). Read [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) and [docs/COMMAND_REFERENCE.md](docs/COMMAND_REFERENCE.md) before editing.

### Read Before Editing

1. `README.md`, `docs/COMMAND_REFERENCE.md`, `docs/ARCHITECTURE.md` (current behavior and constraints).
2. `skills/local-desktop-control/SKILL.md` (hard rules for the runtime agent).
3. `docs/PACKAGING.md` (encoding, icon, packaging and versioning requirements).

### Hard Constraints

- **C# 5 syntax**: no interpolated strings, `?.`, `out var`, expression-bodied members, local functions, pattern matching, tuples or `nameof` — the deployment uses the in-box .NET Framework 4.x `csc.exe`.
- **Zero external dependencies**: no NuGet packages, no network calls, telemetry, registry writes, services or drivers.
- **PowerShell encoding**: `dc.ps1` and `ocr.ps1` must keep a **UTF-8 BOM**; any new `.ps1` must too, and stay compatible with Windows PowerShell 5.1.
- **JSON output contract**: every command prints one line of UTF-8 JSON; `ok:true` on success; failures throw `CliException` with optional `code` and `Data`.
- **Input safety**: every mouse/keyboard path and the UIA mouse fallback must honor `--fg-title/--fg-hwnd/--fg-process` via `EnsureForeground(a)`.
- **Never guess**: multiple element/app matches must return `candidates[]` with error codes instead of picking one.
- **Bilingual sync**: all user-facing documentation (README, docs, CHANGELOG, issue templates, etc.) must be bilingual with equivalent content.
- **Never commit** `project.json`, `.dbx/`, `.agents/`, `node_modules/`, temporary screenshots or any credentials.

### Required Checks After Changes

```powershell
pwsh -NoProfile -File tools\verify.ps1
```

It validates the manifest, skill, script BOMs, icon size, then really compiles the engine with `csc.exe` and runs `version`. If you changed behavior or options, also:

1. Update `skills/local-desktop-control/SKILL.md` and `docs/SKILL.en.md`;
2. Update `docs/COMMAND_REFERENCE.md`, `docs/USAGE_EXAMPLES.md` and `docs/FAQ.md` where affected;
3. Update the test matrix in `docs/TESTING.md` and re-test on a real Windows desktop;
4. Update `CHANGELOG.md`;
5. For icon changes, run `tools/make-icon.ps1` and commit both `icon.png` and `icon.b64`.

### Common Commands

```powershell
$dc = ".\skills\local-desktop-control\scripts\dc.ps1"
& $dc help
& $dc version
& $dc info
pwsh -NoProfile -File tools\verify.ps1
```

### Commit Style

Use Conventional Commits (`feat:`, `fix:`, `docs:`, `ci:`, `chore:`) in Chinese or English, subject ≤72 characters. Never rewrite or delete others' history.