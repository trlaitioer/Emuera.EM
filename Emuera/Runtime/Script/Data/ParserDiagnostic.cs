using MinorShift.Emuera.Runtime.Script.Statements;
using MinorShift.Emuera.Runtime.Utils;
using System.Collections.Generic;

namespace MinorShift.Emuera;

internal enum ParserDiagnosticKind
{
	Warning,
	LoadRejection,
	EncodingError,
	FileReadError,
	UndefinedFunction,
	UndefinedExpressionFunction,
}

internal readonly record struct ParserDiagnostic(
	string Message,
	ScriptPosition? Position,
	int Level,
	string? StackTrace = null,
	bool IsBackCompatibility = false,
	ParserDiagnosticKind Kind = ParserDiagnosticKind.Warning,
	string? FunctionName = null);

internal readonly record struct ScriptErrorLine(ScriptPosition? Position, string Message);

/// <summary>Diagnostics written by one parser at a time, then merged after its work completes.</summary>
internal sealed class ParserDiagnostics
{
	private List<ParserDiagnostic>? diagnostics;
	private List<LogicalLine>? errorLines;

	public IReadOnlyList<ParserDiagnostic> Diagnostics => diagnostics is { } entries ? entries : [];
	public int ParseErrorCount { get; private set; }
	public ScriptPosition? FilePosition { get; set; }

	public void Add(ParserDiagnostic diagnostic) => (diagnostics ??= []).Add(diagnostic);
	public void TrackErrorLine(LogicalLine line) => (errorLines ??= []).Add(line);
	public void RejectLine(LogicalLine line)
	{
		TrackErrorLine(line);
		Add(new ParserDiagnostic(line.ErrMes, line.Position, 2, Kind: ParserDiagnosticKind.LoadRejection));
	}

	public void CountParseError() => ParseErrorCount++;

	public void Append(ParserDiagnostics source)
	{
		if (source.diagnostics is { } entries)
		{
			(diagnostics ??= []).AddRange(entries);
		}
		if (source.errorLines is { } lines)
		{
			(errorLines ??= []).AddRange(lines);
		}
		ParseErrorCount += source.ParseErrorCount;
	}

	public IReadOnlyList<ParserDiagnostic> Snapshot() => diagnostics is { } entries ? entries.AsReadOnly() : [];

	public IReadOnlyList<ScriptErrorLine> SnapshotErrorLines()
	{
		if (errorLines is null)
		{
			return [];
		}

		HashSet<LogicalLine> seen = new(ReferenceEqualityComparer.Instance);
		List<ScriptErrorLine> result = [];
		foreach (LogicalLine line in errorLines)
		{
			if (seen.Add(line))
			{
				result.Add(new ScriptErrorLine(line.Position, line.ErrMes));
			}
		}
		return result.AsReadOnly();
	}
}
