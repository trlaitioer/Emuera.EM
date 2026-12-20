# AGENTS.md

## 项目入口

- 仓库布局与构建见 [README.md](README.md)，测试见 [Emuera.Tests/README.md](Emuera.Tests/README.md)。
- 代码风格、文档规范、commit 格式与提交前检查见 [CONTRIBUTING.md](CONTRIBUTING.md)。
- 处理 GitHub Issues 时查阅[议题规范](docs/issue-tracker.md)。
- 查阅或维护规格、设计决策和长期文档时参考[文档索引](docs/README.md)。

## 工作范围

- 默认不修改或 review `EmueraPluginExample/`。
- 临时产物放 `.temp/`。
- 涉及兼容性变化、架构调整、重大行为变更或需要用户取舍时，先提交方案并等待确认。

## Git

- 修改前检查当前分支和工作区状态，保留用户已有改动。
- 默认在当前分支继续。需要推送时，使用基于 `develop` 的工作分支。
- 仅在用户明确要求时执行 pull、commit、push 或合入 `develop`。

## 验证

- 修改 `Emuera/` 下的 C# 代码后，构建并运行测试。
- 修改 `Emuera.Tests/` 或影响被测行为时，运行测试。
- 测试工程不在解决方案内，常规构建与测试使用 `Debug-NAudio` 和 `x64`。
- 验证失败时，诊断并修复本次改动引入的问题，重新验证。涉及既有问题、超出任务范围或需要调整预期行为时，征求用户意见。
- 完成时说明验证结果，以及未验证的内容和原因。
