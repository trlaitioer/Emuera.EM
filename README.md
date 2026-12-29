# Emuera.EM

Emuera 是 eramaker 的 C# 模拟器，本质是一个 **eraBasic 语言解释器 + 游戏运行环境（引擎）**：游戏由 `csv/`（数据）与 `erb/`（脚本）目录构成，Emuera 负责解析并运行它们。

本仓库是 [EM](https://gitlab.com/EvilMask/emuera.em) 的 fork，在 EM 基础上继续做现代化改造与重构。

`master` 保持与上游同步，改动集中在 `develop`，不推送到上游。

## 平台

- Windows only（WinForms 桌面程序），目标框架 `net10.0-windows`，平台 `x64` / `x86`。
- 产品版本见 [Emuera.csproj](Emuera/Emuera.csproj) 的 `InformationalVersion`，`AssemblyVersion` 和 `FileVersion` 均固定为 `1.824.0.0`。

## 仓库布局

| 路径 | 内容 |
| --- | --- |
| `Emuera.sln`（根目录） | 解决方案 = `Emuera/` + `EmueraPluginExample/` |
| `Emuera/` | 解释器本体：`Runtime/Script/`（词法/句法/执行）、`Runtime/Script/Data/`（运行时数据）、`Runtime/Config/`（配置）、`UI/`（WinForms 界面） |
| `Emuera.Tests/` | xUnit 单元测试工程，不在解决方案内 |
| `EmueraPluginExample/` | 插件 API 示例 |
| `docs/` | 长期参考文档，索引见 [docs/README.md](docs/README.md) |
| `scripts/` | 文档生成、源码审计和贡献工具 |
| `Readme/` | 上游各版本的 readme 与 changelog，以及许可文件。readme 与 changelog 长期未更新且混有其他改版，以当前代码为准 |

工作项与验收在 GitHub Issues，见[议题规范](docs/issue-tracker.md)。

## 构建

本地构建和 CI 的 .NET SDK 版本由 [`global.json`](global.json) 指定，允许同一 SDK feature band 内更新补丁。

两种声音后端互斥，对应配置主要差别在这里（NAudio 配置还会为产品版本追加 `NAudio` 后缀）：

| 配置 | 声音后端 | 构建方式 |
| --- | --- | --- |
| `Debug` / `Release` | WMP（`Runtime/Utils/Sound.WMP.cs`） | 需 Visual Studio 的 MSBuild（COM 引用） |
| `Debug-NAudio` / `Release-NAudio` | NAudio（`Runtime/Utils/Sound.NAudio.cs`） | `dotnet build` 可用 |

```bash
dotnet build Emuera.sln -c Debug-NAudio -p:Platform=x64
```

尽量显式指定 `-p:Platform` 以保证 `libwebp` 可用。

## 测试

具体信息见 [Emuera.Tests/README.md](Emuera.Tests/README.md)。

## CI

[PR CI](.github/workflows/pr-ci.yaml) 针对目标分支为 `develop` 的 PR 运行。`changes` 检查整个 PR 的变更范围，`lint` 始终运行。若改动仅涉及 `docs/**`、`Readme/**`、`.github/ISSUE_TEMPLATE/**`、根目录的 `README.md`、`CONTRIBUTING.md` 或 `AGENTS.md`，则跳过以下三个 Windows 任务。

- `csharp-format` 检查 `Emuera/` 中已跟踪的手写 C# 文件的空白格式。
- `test-naudio` 在 `ja-JP`、`zh-CN`、`en-US` 用户区域设置下分别运行 x64 的 NAudio 测试。
- `build-wmp` 使用 MSBuild 构建一次 x64 的 WMP Release。

`lint` 通过 `pre-commit` 对已跟踪文件运行 Ruff 检查与格式化、YAML/XML 语法校验、行尾空白、UTF-8 BOM 清理及路径/密钥等通用检查（跳过合并冲突与大文件钩子，完整清单见 [CONTRIBUTING.md](CONTRIBUTING.md#提交前检查)）。汇总检查 `ci-pass` 要求 `changes` 和 `lint` 成功，仅允许纯文档 PR 跳过 Windows 任务。

[Build and Release](.github/workflows/dotnet-build.yaml) 支持标签推送、手动运行和定时 Nightly。工作流先检查版本和发布标签，再在上述三种用户区域和 `zh-TW` 下运行 NAudio 测试。测试全部通过后，`package` 使用 MSBuild 生成 x64 的 WMP 和 NAudio 发布文件。

在分支上手动运行时，可从 Actions 运行页面的 Artifacts 下载 `Emuera-win-x64-<运行尝试次数>`，其中包含两个 ZIP 包及其 SHA-256 校验文件。只有正式标签和 Nightly 会运行具有仓库写权限的 `release` 任务，将这四个文件上传到 GitHub Release。

正式发布时，在上游版本后追加 `+TRvN`，例如 `1.824+v24+EMv18+EEv57+TRv1`。合并上游时更新前缀，`TRvN` 按本仓库的正式发布顺序递增，上游版本变化时继续计数。发布标签须与项目文件中的 `InformationalVersion` 完全一致。发布标题保留完整版本，附件名用 `-` 分隔版本各段，便于下载后直接校验。

Nightly 每天北京时间 03:17 检查 `develop` 的最新提交。已有同一完整 SHA 的定时运行记录时跳过，失败的 Nightly 也不会重试。成功时以 `nightly.日期+短SHA`（例如 `nightly.20261207+1cc6f909f5bb`）作为预发布标签并追加到产品版本，包名仍按前述规则将 `+` 替换为 `-`。

## 贡献

代码风格见 [CONTRIBUTING.md](CONTRIBUTING.md)。

文档分层与索引见 [docs/README.md](docs/README.md)。

## LICENSE

见 [Emuera.LICENSE.txt](Readme/License/Emuera.LICENSE.txt)、[私家改造版Emuera_readme.txt](Readme/私家改造版Emuera_readme.txt)。

`libwebp` 见 [LibWebp.LICENSE.txt](Readme/License/LibWebp.LICENSE.txt)。
