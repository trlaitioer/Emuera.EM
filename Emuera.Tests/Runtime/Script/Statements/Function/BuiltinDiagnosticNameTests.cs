using MinorShift.Emuera;
using MinorShift.Emuera.Runtime.Script.Statements.Function;
using MinorShift.Emuera.Runtime.Utils;
using Xunit;
using static Emuera.Tests.Runtime.Script.Statements.Function.BuiltinFunctionTestKit;
using TrError = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.Error;

namespace Emuera.Tests.Runtime.Script.Statements.Function;

/// <summary>通过注册表调用内建函数，核对诊断中的当前函数名和建议改用的函数名。</summary>
public class BuiltinDiagnosticNameTests
{
	public BuiltinDiagnosticNameTests() => TestBootstrap.Initialize();

	[Theory]
	[InlineData("SUMARRAY", "DAY:0,-1,0", 2)]
	[InlineData("MATCH", "DAY:0,1,0,-1", 4)]
	[InlineData("MAXARRAY", "DAY:0,-1,0", 2)]
	[InlineData("MINARRAY", "DAY:0,0,-1", 3)]
	[InlineData("FINDELEMENT", "DAY:0,1,-1,0", 3)]
	[InlineData("FINDLASTELEMENT", "DAY:0,1,0,-1", 4)]
	[InlineData("INRANGEARRAY", "DAY:0,1,2,-1,0", 4)]
	public void InvalidArrayRange_ReportsRegisteredNameAndArgument(string name, string args, int argument)
	{
		CodeEE error = Assert.Throws<CodeEE>(() => Invoke(name, args));

		Assert.Equal(string.Format(TrError.OoRInstructionArg.Text, name, argument, -1, "DAY"), error.Message);
	}

	[Fact]
	public void StrJoin_InvalidStart_ReportsRegisteredName()
	{
		CodeEE error = Assert.Throws<CodeEE>(() => Invoke("STRJOIN", "SAVESTR:0,\",\",-1,1"));

		// STRJOIN 的起点在第 3 个实参，当前范围诊断沿用第 2 个实参的序号。
		Assert.Equal(string.Format(TrError.OoRInstructionArg.Text, "STRJOIN", 2, -1, "SAVESTR"), error.Message);
	}

	[Theory]
	[InlineData("MAXCARRAY")]
	[InlineData("MINCARRAY")]
	public void InvalidCharacterRange_ReportsRegisteredName(string name)
	{
		CodeEE error = Assert.Throws<CodeEE>(() => Invoke(name, "CFLAG:0:0,-1,0"));

		Assert.Equal(string.Format(TrError.CharacterRangeInvalid.Text, name, -1, 0), error.Message);
	}

	[Theory]
	[InlineData("GETCONFIG", "FONT NAME", "GETCONFIGS")]
	[InlineData("GETCONFIGS", "WINDOW WIDTH", "GETCONFIG")]
	public void ConfigTypeMismatch_SuggestsTheOtherFunction(string name, string key, string alternative)
	{
		CodeEE error = Assert.Throws<CodeEE>(() => Invoke(name, $"\"{key}\""));

		Assert.Equal(string.Format(TrError.InvalidType.Text, name, alternative), error.Message);
	}

	[Theory]
	[InlineData("GETCONFIG")]
	[InlineData("GETCONFIGS")]
	public void ConfigWrongValueAccessor_ReportsRegisteredName(string name)
	{
		FunctionMethod method = Method(name);
		FunctionMethod.ArgumentSlots slots = Slots(method, Args("\"FONT NAME\""));
		ExeEE error = name == "GETCONFIG"
			? Assert.Throws<ExeEE>(() => method.GetStrValue(GlobalStatic.EMediator, slots))
			: Assert.Throws<ExeEE>(() => method.GetIntValue(GlobalStatic.EMediator, slots));

		Assert.Equal(name + "関数:不正な呼び出し", error.Message);
	}

	[Fact]
	public void OnlyMouseSkip_WarnsAndSuggestsMesSkip()
	{
		ParserDiagnostics diagnostics = new();
		using IDisposable capture = ParserMediator.Capture(diagnostics);
		Assert.Null(Method("MESSKIP").CheckAndResolveSlots("MESSKIP", [], out _));
		Assert.Empty(diagnostics.Diagnostics);

		Assert.Null(Method("MOUSESKIP").CheckAndResolveSlots("MOUSESKIP", [], out _));

		ParserDiagnostic warning = Assert.Single(diagnostics.Diagnostics);
		Assert.Equal(1, warning.Level);
		Assert.Equal(string.Format(TrError.FuncDeprecated.Text, "MOUSESKIP", "MESSKIP"), warning.Message);
	}
}
