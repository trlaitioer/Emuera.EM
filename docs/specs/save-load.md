# 读档暂存与扩展数据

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
| `LoadChara` | 读出错误的存档类型、游戏标识或版本 | `RESULT=0`，返回错误文本 |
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
