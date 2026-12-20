# 内建函数实参槽

## 区分缺失、空槽和有值

脚本中实参从第 1 个开始计数，C# 访问器从索引 `0` 开始。以下以第二个实参为例，展示解析后的状态。调用能否通过检查还取决于[函数契约](../builtin-functions.md#注册名索引)。

| 调用 | 实参数量 | 第二槽 | 判断 |
| --- | --- | --- | --- |
| `f(a)` | 1 | 缺失 | `IsMissing(1)` |
| `f(a,)` | 1 | 缺失 | `IsMissing(1)` |
| `f(a,,)` | 2 | 显式留空 | `IsEmpty(1)` |
| `f(a,,c)` | 3 | 显式留空 | `IsEmpty(1)` |
| `f(a,b)` | 2 | 有值 | `Has(1)` |

解析器只忽略一个尾逗号。指令使用独立的[指令实参规则](../csv-erb-syntax.md#指令实参)。

## 检查与读取

[FunctionMethod.CheckAndResolveSlots](../../Emuera/Runtime/Script/Statements/Function/FunctionMethod.cs) 根据实际匹配的规则段生成 `ArgumentSlots`。运算符、`StrForm` 和 `TOSTR` 包装由调用点声明角色。

读取 `Int`、`Str`、`Var` 等访问器前，调用方需要确认两件事。

1. **槽位存在。** `OmitStart` 指定可省略尾部的起始索引。对于可能省略的槽，检查 `Count` 或 `IsMissing`。
2. **槽位有值。** `SlotRole.Required` 表示该槽一旦出现便不能显式留空。`ArgType.NotNull` 可以让数量上可省略的槽拒绝空值。允许留空的槽还要检查 `IsEmpty`。

若缺失和空槽都采用相同默认值，直接使用 `Has(i)`。只在规则保证槽位存在且非空时使用 [Required(i)](../../Emuera/Runtime/Script/Statements/Expression/ArgumentListExtensions.cs)。

## 快照与常量折叠

访问器读取检查期的表达式快照。[FunctionMethodTerm.Restructure](../../Emuera/Runtime/Script/Statements/Function/FunctionMethodTerm.cs) 在 `FoldTarget` 中替换折叠后的实参，快照仍引用原表达式。外层调用无法整体折叠时，读取快照可能再次求值已在折叠期求值的内层调用。

`UniqueRestructure` 接收 `FoldTarget` 的列表副本，对副本槽位的写回会丢弃。只有它返回 `true` 且 `CanRestructure` 成立时，才调用 `GetValue` 生成常量结果。

允许常量引用的规则段应启用 `HasUniqueRestructure`，否则变量实体可能被折叠成常量值。`CONST` 与 `CHARADATA` 互斥，常量角色数组无法进入该路径。

变更规则后可对照 [ArgumentSlotsTests](../../Emuera.Tests/Runtime/Script/Statements/Function/ArgumentSlotsTests.cs) 和[实参槽审计报告](../README.md#生成文档与审计报告)。
