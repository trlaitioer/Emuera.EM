# 文档索引

## 按任务查阅

| 任务 | 入口 |
| --- | --- |
| 了解仓库、构建项目或运行测试 | [仓库说明](../README.md)、[测试工程说明](../Emuera.Tests/README.md) |
| 定位引擎模块和执行路径 | [架构概览](architecture.md) |
| 编写或解析 ERB、ERH、CSV 和 ERD | [eraBasic 语法速查](csv-erb-syntax.md) |
| 查询内建函数的签名、返回值和空槽行为 | [注册名索引](builtin-functions.md#注册名索引)、[可留空实参](builtin-functions.md#可留空实参) |
| 准备贡献或处理议题 | [贡献指南](../CONTRIBUTING.md)、[GitHub Issues 使用规范](issue-tracker.md) |
| 更新内建函数说明或运行审计 | [生成文档与审计报告](#生成文档与审计报告) |

## 现行规格

| 规格 | 回答的问题 |
| --- | --- |
| [游戏路径与文件名](specs/paths.md) | 脚本路径相对于哪个目录解析，哪些输入会被拒绝？ |
| [内建函数实参槽](specs/argument-slots.md) | 如何区分缺失、留空和有值，常量折叠会影响哪些读取？ |
| [存档读写、迁移与多实例配置](specs/save-load.md) | 多开时如何保存设置和迁移存档，读写失败时哪些状态可以回滚？ |
| [ERB 重载](specs/erb-reload.md) | 哪些失败可以重试，何时恢复输入，何时必须重启？ |
| [游戏画布](specs/console-rendering.md) | 窗口缩放如何影响坐标、字号、绘制和配置？ |
| [界面语言与脚本处理语言](specs/language-settings.md) | 界面文本、编码、字符串宽度和全半角转换各由什么控制？ |
| [C# 可空引用契约](specs/nullable.md) | 何时允许可空返回值和非空断言？ |

## 架构决策

- [ADR-0001 按需采用 C# 新特性和 .NET API](adr/0001-dotnet-modernization.md)
- [ADR-0002 按游戏目录协调多实例和配置写入](adr/0002-game-instance-lock.md)

## 文档分层

每项规则由一份文档负责维护。其他文档可提供必要的摘要和示例，并链接到完整规则。避免在多处独立维护条件和例外清单。

| 位置 | 负责维护 |
| --- | --- |
| [仓库说明](../README.md) | 项目定位、平台、仓库布局、构建、测试入口、CI 与发布 |
| [贡献指南](../CONTRIBUTING.md) | 风格、编码、引用、commit 规范与提交前检查 |
| [AGENTS.md](../AGENTS.md) | Agent 工作范围、方案确认条件、Git 操作授权、验证和临时文件放置 |
| [议题规范](issue-tracker.md) | Issue 的拆分、状态和关闭条件，Issue、PR 与长期文档的分工 |
| GitHub Issues | 工作范围、进度和验收证据，引用用 `#N` |
| [规格](specs/) | 现行行为、契约和不变量，按模块命名 |
| [架构决策](adr/) | 决策背景、取舍和后果，文件名用 `NNNN-<topic>.md`，引用用 `ADR-NNNN` |
| 其他参考文档 | 架构导航、语法和用法 |

## 生成文档与审计报告

在仓库根目录执行。内建函数的签名来自[注册工厂与规则表](../Emuera/Runtime/Script/Statements/Function/BuiltinMethod/)，说明、空槽语义和补充信息维护在 [builtin-notes.json](../scripts/arg-contract/builtin-notes.json)。修改后运行[生成器](../scripts/arg-contract/builtin-contract.py)，核对自校验输出和[契约表](builtin-functions.md)差异。直接编辑生成文件的内容会在下次生成时被覆盖。

```powershell
python3.14 scripts/arg-contract/builtin-contract.py
git diff -- docs/builtin-functions.md
```

以下工具按需运行。两个实参审计报告写入 `.temp/arg-contract/`，非空断言计数输出到终端。

| 检查内容 | 命令 |
| --- | --- |
| [内建函数实参槽](../scripts/arg-contract/arg-slots.py) | `python3.14 scripts/arg-contract/arg-slots.py` |
| [指令实参](../scripts/arg-contract/instruction-args.py) | `python3.14 scripts/arg-contract/instruction-args.py` |
| [C# 非空断言](../scripts/count-bang-sites.ps1) | `pwsh -File scripts/count-bang-sites.ps1` |

## 历史归档

按完整旧 ID 在[旧 tracker 归档](legacy-tracker.md)中查找原文、承接议题或现行规格。
