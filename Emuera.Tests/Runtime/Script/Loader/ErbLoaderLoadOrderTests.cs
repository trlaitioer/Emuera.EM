using MinorShift.Emuera;
using MinorShift.Emuera.Runtime.Config;
using MinorShift.Emuera.Runtime.Script.Data;
using MinorShift.Emuera.Runtime.Script.Statements;
using MinorShift.Emuera.Runtime.Script.Statements.Function;
using Xunit;
using trerror = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.Error;

namespace Emuera.Tests.Runtime.Script.Loader;

/// <summary>验证 ERB 装载入口的标签顺序和语法解析结果。</summary>
public class ErbLoaderLoadOrderTests : IDisposable
{
	private readonly LabelDictionary previousLabels;

	public ErbLoaderLoadOrderTests()
	{
		TestBootstrap.Initialize();
		previousLabels = GlobalStatic.LabelDictionary;
		GlobalStatic.LabelDictionary = new LabelDictionary();
	}

	public void Dispose() => GlobalStatic.LabelDictionary = previousLabels;

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task LoadErb_PreservesFileOrderAndResolvesCrossFileCalls(bool fromDirectory)
	{
		GameRootScope.UseTempRoot("erb-load-order");
		string root = Program.ErbRoot.FullName;
		string priorityName = Path.Combine("priority#", "same.erb");
		string ordinary = WriteErb("same.erb", "@EVENTFIRST", "RETURN 0", "@LOAD_ORDER_TARGET", "#FUNCTION", "RETURNF 1");
		string priority = WriteErb(priorityName, "@EVENTFIRST", "CALLF LOAD_ORDER_TARGET");

		Assert.True(await ErbLoaderFixture.LoadErbFiles([ordinary, priority], fromDirectory ? root : null));

		var labels = GlobalStatic.LabelDictionary;
		List<FunctionLabelLine> normalEvents = labels.GetEventLabels("EVENTFIRST")![2];
		string[] expectedNames = fromDirectory ? [priorityName, "same.erb"] : ["same.erb", priorityName];
		Assert.Equal(expectedNames, normalEvents.Select(label => label.Position!.Value.Filename));
		FunctionLabelLine callingEvent = fromDirectory ? normalEvents[0] : normalEvents[1];
		InstructionLine call = Assert.Single(ErbLoaderFixture.InstructionLines(callingEvent));
		Assert.False(call.IsError);
		var argument = Assert.IsType<SpCallFArgment>(call.Argument);
		var method = Assert.IsType<UserDefinedMethodTerm>(argument.FuncTerm);
		Assert.Same(labels.GetNonEventLabel("LOAD_ORDER_TARGET"), method.Call.TopLabel);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task LoadErbDir_DynamicCallformKeepsUncalledFunctionsUsable(bool dynamicCall)
	{
		GameRootScope.UseTempRoot("erb-load-callform");
		string path = WriteErb("callform.erb", "@SYSTEM_TITLE", dynamicCall ? "CALLFORM TARGET_{RESULT}" : "RETURN 0",
			"@LOAD_ORDER_UNREFERENCED", "RETURN 1");
		var ignoreUncalledFunction = typeof(Config).GetProperty(nameof(Config.IgnoreUncalledFunction))!;
		bool previous = Config.IgnoreUncalledFunction;
		try
		{
			ignoreUncalledFunction.SetValue(null, true);
			Assert.True(await ErbLoaderFixture.LoadErbFiles([path], Program.ErbRoot.FullName));
			FunctionLabelLine unreferenced = GlobalStatic.LabelDictionary.GetNonEventLabel("LOAD_ORDER_UNREFERENCED")!;
			InstructionLine body = Assert.Single(ErbLoaderFixture.InstructionLines(unreferenced));
			Assert.Equal(!dynamicCall, body.IsError);
			if (!dynamicCall)
			{
				Assert.Equal(trerror.CalledIgnoredFunction.Text, body.ErrMes);
			}
		}
		finally
		{
			ignoreUncalledFunction.SetValue(null, previous);
		}
	}

	private static string WriteErb(string name, params string[] lines)
	{
		string path = Path.Combine(Program.ErbRoot.FullName, name);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllLines(path, lines);
		return path;
	}
}
