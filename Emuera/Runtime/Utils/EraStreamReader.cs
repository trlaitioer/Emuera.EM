using MinorShift.Emuera.Runtime.Config;
using MinorShift.Emuera.Runtime.Script.Parser;
using MinorShift.Emuera.Runtime.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using TrError = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.Error;

namespace MinorShift.Emuera.Sub;

internal sealed partial class EraStreamReader : IDisposable
{
	public EraStreamReader(IReadOnlyDictionary<string, string>? replacements = null, ScriptParseOptions? parseOptions = null)
	{
		this.replacements = replacements;
		this.parseOptions = parseOptions ?? Config.ParseOptions;
	}

	private string filename = null!;
	private readonly IReadOnlyDictionary<string, string>? replacements;
	private readonly ScriptParseOptions parseOptions;
	private int curNo;
	private int nextNo = 1;
	private string[] _fileLines = null!;

	public bool Open(string path)
	{
		return Open(path, Path.GetFileName(path));
	}

	public bool Open(string path, string name)
	{
		try
		{
			OpenLines(name, File.ReadAllLines(path, EncodingHandler.DetectEncoding(path)));
		}
		catch
		{
			Dispose();
			return false;
		}

		return true;
	}

	public void OpenLines(string name, string[] lines)
	{
		filename = name;
		curNo = 0;
		nextNo = 0;
		_fileLines = lines;
	}


	public string? ReadLine()
	{
		string? ret = null;
		curNo = nextNo;
		if (_fileLines.Length > curNo)
		{
			ret = _fileLines[curNo];
			nextNo++;
		}

		return ret;
	}

	[GeneratedRegex(@"\[\[.*?\]\]")]
	private static partial Regex regexRenameIdentifer();

	/// <summary>
	/// 次の有効な行を読む。
	/// </summary>
	public CharStream? ReadEnabledLine(bool disabled = false)
	{
		string? line;
		CharStream st;
		while (true)
		{
			line = ReadLine();
			if (line == null)
			{
				return null;
			}

			if (line.Length == 0)
			{
				continue;
			}

			//Ordinal消して大丈夫なのかわからないのでコメントアウト
			//if (useRename && (line.IndexOf("[[", StringComparison.Ordinal) >= 0) && (line.IndexOf("]]", StringComparison.Ordinal) >= 0))
			if (replacements is { Count: > 0 })
			{
				Match match = regexRenameIdentifer().Match(line);
				while (match.Success)
				{
					//この段階でマッチしないパターンもある
					if (replacements.TryGetValue(match.Value, out string? targetStr))
					{
						line = line.Replace(match.Value, targetStr);
					}

					match = match.NextMatch();
				}
			}

			st = new CharStream(line, parseOptions);
			LexicalAnalyzer.SkipWhiteSpace(st);
			if (st.EOS)
			{
				continue;
			}

			//[SKIPSTART]～[SKIPEND]中にここが誤爆するので無効化
			if (!disabled)
			{
				if (st.Current == '}')
				{
					throw new CodeEE(TrError.UnexpectedContinuationEnd.Text, new ScriptPosition(filename, curNo));
				}

				if (st.Current == '{')
				{
					if (line.Trim() != "{")
					{
						throw new CodeEE(TrError.CharacterAfterContinuation.Text, new ScriptPosition(filename, curNo));
					}

					break;
				}
			}

			return st;
		}

		//curNoはこの後加算しない(始端記号の行を行番号とする)
		StringBuilder b = new();
		while (true)
		{
			line = ReadLine();
			if (line == null)
			{
				throw new CodeEE(TrError.NotCloseLineContinuation.Text, new ScriptPosition(filename, curNo));
			}

			//if (useRename && (line.IndexOf("[[", StringComparison.Ordinal) >= 0) && (line.IndexOf("]]", StringComparison.Ordinal) >= 0))
			if (replacements is { Count: > 0 })
			{
				//この段階でマッチしないパターンもある
				Match match = regexRenameIdentifer().Match(line);
				while (match.Success)
				{
					if (replacements.TryGetValue(match.Value, out string? targetStr))
					{
						line = line.Replace(match.Value, targetStr);
					}

					match = match.NextMatch();
				}
			}

			ReadOnlySpan<char> test = line.AsSpan().TrimStart();
			if (test.Length > 0)
			{
				if (test[0] == '}')
				{
					if (!(test.TrimEnd() is "}"))
					{
						throw new CodeEE(TrError.CharacterAfterContinuationEnd.Text, new ScriptPosition(filename, curNo));
					}

					break;
				}

				//行連結文字なら1字でないとおかしい、というか、こうしないとFORMの数値変数処理が誤爆する。
				//{
				//A}
				//みたいなどうしようもないコードは知ったこっちゃない
				if (test is "{")
				{
					throw new CodeEE(TrError.UnexpectedContinuation.Text, new ScriptPosition(filename, curNo));
				}
			}

			b.Append(line);
			b.Append(Config.ReplaceContinuationBR.Replace("\"", ""));
		}

		st = new CharStream(b.ToString(), parseOptions);
		LexicalAnalyzer.SkipWhiteSpace(st);
		return st;
	}

	/// <summary>
	/// 直前に読んだ行の行番号
	/// </summary>
	public int LineNo => curNo;

	public string Filename => filename;

	public void Close()
	{
		Dispose();
	}

	private bool disposed;

	#region IDisposable メンバ

	public void Dispose()
	{
		if (disposed)
		{
			return;
		}

		filename = null!;
		disposed = true;
		_fileLines = null!;
	}

	#endregion
}
