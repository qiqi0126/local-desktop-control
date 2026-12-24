# 贡献指南 / Contributing

> [简体中文](#简体中文) · [English](#english)

感谢你愿意改进「本地桌面直控」！ / Thank you for improving Local Desktop Control!

---

## 简体中文

### 行为准则

- 尊重所有贡献者，保持专业、友善的沟通。
- 不提交针对特定用户、地区或群体的攻击性内容。
- 不提交凭据、个人数据、未脱敏截图或未经授权的第三方代码。

### 报告问题

- 使用 GitHub Issue 模板（Bug report / Feature request）。
- Bug 报告请包含：Windows 版本、PowerShell 版本、显示分辨率与 DPI、相关命令与**脱敏后的** JSON 输出、复现步骤、期望结果与实际结果。
- 安全漏洞不要公开提交 Issue，请按 [SECURITY.md](SECURITY.md) 使用 GitHub 私密漏洞报告。

### 开发流程

1. Fork 仓库并创建分支：`feat/xxx`、`fix/xxx`、`docs/xxx`、`chore/xxx`。
2. 本地修改并运行自检：

   ```powershell
   pwsh -NoProfile -File tools\verify.ps1
   ```

   需要 Windows 环境（编译引擎、读取图标尺寸）。
3. 如在真实桌面上验证了交互行为，请更新 `docs/TESTING.md` 的测试矩阵。
4. 提交 Pull Request，填写模板中的检查清单。

### 代码规范

- **C#**：保持 C# 5 语法兼容（系统自带 `csc.exe` 4.x 不支持 `$""`、`?.`、`out var`、表达式体成员等）。所有新命令必须：
  - 通过 `CliException` 返回带可选 `code` 的结构化错误；
  - 输出可序列化的 `Dictionary<string,object>`；
  - 涉及鼠标/键盘/UIA 鼠标回退时调用 `EnsureForeground(a)`；
  - 不引入外部 NuGet/网络依赖。
- **PowerShell**：`dc.ps1` 与 `ocr.ps1` 必须保存为 **UTF-8 with BOM**；兼容 Windows PowerShell 5.1 语法；不要使用仅 PowerShell 7 可用的语法。
- **Markdown**：遵循 [DESIGN.md](DESIGN.md) 的命名与风格；中文与英文内容保持同步。
- **提交信息**：推荐 [Conventional Commits](https://www.conventionalcommits.org/zh-hans/v1.0.0/)：
  - `feat: ...` 新功能
  - `fix: ...` 修复
  - `docs: ...` 文档
  - `ci: ...` 工作流
  - `chore: ...` 杂项

### 文档要求

所有面向用户的文档必须**中英双语**：中文在前、英文在后，内容等价。修改命令参数时，至少同步更新：

- `skills/local-desktop-control/SKILL.md`（运行时中文）
- `docs/SKILL.en.md`（英文译本）
- `docs/COMMAND_REFERENCE.md`
- `README.md` 的命令表（如涉及）
- `CHANGELOG.md`

### 安全贡献

- 不引入网络请求、遥测、自动更新、注册表写入或绕过权限边界的逻辑。
- 任何会导致未经用户确认的操作（如自动提权、强制结束进程）的 PR 将被拒绝。
- 测试时不要操作他人的窗口或未保存的数据。

### License

提交贡献即表示你同意以 [MIT License](LICENSE) 授权你的贡献。

---

## English

### Code of Conduct

- Respect all contributors and communicate professionally and kindly.
- Do not submit offensive content targeting any user, region or group.
- Never commit credentials, personal data, unredacted screenshots or unauthorized third-party code.

### Reporting Issues

- Use the GitHub Issue templates (Bug report / Feature request).
- Bug reports should include: Windows version, PowerShell version, display resolution and DPI, the commands used, **redacted** JSON output, reproduction steps, expected and actual results.
- Do not report security vulnerabilities in public issues; follow [SECURITY.md](SECURITY.md) and use GitHub private vulnerability reporting.

### Development Workflow

1. Fork the repository and create a branch: `feat/xxx`, `fix/xxx`, `docs/xxx` or `chore/xxx`.
2. Make changes locally and run the self-check:

   ```powershell
   pwsh -NoProfile -File tools\verify.ps1
   ```

   A Windows environment is required (compiling the engine and measuring the icon).
3. If you verified interactive behavior on a real desktop, update the test matrix in `docs/TESTING.md`.
4. Open a Pull Request and complete the checklist in the template.

### Code Style

- **C#**: stay compatible with C# 5 (the in-box `csc.exe` 4.x has no interpolated strings, `?.`, `out var`, expression-bodied members, etc.). Every new command must:
  - return structured errors through `CliException` with an optional `code`;
  - emit serializable `Dictionary<string,object>`;
  - call `EnsureForeground(a)` wherever mouse/keyboard or the UIA mouse fallback is used;
  - introduce no external NuGet or network dependencies.
- **PowerShell**: `dc.ps1` and `ocr.ps1` must be saved as **UTF-8 with BOM**, stay compatible with Windows PowerShell 5.1 syntax, and avoid PowerShell 7–only features.
- **Markdown**: follow the naming and style rules in [DESIGN.md](DESIGN.md); keep Chinese and English content equivalent.
- **Commit messages**: [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/) are recommended:
  - `feat: ...` new capability
  - `fix: ...` bug fix
  - `docs: ...` documentation
  - `ci: ...` workflows
  - `chore: ...` maintenance

### Documentation Requirements

All user-facing documentation must be **bilingual (Chinese first, English second, equivalent content)**. When changing command options, update at least:

- `skills/local-desktop-control/SKILL.md` (Chinese runtime skill)
- `docs/SKILL.en.md` (English translation)
- `docs/COMMAND_REFERENCE.md`
- the command table in `README.md` (if applicable)
- `CHANGELOG.md`

### Security Contributions

- No network requests, telemetry, auto-updaters, registry writes or permission-boundary bypasses.
- PRs that cause actions without user intent (auto-elevation, force-killing processes, etc.) will be rejected.
- Never touch other people's windows or unsaved data while testing.

### License

By contributing, you agree that your contributions are licensed under the [MIT License](LICENSE).