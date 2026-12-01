using MinorShift.Emuera.Runtime.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace MinorShift.Emuera.Runtime.Script.Loader;

internal static partial class RenameFile
{
	public static IReadOnlyDictionary<string, string>? Load(string path)
	{
		if (!File.Exists(path))
		{
			return null;
		}

		string[] lines = File.ReadAllLines(path, EncodingHandler.DetectEncoding(path));
		Dictionary<string, string> replacements = [];
		Regex separator = UnescapedComma();
		ScriptPosition? position = null;
		try
		{
			int lineNo = 0;
			foreach (string line in lines)
			{
				position = new ScriptPosition(path, lineNo);
				if (line.StartsWith(';'))
				{
					continue;
				}
				string[] tokens = separator.Split(line);
				if (tokens.Length == 2)
				{
					replacements[$"[[{tokens[1].Trim()}]]"] = tokens[0].Trim();
				}
				lineNo++;
			}
		}
		catch (Exception e)
		{
			throw new CodeEE(e.Message, position);
		}

		return replacements.AsReadOnly();
	}

	[GeneratedRegex(@"(?<!\\),")]
	private static partial Regex UnescapedComma();
}
