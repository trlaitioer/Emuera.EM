using MinorShift.Emuera;
using Xunit;

namespace Emuera.Tests;

/// <summary>
/// 命令行是启动脚本的对外接口:选项名与别名的大小写、`=` 形式、未被识别的 token 落进文件参数,
/// 都必须在升级 System.CommandLine 后保持不变。用例直接调用 <see cref="Program.ParseCommandLine"/>,
/// 不启动 UI,也不依赖游戏目录。
/// </summary>
public class ProgramCommandLineTests
{
	public static TheoryData<string[], string?, bool, bool, string[]> Cases => new()
	{
		{ [], null, false, false, [] },
		{ ["-Debug"], null, true, false, [] },
		{ ["-debug"], null, true, false, [] },
		{ ["-DEBUG"], null, true, false, [] },
		{ ["-debug", "true"], null, true, false, [] },
		{ ["--ExeDir", "C:/games"], "C:/games", false, false, [] },
		{ ["-exedir", "C:/games"], "C:/games", false, false, [] },
		{ ["-EXEDIR", "C:/games"], "C:/games", false, false, [] },
		{ ["--ExeDir=C:/games"], "C:/games", false, false, [] },
		{ ["-exedir=C:/games"], "C:/games", false, false, [] },
		{ ["-GenLang"], null, false, true, [] },
		{ ["-genlang"], null, false, true, [] },
		{ ["-GENLANG"], null, false, true, [] },
		{ ["one.erb"], null, false, false, ["one.erb"] },
		{ ["-debug", "one.erb", "two.erb"], null, true, false, ["one.erb", "two.erb"] },
		// 未注册的拼写不是选项,按既有行为落进文件参数,由后续的文件存在性检查报错。
		{ ["-unknown", "one.erb"], null, false, false, ["-unknown", "one.erb"] },
		{ ["--exedir", "C:/games"], null, false, false, ["--exedir", "C:/games"] },
	};

	[Theory]
	[MemberData(nameof(Cases))]
	public void ValuesFollowTheArguments(string[] args, string? exeDir, bool debugMode, bool genLang, string[] files)
	{
		Program.CommandLineArguments arguments = Program.ParseCommandLine(args);

		Assert.Equal(exeDir, arguments.ExeDir);
		Assert.Equal(debugMode, arguments.DebugMode);
		Assert.Equal(genLang, arguments.GenLang);
		Assert.Equal(files, arguments.Files);
	}

	[Fact]
	public void OptionWithoutValueThrows()
	{
		Assert.Throws<InvalidOperationException>(() => Program.ParseCommandLine(["--ExeDir"]));
	}
}
