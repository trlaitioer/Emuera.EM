# eraBasic 语法速查

本页面向脚本编写、解析器维护和测试。查函数参数时可直接打开[内建函数索引](builtin-functions.md#注册名索引)。解析器测试的初始化见[测试工程说明](../Emuera.Tests/README.md)。

## 文件类型与装载顺序

游戏目录由 [Program.SetDirPaths](../Emuera/Program.cs) 确定。正常启动时，[Process.Initialize](../Emuera/Runtime/Script/Process.cs) 先加载游戏数据，再处理头文件和函数脚本。

| 输入 | 用途 | 入口 |
| --- | --- | --- |
| `csv/*.CSV` | 游戏信息、名字表、角色模板、系统初值 | [CSV 与 ERD](#csv-与-erd) |
| `erb/*.ERH` | 全局变量声明和宏 | [ErhLoader](../Emuera/Runtime/Script/Loader/ErhLoader.cs) |
| `erb/*.erd` | 为 ERH 变量提供下标名称 | [ConstantData.UserDefineLoadData](../Emuera/Runtime/Script/Data/ConstantData.cs) |
| `erb/*.ERB` | 函数、事件和指令 | [ErbLoader](../Emuera/Runtime/Script/Loader/ErbLoader.cs) |

按目录装载 ERB 时，名称含 `#` 的目录优先，重复枚举到的同一路径只装载一次。关闭递归搜索时，仍优先读取顶层 `#` 目录直接包含的文件。详见 [FileEnumeration](../Emuera/Runtime/Utils/PathUtils/FileEnumeration.cs)。

## 编码、空白、注释与行连接

[文件编码探测](../Emuera/Runtime/Utils/EncodingHandler.cs) 识别 BOM，尝试严格 UTF-8 解码，失败时回退到 CP932。文件编码与[脚本处理语言](specs/language-settings.md#脚本处理语言)分别决定如何读取文件和计算字符串宽度。

- [EraStreamReader.ReadEnabledLine](../Emuera/Runtime/Utils/EraStreamReader.cs) 跳过空行和普通注释行。表达式中，词法分析器忽略字符串外从 `;` 到行尾的内容。直接读取文本的指令和 CSV 字段需看各自的解析规则。
- 行首的 `;#;` 只在调试模式下放行后续内容。`;!;` 和 `;^;` 是扩展标记，`SkipWhiteSpace` 会跳过标记并继续扫描。
- 指令名后可接空白、行尾或 `;`。[默认配置](../Emuera/Runtime/Config/ConfigData.cs) 启用 `SystemAllowFullSpace`，允许全角空格作空白。配置应用前，[初始解析选项](../Emuera/Runtime/Config/Config.cs) 中的 `AllowFullWidthSpace` 为 `false`。
- 用单独一行的 `{` 和 `}` 包围需要连接的多行。读取器在各行后附加 `ReplaceContinuationBR` 配置的分隔文本，位置按起始行报告。嵌套开始、缺少结束标记或标记后还有正文都会报错。
- 启用 `UseRenameFile` 后，ERB 和 ERH 读取器会在解析前替换 `[[标识符]]`。映射来自 [`_Rename.csv`](#csv-与-erd)。

## ERB 函数与指令

`ErbLoader.loadErb` 根据行首分派。单独调用 [LogicalLineParser.ParseLine](../Emuera/Runtime/Script/Parser/LogicalLineParser.cs) 只覆盖普通语句，测试标签和属性时应使用相应入口。

| 行首或形式 | 含义 | 解析入口 |
| --- | --- | --- |
| `@函数名` | 函数入口，`EVENTFIRST` 等事件函数由引擎识别 | `ParseLabelLine` |
| `$标签名` | 函数内的跳转目标 | `ParseLabelLine` |
| `#` | 紧随函数标签的属性或私有变量声明 | `ParseSharpLine` |
| `[` | 条件装载或跳过区间 | `PPState.AddKeyWord` |
| 指令名 | 按[指令注册表](../Emuera/Runtime/Script/Statements/FunctionIdentifier.cs) 生成 `InstructionLine` | `ParseLine` |
| `变量 = 表达式`、行首 `++` 或 `--` | 转为 `SET`。赋值位置的 `==` 会触发兼容性警告 | `ParseLine` |

函数属性包括事件执行顺序或选择规则 `#SINGLE`、`#LATER`、`#PRI`、`#ONLY`，局部数组大小 `#LOCALSIZE n`、`#LOCALSSIZE n`，以及[私有变量声明](#变量作用域与生命周期)。`#FUNCTION` 和 `#FUNCTIONS` 允许在表达式中调用该函数，分别返回整数和字符串。启用 `JSONConfig.Data.UseScopedVariableInstruction` 后还会注册 `VARI` 和 `VARS` 指令。

### 条件装载

| 指令 | 条件 |
| --- | --- |
| `[SKIPSTART]` … `[SKIPEND]` | 无条件跳过 |
| `[IF_DEBUG]`、`[IF_NDEBUG]` | 调试模式开启、关闭 |
| `[IF 宏名]`、`[ELSEIF 宏名]` | 指定的宏已定义 |
| `[ELSE]`、`[ENDIF]` | 其余分支、结束条件块 |

宏用 ERH 的 `#DEFINE` 声明。未知的方括号指令会产生警告。

## ERH 声明与宏

每条有效行都以 `#` 开头。支持 `#DEFINE`、`#DIM` 和 `#DIMS`。ERH 中的 `#FUNCTION` 和 `#FUNCTIONS` 代表尚未实现的引用方法声明，会抛出 `NotImplCodeEE`。

```text
#DEFINE CAPACITY 16
#DIM SCORES, CAPACITY
#DIMS LABELS, CAPACITY
```

宏的替换文本可以为空，适合配合 `[IF 宏名]` 使用。词法分析时，匹配宏名的标识符会展开，单句展开次数有上限。`#DEFINE 名(a,b) 替换文本` 这类带参数的宏会被 `ErhLoader.analyzeSharpDefine` 拒绝。

ERH 的变量声明先入队，再由 `analyzeSharpDimLines` 集中处理。若依赖的标识符尚未定义，会在后续轮次重试。整轮没有进展时，仍无法解析的声明会得到诊断。

## 变量作用域与生命周期

`#DIM` 声明整数变量，`#DIMS` 声明字符串变量。ERH 声明在全脚本可见，ERB 函数内声明只对该函数可见。

```text
#DIM [关键字…] 变量名[,尺寸1[,尺寸2[,尺寸3]]][ = 初值1, 初值2, …]
```

| 关键字 | ERH | ERB 函数内 |
| --- | --- | --- |
| `STATIC` | 不能显式指定 | 普通私有变量的默认行为，跨调用保留 |
| `DYNAMIC` | 不支持 | 每次调用建立独立的值 |
| `GLOBAL` | 归入全局数据，配合 `SAVEDATA` 写入全局存档 | 不支持 |
| `SAVEDATA` | 随存档保存，存档类型由 `GLOBAL` 决定 | 不支持 |
| `CHARADATA` | 每个角色各有一份，最多二维 | 不支持 |
| `CONST` | 支持 | 支持，省略 `STATIC` 也可声明 |
| `REF` | 装载时报告未实现 | 引用变量，尺寸省略或写 `0`，不能赋初值 |

- 普通数组最多三维。各维尺寸为整数常量表达式，每维和元素总数都必须在 1 到 1,000,000 之间。省略尺寸时，有初值就采用初值个数，否则为 1。
- 初值列表只用于一维、非角色、非引用变量。各项必须为常量，个数不能超过尺寸。`CONST` 要求初值填满整个数组，不能和 `DYNAMIC`、`REF`、`GLOBAL`、`SAVEDATA` 或 `CHARADATA` 组合。
- `变量:下标1:下标2` 用冒号分隔下标。角色变量的首个下标指定角色，如 `CALLNAME:MASTER`、`CSTR:角色:索引`。
- `LOCAL@函数名` 这类写法可指定局部变量所属的函数，会产生警告。给私有变量或全局变量附加 `@函数名` 会报错。

声明解析见 [UserDefinedVariableData.Create](../Emuera/Runtime/Script/Data/UserDefinedVariable.cs)，变量查找见 [IdentifierDictionary.GetVariableToken](../Emuera/Runtime/Script/Data/IdentifierDictionary.cs)。

## 表达式与运算符

表达式可使用整数、字符串、变量和 `函数名(参数,…)`。函数表初始化后，同名用户定义的式中函数优先于内建函数。三元表达式写作 `条件 ? 真值 # 假值`，冒号留给变量下标。

[运算符](../Emuera/Runtime/Script/Statements/Expression/OperatorCode.cs) 按优先级从高到低排列，同一行同级。

```text
一元       +  -  !  ~  ++  --
乘除取余   *  /  %
加减       +  -
移位       <<  >>
大小比较   >  <  >=  <=
相等比较   ==  !=
按位       &  |  ^
逻辑       &&  ||  ^^  !&  !|
三元       ?  #
```

`=` 和 `'=` 用于赋值。运算符的实际拼写见 [LexicalAnalyzer](../Emuera/Runtime/Script/Parser/LexicalAnalyzer.cs)，表达式归约见 [ExpressionParser](../Emuera/Runtime/Script/Statements/Expression/ExpressionParser.cs)。

## 字符串与 FORM

`"文本"` 是普通字符串，`@"文本"` 是 FORM 字符串。`PRINTFORM` 系列也会解析 FORM 插值。`PRINTV` 和 `HTML_PRINT` 的实参使用 `AnalyzePrintV`，单引号从当前位置引入文本，读到逗号或行尾，无需闭合单引号。

| FORM 片段 | 含义 |
| --- | --- |
| `{数值表达式}` | 插入整数 |
| `%字符串表达式%` | 插入字符串 |
| `{数值表达式,宽度,LEFT}`、`%字符串表达式,宽度,RIGHT%` | 按指定宽度左对齐或右对齐，默认右对齐 |
| `\@ 条件 ? FORM串 # FORM串 \@` | 两个分支都可嵌套 FORM |
| `***`、`+++`、`===`、`///`、`$$$` | 启用三连符号时依次对应 `NAME:TARGET`、`CALLNAME:MASTER`、`CALLNAME:PLAYER`、`NAME:ASSI`、`CALLNAME:TARGET` |

空插值 `{}`、`%%` 和非法对齐方式会报错。对齐宽度按[脚本处理语言](specs/language-settings.md#脚本处理语言)的字节数计算。例如 CP932 下，`テスト` 占 6 字节，右对齐到 10 时前补 4 个空格。解析和折叠见 [StrForm](../Emuera/Runtime/Script/Data/StrForm.cs)。

## 实参省略与显式空槽

### 内建函数

`f(a,b,)` 与 `f(a,b)` 都只有两个实参。末尾只忽略一个逗号，`f(a,b,,)` 留下空的第三槽，`f(a,,b)` 留下空的第二槽。能否少传尾部参数和能否显式留空要分别判断。

例如 [`STRJOIN`](builtin-functions.md#fn-STRJOIN) 的分隔符可留空，此时使用逗号。[`ENUMFILES`](builtin-functions.md#fn-ENUMFILES) 的匹配模式可省略，显式留空会报错。各函数的形状、默认值和错误条件见[内建函数契约表](builtin-functions.md)，检查与取值约定见[实参槽规格](specs/argument-slots.md)。

### 指令实参

指令由 [ArgumentBuilder](../Emuera/Runtime/Script/Statements/ArgumentBuilder.cs) 各自解析。通用类型检查默认拒绝显式空槽，允许省略的指令还要看具体构造器如何处理。

- `HTML_PRINT "a", ,` 将第二槽按缺席处理。
- `PRINT_IMG "a", , 100` 跳过备用图名。
- `PRINT_SPACE ,` 和 `CALLSHARP "m", , 3` 会报告 `CanNotOmitArg`。

默认在首次执行该行时构建实参。分析模式、配置要求提前解析或指令强制解析时，错误可能在装载期报告。详见[脚本装载与执行](architecture.md#脚本装载与执行)。

## CSV 与 ERD

| 文件 | 内容 |
| --- | --- |
| `VariableSize.CSV` | `变量名,尺寸`，覆盖默认数组长度 |
| 名字表 CSV | `索引,名称`，`ITEM.CSV` 第三列为价格 |
| `CHARA*.CSV` | 角色模板，按模板编号创建角色 |
| `GAMEBASE.CSV` | 游戏标识、版本和展示信息，文件缺失时使用默认值 |
| `_Rename.csv` | `替换文本,标识符`，由 [RenameFile.Load](../Emuera/Runtime/Script/Loader/RenameFile.cs) 建立 `[[标识符]]` 映射 |
| `_Replace.csv` | 覆盖等级阈值、金钱标签等系统初值 |

名字表包括 `ABL`、`EXP`、`TALENT`、`PALAM`、`TRAIN`、`MARK`、`ITEM`、`BASE`、`SOURCE`、`EX`、`STR`、`EQUIP`、`TEQUIP`、`FLAG`、`TFLAG`、`CFLAG`、`TCVAR`、`CSTR`、`STAIN`、`CDFLAG1`、`CDFLAG2`、`STRNAME`、`TSTR`、`SAVESTR`、`GLOBAL`、`GLOBALS`、`DAY`、`TIME` 和 `MONEY`。装载入口见 [ConstantData](../Emuera/Runtime/Script/Data/ConstantData.cs)。

[GameBase.LoadGameBaseCsv](../Emuera/Runtime/Script/Data/GameBase.cs) 识别的键包括 `コード`、`バージョン`、`タイトル`、`作者`、`製作年`、`追加情報`、`ウィンドウタイトル`、`最初からいるキャラ`、`アイテムなし`、`バージョン違い認める`、`動作に必要なEmueraのバージョン`、`バージョン情報URL` 和 `バージョン名`。

启用 `UseERD` 后，`ErhLoader.PrepareERDFileNames` 递归收集 `erb/` 中的 `*.erd` 和 `csv/` 顶层的 `*.csv`。一维变量按变量名匹配文件主名，多维变量按 `变量名@1`、`变量名@2` 等逐维匹配。`UserDefineLoadData` 将表中的名称映射到对应下标，重复名称会报错。
