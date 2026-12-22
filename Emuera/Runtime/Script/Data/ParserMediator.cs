using MinorShift.Emuera.GameView;
using MinorShift.Emuera.Runtime.Config;
using MinorShift.Emuera.Runtime.Script.Statements;
using MinorShift.Emuera.Runtime.Utils;
using System;
using System.Collections.Generic;
using System.Threading;
using ErrorText = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.Error;

namespace MinorShift.Emuera;

//1756 新設。ParserやLexicalAnalyzerなどが知りたい情報をまとめる
//本当は引数として渡すべきなのかもしれないが全てのParserの引数を書きなおすのが面倒なのでstatic
internal static class ParserMediator
{
	private static readonly AsyncLocal<ParserDiagnostics?> currentDiagnostics = new();

	public static IDisposable Capture(ParserDiagnostics diagnostics) => new DiagnosticScope(diagnostics);

	private sealed class DiagnosticScope : IDisposable
	{
		private readonly ParserDiagnostics? previous = currentDiagnostics.Value;

		public DiagnosticScope(ParserDiagnostics diagnostics) => currentDiagnostics.Value = diagnostics;
		public void Dispose() => currentDiagnostics.Value = previous;
	}

	public static bool TryCountParseError()
	{
		if (currentDiagnostics.Value is not { } diagnostics)
		{
			return false;
		}
		diagnostics.CountParseError();
		return true;
	}

	public static void TrackErrorLine(LogicalLine line) => currentDiagnostics.Value?.TrackErrorLine(line);

	public static void ReportUndefinedExpressionFunction(string name)
	{
		if (currentDiagnostics.Value is { } diagnostics)
		{
			ScriptPosition? position = diagnostics.FilePosition ?? GlobalStatic.Process.GetParsingLine()?.Position;
			string message = string.Format(ErrorText.NotDefinedUserFunc.Text, name);
			diagnostics.Add(new ParserDiagnostic(message, position, 2, Kind: ParserDiagnosticKind.UndefinedExpressionFunction, FunctionName: name));
			return;
		}

		lock (GlobalStatic.UndefinedExpressionCountsLock)
		{
			GlobalStatic.UndefinedExpressionCountsOutsideErb.TryGetValue(name, out long count);
			GlobalStatic.UndefinedExpressionCountsOutsideErb[name] = count + 1;
		}
	}

	public static void MarkError(LogicalLine line, string message)
	{
		if (currentDiagnostics.Value is { } diagnostics)
		{
			line.IsError = true;
			line.ErrMes = message;
			diagnostics.TrackErrorLine(line);
			return;
		}

		lock (warningListLock)
		{
			line.IsError = true;
			line.ErrMes = message;
		}
	}

	/// <summary>
	/// emuera.config等で発生した警告
	/// Initializeより前に発生する
	/// </summary>
	/// <param name="str"></param>
	/// <param name="?"></param>
	public static void ConfigWarn(string str, ScriptPosition? pos, int level, string? stack)
	{
		if (level < Config.DisplayWarningLevel && !Program.AnalysisMode)
		{
			return;
		}

		lock (warningListLock)
		{
			warningList.Add(new ParserDiagnostic(str, pos, level, stack));
		}
	}

	private static EmueraConsole? console;

	public static void Initialize(EmueraConsole? console)
	{
		ParserMediator.console = console;
	}

	private static readonly Lock warningListLock = new();

	public static void Warn(string str, ScriptPosition? pos, int level, string? stack = null, ParserDiagnosticKind kind = ParserDiagnosticKind.Warning)
	{
		if (currentDiagnostics.Value is { } diagnostics)
		{
			diagnostics.Add(new ParserDiagnostic(str, pos, level, stack, Kind: kind));
			return;
		}

		if (level < Config.DisplayWarningLevel && !Program.AnalysisMode)
		{
			return;
		}

		if (console is not { RunERBFromMemory: false })
		{
			return;
		}

		lock (warningListLock)
		{
			warningList.Add(new ParserDiagnostic(str, pos, level, stack, Kind: kind));
		}
	}

	/// <summary>
	/// Parser中での警告出力
	/// </summary>
	/// <param name="str"></param>
	/// <param name="line"></param>
	/// <param name="level">警告レベル.0:軽微なミス.1:無視できる行.2:行が実行されなければ無害.3:致命的</param>
	public static void Warn(string str, LogicalLine line, int level, bool isError, bool isBackComp, string? stack = null)
	{
		if (isError)
		{
			MarkError(line, str);
		}
		if (currentDiagnostics.Value is { } diagnostics)
		{
			diagnostics.Add(new ParserDiagnostic(str, line.Position, level, stack, isBackComp));
			return;
		}

		if (level < Config.DisplayWarningLevel && !Program.AnalysisMode)
		{
			return;
		}

		if (isBackComp && !Config.WarnBackCompatibility)
		{
			return;
		}

		if (console is not { RunERBFromMemory: false })
		{
			return;
		}

		lock (warningListLock)
		{
			warningList.Add(new ParserDiagnostic(str, line.Position, level, stack));
		}
	}

	private static readonly List<ParserDiagnostic> warningList = [];

	public static bool HasWarning
	{
		get
		{
			lock (warningListLock)
			{
				return warningList.Count > 0;
			}
		}
	}

	public static void ClearWarningList()
	{
		lock (warningListLock)
		{
			warningList.Clear();
		}
	}

	public static void FlushWarningList()
	{
		if (console is not { } output)
		{
			return;
		}

		ParserDiagnostic[] pending;
		lock (warningListLock)
		{
			pending = [.. warningList];
			warningList.Clear();
		}

		foreach (ParserDiagnostic warning in pending)
		{
			output.PrintParserWarning(warning);
		}
	}
}
