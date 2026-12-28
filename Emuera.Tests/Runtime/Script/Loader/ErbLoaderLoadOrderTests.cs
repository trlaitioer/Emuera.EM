using MinorShift.Emuera;
using MinorShift.Emuera.GameProc;
using MinorShift.Emuera.GameProc.Function;
using MinorShift.Emuera.GameData.Variable;
using MinorShift.Emuera.Runtime.Config;
using MinorShift.Emuera.Runtime.Script.Data;
using MinorShift.Emuera.Runtime.Script.Loader;
using MinorShift.Emuera.Runtime.Script.Parser;
using MinorShift.Emuera.Runtime.Script.Statements;
using MinorShift.Emuera.Runtime.Script.Statements.Expression;
using MinorShift.Emuera.Runtime.Script.Statements.Function;
using MinorShift.Emuera.Runtime.Utils;
using Xunit;
using TrError = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.Error;

namespace Emuera.Tests.Runtime.Script.Loader;

/// <summary>验证 ERB 装载入口的标签顺序和语法解析结果。</summary>
public class ErbLoaderLoadOrderTests : IDisposable
{
	private readonly LabelDictionary previousLabels;
	private readonly bool savedAnalysisMode;

	public ErbLoaderLoadOrderTests()
	{
		TestBootstrap.Initialize();
		savedAnalysisMode = Program.AnalysisMode;
		Program.AnalysisMode = false;
		previousLabels = GlobalStatic.LabelDictionary;
		GlobalStatic.LabelDictionary = new LabelDictionary();
	}

