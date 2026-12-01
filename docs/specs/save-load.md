# 读档暂存与扩展数据

文本和二进制 `LOADDATA`、`LOADGLOBAL` 都先暂存变量值和 MAP、XML、DataTable。普通读档同时暂存角色、局部变量的重置和读档元数据。读取失败时丢弃暂存值。提交时原地写入现有变量数组，保留数组引用和各格式的旧档缺省规则。菜单在读档前采样随机数状态，并在读档成功后更新 Ctrl-Z 槽号、输入历史和快照。

[`EMDataLoadScope`](../../Emuera/Runtime/Script/Statements/Variable/EMDataLoadScope.cs) 在发布暂存值前先原地清空旧目标 DataTable。清表按实例去重，先处理存档省略的表，再处理被存档替换的表。旧插件仍能通过原有表引用观察清表回调。回调可以通过抛错否决读档。所有清表回调结束后，旧目标表必须为空，出现回填时读档失败。清表通过后，提交合并新值、移除旧目标 XML，并原地清空旧目标 MAP。

清表失败时，回滚会尝试恢复旧目标表及其所属 `DataSet` 中所有表的行数据和行状态，然后恢复 `DataSet.EnforceConstraints` 原值。恢复失败时会同时报告清表与恢复错误。插件修改表结构、操作其他对象或执行外部 I/O 的副作用由插件负责。

[`VariableEvaluator`](../../Emuera/Runtime/Script/Statements/Variable/VariableEvaluator.cs) 的 `LoadFromFile` 通过异常报告读档失败，路径不存在时抛出 `ExeEE`，存档内容损坏时抛出 `FileEE`。`LoadGlobalFile` 通过 `false` 和 `errorReason` 报告失败，脚本指令 `LOADGLOBAL` 用 `RESULT=0` 表示失败。
