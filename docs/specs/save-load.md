# 存档读写、迁移与多实例配置

## 多实例与配置

[GameLock](../../Emuera/Runtime/Config/GameLock.cs) 按游戏根目录协调同一版本的实例。不同游戏目录互不限制。禁用多开时，同一游戏只能启动一个实例。多个实例仍可读写存档、重载脚本和资源，不协调同一存档槽的并发写入。

- 单实例可以保存配置和保存并重启。修改存档目录后，当前实例仍在原目录读写。若新实例需要使用不同目录或检查迁移，须先关闭旧实例，再重试启动。即使同时禁用了多开，仍提供重试或取消。取消启动会保留请求。
- 多开时可查看设置。主配置、JSON 设置、调试配置和按键宏均不可写入。按键宏的权限检查与内存修改在同一临界区内完成，写入文件时再次检查权限。语言和剪贴板菜单也受此限制。窗口尺寸和缩放可以临时调整，恢复单实例后不会自动补写。分析模式下配置只读。
- 恢复单实例后，重新打开设置可编辑磁盘上的最新值。提交时重新检查独占权限和文件内容。配置已变化时重新打开设置，避免旧快照覆盖新内容。菜单和窗口只修改磁盘最新配置中对应的字段。

游戏根目录中的 `.emuera.lock` 可以保留。实例退出时操作系统自动释放文件锁，无需手动清理。[GameStartup](../../Emuera/Runtime/Config/GameStartup.cs) 在同一临界区内核对主配置、校验 JSON、处理迁移并登记实例。启动时若无法核对主配置或获取游戏目录锁，可重试或取消。取消时保留原有存档和迁移状态。设计取舍见 [ADR-0002](../adr/0002-game-instance-lock.md)。

## 旧存档迁移

启用 `UseSaveFolder` 后，[SaveMigration](../../Emuera/Runtime/Config/SaveMigration.cs) 在启动时检查游戏根目录下的 `global.sav` 和 `save*.sav`。首次创建 `sav/`、在设置中重新启用该目录或勾选「下次启动时检查是否迁移旧存档」时才发起检查。已有 `sav/` 且没有迁移请求时直接使用该目录。旧版本遗留在两处的存档可通过设置中的检查选项补迁。

[ConfigData](../../Emuera/Runtime/Config/ConfigData.cs) 在 `emuera.config` 中保存一次性迁移状态。无待办时省略该项。若该项存在但值无法识别，按主配置读取失败处理，禁止使用可能尚未迁完的目录，也禁止用默认状态覆盖该项。

- `Requested` 表示下次启动检查旧存档。拒绝首次迁移或手动检查时的迁移提示会保留原文件，继续使用 `sav/`，以后不再自动询问。
- `Pending` 表示已经同意迁移，在复制前写入。复制失败或拒绝继续恢复时，关闭 `UseSaveFolder` 并保留 `Pending`。关闭期间使用根目录，不询问迁移。重新启用后仍提示恢复，选择「否」继续使用根目录。全部复制成功或根目录已无待迁移存档时，才清除该标记。

分析模式跳过检查，保留迁移请求供下次正常启动处理。多个实例同时启动时，同一游戏目录下的迁移操作互斥。用户确认后重新读取迁移状态，其他实例已完成迁移或已回退时沿用其结果。

[SaveMigrationFiles](../../Emuera/Runtime/Config/SaveMigrationFiles.cs) 先检查同名文件。内容完全相同的副本可以复用，内容不同则保留双方并报告冲突。缺失的目标先写入临时文件，再以禁止覆盖的方式发布。全部复制成功且清除迁移标记的配置已保存后，才逐一核对内容并删除原文件。清理失败时继续使用 `sav/`。仅在原件与副本内容一致时将原件列入手动清理清单。内容不同或无法核对的文件单独提示保留双方，后续启动不自动清理。

复制失败或发生冲突时保留全部原文件和已完成的副本，关闭 `UseSaveFolder` 并改用根目录。若选项被强制开启或配置无法保存，本次运行仍使用根目录并提示用户。排除原因后可重新启用该选项。

## 读档结果

普通档和全局档支持文本与二进制格式。角色档只支持二进制，读完后将角色追加到现有列表。各入口见 [VariableEvaluator](../../Emuera/Runtime/Script/Statements/Variable/VariableEvaluator.cs)。

