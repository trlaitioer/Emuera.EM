using System;
using System.Collections.Generic;
using System.Diagnostics;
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
	{
		string fullPath = Path.GetFullPath(path);
		lock (files)
		{
			return files.TryGetValue(fullPath, out lines) && lines is not null;
		}
	}

	// Opens as UTF8BOM if starts with BOM, else use DetectEncoding
	private static string[]? readAllLinesDetectEncoding(string path)
	{
		try
		{
			using FileStream file = File.Open(path, FileMode.Open);
			Span<byte> bom = stackalloc byte[3];
			_ = file.Read(bom);
			file.Close();
			try
			{
				if (bom.SequenceEqual<byte>([0xEF, 0xBB, 0xBF]))
				{
					return File.ReadAllLines(path, EncodingHandler.UTF8BOMEncoding);
				}
				else
				{
					return File.ReadAllLines(path, EncodingHandler.DetectEncoding(path));
				}
			}
			catch
			{
				ParserMediator.Warn(TrError.AbnormalEncode.Text, new ScriptPosition(path, 0), 0, "");
				return null;
			}
		}
		catch (IOException)
		{
			ParserMediator.Warn(string.Format(TrError.FileUsingOtherProcess.Text, path), new ScriptPosition(path, 0), 0, "");
			return File.ReadAllLines(path, EncodingHandler.UTF8BOMEncoding);
		}
	}

	public static async Task Load(string path)
	{
		DateTime startTime = DateTime.Now;
		Debug.WriteLine($"Load: {path} : Start");

		string fullPath = Path.GetFullPath(path);
		DirectoryInfo dir = new(fullPath);
		if (dir.Exists)
		{
			await Task.Run(() =>
			{
				dir.EnumerateFiles("*", SearchOption.AllDirectories)
					.AsParallel()
					.Where(x =>
					{
						string ext = x.Extension;
						return ext.Equals(".csv", StringComparison.OrdinalIgnoreCase) ||
							   ext.Equals(".erb", StringComparison.OrdinalIgnoreCase) ||
							   ext.Equals(".erh", StringComparison.OrdinalIgnoreCase) ||
							   ext.Equals(".erd", StringComparison.OrdinalIgnoreCase) ||
							   ext.Equals(".als", StringComparison.OrdinalIgnoreCase);
					}).ForAll((childPath) =>
					{
						string key = childPath.FullName;
						string[]? value = readAllLinesDetectEncoding(key);
						lock (files)
						{
							files[key] = value;
						}
					});
			});
		}
		else
		{
			string[]? value = readAllLinesDetectEncoding(fullPath);
			lock (files)
			{
				files[fullPath] = value;
			}
		}

		Debug.WriteLine($"Load: {path} : End in {(DateTime.Now - startTime).TotalMilliseconds}ms");
	}

	public static async Task Load(IEnumerable<string> paths)
	{
		foreach (string path in paths)
		{
			await Load(path);
		}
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
					lines = readAllLinesDetectEncoding(fullPath);
				}
				catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DecoderFallbackException)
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
