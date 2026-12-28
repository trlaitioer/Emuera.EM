using MinorShift.Emuera.GameProc;
using MinorShift.Emuera.GameProc.Function;
using MinorShift.Emuera.GameView;
using MinorShift.Emuera.Runtime.Config;
using MinorShift.Emuera.Runtime.Config.JSON;
using MinorShift.Emuera.Runtime.Script.Data;
using MinorShift.Emuera.Runtime.Script.Parser;
using MinorShift.Emuera.Runtime.Script.Statements;
using MinorShift.Emuera.Runtime.Script.Statements.Expression;
using MinorShift.Emuera.Runtime.Script.Statements.Variable;
using MinorShift.Emuera.Runtime.Utils;
using MinorShift.Emuera.Runtime.Utils.PathUtils;
using MinorShift.Emuera.Sub;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TrError = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.Error;
using TrSystemLine = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.SystemLine;

namespace MinorShift.Emuera.Runtime.Script.Loader;

internal enum ErbPreloadMode
{
	MissingOnly,
	Refresh,
}

internal sealed record ErbLoadResult(
	IReadOnlyList<ParserDiagnostic> Diagnostics,
	IReadOnlyList<ScriptErrorLine> ErrorLines,
	Exception? Failure,
	bool StartedReadingScripts)
{
	public bool Succeeded => StartedReadingScripts && Failure is null && !Diagnostics.Any(entry => entry.Kind == ParserDiagnosticKind.LoadRejection);
}

