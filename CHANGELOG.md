# 更新日志 / Changelog

本文件记录「本地桌面直控」的所有重要变更，中英双语同步维护。
All notable changes to Local Desktop Control are documented here in both Chinese and English.

格式参考 [Keep a Changelog](https://keepachangelog.com/zh-CN/1.1.0/)，版本号遵循豆包个人插件版本号；引擎内部 `version` 命令当前返回 `1.0.0`。
Format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Version numbers follow the Doubao personal plugin version; the engine's internal `version` command reports `1.0.0`.

---

## [1.0.1] - 2026-12-24

### 新增 / Added

- **GitHub 开源仓库发布**：完整插件源码、图标、工具脚本与 CI 工作流。
  **GitHub repository release**: complete plugin source, icon, tooling scripts and CI workflows.
- **完整中英双语文档**：`README.md`、`docs/COMMAND_REFERENCE.md`、`docs/ARCHITECTURE.md`、`docs/USAGE_EXAMPLES.md`、`docs/FAQ.md`、`docs/PACKAGING.md`、`docs/TESTING.md`、`docs/SKILL.en.md`、`SECURITY.md`、`CONTRIBUTING.md`、`CHANGELOG.md`、`AGENTS.md`、`DESIGN.md`。
  **Full bilingual documentation**: README, command reference, architecture, usage examples, FAQ, packaging guide, testing matrix, English skill translation, security, contributing, changelog, agent guide and design notes.
- **图标可复现管线**：`com.doubao/assets/icon.b64` + `.github/workflows/build-icon.yml` 自动解码生成 `icon.png`；`tools/make-icon.ps1` 可从代码重新绘制图标。
  **Reproducible icon pipeline**: `icon.b64` is decoded into `icon.png` by the build-icon workflow; `make-icon.ps1` redraws the icon from code.
- **仓库自检与 CI**：`tools/verify.ps1` 校验清单、技能说明、脚本 BOM、图标尺寸，并真实编译运行引擎；`.github/workflows/ci.yml` 在 `windows-latest` 上执行。
  **Repository self-check & CI**: `tools/verify.ps1` validates the manifest, skill, script BOMs and icon size, then really compiles and runs the engine; `ci.yml` runs it on `windows-latest`.
- **库内文档与模板**：Issue 模板（Bug / Feature）、Pull Request 模板、`.editorconfig`、`.gitattributes`、`.gitignore`。
  **Repository templates & config**: bug/feature issue templates, PR template, `.editorconfig`, `.gitattributes`, `.gitignore`.
- **技能说明补充**：当 `dc.ps1` 缺失时提示用户重新启用/更新插件的安全兜底说明。
  **Skill note**: guidance to ask the user to re-enable/update the plugin when `dc.ps1` is missing.

### 变更 / Changed

- 插件展示简介、根描述与 README 统一为中英双语风格；运行时技能说明保持中文并补充英文完整译本（`docs/SKILL.en.md`）。
  Unified bilingual presentation of plugin descriptions and README; the runtime skill remains Chinese with a complete English translation under `docs/SKILL.en.md`.
- 引擎无运行时变更（与 2026-12-22 实测版本一致）。
  No runtime changes to the engine (identical to the build verified on 2026-12-22).

### 修复 / Fixed

- 无（1.0.1 为文档与发布版本）。
  None (1.0.1 is a documentation and release version).

---

## [1.0.0] - 2026-12-22

### 新增 / Added

- **豆包标准协议插件**：`plugin.json`、`com.doubao/assets/icon.png`、`skills/local-desktop-control/SKILL.md`。
  **Doubao standard-protocol plugin**: manifest, 512×512 icon and runtime skill.
- **本地桌面控制引擎 `dc`**（`DesktopControl.cs`，单文件 C# 5，约 145 KB）：
  **Local desktop control engine `dc`** (single-file C# 5, ~145 KB):
  - `info` / `screenshot`（全屏、显示器、区域、窗口 `PrintWindow`、缩放、PNG/JPG） / `info` and screenshots (full screen, monitor, region, window `PrintWindow`, scaling, PNG/JPG)
  - `pixel`、`wait`（毫秒 / 窗口 / 像素颜色） / pixel read and wait (ms / window / pixel color)
  - `windows`、`window`（activate / minimize / maximize / restore / move / close / state） / window enumeration and management
  - `uia tree` / `uia click` / `uia set` / `uia focus` / `uia text`（Invoke、Toggle、SelectionItem、ExpandCollapse、LegacyIAccessible、ValuePattern、TextPattern、歧义候选保护） / UI Automation tree, actions, values, focus, text reading and ambiguity guards
  - `mouse`（move / click / doubleclick / rightclick / middleclick / down / up / drag / scroll / position，类人缓动与 `--instant`） / mouse commands with eased motion and instant mode
  - `key`（press / type / down / up；Unicode 文本注入、粘贴模式与剪贴板恢复、全键位表） / keyboard combos, Unicode typing, paste mode, key down/up
  - `clipboard`（text / image / files） / clipboard text/image/files
  - `ocr`（Windows.Media.Ocr，区域裁剪、`--upscale` 小字增强、坐标自动映射） / Windows OCR with region cropping, upscaling and coordinate mapping
  - `app list` / `app launch`、`process list` / app scan & launch, process list
  - `batch --file`（单进程顺序执行、`failed_index`、`--continue-on-error`） / batch execution from JSON files
  - 前台窗口强校验 `--fg-title` / `--fg-hwnd` / `--fg-process`、越界拦截、激活失败中止、结构化错误码 / foreground guards, bounds checks, abort on activation failure, structured error codes
- **启动器 `dc.ps1`**：按源码哈希缓存编译 exe，Windows PowerShell 5.1 与 PowerShell 7 均可直接调用。
  **Launcher `dc.ps1`**: hash-keyed compile cache, works on Windows PowerShell 5.1 and PowerShell 7.
- **OCR 脚本 `ocr.ps1`**：WinRT 异步封装，UTF-8 JSON 输出。
  **OCR bridge `ocr.ps1`**: WinRT async wrapper with UTF-8 JSON output.
- **全功能实测**：47 项测试覆盖全部命令、错误路径与首次编译缓存，详见 `docs/TESTING.md`。
  **Full functional verification**: 47 test cases covering every command, error path and first-run compilation, documented in `docs/TESTING.md`.
- **个人插件上传**：豆包个人插件版本 1.0.0（资源 ID 534114818306）保存并自动启用。
  **Personal plugin upload**: saved and auto-enabled as personal plugin version 1.0.0.

---

## 版本对应关系 / Version Mapping

| 仓库/插件版本 / Repo & plugin version | 引擎内部版本 / Engine `version` | 说明 / Notes |
| --- | --- | --- |
| 1.0.0 | 1.0.0 | 初始发布 / Initial release |
| 1.0.1 | 1.0.0 | 完整中英双语文档、CI、GitHub 发布 / Bilingual docs, CI, GitHub release |