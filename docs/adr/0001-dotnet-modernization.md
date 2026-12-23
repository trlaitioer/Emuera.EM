# 按需采用 C# 新特性和 .NET API

## 背景

`develop` 与上游已有较大差异，上游更新频率低、改动小。语言和 API 更新需要兼顾可读性、维护成本、兼容性和评审范围。

## 决策

`LangVersion` 随目标框架使用默认值。修改相关代码时按需采用新语法和 API。上游合并成本在引入具体更新时评估。

## 影响与取舍

- 假名与全半角转换使用 `Strings.StrConv`，保留 Windows NLS 的日文处理行为。
- 输入、计时和 WebP 接口沿用 `DllImport`。现有声明以可直接封送的类型为主，原生结构体布局仍由调用方与原生库共同约定。源生成封送的收益有限，插件动态加载和 WMP COM 也依赖运行时支持。
- [旧存档清理](../../Emuera/Runtime/Config/SaveMigrationFiles.cs) 新增的 Windows 接口使用 `LibraryImport`，在编译时检查 UTF-16 路径和 `SafeFileHandle` 的封送声明。校验和删除使用同一个原件句柄，避免按路径删除期间被替换的文件。

原议题 `dotnet-modernization-04`、`dotnet-modernization-05`、`dotnet-modernization-06`、`performance-optimization-06` 见[旧 tracker 归档](../legacy-tracker.md)。