| 入口 | 条件 | 调用方可见的结果 |
| --- | --- | --- |
| `LoadFromFile` | 文件存在且读档成功 | 提交后返回 `true` |
| `LoadFromFile` | `File.Exists` 返回 `false` | 抛出 `ExeEE` |
| `LoadFromFile` | 检测到存档损坏、游戏标识不符或版本不兼容 | 抛出 `FileEE` |
| `LoadGlobal` | 未找到全局存档 | 返回 `false`，`errorReason` 为 `null` |
| `LoadGlobalFile` | 打开、读取、校验或提交失败 | 返回 `false`，提供 `errorReason` |
| `LoadChara` | 路径不合法或文件不存在 | `RESULT=0`，无错误文本 |
| `LoadChara` | 存档损坏，或读出错误的存档类型、游戏标识或版本 | `RESULT=0`，返回错误文本 |
| `LoadChara` | 全部角色读入成功 | `RESULT=1`，无错误文本 |

脚本指令 [LOADGLOBAL](../../Emuera/Runtime/Script/Statements/Instraction.Child.cs) 调用 `LoadGlobal`，成功时写入 `RESULT=1`，失败时写入 `RESULT=0`。只有提供了错误原因才显示诊断。因此调用方不能从 `false` 推断 `errorReason` 一定有值。

## 格式识别与损坏判据

- [EraBinaryDataReader.CreateReader](../../Emuera/Runtime/Utils/EraBinaryDataReader.cs) 遇到不足 8 字节的文件或无法匹配普通、压缩二进制标识的文件时返回 `null`。普通档和全局档随后尝试文本格式，角色档报告损坏。
- 查询流长度或读取文件头时发生 I/O 错误会报告读取失败。识别出二进制标识后，头部截断、解压失败或不受支持的格式版本均按损坏处理。版本不受支持时保留版本号。
- 二进制基元读取越界、解码失败，以及扩展数据中的重复键、非法 XML 或无效 DataTable schema 会转为 `FileEE`。文本档在要求读取的行缺失时也报告 `FileEE`。
- 数组分配前校验各维长度和元素总数。重分配时按各维取大后的实际形状校验。写入游标和连续零值计数以分配长度为界，计数在缩窄为 `int` 前检查。旧档数组比当前变量大时，不能仅凭超出两者的重叠范围判定存档损坏。

## 暂存与提交

`LOADDATA` 和 `LOADGLOBAL` 先暂存变量值及 MAP、XML、DataTable 的变更。普通读档还暂存角色、局部变量的重置和读档元数据。读取失败时丢弃暂存值。提交时原地写入现有变量数组，保留数组引用和各格式的旧档缺省规则。

菜单在读档前采样随机数状态。读档成功后才更新 Ctrl-Z 槽号、输入历史和快照。

### DataTable 回调与回滚

[EMDataLoadScope](../../Emuera/Runtime/Script/Statements/Variable/EMDataLoadScope.cs) 在发布暂存值之前处理旧目标表。

1. 按表实例去重，先清空存档省略的表，再清空被存档替换的表。插件可通过原有引用观察清表回调。
2. 回调抛错时取消读档。所有回调结束后，旧目标表都必须为空，出现回填也会取消读档。
3. 清表通过后，合并新值、移除旧目标 XML，并原地清空旧目标 MAP。

清表失败时，回滚尝试恢复旧目标表及其所属 `DataSet` 内所有表的行数据和行状态，再恢复 `DataSet.EnforceConstraints`。恢复失败时同时报告清表与恢复错误。插件修改表结构、操作其他对象或执行外部 I/O 产生的副作用由插件负责。相关场景见 [EMDataLoadScopeTests](../../Emuera.Tests/Runtime/Script/Statements/Variable/EMDataLoadScopeTests.cs)。

## 写入失败

普通存档、全局存档、角色和变量写入共用 [TempFileWriter.Write](../../Emuera/Runtime/Utils/TempFileWriter.cs)，先写同目录的临时文件，写完再替换目标。中途写入失败时保留原文件。

`SaveTo` 和 `SaveToFile` 失败时返回 `false` 并提供非空的 `errorReason`，便于手动存档和自动存档流程继续运行。`SaveGlobal` 的写入失败通过 `FileEE` 报告。`SaveChara` 和 `SaveVariable` 保留脚本自身的 `CodeEE`，其他写入错误归入存档错误。诊断分类见[错误报告](../architecture.md#错误报告)。
