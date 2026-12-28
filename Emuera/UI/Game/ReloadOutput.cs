using MinorShift.Emuera.Runtime.Utils;
using System;
using System.Collections.Generic;
using System.Text;

namespace MinorShift.Emuera.GameView;

// A reload has its own history. Keep complete reports in the exported log, including
// the latest report even when it alone exceeds the game's history limit.
internal sealed class ReloadOutput
{
	private readonly Queue<List<string>> reports = new();
	private int lineCount;
	private readonly Dictionary<int, ScriptPosition> positions = [];
	private List<string> current = [];

	public IReadOnlyList<string> Lines => current;

	public void Begin(string progress)
	{
		positions.Clear();
		current = [progress];
		reports.Enqueue(current);
		lineCount++;
	}

	public void Write(string text, ScriptPosition? position = null)
	{
		if (position is { } source)
		{
			positions[current.Count] = source;
		}
		int before = current.Count;
		if (text.Contains('\n') || text.Contains('\r'))
		{
			current.AddRange(text.ReplaceLineEndings("\n").Split('\n'));
		}
		else
		{
			current.Add(text);
		}
		lineCount += current.Count - before;
	}

	public ScriptPosition? PositionAt(int line) => positions.TryGetValue(line, out ScriptPosition source) ? source : null;

	public void Finish(string status, int capacity)
	{
		Write(status);
		while (reports.Count > 1 && lineCount > capacity)
		{
			lineCount -= reports.Dequeue().Count;
		}
	}

	public void AppendTo(StringBuilder log)
	{
		foreach (List<string> report in reports)
		{
			log.AppendLine();
			foreach (string line in report)
			{
				log.AppendLine(line);
			}
		}
	}
}