	public void Dispose()
	{
		GlobalStatic.LabelDictionary = previousLabels;
		Program.AnalysisMode = savedAnalysisMode;
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task LoadErbAndErh_UseSessionOptionsForNames(bool ignoreCase)
	{
		GameRootScope.UseTempRoot("script-parse-options");
		string header = WriteErb("names.erh", "\u3000#DEFINE CASE_MACRO 42");
		string script = WriteErb("names.erb", "@CASE_TARGET", "\u3000#FUNCTION", "RETURNF 1");
		Preload.LoadFiles([header]);

		var options = new ScriptParseOptions(ignoreCase, AllowFullWidthSpace: true, IgnoreTripleSymbol: false);
		var labels = new LabelDictionary(options);
		var previousIdentifiers = GlobalStatic.IdentifierDictionary;
		bool previousAnalysisMode = Program.AnalysisMode;
		using var data = new VariableData(GlobalStatic.GameBaseData, GlobalStatic.ConstantData, options);
		var identifiers = new IdentifierDictionary(data);
		GlobalStatic.LabelDictionary = labels;
		GlobalStatic.IdentifierDictionary = identifiers;
		try
		{
			Program.AnalysisMode = false;
			var headerLoader = new ErhLoader(null, identifiers, GlobalStatic.Process);
			Assert.True(headerLoader.LoadHeaderFiles(Program.ErbRoot.FullName, displayReport: false));
			Assert.True(await ErbLoaderFixture.LoadErbFiles([script]));

			var macro = Assert.IsType<DefineMacro>(identifiers.GetMacro("CASE_MACRO"));
			Assert.Same(ignoreCase ? macro : null, identifiers.GetMacro("case_macro"));

			var label = Assert.IsType<FunctionLabelLine>(labels.GetNonEventLabel("CASE_TARGET"));
			Assert.Same(ignoreCase ? label : null, labels.GetNonEventLabel("case_target"));
			var method = Assert.IsType<UserDefinedMethodTerm>(identifiers.GetFunctionMethod(labels, "CASE_TARGET", [], userDefinedOnly: true));
			Assert.Same(label, method.Call.TopLabel);
			var lowerMethod = identifiers.GetFunctionMethod(labels, "case_target", [], userDefinedOnly: true);
			if (ignoreCase)
			{
				Assert.Same(label, Assert.IsType<UserDefinedMethodTerm>(lowerMethod).Call.TopLabel);
			}
			else
			{
				Assert.Null(lowerMethod);
			}

			var instruction = identifiers.GetFunctionIdentifier("PRINTL");
			Assert.Equal(FunctionCode.PRINTL, instruction?.Code);
			Assert.Same(ignoreCase ? instruction : null, identifiers.GetFunctionIdentifier("printl"));

			var builtin = Assert.IsType<FunctionMethodTerm>(ParseBuiltin("ABS(-2)"));
			Assert.Equal(2L, builtin.GetIntValue(GlobalStatic.EMediator));
			if (ignoreCase)
			{
				var lowerBuiltin = Assert.IsType<FunctionMethodTerm>(ParseBuiltin("abs(-3)"));
				Assert.Equal(3L, lowerBuiltin.GetIntValue(GlobalStatic.EMediator));
			}
			else
			{
				Assert.Throws<IdentifierNotFoundCodeEE>(() => ParseBuiltin("abs(-3)"));
			}
		}
		finally
		{
			Program.AnalysisMode = previousAnalysisMode;
			GlobalStatic.IdentifierDictionary = previousIdentifiers;
		}

		AExpression? ParseBuiltin(string expression)
		{
			var tokens = LexicalAnalyzer.Analyse(new CharStream(expression, options), LexEndWith.EoL, LexAnalyzeFlag.None);
			return ExpressionParser.ReduceExpressionTerm(tokens, TermEndWith.EoL);
		}
	}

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
	[InlineData(false)]
	[InlineData(true)]
	public async Task LoadErbList_KeepsFirstOccurrenceOfEachFile(bool analysisMode)
	{
		GameRootScope.UseTempRoot("erb-list-duplicate");
		string first = WriteErb("a.erb", "@EVENTFIRST", "RETURN 0");
		string second = WriteErb("b.erb", "@EVENTFIRST", "RETURN 1");
		string firstSpelling = Path.Combine(Program.ErbRoot.FullName, ".", "a.erb");
		Preload.LoadFiles([first]);
		File.WriteAllLines(first, ["@EVENTFIRST", "RETURN 2"]);
		bool previousAnalysisMode = Program.AnalysisMode;
		try
		{
			Program.AnalysisMode = analysisMode;
			string initialPath = analysisMode ? firstSpelling : first;
			Assert.True(await ErbLoaderFixture.LoadErbFiles([initialPath, second, first, firstSpelling]));

			string[] expectedNames = analysisMode ? [firstSpelling, second] : ["a.erb", "b.erb"];
			List<FunctionLabelLine> events = GlobalStatic.LabelDictionary.GetEventLabels("EVENTFIRST")![2];
			Assert.Equal(expectedNames, events.Select(label => label.Position!.Value.Filename));
			Assert.True(Preload.TryGetFileLines(first, out string[]? lines));
			Assert.Equal(["@EVENTFIRST", analysisMode ? "RETURN 0" : "RETURN 2"], lines);
		}
		finally
		{
			Program.AnalysisMode = previousAnalysisMode;
		}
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
				Assert.Equal(TrError.CalledIgnoredFunction.Text, body.ErrMes);
			}
		}
		finally
		{
			ignoreUncalledFunction.SetValue(null, previous);
		}
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task LoadErb_ReturnsDiagnosticsInFileAndParseOrder(bool fromDirectory)
	{
		GameRootScope.UseTempRoot("erb-diagnostic-order");
		string priorityName = Path.Combine("priority#", "same.erb");
		string ordinary = WriteErb("same.erb", "#LOCALSIZE 2", "@EVENTFIRST", "CALL ISSUE10_MISSING_ORDINARY");
		string priority = WriteErb(priorityName, "@SYSTEM_TITLE", "RESULT == 1", "CALL ISSUE10_MISSING_PRIORITY");
		string? directory = fromDirectory ? Program.ErbRoot.FullName : null;
		string first = fromDirectory ? priorityName : "same.erb";
		string second = fromDirectory ? "same.erb" : priorityName;
		ParserDiagnostic ordinaryWarning = new(TrError.InvalidSharp.Text, new ScriptPosition("same.erb", 0), 1);
		ParserDiagnostic priorityWarning = new(TrError.Use2EqualToAssign.Text, new ScriptPosition(priorityName, 1), 0);
		ParserDiagnostic MissingCall(string file) => new(
			string.Format(TrError.NotDefinedFunc.Text, file == priorityName ? "ISSUE10_MISSING_PRIORITY" : "ISSUE10_MISSING_ORDINARY"),
			new ScriptPosition(file, 2), 2, Kind: ParserDiagnosticKind.UndefinedFunction);

		ErbLoadResult result = await ErbLoaderFixture.LoadErbResult([ordinary, priority], directory);

		Assert.True(result.Succeeded);
		Assert.Null(result.Failure);
		Assert.Equal<ParserDiagnostic>(
			[fromDirectory ? priorityWarning : ordinaryWarning, fromDirectory ? ordinaryWarning : priorityWarning, MissingCall(first), MissingCall(second)],
			result.Diagnostics);
		Assert.Equal<ScriptErrorLine>(
			[new(new ScriptPosition(first, 2), MissingCall(first).Message), new(new ScriptPosition(second, 2), MissingCall(second).Message)],
			result.ErrorLines);

		GlobalStatic.LabelDictionary = new LabelDictionary();
		string clean = WriteErb("clean.erb", "@SYSTEM_TITLE", "RETURN 0");
		ErbLoadResult next = await ErbLoaderFixture.LoadErbResult([clean]);
		Assert.True(next.Succeeded);
		Assert.Empty(next.Diagnostics);
		Assert.Empty(next.ErrorLines);
		Assert.Equal(4, result.Diagnostics.Count);
	}

