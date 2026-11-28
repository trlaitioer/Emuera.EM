using MinorShift.Emuera.Runtime.Config.JSON;
using Xunit;

// 本目录的用例统一用 Emuera.Tests.Runtime:命名空间若叫 ...Runtime.Config 会把产品类型 Config 遮蔽掉
namespace Emuera.Tests.Runtime;

/// <summary>
/// JSONConfig.Load 遇到 JSON 字面量 null 时使用默认值并重写文件；遇到非法 JSON 时返回失败并保留原文件。
/// Data 会被运行时直接读取，坏输入必须在加载阶段得到明确处置。
/// </summary>
public class JSONConfigTests
{
	public JSONConfigTests()
	{
		TestBootstrap.Initialize();
	}

	[Fact]
	public void Load_WithInvalidJson_ReturnsFailureWithoutChangingTheFile()
	{
		string root = GameRootScope.UseTempRoot("json-invalid");
		string path = Path.Combine(root, "setting.json");
		const string invalidJson = "{\"UseNewRandom\":";
		File.WriteAllText(path, invalidJson);

		JSONConfigData original = JSONConfig.Data;
		try
		{
			Assert.False(JSONConfig.Load());
			Assert.Same(original, JSONConfig.Data);
			Assert.Equal(invalidJson, File.ReadAllText(path));
			Assert.False(File.Exists(Path.Combine(root, "setting.json.bad")));
		}
		finally
		{
			JSONConfig.Data = original;
		}
	}

	/// <summary>setting.json 的内容是 JSON 字面量 null:不得让 Data 变 null 后到处空引用。</summary>
	[Fact]
	public void Load_WithNullContent_FallsBackToDefaultsAndRewritesTheFile()
	{
		string root = GameRootScope.UseTempRoot("jsonnull");
		string path = Path.Combine(root, "setting.json");
		File.WriteAllText(path, "null");

		// Data 是进程级静态,且 TestBootstrap 在其中打开了 UseScopedVariableInstruction;
		// 本用例会把整个实例换成默认值,必须还原,否则后续用例的 VARI/VARS 注册会按执行顺序失效
		JSONConfigData original = JSONConfig.Data;
		try
		{
			JSONConfig.Load();

			Assert.NotNull(JSONConfig.Data);
			Assert.NotEqual("null", File.ReadAllText(path));
		}
		finally
		{
			JSONConfig.Data = original;
		}
	}
}
