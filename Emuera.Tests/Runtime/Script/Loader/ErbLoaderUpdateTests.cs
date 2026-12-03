using System.Reflection;
using MinorShift.Emuera;
using MinorShift.Emuera.Runtime.Config;
using MinorShift.Emuera.Runtime.Script.Statements;
using MinorShift.Emuera.Runtime.Utils;
using Xunit;

namespace Emuera.Tests.Runtime.Script.Loader;

/// <summary>验证 ONCE 在文件更新后的启动中提前解析普通指令的实参。</summary>
public class ErbLoaderUpdateTests
{
	[Theory]
	[InlineData("test.erb")]
	[InlineData("priority#/test.erb")]
	public async Task Once_ReducesArgumentsOnlyWhenTheUpdateKeyChanges(string relativePath)
	{
		TestBootstrap.Initialize();
		bool previousAnalysisMode = Program.AnalysisMode;
		// LoadConfig 会重设运行时配置和编码，测试结束后恢复进程内的原值。
		var configState = SnapshotConfigState();
		try
		{
			Program.AnalysisMode = false;
			string root = GameRootScope.UseTempRoot("reduce-arguments-on-update");
			Directory.CreateDirectory(Program.CsvRoot.FullName);
			Directory.CreateDirectory(Program.ErbRoot.FullName);
			string erbPath = Path.GetFullPath(relativePath, Program.ErbRoot.FullName);
			Directory.CreateDirectory(Path.GetDirectoryName(erbPath)!);
			File.WriteAllLines(erbPath, ["@SYSTEM_TITLE", "PRINTFORM {1 + 2}"]);
			DateTime originalWriteTime = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
			File.SetLastWriteTimeUtc(erbPath, originalWriteTime);
			File.WriteAllLines(Path.Combine(root, "emuera.config"), ["Reduce argument on load:ONCE", "Search subfolders:NO"]);

			// 先建立已保存的更新键，后续每次都从磁盘重新读取配置。
			Assert.True(ConfigData.Instance.Copy().LoadConfig());
			Assert.Null((await LoadInstruction(erbPath)).Argument);

			File.SetLastWriteTimeUtc(erbPath, originalWriteTime.AddDays(1));
			Assert.NotNull((await LoadInstruction(erbPath)).Argument);
			Assert.Null((await LoadInstruction(erbPath)).Argument);
		}
		finally
		{
			Program.AnalysisMode = previousAnalysisMode;
			foreach (var (field, value) in configState)
			{
				field.SetValue(null, value);
			}
		}
	}

	private static async Task<InstructionLine> LoadInstruction(string path)
	{
		Assert.True(ConfigData.Instance.Copy().LoadConfig());
		Assert.Equal(ReduceArgumentOnLoadFlag.ONCE, Config.ReduceArgumentOnLoad);
		Assert.False(Config.SearchSubdirectory);
		Assert.True(await ErbLoaderFixture.LoadErbFiles([path], Program.ErbRoot.FullName));
		var label = Assert.Single(GlobalStatic.LabelDictionary.GetAllLabels(false));
		return Assert.Single(ErbLoaderFixture.InstructionLines(label));
	}

	private static (FieldInfo Field, object? Value)[] SnapshotConfigState()
	{
		const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
		return [.. typeof(Config).GetFields(flags)
			.Concat(typeof(LangManager).GetFields(flags))
			.Where(field => !field.IsInitOnly && !field.IsLiteral)
			.Select(field => (field, field.GetValue(null)))];
	}
}