internal sealed class ErbLoader(
	EmueraConsole? output,
	ExpressionMediator exm,
	Process parentProcess,
	Action<IReadOnlyList<ParserDiagnostic>, int>? reportDiagnostics = null)
{
	private int enabledLineCount;
	private LabelDictionary labelDic = null!;

	public Task<ErbLoadResult> LoadErbDir(string erbDir, bool displayReport, LabelDictionary labelDictionary, bool reload = false)
	{
		DateTime startTime = DateTime.Now;
		FileEnumerationOptions options = new(Config.Config.SearchSubdirectory, Config.Config.SortWithFilename, PrioritizeHashDirectories: true);
		List<KeyValuePair<string, string>> erbFiles = [];
		return LoadAsync(labelDictionary, displayReport, startTime, async diagnostics =>
		{
			List<string> isOnlyEvent = [];
			labelDic.RemoveAll();
			foreach ((string filename, string file) in erbFiles)
			{
				if (displayReport)
				{
#if DEBUG
					output?.PrintSystemLine(string.Format(TrSystemLine.ElapsedTimeLoad.Text, (DateTime.Now - startTime).TotalMilliseconds, filename));
#else
					output?.PrintSystemLine(string.Format(TrSystemLine.LoadingFile.Text, filename));
#endif
				}
				await Task.Run(() =>
				{
					Preload.TryGetFileLines(file, out string[]? lines);
					loadErb(filename, lines, isOnlyEvent, diagnostics);
				});
			}
		}, diagnostics => Task.Run(() =>
		{
			erbFiles = FileEnumeration.Enumerate(erbDir, erbDir, "*.ERB", options);
			(string FullPath, string[]? Lines)[] batch = Preload.ReadFiles(erbFiles.Select(static file => file.Value));
			// Startup reserves file order even for unreadable files. Reload must keep the live source and labels together.
			if (reload)
			{
				bool ready = true;
				for (int i = 0; i < batch.Length; i++)
				{
					if (batch[i].Lines is null)
					{
						diagnostics.Add(FileReadError(erbFiles[i].Key));
						ready = false;
					}
				}
				if (!ready)
				{
					return false;
				}
			}
			Preload.CacheFiles(batch);
			return true;
		}));
	}

	public Task<ErbLoadResult> LoadErbList(List<string> paths, LabelDictionary labelDictionary, ErbPreloadMode preloadMode)
	{
		List<(string Filename, string[]? Lines)> files = [];
		return LoadAsync(labelDictionary, displayReport: false, startTime: null, async diagnostics =>
		{
			await Task.Run(() =>
			{
				List<string> isOnlyEvent = [];
				foreach ((string filename, string[]? lines) in files)
				{
					if (Program.AnalysisMode)
					{
						output?.PrintSystemLine(string.Format(TrSystemLine.LoadingFile.Text, filename));
					}
					loadErb(filename, lines, isOnlyEvent, diagnostics);
				}
			});
			if (Program.AnalysisMode)
			{
				output?.NewLine();
			}
		}, PreloadFiles);

		async Task<bool> PreloadFiles(ParserDiagnostics diagnostics)
		{
			List<(string OriginalPath, string FullPath)> uniquePaths = [];
			HashSet<string> seenPaths = new(StringComparer.OrdinalIgnoreCase);
			foreach (string path in paths)
			{
				string fullPath = Path.GetFullPath(path);
				if (seenPaths.Add(fullPath))
				{
					uniquePaths.Add((path, fullPath));
				}
			}
			if (preloadMode == ErbPreloadMode.MissingOnly)
			{
				await Preload.LoadMissingFiles(uniquePaths.Select(static file => file.FullPath));
			}

			// The cached source must stay in sync with the live labels if a later read fails.
			List<(string FullPath, string[]? Lines)> batch = [];
			bool ready = true;
			PurePath erbRoot = Program.ErbRoot;
			foreach ((string originalPath, string fullPath) in uniquePaths)
			{
				string filename = originalPath;
				// An analyzed file may live outside erb, so its own path is the name to show.
				if (!Program.AnalysisMode
					&& PurePath.TryFrom(originalPath, out PurePath? filePath, out _)
					&& filePath.TryRelativeTo(erbRoot, out PurePath? relative))
				{
					filename = relative.ToString();
				}
				string[]? lines;
				if (preloadMode == ErbPreloadMode.Refresh)
				{
					lines = Preload.ReadFile(fullPath);
					if (lines is null)
					{
						// Record each failed read before a later file can throw during preload.
						diagnostics.Add(FileReadError(filename));
						ready = false;
					}
					batch.Add((fullPath, lines));
				}
				else
				{
					Preload.TryGetFileLines(fullPath, out lines);
				}
				files.Add((filename, lines));
			}
			if (ready && preloadMode == ErbPreloadMode.Refresh)
			{
				Preload.CacheFiles(batch);
			}
			return ready;
		}
	}

	private async Task<ErbLoadResult> LoadAsync(
		LabelDictionary labelDictionary,
		bool displayReport,
		DateTime? startTime,
		Func<ParserDiagnostics, Task> loadFiles,
		Func<ParserDiagnostics, Task<bool>> preloadFiles)
	{
		enabledLineCount = 0;
		useCallForm = false;
		warningDic.Clear();
		labelDic = labelDictionary;

		ParserDiagnostics collected = new();
		ParserDiagnostics pending = new();
		Exception? failure = null;
		bool startedReadingScripts = false;
		try
		{
			using (ParserMediator.Capture(pending))
			{
				if (await preloadFiles(pending))
				{
					labelDic.Initialized = false;
					startedReadingScripts = true;
					await loadFiles(pending);
				}
			}
			CompleteStage();
			if (!startedReadingScripts)
			{
				return Result();
			}

			if (displayReport)
			{
				output?.PrintSystemLine(TrSystemLine.BuildingUserFunc.Text);
			}
			using (ParserMediator.Capture(pending))
			{
				setLabelsArg();
			}
			CompleteStage();
			labelDic.Initialized = true;
			if (displayReport)
			{
				output?.PrintSystemLine(TrSystemLine.CheckingSyntax.Text);
			}

			ScriptParseSummary summary;
			using (ParserMediator.Capture(pending))
			{
				summary = await Task.Run(() => ParseScript(pending));
			}
			IReadOnlyList<ParserDiagnostic> visible = SelectFunctionWarnings(pending.Diagnostics, out int ignoredMissingFunctions);
			int soundCount = Math.Min(1, pending.ParseErrorCount);
			PrintParseSummary(summary, ignoredMissingFunctions, collected.Diagnostics.Concat(pending.Diagnostics));
			CompleteStage(visible, soundCount);
			PrintParseTotals(summary.UsedLabels);
			if (displayReport)
			{
				output?.PrintSystemLine(TrSystemLine.LoadComplete.Text);
			}
		}
		catch (Exception e)
		{
			failure = e;
			CompleteStage(SelectFunctionWarnings(pending.Diagnostics, out _), Math.Min(1, pending.ParseErrorCount));
		}
		finally
		{
			parentProcess.scaningLine = null!;
		}
		return Result();

		ErbLoadResult Result() => new(collected.Snapshot(), collected.SnapshotErrorLines(), failure, startedReadingScripts);

		void CompleteStage(IReadOnlyList<ParserDiagnostic>? visible = null, int? soundCount = null)
		{
			ParserDiagnostics finished = pending;
			pending = new ParserDiagnostics();
			collected.Append(finished);
			reportDiagnostics?.Invoke(visible ?? finished.Diagnostics, soundCount ?? finished.ParseErrorCount);
#if DEBUG
			if (startTime is DateTime start)
			{
				output?.PrintSystemLine(string.Format(TrSystemLine.ElapsedTime.Text, (DateTime.Now - start).TotalMilliseconds));
			}
#endif
		}
	}

	private sealed class PPState
	{
		private bool skip;
		private bool done;
		public bool Disabled;
		private readonly Stack<bool> disabledStack = new();
		private readonly Stack<bool> doneStack = new();
		private readonly Stack<string> ppMatch = new();

		internal void AddKeyWord(string token, string token2, ScriptPosition? position)
		{
			//bool token2enabled = string.IsNullOrEmpty(token2);
			switch (token)
			{
				case "SKIPSTART":
					if (!string.IsNullOrEmpty(token2))
					{
						ParserMediator.Warn(string.Format(TrError.HasTooManyArg.Text, token), position, 1);
						break;
					}

					if (skip)
					{
						ParserMediator.Warn(TrError.DuplicateSkipstart.Text, position, 1);
						break;
					}

					ppMatch.Push("SKIPEND");
					disabledStack.Push(Disabled);
					doneStack.Push(done);
					skip = true;
					Disabled = true;
					done = false;
					break;
				case "IF_DEBUG":
					if (!string.IsNullOrEmpty(token2))
					{
						ParserMediator.Warn(string.Format(TrError.HasTooManyArg.Text, token), position, 1);
						break;
					}

					ppMatch.Push("ELSEIF");
					disabledStack.Push(Disabled);
					doneStack.Push(done);
					Disabled = !Program.DebugMode;
					done = !Disabled;
					break;
				case "IF_NDEBUG":
					if (!string.IsNullOrEmpty(token2))
					{
						ParserMediator.Warn(string.Format(TrError.HasTooManyArg.Text, token), position, 1);
						break;
					}

					ppMatch.Push("ELSEIF");
					disabledStack.Push(Disabled);
					doneStack.Push(done);
					Disabled = Program.DebugMode;
					done = !Disabled;
					break;
				case "IF":
					if (string.IsNullOrEmpty(token2))
					{
						ParserMediator.Warn(string.Format(TrError.MissingArguments.Text, token), position, 1);
						break;
					}

					ppMatch.Push("ELSEIF");
					disabledStack.Push(Disabled);
					doneStack.Push(done);
					Disabled = GlobalStatic.IdentifierDictionary.GetMacro(token2) == null;
					done = !Disabled;
					break;
				case "ELSEIF":
					if (string.IsNullOrEmpty(token2))
					{
						ParserMediator.Warn(string.Format(TrError.MissingArguments.Text, token), position, 1);
						break;
					}

					if (ppMatch.Count == 0 || ppMatch.Pop() != "ELSEIF")
					{
						ParserMediator.Warn(string.Format(TrError.IsInvalid.Text, "[ELSEIF]"), position, 1);
						break;
					}

					ppMatch.Push("ELSEIF");
					Disabled = done || GlobalStatic.IdentifierDictionary.GetMacro(token2) == null;
					done |= !Disabled;
					break;
				case "ELSE":
					if (!string.IsNullOrEmpty(token2))
					{
						ParserMediator.Warn(string.Format(TrError.HasTooManyArg.Text, token), position, 1);
						break;
					}

					if (ppMatch.Count == 0 || ppMatch.Pop() != "ELSEIF")
					{
						ParserMediator.Warn(string.Format(TrError.IsInvalid.Text, "[ELSE]"), position, 1);
						break;
					}

					ppMatch.Push("ENDIF");
					Disabled = done;
					done = true;
					break;

				case "SKIPEND":
				{
					if (!string.IsNullOrEmpty(token2))
					{
						ParserMediator.Warn(string.Format(TrError.HasTooManyArg.Text, token), position, 1);
						break;
					}

					string match = ppMatch.Count == 0 ? "" : ppMatch.Pop();
					if (match != "SKIPEND")
					{
						ParserMediator.Warn(TrError.UnexpectedSkipend.Text, position, 1);
						break;
					}

					skip = false;
					Disabled = disabledStack.Pop();
					done = doneStack.Pop();
				}
				break;
				case "ENDIF":
				{
					if (!string.IsNullOrEmpty(token2))
					{
						ParserMediator.Warn(string.Format(TrError.HasTooManyArg.Text, token), position, 1);
						break;
					}

					string match = ppMatch.Count == 0 ? "" : ppMatch.Pop();
					if (match != "ENDIF" && match != "ELSEIF")
					{
						ParserMediator.Warn(TrError.UnexpectedMacroEndif.Text, position, 1);
						break;
					}

					Disabled = disabledStack.Pop();
					done = doneStack.Pop();
				}
				break;
				default:
					ParserMediator.Warn(TrError.UnrecognizedPreprosessor.Text, position, 1);
					break;
			}

			if (skip)
			{
				Disabled = true;
			}
		}

		internal void FileEnd(ScriptPosition? position)
		{
			if (ppMatch.Count == 0)
			{
				return;
			}

			string match = ppMatch.Pop();
			if (match == "ELSEIF")
			{
				match = "ENDIF";
			}

			ParserMediator.Warn(string.Format(TrError.TheresNo.Text, match), position, 1);
		}
	}

	private static ParserDiagnostic FileReadError(string filename) =>
		new(string.Format(TrError.FailedOpenFile.Text, filename), new ScriptPosition(filename, -1), 2, Kind: ParserDiagnosticKind.FileReadError);

	private void loadErb(string filename, string[]? lines, List<string> isOnlyEvent, ParserDiagnostics diagnostics)
	{
		// Directory and analysis loads reserve file order even for unreadable files.
		// Refresh batches reach this point only after every file was read successfully.
		labelDic.IfFileLoadClearLabelWithPath(filename);
		if (lines is null)
		{
			diagnostics.Add(FileReadError(filename));
			return;
		}

		using EraStreamReader eReader = new(Config.Config.UseRenameFile ? parentProcess.RenameReplacements : null, labelDic.ParseOptions);
		eReader.OpenLines(filename, lines);

		PPState ppstate = new();
		LogicalLine? lastLine = new NullLine();
		FunctionLabelLine? lastLabelLine = null;
		ScriptPosition position;
		int funcCount = 0;
		if (Program.AnalysisMode)
		{
			output?.PrintSystemLine(" ");
		}

		while (eReader.ReadEnabledLine(ppstate.Disabled) is { } st)
		{
			position = new ScriptPosition(eReader.Filename, eReader.LineNo);
			diagnostics.FilePosition = position;
			//rename処理をEraStreamReaderに移管
			//変換できなかった[[～～]]についてはLexAnalyzerがエラーを投げる
			if (st.Current == '[' && st.Next != '[')
			{
				st.ShiftNext();
				string token = LexicalAnalyzer.ReadSingleIdentifier(st);
				LexicalAnalyzer.SkipWhiteSpace(st);
				string token2 = LexicalAnalyzer.ReadSingleIdentifier(st);
				if (string.IsNullOrEmpty(token) || st.Current != ']')
				{
					ParserMediator.Warn(TrError.InvalidSBrackets.Text, position, 1);
				}

				ppstate.AddKeyWord(token, token2, position);
				st.ShiftNext();
				if (!st.EOS)
				{
					ParserMediator.Warn(string.Format(TrError.IgnoreAfterPreprosessor.Text, token), position, 1);
				}

				continue;
			}

			//if ((skip) || (Program.DebugMode && ifndebug) || (!Program.DebugMode && ifdebug))
			//	continue;
			if (ppstate.Disabled)
			{
				continue;
			}
			//ここまでプリプロセッサ

			if (st.Current == '#')
			{
				if (lastLine is not FunctionLabelLine funcLine)
				{
					ParserMediator.Warn(TrError.InvalidSharp.Text, position, 1);
					continue;
				}

				if (LogicalLineParser.ParseSharpLine(funcLine, st, position, isOnlyEvent) is { } rejection)
				{
					diagnostics.Add(rejection);
				}

				continue;
			}

			LogicalLine? nextLine;
			if (st.Current is '$' or '@')
			{
				bool isFunction = st.Current == '@';
				nextLine = LogicalLineParser.ParseLabelLine(st, position, output);
				if (isFunction)
				{
					// ParseLabelLine returns a FunctionLabelLine unless it reports an invalid
					// declaration, in which case it returns the InvalidLabelLine handled below.
					FunctionLabelLine label = (nextLine as FunctionLabelLine)!;
					lastLabelLine = label;
					if (label is InvalidLabelLine)
					{
						diagnostics.RejectLine(nextLine);
						labelDic.AddInvalidLabel(label);
					}
					else // if (label is FunctionLabelLine)
					{
						labelDic.AddLabel(label);
						if (!label.IsEvent && (Config.Config.WarnNormalFunctionOverloading || Program.AnalysisMode))
						{
							FunctionLabelLine? seniorLabel = labelDic.GetSameNameLabel(label);
							if (seniorLabel != null)
							{
								//output?.NewLine();
								// FunctionLabelLine and InstructionLine are only built by
								// LogicalLineParser (ParseLabelLine / ParseLine), each with a position.
								ParserMediator.Warn(
									string.Format(TrError.FuncIsAlreadyDefined.Text, label.LabelName, seniorLabel.Position!.Value.Filename,
										seniorLabel.Position!.Value.LineNo.ToString()), position, 1);
								funcCount = -1;
							}
						}

						funcCount++;
						if (Program.AnalysisMode && Config.Config.PrintCPerLine > 0 && funcCount % Config.Config.PrintCPerLine == 0)
						{
							output?.NewLine();
							output?.PrintSystemLine(" ");
						}
					}
				}
				else
				{
					if (nextLine is GotoLabelLine gotoLabel)
					{
						gotoLabel.ParentLabelLine = lastLabelLine;
						if (lastLabelLine != null && !labelDic.AddLabelDollar(gotoLabel))
						{
							// AddLabelDollar failed, so the same key+parent pair is already registered
							// and the lookup cannot miss; Position is set by the parser, as for every line.
							ScriptPosition? pos = labelDic.GetLabelDollar(gotoLabel.LabelName, lastLabelLine)!.Position;
							ParserMediator.Warn(
								string.Format(TrError.LabelIsAlreadyDefined.Text, gotoLabel.LabelName, pos!.Value.Filename,
									pos.Value.LineNo.ToString()), position, 2);
						}
					}
				}

				if (nextLine is InvalidLine)
				{
					diagnostics.RejectLine(nextLine);
				}
			}
			else
			{
				//1808alpha006 処理位置変更
				////全置換はここで対応
				////1756beta1+++ 最初に全置換してしまうと関数定義を_Renameでとか論外なことができてしまうので永久封印した
				nextLine = LogicalLineParser.ParseLine(st, position, lastLabelLine);

				// A line before the first @function has no parent label. VARI/VARS report that themselves
				// (they need a function to register the private variable on), so a line that already failed
				// to parse is not warned about a second time here.
				if (lastLabelLine == null && nextLine is not InvalidLine)
				{
					ParserMediator.Warn(TrError.LineBeforeFunc.Text, position, 1);
				}

				switch (nextLine)
				{
					case null:
						continue;
					case InvalidLine:
						diagnostics.RejectLine(nextLine);
						break;
					case InstructionLine instruction when JSONConfig.Data.UseNewRandom:
					{
						switch (instruction.FunctionCode)
						{
							case FunctionCode.RANDOMIZE:
								ParserMediator.Warn(TrError.IgnoreRandomize.Text, position, 0);
								break;
							case FunctionCode.DUMPRAND:
								ParserMediator.Warn(TrError.CanNotUseDumprand.Text, position, 0);
								break;
							case FunctionCode.INITRAND:
								ParserMediator.Warn(TrError.CanNotUseInitrand.Text, position, 0);
								break;
						}

						break;
					}
				}
			}

			nextLine.ParentLabelLine = lastLabelLine;

			lastLine = addLine(nextLine, lastLine);
		}

		addLine(new NullLine(), lastLine);
		position = new ScriptPosition(eReader.Filename, -1);
		ppstate.FileEnd(position);
	}

	private LogicalLine? addLine(LogicalLine? nextLine, LogicalLine? lastLine)
	{
		if (nextLine == null)
		{
			return null;
		}

		enabledLineCount++;
		//Callers seed the tail with a NullLine and only ever replace it with a non-null result.
		lastLine!.NextLine = nextLine;
		return nextLine;
	}

	private void setLabelsArg()
	{
		List<FunctionLabelLine> labelList = labelDic.GetAllLabels(false);
		foreach (FunctionLabelLine label in labelList)
		{
			try
			{
				if (label.Arg != null)
				{
					continue;
				}

				parentProcess.scaningLine = label;
				parseLabel(label);
			}
			catch (Exception exc)
			{
				ParserMediator.TryCountParseError();
				string errmes = exc.Message;
				if (!(exc is EmueraException))
				{
					errmes = exc.GetType() + ":" + errmes;
				}

				ParserMediator.Warn(string.Format(TrError.FuncArgError.Text, label.LabelName, errmes), label, 2, true, false);
				label.ErrMes = TrError.CalledFailedFunc.Text;
			}
			finally
			{
				parentProcess.scaningLine = null!;
			}
		}

		labelDic.SortLabels();
	}

	private void parseLabel(FunctionLabelLine label)
	{
		//PopRowArgs returns null only when the words were already popped; parseLabel consumes them once.
		WordCollection wc = label.PopRowArgs()!;
		string errMes;
		VariableTerm[] args = [];
		SingleTerm[] defs = [];
		int maxArg = -1;
		int maxArgs = -1;
		//1807 非イベント関数のシステム関数については警告レベル低下＆エラー解除＆引数を設定するように。
		if (label.IsEvent)
		{
			if (!wc.EOL)
			{
				ParserMediator.Warn(string.Format(TrError.EventFuncHasArg.Text, label.LabelName), label, 2, true, false);
			}

			//label.SubNames = subNames;
			label.Arg = args;
			label.Def = defs;
			label.ArgLength = -1;
			label.ArgsLength = -1;
			return;
		}

		if (!wc.EOL)
		{
			if (label.IsSystem)
			{
				ParserMediator.Warn(string.Format(TrError.SystemFuncHasArg.Text, label.LabelName), label, 2, true, false);
			}

			SymbolWord? symbol = wc.Current as SymbolWord;
			wc.ShiftNext();
			if (symbol == null)
			{
				errMes = TrError.WrongArgFormat.Text;
				goto err;
			}

			if (symbol.Type == '[') //TODO:subNames 結局実装しないかも
			{
				List<AExpression?> subNamesRow = ExpressionParser.ReduceArguments(wc, ArgsEndWith.RightBracket, false);
				if (subNamesRow.Count == 0)
				{
					errMes = TrError.CanNotEmptyFuncSBrackets.Text;
					goto err;
				}

				SingleTerm?[] subNames = new SingleTerm?[subNamesRow.Count];
				for (int i = 0; i < subNamesRow.Count; i++)
				{
					if (subNamesRow[i] == null)
					{
						errMes = TrError.CanNotOmitFuncDefineArg.Text;
						goto err;
					}

					AExpression term = subNamesRow.Required(i).Restructure(exm);
					subNames[i] = term as SingleTerm;
					if (subNames[i] != null)
					{
						continue;
					}

					errMes = TrError.FuncDefineArgOnlyConst.Text;
					goto err;
				}

				symbol = wc.Current as SymbolWord;
				if (!wc.EOL && symbol == null)
				{
					errMes = TrError.WrongArgFormat.Text;
					goto err;
				}

				wc.ShiftNext();
			}

			if (!wc.EOL)
			{
				List<AExpression?> argsRow;
				if (symbol!.Type == ',')
				{
					argsRow = ExpressionParser.ReduceArguments(wc, ArgsEndWith.EoL, true);
				}
				else if (symbol.Type == '(')
				{
					argsRow = ExpressionParser.ReduceArguments(wc, ArgsEndWith.RightParenthesis, true);
				}
				else
				{
					errMes = TrError.WrongArgFormat.Text;
					goto err;
				}

				int length = argsRow.Count / 2;
				args = new VariableTerm[length];
				defs = new SingleTerm[length];
				for (int i = 0; i < length; i++)
				{
					SingleTerm? def = null;
					AExpression? term = argsRow[i * 2];
					//引数読み取り時点で判別されないといけない
					//if (term == null)
					//{ errMes = "関数定義の引数は省略できません"; goto err; }
					// The define path of ReduceArguments always emits the parameter slot itself (an
					// omitted default becomes a NullTerm), so this entry is never null.
					if (!(term!.Restructure(exm) is VariableTerm vTerm) || vTerm.Identifier.IsConst)
					{
						errMes = TrError.ArgCanOnlyAssignableVar.Text;
						goto err;
					}
					else if (!vTerm.Identifier.IsReference) //参照型なら添え字不要
					{
						if (vTerm is VariableNoArgTerm)
						{
							errMes = string.Format(TrError.ArgHasNotSubscript.Text, vTerm.Identifier.Name);
							goto err;
						}

						if (!vTerm.isAllConst)
						{
							errMes = TrError.ArgSubscriptOnlyConst.Text;
							goto err;
						}
					}

					for (int j = 0; j < i; j++)
					{
						if (vTerm.checkSameTerm(args[j]))
						{
							ParserMediator.Warn(string.Format(TrError.DuplicateArg.Text, i + 1, vTerm.GetFullString(), j + 1), label, 1, false,
								false);
						}
					}

					switch (vTerm.Identifier.Code)
					{
						case VariableCode.ARG:
						{
							maxArg = Math.Max(maxArg, vTerm.getEl1forArg + 1);
							break;
						}
						case VariableCode.ARGS:
						{
							maxArgs = Math.Max(maxArgs, vTerm.getEl1forArg + 1);
							break;
						}
					}

					bool canDef = vTerm.Identifier.Code == VariableCode.ARG ||
								  vTerm.Identifier.Code == VariableCode.ARGS ||
								  vTerm.Identifier.IsPrivate;
					term = argsRow[(i * 2) + 1];
					if (term is NullTerm)
					{
						if (canDef) // && label.ArgOptional)
						{
							def = vTerm.IsInteger ? new SingleLongTerm(0) : new SingleStrTerm("");
						}
					}
					else
					{
						// The NullTerm arm above covers the omitted form; a present argument is
						// always an expression.
						def = term!.Restructure(exm) as SingleTerm;
						if (def == null)
						{
							errMes = TrError.ArgCanOnlyConst.Text;
							goto err;
						}

						if (!canDef)
						{
							errMes = TrError.ArgCanOnlyPrivVar.Text;
							goto err;
						}
						else if (vTerm.Identifier.IsReference)
						{
							errMes = TrError.RefArgCanNotInitialize.Text;
							goto err;
						}

						if (vTerm.GetOperandType() != def.GetOperandType())
						{
							errMes = TrError.NotMatchTypeArgAndInitialValue.Text;
							goto err;
						}
					}

					args[i] = vTerm;
					defs[i] = def!;
				}
			}
		}

		if (!wc.EOL)
		{
			errMes = TrError.WrongArgFormat.Text;
			goto err;
		}

		//label.SubNames = subNames;
		label.Arg = args;
		label.Def = defs;
		label.ArgLength = maxArg;
		label.ArgsLength = maxArgs;
		return;
	err:
		ParserMediator.Warn(string.Format(TrError.FuncArgError.Text, label.LabelName, errMes), label, 2, true, false);
	}


	/// <summary>
	/// Set once any dynamic CALL form is seen, and read after all parse passes to decide whether the
	/// "function never called" warnings are suppressed. It is passed by ref into
	/// <c>Instruction.SetJumpTo</c> and therefore written from the depth-layer workers as well; the
	/// write is monotonic (every writer stores true) and only ever flips false to true, so the
	/// unsynchronized write is benign, and the read happens after the parallel region has joined.
	/// </summary>
	public bool useCallForm;

	internal readonly record struct CallEdge(InstructionLine Line, SpCallArgment Argument, CalledFunction Callee);
	private readonly record struct ScriptParseSummary(int UsedLabels, int IgnoredUncalledFunctions, DisplayWarningFlag UncalledWarning);

	private ScriptParseSummary ParseScript(ParserDiagnostics diagnostics)
	{
		int usedLabelCount = 0;
		int labelDepth = -1;
		List<FunctionLabelLine> labelList = labelDic.GetAllLabels(true);
		List<FunctionLabelLine> currentLayer = [];
		while (true)
		{
			labelDepth++;
			currentLayer.Clear();
			currentLayer.AddRange(labelList.Where(label => label.Depth == labelDepth));

			if (currentLayer.Count == 0)
			{
				break;
			}

			//1756beta003 なんで追加したんだろう デバグ中になんかやったのか とりあえずコメントアウトしておく
			//if (label.LabelName == "EVENTTURNEND")
			//    useCallForm = true;
			usedLabelCount += currentLayer.Count;
			//Parallelize only inside a single Depth layer; a barrier between layers is mandatory.
			//Layer k+1 is discovered while parsing layer k, so parallelizing across layers would let
			//a not-yet-numbered function (Depth < 0) be parsed and pick up setJumpTo's -2
			//normalization, shifting every later layer number. Within a layer the concurrent writes
			//to Depth are harmless: every writer stores the same k+1.
			(ParserDiagnostics? Diagnostics, List<CallEdge> Edges)[] layer = new (ParserDiagnostics?, List<CallEdge>)[currentLayer.Count];
			try
			{
				Parallel.For(0, currentLayer.Count, index =>
				{
					ParserDiagnostics functionDiagnostics = new();
					List<CallEdge> edges = [];
					layer[index] = (functionDiagnostics, edges);
					using IDisposable capture = ParserMediator.Capture(functionDiagnostics);
					ParseFunctionWithCatch(currentLayer[index], functionDiagnostics, edges);
				});

				// A same-layer callee's error state is final only after all the workers join.
				foreach ((ParserDiagnostics? functionDiagnostics, List<CallEdge> edges) in layer)
				{
					if (functionDiagnostics is not null)
					{
						using IDisposable capture = ParserMediator.Capture(functionDiagnostics);
						ResolveSameLayerCalls(edges);
					}
				}
			}
			finally
			{
				// Merge in label order, including any deferred call diagnostics.
				foreach ((ParserDiagnostics? functionDiagnostics, List<CallEdge> _) in layer)
				{
					if (functionDiagnostics != null)
					{
						diagnostics.Append(functionDiagnostics);
					}
				}
			}
		}

		labelDepth = -1;
		HashSet<string> ignoredFNCWarningFiles = new(StringComparer.OrdinalIgnoreCase);
		int ignoredFNCWarningCount = 0;

		DisplayWarningFlag notCalledWarning = Config.Config.FunctionNotCalledWarning;
		bool ignoreAll = notCalledWarning is DisplayWarningFlag.IGNORE or DisplayWarningFlag.LATER;

		if (useCallForm)
		{
			//callform系が使われたら全ての関数が呼び出されたとみなす。
			if (Program.AnalysisMode)
			{
				output?.PrintSystemLine(TrError.BeNotFuncCheckBecauseUseCallform.Text);
			}

			foreach (FunctionLabelLine label in labelList)
			{
				if (label.Depth != labelDepth)
				{
					continue;
				}

				ParseFunctionWithCatch(label, diagnostics);
			}
		}
		else
		{
			bool ignoreUncalledFunction = Config.Config.IgnoreUncalledFunction;
			foreach (FunctionLabelLine label in labelList)
			{
				if (label.Depth != labelDepth)
				{
					continue;
				}

				//解析モード時は呼ばれなかったものをここで解析
				if (Program.AnalysisMode)
				{
					ParseFunctionWithCatch(label, diagnostics);
				}

				bool ignore = false;
				if (notCalledWarning == DisplayWarningFlag.ONCE)
				{
					// FunctionLabelLine is built by LogicalLineParser.ParseLabelLine with a position
					string filename = label.Position!.Value.Filename;

					if (!string.IsNullOrEmpty(filename))
					{
						if (ignoredFNCWarningFiles.Contains(filename))
						{
							ignore = true;
						}
						else
						{
							ignore = false;
							ignoredFNCWarningFiles.Add(filename);
						}
					}
					//break;
				}

				if (ignoreAll || ignore)
				{
					ignoredFNCWarningCount++;
				}
				else
				{
					ParserMediator.Warn(string.Format(TrError.FuncNeverCalled.Text, label.LabelName), label, 1, false, false);
				}

				if (!ignoreUncalledFunction)
				{
					ParseFunctionWithCatch(label, diagnostics);
				}
				else if (
					label.NextLine is not NullLine
					&& label.NextLine is not FunctionLabelLine
					&& !label.NextLine.IsError
				)
				{
					ParserMediator.MarkError(label.NextLine, TrError.CalledIgnoredFunction.Text);
				}
			}
		}

		return new ScriptParseSummary(usedLabelCount, ignoredFNCWarningCount, notCalledWarning);
	}

	private static void ResolveSameLayerCalls(List<CallEdge> edges)
	{
		foreach (CallEdge edge in edges)
		{
			if (edge.Line.IsError)
			{
				continue;
			}
			if (edge.Callee.TopLabel.IsError)
			{
				ParserMediator.MarkError(edge.Line, edge.Callee.TopLabel.ErrMes);
			}
			else if (!edge.Callee.TryConvertArg(edge.Argument.RowArgs, out string? message, out UserDefinedFunctionArgument? argument))
			{
				ParserMediator.Warn(message, edge.Line, 2, true, false);
			}
			else
			{
				edge.Argument.UDFArgument = argument;
				edge.Argument.CallFunc = edge.Callee;
			}
		}
	}

	private void PrintParseSummary(ScriptParseSummary summary, int ignoredMissingFunctions, IEnumerable<ParserDiagnostic> diagnostics)
	{
		IReadOnlyDictionary<string, long>? sentenceFuncs = null;
		if (Program.AnalysisMode)
		{
			KeyValuePair<string, long>[] countsOutsideErb;
			lock (GlobalStatic.UndefinedExpressionCountsLock)
			{
				countsOutsideErb = [.. GlobalStatic.UndefinedExpressionCountsOutsideErb];
			}
			sentenceFuncs = CountUndefinedExpressionFunctions(diagnostics, countsOutsideErb);
		}

		if (sentenceFuncs != null && (warningDic.Count > 0 || sentenceFuncs.Count > 0))
		{
			output?.PrintError(TrError.UndefinedFunctions.Text);
			List<KeyValuePair<string, long>> generalFuncs;
			lock (warningDicLock)
			{
				generalFuncs = [.. warningDic];
			}

			if (generalFuncs.Count > 0)
			{
				output?.PrintError(TrError.GeneralFunc.Text);
				foreach (KeyValuePair<string, long> pair in generalFuncs)
				{
					output?.PrintError("　　" + pair.Key + ": " + pair.Value + TrError.Occurrences.Text);
				}
			}

			if (sentenceFuncs.Count > 0)
			{
				output?.PrintError(TrError.SentenceFunc.Text);
				foreach (KeyValuePair<string, long> pair in sentenceFuncs)
				{
					output?.PrintError("　　" + pair.Key + ": " + pair.Value + TrError.Occurrences.Text);
				}
			}
		}
		else
		{
			if (summary.IgnoredUncalledFunctions > 0
				&& Config.Config.DisplayWarningLevel <= 1
				&& summary.UncalledWarning != DisplayWarningFlag.IGNORE)
			{
				output?.PrintError(string.Format(TrError.IgnoredFuncNeverCalled.Text, summary.IgnoredUncalledFunctions));
			}

			if (ignoredMissingFunctions > 0 && Config.Config.DisplayWarningLevel <= 2 && summary.UncalledWarning != DisplayWarningFlag.IGNORE)
			{
				output?.PrintError(string.Format(TrError.IgnoredUndefinedFuncCall.Text, ignoredMissingFunctions));
			}
		}
	}

	internal static IReadOnlyDictionary<string, long> CountUndefinedExpressionFunctions(
		IEnumerable<ParserDiagnostic> diagnostics, IEnumerable<KeyValuePair<string, long>> countsOutsideErb)
	{
		Dictionary<string, long> counts = new(countsOutsideErb, StringComparer.OrdinalIgnoreCase);
		foreach (ParserDiagnostic entry in diagnostics)
		{
			if (entry is { Kind: ParserDiagnosticKind.UndefinedExpressionFunction, FunctionName: { } name })
			{
				counts.TryGetValue(name, out long count);
				counts[name] = count + 1;
			}
		}
		return counts;
	}

	private void PrintParseTotals(int usedLabelCount)
	{
		if (Config.Config.DisplayReport)
		{
			output?.PrintError(string.Format(TrError.TotalFunc.Text, enabledLineCount, labelDic.Count, usedLabelCount));
		}

		if (!Config.Config.AllowFunctionOverloading || !Config.Config.WarnFunctionOverloading)
		{
			return;
		}

		List<string> overloadedList = GlobalStatic.IdentifierDictionary.GetOverloadedList(labelDic);
		if (overloadedList.Count <= 0)
		{
			return;
		}

		output?.NewLine();
		output?.PrintError(TrError.OverWriteSystemFuncWarn1.Text);
		foreach (string funcname in overloadedList)
		{
			output?.PrintSystemLine(string.Format(TrError.OverWriteSystemFuncWarn2.Text, funcname));
		}

		output?.PrintSystemLine(TrError.OverWriteSystemFuncWarn3.Text);
		output?.NewLine();
		output?.PrintSystemLine(TrError.OverWriteSystemFuncWarn4.Text);
		output?.PrintSystemLine(TrError.OverWriteSystemFuncWarn5.Text);
		output?.PrintSystemLine(TrError.OverWriteSystemFuncWarn6.Text);
		output?.PrintSystemLine(TrError.OverWriteSystemFuncWarn7.Text);
	}


	private readonly Dictionary<string, long> warningDic = [];
	private readonly Lock warningDicLock = new();

	private void ReportUndefinedFunction(string name, InstructionLine line, ParserDiagnostics diagnostics)
	{
		string message = string.Format(TrError.NotDefinedFunc.Text, name);
		if (Program.AnalysisMode)
		{
			lock (warningDicLock)
			{
				warningDic.TryGetValue(name, out long count);
				warningDic[name] = count + 1;
			}
		}
		else
		{
			ParserMediator.MarkError(line, message);
		}
		diagnostics.Add(new ParserDiagnostic(message, line.Position, 2, Kind: ParserDiagnosticKind.UndefinedFunction));
	}

	private static IReadOnlyList<ParserDiagnostic> SelectFunctionWarnings(
		IReadOnlyList<ParserDiagnostic> diagnostics, out int ignoredMissingFunctions)
	{
		ignoredMissingFunctions = 0;
		if (!diagnostics.Any(static entry => entry.Kind == ParserDiagnosticKind.UndefinedFunction))
		{
			return diagnostics;
		}

		DisplayWarningFlag policy = Config.Config.FunctionNotFoundWarning;
		HashSet<string> reportedFiles = new(StringComparer.OrdinalIgnoreCase);
		List<ParserDiagnostic> visible = [];
		foreach (ParserDiagnostic entry in diagnostics)
		{
			if (entry.Kind != ParserDiagnosticKind.UndefinedFunction)
			{
				visible.Add(entry);
			}
			else if (!Program.AnalysisMode && entry.Level >= Config.Config.DisplayWarningLevel)
			{
				string? filename = entry.Position?.Filename;
				bool ignore = policy == DisplayWarningFlag.IGNORE
					|| (policy == DisplayWarningFlag.ONCE && !string.IsNullOrEmpty(filename) && !reportedFiles.Add(filename));
				if (ignore)
				{
					ignoredMissingFunctions++;
				}
				else
				{
					visible.Add(entry);
				}
			}
		}
		return visible;
	}

	private void ParseFunctionWithCatch(FunctionLabelLine label, ParserDiagnostics diagnostics, List<CallEdge>? edges = null)
	{
		//ここでエラーを捕まえることは本来はないはず。ExeEE相当。
		try
		{
			setArgument(label);
			nestCheck(label);
			setJumpTo(label, diagnostics, edges);
		}
		catch (Exception exc)
		{
			string errmes = exc is EmueraException ? exc.Message : exc.GetType() + ":" + exc.Message;
			ParserMediator.Warn(string.Format(TrError.FuncAnalysisError.Text, label.LabelName, errmes), label, 2, true, false,
				exc is not EmueraException ? exc.StackTrace : null);
			label.ErrMes = TrError.CalledFailedFunc.Text;
			diagnostics.CountParseError();
		}
		finally
		{
			parentProcess.SetScaningLineForThread(null);
		}
	}

	private void setArgument(FunctionLabelLine label)
	{
		//1周目/3周
		//引数の解析とか
		LogicalLine nextLine = label;
		bool inMethod = label.IsMethod;
		while (true)
		{
			nextLine = nextLine.NextLine;
			parentProcess.SetScaningLineForThread(nextLine);
			if (nextLine is not InstructionLine func)
			{
				if (nextLine is NullLine or FunctionLabelLine)
				{
					break;
				}

				continue;
			}

			if (inMethod)
			{
				if (!func.Function.IsMethodSafe())
				{
					ParserMediator.Warn(string.Format(TrError.CanNotUseInUserFunc.Text, func.Function.Name), nextLine, 2, true, false);
					continue;
				}
			}

			if (Config.Config.NeedReduceArgumentOnLoad || Program.AnalysisMode || func.Function.IsForceSetArg())
			{
				ArgumentParser.SetArgumentTo(func);
			}
		}
	}

	private void nestCheck(FunctionLabelLine label)
	{
		//2周目/3周
		//IF-ELSEIF-ENDIF、REPEAT-RENDの対応チェックなど
		//PRINTDATA系もここでチェック
		LogicalLine nextLine = label;
		List<InstructionLine> tempLineList = [];
		Stack<InstructionLine> nestStack = new();
		Stack<InstructionLine> SelectcaseStack = new();

		// A construct dropped because its terminator is missing keeps JumpTo null, so execution must
		// never receive it. The callers report the same defect at the line that exposed it, hence
		// only the error flag is set here.
		static void markUnpaired(InstructionLine line, string message)
		{
			ParserMediator.MarkError(line, message);
		}

		while (true)
		{
			nextLine = nextLine.NextLine;
			parentProcess.SetScaningLineForThread(nextLine);
			if (nextLine is NullLine or FunctionLabelLine)
			{
				break;
			}

			if (nextLine is not InstructionLine func)
			{
				if (nextLine is GotoLabelLine)
				{
					InstructionLine? currentBaseFunc = nestStack.Count == 0 ? null : nestStack.Peek();
					if (currentBaseFunc?.FunctionCode is FunctionCode.PRINTDATA or FunctionCode.PRINTDATAL or FunctionCode.PRINTDATAW or FunctionCode.PRINTDATAD
						or FunctionCode.PRINTDATADL or FunctionCode.PRINTDATADW or FunctionCode.PRINTDATAK or FunctionCode.PRINTDATAKL or FunctionCode.PRINTDATAKW
						or FunctionCode.STRDATA or FunctionCode.DATALIST or FunctionCode.TRYCALLLIST or FunctionCode.TRYJUMPLIST or FunctionCode.TRYGOTOLIST)
					//|| (currentBaseFunc.FunctionCode == FunctionCode.SELECTCASE))
					{
						ParserMediator.Warn(string.Format(TrError.CanNotLabelDefineInSyntax.Text, currentBaseFunc.Function.Name), nextLine, 2,
							true, false);
					}
				}

				continue;
			}

			InstructionLine? baseFunc = nestStack.Count == 0 ? null : nestStack.Peek();
			if (baseFunc != null)
			{
				if (baseFunc.Function.IsPrintData() || baseFunc.FunctionCode == FunctionCode.STRDATA)
				{
					if (
						func.FunctionCode != FunctionCode.DATA
						&& func.FunctionCode != FunctionCode.DATAFORM
						&& func.FunctionCode != FunctionCode.DATALIST
						&& func.FunctionCode != FunctionCode.ENDLIST
						&& func.FunctionCode != FunctionCode.ENDDATA
					)
					{
						ParserMediator.Warn(string.Format(TrError.InvalidInstructionInSyntax.Text, baseFunc.Function.Name, func.Function.Name), func,
							2, true, false);
						continue;
					}
				}
				else
				{
					switch (baseFunc.FunctionCode)
					{
						case FunctionCode.DATALIST when
							func.FunctionCode != FunctionCode.DATA
							&& func.FunctionCode != FunctionCode.DATAFORM
							&& func.FunctionCode != FunctionCode.ENDLIST:
							ParserMediator.Warn(string.Format(TrError.InvalidInstructionInSyntax.Text, "DATALIST", func.Function.Name), func, 2, true, false);
							continue;
						case FunctionCode.TRYCALLLIST or FunctionCode.TRYJUMPLIST or FunctionCode.TRYGOTOLIST when
							func.FunctionCode != FunctionCode.FUNC
							&& func.FunctionCode != FunctionCode.ENDFUNC:
							ParserMediator.Warn(string.Format(TrError.InvalidInstructionInSyntax.Text, baseFunc.Function.Name, func.Function.Name), func, 2, true, false);
							continue;
						case FunctionCode.SELECTCASE when
							baseFunc.IfCaseList.Count == 0
							&& func.FunctionCode != FunctionCode.CASE
							&& func.FunctionCode != FunctionCode.CASEELSE
							&& func.FunctionCode != FunctionCode.ENDSELECT:
							ParserMediator.Warn(string.Format(TrError.OutsideSelectcase.Text, func.Function.Name), func, 2, true, false);
							continue;
					}
				}
			}

			switch (func.FunctionCode)
			{
				case FunctionCode.REPEAT:
					foreach (InstructionLine iLine in nestStack)
					{
						switch (iLine.FunctionCode)
						{
							case FunctionCode.REPEAT:
								ParserMediator.Warn(TrError.NestedRepeat.Text, func, 1, false, false);
								break;
							case FunctionCode.FOR:
							{
								// The FOR instruction is built by SP_FOR_NEXT_ArgumentBuilder, which
								// always returns an SpForNextArgment; a nested FOR is pushed already parsed.
								VariableTerm cnt = (iLine.Argument as SpForNextArgment)!.Cnt;
								if (cnt.Identifier.Name == "COUNT" && cnt is { isAllConst: true, getEl1forArg: 0 })
								{
									ParserMediator.Warn(string.Format(TrError.RepeatInsideFor.Text, "0"), func, 1, false, false);
								}

								break;
							}
						}
					}

					if (func.IsError)
					{
						break;
					}

					nestStack.Push(func);
					break;
				case FunctionCode.IF:
					nestStack.Push(func);
					func.IfCaseList = [func];
					break;
				case FunctionCode.SELECTCASE:
					nestStack.Push(func);
					func.IfCaseList = [];
					SelectcaseStack.Push(func);
					break;
				case FunctionCode.FOR:
				{
					//ネストエラーチェックのためにコストはかかるが、ここでチェックする
					if (func.Argument == null)
					{
						ArgumentParser.SetArgumentTo(func);
					}

					//上で引数解析がなされていることは保証されているので、
					//それでこれがfalseになるのは、引数解析でエラーが起きた場合のみ
					if (func.Argument != null)
					{
						// Same builder as REPEAT above; Argument is non-null on this path, so the
						// cast cannot be the one that fails.
						VariableTerm Cnt = (func.Argument as SpForNextArgment)!.Cnt;
						if (Cnt.Identifier.Name == "COUNT")
						{
							foreach (InstructionLine iLine in nestStack)
							{
								switch (iLine.FunctionCode)
								{
									case FunctionCode.REPEAT when Cnt is { isAllConst: true, getEl1forArg: 0 }:
										ParserMediator.Warn(string.Format(TrError.RepeatInsideFor.Text, "0"), func, 1, false, false);
										break;
									case FunctionCode.FOR:
									{
										// Nested FOR instructions reach here through the same push above
										VariableTerm destCnt = (iLine.Argument as SpForNextArgment)!.Cnt;
										if (destCnt.Identifier.Name == "COUNT" && Cnt.isAllConst && destCnt.isAllConst &&
											destCnt.getEl1forArg == Cnt.getEl1forArg)
										{
											ParserMediator.Warn(string.Format(TrError.RepeatInsideFor.Text, Cnt.getEl1forArg.ToString()), func, 1, false,
												false);
										}

										break;
									}
								}
							}
						}
					}

					if (func.IsError)
					{
						break;
					}

					nestStack.Push(func);
					break;
				}
				case FunctionCode.WHILE:
				case FunctionCode.TRYCGOTO:
				case FunctionCode.TRYCJUMP:
				case FunctionCode.TRYCCALL:
				case FunctionCode.TRYCGOTOFORM:
				case FunctionCode.TRYCJUMPFORM:
				case FunctionCode.TRYCCALLFORM:
				case FunctionCode.DO:
					nestStack.Push(func);
					break;
				case FunctionCode.BREAK:
				case FunctionCode.CONTINUE:
				{
					//Resolved per instruction rather than through a local shared with the other cases:
					//a target left over from an earlier line would let a BREAK outside any loop pass
					//the check below (and silently re-enter a finished loop).
					InstructionLine? loopLine = null;
					InstructionLine[] array = [.. nestStack];
					foreach (InstructionLine line in array)
					{
						if (line.FunctionCode is FunctionCode.REPEAT or FunctionCode.FOR or FunctionCode.WHILE or FunctionCode.DO)
						{
							loopLine = line;
							break;
						}
					}

					if (loopLine == null)
					{
						ParserMediator.Warn(string.Format(TrError.InvalidLoopInstruction.Text, func.Function.Name), func, 2, true, false);
						break;
					}

					func.JumpTo = loopLine;
					break;
				}
				case FunctionCode.ELSEIF:
				case FunctionCode.ELSE:
				{
					//1.725 Stack<T>.Last.Value()はStackが空の時はnullを返す仕様だと思いこんでおりました。
					InstructionLine? ifLine = nestStack.Count == 0 ? null : nestStack.Peek();
					if (ifLine is not { FunctionCode: FunctionCode.IF })
					{
						ParserMediator.Warn(string.Format(TrError.InvalidElse.Text, func.Function.Name), func, 2, true, false);
						break;
					}

					if (ifLine.IfCaseList[^1].FunctionCode == FunctionCode.ELSE)
					{
						ParserMediator.Warn(string.Format(TrError.InvalidElseAfterElse.Text, func.Function.Name), func, 1, false, false);
					}

					ifLine.IfCaseList.Add(func);
					break;
				}
				case FunctionCode.ENDIF:
				{
					InstructionLine? ifLine = nestStack.Count == 0 ? null : nestStack.Peek();
					if (ifLine is not { FunctionCode: FunctionCode.IF })
					{
						ParserMediator.Warn(TrError.UnexpectedEndif.Text, func, 2, true, false);
						break;
					}

					foreach (InstructionLine ifelseifLine in ifLine.IfCaseList)
					{
						ifelseifLine.JumpTo = func;
					}

					nestStack.Pop();
					break;
				}
				case FunctionCode.CASE:
				case FunctionCode.CASEELSE:
				{
					InstructionLine? selectLine = nestStack.Count == 0 ? null : nestStack.Peek();
					if (selectLine == null || (selectLine.FunctionCode != FunctionCode.SELECTCASE && SelectcaseStack.Count == 0))
					{
						ParserMediator.Warn(string.Format(TrError.OutsideSelectcase.Text, func.Function.Name), func, 2, true, false);
						break;
					}
					else if (selectLine.FunctionCode != FunctionCode.SELECTCASE && SelectcaseStack.Count > 0)
					{
						do
						{
							string errMes = string.Format(TrError.InstructionNotClosed.Text, selectLine.Function.Name,
								FunctionIdentifier.getMatchFunction(selectLine.FunctionCode), func.Function.Name);
							ParserMediator.Warn(errMes, func, 2, true, false);
							//Dropped without its terminator, so it can never be paired: mark it instead
							//of leaving a line that execution would reach with a null JumpTo.
							markUnpaired(selectLine, errMes);
							//これを跨いでIF等が閉じられることがないようにする。
							nestStack.Pop();
							//if (nestStack.Count > 0)　//空になってるかは下で判定できるので、これを見る必要がない
							selectLine = nestStack.Count == 0 ? null : nestStack.Peek(); //ちなみにnullになることはない（SELECTCASEがない場合は上で弾けるから）
						} while (selectLine != null && selectLine.FunctionCode != FunctionCode.SELECTCASE);

						break;
					}

					if (selectLine.IfCaseList.Count > 0 &&
						selectLine.IfCaseList[^1].FunctionCode == FunctionCode.CASEELSE)
					{
						ParserMediator.Warn(string.Format(TrError.InvalidCaseAfterCaseelse.Text, func.Function.Name), func, 1, false, false);
					}

					selectLine.IfCaseList.Add(func);
				}
				break;
				case FunctionCode.ENDSELECT:
				{
					InstructionLine? selectLine = nestStack.Count == 0 ? null : nestStack.Peek();
					if (selectLine == null || (selectLine.FunctionCode != FunctionCode.SELECTCASE && SelectcaseStack.Count == 0))
					{
						ParserMediator.Warn(TrError.UnexpectedEndselect.Text, func, 2, true, false);
						break;
					}
					else if (selectLine.FunctionCode != FunctionCode.SELECTCASE && SelectcaseStack.Count > 0)
					{
						do
						{
							string errMes = string.Format(TrError.InstructionNotClosed.Text, selectLine.Function.Name,
								FunctionIdentifier.getMatchFunction(selectLine.FunctionCode), func.Function.Name);
							ParserMediator.Warn(errMes, func, 2, true, false);
							//Dropped without its terminator, so it can never be paired: mark it instead
							//of leaving a line that execution would reach with a null JumpTo.
							markUnpaired(selectLine, errMes);
							//これを跨いでIF等が閉じられることがないようにする。
							nestStack.Pop();
							//if (nestStack.Count > 0)　//空になってるかは下で判定できるので、これを見る必要がない
							selectLine = nestStack.Count == 0 ? null : nestStack.Peek(); //ちなみにnullになることはない（SELECTCASEがない場合は上で弾けるから）
						} while (selectLine != null && selectLine.FunctionCode != FunctionCode.SELECTCASE);

						//Previously the SELECTCASE/ENDSELECT pairing was discarded here, which left every
						//CASE line with a null JumpTo; execution reads it (ELSEIF_Instruction) as soon as a
						//CASE body falls through to the next CASE. Fall through to the pairing below.
						if (selectLine == null)
						{
							break;
						}
					}

					nestStack.Pop();
					SelectcaseStack.Pop();
					selectLine.JumpTo = func;
					if (selectLine.IsError)
					{
						break;
					}

					// SELECTCASE is built by INT_EXPRESSION_ArgumentBuilder, whose only product is an
					// ExpressionArgument.
					AExpression? term = (selectLine.Argument as ExpressionArgument)!.Term;
					if (term == null)
					{
						ParserMediator.Warn(TrError.MissingArg.Text, selectLine, 2, true, false);
						break;
					}

					foreach (InstructionLine caseLine in selectLine.IfCaseList)
					{
						caseLine.JumpTo = func;
						if (caseLine.IsError)
						{
							continue;
						}

						if (caseLine.FunctionCode == FunctionCode.CASEELSE)
						{
							continue;
						}

						// CASEELSE is skipped above, so every remaining line is a CASE, whose builder
						// only produces CaseArgument.
						CaseExpression[] caseExps = (caseLine.Argument as CaseArgument)!.CaseExps;
						if (caseExps.Length == 0)
						{
							ParserMediator.Warn(TrError.MissingArg.Text, caseLine, 2, true, false);
						}

						foreach (CaseExpression exp in caseExps)
						{
							if (exp.GetOperandType() != term.GetOperandType())
							{
								ParserMediator.Warn(TrError.NotMatchCaseTypeAndSelectcaseType.Text, caseLine, 2, true, false);
							}
						}
					}
				}
				break;
				case FunctionCode.REND:
				case FunctionCode.NEXT:
				case FunctionCode.WEND:
				case FunctionCode.LOOP:
				{
					FunctionCode parentFunc = FunctionIdentifier.getParentFunc(func.FunctionCode);
					//if (parentFunc == FunctionCode.__NULL__)
					//    throw new ExeEE("何か変？");
					if (nestStack.Count == 0
						|| nestStack.Peek().FunctionCode != parentFunc)
					{
						ParserMediator.Warn(string.Format(TrError.MissingCorresponding.Text, parentFunc.ToString(), func.Function.Name), func, 2,
							true, false);
						break;
					}

					InstructionLine loopLine = nestStack.Pop(); //REPEAT
					func.JumpTo = loopLine;
					loopLine.JumpTo = func;
				}
				break;
				case FunctionCode.CATCH:
					InstructionLine? trycLine = nestStack.Count == 0 ? null : nestStack.Peek();
					if (trycLine == null
						|| (trycLine.FunctionCode != FunctionCode.TRYCGOTO
							&& trycLine.FunctionCode != FunctionCode.TRYCCALL
							&& trycLine.FunctionCode != FunctionCode.TRYCJUMP
							&& trycLine.FunctionCode != FunctionCode.TRYCGOTOFORM
							&& trycLine.FunctionCode != FunctionCode.TRYCCALLFORM
							&& trycLine.FunctionCode != FunctionCode.TRYCJUMPFORM)
					   )
					{
						ParserMediator.Warn(TrError.MissingTryc.Text, func, 2, true, false);
						break;
					}

					trycLine = nestStack.Pop(); //TRYC
					trycLine.JumpToEndCatch = func; //TRYCにCATCHの位置を教える
					nestStack.Push(func);
					break;
				case FunctionCode.ENDCATCH:
					if (nestStack.Count == 0 || nestStack.Peek().FunctionCode != FunctionCode.CATCH)
					{
						ParserMediator.Warn(TrError.UnexpectedEndcatch.Text, func, 2, true, false);
						break;
					}

					InstructionLine catchLine = nestStack.Pop(); //CATCH
					catchLine.JumpToEndCatch = func; //CATCHにENDCATCHの位置を教える
					break;
				case FunctionCode.PRINTDATA:
				case FunctionCode.PRINTDATAL:
				case FunctionCode.PRINTDATAW:
				case FunctionCode.PRINTDATAD:
				case FunctionCode.PRINTDATADL:
				case FunctionCode.PRINTDATADW:
				case FunctionCode.PRINTDATAK:
				case FunctionCode.PRINTDATAKL:
				case FunctionCode.PRINTDATAKW:
				{
					foreach (InstructionLine iLine in nestStack)
					{
						if (iLine.Function.IsPrintData())
						{
							ParserMediator.Warn(TrError.NestedPrintdata.Text, func, 2, true, false);
							break;
						}

						if (iLine.FunctionCode == FunctionCode.STRDATA)
						{
							ParserMediator.Warn(TrError.StrdataInsidePrintdata.Text, func, 2, true, false);
							break;
						}
					}

					if (func.IsError)
					{
						break;
					}

					func.dataList = [];
					nestStack.Push(func);
					break;
				}
				case FunctionCode.STRDATA:
				{
					foreach (InstructionLine iLine in nestStack)
					{
						if (iLine.FunctionCode == FunctionCode.STRDATA)
						{
							ParserMediator.Warn(TrError.NestedStrdata.Text, func, 2, true, false);
							break;
						}

						if (iLine.Function.IsPrintData())
						{
							ParserMediator.Warn(TrError.PrintdataInsideStrdata.Text, func, 2, true, false);
							break;
						}
					}

					if (func.IsError)
					{
						break;
					}

					func.dataList = [];
					nestStack.Push(func);
					break;
				}
				case FunctionCode.DATALIST:
				{
					InstructionLine? pline = nestStack.Count == 0 ? null : nestStack.Peek();
					if (pline == null || (!pline.Function.IsPrintData() && pline.FunctionCode != FunctionCode.STRDATA))
					{
						ParserMediator.Warn(TrError.UnexpectedDatalist.Text, func, 2, true, false);
						break;
					}

					tempLineList = [];
					nestStack.Push(func);

					break;
				}
				case FunctionCode.ENDLIST:
				{
					if (nestStack.Count == 0 || nestStack.Peek().FunctionCode != FunctionCode.DATALIST)
					{
						ParserMediator.Warn(TrError.UnexpectedEndlist.Text, func, 2, true, false);
						break;
					}

					if (tempLineList.Count == 0)
					{
						ParserMediator.Warn(TrError.DatalistDataIsMissing.Text, func, 1, false, false);
					}

					nestStack.Pop();
					nestStack.Peek().dataList.Add(tempLineList);
					break;
				}
				case FunctionCode.DATA:
				case FunctionCode.DATAFORM:
				{
					InstructionLine? pdata = nestStack.Count == 0 ? null : nestStack.Peek();
					if (pdata == null || (!pdata.Function.IsPrintData() && pdata.FunctionCode != FunctionCode.DATALIST &&
										  pdata.FunctionCode != FunctionCode.STRDATA))
					{
						ParserMediator.Warn(string.Format(TrError.MissingPrintdata.Text, func.Function.Name), func, 2, true, false);
						break;
					}

					List<InstructionLine> iList = [];
					if (pdata.FunctionCode != FunctionCode.DATALIST)
					{
						iList.Add(func);
						pdata.dataList.Add(iList);
					}
					else
					{
						tempLineList.Add(func);
					}

					break;
				}
				case FunctionCode.ENDDATA:
				{
					InstructionLine? pline = nestStack.Count == 0 ? null : nestStack.Peek();
					if (pline == null || (!pline.Function.IsPrintData() && pline.FunctionCode != FunctionCode.STRDATA))
					{
						ParserMediator.Warn(string.Format(TrError.MissingPrintdataStrdata.Text, func.Function.Name), func, 2, true, false);
						break;
					}

					if (pline.FunctionCode == FunctionCode.DATALIST)
					{
						ParserMediator.Warn(TrError.DatalistNotClosed.Text, func, 2, true, false);
					}

					if (pline.dataList.Count == 0)
					{
						ParserMediator.Warn(string.Format(TrError.InstructionDataIsMissing.Text, pline.Function.Name), func, 1, false, false);
					}

					pline.JumpTo = func;
					nestStack.Pop();
					break;
				}
				case FunctionCode.TRYCALLLIST:
				case FunctionCode.TRYJUMPLIST:
				case FunctionCode.TRYGOTOLIST:
					foreach (InstructionLine iLine in nestStack)
					{
						if (iLine.FunctionCode is FunctionCode.TRYCALLLIST or FunctionCode.TRYJUMPLIST or FunctionCode.TRYGOTOLIST)
						{
							ParserMediator.Warn(TrError.NestedTrycalllist.Text, func, 2, true, false);
							break;
						}
					}

					if (func.IsError)
					{
						break;
					}

					func.callList = [];
					nestStack.Push(func);
					break;
				case FunctionCode.FUNC:
				{
					InstructionLine? pFunc = nestStack.Count == 0 ? null : nestStack.Peek();
					if (pFunc == null ||
						(pFunc.FunctionCode != FunctionCode.TRYCALLLIST && pFunc.FunctionCode != FunctionCode.TRYJUMPLIST &&
						 pFunc.FunctionCode != FunctionCode.TRYGOTOLIST))
					{
						ParserMediator.Warn(string.Format(TrError.MissingTrycalllist.Text, func.Function.Name), func, 2, true, false);
						break;
					}

					if (func.Argument == null)
					{
						ParserMediator.Warn(string.Format(TrError.InvalidInstructionInTrycalllist.Text, func.Function.Name), pFunc, 2, true, false);
						break;
					}

					if (pFunc.FunctionCode == FunctionCode.TRYGOTOLIST)
					{
						// SP_CALL_ArgumentBuilder checks its first argument type before returning, so
						// a non-null Argument here is always an SpCallArgment.
						SpCallArgment spCallArg = (func.Argument as SpCallArgment)!;
						if (spCallArg.SubNames.Count != 0)
						{
							ParserMediator.Warn(TrError.TrygotolistToSBrackets.Text, func, 2, true, false);
							break;
						}

						if (spCallArg.RowArgs.Count != 0)
						{
							ParserMediator.Warn(TrError.TrygotolistTargetHasArg.Text, func, 2, true, false);
							break;
						}
					}

					pFunc.callList.Add(func);
					break;
				}
				case FunctionCode.ENDFUNC:
					InstructionLine? pf = nestStack.Count == 0 ? null : nestStack.Peek();
					if (pf == null ||
						(pf.FunctionCode != FunctionCode.TRYCALLLIST && pf.FunctionCode != FunctionCode.TRYJUMPLIST &&
						 pf.FunctionCode != FunctionCode.TRYGOTOLIST))
					{
						ParserMediator.Warn(string.Format(TrError.MissingTrycalllist.Text, func.Function.Name), func, 2, true, false);
						break;
					}

					pf.JumpTo = func;
					nestStack.Pop();
					break;
				case FunctionCode.NOSKIP:
					if (nestStack.Any(iLine => iLine.FunctionCode == FunctionCode.NOSKIP))
					{
						ParserMediator.Warn(TrError.NestedNoskip.Text, func, 2, true, false);
					}

					if (func.IsError)
					{
						break;
					}

					nestStack.Push(func);
					break;
				case FunctionCode.ENDNOSKIP:
					InstructionLine? pfunc = nestStack.Count == 0 ? null : nestStack.Peek();
					if (pfunc is not { FunctionCode: FunctionCode.NOSKIP })
					{
						ParserMediator.Warn(string.Format(TrError.MissingNoskip.Text, func.Function.Name), func, 2, true, false);
						break;
					}

					//エラーハンドリング用
					pfunc.JumpTo = func;
					func.JumpTo = pfunc;
					nestStack.Pop();
					break;
			}
		}

		while (nestStack.Count != 0)
		{
			InstructionLine func = nestStack.Pop();
			string funcName = func.Function.Name;
			string? funcMatch = FunctionIdentifier.getMatchFunction(func.FunctionCode);
			if (func != null)
			{
				ParserMediator.Warn(string.Format(TrError.MissingCorresponding.Text, funcMatch, funcName), func, 2, true, false);
			}
			else
			{
				ParserMediator.Warn(TrError.DefaultError.Text, func!, 2, true, false);
			}
		}

		//使ったスタックをクリア
		SelectcaseStack.Clear();
	}

	private void setJumpTo(FunctionLabelLine label, ParserDiagnostics diagnostics, List<CallEdge>? edges)
	{
		//3周目/3周
		//フロー制御命令のジャンプ先を設定
		LogicalLine nextLine = label;
		int depth = label.Depth;
		if (depth < 0)
		{
			depth = -2;
		}

		while (true)
		{
			nextLine = nextLine.NextLine;
			if (nextLine is not InstructionLine func)
			{
				if (nextLine is NullLine or FunctionLabelLine)
				{
					break;
				}

				continue;
			}

			if (func.IsError)
			{
				continue;
			}

			parentProcess.SetScaningLineForThread(func);

			if (func.Function.Instruction != null)
			{
				// Left null unless the instruction reports a function it could not resolve.
				string? FunctionNotFoundName = null;
				try
				{
					func.Function.Instruction.SetJumpTo(ref useCallForm, func, depth, ref FunctionNotFoundName, edges);
				}
				catch (CodeEE e)
				{
					ParserMediator.Warn(e.Message, func, 2, true, false);
					continue;
				}

				if (FunctionNotFoundName != null)
				{
					ReportUndefinedFunction(FunctionNotFoundName, func, diagnostics);
				}
				continue;
			}

			if (func.FunctionCode is FunctionCode.TRYCALLLIST or FunctionCode.TRYJUMPLIST)
			{
				useCallForm = true;
			}
		}
	}
}
