using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TrError = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.Error;

namespace MinorShift.Emuera.Runtime.Utils;

internal static class Preload
{
	// A failed read is cached as null
	private static readonly Dictionary<string, string[]?> files = new(StringComparer.OrdinalIgnoreCase);

	public static bool TryGetFileLines(string path, [NotNullWhen(true)] out string[]? lines)
		=> TryGetCachedFile(path, out lines) && lines is not null;

	// Diagnostics must distinguish a failed preload (cached null) from a file we never read.
	public static bool TryGetCachedFile(string path, out string[]? lines)
	{
		string fullPath = Path.GetFullPath(path);
		lock (files)
		{
			return files.TryGetValue(fullPath, out lines);
		}
	}

	private static string[]? ReadLines(string path)
	{
		try
		{
			return EncodingHandler.ReadLines(path).ToArray();
		}
		catch (DecoderFallbackException)
		{
			return null;
		}
	}

	private static void WarnIfInvalidEncoding(string fullPath, string[]? lines)
	{
		if (lines is null)
		{
			ParserMediator.Warn(TrError.AbnormalEncode.Text, new ScriptPosition(fullPath, 0), 0, "", ParserDiagnosticKind.EncodingError);
		}
	}

	public static string[]? ReadFile(string fullPath)
	{
		string[]? lines = ReadLines(fullPath);
		WarnIfInvalidEncoding(fullPath, lines);
		return lines;
	}

	public static void CacheFiles(IReadOnlyList<(string FullPath, string[]? Lines)> batch)
	{
		lock (files)
		{
			foreach ((string fullPath, string[]? lines) in batch)
			{
				files[fullPath] = lines;
			}
		}
	}

	public static void LoadFiles(IEnumerable<string> fullPaths) => CacheFiles(ReadFiles(fullPaths));

	// Only the consumer writes to the active parser diagnostics, in enumeration order.
	public static (string FullPath, string[]? Lines)[] ReadFiles(IEnumerable<string> fullPaths)
	{
		(string FullPath, string[]? Lines)[] batch = fullPaths.AsParallel().AsOrdered().Select(path => (path, ReadLines(path))).ToArray();
		foreach ((string path, string[]? lines) in batch)
		{
			WarnIfInvalidEncoding(path, lines);
		}
		return batch;
	}

	public static async Task LoadNonErbFiles()
	{
		await LoadNonErbFiles(Program.ErbRoot.FullName);
		await LoadNonErbFiles(Program.CsvRoot.FullName);
	}

	public static Task LoadNonErbFiles(string directory)
	{
		return Task.Run(() =>
		{
			DirectoryInfo root = new(directory);
			LoadFiles(root.EnumerateFiles("*", SearchOption.AllDirectories)
				.Where(file => file.Extension.Equals(".csv", StringComparison.OrdinalIgnoreCase)
					|| file.Extension.Equals(".erh", StringComparison.OrdinalIgnoreCase)
					|| file.Extension.Equals(".erd", StringComparison.OrdinalIgnoreCase)
					|| file.Extension.Equals(".als", StringComparison.OrdinalIgnoreCase))
				.Select(file => file.FullName));
		});
	}

	public static Task LoadMissingFiles(IEnumerable<string> paths)
	{
		return Task.Run(() =>
		{
			foreach (string path in paths)
			{
				string fullPath = Path.GetFullPath(path);
				lock (files)
				{
					if (files.ContainsKey(fullPath))
					{
						continue;
					}
				}

				if (!File.Exists(fullPath))
				{
					continue;
				}

				string[]? lines;
				try
				{
					lines = ReadFile(fullPath);
				}
				catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
				{
					lines = null;
				}

				lock (files)
				{
					files.TryAdd(fullPath, lines);
				}
			}
		});
	}

	public static void Clear()
	{
		lock (files)
		{
			files.Clear();
		}
	}
}
