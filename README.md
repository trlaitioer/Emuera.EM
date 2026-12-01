# Emuera.EM

Emuera 是 eramaker 的 C# 模拟器，本质是一个 **eraBasic 语言解释器 + 游戏本体**：游戏由 `csv/`（数据）与 `erb/`（脚本）目录构成，Emuera 负责解析并运行它们

本仓库是 [EM](https://gitlab.com/EvilMask/emuera.em) 的 fork，在 EM 基础上继续做现代化改造与重构

`master` 保持与上游同步，改动集中在 `develop`，不推送到上游

## 平台

- Windows only（WinForms 桌面程序），目标框架 `net10.0-windows`，平台 `x64` / `x86`
- 版本号见 `Emuera/Emuera.csproj` 的 `InformationalVersion`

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

两种声音后端互斥，配置的差别只在这里：

| 配置 | 声音后端 | 构建方式 |
| --- | --- | --- |
| `Debug` / `Release` | WMP（`Runtime/Utils/Sound.WMP.cs`） | 需 Visual Studio 的 MSBuild（COM 引用） |
| `Debug-NAudio` / `Release-NAudio` | NAudio（`Runtime/Utils/Sound.NAudio.cs`） | `dotnet build` 可用 |

```bash
dotnet build Emuera.sln -c Debug-NAudio -p:Platform=x64
```

尽量显式指定 `-p:Platform` 以保证 `libwebp` 可用

## 测试

具体信息见 [Emuera.Tests/README.md](Emuera.Tests/README.md)

## CI

- [PR CI](.github/workflows/pr-ci.yaml) 针对目标分支为 `develop` 的 PR 运行。`lint` 使用 [`.python-version`](.python-version) 指定的 Python 版本，对已跟踪文件运行 Ruff lint 和格式检查、YAML 语法检查，以及文件编码检查。`pr-validate` 在 `ja-JP`、`zh-CN`、`en-US` 用户区域设置下分别运行 x64 的 NAudio 测试和 WMP 构建。
  `csharp-format` 检查 `Emuera/` 中已跟踪的手写 C# 文件的空白格式。
- [Build and Release](.github/workflows/dotnet-build.yaml) 在推送标签时触发，也可手动运行。在上述三种用户区域和 `zh-TW` 下的 NAudio 测试全部通过后，使用 MSBuild 生成 x64 的 WMP 和 NAudio 发布文件。在标签上运行时，构建前校验标签是否与从 `InformationalVersion` 派生的版本号一致，构建后将两个 ZIP 包及其 SHA-256 校验文件上传到 GitHub Release。

## 贡献

代码风格见 [CONTRIBUTING.md](CONTRIBUTING.md)

文档分层与索引见 [docs/README.md](docs/README.md)

## LICENSE

见 [Emuera.LICENSE.txt](Readme/License/Emuera.LICENSE.txt)、[私家改造版Emuera_readme.txt](Readme/私家改造版Emuera_readme.txt)

`libwebp` 见 [LibWebp.LICENSE.txt](Readme/License/LibWebp.LICENSE.txt)
