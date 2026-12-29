# Emuera 架构

Emuera 在 WinForms 窗口中运行 eraBasic 脚本。`MainWindow` 承载画布和窗口交互，`EmueraConsole` 管理输入输出，`Process` 装载脚本并推进执行状态。目录布局、构建配置和项目背景见[仓库说明](../README.md)。

## 按任务查找入口

| 任务 | 从这里开始 | 相关约定 |
| --- | --- | --- |
| 调整脚本语法或加载顺序 | [ErbLoader](../Emuera/Runtime/Script/Loader/ErbLoader.cs)、[LogicalLineParser](../Emuera/Runtime/Script/Parser/LogicalLineParser.cs)、[LexicalAnalyzer](../Emuera/Runtime/Script/Parser/LexicalAnalyzer.cs) | [语法速查](csv-erb-syntax.md) |
| 添加指令 | [FunctionIdentifier](../Emuera/Runtime/Script/Statements/FunctionIdentifier.cs)、[ArgumentBuilder](../Emuera/Runtime/Script/Statements/ArgumentBuilder.cs) | [指令分派](#指令分派) |
| 添加内建函数 | [BuiltinMethod](../Emuera/Runtime/Script/Statements/Function/BuiltinMethod/)、[FunctionMethod](../Emuera/Runtime/Script/Statements/Function/FunctionMethod.cs) | [实参槽](specs/argument-slots.md)、[生成契约表](README.md#生成文档与审计报告) |
| 修改变量或存档 | [VariableData](../Emuera/Runtime/Script/Statements/Variable/VariableData.cs)、[VariableEvaluator](../Emuera/Runtime/Script/Statements/Variable/VariableEvaluator.cs) | [存档读写、迁移与多实例配置](specs/save-load.md) |
| 处理脚本文件路径 | [PathUtils](../Emuera/Runtime/Utils/PathUtils/) | [游戏路径与文件名](specs/paths.md) |
| 修改窗口和渲染 | [MainWindow](../Emuera/UI/Framework/Forms/MainWindow.cs)、[EmueraConsole](../Emuera/UI/Game/EmueraConsole.cs) | [游戏画布](specs/console-rendering.md) |
| 修改语言或提示文本 | [Lang](../Emuera/Runtime/Utils/EvilMask/Lang.cs)、[LangManager](../Emuera/Runtime/Utils/LangManager.cs) | [语言设置](specs/language-settings.md) |

## 启动与初始化

[Program.Main](../Emuera/Program.cs) 解析命令行，设置游戏目录，加载配置和语言资源，再创建主窗口。`EmueraConsole` 调用 [Process.Initialize](../Emuera/Runtime/Script/Process.cs) 建立运行时环境。共享实例集中在 [GlobalStatic](../Emuera/GlobalStatic.cs)，脱离 UI 的测试初始化见[测试工程说明](../Emuera.Tests/README.md)。

```mermaid
flowchart TD
    A[Program.Main] --> B[MainWindow]
    B --> C[EmueraConsole]
    C --> D[Process.Initialize]
    D --> E[游戏数据与变量环境]
    E --> F[ERH 声明与宏]
    F --> G[ERB 装载与解析]
    G --> H[LogicalLine]
    H --> I[Process.runScriptProc]
    I --> J[AInstruction.DoInstruction]
    I --> K[doFlowControlFunction]
    I --> L[doNormalFunction]
```

[GameBase](../Emuera/Runtime/Script/Data/GameBase.cs) 读取游戏信息，[ConstantData](../Emuera/Runtime/Script/Data/ConstantData.cs) 加载名字表和角色模板。`Process` 持有 [RenameFile.Load](../Emuera/Runtime/Script/Loader/RenameFile.cs) 生成的 `RenameReplacements`，供脚本读取器使用。插件在 ERH 头文件装载前加载。

## 脚本装载与执行

1. [ErhLoader](../Emuera/Runtime/Script/Loader/ErhLoader.cs) 读取 ERH 的宏和全局变量声明。`ErbLoader` 按[文件装载规则](csv-erb-syntax.md#文件类型与装载顺序)处理脚本、标签和预处理指令。
2. [EraStreamReader](../Emuera/Runtime/Utils/EraStreamReader.cs) 提供有效行。`LogicalLineParser` 按行类型生成 [LogicalLine](../Emuera/Runtime/Script/Statements/LogicalLine.cs) 子类。词法分析将字符流转换为 `WordCollection`，供标签、表达式和实参等解析器使用。
3. `ErbLoader.ParseScript` 处理标签调用关系和语法检查。[ParserMediator](../Emuera/Runtime/Script/Data/ParserMediator.cs) 将诊断转交当前解析上下文，装载结果包含本次诊断。
4. [Process.runScriptProc](../Emuera/Runtime/Script/Process.ScriptProc.cs) 根据行类型推进执行。[ProcessState](../Emuera/Runtime/Script/Process.State.cs) 保存行位置和返回状态，[CalledFunction](../Emuera/Runtime/Script/Process.CalledFunction.cs) 表示函数调用，[系统流程](../Emuera/Runtime/Script/Process.SystemProc.cs) 处理阶段切换。

[ArgumentParser.SetArgumentTo](../Emuera/Runtime/Script/Statements/ArgumentParser.cs) 将原始实参构建为可执行对象。默认 `ReduceArgumentOnLoad=NO`，普通指令首次执行时才构建。分析模式、`YES`、`ONCE` 且启动时检测到 ERB 或 CSV 更新、带 `FORCE_SETARG` 标志的指令以及 `FOR` 行会提前检查。

### 指令分派

定位某条指令时先查 `FunctionIdentifier` 的注册项。主循环按以下顺序选择执行路径。

| 条件 | 执行路径 |
| --- | --- |
| 注册了 [AInstruction](../Emuera/Runtime/Script/Statements/Instruction.cs) | 调用 `DoInstruction`，具体指令见 [Instraction.Child.cs](../Emuera/Runtime/Script/Statements/Instraction.Child.cs) |
| 没有指令对象且带流控标志 | `doFlowControlFunction` |
| 其余普通指令 | `doNormalFunction`，如 `PRINTPLAIN`、`PRINTBUTTON` |

### 表达式与内建函数

[ExpressionParser](../Emuera/Runtime/Script/Statements/Expression/ExpressionParser.cs) 构建 `AExpression` 表达式树。[IdentifierDictionary](../Emuera/Runtime/Script/Data/IdentifierDictionary.cs) 查找变量、用户函数和内建函数。[StrForm](../Emuera/Runtime/Script/Data/StrForm.cs) 负责 FORM 插值与折叠。

[FunctionMethodCreator](../Emuera/Runtime/Script/Statements/Function/Creator.cs) 扫描带 `[BuiltinMethod("NAME")]` 的静态工厂，按 `OrdinalIgnoreCase` 拒绝重名。按注册名搜索该特性即可定位实现。`FunctionMethod` 匹配实参规则，[FunctionMethodTerm](../Emuera/Runtime/Script/Statements/Function/FunctionMethodTerm.cs) 负责求值和折叠。具体签名见[内建函数索引](builtin-functions.md#注册名索引)。

### 错误报告

[ErrorReport](../Emuera/Runtime/Script/ErrorReport.cs) 区分脚本错误 `CodeEE`、引擎错误 `ExeEE`、存档错误 `FileEE` 和意外异常。只有意外异常打印 CLR 堆栈。[LineLocationText](../Emuera/Runtime/Script/Statements/LineLocationText.cs) 为脚本位置、调用栈和跳转记录生成文本，内存行缺少文件或父标签时只显示可用信息。存档入口各自的失败结果见[存档规格](specs/save-load.md#读档结果)。

## UI 与资源

- [窗体与控件](../Emuera/UI/Framework/Forms/) 负责窗口、设置和调试交互。`MainWindow` 管理画布尺寸、缩放预览和退出时的配置保存。几何计算与绘制见[游戏画布](specs/console-rendering.md)。
- `EmueraConsole` 管理屏幕缓冲、按钮和滚动。[输出逻辑](../Emuera/UI/Game/EmueraConsole.Print.cs) 与 [HtmlManager](../Emuera/UI/Game/HtmlManager.cs) 处理文本、样式和 HTML。[InputRequest](../Emuera/Runtime/InputRequest.cs) 描述待处理的输入请求。
- [AppContents](../Emuera/UI/Game/Image/AppContents.cs) 加载图像资源。[WebPWrapper](../Emuera/Runtime/Utils/WebPWrapper.cs) 调用[原生 WebP 库](../Emuera/Libs/Webp/)。[Rikaichan](../Emuera/UI/Game/Rikaichan.cs) 提供辞典弹窗。

## 配置与多语言

[ConfigData](../Emuera/Runtime/Config/ConfigData.cs) 读取键值配置，向 [Config](../Emuera/Runtime/Config/Config.cs) 提供运行时设置；读取失败时以内置日语提示并允许重试或取消。[JSONConfig](../Emuera/Runtime/Config/JSON/JSONConfig.cs) 负责 JSON 配置，在界面语言应用后校验，加载失败时显示本地化提示并停止启动。

界面和诊断文本通过 `Lang.UI`、`Lang.Error`、`Lang.MessageBox` 或 `Lang.SystemLine` 提供。默认日语文本由 `TranslatableString`（配合 `[Managed]` / `[Translate]`）声明，[语言资源](../Emuera/Properties/lang/) 提供翻译。界面语言、脚本字符串处理和文件编码各自独立，详见[语言设置](specs/language-settings.md)。

## 插件与调试命令

[插件 API](../Emuera/Runtime/Utils/PluginSystem/) 通过 `BasePluginManifest` 和 `IPluginMethod` 描述插件，脚本用 `CALLSHARP` 调用插件方法。

`PluginManager.ExecuteLine` 和调试命令共用 [MemoryLineEntry](../Emuera/Runtime/Script/Statements/MemoryLineEntry.cs)。入口要求指令带 `METHOD_SAFE` 且实参可解析，拒绝流控、等待输入、`PARTIAL` 以及 `PUTFORM`、`UPCHECK`、`CUPCHECK`、`SAVEDATA`。调试指令仅在调试模式下可用。

`ExecuteLine` 对拒绝的行抛出 `CodeEE`。通过检查的行交给 `Process.DoDebugNormalFunction`，可执行带指令对象的命令和由 `doNormalFunction` 处理的普通命令。