	[Fact]
	public async Task LoadErb_AnalysisCountsUndefinedExpressionFunctionsAcrossStages()
	{
		GameRootScope.UseTempRoot("erb-analysis-diagnostics");
		const string expressionFunction = "MISSING_EXPRESSION_FUNCTION";
		string path = WriteErb("analysis.erb", "@SYSTEM_TITLE",
			$"VARI REVIEWVAR = {expressionFunction}()",
			$"PRINTFORM {{{expressionFunction}()}}",
			"CALL MISSING_CALL_TARGET",
			"CALL ANALYSIS_DEFAULT_ARG, 1",
			$"@ANALYSIS_DEFAULT_ARG, ARG:0 = {expressionFunction}()",
			"RETURN 0");
		bool previousAnalysisMode = Program.AnalysisMode;
		try
		{
			Program.AnalysisMode = true;
			ErbLoadResult result = await ErbLoaderFixture.LoadErbResult([path]);

			Assert.True(result.Succeeded);
			Assert.Empty(result.ErrorLines);
			Assert.Equal<ParserDiagnostic>(
				[
					MissingExpression(1),
					MissingExpression(5),
					MissingExpression(2),
					new(string.Format(TrError.NotDefinedFunc.Text, "MISSING_CALL_TARGET"),
						new ScriptPosition(path, 3), 2, Kind: ParserDiagnosticKind.UndefinedFunction)
				],
				result.Diagnostics);
			IReadOnlyDictionary<string, long> counts = ErbLoader.CountUndefinedExpressionFunctions(result.Diagnostics,
				[new(expressionFunction.ToLowerInvariant(), 2), new("HEADER_EXPRESSION_FUNCTION", 1)]);
			Assert.Equal(2, counts.Count);
			Assert.Equal(5L, counts[expressionFunction]);
			Assert.Equal(1L, counts["HEADER_EXPRESSION_FUNCTION"]);
			lock (GlobalStatic.UndefinedExpressionCountsLock)
			{
				Assert.DoesNotContain(expressionFunction, GlobalStatic.UndefinedExpressionCountsOutsideErb.Keys);
			}
		}
		finally
		{
			Program.AnalysisMode = previousAnalysisMode;
		}

		ParserDiagnostic MissingExpression(int line) => new(
			string.Format(TrError.NotDefinedUserFunc.Text, expressionFunction), new ScriptPosition(path, line), 2,
			Kind: ParserDiagnosticKind.UndefinedExpressionFunction, FunctionName: expressionFunction);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task LoadErb_ReturnsDiagnosticsCollectedBeforeFailure(bool fromDirectory)
	{
		GameRootScope.UseTempRoot("erb-diagnostic-failure");
		string broken = WriteErb("broken.erb", "@SYSTEM_TITLE", "RESULT == 1", "}");

		ErbLoadResult result = await ErbLoaderFixture.LoadErbResult([broken], fromDirectory ? Program.ErbRoot.FullName : null);

		Assert.False(result.Succeeded);
		Assert.True(result.StartedReadingScripts);
		var failure = Assert.IsType<CodeEE>(result.Failure);
		Assert.Equal(TrError.UnexpectedContinuationEnd.Text, failure.Message);
		Assert.Equal(new ScriptPosition("broken.erb", 2), failure.Position);
		Assert.Equal(new ParserDiagnostic(TrError.Use2EqualToAssign.Text, new ScriptPosition("broken.erb", 1), 0),
			Assert.Single(result.Diagnostics));
	}

	[Fact]
	public async Task LoadErb_DistinguishesRejectedLinesFromOrdinaryWarnings()
	{
		GameRootScope.UseTempRoot("erb-rejected-lines");
		string path = WriteErb("rejected.erb", "#LOCALSIZE 2", "VARI X", "@SYSTEM_TITLE", "#FUNCTION", "WAIT");

		ErbLoadResult result = await ErbLoaderFixture.LoadErbResult([path]);

		Assert.False(result.Succeeded);
		Assert.Null(result.Failure);
		Assert.Contains(result.Diagnostics, entry => entry.Position?.LineNo == 1);
		var rejections = result.Diagnostics.Where(entry => entry.Kind == ParserDiagnosticKind.LoadRejection).ToArray();
		Assert.Equal([2, 4], rejections.Select(entry => entry.Position?.LineNo));
		Assert.All(rejections, entry => Assert.NotEmpty(entry.Message));
	}

	[Fact]
	public async Task LoadErbList_RefreshReadsReadOnlyScript()
	{
		GameRootScope.UseTempRoot("erb-readonly");
		string path = WriteErb("test.erb", "@SYSTEM_TITLE", "RETURN 42");
		File.SetAttributes(path, FileAttributes.ReadOnly);
		try
		{
			var result = await ErbLoaderFixture.LoadErbResult([path]);

			Assert.True(result.Succeeded);
			Assert.Empty(result.Diagnostics);
			AssertReturnValue(Assert.Single(GlobalStatic.LabelDictionary.GetAllLabels(false)), 42);
		}
		finally
		{
			File.SetAttributes(path, FileAttributes.Normal);
		}
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task LoadErbDir_ShowsWarningSourceForReadOnlyOrSharedFile(bool readOnly)
	{
		GameRootScope.UseTempRoot("erb-warning-source");
		const string source = "#LOCALSIZE 2 ; あ";
		string path = WriteErb("warning.erb", source, "@SYSTEM_TITLE", "RETURN 0");
		using var editor = readOnly ? null : File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
		if (readOnly)
		{
			File.SetAttributes(path, FileAttributes.ReadOnly);
		}
		try
		{
			List<string> displayed = [];
			var result = await ErbLoaderFixture.LoadErbResult([], Program.ErbRoot.FullName, (diagnostics, _) =>
			{
				foreach (var warning in diagnostics)
				{
					displayed.Add(Process.getRawTextFormFilewithLine(warning.Position));
				}
			});

			Assert.Null(result.Failure);
			Assert.True(result.Succeeded);
			Assert.Equal(source, Assert.Single(displayed));
			Assert.True(GlobalStatic.LabelDictionary.Initialized);
		}
		finally
		{
			if (readOnly)
			{
				File.SetAttributes(path, FileAttributes.Normal);
			}
		}
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task LoadErb_EncodingWarningsFollowDirectoryOrAnalysisOrder(bool analysis)
	{
		GameRootScope.UseTempRoot("erb-preload-warnings");
		string ordinary = WriteErb("ordinary.erb");
		string priority = WriteErb(@"top#\first.erb");
		WriteInvalidUtf8(ordinary);
		WriteInvalidUtf8(priority);
		Program.AnalysisMode = analysis;

		List<string> displayed = [];
		var result = await ErbLoaderFixture.LoadErbResult([ordinary, priority], analysis ? null : Program.ErbRoot.FullName, (diagnostics, _) =>
		{
			foreach (var warning in diagnostics.Where(d => d.Message == TrError.AbnormalEncode.Text))
			{
				displayed.Add(Process.getRawTextFormFilewithLine(warning.Position));
			}
		});

		Assert.Null(result.Failure);
		Assert.Equal(["", ""], displayed);
		Assert.True(GlobalStatic.LabelDictionary.Initialized);
		string[] expected = analysis ? [ordinary, priority] : [priority, ordinary];
		Assert.Equal(expected, result.Diagnostics.Where(d => d.Message == TrError.AbnormalEncode.Text).Select(d => d.Position?.Filename));
		Assert.Equal(2, result.Diagnostics.Count(d => d.Kind == ParserDiagnosticKind.FileReadError));
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task LoadErb_ExclusiveLockCancelsRefreshAndKeepsExistingLabels(bool fromDirectory)
	{
		GameRootScope.UseTempRoot("erb-exclusive");
		string path = WriteErb("test.erb", "@SYSTEM_TITLE", "RETURN 0");
		Assert.True(await ErbLoaderFixture.LoadErbFiles([path]));
		var original = Assert.Single(GlobalStatic.LabelDictionary.GetAllLabels(false));
		using var editor = File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

		var result = await ErbLoaderFixture.LoadErbResult([path], fromDirectory ? Program.ErbRoot.FullName : null);

		Assert.False(result.Succeeded);
		Assert.False(result.StartedReadingScripts);
		Assert.IsType<IOException>(result.Failure?.GetBaseException());
		Assert.True(GlobalStatic.LabelDictionary.Initialized);
		Assert.Empty(result.Diagnostics);
		Assert.Same(original, GlobalStatic.LabelDictionary.GetNonEventLabel("SYSTEM_TITLE"));
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task LoadErbDir_PreloadsOnlyEnumeratedFilesInEventOrder(bool recursive)
	{
		GameRootScope.UseTempRoot("erb-preload-scope");
		string root = WriteErb("root.erb", "@EVENTFIRST", "RETURN 0");
		string priority = WriteErb(@"top#\first.erb", "@EVENTFIRST", "RETURN 1");
		string nested = WriteErb(@"top#\nested#\second.erb", "@EVENTFIRST", "RETURN 2");
		string ordinary = WriteErb(@"sub\other.erb", "@EVENTFIRST", "RETURN 3");
		using var held = recursive ? null : File.Open(ordinary, FileMode.Open, FileAccess.Read, FileShare.None);
		var search = typeof(Config).GetProperty(nameof(Config.SearchSubdirectory));
		Assert.NotNull(search);
		bool previous = Config.SearchSubdirectory;
		try
		{
			search.SetValue(null, recursive);
			var result = await ErbLoaderFixture.LoadErbResult([], Program.ErbRoot.FullName);

			Assert.True(result.Succeeded);
			Assert.Empty(result.Diagnostics);
			Assert.True(Preload.TryGetFileLines(root, out _));
			Assert.True(Preload.TryGetFileLines(priority, out _));
			if (recursive)
			{
				Assert.True(Preload.TryGetFileLines(nested, out _));
				Assert.True(Preload.TryGetFileLines(ordinary, out _));
			}
			else
			{
				Assert.False(Preload.TryGetCachedFile(nested, out _));
				Assert.False(Preload.TryGetCachedFile(ordinary, out _));
			}
			string[] expected = recursive
				? [@"top#\first.erb", @"top#\nested#\second.erb", "root.erb", @"sub\other.erb"]
				: [@"top#\first.erb", "root.erb"];
			var events = GlobalStatic.LabelDictionary.GetEventLabels("EVENTFIRST");
			Assert.NotNull(events);
			Assert.Equal(expected, events[2].Select(label => label.Position?.Filename));
		}
		finally
		{
			search.SetValue(null, previous);
		}
	}

	[Fact]
	public async Task LoadErbList_LaterLockedFilePreservesSourceUntilSuccessfulRetry()
	{
		GameRootScope.UseTempRoot("erb-refresh-source");
		string first = WriteErb("first.erb", "@SYSTEM_TITLE", "RETURN 0");
		string second = WriteErb("second.erb", "@EVENTFIRST", "RETURN 1");
		Assert.True(await ErbLoaderFixture.LoadErbFiles([first, second]));
		var position = new ScriptPosition("first.erb", 1);
		WriteErb("first.erb", "@SYSTEM_TITLE", "RETURN 999");

		using (File.Open(second, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
		{
			var result = await ErbLoaderFixture.LoadErbResult([first, second]);
			Assert.False(result.StartedReadingScripts);
			Assert.IsType<IOException>(result.Failure);
			Assert.Equal("RETURN 0", Process.getRawTextFormFilewithLine(position));
		}

		Assert.True(await ErbLoaderFixture.LoadErbFiles([first, second]));
		Assert.Equal("RETURN 999", Process.getRawTextFormFilewithLine(position));
	}

	[Fact]
	public async Task LoadErbList_WhenPreloadFails_ReturnsFailureAndKeepsExistingLabels()
	{
		GameRootScope.UseTempRoot("erb-list-preload-failure");
		string original = WriteErb("original.erb", "@SYSTEM_TITLE", "RETURN 0");
		string missing = Path.Combine(Program.ErbRoot.FullName, "missing.erb");
		bool previousAnalysisMode = Program.AnalysisMode;
		try
		{
			Program.AnalysisMode = false;
			Assert.True(await ErbLoaderFixture.LoadErbFiles([original]));
			LabelDictionary labels = GlobalStatic.LabelDictionary;
			FunctionLabelLine? originalLabel = labels.GetNonEventLabel("SYSTEM_TITLE");
			Assert.NotNull(originalLabel);

			ErbLoadResult result = await ErbLoaderFixture.LoadErbResult([original, missing]);

			Assert.False(result.Succeeded);
			Assert.Equal(missing, Assert.IsType<FileNotFoundException>(result.Failure).FileName);
			Assert.False(result.StartedReadingScripts);
			Assert.True(labels.Initialized);
			Assert.Same(originalLabel, labels.GetNonEventLabel("SYSTEM_TITLE"));
		}
		finally
		{
			Program.AnalysisMode = previousAnalysisMode;
		}
	}

	[Fact]
	public async Task LoadErbDir_UnreadableFileKeepsEventOrderAfterPartialRefresh()
	{
		GameRootScope.UseTempRoot("erb-refresh-event-order");
		string priorityName = Path.Combine("priority#", "first.erb");
		string first = WriteErb(priorityName);
		WriteInvalidUtf8(first);
		string second = WriteErb("second.erb", "; comment", "@EVENTFIRST", "RETURN 2");

		ErbLoadResult initial = await ErbLoaderFixture.LoadErbResult([first, second], Program.ErbRoot.FullName);
		Assert.Contains(initial.Diagnostics, d => d.Kind == ParserDiagnosticKind.FileReadError && d.Position?.Filename == priorityName);
		Assert.Single(GlobalStatic.LabelDictionary.GetEventLabels("EVENTFIRST")![2]);

		WriteErb(priorityName, "@EVENTFIRST", "RETURN 1");
		Assert.True(await ErbLoaderFixture.LoadErbFiles([first]));

		var events = GlobalStatic.LabelDictionary.GetEventLabels("EVENTFIRST")![2];
		Assert.Equal([priorityName, "second.erb"], events.Select(label => label.Position?.Filename));
	}

	[Fact]
	public async Task LoadErbList_LaterPreloadExceptionPreservesEarlierReadError()
	{
		GameRootScope.UseTempRoot("erb-refresh-mixed-errors");
		string path = WriteErb("test.erb", "@SYSTEM_TITLE", "RETURN 0");
		string missing = Path.Combine(Program.ErbRoot.FullName, "missing.erb");
		Assert.True(await ErbLoaderFixture.LoadErbFiles([path]));
		var original = Assert.Single(GlobalStatic.LabelDictionary.GetAllLabels(false));

		WriteInvalidUtf8(path);
		ErbLoadResult result = await ErbLoaderFixture.LoadErbResult([path, missing]);

		Assert.False(result.Succeeded);
		Assert.False(result.StartedReadingScripts);
		Assert.Equal(missing, Assert.IsType<FileNotFoundException>(result.Failure).FileName);
		Assert.Contains(result.Diagnostics, d => d.Message == TrError.AbnormalEncode.Text && d.Position == new ScriptPosition(path, 0));
		var error = Assert.Single(result.Diagnostics, d => d.Kind == ParserDiagnosticKind.FileReadError);
		Assert.Equal(new ScriptPosition("test.erb", -1), error.Position);
		Assert.Same(original, GlobalStatic.LabelDictionary.GetNonEventLabel("SYSTEM_TITLE"));
		AssertReturnValue(original, 0);
	}

	[Fact]
	public async Task LoadErbList_RepeatedReadFailuresKeepFunctionUntilSuccessfulRefresh()
	{
		GameRootScope.UseTempRoot("erb-refresh-retry");
		string path = WriteErb("test.erb", "@SYSTEM_TITLE", "RETURN 0");
		Assert.True(await ErbLoaderFixture.LoadErbFiles([path]));
		LabelDictionary labels = GlobalStatic.LabelDictionary;
		var original = Assert.Single(labels.GetAllLabels(false));

		WriteInvalidUtf8(path);
		for (int attempt = 0; attempt < 2; attempt++)
		{
			ErbLoadResult result = await ErbLoaderFixture.LoadErbResult([path]);

			AssertRefreshCancelledBeforeReading(result);
			Assert.Contains(result.Diagnostics, d => d.Message == TrError.AbnormalEncode.Text && d.Position == new ScriptPosition(path, 0));
			var error = Assert.Single(result.Diagnostics, d => d.Kind == ParserDiagnosticKind.FileReadError);
			Assert.Equal(new ScriptPosition("test.erb", -1), error.Position);
			Assert.True(labels.Initialized);
			Assert.Same(original, Assert.Single(labels.GetAllLabels(false)));
			Assert.Same(original, labels.GetNonEventLabel("SYSTEM_TITLE"));
			AssertReturnValue(original, 0);
		}

		WriteErb("test.erb", "@SYSTEM_TITLE", "RETURN 1");
		ErbLoadResult repaired = await ErbLoaderFixture.LoadErbResult([path]);
		Assert.True(repaired.Succeeded);
		Assert.Empty(repaired.Diagnostics);
		var updated = Assert.Single(labels.GetAllLabels(false));
		Assert.Same(updated, labels.GetNonEventLabel("SYSTEM_TITLE"));
		AssertReturnValue(updated, 1);
	}

	[Fact]
	public async Task LoadErbList_ReadErrorsCancelEntireRefreshAndReportEachFailedFile()
	{
		GameRootScope.UseTempRoot("erb-refresh-batch");
		string first = WriteErb("first.erb", "@SYSTEM_TITLE", "RETURN 0");
		string second = WriteErb("second.erb", "@EVENTFIRST", "RETURN 1");
		string third = WriteErb("third.erb", "@EVENTFIRST", "RETURN 2");
		Assert.True(await ErbLoaderFixture.LoadErbFiles([first, second, third]));
		LabelDictionary labels = GlobalStatic.LabelDictionary;
		var original = labels.GetAllLabels(false).ToArray();

		WriteErb("first.erb", "@SYSTEM_TITLE", "RETURN 3");
		WriteInvalidUtf8(second);
		WriteInvalidUtf8(third);
		ErbLoadResult result = await ErbLoaderFixture.LoadErbResult([first, second, third, second]);

		AssertRefreshCancelledBeforeReading(result);
		Assert.Equal([second, third], result.Diagnostics
			.Where(d => d.Kind == ParserDiagnosticKind.EncodingError).Select(d => d.Position?.Filename));
		Assert.Equal(["second.erb", "third.erb"], result.Diagnostics
			.Where(d => d.Kind == ParserDiagnosticKind.FileReadError).Select(d => d.Position?.Filename));
		Assert.True(labels.Initialized);
		Assert.Equal(original, labels.GetAllLabels(false));
		AssertReturnValue(Assert.IsType<FunctionLabelLine>(labels.GetNonEventLabel("SYSTEM_TITLE")), 0);
		Assert.Equal("RETURN 0", Process.getRawTextFormFilewithLine(new ScriptPosition("first.erb", 1)));
		Assert.Equal("RETURN 1", Process.getRawTextFormFilewithLine(new ScriptPosition("second.erb", 1)));
		Assert.Equal("RETURN 2", Process.getRawTextFormFilewithLine(new ScriptPosition("third.erb", 1)));
	}

	[Fact]
	public async Task LoadErbList_EmptyFileRemovesPreviousLabelsOnRefresh()
	{
		GameRootScope.UseTempRoot("erb-refresh-empty");
		string path = WriteErb("test.erb", "@SYSTEM_TITLE", "RETURN 0");
		Assert.True(await ErbLoaderFixture.LoadErbFiles([path]));
		File.WriteAllText(path, "");

		ErbLoadResult result = await ErbLoaderFixture.LoadErbResult([path]);

		Assert.True(result.Succeeded);
		Assert.True(result.StartedReadingScripts);
		Assert.Empty(GlobalStatic.LabelDictionary.GetAllLabels(false));
		Assert.Null(GlobalStatic.LabelDictionary.GetNonEventLabel("SYSTEM_TITLE"));
	}

	private static void WriteInvalidUtf8(string path) =>
		File.WriteAllBytes(path, [0xEF, 0xBB, 0xBF, 0x41, 0xFF, 0xFE, 0x42]);

	private static void AssertRefreshCancelledBeforeReading(ErbLoadResult result)
	{
		Assert.False(result.Succeeded);
		Assert.False(result.StartedReadingScripts);
		Assert.Null(result.Failure);
	}

	private static void AssertReturnValue(FunctionLabelLine label, long expected)
	{
		Assert.False(label.IsError);
		var line = Assert.Single(ErbLoaderFixture.InstructionLines(label));
		Assert.False(line.IsError);
		Assert.Equal(FunctionCode.RETURN, line.FunctionCode);
		if (line.Argument is null)
		{
			Assert.True(ArgumentParser.SetArgumentTo(line));
		}
		var argument = Assert.IsType<ExpressionArrayArgument>(line.Argument);
		Assert.Equal(expected, Assert.Single(argument.TermList).GetIntValue(GlobalStatic.EMediator));
	}

	[Fact]
	public async Task LoadErb_KeepsDeferredCallDiagnosticsInCallerOrder()
	{
		GameRootScope.UseTempRoot("erb-diagnostic-call-order");
		string path = WriteErb("call-order.erb", "@EVENTFIRST", "CALL SYSTEM_TITLE, 1",
			"@SYSTEM_TITLE", "CALL ISSUE10_MISSING");

		ErbLoadResult result = await ErbLoaderFixture.LoadErbResult([path]);

		Assert.Null(result.Failure);
		Assert.Collection(result.Diagnostics,
			diagnostic =>
			{
				Assert.Equal(ParserDiagnosticKind.Warning, diagnostic.Kind);
				Assert.Equal(2, diagnostic.Position?.LineNo);
			},
			diagnostic =>
			{
				Assert.Equal(ParserDiagnosticKind.UndefinedFunction, diagnostic.Kind);
				Assert.Equal(4, diagnostic.Position?.LineNo);
			});
	}

	[Fact]
	public async Task LoadErb_IncludesErrorLineWhenSameLayerCallPropagatesCalleeError()
	{
		GameRootScope.UseTempRoot("erb-diagnostic-call-edge");
		string path = WriteErb("call-edge.erb", "@EVENTFIRST", "CALL SYSTEM_TITLE, 1", "@SYSTEM_TITLE, ARG:0", "RETURN 0");

		ErbLoadResult result = await ErbLoaderFixture.LoadErbResult([path]);

		Assert.Null(result.Failure);
		var callee = GlobalStatic.LabelDictionary.GetNonEventLabel("SYSTEM_TITLE")!;
		var caller = Assert.Single(GlobalStatic.LabelDictionary.GetEventLabels("EVENTFIRST")![2]);
		Assert.Equal(caller.Depth, callee.Depth);
		var call = Assert.Single(ErbLoaderFixture.InstructionLines(caller));
		string message = string.Format(TrError.SystemFuncHasArg.Text, "SYSTEM_TITLE");
		Assert.True(call.IsError);
		Assert.Equal(message, call.ErrMes);
		Assert.Equal(new ParserDiagnostic(message, new ScriptPosition("call-edge.erb", 2), 2), Assert.Single(result.Diagnostics));
		Assert.Equal<ScriptErrorLine>(
			[new(new ScriptPosition("call-edge.erb", 2), message), new(new ScriptPosition("call-edge.erb", 1), message)],
			result.ErrorLines);
	}

	private static string WriteErb(string name, params string[] lines)
	{
		string path = Path.Combine(Program.ErbRoot.FullName, name);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllLines(path, lines);
		return path;
	}
}
